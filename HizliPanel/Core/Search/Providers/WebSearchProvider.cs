using System.Text.RegularExpressions;
using HizliPanel.Models;
using HizliPanel.Services;

namespace HizliPanel.Search.Providers;

/// <summary>Yalnızca URL üretir. Tarayıcıyı Enter ile ProcessService açar (varsayılan tarayıcı).</summary>
public sealed class WebSearchProvider : ISearchProvider
{
    static readonly Regex UrlRx = new(@"^(https?://)?([a-z0-9-]+\.)+[a-z]{2,}(:\d+)?(/\S*)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public string Name => "Web";
    public bool Supports(SearchCategory c) => c == SearchCategory.All || c == SearchCategory.Web;

    public static string BuildUrl(string query, string engine, string custom)
    {
        var enc = Uri.EscapeDataString(query);
        string tmpl = engine switch
        {
            "bing" => "https://www.bing.com/search?q={0}",
            "ddg" => "https://duckduckgo.com/?q={0}",
            "custom" when !string.IsNullOrWhiteSpace(custom) && custom.Contains("{0}") => custom,
            _ => "https://www.google.com/search?q={0}"
        };
        return tmpl.Replace("{0}", enc);
    }

    public static string EngineName(string engine) => engine switch
    {
        "bing" => "Bing", "ddg" => "DuckDuckGo", "custom" => "Özel arama", _ => "Google"
    };

    public static bool LooksLikeUrl(string q) => !q.Contains(' ') && UrlRx.IsMatch(q);

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct)
    {
        var list = new List<SearchResult>();
        var eng = AppSettings.SearchEngine;
        if (LooksLikeUrl(query))
        {
            var url = query.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? query : "https://" + query;
            list.Add(new SearchResult { Title = "Siteyi aç: " + query, Description = "Varsayılan tarayıcıda aç", Target = url, Kind = ResultKind.Url, Category = SearchCategory.Web, Score = 70, Tag = "url" });
        }
        list.Add(new SearchResult
        {
            Title = "Web'de ara: " + query,
            Description = EngineName(eng) + " ile varsayılan tarayıcıda aç (internet gerekir)",
            Target = BuildUrl(query, eng, AppSettings.CustomSearchUrl),
            Kind = ResultKind.Url, Category = SearchCategory.Web,
            Score = cat == SearchCategory.Web ? 50 : 5, Tag = "websearch"
        });
        return Task.FromResult<IReadOnlyList<SearchResult>>(list);
    }
}
