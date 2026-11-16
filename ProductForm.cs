using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

internal sealed class ProductForm : Editor
{
    internal static readonly string PhotoDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BikeDrive", "Photos");
    private readonly string id;
    private readonly Dictionary<string, TextBox> text = new Dictionary<string, TextBox>();
    private readonly NumericUpDown price = Number(9999999999m, 2);
    private readonly NumericUpDown discount = Number(100, 0);
    private readonly NumericUpDown stock = Number(int.MaxValue, 0);
    private readonly Label photoLabel = Caption("");
    private string photo = "";
    private string source;

    public ProductForm(Database db, string productId) : base(db, productId == null ? "Добавление товара" : "Редактирование товара")
    {
        id = productId;
        AddText("article", "Артикул");
        AddText("name", "Наименование");
        AddText("unit", "Единица измерения");
        AddText("supplier", "Поставщик");
        AddText("brand", "Производитель");
        AddText("category", "Категория");
        AddText("description", "Описание");
        text["description"].Multiline = true;
        text["description"].Height = 60;
        text["unit"].Text = "шт.";
        Field("Цена, ₽", price);
        Field("Скидка, %", discount);
        Field("Остаток", stock);
        var photos = Bar();
        photos.Controls.Add(ActionButton("Выбрать фото", SelectPhoto));
        photos.Controls.Add(ActionButton("Убрать фото", delegate { source = null; photo = ""; photoLabel.Text = "Без фото"; }));
        photos.Controls.Add(photoLabel);
        Field("Фото", photos);
        Buttons(Save);
        if (id == null) return;
        var row = db.Query("SELECT * FROM product WHERE id=?", id).Rows[0];
        foreach (var pair in text) pair.Value.Text = row[pair.Key].ToString();
        price.Value = Convert.ToDecimal(row["price_kopecks"]) / 100;
        discount.Value = Convert.ToDecimal(row["discount"]);
        stock.Value = Convert.ToDecimal(row["stock"]);
        photo = row["photo"].ToString();
        photoLabel.Text = photo;
    }

    private void AddText(string key, string label)
    {
        text[key] = new TextBox { AccessibleName = label };
        Field(label, text[key]);
    }

    private void SelectPhoto()
    {
        using (var dialog = new OpenFileDialog { Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp" })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            using (var image = Image.FromFile(dialog.FileName))
                photoLabel.Text = Path.GetFileName(dialog.FileName);
            source = dialog.FileName;
        }
    }

    private void Save()
    {
        foreach (var pair in text)
            if (pair.Key != "description") Required(pair.Value, pair.Value.AccessibleName);
        string code = text["article"].Text.Trim();
        if (Db.Query("SELECT id FROM product WHERE article=? AND id<>?", code, id ?? "-1").Rows.Count > 0)
            throw new ArgumentException("Артикул уже занят. Введите другой артикул.");
        string saved = photo;
        if (source != null)
        {
            Directory.CreateDirectory(PhotoDirectory);
            saved = Guid.NewGuid().ToString("N") + ".png";
            using (var image = Image.FromFile(source)) image.Save(Path.Combine(PhotoDirectory, saved), ImageFormat.Png);
        }
        var args = new List<object> { code, text["name"].Text.Trim(), text["unit"].Text.Trim(), Convert.ToInt64(price.Value * 100),
            text["supplier"].Text.Trim(), text["brand"].Text.Trim(), text["category"].Text.Trim(), discount.Value, stock.Value,
            text["description"].Text.Trim(), saved };
        try
        {
            if (id == null)
                Db.Query("INSERT INTO product(article,name,unit,price_kopecks,supplier,brand,category,discount,stock,description,photo) VALUES(?,?,?,?,?,?,?,?,?,?,?)", args.ToArray());
            else
            {
                args.Add(id);
                Db.Query("UPDATE product SET article=?,name=?,unit=?,price_kopecks=?,supplier=?,brand=?,category=?,discount=?,stock=?,description=?,photo=? WHERE id=?", args.ToArray());
            }
        }
        catch
        {
            if (source != null) File.Delete(Path.Combine(PhotoDirectory, saved));
            throw;
        }
        Close();
    }
}
