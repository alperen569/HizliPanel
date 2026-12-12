using System.Globalization;
using HizliPanel.Database;
using HizliPanel.Models;

namespace HizliPanel.Services;

/// <summary>Son kullanılanlar, kullanım sıklığı, favoriler ve arama geçmişi (tamamen yerel).</summary>
public static class UsageService
{
    static Dictionary<string, (int Count, DateTime Last)> _usage;
    static HashSet<string> _fav;
    static readonly object L = new();

    public static string KeyOf(SearchResult r) => r.Kind + ":" + r.Target;

    static bool Tracks(SearchResult r) =>
        r.Kind is ResultKind.App or ResultKind.File or ResultKind.Folder or ResultKind.Command
        || (r.Kind == ResultKind.Note);

    static void Ensure()
    {
        if (_usage != null) return;
        lock (L)
        {
            if (_usage != null) return;
            var fav = new HashSet<string>(Db.Query("SELECT Kind, Target FROM Favorites", r => r.GetString(0) + ":" + r.GetString(1)));
            var u = new Dictionary<string, (int, DateTime)>();
            foreach (var x in Db.Query("SELECT Kind, Target, Count, LastUsed FROM Usage",
                         r => (Key: r.GetString(0) + ":" + r.GetString(1), Count: r.GetInt32(2),
                               Last: DateTime.TryParse(r.IsDBNull(3) ? null : r.GetString(3), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d : DateTime.MinValue)))
                u[x.Key] = (x.Count, x.Last);
            _fav = fav;
            _usage = u;
        }
    }

    public static void Reload() { lock (L) { _usage = null; _fav = null; } }

    public static bool IsFavorite(SearchResult r) { Ensure(); lock (L) return _fav.Contains(KeyOf(r)); }

    public static double Boost(SearchResult r)
    {
        Ensure();
        double b = 0;
        lock (L)
        {
            if (_usage.TryGetValue(KeyOf(r), out var u))
            {
                b += Math.Min(20, u.Count * 3);
                if ((DateTime.UtcNow - u.Last).TotalDays < 7) b += 5;
            }
            if (_fav.Contains(KeyOf(r))) b += 15;
        }
        return b;
    }

    public static void Record(SearchResult r)
    {
        if (!Tracks(r)) return;
        Ensure();
        var now = DateTime.UtcNow;
        lock (L)
        {
            var k = KeyOf(r);
            _usage[k] = _usage.TryGetValue(k, out var u) ? (u.Count + 1, now) : (1, now);
        }
        try
        {
            Db.Exec(@"INSERT INTO Usage(Kind, Target, Title, Description, Category, Count, LastUsed) VALUES(@k,@t,@ti,@d,@c,1,@ts)
                      ON CONFLICT(Kind, Target) DO UPDATE SET Count = Count + 1, LastUsed = @ts, Title = @ti",
                ("@k", r.Kind.ToString()), ("@t", r.Target), ("@ti", r.Title), ("@d", r.Description), ("@c", (int)r.Category), ("@ts", now.ToString("o")));
        }
        catch (Exception ex) { Log.Error(ex, "usage-record"); }
    }

    public static bool ToggleFavorite(SearchResult r)
    {
        Ensure();
        var k = KeyOf(r);
        bool nowFav;
        lock (L) nowFav = !_fav.Contains(k);
        try
        {
            if (nowFav)
                Db.Exec("INSERT OR REPLACE INTO Favorites(Kind, Target, Title, Description, Category) VALUES(@k,@t,@ti,@d,@c)",
                    ("@k", r.Kind.ToString()), ("@t", r.Target), ("@ti", r.Title), ("@d", r.Description), ("@c", (int)r.Category));
            else
                Db.Exec("DELETE FROM Favorites WHERE Kind=@k AND Target=@t", ("@k", r.Kind.ToString()), ("@t", r.Target));
        }
        catch (Exception ex) { Log.Error(ex, "fav-toggle"); return r.IsFavorite; }
        lock (L) { if (nowFav) _fav.Add(k); else _fav.Remove(k); }
        r.IsFavorite = nowFav;
        return nowFav;
    }

    /// <summary>Boş sorguda gösterilen liste: önce favoriler, sonra son kullanılanlar.</summary>
    public static List<SearchResult> GetStartList(SearchCategory cat, int limit)
    {
        var list = new List<SearchResult>();
        var seen = new HashSet<string>();
        try
        {
            foreach (var r in Db.Query("SELECT Kind, Target, Title, Description, Category FROM Favorites", Map))
            { r.IsFavorite = true; r.Score = 100; if (Accept(r, cat) && seen.Add(KeyOf(r))) list.Add(r); }
            foreach (var r in Db.Query("SELECT Kind, Target, Title, Description, Category, LastUsed FROM Usage ORDER BY LastUsed DESC LIMIT 40", Map))
            { r.Score = 50; if (Accept(r, cat) && seen.Add(KeyOf(r))) list.Add(r); }
        }
        catch (Exception ex) { Log.Error(ex, "start-list"); }
        return list.Take(limit).ToList();
    }

    static bool Accept(SearchResult r, SearchCategory cat) => cat == SearchCategory.All || r.Category == cat;

    static SearchResult Map(Microsoft.Data.Sqlite.SqliteDataReader r) => new()
    {
        Kind = Enum.TryParse<ResultKind>(r.GetString(0), out var k) ? k : ResultKind.File,
        Target = r.GetString(1),
        Title = r.IsDBNull(2) ? r.GetString(1) : r.GetString(2),
        Description = r.IsDBNull(3) ? "" : r.GetString(3),
        Category = r.IsDBNull(4) ? SearchCategory.All : (SearchCategory)r.GetInt32(4)
    };

    public static void AddQuery(string q)
    {
        q = (q ?? "").Trim();
        if (q.Length < 2) return;
        try
        {
            var last = Db.Scalar<string>("SELECT Query FROM SearchHistory ORDER BY Id DESC LIMIT 1", null);
            if (last == q) return;
            Db.Exec("INSERT INTO SearchHistory(Query, Ts) VALUES(@q, @t)", ("@q", q), ("@t", DateTime.Now.ToString("s")));
            Db.Exec("DELETE FROM SearchHistory WHERE Id NOT IN (SELECT Id FROM SearchHistory ORDER BY Id DESC LIMIT 500)");
        }
        catch (Exception ex) { Log.Error(ex, "add-query"); }
    }
}
