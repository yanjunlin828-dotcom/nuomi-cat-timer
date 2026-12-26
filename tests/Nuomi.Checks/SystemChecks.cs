using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nuomi;
using static Checks;

internal sealed class SimulatedDesktop : Desktop
{
    public uint Status;
    public bool FullScreen;
    public override uint State => Status;
    public override long Front => 55;
    public override bool Top(Window w) => true;
    public override void Attach(Window w, bool panel, bool main)
    {
    }
    public override bool Busy(Window w, Screen display) => FullScreen;
    protected override Point Pointer(Window w) => new(32, 32);
    protected override void Ignore(Window w, bool value)
    {
    }
}

static class SystemChecks
{
    internal static void Run()
    {
        foreach (var r in new[] { new PixelRect(-1920, -150, 1920, 1090), new PixelRect(0, 29, 1352, 768), new PixelRect(768, 40, 3840, 2120) })
        {
            foreach (var k in new[] { 1, 1.25, 1.5, 2 })
            {
                foreach (bool left in new[] { true, false })
                {
                    foreach (double f in new[] { 0, .5, 1 })
                    {
                        var p = Layout.Dock(r, k, left, f);
                        if (p.X < r.X || p.Y < r.Y || p.X + 64 * k > r.Right || p.Y + 64 * k > r.Bottom)
                            throw new Exception("off-screen");
                        var panel = Layout.Pin(r, p.X, p.Y, Home.PanelWidth, Home.PanelHeight, k);
                        if (panel.X < r.X || panel.Y < r.Y || panel.X + Home.PanelWidth * k > r.Right + 1 || panel.Y + Home.PanelHeight * k > r.Bottom + 1)
                            throw new Exception("panel");
                    }
                }
            }
        }
        Check(true, "72 display, scaling and docking combinations");
        int poses = 0;
        foreach (int scene in Enumerable.Range(0, 4))
        {
            foreach (Phase phase in new[] { Phase.Arrive, Phase.Ask, Phase.Rest, Phase.Leave })
            {
                for (double t = 0; t < 6.5; t += .017)
                {
                    var a = Motion.At(scene, true, phase, t, 5);
                    var b = Motion.At(scene, false, phase, t, 5);
                    if (Math.Abs(a.X + b.X - 354) > .0001 || a.Right == b.Right || a.Frame != b.Frame)
                        throw new Exception("mirroring");
                    var c = Motion.Crop(a.Frame);
                    var s = (a.Frame < 12 ? Art.Poses : Art.Steps).Image.PixelSize;
                    if (c.W <= 0 || c.H <= 0 || c.X < 0 || c.Y < 0 || c.X + c.W > s.Width || c.Y + c.H > s.Height)
                        throw new Exception("bounds");
                    poses |= 1 << a.Frame;
                }
            }
        }
        Check(poses == (1 << 28) - 1, "all 28 crops reachable, in range and correctly mirrored");
        var dir = Directory.CreateTempSubdirectory("nuomi-check-").FullName;
        try
        {
            string file = Path.Combine(dir, "settings.json");
            using var gate = new Instance(dir);
            using (var second = new Instance(dir))
            {
                Check(gate.Owner && !second.Owner && gate.Consume() && !gate.Consume(), "second instance signals once");
            }
            var prefs = new Settings { Monitor = "Disconnected display", Height = .12, West = true };
            prefs.Store(file);
            prefs.Minutes = 35;
            prefs.Store(file);
            Check(Settings.Load(file).Minutes == 35, "atomic settings update");
            var d = new SimulatedDesktop();
            using (var shell = new Shell(null, gate, file, d))
            {
                shell.Run();
                Check(shell.ball.IsVisible && shell.ball.Monitor == shell.ball.Screens.Primary, "missing display recovery");
                Check(shell.ball.Peach && shell.IsPointerTimerRunning, "new theme active on first launch");
                var start = shell.clock.Since;
                shell.SwitchTheme();
                Check(!shell.ball.Peach && Settings.Load(file).UseCalico && shell.clock.Since == start, "calico persists without resetting the clock");
                shell.SwitchTheme();
                Check(shell.ball.Peach && !Settings.Load(file).UseCalico && shell.clock.Since == start, "peach persists without resetting the clock");
                var stamp = Environment.TickCount64;
                shell.ball.Animate(new Point(32, 32), stamp);
                shell.ball.Animate(new Point(32, 32), stamp + 700);
                Check(shell.ball.CurrentFrame == 22 && shell.ball.Hit(new Point(30, 30)) && !shell.ball.Hit(new Point(62, 1)), "peeking cat reacts on approach");
                void Tap()
                {
                    shell.ball.MouseMove(new(32, 32));
                    shell.ball.MouseDown(new(32, 32), MouseButton.Left);
                    shell.ball.MouseUp(new(32, 32), MouseButton.Left);
                    Dispatcher.UIThread.RunJobs();
                }
                Tap();
                Check(shell.panel.IsVisible && shell.panel.Width == 295 && shell.panel.Height == 383, "first click opens compact settings");
                var styleKey = OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control;
                void Shortcut(PhysicalKey key, RawInputModifiers mod = RawInputModifiers.None)
                {
                    shell.panel.KeyPressQwerty(key, mod);
                    shell.panel.KeyReleaseQwerty(key, mod);
                    Dispatcher.UIThread.RunJobs();
                }
                void Gap()
                {
                    var p = new Point(207, 252);
                    shell.panel.MouseMove(p);
                    shell.panel.MouseDown(p, MouseButton.Left);
                    shell.panel.MouseUp(p, MouseButton.Left);
                    Dispatcher.UIThread.RunJobs();
                }
                TextBox Input() => shell.home.GetVisualDescendants().OfType<TextBox>().SingleOrDefault();
                var oldVisit = shell.visit;
                var oldHome = shell.home;
                Gap();
                Input().Text = "43";
                Shortcut(PhysicalKey.Digit2, styleKey);
                Check(Input()?.Text == "43" && shell.home == oldHome && shell.visit == oldVisit &&
                    shell.clock.Since == start && shell.prefs.Minutes == 35, "former style shortcut leaves the draft intact");
                Shortcut(PhysicalKey.Escape);
                Check(Input() == null && shell.panel.IsVisible && shell.prefs.Minutes == 35, "Escape drops an unconfirmed draft");
                Tap();
                Check(shell.home.Closing, "Peach animates panel dismissal");
                Tap();
                Check(shell.panel.IsVisible && !shell.home.Closing && shell.home.IsHitTestVisible, "rapid reopen cancels animated dismissal");
                shell.OnPanelDeactivated();
                shell.CompleteDeactivation();
                Check(!shell.panel.IsVisible, "outside press still closes settings immediately");
                Tap();
                Shortcut(PhysicalKey.Digit1, styleKey);
                Check(shell.clock.Since == start && !File.ReadAllText(file).Contains("Playful"),
                    "returning keeps the clock and does not save a comparison preference");
                void Settle()
                {
                    using var wait = new CancellationTokenSource(165);
                    Dispatcher.UIThread.MainLoop(wait.Token);
                }
                shell.OnPanelDeactivated();
                Tap();
                Settle();
                Check(!shell.panel.IsVisible, "second click closes when deactivation precedes press");
                Tap();
                shell.ball.MouseDown(new(32, 32), MouseButton.Left);
                shell.OnPanelDeactivated();
                shell.CompleteDeactivation();
                shell.ball.MouseUp(new(32, 32), MouseButton.Left);
                Settle();
                Check(!shell.panel.IsVisible, "deactivation during capture cannot reopen settings");
                Tap();
                shell.OnPanelDeactivated();
                shell.CompleteDeactivation();
                Check(!shell.panel.IsVisible, "outside click dismisses");
                Tap();
                shell.OnPanelDeactivated();
                Tap();
                Tap();
                shell.CompleteDeactivation();
                Check(shell.panel.IsVisible, "rapid reopen cancels stale dismissal");
                Tap();
                Tap();
                Check(shell.panel.IsVisible, "first click after outside dismissal reopens");
                shell.ball.MouseMove(new(32, 32));
                shell.ball.MouseDown(new(32, 32), MouseButton.Left);
                shell.ball.MouseMove(new(500, 200), RawInputModifiers.LeftMouseButton);
                Check(shell.ball.IsDragging && shell.ball.CurrentFrame is >= 24 and <= 27, "drag makes the cat dangle");
                shell.ball.MouseUp(new(32, 32), MouseButton.Left);
                Check(!shell.ball.Tracking && shell.ball.Fraction != .12 && !shell.panel.IsVisible, "drag closes panel without reopening on release");
                shell.ToggleHide();
                Check(!shell.ball.IsVisible, "hide from menu");
                Check(!shell.IsPointerTimerRunning, "hidden pet does not poll cursor");
                shell.Recover();
                Check(shell.ball.IsVisible && shell.panel.IsVisible, "recover hidden avatar and settings");
                shell.ShowNow();
                Check(shell.reminder.IsVisible && !shell.panel.IsVisible && !shell.ball.IsVisible, "one active layer during visit");
                var arrival = shell.clock.Since;
                var scene = shell.prefs.LastScene;
                shell.SwitchTheme();
                shell.SwitchTheme();
                Check(shell.prefs.LastScene == scene && shell.clock.Since == arrival && shell.reminder.IsVisible, "theme switch keeps active reminder");
                d.Status = 3;
                shell.Pulse();
                Check(shell.clock.State == Phase.Asleep && !shell.ball.IsVisible && !shell.reminder.IsVisible, "lock hides all overlays");
                d.Status = 5;
                shell.Pulse();
                Check(shell.clock.State == Phase.Asleep, "one overlapping sleep flag still set");
                d.Status = 6;
                shell.Pulse();
                Check(shell.clock.State == Phase.Focus && shell.ball.IsVisible && shell.clock.SecondsLeft(shell.Time) == 2100, "wake resets focus");
                d.FullScreen = true;
                shell.clock.SetRemindersOff(shell.Time - 2100000, false);
                shell.Pulse();
                Check(shell.clock.State == Phase.Quiet && !shell.reminder.IsVisible, "fullscreen suppressed");
                Tap();
                Check(shell.panel.IsVisible && shell.clock.State == Phase.Quiet, "manual settings work during fullscreen quiet mode");
                Tap();
                Settle();
                Check(!shell.panel.IsVisible && !shell.reminder.IsVisible, "fullscreen toggle leaves automatic suppression intact");
                shell.prefs.AvoidFullscreen = false;
                Thread.Sleep(510);
                shell.Pulse();
                Check(shell.clock.State == Phase.Focus && shell.clock.SecondsLeft(shell.Time) == 60, "one minute grace");
                shell.home.Refresh(shell.clock, shell.clock.Since + 30000);
                Check(shell.home.Progress == .5, "fullscreen grace has its own progress");
                shell.OpenPanel();
                Settle();
                var head = new Point(120, 80);
                shell.panel.MouseMove(head);
                shell.panel.MouseDown(head, MouseButton.Left);
                shell.panel.MouseUp(head, MouseButton.Left);
                Dispatcher.UIThread.RunJobs();
                var held = Settings.Load(file);
                Check(shell.panel.IsVisible && shell.clock.TimerPaused && !held.RemindersOff &&
                    held.PausedDurationMs == 60000 && held.PausedRemainingMs == shell.clock.PausedRemainingMs,
                    "real panel cat persists the remaining grace without closing the panel");
                shell.SwitchTheme();
                shell.SwitchTheme();
                Tap();
                Settle();
                Tap();
                Check(shell.clock.PausedRemainingMs == held.PausedRemainingMs &&
                    shell.home.Progress == shell.clock.Progress(shell.Time), "theme changes and panel reopen keep frozen progress");
                Check(shell.ball.ContextMenu.Items.OfType<MenuItem>().Any(i => Equals(i.Header, "取消提醒")),
                    "right-click menu still offers cancellation while paused");
            }
            using (var shell = new Shell(null, gate, file, new SimulatedDesktop()))
            {
                var saved = Settings.Load(file);
                shell.Run();
                Check(shell.clock.State == Phase.Paused && saved.PausedRemainingMs > 0 &&
                    shell.clock.PausedRemainingMs == saved.PausedRemainingMs && shell.clock.PausedDurationMs == 60000,
                    "restart restores the same paused interval");
                long beforeResume = shell.Time;
                shell.ToggleTimer();
                long resumedAt = shell.clock.Since + saved.PausedDurationMs - saved.PausedRemainingMs;
                Check(shell.clock.State == Phase.Focus && resumedAt >= beforeResume && resumedAt <= shell.Time &&
                    Settings.Load(file).PausedRemainingMs == 0 && Settings.Load(file).PausedDurationMs == 0,
                    "resuming clears the saved pause");
                shell.ToggleTimer();
                shell.ToggleReminders();
                shell.OpenPanel();
                shell.Save();
                Check(Settings.Load(file).RemindersOff && Settings.Load(file).LastScene >= 0 &&
                    Settings.Load(file).PausedRemainingMs == 0 && shell.ball.ContextMenu.Items.OfType<MenuItem>().Any(i => Equals(i.Header, "恢复提醒")),
                    "cancellation clears the pause, updates the menu and preserves the scene queue");
            }
            File.WriteAllText(file, "{\"Minutes\":45,\"Seconds\":60,\"Paused\":true,\"AvoidFullscreen\":true}");
            var migrated = Settings.Load(file);
            Check(!migrated.UseCalico && migrated.RemindersOff && migrated.Minutes == 45 && migrated.Seconds == 60 && migrated.AvoidFullscreen,
                "v0.3 preferences upgrade intact");
            using (var old = new Shell(null, gate, file, new SimulatedDesktop()))
            {
                old.Run();
                Check(old.clock.State == Phase.Disabled && !old.clock.TimerPaused, "legacy Paused means reminders off");
            }
            File.WriteAllText(file, "not JSON");
            using var fallback = new Shell(null, gate, file, new SimulatedDesktop());
            fallback.Run();
            fallback.ToggleReminders();
            Check(File.ReadAllText(file) == "not JSON", "malformed settings never overwritten");
        }
        finally { Directory.Delete(dir, true); }
    }
}
