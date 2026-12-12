using HizliPanel.UI.Themes;

namespace HizliPanel.UI.Controls;

public static class Ui
{
    public static T Dark<T>(T c) where T : Control
    {
        c.BackColor = Theme.Panel2; c.ForeColor = Theme.Text; c.Font = Theme.F10; return c;
    }

    public static Label Text(string text, bool muted = false, bool bold = false) => new()
    {
        Text = text, AutoSize = true, ForeColor = muted ? Theme.Muted : Theme.Text,
        Font = bold ? Theme.F10B : Theme.F10, BackColor = Color.Transparent, Margin = new Padding(0, Theme.Px(6), Theme.Px(8), Theme.Px(2))
    };

    public static CheckBox Check(string text) => new()
    {
        Text = text, AutoSize = true, ForeColor = Theme.Text, Font = Theme.F10, BackColor = Color.Transparent,
        Margin = new Padding(0, Theme.Px(4), 0, Theme.Px(4))
    };

    public static TextBox Box(int width, string placeholder = "") => Dark(new TextBox
    {
        Width = Theme.Px(width), PlaceholderText = placeholder, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, Theme.Px(8), Theme.Px(6))
    });

    public static ComboBox Combo(int width, params string[] items)
    {
        var c = Dark(new ComboBox { Width = Theme.Px(width), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat });
        c.Items.AddRange(items);
        return c;
    }

    public static FlowLayoutPanel Row() => new()
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, FlowDirection = FlowDirection.LeftToRight, WrapContents = false,
        BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, Theme.Px(4))
    };

    public static bool Confirm(string text) =>
        MessageBox.Show(text, "HızlıPanel", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
