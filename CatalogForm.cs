using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal sealed class CatalogForm : Page
{
    private readonly DataGridView grid = Grid();
    private readonly TextBox search = new TextBox { Width = 180 };
    private readonly ComboBox supplier = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly ComboBox sort = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly bool admin;
    private readonly bool staff;
    private DataTable products;
    private bool refreshing;

    public CatalogForm(Database db, string role, string name) : base(db, "ВелосипедДрайв — товары")
    {
        admin = role == "Администратор";
        staff = admin || role == "Менеджер";
        var bar = Bar();
        bar.Controls.Add(new PictureBox { Image = Picture("icon.png"), Size = new Size(52, 40), SizeMode = PictureBoxSizeMode.Zoom });
        var user = Caption(name + " · " + role);
        user.ForeColor = Color.White;
        bar.Controls.Add(user);
        if (admin)
        {
            bar.Controls.Add(ActionButton("Добавить", delegate { Edit(null); }));
            bar.Controls.Add(ActionButton("Изменить", delegate { Edit(Selected()); }));
            bar.Controls.Add(ActionButton("Удалить", Remove));
        }
        if (staff) bar.Controls.Add(ActionButton("Заказы", delegate { OpenPage(new OrdersForm(Db, admin)); }));
        bar.Controls.Add(ActionButton("Выйти", Close));
        Controls.Add(grid);
        if (staff)
        {
            var filters = Bar();
            filters.BackColor = Color.White;
            filters.Controls.Add(Caption("Поиск"));
            filters.Controls.Add(search);
            filters.Controls.Add(Caption("Поставщик"));
            filters.Controls.Add(supplier);
            filters.Controls.Add(Caption("Остаток"));
            filters.Controls.Add(sort);
            sort.Items.AddRange(new object[] { "Без сортировки", "По возрастанию", "По убыванию" });
            sort.SelectedIndex = 0;
            search.TextChanged += delegate { Render(); };
            supplier.SelectedIndexChanged += delegate { Render(); };
            sort.SelectedIndexChanged += delegate { Render(); };
            Controls.Add(filters);
        }
        Controls.Add(bar);
        grid.Columns.Add(new DataGridViewImageColumn { Name = "Photo", HeaderText = "Фото", ImageLayout = DataGridViewImageCellLayout.Zoom, FillWeight = 22 });
        grid.Columns.Add("Product", "Товар");
        grid.Columns.Add("Price", "Цена, ₽");
        grid.Columns.Add("Stock", "Остаток");
        grid.Columns[2].FillWeight = 28;
        grid.Columns[3].FillWeight = 20;
        foreach (DataGridViewColumn col in grid.Columns) col.SortMode = DataGridViewColumnSortMode.NotSortable;
        grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e)
        {
            if (admin && e.RowIndex >= 0) Guard(delegate { Edit(Selected()); });
        };
        grid.RowPostPaint += delegate(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            if (grid.Rows[e.RowIndex].Selected && grid.Rows[e.RowIndex].DefaultCellStyle.SelectionBackColor != Color.Empty)
                e.Graphics.FillRectangle(Brushes.White, e.RowBounds.Left + 2, e.RowBounds.Top + 2, 3, e.RowBounds.Height - 4);
        };
        Reload();
    }

    private void Reload()
    {
        products = Db.Query("SELECT * FROM product ORDER BY id");
        if (staff)
        {
            refreshing = true;
            object old = supplier.SelectedItem;
            supplier.Items.Clear();
            supplier.Items.Add("Все поставщики");
            foreach (string item in products.Rows.Cast<DataRow>().Select(r => r["supplier"].ToString()).Distinct().OrderBy(v => v))
                supplier.Items.Add(item);
            supplier.SelectedIndex = old == null ? 0 : Math.Max(0, supplier.Items.IndexOf(old));
            refreshing = false;
        }
        Render();
    }

    private void Render()
    {
        if (refreshing || products == null) return;
        ClearPhotos();
        grid.Rows.Clear();
        var rows = products.Rows.Cast<DataRow>();
        if (staff)
        {
            string query = search.Text.Trim();
            rows = rows.Where(r => (supplier.SelectedIndex <= 0 || r["supplier"].ToString() == supplier.Text)
                && new[] { "article", "name", "brand", "category", "description", "supplier", "unit" }
                .Any(k => r[k].ToString().IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0));
            if (sort.SelectedIndex == 1) rows = rows.OrderBy(r => Convert.ToInt32(r["stock"]));
            if (sort.SelectedIndex == 2) rows = rows.OrderByDescending(r => Convert.ToInt32(r["stock"]));
        }
        foreach (DataRow row in rows)
        {
            int discount = Convert.ToInt32(row["discount"]);
            decimal price = Convert.ToDecimal(row["price_kopecks"]) / 100;
            string cost = (price * (100 - discount) / 100).ToString("N2");
            if (discount > 0) cost += "\nБез скидки: " + price.ToString("N2") + "\nСкидка: " + discount + "%";
            string text = row["category"] + " | " + row["name"] + "\nАртикул: " + row["article"]
                + "\n" + row["description"] + "\nПроизводитель: " + row["brand"] + " · Поставщик: " + row["supplier"];
            int index = grid.Rows.Add(ProductImage(row["photo"].ToString()), text, cost, row["stock"] + " " + row["unit"]);
            var view = grid.Rows[index];
            view.Tag = row["id"].ToString();
            view.MinimumHeight = 98;
            if (discount > 15)
            {
                view.DefaultCellStyle.BackColor = ColorTranslator.FromHtml("#483D8B");
                view.DefaultCellStyle.ForeColor = Color.White;
                view.DefaultCellStyle.SelectionBackColor = view.DefaultCellStyle.BackColor;
                view.DefaultCellStyle.SelectionForeColor = view.DefaultCellStyle.ForeColor;
            }
        }
    }

    private Image ProductImage(string name)
    {
        if (name.Length > 0 && name == Path.GetFileName(name))
        {
            string file = Path.Combine(ProductForm.PhotoDirectory, name);
            if (File.Exists(file))
            {
                using (Image image = Image.FromFile(file)) return new Bitmap(image);
            }
            var imageResource = Picture(name);
            if (imageResource != null) return imageResource;
        }
        return Picture("picture.png");
    }

    private void ClearPhotos()
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            var image = row.Cells[0].Value as Image;
            if (image != null) image.Dispose();
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ClearPhotos();
        base.OnFormClosed(e);
    }

    private string Selected()
    {
        if (grid.CurrentRow == null) throw new ArgumentException("Выберите товар в списке.");
        return grid.CurrentRow.Tag.ToString();
    }

    private void Edit(string id)
    {
        OpenPage(new ProductForm(Db, id));
        Reload();
    }

    private void Remove()
    {
        string id = Selected();
        if (Db.Query("SELECT 1 FROM order_item WHERE product_id=? LIMIT 1", id).Rows.Count > 0)
            throw new InvalidOperationException("Товар входит в заказ. Удаление недоступно.");
        if (MessageBox.Show(this, "Удалить выбранный товар?", "Удаление товара", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Db.Query("DELETE FROM product WHERE id=?", id);
        Reload();
    }
}
