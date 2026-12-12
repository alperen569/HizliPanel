using HizliPanel.Database;
using HizliPanel.Services;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;

namespace HizliPanel.UI.Forms;

public sealed class IndexingPage : UserControl
{
    readonly ListBox _folders = NewList(), _excluded = NewList();
    readonly Label _status = Ui.Text("", false, true);
    readonly CheckBox _watch = Ui.Check("Değişiklikleri izle (FileSystemWatcher) — yalnızca tamamlanmış klasörler için");

    static ListBox NewList() => new() { Width = Theme.Px(560), Height = Theme.Px(100), BackColor = Theme.Panel, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle, Font = Theme.F10 };

    public IndexingPage()
    {
        Dock = DockStyle.Fill; BackColor = Color.Transparent; AutoScroll = true;
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.Transparent, Padding = new Padding(Theme.Px(4)) };
        flow.Controls.Add(Ui.Text("Yerel dosya indeksi yalnızca siz başlatınca çalışır. Hiçbir disk kendiliğinden taranmaz. Everything çalışıyorsa dosya araması zaten Everything ile yapılır.", true));

        foreach (var f in AppSettings.IndexFolders) _folders.Items.Add(f);
        foreach (var f in AppSettings.ExcludedFolders) _excluded.Items.Add(f);

        flow.Controls.Add(Ui.Text("İndekslenecek klasörler (varsayılan: Masaüstü, Belgeler, İndirilenler)", false, true));
        flow.Controls.Add(_folders);
        flow.Controls.Add(Buttons(_folders, SaveFolders));
        flow.Controls.Add(Ui.Text("Hariç tutulacak klasörler", false, true));
        flow.Controls.Add(_excluded);
        flow.Controls.Add(Buttons(_excluded, SaveFolders));

        _watch.Checked = AppSettings.IndexWatch;
        _watch.CheckedChanged += (s, e) =>
        {
            AppSettings.IndexWatch = _watch.Checked;
            if (_watch.Checked) FileIndexer.StartWatchers(); else FileIndexer.StopWatchers();
        };
        flow.Controls.Add(_watch);

        var row = Ui.Row();
        var bStart = new FlatBtn("Yeniden indeksle", true) { Width = Theme.Px(150) };
        var bResume = new FlatBtn("Devam et") { Width = Theme.Px(110) };
        var bStop = new FlatBtn("Durdur") { Width = Theme.Px(100) };
        var bClear = new FlatBtn("İndeksi temizle") { Width = Theme.Px(140) };
        bStart.Click += (s, e) => { FileIndexer.Start(true); UpdateStatus(); };
        bResume.Click += (s, e) => { FileIndexer.Start(false); UpdateStatus(); };
        bStop.Click += (s, e) => FileIndexer.Stop();
        bClear.Click += (s, e) => { if (Ui.Confirm("Tüm dosya indeksi silinsin mi?")) { FileIndexer.Clear(); UpdateStatus(); } };
        foreach (var b in new[] { bStart, bResume, bStop, bClear }) { b.Margin = new Padding(0, 0, Theme.Px(8), 0); row.Controls.Add(b); }
        flow.Controls.Add(row);
        flow.Controls.Add(_status);
        Controls.Add(flow);

        FileIndexer.StatusChanged += OnStatus;
        UpdateStatus();
    }

    Control Buttons(ListBox lb, Action changed)
    {
        var row = Ui.Row();
        var add = new FlatBtn("Klasör ekle…") { Width = Theme.Px(140), Height = Theme.Px(30) };
        var rem = new FlatBtn("Seçiliyi kaldır") { Width = Theme.Px(140), Height = Theme.Px(30) };
        add.Click += (s, e) =>
        {
            using var d = new FolderBrowserDialog { Description = "Klasör seçin" };
            if (d.ShowDialog() == DialogResult.OK && !lb.Items.Contains(d.SelectedPath)) { lb.Items.Add(d.SelectedPath); changed(); }
        };
        rem.Click += (s, e) => { if (lb.SelectedIndex >= 0) { lb.Items.RemoveAt(lb.SelectedIndex); changed(); } };
        add.Margin = new Padding(0, 0, Theme.Px(8), 0);
        row.Controls.Add(add); row.Controls.Add(rem);
        return row;
    }

    void SaveFolders()
    {
        AppSettings.IndexFolders = _folders.Items.Cast<string>().ToArray();
        AppSettings.ExcludedFolders = _excluded.Items.Cast<string>().ToArray();
    }

    void OnStatus(string s)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(new Action(() => _status.Text = "Durum: " + s)); } catch { }
    }

    void UpdateStatus()
    {
        long n = 0;
        try { n = Db.Scalar<long>("SELECT COUNT(*) FROM FileIndex", 0); } catch { }
        _status.Text = $"Durum: {FileIndexer.LastStatus}  ·  {n:N0} kayıt  ·  {(FileIndexer.IsRunning ? "çalışıyor" : "beklemede")}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) FileIndexer.StatusChanged -= OnStatus;
        base.Dispose(disposing);
    }
}
