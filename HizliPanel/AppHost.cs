using System.Diagnostics;
using HizliPanel.Database;
using HizliPanel.Search;
using HizliPanel.Search.Providers;
using HizliPanel.Services;
using HizliPanel.UI.Forms;
using HizliPanel.UI.Themes;
using HizliPanel.Windows;

namespace HizliPanel;

/// <summary>Uygulamanın bileşenlerini bağlar. Launcher ve Kontrol Merkezi birbirinden bağımsız formlardır.</summary>
public static class AppHost
{
    static LauncherForm _launcher;
    static ControlCenterForm _cc;
    static HotkeyManager _hotkey;
    static TrayManager _tray;
    static ClipboardService _clip;
    static Control _sync;

    public static SearchEngine Engine { get; private set; }
    public static EverythingSearchProvider Everything { get; private set; }
    public static ApplicationSearchProvider Apps { get; private set; }
    public static string HotkeyStatus { get; private set; } = "";

    public static void Start(bool startInTray)
    {
        _sync = new Control(); _ = _sync.Handle;
        Theme.Apply(AppSettings.ThemeId, AppSettings.BackgroundColor, AppSettings.BackgroundImagePath, AppSettings.BackgroundImageOpacity);

        Everything = new EverythingSearchProvider();
        Apps = new ApplicationSearchProvider();
        var history = new HistoryProvider();
        Engine = new SearchEngine(new ISearchProvider[]
        {
            new CalculatorSearchProvider(), Apps, Everything, new LocalFileSearchProvider(Everything),
            new CommandSearchProvider(), new NotesSearchProvider(), new WebSearchProvider(), history
        }, history);

        _launcher = new LauncherForm(Engine);
        _clip = new ClipboardService();
        _tray = new TrayManager();
        _hotkey = new HotkeyManager();
        _hotkey.Pressed += () => _launcher.ToggleLauncher();

        var err = ApplySettings();
        if (err != null) _tray.Balloon(err);
        if (Db.WasRecovered) _tray.Balloon("Veritabanı bozuktu; yedeklenip yeniden oluşturuldu.");

        // Uygulama listesini arka planda hazırla (yalnızca ilk çalıştırmada tarama yapılır)
        _ = Everything.RecheckAsync();

        if (!startInTray) ShowLauncher();
    }

    /// <summary>Ayarlar değiştiğinde çağrılır. Kısayol çakışması varsa hata metni döner.</summary>
    public static string ApplySettings()
    {
        string msg = null;
        var (mods, vk) = AppSettings.HotkeyCodes();
        if (!_hotkey.Register(mods, vk))
            msg = _hotkey.LastError == 1409
                ? $"{AppSettings.HotkeyPreset} kısayolu başka bir uygulama tarafından kullanılıyor. Ayarlardan başka bir kısayol seçin."
                : $"Kısayol kaydedilemedi (hata {_hotkey.LastError}).";
        HotkeyStatus = msg ?? "Kısayol etkin: " + AppSettings.HotkeyPreset;
        _clip.SetEnabled(AppSettings.ClipboardEnabled);
        _launcher?.ApplyTheme();
        return msg;
    }

    public static void Post(Action a) { try { _sync.BeginInvoke(a); } catch { } }
    public static void ShowLauncher() => _launcher?.ShowLauncher();
    public static void HideLauncher() { if (_launcher != null && _launcher.Visible) _launcher.HideLauncher(); }

    public static void ShowControlCenter(string page = null, string arg = null)
    {
        if (_cc == null || _cc.IsDisposed)
        {
            _cc = new ControlCenterForm();
            var form = _cc;
            form.FormClosed += (s, e) => { if (ReferenceEquals(_cc, form)) _cc = null; TrimMemory(); };
        }
        HideLauncher();
        _cc.ShowPage(page ?? "overview", arg);
        if (!_cc.Visible) _cc.Show();
        if (_cc.WindowState == FormWindowState.Minimized) _cc.WindowState = FormWindowState.Normal;
        _cc.Activate();
    }

    public static void RefreshTheme()
    {
        bool launcherVisible = _launcher?.Visible == true;
        bool centerVisible = _cc?.Visible == true;

        var oldLauncher = _launcher;
        _launcher = new LauncherForm(Engine);
        oldLauncher?.Dispose();
        if (launcherVisible) _launcher.ShowLauncher();

        var oldCenter = _cc;
        _cc = null;
        oldCenter?.Close();
        if (centerVisible) ShowControlCenter("settings");
    }

    public static void TrimMemory()
    {
        try
        {
            GC.Collect();
            NativeMethods.SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
        }
        catch { }
    }

    public static void Exit()
    {
        FileIndexer.Stop();
        FileIndexer.StopWatchers();
        _hotkey?.Dispose();
        _clip?.Dispose();
        _tray?.Dispose();
        Application.Exit();
    }
}
