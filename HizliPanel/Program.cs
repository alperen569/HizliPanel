using HizliPanel.Database;

namespace HizliPanel;

internal static class Program
{
    static EventWaitHandle _showEvent;

    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, @"Local\HizliPanel.Single", out bool first);
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\HizliPanel.Show");
        if (!first) { _showEvent.Set(); return; } // zaten çalışıyor: mevcut örneğe "göster" sinyali gönder

        ApplicationConfiguration.Initialize();
        Application.ThreadException += (s, e) => Log.Error(e.Exception, "ui-thread");
        AppDomain.CurrentDomain.UnhandledException += (s, e) => { if (e.ExceptionObject is Exception ex) Log.Error(ex, "unhandled"); };

        try { Db.Init(); }
        catch (Exception ex)
        {
            Log.Error(ex, "db-init");
            MessageBox.Show("Veritabanı açılamadı: " + ex.Message, "HızlıPanel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        bool tray = args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
        AppHost.Start(tray);

        // Olay tabanlı bekleme (polling yok)
        ThreadPool.RegisterWaitForSingleObject(_showEvent, (s, t) => AppHost.Post(AppHost.ShowLauncher), null, Timeout.Infinite, false);

        Application.Run();
    }
}
