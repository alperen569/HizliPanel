using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Utilities;

namespace HizliPanel.Search.Providers;

/// <summary>"Geçmiş" kategorisi: pano geçmişi. Yalnızca Geçmiş sekmesinde görünür (ekrandan sızmasın diye "Hepsi"ye karışmaz).</summary>
public sealed class HistoryProvider : ISearchProvider
{
    public string Name => "Geçmiş";
    public bool Supports(SearchCategory c) => c == SearchCategory.History;

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct) =>
        Task.Run<IReadOnlyList<SearchResult>>(() =>
            Db.Query("SELECT Text, Ts FROM ClipboardHistory WHERE Text LIKE @q ESCAPE '\\' ORDER BY Id DESC LIMIT @n", Map,
                ("@q", "%" + TextUtil.EscapeLike(query) + "%"), ("@n", limit)), ct);

    public List<SearchResult> Recent(int limit) =>
        Db.Query("SELECT Text, Ts FROM ClipboardHistory ORDER BY Id DESC LIMIT @n", Map, ("@n", limit));

    static SearchResult Map(Microsoft.Data.Sqlite.SqliteDataReader r) => new()
    {
        Target = r.GetString(0),
        Title = TextUtil.Truncate(TextUtil.FirstLine(r.GetString(0)), 90),
        Description = "Pano · " + (r.IsDBNull(1) ? "" : r.GetString(1).Replace('T', ' ')) + " · Enter ile tekrar kopyala",
        Kind = ResultKind.Clip,
        Category = SearchCategory.History,
        Score = 10
    };
}
