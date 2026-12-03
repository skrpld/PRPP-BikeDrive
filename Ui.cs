using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

internal class Page : Form
{
    protected readonly Database Db;
    protected static readonly Color Accent = ColorTranslator.FromHtml("#4B0082");
    protected static readonly Color Secondary = ColorTranslator.FromHtml("#6A5ACD");
    protected Page(Database db, string title)
    {
        Db = db;
        Text = title;
        Font = new Font("Arial", 11);
        BackColor = Color.White;
        Size = new Size(980, 680);
        MinimumSize = new Size(620, 410);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }

    protected static Image Picture(string name)
    {
        using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (stream == null) return null;
            using (Image source = Image.FromStream(stream))
                return new Bitmap(source);
        }
    }

    protected FlowLayoutPanel Bar()
    {
        return new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, BackColor = Secondary, Padding = new Padding(6) };
    }

    protected Button ActionButton(string text, Action click)
    {
        var button = new Button { Text = text, AutoSize = true, BackColor = Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        button.Click += delegate { Guard(click); };
        return button;
    }

    protected void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    protected void OpenPage(Form form)
    {
        using (form) form.ShowDialog(this);
    }

    protected static Label Caption(string text)
    {
        return new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(5, 8, 12, 5) };
    }

    protected static ComboBox Choice(DataTable data)
    {
        var box = new ComboBox { BindingContext = new BindingContext(), DropDownStyle = ComboBoxStyle.DropDownList, Width = 270 };
        box.DisplayMember = data.Columns[1].ColumnName;
        box.ValueMember = data.Columns[0].ColumnName;
        box.DataSource = data;
        return box;
    }

    protected static DataGridView Grid()
    {
        return new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, RowHeadersVisible = false, MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
            DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True } };
    }
}

internal class Editor : Page
{
    protected readonly TableLayoutPanel Fields = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Padding = new Padding(14) };
    protected Editor(Database db, string title) : base(db, title)
    {
        AutoScroll = true;
        Fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(Fields);
    }

    protected void Field(string label, Control input)
    {
        int row = Fields.RowCount++;
        Fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Fields.Controls.Add(Caption(label), 0, row);
        input.Dock = DockStyle.Fill;
        Fields.Controls.Add(input, 1, row);
    }

    protected void Buttons(Action save)
    {
        var bar = Bar();
        bar.Controls.Add(ActionButton("Сохранить", save));
        bar.Controls.Add(ActionButton("Назад", Close));
        Field("", bar);
    }

    protected static string Required(TextBox box, string label)
    {
        string value = box.Text.Trim();
        if (value.Length == 0) throw new ArgumentException("Заполните поле «" + label + "».");
        return value;
    }

    protected static NumericUpDown Number(decimal maximum, int decimals)
    {
        return new NumericUpDown { Maximum = maximum, DecimalPlaces = decimals, ThousandsSeparator = true };
    }
}
