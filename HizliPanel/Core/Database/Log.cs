namespace HizliPanel.Database;

/// <summary>Basit dosya günlüğü. Yalnızca hata türü/mesajı yazar; arama sorguları ve içerik yazılmaz.</summary>
public static class Log
{
    static readonly object L = new();
    public static void Error(Exception ex, string context = null)
    {
        try
        {
            lock (L)
            {
                Directory.CreateDirectory(Db.Dir);
                var p = Path.Combine(Db.Dir, "log.txt");
                var fi = new FileInfo(p);
                if (fi.Exists && fi.Length > 256 * 1024) fi.Delete();
                File.AppendAllText(p, $"{DateTime.Now:s} [{context}] {ex.GetType().Name}: {ex.Message}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
