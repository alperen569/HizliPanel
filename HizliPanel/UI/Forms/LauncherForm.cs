using System.Diagnostics;
using System.Drawing.Drawing2D;
using HizliPanel.Models;
using HizliPanel.Search;
using HizliPanel.Search.Providers;
using HizliPanel.Services;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;
using HizliPanel.Windows;

namespace HizliPanel.UI.Forms;

/// <summary>Alt+Space ile açılan küçük arama penceresi.</summary>
public sealed class LauncherForm : Form
{
    readonly SearchEngine _engine;
    readonly SearchBox _search = new();
    readonly CategoryBar _bar = new();
    readonly ListBox _list = new();
    readonly System.Windows.Forms.Timer _debounce = new() { Interval = 180 };
    readonly System.Windows.Forms.Timer _trim = new() { Interval = 4000 };
    readonly Label _lblTitle = new(), _lblDesc = new(), _lblTarget = new(), _lblStatus = new();
    readonly FlowLayoutPanel _buttons = new();
    readonly FlatBtn _btnOpen = new("Aç   ⏎", true), _btnReveal = new("Konumunu aç"), _btnCopy = new("Kopyala"),
                     _btnFav = new("☆ Favorilere ekle"), _btnAdmin = new("Yönetici olarak aç   Ctrl+⏎");
    readonly IconButton _btnPin = new("📌");
    CancellationTokenSource _cts;
    bool _pinned, _modal, _suppress;
    bool _hasBeenActivated;
    DateTime _shownAtUtc;

    TextBox Txt => _search.Input;
    SearchResult Selected => _list.SelectedItem as SearchResult;

    public LauncherForm(SearchEngine engine)
    {
        _engine = engine;
        Text = "HızlıPanel";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Theme.Border;
        Padding = new Padding(1);
        DoubleBuffered = true;
        Font = Theme.F10;
        ClientSize = new Size(Theme.Px(900), Theme.Px(540));
        Icon = TrayManager.AppIcon;

        BuildLayout();
        ApplyTheme();

        _debounce.Tick += async (s, e) => { _debounce.Stop(); await RunSearchAsync(); };
        _trim.Tick += (s, e) => { _trim.Stop(); AppHost.TrimMemory(); };
        Txt.TextChanged += (s, e) => OnQueryChanged();
        _search.Clear.Click += (s, e) => { Txt.Clear(); Txt.Focus(); };
        _bar.Changed += async (s, e) => { Txt.Focus(); await RunSearchAsync(); };
        _list.SelectedIndexChanged += (s, e) => ShowDetail(Selected);
        _list.DoubleClick += (s, e) => ActivateSelected(false);
        _list.DrawItem += DrawResult;
        _btnOpen.Click += (s, e) => ActivateSelected(false);
        _btnAdmin.Click += (s, e) => ActivateSelected(true);
        _btnReveal.Click += (s, e) => { if (Selected != null) { ProcessService.Reveal(Selected); HideLauncher(); } };
        _btnCopy.Click += (s, e) => CopySelected();
        _btnFav.Click += (s, e) => { var r = Selected; if (r != null) { UsageService.ToggleFavorite(r); ShowDetail(r); _list.Invalidate(); } };
        _btnPin.Click += (s, e) => { _pinned = !_pinned; _btnPin.ForeColor = _pinned ? Theme.Amber : Theme.Muted; };
        Txt.GotFocus += (s, e) => _search.Invalidate();
        Txt.LostFocus += (s, e) => _search.Invalidate();
        _ = Handle; // tutamacı önceden oluştur (ilk açılış hızlı olsun)
    }

    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ExStyle |= 0x80; return cp; } // WS_EX_TOOLWINDOW: Alt+Tab'da görünmesin
    }

    protected override void OnPaintBackground(PaintEventArgs e) =>
        Theme.DrawBackground(e.Graphics, ClientRectangle, ClientSize, Point.Empty);

    void BuildLayout()
    {
        // ÜST BÖLÜM
        var top = new Panel { Dock = DockStyle.Top, Height = Theme.Px(40), BackColor = Color.Transparent };
        var brand = new Label { Text = "  ⚡ HızlıPanel", Dock = DockStyle.Left, AutoSize = false, Width = Theme.Px(200), ForeColor = Theme.Amber, Font = Theme.F10B, TextAlign = ContentAlignment.MiddleLeft };
        var btnClose = new IconButton("✕"); var btnSettings = new IconButton("⚙");
        btnClose.Click += (s, e) => HideLauncher();
        btnSettings.Click += (s, e) => AppHost.ShowControlCenter("settings");
        top.Controls.Add(btnClose); top.Controls.Add(_btnPin); top.Controls.Add(btnSettings); top.Controls.Add(brand);
        foreach (Control c in new Control[] { top, brand })
            c.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { NativeMethods.ReleaseCapture(); NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, IntPtr.Zero); } };

        // GÖVDE: solda sonuçlar, sağda detay
        var body = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(Theme.Px(12), Theme.Px(4), Theme.Px(12), Theme.Px(6)) };
        var detail = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Panel, Padding = new Padding(Theme.Px(16)) };
        var left = new Panel { Dock = DockStyle.Left, Width = Theme.Px(480), BackColor = Color.Transparent, Padding = new Padding(0, 0, Theme.Px(10), 0) };
        _list.Dock = DockStyle.Fill; _list.BorderStyle = BorderStyle.None; _list.BackColor = Theme.Bg;
        _list.DrawMode = DrawMode.OwnerDrawFixed; _list.ItemHeight = Theme.Px(52); _list.IntegralHeight = false; _list.TabStop = false;
        left.Controls.Add(_list);

        _lblTitle.Dock = DockStyle.Top; _lblTitle.Height = Theme.Px(36); _lblTitle.Font = Theme.F16; _lblTitle.ForeColor = Theme.Text; _lblTitle.AutoEllipsis = true;
        _lblDesc.Dock = DockStyle.Top; _lblDesc.Height = Theme.Px(44); _lblDesc.ForeColor = Theme.Amber; _lblDesc.Font = Theme.F9;
        _lblTarget.Dock = DockStyle.Top; _lblTarget.Height = Theme.Px(70); _lblTarget.ForeColor = Theme.Muted; _lblTarget.Font = Theme.F9; _lblTarget.AutoEllipsis = true;
        _buttons.Dock = DockStyle.Top; _buttons.FlowDirection = FlowDirection.TopDown; _buttons.WrapContents = false; _buttons.AutoSize = true; _buttons.BackColor = Theme.Panel;
        foreach (var b in new[] { _btnOpen, _btnReveal, _btnCopy, _btnFav, _btnAdmin })
        { b.Width = Theme.Px(300); b.Margin = new Padding(0, 0, 0, Theme.Px(8)); _buttons.Controls.Add(b); }
        detail.Controls.Add(_buttons); detail.Controls.Add(_lblTarget); detail.Controls.Add(_lblDesc); detail.Controls.Add(_lblTitle);
        body.Controls.Add(detail); body.Controls.Add(left);

        // ALT BÖLÜM
        var footer = new Panel { Dock = DockStyle.Bottom, Height = Theme.Px(28), BackColor = Color.Transparent };
        var hints = new Label { Dock = DockStyle.Left, AutoSize = true, ForeColor = Theme.Muted, Font = Theme.F8, TextAlign = ContentAlignment.MiddleLeft,
            Text = "  ↑↓ Gezin    ⏎ Aç    Tab Kategori    Ctrl+⏎ Yönetici    Ctrl+N Not    Esc Kapat" };
        _lblStatus.Dock = DockStyle.Right; _lblStatus.AutoSize = true; _lblStatus.ForeColor = Theme.Muted; _lblStatus.Font = Theme.F8; _lblStatus.TextAlign = ContentAlignment.MiddleRight;
        footer.Controls.Add(_lblStatus); footer.Controls.Add(hints);

        // Docking sırası: Fill ilk eklenir, en dıştaki en son
        Controls.Add(body); Controls.Add(footer); Controls.Add(_bar); Controls.Add(_search); Controls.Add(top);
    }

    public void ApplyTheme()
    {
        bool low = AppSettings.LowHardware;
        Opacity = low || !AppSettings.Transparency ? 1.0 : 0.97;
    }

    // ---- Görünürlük ----
    public void ToggleLauncher() { if (Visible) HideLauncher(); else ShowLauncher(); }

    public void ShowLauncher()
    {
        if (Visible) return;
        _hasBeenActivated = false;
        _shownAtUtc = DateTime.UtcNow;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (int)(area.Height * 0.16));
        _suppress = true; Txt.Clear(); _suppress = false;
        _bar.Select(0, false);
        UpdateStatus();
        ApplyTheme();
        Show();
        Activate();
        NativeMethods.SetForegroundWindow(Handle);
        Txt.Focus();
        _ = RunSearchAsync();
    }

    public void HideLauncher()
    {
        _debounce.Stop();
        _cts?.Cancel();
        Hide();
        _list.Items.Clear();
        IconCache.Trim();
        _trim.Stop(); _trim.Start(); // gizlendikten sonra belleği geri ver
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        if (!_pinned && !_modal && Visible && _hasBeenActivated && DateTime.UtcNow - _shownAtUtc > TimeSpan.FromMilliseconds(700)) HideLauncher();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _hasBeenActivated = true;
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyRegion(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); ApplyRegion(); }

    void ApplyRegion()
    {
        if (!IsHandleCreated || Width == 0) return;
        using var gp = Theme.Round(new Rectangle(0, 0, Width, Height), Theme.Px(14));
        var old = Region;
        Region = new Region(gp);
        old?.Dispose();
    }

    void UpdateStatus()
    {
        var ev = AppHost.Everything;
        _lblStatus.Text = $"Everything: {(ev.IsAvailable ? "açık" : "kapalı (yerel arama)")}   ·   v{Application.ProductVersion.Split('+')[0]}   ";
        _lblStatus.ForeColor = ev.IsAvailable ? Theme.Ok : Theme.Muted;
    }

    // ---- Arama ----
    void OnQueryChanged()
    {
        if (_suppress) return;
        _debounce.Stop();
        if (Txt.Text.Length == 0 || Calculator.LooksLikeMath(Txt.Text)) { _ = RunSearchAsync(); return; } // anında
        _debounce.Start(); // 180 ms debounce
    }

    async Task RunSearchAsync()
    {
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        var q = Txt.Text; var cat = _bar.Selected;
        try
        {
            var res = await _engine.SearchAsync(q, cat, cts.Token);
            if (cts.IsCancellationRequested || !Visible) return; // eski arama sonuçları yok sayılır
            _list.BeginUpdate();
            _list.Items.Clear();
            _list.Items.AddRange(res.Cast<object>().ToArray());
            _list.EndUpdate();
            if (_list.Items.Count > 0) _list.SelectedIndex = 0; else ShowDetail(null, q.Trim().Length > 0);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Database.Log.Error(ex, "run-search"); }
    }

    // ---- Detay paneli ----
    static string KindName(SearchResult r) => r.Kind switch
    {
        ResultKind.App => "Uygulama", ResultKind.File => "Dosya", ResultKind.Folder => "Klasör", ResultKind.Url => "Web",
        ResultKind.Command => r.Tag == "custom" ? "Özel komut" : "Komut", ResultKind.Calc => "Hesaplama", ResultKind.Note => "Not", _ => "Pano"
    };

    void ShowDetail(SearchResult r, bool noResult = false)
    {
        if (r == null)
        {
            _lblTitle.Text = noResult ? "Sonuç bulunamadı" : "";
            _lblDesc.Text = noResult ? "Farklı bir kelime ya da kategori deneyin." : "Bir şey yazmaya başlayın.";
            _lblTarget.Text = "";
            _buttons.Visible = false;
            return;
        }
        _buttons.Visible = true;
        _lblTitle.Text = r.Title;
        _lblDesc.Text = KindName(r) + (r.IsFavorite ? "  ★ favori" : "") + (r.Kind == ResultKind.Calc ? "  ·  " + r.Description : "");
        _lblTarget.Text = r.Kind is ResultKind.Calc or ResultKind.Note ? r.Description : TextUtil(r.Target);
        bool path = r.Kind is ResultKind.App or ResultKind.File or ResultKind.Folder;
        _btnOpen.Text = r.Kind is ResultKind.Calc or ResultKind.Clip ? "Kopyala   ⏎" : "Aç   ⏎";
        _btnReveal.Visible = path;
        _btnCopy.Visible = r.Kind != ResultKind.Calc && r.Kind != ResultKind.Clip;
        _btnFav.Visible = r.Kind is not (ResultKind.Calc or ResultKind.Clip or ResultKind.Url);
        _btnFav.Text = r.IsFavorite ? "★ Favorilerden çıkar" : "☆ Favorilere ekle";
        _btnAdmin.Visible = r.Kind is ResultKind.App or ResultKind.File or ResultKind.Command;
    }

    static string TextUtil(string s) => Utilities.TextUtil.Truncate(s, 300);

    // ---- Eylemler ----
    void ActivateSelected(bool admin)
    {
        var r = Selected;
        if (r == null) return;
        if (admin && r.Kind is not (ResultKind.App or ResultKind.File or ResultKind.Command)) return;
        _modal = true;
        bool ok;
        try { ok = ProcessService.Open(r, admin); }
        finally { _modal = false; }
        if (!ok) { Txt.Focus(); return; }
        UsageService.Record(r);
        UsageService.AddQuery(Txt.Text);
        if (r.Kind != ResultKind.Note) HideLauncher();
        else HideLauncher();
    }

    void CopySelected()
    {
        var r = Selected;
        if (r == null) return;
        var text = r.Kind is ResultKind.Note ? ProcessService.GetCopyText(r) : r.Target;
        if (ProcessService.CopyText(text)) HideLauncher();
    }

    void NewNote()
    {
        var q = Txt.Text.Trim();
        AppHost.ShowControlCenter("notes", "new:" + q);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Escape: HideLauncher(); return true;
            case Keys.Down: Move(1); return true;
            case Keys.Up: Move(-1); return true;
            case Keys.PageDown: Move(5); return true;
            case Keys.PageUp: Move(-5); return true;
            case Keys.Enter: ActivateSelected(false); return true;
            case Keys.Control | Keys.Enter: ActivateSelected(true); return true;
            case Keys.Tab: _bar.Next(1); return true;
            case Keys.Shift | Keys.Tab: _bar.Next(-1); return true;
            case Keys.Control | Keys.N: NewNote(); return true;
            case Keys.Control | Keys.C:
                if (Txt.SelectionLength == 0 && Selected != null) { CopySelected(); return true; }
                break;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    void Move(int d)
    {
        if (_list.Items.Count == 0) return;
        _list.SelectedIndex = Math.Clamp(_list.SelectedIndex + d, 0, _list.Items.Count - 1);
    }

    // ---- Sonuç satırı çizimi ----
    void DrawResult(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _list.Items.Count) return;
        var r = (SearchResult)_list.Items[e.Index];
        var g = e.Graphics; var b = e.Bounds;
        bool sel = (e.State & DrawItemState.Selected) != 0;
        var listOrigin = PointToClient(_list.PointToScreen(Point.Empty));
        Theme.DrawBackground(g, b, ClientSize, listOrigin);
        if (sel) g.FillRectangle(Theme.SelBrush, b);
        if (sel) g.FillRectangle(Theme.AmberBrush, b.X, b.Y + Theme.Px(8), Theme.Px(3), b.Height - Theme.Px(16));

        var ir = new Rectangle(b.X + Theme.Px(14), b.Y + (b.Height - Theme.Px(28)) / 2, Theme.Px(28), Theme.Px(28));
        var icon = IconCache.Get(r);
        if (icon != null) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(icon, ir); }
        else
        {
            g.FillRectangle(Theme.Panel2Brush, ir);
            TextRenderer.DrawText(g, Glyph(r), Theme.Sym, ir, Theme.Amber, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        int tx = b.X + Theme.Px(54), tw = b.Width - Theme.Px(54) - Theme.Px(96);
        var fl = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
        TextRenderer.DrawText(g, r.Title, Theme.F10B, new Rectangle(tx, b.Y + Theme.Px(6), tw, Theme.Px(22)), Theme.Text, fl);
        TextRenderer.DrawText(g, r.Description, Theme.F8, new Rectangle(tx, b.Y + Theme.Px(28), tw, Theme.Px(18)), Theme.Muted, fl);
        var tag = (r.IsFavorite ? "★ " : "") + KindName(r);
        TextRenderer.DrawText(g, tag, Theme.F8, new Rectangle(b.Right - Theme.Px(92), b.Y + Theme.Px(6), Theme.Px(84), Theme.Px(18)),
            r.IsFavorite ? Theme.Amber : Theme.Muted, TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    static string Glyph(SearchResult r) => r.Kind switch
    {
        ResultKind.Folder => "▣", ResultKind.Url => "↗", ResultKind.Command => "›_", ResultKind.Calc => "=",
        ResultKind.Note => "✎", ResultKind.Clip => "⎘", ResultKind.App => "◆", _ => "▤"
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _debounce.Dispose(); _trim.Dispose(); _cts?.Dispose(); }
        base.Dispose(disposing);
    }
}
