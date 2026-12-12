using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;

namespace HizliPanel.UI.Themes;

public sealed record ThemePalette(
    string Id, string Name, string Bg, string Panel, string Panel2, string Border,
    string Accent, string AccentDim, string Text, string Muted, string OnAccent);

/// <summary>Paletler ve etkin arayüz renkleri.</summary>
public static class Theme
{
    static Color C(string h) => ColorTranslator.FromHtml(h);

    public static readonly ThemePalette[] Palettes =
    {
        new("amber", "Koyu Amber", "#18181B", "#222226", "#2B2B31", "#3A3A42", "#FFB000", "#3B2F0E", "#ECECEF", "#9A9AA6", "#18181B"),
        new("ocean", "Okyanus", "#F0EFE0", "#FAFAF3", "#83D7EA", "#4688BD", "#304B8E", "#DCEAF0", "#172435", "#526579", "#FFFFFF"),
        new("abyss", "Derin Deniz", "#0B132B", "#1C2541", "#3A506B", "#526B83", "#5BC0BE", "#203849", "#F3F6FA", "#B7C6D3", "#0B132B"),
        new("terracotta", "Terakota", "#F3B6B6", "#F9DEDA", "#E29B6A", "#CE4F2F", "#8E1523", "#F0D4D3", "#3A2022", "#77565A", "#FFFFFF"),
        new("sand", "Kum ve Turkuaz", "#EFE8DD", "#F8F4EC", "#76ABAE", "#303841", "#FF5722", "#F9DDD1", "#303841", "#59636B", "#202A31"),
        new("forest", "Orman", "#10231D", "#1A362D", "#285143", "#3C705D", "#A7D7B6", "#294439", "#F2F8F3", "#B1C7BA", "#10231D"),
        new("lavender", "Lavanta", "#211A31", "#2F2644", "#493B63", "#66557E", "#CBB8F2", "#3C3152", "#F6F1FC", "#C7BBD6", "#211A31"),
        new("graphite", "Grafit", "#20252B", "#2A3139", "#37424D", "#536170", "#7ED6C2", "#2C4743", "#F1F4F6", "#B7C0C9", "#17201E")
    };

    static ThemePalette _current = Palettes[0];
    public static ThemePalette Current => _current;

    public static Color Bg { get; private set; } = C("#18181B");
    public static Color Panel { get; private set; } = C("#222226");
    public static Color Panel2 { get; private set; } = C("#2B2B31");
    public static Color Border { get; private set; } = C("#3A3A42");
    public static Color Amber { get; private set; } = C("#FFB000");
    public static Color AmberDim { get; private set; } = C("#3B2F0E");
    public static Color Text { get; private set; } = C("#ECECEF");
    public static Color Muted { get; private set; } = C("#9A9AA6");
    public static Color Ok { get; private set; } = C("#46C26B");
    public static Color Bad { get; private set; } = C("#E5484D");
    public static Color OnAmber { get; private set; } = C("#18181B");

    public static SolidBrush BgBrush { get; private set; } = new(Bg);
    public static SolidBrush SelBrush { get; private set; } = new(AmberDim);
    public static SolidBrush AmberBrush { get; private set; } = new(Amber);
    public static SolidBrush PanelBrush { get; private set; } = new(Panel);
    public static SolidBrush Panel2Brush { get; private set; } = new(Panel2);
    static Bitmap _backgroundImage;
    static float _backgroundImageOpacity;

    public static readonly Font F8 = new("Segoe UI", 8.25f), F9 = new("Segoe UI", 9f), F10 = new("Segoe UI", 10f),
        F10B = new("Segoe UI Semibold", 10.5f), F14 = new("Segoe UI", 14f), F16 = new("Segoe UI Semibold", 16f),
        F18 = new("Segoe UI", 18f), Sym = new("Segoe UI Symbol", 11f);

    public static string NameOf(string id) => Palettes.FirstOrDefault(p => p.Id == id)?.Name ?? Palettes[0].Name;

    public static string[] SwatchesOf(ThemePalette palette) => palette.Id switch
    {
        "terracotta" => new[] { "#8E1523", "#CE4F2F", "#E29B6A", "#F3B6B6" },
        _ => new[] { palette.Bg, palette.Panel2, palette.Border, palette.Accent }
    };

    public static void Apply(string id, string backgroundHex = "", string imagePath = "", int imageOpacity = 0)
    {
        _current = Palettes.FirstOrDefault(p => p.Id == id) ?? Palettes[0];
        var paletteBg = C(_current.Bg);
        int rgb = 0;
        var customBg = backgroundHex?.Length == 7 && backgroundHex[0] == '#'
            && int.TryParse(backgroundHex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb);
        Bg = customBg ? Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255) : paletteBg;

        if (customBg)
        {
            var dark = Brightness(Bg) < 0.52;
            Text = dark ? C("#F3F5F7") : C("#202833");
            Muted = Mix(Text, Bg, 0.42f);
            Amber = C(_current.Accent);
            AmberDim = Mix(Bg, Amber, 0.18f);
            Panel = Mix(Bg, Amber, 0.045f);
            Panel2 = Mix(Bg, Amber, 0.11f);
            Border = Mix(Bg, Text, 0.20f);
            OnAmber = Brightness(Amber) > 0.58 ? C("#202833") : C("#FFFFFF");
        }
        else
        {
            Panel = C(_current.Panel); Panel2 = C(_current.Panel2); Border = C(_current.Border);
            Amber = C(_current.Accent); AmberDim = C(_current.AccentDim);
            Text = C(_current.Text); Muted = C(_current.Muted); OnAmber = C(_current.OnAccent);
        }

        BgBrush = ReplaceBrush(BgBrush, Bg); SelBrush = ReplaceBrush(SelBrush, AmberDim);
        AmberBrush = ReplaceBrush(AmberBrush, Amber); PanelBrush = ReplaceBrush(PanelBrush, Panel);
        Panel2Brush = ReplaceBrush(Panel2Brush, Panel2);
        LoadBackgroundImage(imagePath, imageOpacity);
    }

    static void LoadBackgroundImage(string path, int opacity)
    {
        _backgroundImage?.Dispose();
        _backgroundImage = null;
        _backgroundImageOpacity = Math.Clamp(opacity, 0, 100) / 100f;
        if (string.IsNullOrWhiteSpace(path) || _backgroundImageOpacity <= 0 || !File.Exists(path)) return;

        try
        {
            using var source = Image.FromFile(path);
            var scale = Math.Min(1d, 1280d / Math.Max(source.Width, source.Height));
            var width = Math.Max(1, (int)Math.Round(source.Width * scale));
            var height = Math.Max(1, (int)Math.Round(source.Height * scale));
            var image = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(image))
            {
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, new Rectangle(0, 0, width, height));
            }
            _backgroundImage = image;
        }
        catch { _backgroundImage = null; }
    }

    public static void DrawBackground(Graphics g, Rectangle bounds, Size canvasSize, Point origin)
    {
        using var brush = new SolidBrush(Bg);
        g.FillRectangle(brush, bounds);
        if (_backgroundImage == null || _backgroundImageOpacity <= 0 || canvasSize.Width <= 0 || canvasSize.Height <= 0) return;

        using var attributes = new ImageAttributes();
        var matrix = new ColorMatrix { Matrix33 = _backgroundImageOpacity };
        attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
        var destination = new Rectangle(-origin.X, -origin.Y, canvasSize.Width, canvasSize.Height);
        var targetRatio = (float)canvasSize.Width / canvasSize.Height;
        var imageRatio = (float)_backgroundImage.Width / _backgroundImage.Height;
        float sx = 0, sy = 0, sw = _backgroundImage.Width, sh = _backgroundImage.Height;
        if (imageRatio > targetRatio)
        {
            sw = _backgroundImage.Height * targetRatio;
            sx = (_backgroundImage.Width - sw) / 2f;
        }
        else
        {
            sh = _backgroundImage.Width / targetRatio;
            sy = (_backgroundImage.Height - sh) / 2f;
        }
        g.DrawImage(_backgroundImage, destination, sx, sy, sw, sh, GraphicsUnit.Pixel, attributes);
    }

    static SolidBrush ReplaceBrush(SolidBrush brush, Color color)
    {
        brush.Dispose();
        return new SolidBrush(color);
    }

    static float Brightness(Color c) => (0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B) / 255f;

    static Color Mix(Color a, Color b, float amount)
    {
        amount = Math.Clamp(amount, 0f, 1f);
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * amount),
            (int)(a.G + (b.G - a.G) * amount),
            (int)(a.B + (b.B - a.B) * amount));
    }

    static float _scale;
    public static int Px(int v)
    {
        if (_scale == 0) { using var g = Graphics.FromHwnd(IntPtr.Zero); _scale = g.DpiX / 96f; }
        return (int)Math.Round(v * _scale);
    }

    public static GraphicsPath Round(Rectangle r, int rad)
    {
        int d = Math.Max(2, rad * 2);
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void StyleGrid(DataGridView g)
    {
        g.BackgroundColor = Bg; g.BorderStyle = BorderStyle.None; g.GridColor = Border;
        g.EnableHeadersVisualStyles = false; g.RowHeadersVisible = false;
        g.ReadOnly = true; g.AllowUserToAddRows = false; g.AllowUserToDeleteRows = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.MultiSelect = true;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.ColumnHeadersDefaultCellStyle.BackColor = Panel2;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        g.ColumnHeadersDefaultCellStyle.Font = F9;
        g.DefaultCellStyle.BackColor = Panel; g.DefaultCellStyle.ForeColor = Text; g.DefaultCellStyle.Font = F10;
        g.DefaultCellStyle.SelectionBackColor = AmberDim; g.DefaultCellStyle.SelectionForeColor = Text;
        g.RowTemplate.Height = Px(28);
    }
}
