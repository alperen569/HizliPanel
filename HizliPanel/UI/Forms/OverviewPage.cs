using System.Diagnostics;
using HizliPanel.Database;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;

namespace HizliPanel.UI.Forms;

/// <summary>Genel bakış ve performans bilgileri. Değerler yalnızca sayfa açıldığında / Yenile'ye basıldığında ölçülür (arka plan sayacı yok).</summary>
public sealed class OverviewPage : UserControl
{
    readonly Label _info = new() { Dock = DockStyle.Fill, ForeColor = Theme.Text, Font = new Font("Consolas", 10.5f), BackColor = Color.Transparent, Padding = new Padding(Theme.Px(4)) };

    public OverviewPage()
    {
        Dock = DockStyle.Fill; BackColor = Color.Transparent;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = Theme.Px(48), BackColor = Color.Transparent, Padding = new Padding(0, Theme.Px(6), 0, 0) };
        var refresh = new FlatBtn("Yenile", true) { Width = Theme.Px(120) };
        var open = new FlatBtn("Launcher'ı aç") { Width = Theme.Px(150) };
        var trim = new FlatBtn("Belleği boşalt") { Width = Theme.Px(150) };
        refresh.Click += (s, e) => RefreshInfo();
        open.Click += (s, e) => AppHost.ShowLauncher();
        trim.Click += (s, e) => { AppHost.TrimMemory(); RefreshInfo(); };
        bar.Controls.AddRange(new Control[] { refresh, open, trim });
        Controls.Add(_info); Controls.Add(bar);
    }

    static long Count(string table) { try { return Db.Scalar<long>("SELECT COUNT(*) FROM " + table, 0); } catch { return -1; } }

    public void RefreshInfo()
    {
        using var p = Process.GetCurrentProcess();
        long dbSize = File.Exists(Db.FilePath) ? new FileInfo(Db.FilePath).Length : 0;
        _info.Text =
$@"HızlıPanel v{Application.ProductVersion.Split('+')[0]}

Bellek (çalışma kümesi) : {p.WorkingSet64 / 1048576.0:F1} MB
Özel bellek             : {p.PrivateMemorySize64 / 1048576.0:F1} MB
Yönetilen yığın         : {GC.GetTotalMemory(false) / 1048576.0:F1} MB
Toplam CPU süresi       : {p.TotalProcessorTime.TotalSeconds:F1} sn
İş parçacığı sayısı     : {p.Threads.Count}

Kısayol                 : {AppHost.HotkeyStatus}
Everything              : {AppHost.Everything.Status}
Önbellekteki uygulama   : {Count("ApplicationCache")}
İndeksli dosya/klasör   : {Count("FileIndex")}
Notlar / Favoriler      : {Count("Notes")} / {Count("Favorites")}
Pano kaydı / Arama kaydı: {Count("ClipboardHistory")} / {Count("SearchHistory")}

Veritabanı              : {Db.FilePath}
Boyut                   : {dbSize / 1024.0:F0} KB (şema v{Db.SchemaVersion})

Not: Bu değerler anlık ölçümdür. Düşük RAM/CPU iddiası için gerçek
cihazlarda uzun süre ölçüm yapın (Görev Yöneticisi / PerfMon).";
    }
}
