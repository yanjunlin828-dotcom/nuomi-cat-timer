using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Nuomi;

internal abstract class Desktop : IDisposable
{
    public static Desktop Create() => OperatingSystem.IsMacOS() ? new MacDesktop() : OperatingSystem.IsWindows() ? new WinDesktop() :
        throw new PlatformNotSupportedException("目前支持 macOS 和 Windows");
    protected static nint Handle(Window w) => w.TryGetPlatformHandle()?.Handle ?? 0;
    public abstract void Attach(Window w, bool panel, bool main);
    public abstract bool Busy(Window w, Screen display);
    public abstract uint State
    {
        get;
    }
    public abstract long Front
    {
        get;
    }
    public abstract bool Top(Window w);
    protected abstract Point Pointer(Window w);
    protected abstract void Ignore(Window w, bool value);
    public virtual void Dispose()
    {
    }
    readonly Dictionary<Window, bool> ignored = new();

    // Native click-through is distinct from IsHitTestVisible inside a XAML tree.
    public void HitTest(Window w, Func<Point, bool> accepts, bool capture = false)
    {
        if (!w.IsVisible || Handle(w) == 0)
            return;
        var p = Pointer(w);
        if (w is Floating floating && floating.Peach)
            floating.Animate(p, Environment.TickCount64);
        SetPassThrough(w, !capture && !accepts(p));
    }
    internal void SetPassThrough(Window w, bool pass)
    {
        if (!ignored.TryGetValue(w, out bool old) || old != pass)
        {
            Ignore(w, pass);
            ignored[w] = pass;
        }
    }
}

internal sealed class MacDesktop : Desktop
{
    const string Lib = "NuomiMac";
    [DllImport(Lib)] static extern void nuomi_watch();
    [DllImport(Lib)] static extern uint nuomi_state();
    [DllImport(Lib)] static extern int nuomi_front();
    [DllImport(Lib)] static extern int nuomi_busy(nint h);
    [DllImport(Lib)] static extern int nuomi_top(nint h);
    [DllImport(Lib)] static extern void nuomi_overlay(nint h);
    [DllImport(Lib)] static extern void nuomi_mouse(nint h, out double x, out double y);
    [DllImport(Lib)] static extern void nuomi_ignore(nint h, int value);
    public MacDesktop() => nuomi_watch();
    public override uint State => nuomi_state();
    public override long Front => nuomi_front();
    public override bool Top(Window w) => nuomi_top(Handle(w)) != 0;
    public override void Attach(Window w, bool panel, bool main) => nuomi_overlay(Handle(w));
    public override bool Busy(Window w, Screen display) => nuomi_busy(Handle(w)) != 0;
    protected override Point Pointer(Window w)
    {
        nuomi_mouse(Handle(w), out var x, out var y);
        return new Point(x, y);
    }
    protected override void Ignore(Window w, bool value) => nuomi_ignore(Handle(w), value ? 1 : 0);
}

internal sealed class WinDesktop : Desktop
{
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds
    {
        public int left, top, right, bottom;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Coord
    {
        public int x, y;
    }
    const string User = "user32.dll";
    [DllImport(User, EntryPoint = "GetWindowLongW")] static extern int Style(nint h, int index);
    [DllImport(User, EntryPoint = "SetWindowLongW")] static extern int SetStyle(nint h, int index, int style);
    [DllImport(User)] static extern nint GetForegroundWindow();
    [DllImport(User)] static extern nint GetShellWindow();
    [DllImport(User)] static extern bool GetWindowRect(nint h, out Bounds rect);
    [DllImport(User)] static extern bool IsZoomed(nint h);
    [DllImport(User, CharSet = CharSet.Unicode)] static extern int GetClassName(nint h, System.Text.StringBuilder name, int length);
    [DllImport(User)] static extern bool GetCursorPos(out Coord point);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    [DllImport("wtsapi32.dll")] static extern bool WTSRegisterSessionNotification(nint h, int scope);
    [DllImport("wtsapi32.dll")] static extern bool WTSUnRegisterSessionNotification(nint h);
    nint listener;
    uint generation;
    bool locked, sleeping;
    public override uint State => (generation << 1) | (locked || sleeping ? 1u : 0u);
    public override long Front => GetForegroundWindow();
    public override bool Top(Window w) => (Style(Handle(w), -20) & 8) != 0;
    protected override Point Pointer(Window w)
    {
        GetCursorPos(out var p);
        return w.PointToClient(new PixelPoint(p.x, p.y));
    }
    protected override void Ignore(Window w, bool value)
    {
        nint h = Handle(w);
        int style = Style(h, -20);
        SetStyle(h, -20, value ? style | 0x20 : style & ~0x20);
    }
    public override void Attach(Window w, bool panel, bool main)
    {
        nint h = Handle(w);
        if (h == 0)
            return;
        SetStyle(h, -20, Style(h, -20) | 0x80 | (panel ? 0 : 0x08000000));
        if (main && listener == 0)
        {
            listener = h;
            WTSRegisterSessionNotification(h, 0);
            Win32Properties.AddWndProcHookCallback(w, WndProc);
        }
    }
    nint WndProc(nint h, uint message, nint wParam, nint lParam, ref bool handled)
    {
        // WM_WTSSESSION_CHANGE and WM_POWERBROADCAST
        if (message == 0x2b1 && (wParam == 7 || wParam == 8))
        {
            locked = wParam == 7;
            generation++;
        }
        if (message == 0x218 && (wParam == 4 || wParam == 7 || wParam == 18))
        {
            sleeping = wParam == 4;
            generation++;
        }
        return 0;
    }
    public override bool Busy(Window w, Screen display)
    {
        if (SHQueryUserNotificationState(out int q) == 0 && (q == 3 || q == 4))
            return true;
        var h = GetForegroundWindow();
        if (h == 0 || h == GetShellWindow() || !GetWindowRect(h, out var b) || IsZoomed(h))
            return false;
        var name = new System.Text.StringBuilder(128);
        GetClassName(h, name, 128);
        if (name.ToString() is "WorkerW" or "Progman")
            return false;
        var r = display.Bounds;
        return b.left <= r.X && b.top <= r.Y && b.right >= r.Right && b.bottom >= r.Bottom;
    }
    public override void Dispose()
    {
        if (listener != 0)
            WTSUnRegisterSessionNotification(listener);
    }
}
