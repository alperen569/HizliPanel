using System.Globalization;
using HizliPanel.Database;
using HizliPanel.Windows;

namespace HizliPanel.Services;

/// <summary>
/// İsteğe bağlı pano geçmişi. Olay tabanlıdır (AddClipboardFormatListener) — döngü/zamanlayıcı yoktur.
/// Kapalıyken dinleyici kaydedilmez ve hiçbir içerik okunmaz/kaydedilmez.
/// </summary>
public sealed class ClipboardService : NativeWindow, IDisposable
{
    static bool _ignore;
    bool _on;

    public ClipboardService() => CreateHandle(new CreateParams { Parent = (IntPtr)(-3) }); // HWND_MESSAGE

    public static void IgnoreNext() => _ignore = true;

    public void SetEnabled(bool on)
    {
        if (on == _on) return;
        _on = on;
        if (on) NativeMethods.AddClipboardFormatListener(Handle);
        else NativeMethods.RemoveClipboardFormatListener(Handle);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_CLIPBOARDUPDATE && _on) OnChanged();
        base.WndProc(ref m);
    }

    void OnChanged()
    {
        if (_ignore) { _ignore = false; return; }
        try
        {
            if (!Clipboard.ContainsText()) return;
            var d = Clipboard.GetDataObject();
            if (d == null) return;
            // Parola yöneticilerinin kullandığı "kaydetme" işaretleri
            if (d.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing")) return;
            if (d.GetDataPresent("CanIncludeInClipboardHistory"))
            {
                try
                {
                    if (d.GetData("CanIncludeInClipboardHistory") is MemoryStream ms && ms.Length > 0 && ms.ReadByte() == 0) return;
                }
                catch { return; }
            }
            var text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text) || text.Length > 20000) return;
            Db.Exec("DELETE FROM ClipboardHistory WHERE Text = @t", ("@t", text));
            Db.Exec("INSERT INTO ClipboardHistory(Text, Ts) VALUES(@t, @ts)", ("@t", text), ("@ts", DateTime.Now.ToString("s", CultureInfo.InvariantCulture)));
            Db.Exec("DELETE FROM ClipboardHistory WHERE Id NOT IN (SELECT Id FROM ClipboardHistory ORDER BY Id DESC LIMIT @n)", ("@n", AppSettings.ClipboardMax));
        }
        catch (Exception ex) { Log.Error(ex, "clipboard-changed"); }
    }

    public void Dispose()
    {
        SetEnabled(false);
        if (Handle != IntPtr.Zero) DestroyHandle();
    }
}
