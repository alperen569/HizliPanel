using System.Runtime.InteropServices;
using System.Text;
using HizliPanel.Database;
using HizliPanel.Models;
using HizliPanel.Search.Ranking;
using HizliPanel.Utilities;

namespace HizliPanel.Search.Providers;

/// <summary>
/// Everything IPC/SDK entegrasyonu (Everything64.dll, voidtools SDK). DLL uygulama klasöründe olmalıdır;
/// uygulama Everything'i kendisi kurmaz/indirmez. Çalışmıyorsa sağlayıcı sessizce devre dışı kalır.
/// Everything SDK iş parçacığı güvenli değildir; tüm çağrılar kilit altındadır.
/// </summary>
public sealed class EverythingSearchProvider : ISearchProvider
{
    static class Native
    {
        const string Dll = "Everything64.dll";
        [DllImport(Dll, CharSet = CharSet.Unicode)] public static extern void Everything_SetSearchW(string s);
        [DllImport(Dll)] public static extern void Everything_SetMax(uint max);
        [DllImport(Dll)] public static extern void Everything_Reset();
        [DllImport(Dll)] public static extern bool Everything_QueryW(bool wait);
        [DllImport(Dll)] public static extern uint Everything_GetNumResults();
        [DllImport(Dll, CharSet = CharSet.Unicode)] public static extern uint Everything_GetResultFullPathNameW(uint index, StringBuilder buf, uint size);
        [DllImport(Dll)] public static extern bool Everything_IsFolderResult(uint index);
        [DllImport(Dll)] public static extern uint Everything_GetLastError();
        [DllImport(Dll)] public static extern bool Everything_IsDBLoaded();
    }

    static readonly object Gate = new();
    readonly object _checkTaskLock = new();
    Task _checkTask = Task.CompletedTask;
    long _checkedAt;
    volatile bool _avail;
    public string Status { get; private set; } = "Denetlenmedi";

    public string Name => "Everything";
    public bool Supports(SearchCategory c) => c is SearchCategory.All or SearchCategory.Files or SearchCategory.Folders;

    public bool IsAvailable
    {
        get
        {
            if (Interlocked.Read(ref _checkedAt) == 0 || Environment.TickCount64 - Interlocked.Read(ref _checkedAt) >= 5000)
                _ = RecheckAsync();
            return _avail;
        }
    }

    public void Recheck() => _ = RecheckAsync();

    public Task RecheckAsync()
    {
        lock (_checkTaskLock)
        {
            if (!_checkTask.IsCompleted) return _checkTask;
            _checkTask = Task.Run(RecheckCore);
            return _checkTask;
        }
    }

    void RecheckCore()
    {
        lock (Gate)
        {
            Interlocked.Exchange(ref _checkedAt, Environment.TickCount64);
            try
            {
                if (!Environment.Is64BitProcess) { _avail = false; Status = "Bu sürüm yalnızca x64 Everything64.dll ile test kurgusundadır"; return; }
                if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "Everything64.dll")))
                { _avail = false; Status = "Everything64.dll (SDK) uygulama klasöründe bulunamadı — yerel arama kullanılıyor"; return; }
                _avail = Native.Everything_IsDBLoaded();
                Status = _avail ? "Hazır (IPC bağlı)" : "Everything çalışmıyor veya veritabanı yüklenmedi — yerel arama kullanılıyor";
            }
            catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
            { _avail = false; Status = "Everything DLL yüklenemedi (" + ex.GetType().Name + ")"; }
            catch (Exception ex) { _avail = false; Status = "Hata: " + ex.Message; Log.Error(ex, "everything-check"); }
        }
    }

    public Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory cat, int limit, CancellationToken ct)
    {
        if (!IsAvailable) return SearchHelpers.Empty;
        return Task.Run<IReadOnlyList<SearchResult>>(() =>
        {
            var list = new List<SearchResult>();
            var nq = TextUtil.Norm(query);
            lock (Gate)
            {
                try
                {
                    var q = cat == SearchCategory.Folders ? "folder: " + query : cat == SearchCategory.Files ? "file: " + query : query;
                    Native.Everything_Reset();
                    Native.Everything_SetSearchW(q);
                    Native.Everything_SetMax((uint)Math.Min(200, limit * 3));
                    if (!Native.Everything_QueryW(true))
                    {
                        _avail = false; _checkedAt = Environment.TickCount64;
                        Status = "IPC sorgusu başarısız (hata " + Native.Everything_GetLastError() + ")";
                        return list;
                    }
                    uint n = Native.Everything_GetNumResults();
                    var sb = new StringBuilder(32768);
                    for (uint i = 0; i < n && !ct.IsCancellationRequested; i++)
                    {
                        sb.Clear();
                        Native.Everything_GetResultFullPathNameW(i, sb, (uint)sb.Capacity);
                        var path = sb.ToString();
                        bool isFolder = Native.Everything_IsFolderResult(i);
                        var name = Path.GetFileName(path);
                        if (name.Length == 0) name = path;
                        var s = Ranker.MatchNorm(TextUtil.Norm(name), nq);
                        if (s <= 0) s = 25;
                        list.Add(new SearchResult
                        {
                            Title = name, Description = Path.GetDirectoryName(path) ?? path, Target = path,
                            Kind = isFolder ? ResultKind.Folder : ResultKind.File,
                            Category = isFolder ? SearchCategory.Folders : SearchCategory.Files,
                            Score = isFolder ? s : s - 5
                        });
                    }
                }
                catch (Exception ex) { Log.Error(ex, "everything-search"); _avail = false; Status = "Hata: " + ex.Message; }
            }
            return list.OrderByDescending(r => r.Score).Take(limit).ToList();
        }, ct);
    }
}
