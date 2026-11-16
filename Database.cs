using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

internal sealed class Database : IDisposable
{
    private const string Library = "winsqlite3.dll";
    private IntPtr handle;
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int sqlite3_open16(string path, out IntPtr db);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_close(IntPtr db);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int sqlite3_prepare16_v2(IntPtr db, string sql, int length, out IntPtr statement, IntPtr tail);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int sqlite3_bind_text16(IntPtr statement, int index, string value, int length, IntPtr destructor);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_step(IntPtr statement);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_finalize(IntPtr statement);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_column_count(IntPtr statement);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_column_name16(IntPtr statement, int column);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_column_text16(IntPtr statement, int column);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern long sqlite3_last_insert_rowid(IntPtr db);

    public Database(string path)
    {
        if (sqlite3_open16(path, out handle) != 0)
        {
            Dispose();
            throw new InvalidOperationException("Не удалось открыть базу. Проверьте права на папку с данными.");
        }
        Query("PRAGMA foreign_keys=ON");
        Query("PRAGMA busy_timeout=3000");
    }

    public static Database Open()
    {
        var app = Assembly.GetExecutingAssembly();
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), app.GetName().Name);
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "catalog.db");
        if (!File.Exists(path))
        {
            string temp = Path.Combine(dir, Path.GetRandomFileName());
            try
            {
                using (var source = app.GetManifestResourceStream("initial.db"))
                using (var file = File.Create(temp))
                    source.CopyTo(file);
                try { File.Move(temp, path); }
                catch (IOException) { if (!File.Exists(path)) throw; }
            }
            finally { File.Delete(temp); }
        }
        return new Database(path);
    }

    public DataTable Query(string sql, params object[] args)
    {
        IntPtr statement;
        Check(sqlite3_prepare16_v2(handle, sql, -1, out statement, IntPtr.Zero));
        try
        {
            for (int i = 0; i < args.Length; i++)
            {
                string value = args[i] == null ? null : Convert.ToString(args[i], CultureInfo.InvariantCulture);
                Check(sqlite3_bind_text16(statement, i + 1, value, -1, new IntPtr(-1)));
            }
            var table = new DataTable();
            int count = sqlite3_column_count(statement);
            for (int i = 0; i < count; i++)
                table.Columns.Add(Marshal.PtrToStringUni(sqlite3_column_name16(statement, i)));
            int rc;
            while ((rc = sqlite3_step(statement)) == 100)
            {
                DataRow row = table.NewRow();
                for (int i = 0; i < count; i++)
                    row[i] = (object)Marshal.PtrToStringUni(sqlite3_column_text16(statement, i)) ?? DBNull.Value;
                table.Rows.Add(row);
            }
            if (rc != 101) Check(rc);
            return table;
        }
        finally { sqlite3_finalize(statement); }
    }

    private static void Check(int code)
    {
        if (code == 0) return;
        if ((code & 255) == 19)
            throw new InvalidOperationException("Проверьте уникальность и допустимые значения полей. Связанные записи должны существовать.");
        throw new InvalidOperationException("Ошибка базы данных (" + code + "). Проверьте доступ к файлу и повторите действие.");
    }

    public long LastId { get { return sqlite3_last_insert_rowid(handle); } }

    public void Dispose()
    {
        if (handle == IntPtr.Zero) return;
        sqlite3_close(handle);
        handle = IntPtr.Zero;
    }
}
