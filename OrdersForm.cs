using System;
using System.Windows.Forms;

internal sealed class OrdersForm : Page
{
    private readonly DataGridView grid = Grid();
    public OrdersForm(Database db, bool admin) : base(db, "ВелосипедДрайв — заказы")
    {
        var bar = Bar();
        bar.Controls.Add(ActionButton("Назад", Close));
        if (admin)
        {
            bar.Controls.Add(ActionButton("Добавить", delegate { Edit(null); }));
            bar.Controls.Add(ActionButton("Изменить", delegate { Edit(Selected()); }));
            bar.Controls.Add(ActionButton("Удалить", Remove));
        }
        Controls.Add(grid);
        Controls.Add(bar);
        Reload();
    }

    private void Reload()
    {
        grid.DataSource = Db.Query(@"SELECT o.id AS Номер,COALESCE(o.placed,'Требует уточнения') AS Оформлен,
            o.delivery AS Доставка,p.address AS [Пункт выдачи],a.name AS Клиент,o.code AS Код,o.status AS Статус,
            (SELECT group_concat(pr.article || ' × ' || i.quantity, ', ') FROM order_item i
            JOIN product pr ON pr.id=i.product_id WHERE i.order_id=o.id) AS Состав
            FROM orders o JOIN pickup p ON p.id=o.pickup_id JOIN account a ON a.id=o.account_id ORDER BY o.id DESC");
    }

    private string Selected()
    {
        if (grid.CurrentRow == null) throw new ArgumentException("Выберите заказ в списке.");
        return grid.CurrentRow.Cells[0].Value.ToString();
    }

    private void Edit(string id)
    {
        OpenPage(new OrderForm(Db, id));
        Reload();
    }

    private void Remove()
    {
        string id = Selected();
        if (MessageBox.Show(this, "Удалить заказ № " + id + " со всеми позициями?", "Удаление заказа", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Db.Query("DELETE FROM orders WHERE id=?", id);
        Reload();
    }
}
