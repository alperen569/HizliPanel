using System.Data;
using HizliPanel.Database;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;

namespace HizliPanel.UI.Forms;

/// <summary>SQL ile beslenen, silinebilir liste sayfası (favoriler, arama geçmişi, pano, komutlar).</summary>
public class ListPage : UserControl
{
    protected readonly DataGridView Grid = new() { Dock = DockStyle.Fill };
    protected readonly Panel Header = new() { Dock = DockStyle.Top, Height = 0, BackColor = Color.Transparent };
    protected readonly FlowLayoutPanel Bar = new() { Dock = DockStyle.Bottom, Height = Theme.Px(48), BackColor = Color.Transparent, Padding = new Padding(0, Theme.Px(6), 0, 0) };
    readonly string _sql, _del, _clear;
    readonly Action _onChanged;

    public ListPage(string sql, string delSql, string clearSql, Action onChanged = null)
    {
        _sql = sql; _del = delSql; _clear = clearSql; _onChanged = onChanged;
        Dock = DockStyle.Fill; BackColor = Color.Transparent;
        Theme.StyleGrid(Grid);
        Controls.Add(Grid); Controls.Add(Bar); Controls.Add(Header);
        AddButton("Yenile", Reload);
        AddButton("Seçiliyi sil", DeleteSelected);
        AddButton("Tümünü temizle", ClearAll);
    }

    protected void AddButton(string text, Action a)
    {
        var b = new FlatBtn(text) { Width = Theme.Px(150) };
        b.Click += (s, e) => a();
        Bar.Controls.Add(b);
    }

    protected List<long> SelectedIds()
    {
        var ids = new List<long>();
        foreach (DataGridViewRow row in Grid.SelectedRows)
            if (row.DataBoundItem is DataRowView v && v.Row.Table.Columns.Contains("Id")) ids.Add(Convert.ToInt64(v["Id"]));
        return ids;
    }

    /// <summary>Seçili satır için ek eylem düğmesi ekler (ör. panoya kopyala).</summary>
    public void AddSelectedAction(string text, Action<long> a) =>
        AddButton(text, () => { var ids = SelectedIds(); if (ids.Count > 0) a(ids[0]); });

    public virtual void Reload()
    {
        try
        {
            Grid.DataSource = Db.Table(_sql);
            if (Grid.Columns.Contains("Id")) Grid.Columns["Id"].Visible = false;
        }
        catch (Exception ex) { Log.Error(ex, "listpage-reload"); }
    }

    void DeleteSelected()
    {
        var ids = SelectedIds();
        if (ids.Count == 0) return;
        try { foreach (var id in ids) Db.Exec(_del, ("@id", id)); }
        catch (Exception ex) { Log.Error(ex, "listpage-delete"); }
        Reload(); _onChanged?.Invoke();
    }

    void ClearAll()
    {
        if (!Ui.Confirm("Listedeki tüm kayıtlar silinsin mi?")) return;
        try { Db.Exec(_clear); } catch (Exception ex) { Log.Error(ex, "listpage-clear"); }
        Reload(); _onChanged?.Invoke();
    }
}
