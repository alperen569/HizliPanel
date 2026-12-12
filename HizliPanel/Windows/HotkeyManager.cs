using System.Runtime.InteropServices;

namespace HizliPanel.Windows;

/// <summary>RegisterHotKey tabanlı global kısayol. Mesaj-only pencere kullanır; polling yoktur.</summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    const int Id = 0x4850;
    bool _registered;
    public event Action Pressed;
    public int LastError { get; private set; }

    public HotkeyManager() => CreateHandle(new CreateParams { Parent = (IntPtr)(-3) });

    public bool Register(uint mods, uint vk)
    {
        Unregister();
        _registered = NativeMethods.RegisterHotKey(Handle, Id, mods | NativeMethods.MOD_NOREPEAT, vk);
        LastError = _registered ? 0 : Marshal.GetLastWin32Error(); // 1409 = başka uygulama kullanıyor
        return _registered;
    }

    public void Unregister()
    {
        if (_registered) NativeMethods.UnregisterHotKey(Handle, Id);
        _registered = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == Id) Pressed?.Invoke();
        base.WndProc(ref m);
    }

    public void Dispose() { Unregister(); if (Handle != IntPtr.Zero) DestroyHandle(); }
}
