using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Search.Providers;
using HizliPanel.Services;

namespace HizliPanel.Search;

/// <summary>Sağlayıcıları paralel çalıştırır, sonuçları birleştirir, sıralar ve sınırlar. İptal desteklidir.</summary>
public sealed class SearchEngine
{
    readonly List<ISearchProvider> _providers;
    readonly HistoryProvider _history;

    public SearchEngine(IEnumerable<ISearchProvider> providers, HistoryProvider history)
    {
        _providers = providers.ToList();
        _history = history;
    }

    public async Task<List<SearchResult>> SearchAsync(string query, SearchCategory cat, CancellationToken ct)
    {
        query = (query ?? "").Trim();
        int limit = AppSettings.ResultLimit;

        if (query.Length == 0)
            return await Task.Run(() => cat == SearchCategory.History ? _history.Recent(limit) : UsageService.GetStartList(cat, limit), ct).ConfigureAwait(false);

        var tasks = _providers.Where(p => p.Supports(cat)).Select(p => RunSafe(p, query, cat, limit, ct)).ToArray();
        var lists = await Task.WhenAll(tasks).ConfigureAwait(false);
        ct.ThrowIfCancellationRequested();

        var map = new Dictionary<string, SearchResult>();
        foreach (var l in lists)
            foreach (var r in l)
            {
                r.IsFavorite = UsageService.IsFavorite(r);
                r.Score += UsageService.Boost(r);
                var k = UsageService.KeyOf(r);
                if (!map.TryGetValue(k, out var ex) || ex.Score < r.Score) map[k] = r;
            }

        var ordered = map.Values.OrderByDescending(r => r.Score).ThenBy(r => r.Title.Length).ToList();
        var result = ordered.Take(limit).ToList();
        // "Web'de ara" eylemi Hepsi görünümünde her zaman erişilebilir kalsın
        var web = ordered.FirstOrDefault(r => r.Tag == "websearch");
        if (cat == SearchCategory.All && web != null && !result.Contains(web) && result.Count > 0)
            result[result.Count - 1] = web;
        return result;
    }

    static async Task<IReadOnlyList<SearchResult>> RunSafe(ISearchProvider p, string q, SearchCategory cat, int limit, CancellationToken ct)
    {
        try { return await p.SearchAsync(q, cat, limit, ct).ConfigureAwait(false); }
        catch (OperationCanceledException) { return Array.Empty<SearchResult>(); }
        catch (Exception ex) { Log.Error(ex, p.Name); return Array.Empty<SearchResult>(); }
    }
}
