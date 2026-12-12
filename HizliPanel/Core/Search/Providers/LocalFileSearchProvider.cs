using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Search.Ranking;
using HizliPanel.Utilities;

namespace HizliPanel.Search.Providers;

/// <summary>Everything yokken devreye giren yerel arama: SQLite FileIndex tablosu (kullanıcının seçtiği klasörler).</summary>
public sealed class LocalFileSearchProvider : ISearchProvider
{
    readonly EverythingSearchProvider _everything;
    public LocalFileSearchProvider(EverythingSearchProvider everything) { _everything = everything; }

    public string Name => "Yerel dosya araması";
    public bool Supports(SearchCategory c) =>
        (c is SearchCategory.All or SearchCategory.Files or SearchCategory.Folders) && !_everything.IsAvailable;

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct) =>
        Task.Run<IReadOnlyList<SearchResult>>(() =>
        {
            var nq = TextUtil.Norm(query);
            var toks = nq.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (toks.Length == 0) return new List<SearchResult>();
            var like = "%" + string.Join("%", toks.Select(TextUtil.EscapeLike)) + "%";
            string filter = cat == SearchCategory.Files ? " AND IsFolder=0" : cat == SearchCategory.Folders ? " AND IsFolder=1" : "";
            var rows = Db.Query("SELECT Path, Name, NameNorm, IsFolder FROM FileIndex WHERE NameNorm LIKE @q ESCAPE '\\'" + filter + " LIMIT @n",
                r => (Path: r.GetString(0), Name: r.GetString(1), Norm: r.GetString(2), Folder: r.GetInt32(3) == 1),
                ("@q", like), ("@n", limit * 4));
            var list = new List<SearchResult>();
            foreach (var x in rows)
            {
                var s = Ranker.MatchNorm(x.Norm, nq);
                if (s <= 0) s = 20;
                list.Add(new SearchResult
                {
                    Title = x.Name, Description = Path.GetDirectoryName(x.Path) ?? x.Path, Target = x.Path,
                    Kind = x.Folder ? ResultKind.Folder : ResultKind.File,
                    Category = x.Folder ? SearchCategory.Folders : SearchCategory.Files,
                    Score = x.Folder ? s : s - 5
                });
            }
            return list.OrderByDescending(r => r.Score).Take(limit).ToList();
        }, ct);
}
