using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows.Forms;

internal sealed class OrderForm : Editor
{
    private readonly string id;
    private readonly bool dateRequired = true;
    private readonly DateTimePicker placed = new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    private readonly DateTimePicker delivery = new DateTimePicker { Format = DateTimePickerFormat.Short };
    private readonly ComboBox pickup;
    private readonly ComboBox customer;
    private readonly ComboBox status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox code = new TextBox();
    private readonly ComboBox product;
    private readonly NumericUpDown quantity = Number(int.MaxValue, 0);
    private readonly DataGridView items = Grid();

    public OrderForm(Database db, string orderId) : base(db, orderId == null ? "Новый заказ" : "Редактирование заказа № " + orderId)
    {
        id = orderId;
        pickup = Choice(Db.Query("SELECT id,address FROM pickup ORDER BY address"));
        customer = Choice(Db.Query("SELECT id,name FROM account ORDER BY name"));
        product = Choice(Db.Query("SELECT id,article || ' — ' || name AS title FROM product ORDER BY name"));
        status.Items.AddRange(new object[] { "Новый", "Завершен" });
        status.SelectedIndex = 0;
        quantity.Minimum = 1;
        Field("Дата заказа", placed);
        Field("Дата доставки", delivery);
        Field("Пункт выдачи", pickup);
        Field("Клиент", customer);
        Field("Код получения", code);
        Field("Статус", status);
        Field("Товар", product);
        Field("Количество", quantity);
        var actions = Bar();
        actions.Controls.Add(ActionButton("Добавить позицию", AddItem));
        actions.Controls.Add(ActionButton("Убрать позицию", delegate
        {
            if (items.CurrentRow != null) items.Rows.Remove(items.CurrentRow);
        }));
        Field("", actions);
        items.Columns.Add("Id", "Ключ");
        items.Columns[0].Visible = false;
        items.Columns.Add("Product", "Товар");
        items.Columns.Add("Quantity", "Количество");
        items.Columns[2].FillWeight = 30;
        items.Height = 145;
        Field("Состав заказа", items);
        Buttons(Save);
        if (id == null) return;
        var row = db.Query("SELECT * FROM orders WHERE id=?", id).Rows[0];
        if (row.IsNull("placed"))
        {
            dateRequired = false;
            placed.Checked = false;
        }
        else placed.Value = DateTime.ParseExact(row["placed"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        delivery.Value = DateTime.ParseExact(row["delivery"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        pickup.SelectedValue = row["pickup_id"];
        customer.SelectedValue = row["account_id"];
        code.Text = row["code"].ToString();
        status.SelectedItem = row["status"].ToString();
        foreach (DataRow item in db.Query(@"SELECT p.id,p.article || ' — ' || p.name AS title,i.quantity
            FROM order_item i JOIN product p ON p.id=i.product_id WHERE order_id=? ORDER BY p.id", id).Rows)
            items.Rows.Add(item.ItemArray);
    }

    private void AddItem()
    {
        if (product.SelectedValue == null) throw new ArgumentException("Выберите товар.");
        foreach (DataGridViewRow row in items.Rows)
        {
            if (row.Cells[0].Value.ToString() != product.SelectedValue.ToString()) continue;
            row.Cells[2].Value = checked(Convert.ToInt32(row.Cells[2].Value) + (int)quantity.Value);
            return;
        }
        items.Rows.Add(product.SelectedValue, product.Text, (int)quantity.Value);
    }

    private void Save()
    {
        if (dateRequired && !placed.Checked) throw new ArgumentException("Укажите дату заказа и установите флажок рядом с датой.");
        if (placed.Checked && delivery.Value.Date < placed.Value.Date)
            throw new ArgumentException("Дата доставки должна быть не раньше даты заказа.");
        if (items.Rows.Count == 0) throw new ArgumentException("Добавьте хотя бы одну позицию.");
        var args = new List<object> { placed.Checked ? placed.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
            delivery.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), pickup.SelectedValue, customer.SelectedValue,
            Required(code, "Код получения"), status.Text };
        Db.Query("BEGIN IMMEDIATE");
        try
        {
            object order = id;
            if (id == null)
            {
                Db.Query("INSERT INTO orders(placed,delivery,pickup_id,account_id,code,status) VALUES(?,?,?,?,?,?)", args.ToArray());
                order = Db.LastId;
            }
            else
            {
                args.Add(id);
                Db.Query("UPDATE orders SET placed=?,delivery=?,pickup_id=?,account_id=?,code=?,status=? WHERE id=?", args.ToArray());
                Db.Query("DELETE FROM order_item WHERE order_id=?", id);
            }
            foreach (DataGridViewRow row in items.Rows)
                Db.Query("INSERT INTO order_item(order_id,product_id,quantity) VALUES(?,?,?)", order, row.Cells[0].Value, row.Cells[2].Value);
            Db.Query("COMMIT");
        }
        catch
        {
            Db.Query("ROLLBACK");
            throw;
        }
        Close();
    }
}
