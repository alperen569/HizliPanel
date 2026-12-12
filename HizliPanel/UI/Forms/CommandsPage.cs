using HizliPanel.Database;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;

namespace HizliPanel.UI.Forms;

public sealed class CommandsPage : ListPage
{
    readonly TextBox _kw = Ui.Box(150, "Anahtar (örn. notdef)"), _title = Ui.Box(170, "Başlık"),
                     _target = Ui.Box(300, "Program veya klasör yolu"), _args = Ui.Box(200, "Argümanlar (isteğe bağlı)");

    public CommandsPage() : base(
        "SELECT Id, Keyword AS \"Anahtar\", Title AS \"Başlık\", Target AS \"Hedef\", Arguments AS \"Argümanlar\" FROM CustomCommands ORDER BY Keyword",
        "DELETE FROM CustomCommands WHERE Id=@id", "DELETE FROM CustomCommands")
    {
        Header.Height = Theme.Px(112);
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, Theme.Px(6)) };
        var info = Ui.Text("Özel komutlar çalışmadan önce her seferinde onay ister. Argümanlar yazdığınız metne asla eklenmez; sabit olarak saklanır.", muted: true);
        info.Width = Theme.Px(800); info.AutoSize = false; info.Height = Theme.Px(24);
        var browse = new FlatBtn("Gözat…") { Width = Theme.Px(90), Height = Theme.Px(28) };
        var add = new FlatBtn("Ekle / Güncelle", true) { Width = Theme.Px(150), Height = Theme.Px(28) };
        browse.Click += (s, e) =>
        {
            using var d = new OpenFileDialog { Title = "Program seç", Filter = "Programlar|*.exe;*.bat;*.cmd;*.lnk|Tüm dosyalar|*.*" };
            if (d.ShowDialog() == DialogResult.OK) _target.Text = d.FileName;
        };
        add.Click += (s, e) => Save();
        flow.Controls.AddRange(new Control[] { info, _kw, _title, _target, browse, _args, add });
        Header.Controls.Add(flow);
    }

    void Save()
    {
        var kw = _kw.Text.Trim(); var target = _target.Text.Trim();
        if (kw.Length == 0 || target.Length == 0) { MessageBox.Show("Anahtar ve hedef gerekli.", "HızlıPanel"); return; }
        if (!File.Exists(target) && !Directory.Exists(target) && (target.Contains('\\') || target.Contains('/')) &&
            !Ui.Confirm("Bu yol bulunamadı. Yine de kaydedilsin mi?")) return;
        try
        {
            Db.Exec(@"INSERT INTO CustomCommands(Keyword, Title, Target, Arguments) VALUES(@k,@t,@p,@a)
                      ON CONFLICT(Keyword) DO UPDATE SET Title=@t, Target=@p, Arguments=@a",
                ("@k", kw), ("@t", _title.Text.Trim()), ("@p", target), ("@a", string.IsNullOrWhiteSpace(_args.Text) ? null : _args.Text.Trim()));
            _kw.Clear(); _title.Clear(); _target.Clear(); _args.Clear();
            Reload();
        }
        catch (Exception ex) { Log.Error(ex, "command-save"); MessageBox.Show("Kaydedilemedi: " + ex.Message); }
    }
}
