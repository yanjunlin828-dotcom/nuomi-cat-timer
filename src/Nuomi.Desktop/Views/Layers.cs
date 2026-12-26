using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Automation;
using static Nuomi.Art;

namespace Nuomi;

internal static class Layout
{
    // NSWindow positions use points. Win32 desktop coordinates use physical pixels.
    public static double Scale(Screen screen) => OperatingSystem.IsMacOS() ? 1 : screen.Scaling;
    public static int Px(double value, double scale) => (int)Math.Round(value * scale);
    public static PixelPoint Pin(PixelRect r, int x, int y, double width, double height, double scale)
    {
        return new PixelPoint(Math.Clamp(x, r.X, Math.Max(r.X, r.Right - Px(width, scale))),
            Math.Clamp(y, r.Y, Math.Max(r.Y, r.Bottom - Px(height, scale))));
    }
    public static PixelPoint Dock(PixelRect r, double k, bool left, double fraction, bool flush = false)
    {
        int pad = Px(9, k), size = Px(64, k), range = Math.Max(0, r.Height - size);
        int offset = Math.Clamp((int)Math.Round(range * fraction), Math.Min(range / 2, pad), Math.Max(range / 2, range - pad));
        int gap = flush ? 0 : pad;
        return Pin(r, left ? r.X + gap : r.Right - size - gap, r.Y + offset, 64, 64, k);
    }
    public static string Id(Screen monitor) => monitor.DisplayName ?? monitor.Bounds.ToString();
}

internal class Layer : Window
{
    readonly Desktop desktop;
    readonly bool panel, main;
    public bool ShuttingDown;
    public Layer(Desktop desktop, double width, double height, bool panel = false, bool main = false)
    {
        this.desktop = desktop;
        this.panel = panel;
        this.main = main;
        Title = panel ? "悄悄来 · 提醒设置" : main ? "悄悄来 · 三花猫" : "悄悄来 · 休息提醒";
        Width = width;
        Height = height;
        CanResize = false;
        CanMinimize = false;
        CanMaximize = false;
        WindowDecorations = WindowDecorations.None;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = panel;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        WindowStartupLocation = WindowStartupLocation.Manual;
        Closing += (_, e) =>
        {
            if (!ShuttingDown && e.CloseReason == WindowCloseReason.WindowClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
        Opened += (_, _) => desktop.Attach(this, panel, main);
    }
    public void Present(PixelPoint point)
    {
        if (!IsVisible)
        {
            Position = point;
            if (this.TryGetPlatformHandle()?.Handle is nint handle && handle != 0)
                desktop.Attach(this, panel, main);
            Show();
            desktop.Attach(this, panel, main);
        }
        if (Position != point)
            Position = point;
    }
}

internal sealed class Floating : Layer
{
    public Action Clicked, Moving, Docked;
    public Screen Monitor;
    public bool West;
    public double Fraction;
    public bool Tracking => pointer != null;
    IPointer pointer;
    PixelPoint anchor;
    PixelVector offset;
    bool dragging;
    readonly Border badge;
    readonly PeachSprite peek;
    readonly Avatar classic;
    internal bool Peach => peek.IsVisible;
    internal int CurrentFrame => peek.FrameIndex;
    internal bool IsDragging => dragging && Tracking;
    long lastTick, hoverSince;
    double reveal;
    bool close;
    internal bool Near => close || reveal > 0;
    public Floating(Desktop platform) : base(platform, 64, 64, main: true)
    {
        Cursor = new Cursor(StandardCursorType.Hand);
        var c = new Canvas { Background = Brushes.Transparent };
        peek = Place(c, new PeachSprite { IsVisible = false }, 0, 0, 64, 64);
        classic = Place(c, new Avatar { Effect = new DropShadowEffect { BlurRadius = 4, OffsetX = 0, OffsetY = 1.7, Color = Color.FromArgb(95, 148, 65, 19) } }, 3, 4, 58, 55);
        badge = Place(c, new Border
        {
            Background = Art.Brush("FFF7EA"),
            BorderThickness = new(1),
            BorderBrush = Art.Brush("FBB265"),
            CornerRadius = new(8),
            Child = Text("Zz", 11)
        }, 40, 2, 23, 18);
        AutomationProperties.SetName(c, "单击设置，拖动换边，右键打开菜单");
        Content = c;
        PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;
            anchor = this.PointToScreen(e.GetPosition(this));
            offset = anchor - Position;
            dragging = false;
            pointer = e.Pointer;
            pointer.Capture(this);
            e.Handled = true;
        };
        PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer)
                return;
            var pt = this.PointToScreen(e.GetPosition(this));
            if (!dragging && Math.Abs(pt.X - anchor.X) + Math.Abs(pt.Y - anchor.Y) < 5 * Layout.Scale(Monitor))
                return;
            if (!dragging)
                Moving();
            dragging = true;
            Monitor = Screens.ScreenFromPoint(pt) ?? Monitor;
            var r = Monitor.WorkingArea;
            var k = Layout.Scale(Monitor);
            var top = pt - offset;
            West = pt.X < r.X + r.Width / 2;
            Fraction = Math.Clamp((top.Y - r.Y) / Math.Max(1, r.Height - Height * k), 0, 1);
            Position = Layout.Pin(r, top.X, top.Y, Width, Height, k);
            if (Peach)
                Swing(Environment.TickCount64);
        };
        PointerReleased += (_, e) =>
        {
            if (e.Pointer != pointer || e.InitialPressMouseButton != MouseButton.Left)
                return;
            pointer = null;
            e.Pointer.Capture(null);
            if (dragging)
            {
                Dock();
                Docked();
            }
            else
                Clicked();
            e.Handled = true;
        };
        PointerCaptureLost += (_, _) => { if (pointer != null) { pointer = null; Dock(); Docked(); } };
    }
    public void SetBadge(BreakClock clock)
    {
        badge.IsVisible = clock.RemindersOff || clock.TimerPaused;
        ((TextBlock)badge.Child).Text = clock.TimerPaused ? "Ⅱ" : "Zz";
        AutomationProperties.SetName(badge, clock.TimerPaused ? "计时已暂停" : "提醒已取消");
    }
    public void ApplyTheme(bool peach)
    {
        classic.IsVisible = !peach;
        peek.IsVisible = peach;
        Title = peach ? "奶桃猫" : "悄悄来 · 三花猫";
        badge.Background = Brush(peach ? "FFF8F8" : "FFF7EA");
        badge.BorderBrush = Brush(peach ? "F8B9CE" : "FBB265");
        ((TextBlock)badge.Child).Foreground = Brush(peach ? "735367" : "582509");
        close = false;
        reveal = lastTick = 0;
        if (peach)
            Animate(new Point(-300, -300), Environment.TickCount64);
    }
    void Swing(long now)
    {
        int f = 24 + (int)((now / 135) % 4);
        peek.Set(new Pose(f, 32, 62, .225, West, 0));
    }
    public void Animate(Point p, long now)
    {
        if (!Peach)
            return;
        if (Tracking && dragging)
        {
            Swing(now);
            return;
        }
        if (Tracking)
            return;
        // Approach is sensed even when macOS currently passes clicks through this window.
        double radius = close ? 91 : 76;
        bool near = (p.X - 32) * (p.X - 32) + (p.Y - 32) * (p.Y - 32) < radius * radius;
        if (near != close)
        {
            close = near;
            hoverSince = now;
        }
        double dt = Math.Clamp(now - lastTick, 0, 90);
        lastTick = now;
        reveal = Math.Clamp(reveal + (near ? dt / 240 : -dt / 360), 0, 1);
        int frame = (now % 11400) switch
        {
            < 170 => 16, < 270 => 17, < 5900 => 18, < 6850 => 19, < 7000 => 16, _ => 18
        };
        if (near)
        {
            long t = now - hoverSince;
            frame = t < 150 ? 19 : t < 470 ? 20 : t < 830 ? 22 : t < 1320 ? 23 :
                (t % 3500 < 170 ? 16 : p.Y < 25 ? 21 : p.Y > 43 ? 20 : 18);
        }
        else if (badge.IsVisible)
            frame = 16;
        double offset = 11 * (1 - Motion.Ease(reveal));
        var crop = PeachAtlas.Crop(frame);
        const double scale = .255;
        double center = crop.Width * scale / 2 - 3 - offset;
        peek.Set(new Pose(frame, West ? center : 64 - center, 32 + crop.Height * scale / 2, scale, West, 0));
    }

    public bool Hit(Point p) => (Peach ? peek.Inside(p) : Avatar.Inside(p)) || (badge.IsVisible && Visit.InRound(p, new Rect(40, 2, 23, 18), 8));
    public void Dock()
    {
        if (Peach)
            Animate(new Point(-300, -300), Environment.TickCount64);
        Present(Layout.Dock(Monitor.WorkingArea, Layout.Scale(Monitor), West, Fraction, Peach));
    }
    public void PlacePanel(Layer panel)
    {
        var r = Monitor.WorkingArea;
        double k = Layout.Scale(Monitor);
        var p = Layout.Dock(r, k, West, Fraction, Peach);
        // The panel has transparent side padding. Let 5 DIPs of that padding
        // overlap the avatar window on either edge to reduce the visible gap.
        const double inset = 5;
        double dx = West ? Width - inset : inset - panel.Width;
        panel.Present(Layout.Pin(r, p.X + Layout.Px(dx, k),
            p.Y + Layout.Px(32 - panel.Height * .58, k), panel.Width, panel.Height, k));
    }
    public void PlaceVisit(Layer visit)
    {
        var r = Monitor.WorkingArea;
        double k = Layout.Scale(Monitor);
        visit.Present(Layout.Pin(r, West ? r.X : r.Right - Layout.Px(visit.Width, k), r.Bottom - Layout.Px(visit.Height, k),
            visit.Width, visit.Height, k));
    }
}
