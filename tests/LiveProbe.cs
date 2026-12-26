using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

namespace Nuomi;

// This file is linked only when NuomiProbe=true. No external apps are controlled.
internal static class LiveProbe
{
    [System.Runtime.InteropServices.DllImport("NuomiMac")] static extern void nuomi_probe_release();
    [System.Runtime.InteropServices.DllImport("NuomiMac")] static extern int nuomi_probe_ignores(nint w);

    [System.Runtime.InteropServices.DllImport("NuomiMac")] static extern int nuomi_probe_space(nint w, int pid);

    // Optional manual test on top of another application's macOS full-screen Space.
    // Write only visibility changes, never process identifiers or other app names.
    static void CheckSpaces(Shell app, string dir)
    {
        var file = Path.Combine(dir, "spaces.txt");
        File.WriteAllText(file, "0=hidden 1=visible 2=floating in active Space 3=above full display 4=above display excluding menu area\n");
        app.Configure(20, 20);
        if (app.prefs.Hidden) app.ToggleHide();
        if (app.clock.RemindersOff) app.ToggleReminders();
        if (app.clock.TimerPaused) app.ToggleTimer();
        app.prefs.AvoidFullscreen = true;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(125) };
        void Trace(string stage) => File.AppendAllText(file, $"{app.Time} {stage} visible={app.panel.IsVisible} tracking={app.ball.Tracking}\n");
        app.ball.Activated += (_, _) => Trace("pet-activated");
        app.panel.Deactivated += (_, _) => Trace("settings-deactivated");
        app.panel.Activated += (_, _) => Trace("settings-activated");
        app.ball.AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, (_, _) => Trace("press"), handledEventsToo: true);
        app.ball.AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, (_, _) => Trace("release"), handledEventsToo: true);
        int owner = 0;
        string previous = "";
        long next = 0;
        timer.Tick += (_, _) =>
        {
            long now = app.Time;
            if (now >= next)
            {
                int front = (int)app.desktop.Front;
                if (front != Environment.ProcessId && front > 0)
                    owner = front;
                next = now + 500;
            }
            int State(Window w) => !w.IsVisible ? 0 : nuomi_probe_space(w.TryGetPlatformHandle().Handle, owner);
            string line = $"pet={State(app.ball)} panel={State(app.panel)} size={app.panel.ClientSize}";
            if (line != previous)
            {
                File.AppendAllText(file, $"{now} {line}\n");
                previous = line;
            }
            if (now >= 150000 || File.Exists(Path.Combine(dir, "finish-spaces.flag")))
            {
                timer.Stop();
                File.AppendAllText(file, "DONE\n");
                app.Exit();
            }
        };
        timer.Start();
    }
    public static void Run(Shell app, IClassicDesktopStyleApplicationLifetime life, string dir)
    {
        if (OperatingSystem.IsMacOS() && File.Exists(Path.Combine(dir, "check-spaces.flag")))
        {
            CheckSpaces(app, dir);
            return;
        }
        File.WriteAllText(Path.Combine(dir, "result.txt"), "Live probe started\n");
        void Log(string s) => File.AppendAllText(Path.Combine(dir, "result.txt"), app.Time + " " + s + "\n");
        void Verify(bool ok, string s) => Log((ok ? "PASS " : "FAIL ") + s);
        var screen = app.ball.Monitor;
        var window = app.ball;
        Log($"screen {screen.Bounds} work {screen.WorkingArea} scaling {screen.Scaling} render {window.RenderScaling} position {window.Position}");
        app.Configure(1, 5);
        if (app.clock.RemindersOff)
            app.ToggleReminders();
        if (app.clock.TimerPaused)
            app.ToggleTimer();
        if (app.prefs.Hidden)
            app.ToggleHide();
        app.prefs.AvoidFullscreen = false;
        long front = 0;
        bool watched = false, began = false, seen = false, done = false, stolen = false;
        long lastFront = -1;
        long sampled = 0;
        TimeSpan cpu = default;
        bool measured = false;
        bool OurProcess(long id) => OperatingSystem.IsMacOS() && id == Environment.ProcessId;
        void CheckFocus(string stage)
        {
            long current = app.desktop.Front;
            if (front == current)
                Verify(current != 0 && !OurProcess(current), "same external app " + stage);
            else if (OperatingSystem.IsMacOS() && !OurProcess(current) && current != 0)
                Log("INFO external switch " + stage);
            else
                Verify(false, "foreground " + stage);
        }
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        timer.Tick += (_, _) =>
        {
            long now = app.Time;
            try
            {
                if (now > 11000 && sampled == 0)
                {
                    using var process = System.Diagnostics.Process.GetCurrentProcess();
                    sampled = now;
                    cpu = process.TotalProcessorTime;
                    // Leave the application alone for the 40 s sample, without the focus poller.
                    timer.Interval = TimeSpan.FromSeconds(40);
                    return;
                }
                if (sampled > 0 && !measured)
                {
                    using var process = System.Diagnostics.Process.GetCurrentProcess();
                    double use = (process.TotalProcessorTime - cpu).TotalMilliseconds / (now - sampled);
                    Log($"idle sample {(now - sampled) / 1000.0:F1}s, {100 * use:F2}% of one CPU core, working set {process.WorkingSet64 / 1048576.0:F1} MiB");
                    Log("sample end: " + (OurProcess(app.desktop.Front) ? "app foreground" : "app background"));
                    // Establish the external foreground baseline before monitoring the entire reminder.
                    if (OperatingSystem.IsMacOS() && OurProcess(app.desktop.Front))
                        nuomi_probe_release();
                    measured = true;
                    timer.Interval = TimeSpan.FromMilliseconds(50);
                }
                long current = app.desktop.Front;
                if (current != lastFront)
                {
                    lastFront = current;
                    Log("front changed: " + (OurProcess(current) ? "self" : current == 0 ? "none" : "external"));
                }
                if (now >= 59000 && OurProcess(current))
                    stolen = true;
                if (!watched && now >= 1350)
                {
                    if (OperatingSystem.IsMacOS() && OurProcess(current))
                        nuomi_probe_release();
                    watched = true;
                    Verify(app.ball.Peach && app.ball.CurrentFrame is >= 16 and <= 23, "peach avatar live");
                    Verify(window.IsVisible && !app.panel.IsVisible && !app.reminder.IsVisible, "only avatar visible");
                    Verify(window.ActualTransparencyLevel == WindowTransparencyLevel.Transparent, "avatar transparent");
                    Verify(app.desktop.Top(window), "avatar floating");
                    var expected = Layout.Dock(screen.WorkingArea, Layout.Scale(screen), app.ball.West, app.ball.Fraction, app.ball.Peach);
                    Verify(Math.Abs(expected.X - window.Position.X) < 3 && Math.Abs(expected.Y - window.Position.Y) < 3, "dock expected=" + expected + " actual=" + window.Position);
                    Log("full screen check returned " + app.desktop.Busy(window, screen));
                }
                if (now >= 58000 && app.clock.State == Phase.Focus && now < 59800)
                    front = app.desktop.Front;
                if (!seen && app.clock.State == Phase.Arrive)
                {
                    seen = true;
                    Verify(now >= 60000, "no early arrival");
                    Verify(app.reminder.IsVisible && !window.IsVisible, "reminder replaces avatar");
                    Verify(app.desktop.Top(app.reminder), "reminder floating");
                    CheckFocus("on arrival");
                }
                if (!began && app.clock.State == Phase.Ask && now - app.clock.Since > 1100)
                {
                    began = true;
                    Verify(app.reminder.ActualTransparencyLevel == WindowTransparencyLevel.Transparent, "reminder transparent");
                    Verify(!app.reminder.IsActive, "reminder not key");
                    CheckFocus("during ask");
                    if (OperatingSystem.IsMacOS())
                    {
                        var h = app.reminder.TryGetPlatformHandle().Handle;
                        app.desktop.SetPassThrough(app.reminder, !app.visit.Interactive(new Point(38, 164)));
                        Verify(nuomi_probe_ignores(h) != 0, "native ignores empty corner");
                        app.desktop.SetPassThrough(app.reminder, !app.visit.Interactive(new Point(120, 102)));
                        Verify(nuomi_probe_ignores(h) == 0, "native accepts button input");
                        app.desktop.HitTest(app.reminder, app.visit.Interactive);
                    }
                    Verify(!app.visit.Interactive(new Point(38, 164)) && app.visit.Interactive(new Point(120, 102)), "click-through mask and buttons");
                    app.visit.Pat();
                    app.visit.Begin();
                    Verify(app.clock.State == Phase.Rest, "pet and rest");
                }
                if (!done && began && app.clock.State == Phase.Focus)
                {
                    done = true;
                    Verify(window.IsVisible && !app.reminder.IsVisible, "returned to dock");
                    CheckFocus("after rest");
                    if (OperatingSystem.IsMacOS())
                        Verify(!stolen, "no foreground takeover throughout automatic reminder");
                    long start = app.clock.Since;
                    app.SwitchTheme();
                    Verify(!app.ball.Peach && app.clock.Since == start, "native switch to calico");
                    app.SwitchTheme();
                    Verify(app.ball.Peach && app.clock.Since == start, "native switch back to peach");
                    app.ToggleTimer();
                    Verify(app.clock.TimerPaused && Settings.Load(Path.Combine(dir, "settings.json")).PausedRemainingMs > 0, "persisted timer pause");
                    app.ToggleTimer();
                    Verify(app.clock.State == Phase.Focus && !app.clock.TimerPaused, "timer resume");
                    app.ToggleReminders();
                    Verify(Settings.Load(Path.Combine(dir, "settings.json")).RemindersOff, "persisted cancellation");
                    app.ToggleReminders();
                    app.ToggleHide();
                    Verify(!window.IsVisible, "hide");
                    app.ToggleHide();
                    Log("DONE");
                    timer.Stop();
                    app.Exit();
                }
                if (now > 84000)
                {
                    Log("FAIL timed out " + app.clock.State);
                    timer.Stop();
                    app.Exit();
                }
            }
            catch (Exception ex) { Log("FAIL " + ex); timer.Stop(); app.Exit(); }
        };
        timer.Start();
    }
}
