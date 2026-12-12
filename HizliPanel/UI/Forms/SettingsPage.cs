using System.Diagnostics;
using HizliPanel.Database;
using HizliPanel.Services;
using HizliPanel.UI.Controls;
using HizliPanel.UI.Themes;
using HizliPanel.Windows;

namespace HizliPanel.UI.Forms;

public sealed class SettingsPage : UserControl
{
    readonly CheckBox _startup = Ui.Check("Windows açılışında başlat (sistem tepsisinde)");
    readonly CheckBox _transp = Ui.Check("Saydamlık");
    readonly CheckBox _low = Ui.Check("Düşük donanım modu (saydamlık, simgeler ve görsel efektler kapalı)");
    readonly CheckBox _clip = Ui.Check("Pano geçmişini etkinleştir");
    readonly ComboBox _hotkey = Ui.Combo(200, AppSettings.HotkeyPresets);
    readonly ComboBox _theme = Ui.Combo(220, Theme.Palettes.Select(p => p.Name).ToArray());
    readonly ComboBox _engine = Ui.Combo(200, "Google", "Bing", "DuckDuckGo", "Özel URL");
    readonly TextBox _custom = Ui.Box(420, "https://site.com/ara?q={0}");
    readonly NumericUpDown _limit = Ui.Dark(new NumericUpDown { Minimum = 5, Maximum = 100, Width = Theme.Px(80) });
    readonly NumericUpDown _clipMax = Ui.Dark(new NumericUpDown { Minimum = 5, Maximum = 500, Width = Theme.Px(80) });
    readonly Label _everything = Ui.Text("", true);
    readonly Label _msg = Ui.Text("");
    readonly Label _backgroundSample = new() { Width = 34, Height = 26, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(Theme.Px(6), 0, Theme.Px(8), 0) };
    readonly Label _backgroundText = Ui.Text("Tema arka planı", true);
    readonly Label _imagePathText = Ui.Text("Görsel seçilmedi", true);
    readonly Label _imageOpacityText = Ui.Text("35%", true);
    readonly TrackBar _imageOpacity = new() { Minimum = 0, Maximum = 100, TickFrequency = 10, TickStyle = TickStyle.BottomRight, Width = Theme.Px(240), Height = Theme.Px(42), BackColor = Theme.Bg };
    readonly FlowLayoutPanel _palettePreview = new() { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, BackColor = Color.Transparent, Margin = new Padding(Theme.Px(4), Theme.Px(4), 0, 0) };
    string _backgroundHex = "";
    string _imagePath = "";
    static readonly string[] EngineKeys = { "google", "bing", "ddg", "custom" };

    public SettingsPage()
    {
        Dock = DockStyle.Fill; BackColor = Color.Transparent;
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Color.Transparent, Padding = new Padding(Theme.Px(4)) };

        f.Controls.Add(Ui.Text("Genel", false, true));
        f.Controls.Add(_startup);
        f.Controls.Add(LabeledRow("Global kısayol:", _hotkey));

        f.Controls.Add(Ui.Text("Görünüm", false, true));
        f.Controls.Add(LabeledRow("Renk teması:", _theme));
        _theme.SelectedIndexChanged += (s, e) => { UpdatePalettePreview(); UpdateBackgroundPreview(); };
        _palettePreview.Margin = new Padding(Theme.Px(198), 0, 0, Theme.Px(4));
        f.Controls.Add(_palettePreview);
        var bgRow = Ui.Row();
        var pickBackground = new FlatBtn("Arka plan rengi…") { Width = Theme.Px(160), Height = Theme.Px(30), Margin = new Padding(0, 0, Theme.Px(6), 0) };
        var resetBackground = new FlatBtn("Temaya döndür") { Width = Theme.Px(130), Height = Theme.Px(30), Margin = new Padding(0, 0, Theme.Px(6), 0) };
        pickBackground.Click += (s, e) => PickBackground();
        resetBackground.Click += (s, e) => { _backgroundHex = ""; UpdateBackgroundPreview(); };
        bgRow.Controls.Add(pickBackground); bgRow.Controls.Add(resetBackground); bgRow.Controls.Add(_backgroundSample); bgRow.Controls.Add(_backgroundText);
        f.Controls.Add(bgRow);

        f.Controls.Add(Ui.Text("Arka plan görseli", false, true));
        var imageRow = Ui.Row();
        var chooseImage = new FlatBtn("Görsel seç…") { Width = Theme.Px(130), Height = Theme.Px(30), Margin = new Padding(0, 0, Theme.Px(8), 0) };
        var clearImage = new FlatBtn("Görseli kaldır") { Width = Theme.Px(130), Height = Theme.Px(30), Margin = new Padding(0, 0, Theme.Px(8), 0) };
        chooseImage.Click += (s, e) => ChooseBackgroundImage();
        clearImage.Click += (s, e) => { _imagePath = ""; UpdateImagePathText(); };
        imageRow.Controls.Add(chooseImage); imageRow.Controls.Add(clearImage); imageRow.Controls.Add(_imagePathText);
        f.Controls.Add(imageRow);
        _imageOpacity.ValueChanged += (s, e) => _imageOpacityText.Text = $"{_imageOpacity.Value}% görsel · {100 - _imageOpacity.Value}% tema";
        f.Controls.Add(LabeledRow("Görsel saydamlığı:", _imageOpacity));
        _imageOpacityText.Margin = new Padding(Theme.Px(198), 0, 0, Theme.Px(6));
        f.Controls.Add(_imageOpacityText);

        f.Controls.Add(_transp);
        f.Controls.Add(_low);
        f.Controls.Add(LabeledRow("Arama sonuç sayısı:", _limit));

        f.Controls.Add(Ui.Text("Web araması (yalnızca Enter ile açılır, varsayılan tarayıcıda)", false, true));
        f.Controls.Add(LabeledRow("Arama motoru:", _engine));
        f.Controls.Add(LabeledRow("Özel URL ({0} = sorgu):", _custom));

        f.Controls.Add(Ui.Text("Everything", false, true));
        var evRow = Ui.Row();
        var recheck = new FlatBtn("Yeniden kontrol et") { Width = Theme.Px(170), Height = Theme.Px(30) };
        recheck.Click += async (s, e) =>
        {
            recheck.Enabled = false;
            _everything.Text = "Kontrol ediliyor…";
            try
            {
                await AppHost.Everything.RecheckAsync().WaitAsync(TimeSpan.FromSeconds(5));
                ShowEverything();
            }
            catch (TimeoutException) { _everything.Text = "Everything yanıt vermiyor (zaman aşımı)."; }
            catch (Exception ex) { Log.Error(ex, "everything-recheck-ui"); _everything.Text = "Kontrol edilemedi: " + ex.Message; }
            finally { recheck.Enabled = true; }
        };
        evRow.Controls.Add(recheck); evRow.Controls.Add(_everything);
        f.Controls.Add(evRow);

        f.Controls.Add(Ui.Text("Pano geçmişi", false, true));
        f.Controls.Add(_clip);
        f.Controls.Add(LabeledRow("Maksimum kayıt:", _clipMax));
        f.Controls.Add(Ui.Text("Açıkken kopyaladığınız metinler yerel veritabanında düz metin olarak saklanır. Parola yöneticilerinin işaretlediği içerik kaydedilmez.", true));

        f.Controls.Add(Ui.Text("Veri", false, true));
        var data = Ui.Row();
        data.Controls.Add(Btn("Arama geçmişini temizle", () => Clear("DELETE FROM SearchHistory", "Arama geçmişi temizlendi.")));
        data.Controls.Add(Btn("Son kullanılanları temizle", () => { Clear("DELETE FROM Usage", "Son kullanılanlar temizlendi."); UsageService.Reload(); }));
        data.Controls.Add(Btn("Pano geçmişini temizle", () => Clear("DELETE FROM ClipboardHistory", "Pano geçmişi temizlendi.")));
        f.Controls.Add(data);
        var data2 = Ui.Row();
        data2.Controls.Add(Btn("Veritabanı yedeği al…", Backup));
        data2.Controls.Add(Btn("Veri klasörünü aç", () => Process.Start(new ProcessStartInfo(Db.Dir) { UseShellExecute = true })?.Dispose()));
        f.Controls.Add(data2);

        var apply = new FlatBtn("Uygula", true) { Width = Theme.Px(140) };
        apply.Margin = new Padding(0, Theme.Px(12), 0, 0);
        apply.Click += (s, e) => Apply();
        f.Controls.Add(apply);
        f.Controls.Add(_msg);
        Controls.Add(f);
        LoadValues();
    }

    static Control LabeledRow(string label, Control c)
    {
        var r = Ui.Row();
        var l = Ui.Text(label, true); l.AutoSize = false; l.Width = Theme.Px(190); l.Height = Theme.Px(28);
        r.Controls.Add(l); r.Controls.Add(c);
        return r;
    }

    static FlatBtn Btn(string text, Action a)
    {
        var b = new FlatBtn(text) { Width = Theme.Px(200), Height = Theme.Px(30), Margin = new Padding(0, 0, Theme.Px(8), 0) };
        b.Click += (s, e) => a();
        return b;
    }

    void ShowEverything() => _everything.Text = AppHost.Everything.Status;

    public void LoadValues()
    {
        try { _startup.Checked = StartupManager.IsEnabled(); } catch { }
        _hotkey.SelectedItem = AppSettings.HotkeyPreset;
        if (_hotkey.SelectedIndex < 0) _hotkey.SelectedIndex = 0;
        _theme.SelectedItem = Theme.NameOf(AppSettings.ThemeId);
        if (_theme.SelectedIndex < 0) _theme.SelectedIndex = 0;
        _backgroundHex = AppSettings.BackgroundColor;
        UpdatePalettePreview();
        UpdateBackgroundPreview();
        _imagePath = AppSettings.BackgroundImagePath;
        _imageOpacity.Value = AppSettings.BackgroundImageOpacity;
        UpdateImagePathText();
        _imageOpacityText.Text = $"{_imageOpacity.Value}% görsel · {100 - _imageOpacity.Value}% tema";
        _transp.Checked = AppSettings.Transparency;
        _low.Checked = AppSettings.LowHardware;
        _limit.Value = AppSettings.ResultLimit;
        int ei = Array.IndexOf(EngineKeys, AppSettings.SearchEngine);
        _engine.SelectedIndex = ei < 0 ? 0 : ei;
        _custom.Text = AppSettings.CustomSearchUrl;
        _clip.Checked = AppSettings.ClipboardEnabled;
        _clipMax.Value = AppSettings.ClipboardMax;
        ShowEverything();
        _msg.Text = AppHost.HotkeyStatus;
    }

    void Apply()
    {
        var errors = new List<string>();
        try { if (_startup.Checked != StartupManager.IsEnabled()) StartupManager.Set(_startup.Checked); }
        catch (Exception ex) { errors.Add("Başlangıç ayarı yazılamadı: " + ex.Message); }

        if (_engine.SelectedIndex == 3)
        {
            var u = _custom.Text.Trim();
            if (!u.Contains("{0}") || !(u.StartsWith("https://") || u.StartsWith("http://")))
            { errors.Add("Özel URL http(s) ile başlamalı ve {0} içermeli. Arama motoru değiştirilmedi."); }
            else { AppSettings.CustomSearchUrl = u; AppSettings.SearchEngine = "custom"; }
        }
        else AppSettings.SearchEngine = EngineKeys[_engine.SelectedIndex];

        AppSettings.HotkeyPreset = _hotkey.SelectedItem?.ToString() ?? "Alt+Space";
        var selectedPalette = Theme.Palettes[Math.Max(0, _theme.SelectedIndex)];
        var themeChanged = AppSettings.ThemeId != selectedPalette.Id || AppSettings.BackgroundColor != _backgroundHex
            || AppSettings.BackgroundImagePath != _imagePath || AppSettings.BackgroundImageOpacity != (int)_imageOpacity.Value;
        AppSettings.ThemeId = selectedPalette.Id;
        AppSettings.BackgroundColor = _backgroundHex;
        AppSettings.BackgroundImagePath = _imagePath;
        AppSettings.BackgroundImageOpacity = (int)_imageOpacity.Value;
        AppSettings.Transparency = _transp.Checked;
        AppSettings.LowHardware = _low.Checked;
        AppSettings.ResultLimit = (int)_limit.Value;
        AppSettings.ClipboardEnabled = _clip.Checked;
        AppSettings.ClipboardMax = (int)_clipMax.Value;

        var hk = AppHost.ApplySettings();
        if (hk != null) errors.Add(hk);
        _msg.ForeColor = errors.Count > 0 ? Theme.Bad : Theme.Ok;
        _msg.Text = errors.Count > 0 ? string.Join("\n", errors) : "Ayarlar uygulandı. " + AppHost.HotkeyStatus;
        if (themeChanged)
        {
            Theme.Apply(AppSettings.ThemeId, AppSettings.BackgroundColor, AppSettings.BackgroundImagePath, AppSettings.BackgroundImageOpacity);
            AppHost.RefreshTheme();
        }
    }

    void ChooseBackgroundImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Arka plan görseli seçin",
            Filter = "Görseller|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tüm dosyalar|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (!string.IsNullOrEmpty(_imagePath) && File.Exists(_imagePath)) dialog.InitialDirectory = Path.GetDirectoryName(_imagePath);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            using var image = Image.FromFile(dialog.FileName);
            if (image.Width <= 0 || image.Height <= 0) return;
            var backgroundDir = Path.Combine(Db.Dir, "Backgrounds");
            Directory.CreateDirectory(backgroundDir);
            var storedPath = Path.Combine(backgroundDir, Path.GetFileName(dialog.FileName));
            if (!string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(storedPath), StringComparison.OrdinalIgnoreCase))
                File.Copy(dialog.FileName, storedPath, true);
            _imagePath = storedPath;
            UpdateImagePathText();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Bu görsel açılamadı: " + ex.Message, "HızlıPanel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void UpdateImagePathText()
    {
        _imagePathText.Text = string.IsNullOrWhiteSpace(_imagePath) ? "Görsel seçilmedi" : Path.GetFileName(_imagePath);
        _imagePathText.AutoEllipsis = true;
        _imagePathText.MaximumSize = new Size(Theme.Px(330), 0);
    }

    void UpdatePalettePreview()
    {
        if (_theme.SelectedIndex < 0 || _theme.SelectedIndex >= Theme.Palettes.Length) return;
        var p = Theme.Palettes[_theme.SelectedIndex];
        _palettePreview.Controls.Clear();
        foreach (var hex in Theme.SwatchesOf(p))
            _palettePreview.Controls.Add(new Panel
            {
                Width = Theme.Px(30), Height = Theme.Px(18), BackColor = ColorTranslator.FromHtml(hex),
                BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, Theme.Px(5), 0)
            });
    }

    void PickBackground()
    {
        var palette = Theme.Palettes[Math.Max(0, _theme.SelectedIndex)];
        var initial = _backgroundHex.Length == 7 ? ColorTranslator.FromHtml(_backgroundHex) : ColorTranslator.FromHtml(palette.Bg);
        using var dialog = new ColorDialog { Color = initial, FullOpen = true, AnyColor = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _backgroundHex = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
        UpdateBackgroundPreview();
    }

    void UpdateBackgroundPreview()
    {
        var hex = _backgroundHex;
        if (hex.Length != 7) hex = Theme.Palettes[Math.Max(0, _theme.SelectedIndex)].Bg;
        _backgroundSample.BackColor = ColorTranslator.FromHtml(hex);
        _backgroundText.Text = _backgroundHex.Length == 7 ? _backgroundHex : "Tema arka planı";
    }

    void Clear(string sql, string done)
    {
        try { Db.Exec(sql); _msg.ForeColor = Theme.Ok; _msg.Text = done; }
        catch (Exception ex) { Log.Error(ex, "settings-clear"); _msg.ForeColor = Theme.Bad; _msg.Text = "Hata: " + ex.Message; }
    }

    void Backup()
    {
        using var d = new SaveFileDialog { Filter = "SQLite|*.db", FileName = $"hizlipanel-yedek-{DateTime.Now:yyyyMMdd}.db" };
        if (d.ShowDialog() != DialogResult.OK) return;
        try { Db.Backup(d.FileName); _msg.ForeColor = Theme.Ok; _msg.Text = "Yedek alındı: " + d.FileName; }
        catch (Exception ex) { Log.Error(ex, "backup"); _msg.ForeColor = Theme.Bad; _msg.Text = "Yedek alınamadı: " + ex.Message; }
    }
}
