using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Search.Ranking;
using HizliPanel.Utilities;

namespace HizliPanel.Search.Providers;

public sealed class NotesSearchProvider : ISearchProvider
{
    public string Name => "Notlar";
    public bool Supports(SearchCategory c) => c == SearchCategory.All || c == SearchCategory.Notes;

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct) =>
        Task.Run<IReadOnlyList<SearchResult>>(() =>
        {
            var nq = TextUtil.Norm(query);
            bool all = nq is "notlarim" or "notlar" or "not";
            var rows = all
                ? Db.Query("SELECT Id, Title, Body FROM Notes ORDER BY IsFavorite DESC, Updated DESC LIMIT @n", Map, ("@n", Math.Min(limit, 15)))
                : Db.Query(@"SELECT Id, Title, Body FROM Notes WHERE Title LIKE @q ESCAPE '\' OR Body LIKE @q ESCAPE '\'
                             ORDER BY IsFavorite DESC, Updated DESC LIMIT @n", Map,
                    ("@q", "%" + TextUtil.EscapeLike(query) + "%"), ("@n", limit));
            foreach (var r in rows)
                r.Score = all ? 70 : Math.Max(30, Ranker.Match(r.Title, query));
            return rows;
        }, ct);

    static SearchResult Map(Microsoft.Data.Sqlite.SqliteDataReader r) => new()
    {
        Target = r.GetInt64(0).ToString(),
        Title = r.GetString(1),
        Description = TextUtil.Truncate(TextUtil.FirstLine(r.GetString(2)), 90),
        Kind = ResultKind.Note,
        Category = SearchCategory.Notes
    };
}
