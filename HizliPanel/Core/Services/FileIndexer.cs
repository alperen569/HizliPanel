using HizliPanel.Database;
using HizliPanel.Utilities;
using Microsoft.Data.Sqlite;

namespace HizliPanel.Services;

/// <summary>
/// Kullanıcının seçtiği klasörleri SQLite'a indeksler. Yalnızca kullanıcı başlatınca çalışır, düşük öncelikli
/// tek iş parçacığı kullanır, durdurulabilir; tamamlanan kökler kaydedilir (devam et = tamamlanmayanlardan sürdür).
/// FileSystemWatcher yalnızca tamamlanmış kökler için, istenirse çalışır.
/// </summary>
public static class FileIndexer
{
    const long MaxEntries = 300_000;
    static readonly HashSet<string> SkipNames = new(StringComparer.OrdinalIgnoreCase)
        { "node_modules", ".git", "$RECYCLE.BIN", "System Volume Information", "AppData" };

    static Thread _thread;
    static volatile bool _stop;
    static readonly List<FileSystemWatcher> Watchers = new();
    static readonly object WL = new();

    public static event Action<string> StatusChanged;
    public static bool IsRunning => _thread != null && _thread.IsAlive;
    public static string LastStatus { get; private set; } = "Hazır";

    static void Report(string s) { LastStatus = s; StatusChanged?.Invoke(s); }

    public static void Start(bool rebuild)
    {
        if (IsRunning) return;
        _stop = false;
        var roots = AppSettings.IndexFolders;
        var excl = AppSettings.ExcludedFolders;
        _thread = new Thread(() => Run(roots, excl, rebuild))
        { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "HizliPanel-Indexer" };
        _thread.Start();
    }

    public static void Stop() { _stop = true; }

    public static void Clear()
    {
        Stop(); StopWatchers();
        AppSettings.IndexDoneRoots = new HashSet<string>();
        Db.Exec("DELETE FROM FileIndex");
        Report("İndeks temizlendi");
    }

    static void Run(string[] roots, string[] excl, bool rebuild)
    {
        try
        {
            StopWatchers();
            var done = rebuild ? new HashSet<string>(StringComparer.OrdinalIgnoreCase) : AppSettings.IndexDoneRoots;
            if (rebuild) { Db.Exec("DELETE FROM FileIndex"); AppSettings.IndexDoneRoots = done; }
            long total = 0;
            bool hitLimit = false;
            foreach (var root in roots)
            {
                if (_stop) break;
                if (!Directory.Exists(root) || done.Contains(root)) continue;
                Db.Exec("DELETE FROM FileIndex WHERE Root=@r", ("@r", root));
                total += ScanRoot(root, excl, total, ref hitLimit);
                if (hitLimit) break;
                if (!_stop && !hitLimit) { done.Add(root); AppSettings.IndexDoneRoots = done; }
            }
            var count = Db.Scalar<long>("SELECT COUNT(*) FROM FileIndex", 0);
            Report(_stop ? $"Durduruldu ({count:N0} kayıt)" : hitLimit ? $"Sınıra ulaşıldı ({count:N0} kayıt)" : $"Tamamlandı ({count:N0} kayıt)");
            if (!_stop) StartWatchers();
        }
        catch (Exception ex) { Log.Error(ex, "indexer"); Report("Hata: " + ex.Message); }
    }

    static long ScanRoot(string root, string[] excl, long already, ref bool hitLimit)
    {
        long n = 0;
        using var c = Db.Open();
        var tx = c.BeginTransaction();
        var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT OR REPLACE INTO FileIndex(Path, Name, NameNorm, IsFolder, Root) VALUES(@p,@n,@nn,@f,@r)";
        var pp = cmd.Parameters.Add("@p", SqliteType.Text);
        var pn = cmd.Parameters.Add("@n", SqliteType.Text);
        var pnn = cmd.Parameters.Add("@nn", SqliteType.Text);
        var pf = cmd.Parameters.Add("@f", SqliteType.Integer);
        var pr = cmd.Parameters.Add("@r", SqliteType.Text);
        pr.Value = root;

        var opt = new EnumerationOptions
        {
            IgnoreInaccessible = true, RecurseSubdirectories = false, ReturnSpecialDirectories = false,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint
        };
        var stack = new Stack<string>();
        stack.Push(root);
        int batch = 0;
        while (stack.Count > 0 && !_stop)
        {
            var dir = stack.Pop();
            try
            {
                foreach (var fi in new DirectoryInfo(dir).EnumerateFileSystemInfos("*", opt))
                {
                    if (_stop) break;
                    bool isDir = (fi.Attributes & FileAttributes.Directory) != 0;
                    if (isDir)
                    {
                        if (SkipNames.Contains(fi.Name) || IsExcluded(fi.FullName, excl)) continue;
                        stack.Push(fi.FullName);
                    }
                    pp.Value = fi.FullName; pn.Value = fi.Name; pnn.Value = TextUtil.Norm(fi.Name); pf.Value = isDir ? 1 : 0;
                    cmd.ExecuteNonQuery();
                    n++;
                    if (already + n >= MaxEntries) { hitLimit = true; _stop = true; break; }
                    if (++batch >= 2000)
                    {
                        tx.Commit(); tx.Dispose();
                        tx = c.BeginTransaction(); cmd.Transaction = tx;
                        batch = 0;
                        Report($"İndeksleniyor… {already + n:N0} kayıt");
                        Thread.Sleep(5); // CPU'yu rahat bırak
                    }
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { /* erişim izni yoksa atla */ }
        }
        tx.Commit(); tx.Dispose();
        if (hitLimit) _stop = false; // sınır durumunda döngü bitti; durum Run'da raporlanır
        return n;
    }

    public static bool IsExcluded(string path, string[] excl)
    {
        foreach (var e0 in excl)
        {
            var e = e0.TrimEnd('\\');
            if (e.Length == 0) continue;
            if (path.Equals(e, StringComparison.OrdinalIgnoreCase) || path.StartsWith(e + "\\", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    // ---- FileSystemWatcher ----
    public static void StartWatchers()
    {
        StopWatchers();
        if (!AppSettings.IndexWatch) return;
        var done = AppSettings.IndexDoneRoots;
        var excl = AppSettings.ExcludedFolders;
        lock (WL)
            foreach (var root in AppSettings.IndexFolders)
            {
                if (!done.Contains(root) || !Directory.Exists(root)) continue;
                try
                {
                    var w = new FileSystemWatcher(root)
                    {
                        IncludeSubdirectories = true, InternalBufferSize = 32768,
                        NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName
                    };
                    var r = root;
                    w.Created += (s, e) => Safe(() => Upsert(e.FullPath, r, excl));
                    w.Deleted += (s, e) => Safe(() => Remove(e.FullPath));
                    w.Renamed += (s, e) => Safe(() => { Rename(e.OldFullPath, e.FullPath); Upsert(e.FullPath, r, excl); });
                    w.Error += (s, e) => Log.Error(e.GetException(), "watcher");
                    w.EnableRaisingEvents = true;
                    Watchers.Add(w);
                }
                catch (Exception ex) { Log.Error(ex, "watcher-start"); }
            }
    }

    public static void StopWatchers()
    {
        lock (WL)
        {
            foreach (var w in Watchers) { w.EnableRaisingEvents = false; w.Dispose(); }
            Watchers.Clear();
        }
    }

    static void Safe(Action a) { try { a(); } catch (Exception ex) { Log.Error(ex, "watcher-event"); } }

    static void Upsert(string path, string root, string[] excl)
    {
        if (IsExcluded(path, excl)) return;
        var name = Path.GetFileName(path);
        if (name.Length == 0 || SkipNames.Contains(name)) return;
        bool isDir = Directory.Exists(path);
        if (!isDir && !File.Exists(path)) return;
        Db.Exec("INSERT OR REPLACE INTO FileIndex(Path, Name, NameNorm, IsFolder, Root) VALUES(@p,@n,@nn,@f,@r)",
            ("@p", path), ("@n", name), ("@nn", TextUtil.Norm(name)), ("@f", isDir ? 1 : 0), ("@r", root));
    }

    static void Remove(string path) =>
        Db.Exec("DELETE FROM FileIndex WHERE Path=@p OR Path LIKE @c ESCAPE '\\'",
            ("@p", path), ("@c", TextUtil.EscapeLike(path + "\\") + "%"));

    static void Rename(string oldPath, string newPath)
    {
        // Klasör yeniden adlandırıldıysa alt kayıtların yolunu güncelle
        Db.Exec("UPDATE FileIndex SET Path = @n || substr(Path, @l) WHERE Path LIKE @c ESCAPE '\\'",
            ("@n", newPath), ("@l", oldPath.Length + 1), ("@c", TextUtil.EscapeLike(oldPath + "\\") + "%"));
        Db.Exec("DELETE FROM FileIndex WHERE Path=@p", ("@p", oldPath));
    }
}
