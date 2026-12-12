using HizliPanel.Database;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;
using HizliPanel.Utilities;

namespace HizliPanel.UI.Forms;

public sealed class NotesPage : UserControl
{
    sealed class Row
    {
        public long Id; public string Title; public bool Fav;
        public override string ToString() => (Fav ? "★ " : "") + Title;
    }

    readonly ListBox _list = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Theme.Panel, ForeColor = Theme.Text, Font = Theme.F10 };
    readonly TextBox _search = Ui.Box(100, "Notlarda ara…");
    readonly TextBox _title = Ui.Box(100, "Başlık");
    readonly TextBox _body = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true, AcceptsTab = false, BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Panel, ForeColor = Theme.Text, Font = Theme.F10, Dock = DockStyle.Fill };
    readonly CheckBox _fav = Ui.Check("Favori");
    long _id;
    bool _loading;

    public NotesPage()
    {
        Dock = DockStyle.Fill; BackColor = Color.Transparent;
        var left = new Panel { Dock = DockStyle.Left, Width = Theme.Px(270), BackColor = Color.Transparent, Padding = new Padding(0, 0, Theme.Px(10), 0) };
        _search.Dock = DockStyle.Top; _search.Margin = new Padding(0);
        left.Controls.Add(_list); left.Controls.Add(_search);

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        _title.Dock = DockStyle.Top; _title.Font = Theme.F14;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = Theme.Px(48), BackColor = Color.Transparent, Padding = new Padding(0, Theme.Px(6), 0, 0) };
        var bNew = new FlatBtn("Yeni not  (Ctrl+N)") { Width = Theme.Px(150) };
        var bSave = new FlatBtn("Kaydet", true) { Width = Theme.Px(110) };
        var bDel = new FlatBtn("Sil") { Width = Theme.Px(90) };
        bar.Controls.AddRange(new Control[] { bNew, bSave, bDel, _fav });
        right.Controls.Add(_body); right.Controls.Add(_title); right.Controls.Add(bar);
        Controls.Add(right); Controls.Add(left);

        bNew.Click += (s, e) => NewNote("");
        bSave.Click += (s, e) => Save();
        bDel.Click += (s, e) => Delete();
        _search.TextChanged += (s, e) => Reload();
        _list.SelectedIndexChanged += (s, e) => { if (!_loading && _list.SelectedItem is Row r) LoadNote(r.Id); };
        _title.KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.S) { Save(); e.SuppressKeyPress = true; } };
        _body.KeyDown += (s, e) => { if (e.Control && e.KeyCode == Keys.S) { Save(); e.SuppressKeyPress = true; } };
        Reload();
    }

    public void HandleArg(string arg)
    {
        if (string.IsNullOrEmpty(arg)) return;
        if (arg.StartsWith("new:")) NewNote(arg.Substring(4));
        else if (arg.StartsWith("id:") && long.TryParse(arg.Substring(3), out var id)) { _search.Clear(); Reload(id); LoadNote(id); }
    }

    void Reload(long select = -1)
    {
        _loading = true;
        try
        {
            var f = _search.Text.Trim();
            var rows = f.Length == 0
                ? Db.Query("SELECT Id, Title, IsFavorite FROM Notes ORDER BY IsFavorite DESC, Updated DESC", Map)
                : Db.Query(@"SELECT Id, Title, IsFavorite FROM Notes WHERE Title LIKE @q ESCAPE '\' OR Body LIKE @q ESCAPE '\' ORDER BY IsFavorite DESC, Updated DESC", Map,
                    ("@q", "%" + TextUtil.EscapeLike(f) + "%"));
            _list.BeginUpdate(); _list.Items.Clear();
            foreach (var r in rows) _list.Items.Add(r);
            _list.EndUpdate();
            long want = select >= 0 ? select : _id;
            for (int i = 0; i < _list.Items.Count; i++) if (((Row)_list.Items[i]).Id == want) { _list.SelectedIndex = i; break; }
        }
        catch (Exception ex) { Log.Error(ex, "notes-reload"); }
        finally { _loading = false; }
    }

    static Row Map(Microsoft.Data.Sqlite.SqliteDataReader r) => new() { Id = r.GetInt64(0), Title = r.GetString(1), Fav = r.GetInt32(2) == 1 };

    void LoadNote(long id)
    {
        var n = Db.Query("SELECT Title, Body, IsFavorite FROM Notes WHERE Id=@i", r => (T: r.GetString(0), B: r.GetString(1), F: r.GetInt32(2) == 1), ("@i", id));
        if (n.Count == 0) return;
        _id = id; _title.Text = n[0].T; _body.Text = n[0].B; _fav.Checked = n[0].F;
    }

    void NewNote(string prefill)
    {
        _id = 0; _list.ClearSelected();
        _title.Text = TextUtil.Truncate(TextUtil.FirstLine(prefill), 60).TrimEnd('…');
        _body.Text = prefill; _fav.Checked = false;
        _body.Focus(); _body.SelectionStart = _body.TextLength;
    }

    void Save()
    {
        var title = _title.Text.Trim(); var body = _body.Text;
        if (title.Length == 0) title = TextUtil.Truncate(TextUtil.FirstLine(body), 60);
        if (title.Length == 0) title = "Adsız not";
        var now = DateTime.Now.ToString("s");
        try
        {
            if (_id == 0)
                _id = Db.Scalar<long>("INSERT INTO Notes(Title, Body, IsFavorite, Created, Updated) VALUES(@t,@b,@f,@n,@n) RETURNING Id", 0,
                    ("@t", title), ("@b", body), ("@f", _fav.Checked ? 1 : 0), ("@n", now));
            else
                Db.Exec("UPDATE Notes SET Title=@t, Body=@b, IsFavorite=@f, Updated=@n WHERE Id=@i",
                    ("@t", title), ("@b", body), ("@f", _fav.Checked ? 1 : 0), ("@n", now), ("@i", _id));
            _title.Text = title;
            Reload(_id);
        }
        catch (Exception ex) { Log.Error(ex, "notes-save"); MessageBox.Show("Not kaydedilemedi: " + ex.Message); }
    }

    void Delete()
    {
        if (_id == 0) { NewNote(""); return; }
        if (!Ui.Confirm("Bu not silinsin mi?")) return;
        try { Db.Exec("DELETE FROM Notes WHERE Id=@i", ("@i", _id)); }
        catch (Exception ex) { Log.Error(ex, "notes-delete"); }
        NewNote(""); Reload();
    }
}
