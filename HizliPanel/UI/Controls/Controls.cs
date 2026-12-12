using System.Drawing.Drawing2D;
using HizliPanel.Models;
using HizliPanel.UI.Themes;

namespace HizliPanel.UI.Controls;

public class FlatBtn : Button
{
    public FlatBtn(string text, bool primary = false)
    {
        Text = text;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 1;
        FlatAppearance.BorderColor = primary ? Theme.Amber : Theme.Border;
        BackColor = primary ? Theme.Amber : Theme.Panel2;
        ForeColor = primary ? Theme.OnAmber : Theme.Text;
        FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(255, 196, 51) : Color.FromArgb(54, 54, 62);
        Font = Theme.F10;
        Height = Theme.Px(34);
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        TabStop = false;
    }
}

public sealed class IconButton : Label
{
    readonly Color _normal;
    public IconButton(string glyph)
    {
        Text = glyph; Font = Theme.Sym; ForeColor = _normal = Theme.Muted;
        TextAlign = ContentAlignment.MiddleCenter; Cursor = Cursors.Hand;
        Width = Theme.Px(36); Dock = DockStyle.Right;
        MouseEnter += (s, e) => ForeColor = Theme.Amber;
        MouseLeave += (s, e) => ForeColor = _normal;
    }
}

/// <summary>Arama kutusunu çevreleyen yuvarlatılmış panel (büyüteç + metin kutusu + temizle).</summary>
public sealed class SearchBox : Panel
{
    public readonly TextBox Input = new();
    public readonly Label Clear = new();

    public SearchBox()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Height = Theme.Px(66);
        Dock = DockStyle.Top;
        Input.BorderStyle = BorderStyle.None;
        Input.BackColor = Theme.Panel2;
        Input.ForeColor = Theme.Text;
        Input.Font = Theme.F18;
        Clear.Text = "✕"; Clear.Font = Theme.Sym; Clear.ForeColor = Theme.Muted; Clear.BackColor = Theme.Panel2;
        Clear.Cursor = Cursors.Hand; Clear.TextAlign = ContentAlignment.MiddleCenter; Clear.Width = Theme.Px(28);
        Clear.MouseEnter += (s, e) => Clear.ForeColor = Theme.Amber;
        Clear.MouseLeave += (s, e) => Clear.ForeColor = Theme.Muted;
        Controls.Add(Input); Controls.Add(Clear);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int left = Theme.Px(56);
        Input.Left = left;
        Input.Width = Math.Max(50, Width - left - Theme.Px(56));
        Input.Top = (Height - Input.Height) / 2;
        Clear.Height = Theme.Px(28);
        Clear.Left = Width - Theme.Px(24) - Clear.Width;
        Clear.Top = (Height - Clear.Height) / 2;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(Theme.Px(12), Theme.Px(6), Width - Theme.Px(24), Height - Theme.Px(12));
        using var gp = Theme.Round(r, Theme.Px(12));
        g.FillPath(Theme.Panel2Brush, gp);
        using var pen = new Pen(Input.Focused ? Theme.Amber : Theme.Border, 1.5f);
        g.DrawPath(pen, gp);
        // büyüteç
        using var mp = new Pen(Theme.Amber, 2f);
        int cx = Theme.Px(34), cy = Height / 2 - Theme.Px(2), rad = Theme.Px(7);
        g.DrawEllipse(mp, cx - rad, cy - rad, rad * 2, rad * 2);
        g.DrawLine(mp, cx + rad - 1, cy + rad - 1, cx + rad + Theme.Px(6), cy + rad + Theme.Px(6));
    }
}

public sealed class CategoryBar : Control
{
    public static readonly string[] Names = { "Hepsi", "Uygulamalar", "Dosyalar", "Klasörler", "Web", "Komutlar", "Hesaplama", "Notlar", "Geçmiş" };
    int _sel;
    readonly Rectangle[] _rects = new Rectangle[Names.Length];
    public event EventHandler Changed;
    public SearchCategory Selected => (SearchCategory)_sel;

    public CategoryBar()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, false);
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent; Height = Theme.Px(36); Dock = DockStyle.Top; Cursor = Cursors.Hand; TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var form = FindForm();
        var origin = form == null ? Point.Empty : form.PointToClient(PointToScreen(Point.Empty));
        Theme.DrawBackground(g, ClientRectangle, form?.ClientSize ?? ClientSize, origin);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int x = Theme.Px(12);
        for (int i = 0; i < Names.Length; i++)
        {
            var sz = TextRenderer.MeasureText(Names[i], Theme.F9);
            var r = new Rectangle(x, Theme.Px(4), sz.Width + Theme.Px(18), Height - Theme.Px(10));
            _rects[i] = r;
            if (i == _sel)
            {
                using var gp = Theme.Round(r, r.Height / 2);
                g.FillPath(Theme.SelBrush, gp);
                using var pen = new Pen(Theme.Amber);
                g.DrawPath(pen, gp);
            }
            TextRenderer.DrawText(g, Names[i], Theme.F9, r, i == _sel ? Theme.Amber : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            x = r.Right + Theme.Px(4);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        for (int i = 0; i < _rects.Length; i++)
            if (_rects[i].Contains(e.Location)) { Select(i); return; }
    }

    public void Select(int i, bool raise = true)
    {
        if (i == _sel) return;
        _sel = i;
        Invalidate();
        if (raise) Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Next(int d) => Select((_sel + d + Names.Length) % Names.Length);
}
