using System;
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
                    Invoke(order, "Save");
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
            }
        }
        finally { File.Delete(file); }
    }

    private static void Invoke(Form form, string name)
    {
        form.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
    }
}
