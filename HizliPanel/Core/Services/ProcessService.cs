using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using HizliPanel.Database;
using HizliPanel.Models;

namespace HizliPanel.Services;

/// <summary>Sonuçları açar. Kullanıcı girdisi hiçbir zaman shell komutuna eklenmez; hedefler ProcessStartInfo ile ayrı alanlarda verilir.</summary>
public static class ProcessService
{
    /// <returns>İşlem başarıyla başlatıldıysa true.</returns>
    public static bool Open(SearchResult r, bool admin)
    {
        try
        {
            switch (r.Kind)
            {
                case ResultKind.Calc:
                case ResultKind.Clip:
                    return CopyText(GetCopyText(r));
                case ResultKind.Note:
                    AppHost.ShowControlCenter("notes", "id:" + r.Target);
                    return true;
                case ResultKind.Url:
                    return OpenUrl(r.Target);
                case ResultKind.Command:
                    if (r.Tag == "custom")
                    {
                        var ask = MessageBox.Show($"Özel komut çalıştırılacak:\n\n{r.Target} {r.Arguments}\n\nDevam edilsin mi?",
                            "HızlıPanel", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (ask != DialogResult.Yes) return false;
                    }
                    return Start(r.Target, r.Arguments, admin);
                default:
                    return Start(r.Target, null, admin && r.Kind != ResultKind.Folder);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "open");
            MessageBox.Show("Açılamadı: " + ex.Message, "HızlıPanel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    static bool Start(string file, string args, bool admin)
    {
        var psi = new ProcessStartInfo(file) { UseShellExecute = true };
        if (!string.IsNullOrWhiteSpace(args)) psi.Arguments = args;
        if (admin) psi.Verb = "runas";
        try { Process.Start(psi)?.Dispose(); return true; }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { return false; } // UAC iptal edildi
    }

    public static bool OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps))
        {
            MessageBox.Show("Geçersiz web adresi.", "HızlıPanel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        if (!NetworkInterface.GetIsNetworkAvailable())
        {
            MessageBox.Show("Web araması internet bağlantısı gerektirir. Şu anda bağlı görünmüyorsunuz.\nDiğer tüm özellikler çevrimdışı çalışır.",
                "HızlıPanel", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        // Windows'un varsayılan URL işleyicisi (varsayılan tarayıcı)
        Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        return true;
    }

    public static void Reveal(SearchResult r)
    {
        try
        {
            if (r.Kind is ResultKind.App or ResultKind.File or ResultKind.Folder or ResultKind.Command && (File.Exists(r.Target) || Directory.Exists(r.Target)))
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{r.Target}\"") { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex) { Log.Error(ex, "reveal"); }
    }

    public static string GetCopyText(SearchResult r)
    {
        if (r.Kind == ResultKind.Note)
            return Db.Scalar<string>("SELECT Body FROM Notes WHERE Id=@i", r.Title, ("@i", long.TryParse(r.Target, out var id) ? id : -1));
        return r.Target;
    }

    public static bool CopyText(string text)
    {
        try
        {
            if (string.IsNullOrEmpty(text)) return false;
            ClipboardService.IgnoreNext();
            Clipboard.SetText(text);
            return true;
        }
        catch (Exception ex) { Log.Error(ex, "clipboard-set"); return false; }
    }
}
