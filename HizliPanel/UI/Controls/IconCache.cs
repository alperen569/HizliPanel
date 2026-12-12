using HizliPanel.Models;
using HizliPanel.Services;

namespace HizliPanel.UI.Controls;

/// <summary>Küçük, sınırlı simge önbelleği. Düşük donanım modunda simge yüklenmez (rozet çizilir).</summary>
public static class IconCache
{
    static readonly Dictionary<string, Bitmap> Cache = new();

    public static Bitmap Get(SearchResult r)
    {
        if (AppSettings.LowHardware) return null;
        if (r.Kind != ResultKind.App && r.Kind != ResultKind.File) return null;
        var path = r.Target;
        var ext = Path.GetExtension(path).ToLowerInvariant();
        var key = r.Kind == ResultKind.File && ext is not (".exe" or ".lnk" or ".ico" or ".url" or "") ? "ext:" + ext : path;
        if (Cache.TryGetValue(key, out var bmp)) return bmp;
        try
        {
            if (File.Exists(path))
            {
                using var ic = Icon.ExtractAssociatedIcon(path);
                bmp = ic?.ToBitmap();
            }
        }
        catch { bmp = null; }
        Cache[key] = bmp;
        return bmp;
    }

    public static void Trim()
    {
        if (Cache.Count <= 100) return;
        foreach (var b in Cache.Values) b?.Dispose();
        Cache.Clear();
    }
}
