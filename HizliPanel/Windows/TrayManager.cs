using System.Drawing.Drawing2D;
using HizliPanel.UI.Themes;

namespace HizliPanel.Windows;

public sealed class TrayManager : IDisposable
{
    static Icon _icon;
    public static Icon AppIcon => _icon ??= MakeIcon();

    readonly NotifyIcon _ni;

    public TrayManager()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Launcher'ı aç", null, (s, e) => AppHost.ShowLauncher());
        menu.Items.Add("Launcher'ı gizle", null, (s, e) => AppHost.HideLauncher());
        menu.Items.Add("Kontrol Merkezi", null, (s, e) => AppHost.ShowControlCenter());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Çıkış", null, (s, e) => AppHost.Exit());
        _ni = new NotifyIcon { Icon = AppIcon, Text = "HızlıPanel", ContextMenuStrip = menu, Visible = true };
        _ni.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) AppHost.ShowLauncher(); };
    }

    public void Balloon(string text) => _ni.ShowBalloonTip(4000, "HızlıPanel", text, ToolTipIcon.Warning);

    static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var gp = Theme.Round(new Rectangle(1, 1, 30, 30), 8);
            using var br = new SolidBrush(Theme.Amber);
            g.FillPath(br, gp);
            using var f = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var tb = new SolidBrush(Theme.OnAmber);
            var sz = g.MeasureString("H", f);
            g.DrawString("H", f, tb, (32 - sz.Width) / 2, (32 - sz.Height) / 2);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose() { _ni.Visible = false; _ni.Dispose(); }
}
