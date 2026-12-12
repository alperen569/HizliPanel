using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Search.Ranking;
using HizliPanel.Utilities;

namespace HizliPanel.Search.Providers;

/// <summary>Yerleşik komutlar + kullanıcı tanımlı komutlar (CustomCommands). Özel komutlar çalışmadan önce onay ister.</summary>
public sealed class CommandSearchProvider : ISearchProvider
{
    sealed record Cmd(string Keys, string Title, string Target, ResultKind Kind, string Desc);

    static readonly Cmd[] Builtins =
    {
        new("cmd,komut istemi", "Komut İstemi", "cmd.exe", ResultKind.Command, "Windows komut satırı"),
        new("powershell", "PowerShell", "powershell.exe", ResultKind.Command, "Windows PowerShell"),
        new("indirilenler,downloads", "İndirilenler", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), ResultKind.Folder, "İndirilenler klasörü"),
        new("masaüstü,desktop", "Masaüstü", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ResultKind.Folder, "Masaüstü klasörü"),
        new("belgelerim,belgeler,documents", "Belgeler", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), ResultKind.Folder, "Belgeler klasörü"),
        new("hesap makinesi,calc", "Hesap Makinesi", "calc.exe", ResultKind.Command, "Windows hesap makinesi"),
        new("görev yöneticisi,taskmgr", "Görev Yöneticisi", "taskmgr.exe", ResultKind.Command, "Çalışan işlemleri yönet"),
        new("ayarlar,settings", "Windows Ayarları", "ms-settings:", ResultKind.Command, "Windows ayarlarını aç"),
        new("denetim masası,control", "Denetim Masası", "control.exe", ResultKind.Command, "Klasik denetim masası"),
        new("not defteri,notepad", "Not Defteri", "notepad.exe", ResultKind.Command, "Metin düzenleyici"),
    };

    public string Name => "Komutlar";
    public bool Supports(SearchCategory c) => c == SearchCategory.All || c == SearchCategory.Commands;

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct) =>
        Task.Run<IReadOnlyList<SearchResult>>(() =>
        {
            var nq = TextUtil.Norm(query);
            var list = new List<SearchResult>();
            foreach (var c in Builtins)
            {
                double best = Ranker.MatchNorm(TextUtil.Norm(c.Title), nq);
                foreach (var k in c.Keys.Split(',')) best = Math.Max(best, Ranker.MatchNorm(TextUtil.Norm(k), nq));
                if (best <= 0) continue;
                if (c.Kind == ResultKind.Folder && !Directory.Exists(c.Target)) continue;
                list.Add(new SearchResult { Title = c.Title, Description = c.Desc, Target = c.Target, Kind = c.Kind, Category = SearchCategory.Commands, Score = best + 10 });
            }
            foreach (var row in Db.Query("SELECT Keyword, Title, Target, Arguments FROM CustomCommands", r =>
                         (K: r.GetString(0), T: r.IsDBNull(1) ? "" : r.GetString(1), P: r.GetString(2), A: r.IsDBNull(3) ? null : r.GetString(3))))
            {
                double best = Math.Max(Ranker.MatchNorm(TextUtil.Norm(row.K), nq), Ranker.MatchNorm(TextUtil.Norm(row.T), nq));
                if (best <= 0) continue;
                list.Add(new SearchResult
                {
                    Title = string.IsNullOrWhiteSpace(row.T) ? row.K : row.T,
                    Description = "Özel komut · " + row.P + (string.IsNullOrWhiteSpace(row.A) ? "" : " " + row.A),
                    Target = row.P, Arguments = row.A, Kind = ResultKind.Command,
                    Category = SearchCategory.Commands, Score = best + 10, Tag = "custom"
                });
            }
            return list;
        }, ct);
}
