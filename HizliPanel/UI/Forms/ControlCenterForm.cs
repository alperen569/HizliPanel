using HizliPanel.Services;
using HizliPanel.UI.Themes;
using HizliPanel.Windows;

namespace HizliPanel.UI.Forms;

/// <summary>Launcher'dan bağımsız yönetim penceresi.</summary>
public sealed class ControlCenterForm : Form
{
    static readonly (string Key, string Title)[] Nav =
    {
        ("overview", "Genel bakış"), ("favorites", "Favoriler"), ("notes", "Notlar"), ("history", "Arama geçmişi"),
        ("clipboard", "Pano geçmişi"), ("commands", "Özel komutlar"), ("indexing", "Dosya indeksleme"), ("settings", "Ayarlar")
    };

    readonly ListBox _nav = new() { Dock = DockStyle.Left, BorderStyle = BorderStyle.None, BackColor = Theme.Bg, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false };
    readonly Panel _host = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(Theme.Px(16)) };
    readonly Dictionary<string, Control> _pages = new();
    string _current;
    bool _suppress;

    public ControlCenterForm()
    {
        Text = "HızlıPanel — Kontrol Merkezi";
        Icon = TrayManager.AppIcon;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Theme.Px(1000), Theme.Px(640));
        MinimumSize = new Size(Theme.Px(820), Theme.Px(520));
        BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.F10;
        DoubleBuffered = true;

        _nav.Width = Theme.Px(200); _nav.ItemHeight = Theme.Px(44);
        foreach (var n in Nav) _nav.Items.Add(n.Title);
        _nav.DrawItem += DrawNav;
        _nav.SelectedIndexChanged += (s, e) => { if (!_suppress && _nav.SelectedIndex >= 0) ShowPage(Nav[_nav.SelectedIndex].Key, null); };
        Controls.Add(_host); Controls.Add(_nav);
        FormClosed += (s, e) => { foreach (var p in _pages.Values) p.Dispose(); _pages.Clear(); };
    }

    protected override void OnPaintBackground(PaintEventArgs e) =>
        Theme.DrawBackground(e.Graphics, ClientRectangle, ClientSize, Point.Empty);

    void DrawNav(object s, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool sel = (e.State & DrawItemState.Selected) != 0;
        var navOrigin = PointToClient(_nav.PointToScreen(Point.Empty));
        Theme.DrawBackground(e.Graphics, e.Bounds, ClientSize, navOrigin);
        if (sel) e.Graphics.FillRectangle(Theme.SelBrush, e.Bounds);
        if (sel) e.Graphics.FillRectangle(Theme.AmberBrush, e.Bounds.X, e.Bounds.Y + 8, 3, e.Bounds.Height - 16);
        TextRenderer.DrawText(e.Graphics, Nav[e.Index].Title, Theme.F10, new Rectangle(e.Bounds.X + Theme.Px(18), e.Bounds.Y, e.Bounds.Width - Theme.Px(18), e.Bounds.Height),
            sel ? Theme.Amber : Theme.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }

    Control Create(string key) => key switch
    {
        "favorites" => new ListPage("SELECT rowid AS Id, Title AS \"Başlık\", Kind AS \"Tür\", Target AS \"Hedef\" FROM Favorites ORDER BY Title",
            "DELETE FROM Favorites WHERE rowid=@id", "DELETE FROM Favorites", UsageService.Reload),
        "notes" => new NotesPage(),
        "history" => new ListPage("SELECT Id, Query AS \"Arama\", Ts AS \"Zaman\" FROM SearchHistory ORDER BY Id DESC",
            "DELETE FROM SearchHistory WHERE Id=@id", "DELETE FROM SearchHistory"),
        "clipboard" => MakeClipboardPage(),
        "commands" => new CommandsPage(),
        "indexing" => new IndexingPage(),
        "settings" => new SettingsPage(),
        _ => new OverviewPage()
    };

    static Control MakeClipboardPage()
    {
        var p = new ListPage("SELECT Id, replace(replace(substr(Text,1,200), char(10), ' '), char(13), ' ') AS \"Metin\", Ts AS \"Zaman\" FROM ClipboardHistory ORDER BY Id DESC",
            "DELETE FROM ClipboardHistory WHERE Id=@id", "DELETE FROM ClipboardHistory");
        p.AddSelectedAction("Panoya kopyala", id =>
        {
            var t = Database.Db.Scalar<string>("SELECT Text FROM ClipboardHistory WHERE Id=@i", null, ("@i", id));
            ProcessService.CopyText(t);
        });
        return p;
    }

    public void ShowPage(string key, string arg)
    {
        if (!_pages.TryGetValue(key, out var page)) { page = Create(key); page.Dock = DockStyle.Fill; _pages[key] = page; }
        if (_current != key)
        {
            _host.Controls.Clear();
            _host.Controls.Add(page);
            _current = key;
            _suppress = true;
            _nav.SelectedIndex = Array.FindIndex(Nav, n => n.Key == key);
            _suppress = false;
        }
        switch (page)
        {
            case NotesPage np: np.HandleArg(arg); break;
            case ListPage lp: lp.Reload(); break;
            case OverviewPage op: op.RefreshInfo(); break;
            case SettingsPage sp: sp.LoadValues(); break;
        }
    }
}
