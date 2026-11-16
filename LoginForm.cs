using System;
using System.Data;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;

internal sealed class LoginForm : Editor
{
    private readonly TextBox login = new TextBox();
    private readonly TextBox password = new TextBox { UseSystemPasswordChar = true };

    public LoginForm(Database db) : base(db, "ВелосипедДрайв — вход")
    {
        Size = new Size(640, 430);
        Field("ВелосипедДрайв", new PictureBox { Image = Picture("icon.png"), Height = 94, SizeMode = PictureBoxSizeMode.Zoom });
        Field("Логин", login);
        Field("Пароль", password);
        var enter = ActionButton("Войти", SignIn);
        var bar = Bar();
        bar.Controls.Add(enter);
        bar.Controls.Add(ActionButton("Войти как гость", delegate { ShowCatalog("Гость", "Гость"); }));
        Field("", bar);
        AcceptButton = enter;
    }

    internal static bool Verify(string password, string salt, string expected)
    {
        byte[] bytes = new byte[salt.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(salt.Substring(i * 2, 2), 16);
        using (var hash = new Rfc2898DeriveBytes(password, bytes, 100000, HashAlgorithmName.SHA256))
        {
            string actual = BitConverter.ToString(hash.GetBytes(32)).Replace("-", "").ToLowerInvariant();
            return actual == expected;
        }
    }

    private void SignIn()
    {
        var users = Db.Query("SELECT * FROM account WHERE login=?", login.Text.Trim());
        if (users.Rows.Count == 1)
        {
            DataRow user = users.Rows[0];
            if (Verify(password.Text, user["salt"].ToString(), user["hash"].ToString()))
            {
                ShowCatalog(user["role"].ToString(), user["name"].ToString());
                return;
            }
        }
        password.Clear();
        password.Focus();
        throw new ArgumentException("Проверьте логин и пароль и повторите вход.");
    }

    private void ShowCatalog(string role, string name)
    {
        password.Clear();
        using (var catalog = new CatalogForm(Db, role, name))
        {
            Hide();
            try { catalog.ShowDialog(); }
            finally { Show(); }
        }
    }
}
