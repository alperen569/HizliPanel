using HizliPanel.Utilities;

namespace HizliPanel.Search.Ranking;

/// <summary>Eşleşme puanı: tam 100, başlangıç 80, kelime başı 60, kısmi 40, çok kelimeli 35.</summary>
public static class Ranker
{
    public static double MatchNorm(string titleNorm, string queryNorm)
    {
        if (queryNorm.Length == 0 || titleNorm.Length == 0) return 0;
        if (titleNorm == queryNorm) return 100;
        if (titleNorm.StartsWith(queryNorm, StringComparison.Ordinal)) return 80;
        int i = titleNorm.IndexOf(queryNorm, StringComparison.Ordinal);
        if (i > 0 && !char.IsLetterOrDigit(titleNorm[i - 1])) return 60;
        if (i >= 0) return 40;
        var toks = queryNorm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (toks.Length > 1)
        {
            foreach (var t in toks)
                if (!titleNorm.Contains(t, StringComparison.Ordinal)) return 0;
            return 35;
        }
        return 0;
    }

    public static double Match(string title, string query) =>
        MatchNorm(TextUtil.Norm(title), TextUtil.Norm(query));
}
