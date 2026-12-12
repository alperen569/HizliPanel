namespace HizliPanel.Utilities;

public static class TextUtil
{
    /// <summary>Küçük harfe çevirir ve Türkçe karakterleri ASCII karşılığına katlar (ı/İ/I→i, ö→o, ü→u, ş→s, ç→c, ğ→g).</summary>
    public static string Norm(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return string.Create(s.Length, s, static (span, src) =>
        {
            for (int i = 0; i < src.Length; i++) span[i] = Fold(src[i]);
        });
    }

    static char Fold(char c) => c switch
    {
        'İ' or 'I' or 'ı' or 'i' => 'i',
        'Ö' or 'ö' => 'o',
        'Ü' or 'ü' => 'u',
        'Ş' or 'ş' => 's',
        'Ç' or 'ç' => 'c',
        'Ğ' or 'ğ' => 'g',
        _ => char.ToLowerInvariant(c)
    };

    /// <summary>SQLite LIKE (ESCAPE '\') için özel karakterleri kaçırır.</summary>
    public static string EscapeLike(string s) =>
        s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public static string Truncate(string s, int n) =>
        string.IsNullOrEmpty(s) || s.Length <= n ? s ?? "" : s.Substring(0, n) + "…";

    public static string FirstLine(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        int i = s.IndexOfAny(new[] { '\r', '\n' });
        return (i < 0 ? s : s.Substring(0, i)).Trim();
    }
}
