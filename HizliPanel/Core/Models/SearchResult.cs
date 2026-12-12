namespace HizliPanel.Models;

public enum SearchCategory { All = 0, Apps, Files, Folders, Web, Commands, Calc, Notes, History }
public enum ResultKind { App, File, Folder, Url, Command, Calc, Note, Clip }

public sealed class SearchResult
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public SearchCategory Category { get; set; }
    public ResultKind Kind { get; set; }
    /// <summary>Yol, URL, komut dosyası, hesap sonucu, not Id'si ya da pano metni.</summary>
    public string Target { get; set; } = "";
    public string Arguments { get; set; }
    public double Score { get; set; }
    public DateTime? LastUsed { get; set; }
    public bool IsFavorite { get; set; }
    /// <summary>"custom" (kullanıcı komutu), "websearch" gibi iç işaretler.</summary>
    public string Tag { get; set; }
}
