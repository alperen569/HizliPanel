using HizliPanel.Database;

namespace HizliPanel.Services;

public static class SettingsService
{
    static Dictionary<string, string> _c;
    static readonly object L = new();

    static void Ensure()
    {
        if (_c != null) return;
        lock (L)
        {
            if (_c != null) return;
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in Db.Query("SELECT Key, Value FROM Settings", r => (r.GetString(0), r.IsDBNull(1) ? "" : r.GetString(1))))
                d[kv.Item1] = kv.Item2;
            _c = d;
        }
    }

    public static string Get(string key, string def = "")
    {
        Ensure();
        lock (L) return _c.TryGetValue(key, out var v) ? v : def;
    }

    public static void Set(string key, string value)
    {
        Ensure();
        lock (L) _c[key] = value;
        try
        {
            Db.Exec("INSERT INTO Settings(Key, Value) VALUES(@k, @v) ON CONFLICT(Key) DO UPDATE SET Value = @v",
                ("@k", key), ("@v", value));
        }
        catch (Exception ex) { Log.Error(ex, "settings-set"); }
    }

    public static bool GetBool(string key, bool def) => Get(key, def ? "1" : "0") == "1";
    public static void SetBool(string key, bool v) => Set(key, v ? "1" : "0");
    public static int GetInt(string key, int def) => int.TryParse(Get(key, ""), out var n) ? n : def;
}

/// <summary>Türlendirilmiş ayarlar.</summary>
public static class AppSettings
{
    public static readonly string[] HotkeyPresets = { "Alt+Space", "Ctrl+Space", "Ctrl+Alt+Space", "Ctrl+Shift+Space", "Alt+Shift+Space" };

    public static string HotkeyPreset { get => SettingsService.Get("Hotkey", "Alt+Space"); set => SettingsService.Set("Hotkey", value); }

    public static (uint mods, uint vk) HotkeyCodes()
    {
        uint mods = 0;
        foreach (var part in HotkeyPreset.Split('+'))
        {
            if (part == "Alt") mods |= 1;
            else if (part == "Ctrl") mods |= 2;
            else if (part == "Shift") mods |= 4;
        }
        if (mods == 0) mods = 1;
        return (mods, 0x20); // VK_SPACE
    }

    public static string SearchEngine { get => SettingsService.Get("SearchEngine", "google"); set => SettingsService.Set("SearchEngine", value); }
    public static string CustomSearchUrl { get => SettingsService.Get("CustomSearchUrl", ""); set => SettingsService.Set("CustomSearchUrl", value); }
    public static int ResultLimit { get => Math.Clamp(SettingsService.GetInt("ResultLimit", 25), 5, 100); set => SettingsService.Set("ResultLimit", Math.Clamp(value, 5, 100).ToString()); }
    public static bool LowHardware { get => SettingsService.GetBool("LowHardware", false); set => SettingsService.SetBool("LowHardware", value); }
    public static bool Transparency { get => SettingsService.GetBool("Transparency", true); set => SettingsService.SetBool("Transparency", value); }
    public static string ThemeId { get => SettingsService.Get("Theme", "amber"); set => SettingsService.Set("Theme", value); }
    public static string BackgroundColor { get => SettingsService.Get("BackgroundColor", ""); set => SettingsService.Set("BackgroundColor", value); }
    public static string BackgroundImagePath { get => SettingsService.Get("BackgroundImagePath", ""); set => SettingsService.Set("BackgroundImagePath", value); }
    public static int BackgroundImageOpacity { get => Math.Clamp(SettingsService.GetInt("BackgroundImageOpacity", 35), 0, 100); set => SettingsService.Set("BackgroundImageOpacity", Math.Clamp(value, 0, 100).ToString()); }
    public static bool ClipboardEnabled { get => SettingsService.GetBool("ClipboardEnabled", false); set => SettingsService.SetBool("ClipboardEnabled", value); }
    public static int ClipboardMax { get => Math.Clamp(SettingsService.GetInt("ClipboardMax", 50), 5, 500); set => SettingsService.Set("ClipboardMax", Math.Clamp(value, 5, 500).ToString()); }
    public static bool IndexWatch { get => SettingsService.GetBool("IndexWatch", true); set => SettingsService.SetBool("IndexWatch", value); }

    public static string[] DefaultIndexFolders() => new[]
    {
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
    };

    public static string[] IndexFolders
    {
        get { var s = SettingsService.Get("IndexFolders", null); return s == null ? DefaultIndexFolders() : Split(s); }
        set => SettingsService.Set("IndexFolders", string.Join("|", value));
    }
    public static string[] ExcludedFolders
    {
        get => Split(SettingsService.Get("ExcludedFolders", ""));
        set => SettingsService.Set("ExcludedFolders", string.Join("|", value));
    }
    public static HashSet<string> IndexDoneRoots
    {
        get => new(Split(SettingsService.Get("IndexDoneRoots", "")), StringComparer.OrdinalIgnoreCase);
        set => SettingsService.Set("IndexDoneRoots", string.Join("|", value));
    }
    public static long AppScanTicks { get => long.TryParse(SettingsService.Get("AppScanTicks", "0"), out var n) ? n : 0; set => SettingsService.Set("AppScanTicks", value.ToString()); }

    static string[] Split(string s) => s.Split('|', StringSplitOptions.RemoveEmptyEntries);
}
