using System.Data;
using Microsoft.Data.Sqlite;

namespace HizliPanel.Database;

/// <summary>SQLite erişimi. Tüm sorgular parametrelidir. Şema PRAGMA user_version ile sürümlenir.</summary>
public static class Db
{
    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HizliPanel");
    public static readonly string FilePath = Path.Combine(Dir, "hizlipanel.db");
    public const int SchemaVersion = 1;
    public static bool WasRecovered { get; private set; }

    static readonly string ConnStr = new SqliteConnectionStringBuilder
    {
        DataSource = FilePath,
        Pooling = true
    }.ToString();

    public static SqliteConnection Open()
    {
        var c = new SqliteConnection(ConnStr);
        c.Open();
        return c;
    }

    public static void Init()
    {
        Directory.CreateDirectory(Dir);
        try { Migrate(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 11 || ex.SqliteErrorCode == 26)
        {
            // SQLITE_CORRUPT / SQLITE_NOTADB: bozuk dosyayı yedekle, yeni veritabanı oluştur.
            Log.Error(ex, "db-corrupt");
            SqliteConnection.ClearAllPools();
            var bak = FilePath + ".bozuk-" + DateTime.Now.ToString("yyyyMMddHHmmss");
            File.Move(FilePath, bak);
            foreach (var ext in new[] { "-wal", "-shm" })
                try { File.Delete(FilePath + ext); } catch { }
            WasRecovered = true;
            Migrate();
        }
    }

    static void Migrate()
    {
        using var c = Open();
        using (var cmd = c.CreateCommand()) { cmd.CommandText = "PRAGMA journal_mode=WAL;"; cmd.ExecuteScalar(); }
        long v;
        using (var cmd = c.CreateCommand()) { cmd.CommandText = "PRAGMA user_version;"; v = Convert.ToInt64(cmd.ExecuteScalar()); }

        if (v < 1)
        {
            using var tx = c.BeginTransaction();
            using var cmd = c.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Settings (Key TEXT PRIMARY KEY, Value TEXT);
CREATE TABLE IF NOT EXISTS Notes (Id INTEGER PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, Body TEXT NOT NULL DEFAULT '', IsFavorite INTEGER NOT NULL DEFAULT 0, Created TEXT, Updated TEXT);
CREATE TABLE IF NOT EXISTS Favorites (Kind TEXT NOT NULL, Target TEXT NOT NULL, Title TEXT, Description TEXT, Category INTEGER, PRIMARY KEY (Kind, Target));
CREATE TABLE IF NOT EXISTS SearchHistory (Id INTEGER PRIMARY KEY AUTOINCREMENT, Query TEXT NOT NULL, Ts TEXT);
CREATE TABLE IF NOT EXISTS ClipboardHistory (Id INTEGER PRIMARY KEY AUTOINCREMENT, Text TEXT NOT NULL, Ts TEXT);
CREATE TABLE IF NOT EXISTS CustomCommands (Id INTEGER PRIMARY KEY AUTOINCREMENT, Keyword TEXT NOT NULL UNIQUE, Title TEXT, Target TEXT NOT NULL, Arguments TEXT);
CREATE TABLE IF NOT EXISTS FileIndex (Path TEXT PRIMARY KEY, Name TEXT NOT NULL, NameNorm TEXT NOT NULL, IsFolder INTEGER NOT NULL, Root TEXT);
CREATE INDEX IF NOT EXISTS IX_FileIndex_Root ON FileIndex(Root);
CREATE TABLE IF NOT EXISTS ApplicationCache (Path TEXT PRIMARY KEY, Name TEXT NOT NULL, Description TEXT, Source TEXT);
CREATE TABLE IF NOT EXISTS Usage (Kind TEXT NOT NULL, Target TEXT NOT NULL, Title TEXT, Description TEXT, Category INTEGER, Count INTEGER NOT NULL DEFAULT 0, LastUsed TEXT, PRIMARY KEY (Kind, Target));
PRAGMA user_version = 1;";
            cmd.ExecuteNonQuery();
            tx.Commit();
        }
        // Gelecek sürümler: if (v < 2) { ... ALTER TABLE ...; PRAGMA user_version = 2; }  (mevcut veri korunur)
    }

    static void Bind(SqliteCommand cmd, (string, object)[] p)
    {
        foreach (var (n, v) in p) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
    }

    public static int Exec(string sql, params (string, object)[] p)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        Bind(cmd, p);
        return cmd.ExecuteNonQuery();
    }

    public static List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params (string, object)[] p)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        Bind(cmd, p);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }

    public static T Scalar<T>(string sql, T def, params (string, object)[] p)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        Bind(cmd, p);
        var o = cmd.ExecuteScalar();
        return o == null || o is DBNull ? def : (T)Convert.ChangeType(o, typeof(T));
    }

    public static DataTable Table(string sql, params (string, object)[] p)
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        Bind(cmd, p);
        using var r = cmd.ExecuteReader();
        var dt = new DataTable();
        dt.Load(r);
        return dt;
    }

    public static void Backup(string targetPath)
    {
        if (File.Exists(targetPath)) File.Delete(targetPath);
        Exec("VACUUM INTO @p", ("@p", targetPath));
    }
}
