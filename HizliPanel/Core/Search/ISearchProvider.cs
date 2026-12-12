using HizliPanel.Models;

namespace HizliPanel.Search;

public interface ISearchProvider
{
    string Name { get; }
    bool Supports(SearchCategory category);
    Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, int limit, CancellationToken ct);
}

public static class SearchHelpers
{
    public static readonly Task<IReadOnlyList<SearchResult>> Empty =
        Task.FromResult<IReadOnlyList<SearchResult>>(Array.Empty<SearchResult>());
}
