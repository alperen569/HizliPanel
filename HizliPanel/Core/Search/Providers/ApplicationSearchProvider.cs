using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Search.Ranking;
using HizliPanel.Services;
using HizliPanel.Utilities;
using Microsoft.Win32;

namespace HizliPanel.Search.Providers;

/// <summary>Başlat menüsü kısayolları (.lnk/.url/.appref-ms) + App Paths kayıtları. Liste SQLite'ta önbelleklenir.</summary>
public sealed class ApplicationSearchProvider : ISearchProvider
{
    sealed record AppEntry(string Name, string Norm, string Path, string Desc);

    List<AppEntry> _apps;
    readonly object _gate = new();

    public string Name => "Uygulamalar";
    public bool Supports(SearchCategory c) => c == SearchCategory.All || c == SearchCategory.Apps;
    public int Count { get { lock (_gate) return _apps?.Count ?? 0; } }

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct) =>
        Task.Run<IReadOnlyList<SearchResult>>(() =>
        {
            var apps = GetApps();
            var nq = TextUtil.Norm(query);
            var list = new List<SearchResult>();
            foreach (var a in apps)
            {
                var s = Ranker.MatchNorm(a.Norm, nq);
                if (s <= 0) continue;
                list.Add(new SearchResult { Title = a.Name, Description = a.Desc, Target = a.Path, Kind = ResultKind.App, Category = SearchCategory.Apps, Score = s + 5 });
            }
            return list.OrderByDescending(r => r.Score).Take(limit).ToList();
        }, ct);

    List<AppEntry> GetApps()
    {
        lock (_gate)
        {
            if (_apps != null) return _apps;
            _apps = Db.Query("SELECT Name, Path, Description FROM ApplicationCache",
                r => new AppEntry(r.GetString(0), TextUtil.Norm(r.GetString(0)), r.GetString(1), r.IsDBNull(2) ? "" : r.GetString(2)));
            if (_apps.Count == 0) { _apps = Scan(); Save(_apps); }
            else if (DateTime.UtcNow.Ticks - AppSettings.AppScanTicks > TimeSpan.FromDays(1).Ticks)
                ThreadPool.QueueUserWorkItem(_ => Refresh());
            return _apps;
        }
    }

    /// <summary>Listeyi yeniden tarar (arka plan iş parçacığında çağrılabilir).</summary>
    public void Refresh()
    {
        try
        {
            var list = Scan();
            Save(list);
            lock (_gate) _apps = list;
        }
        catch (Exception ex) { Log.Error(ex, "app-refresh"); }
    }

    static List<AppEntry> Scan()
    {
        var result = new List<AppEntry>();
        var seen = new HashSet<string>();
        var dirs = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            Environment.GetFolderPath(Environment.SpecialFolder.Programs)
        }.Where(d => !string.IsNullOrEmpty(d) && Directory.Exists(d)).Distinct();

        var opt = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var d in dirs)
        {
            foreach (var f in Directory.EnumerateFiles(d, "*.*", opt))
            {
                var ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".lnk" && ext != ".url" && ext != ".appref-ms") continue;
                var name = Path.GetFileNameWithoutExtension(f);
                var norm = TextUtil.Norm(name);
                if (norm.Contains("uninstall") || norm.Contains("kaldir") || norm.Contains("readme")) continue;
                if (!seen.Add(norm)) continue;
                result.Add(new AppEntry(name, norm, f, "Uygulama"));
            }
        }

        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths");
            if (k != null)
                foreach (var sub in k.GetSubKeyNames())
                {
                    if (!sub.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                    using var sk = k.OpenSubKey(sub);
                    var p = (sk?.GetValue("") as string)?.Trim('"');
                    if (string.IsNullOrEmpty(p) || !File.Exists(p)) continue;
                    var name = sub.Substring(0, sub.Length - 4);
                    var norm = TextUtil.Norm(name);
                    if (norm.Length < 2 || result.Any(a => a.Norm.Contains(norm))) continue;
                    seen.Add(norm);
                    result.Add(new AppEntry(name, norm, p, "Uygulama · " + p));
                }
        }
        catch (Exception ex) { Log.Error(ex, "app-paths"); }
        return result;
    }

    static void Save(List<AppEntry> list)
    {
        using var c = Db.Open();
        using var tx = c.BeginTransaction();
        using (var del = c.CreateCommand()) { del.Transaction = tx; del.CommandText = "DELETE FROM ApplicationCache"; del.ExecuteNonQuery(); }
        using var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT OR REPLACE INTO ApplicationCache(Path, Name, Description, Source) VALUES(@p,@n,@d,'scan')";
        var pp = cmd.Parameters.Add("@p", Microsoft.Data.Sqlite.SqliteType.Text);
        var pn = cmd.Parameters.Add("@n", Microsoft.Data.Sqlite.SqliteType.Text);
        var pd = cmd.Parameters.Add("@d", Microsoft.Data.Sqlite.SqliteType.Text);
        foreach (var a in list) { pp.Value = a.Path; pn.Value = a.Name; pd.Value = a.Desc; cmd.ExecuteNonQuery(); }
        tx.Commit();
        AppSettings.AppScanTicks = DateTime.UtcNow.Ticks;
    }
}
