using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

internal static class Smoke
{
    [STAThread]
    private static void Main()
    {
        string file = Path.GetTempFileName();
        try
        {
            File.Copy(Path.Combine("Data", "initial.db"), file, true);
            using (var db = new Database(file))
            {
                if (db.Query("SELECT id FROM product").Rows.Count != 10 || db.Query("SELECT id FROM orders").Rows.Count != 10)
                    throw new Exception("Ошибка импорта.");
                using (var login = new LoginForm(db)) login.Show();
                foreach (string role in new[] { "Гость", "Авторизированный клиент", "Менеджер", "Администратор" })
                    using (var catalog = new CatalogForm(db, role, "Покупатель")) catalog.Show();
                using (var form = new ProductForm(db, "1"))
                {
                    form.Show();
                    Invoke(form, "Save");
                }
                using (var orders = new OrdersForm(db, true)) orders.Show();
                using (var order = new OrderForm(db, "1"))
                {
                    order.Show();
                    var row = db.Query("SELECT pickup_id,account_id FROM orders WHERE id=1").Rows[0];
                    Invoke(order, "Save");
                    var saved = db.Query("SELECT pickup_id,account_id FROM orders WHERE id=1").Rows[0];
                    if (!Equals(row["pickup_id"], saved["pickup_id"]) || !Equals(row["account_id"], saved["account_id"]))
                        throw new Exception("Saving an unchanged order changed its pickup point or account.");
                }
                using (var order = new OrderForm(db, "7"))
                {
                    order.Show();
                    Invoke(order, "Save");
                    if (!db.Query("SELECT placed FROM orders WHERE id=7").Rows[0].IsNull("placed"))
                        throw new Exception("An unknown order date was not preserved.");
                }
                using (var order = new OrderForm(db, null))
                {
                    order.Show();
                    var table = (TableLayoutPanel)order.Controls[0];
                    ((TextBox)table.GetControlFromPosition(1, 4)).Text = "111";
                    Invoke(order, "AddItem");
                    Invoke(order, "Save");
                }
                if (db.Query("SELECT id FROM orders WHERE code='111'").Rows.Count != 1)
                    throw new Exception("Ошибка сохранения заказа.");
                db.Query("UPDATE product SET discount=16 WHERE id=1");
                using (var catalog = new CatalogForm(db, "Гость", "Покупатель"))
                {
                    catalog.Show();
                    var grid = (DataGridView)catalog.Controls[0];
                    var style = grid.Rows[0].Cells[1].InheritedStyle;
                    if (style.BackColor.ToArgb() != ColorTranslator.FromHtml("#483D8B").ToArgb()
                        || style.SelectionBackColor.ToArgb() != style.BackColor.ToArgb())
                        throw new Exception("The discount background must remain visible when the product is selected.");
                }
            }
        }
        finally { File.Delete(file); }
    }

    private static void Invoke(Form form, string name)
    {
        form.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
    }
}
