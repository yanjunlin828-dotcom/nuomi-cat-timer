using System.Diagnostics;
using System.Runtime.Serialization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Nuomi;

internal sealed class Shell : IDisposable
{
    readonly IClassicDesktopStyleApplicationLifetime life;
    readonly Instance gate;
    readonly string path;
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly DispatcherTimer pointerTimer = new() { Interval = TimeSpan.FromMilliseconds(24) };
    readonly DispatcherTimer dismiss = new() { Interval = TimeSpan.FromMilliseconds(150) };
    readonly Repertoire scenes = new(new Random());
    readonly NativeMenu menu = new();
    readonly ContextMenu context = new();
    readonly TrayIcon tray;
    readonly List<(NativeMenuItem Native, MenuItem Local, Func<string> Label)> items = [];
    internal readonly Settings prefs;
    internal readonly Desktop desktop;
    internal readonly BreakClock clock;
    internal readonly Floating ball;
    internal Home home { get; private set; }
    internal Visit visit { get; private set; }
    int currentScene;
    string currentLine;
    internal readonly Layer panel, reminder;
    internal long Time => watch.ElapsedMilliseconds;
    uint system;
    internal bool IsPointerTimerRunning => pointerTimer.IsEnabled;
    long nextBusy, nextSignal;
    bool stopped, displaying, busy, loadFailed, asleep;
    Phase previous;
    public Shell(IClassicDesktopStyleApplicationLifetime life, Instance gate, string path, Desktop desktop)
    {
        this.life = life;
        this.path = path;
        this.gate = gate;
        this.desktop = desktop;
        // Import legacy preferences once. Never update the old Windows user's file.
        var legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EyeBreakCalico", "settings.json");
        bool import = OperatingSystem.IsWindows() && Path.GetFileName(Path.GetDirectoryName(path)) == "NuomiCalico" && !File.Exists(path) && File.Exists(legacy);
        try
        {
            prefs = Settings.Load(import ? legacy : path);
        }
        catch (Exception e) when (e is SerializationException or IOException or UnauthorizedAccessException or FormatException or System.Xml.XmlException)
        {
            prefs = new Settings();
            loadFailed = true;
        }
        clock = new BreakClock(Time, prefs.Minutes, prefs.Seconds, prefs.RemindersOff,
            prefs.PausedRemainingMs, prefs.PausedDurationMs);
        scenes.Restore(prefs.LastScene, prefs.SceneQueue);
        ball = new Floating(desktop) { West = prefs.West, Fraction = prefs.Height };
        ball.Monitor = Find(prefs.Monitor);
        ball.SetBadge(clock);
        panel = new Layer(desktop, Home.PanelWidth, Home.PanelHeight, panel: true);
        reminder = new Layer(desktop, 354, 332);
        BuildViews();
        if (loadFailed)
            home.Warn();
        else if (import)
            Save();
        panel.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                if (!home.CloseEditor())
                    ClosePanel();
                e.Handled = true;
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        panel.Deactivated += (_, _) => OnPanelDeactivated();
        dismiss.Tick += (_, _) => CompleteDeactivation();
        panel.Activated += (_, _) => dismiss.Stop();
        panel.PropertyChanged += (_, e) =>
        {
            if (e.Property == Visual.IsVisibleProperty && !panel.IsVisible)
            {
                dismiss.Stop();
                home.Hidden();
            }
        };
        ball.Clicked = () => { if (panel.IsVisible && !home.Closing) ClosePanel(); else OpenPanel(); };
        ball.Moving = () => panel.Hide();
        ball.Docked = () => { Save(); if (displaying) ball.PlaceVisit(reminder); };
        Add(() => "打开提醒设置", OpenPanel);
        Add(() => clock.RemindersOff ? "恢复提醒" : "取消提醒", ToggleReminders);
        Add(() => "立即提醒", ShowNow);
        Divider();
        Add(() => "全屏免打扰 · " + (prefs.AvoidFullscreen ? "已开启" : "已关闭"), () =>
        {
            prefs.AvoidFullscreen = !prefs.AvoidFullscreen;
            nextBusy = 0;
            Save();
            Pulse();
        });
        Add(() => prefs.UseCalico ? "切换为奶桃猫" : "切换为三花猫", SwitchTheme);
        Add(() => prefs.Hidden ? "显示悬浮球" : "隐藏悬浮球", ToggleHide);
        Divider();
        Add(() => "退出悄悄来", Exit);
        tray = new TrayIcon { Icon = Avatar.Icon(!prefs.UseCalico), ToolTipText = "悄悄来", Menu = menu };
        if (OperatingSystem.IsWindows())
            tray.Clicked += (_, _) => Recover();
        ball.ContextMenu = context;
        timer.Tick += (_, _) => Pulse();
        pointerTimer.Tick += (_, _) => UpdateHit();
    }
    void BuildViews()
    {
        bool peach = !prefs.UseCalico;
        ball.ApplyTheme(peach);
        home?.Hidden();
        home = new Home(ClosePanel, prefs.Minutes, prefs.Seconds, peach)
        {
            Changed = Configure, Now = ShowNow, ToggleReminders = ToggleReminders, ToggleTimer = ToggleTimer
        };
        visit?.CancelTouch();
        visit = new Visit(peach, () => Time)
        {
            Begin = () => { clock.Begin(Time); Pulse(); },
            Finish = () => { clock.Finish(Time); Pulse(); },
            Later = () => { clock.Later(Time); Pulse(); },
            Contact = () => clock.Interact(Time),
            Pat = () => { visit.Pet(Time); Pulse(); }
        };
        panel.Content = home;
        reminder.Content = visit;
    }
    internal void SwitchTheme()
    {
        if (stopped)
            return;
        home.CloseEditor();
        prefs.UseCalico = !prefs.UseCalico;
        BuildViews();
        tray.Icon = Avatar.Icon(!prefs.UseCalico);
        if (loadFailed)
            home.Warn();
        if (displaying)
            visit.Prepare(currentScene, currentLine, ball.West);
        if (ball.IsVisible)
            ball.Dock();
        if (panel.IsVisible)
            ball.PlacePanel(panel);
        Save();
        Pulse();
        UpdateHit();
    }

    public void Run()
    {
        ball.Screens.Changed += DisplaysChanged;
        // Register for session notifications even when the pet starts hidden.
        desktop.Attach(ball, false, true);
        tray.IsVisible = true;
        system = desktop.State;
        asleep = (system & 1) != 0;
        if (asleep)
            clock.Sleep(Time, true);
        else if (!prefs.Hidden)
            ball.Dock();
        Pulse();
        timer.Start();
        UpdateHit();
    }
    Screen Find(string id) => ball.Screens.All.FirstOrDefault(s => id != null && Layout.Id(s) == id) ?? ball.Screens.Primary ?? ball.Screens.All.First();
    void Add(Func<string> label, Action action)
    {
        var native = new NativeMenuItem(label());
        var local = new MenuItem { Header = label() };
        void Invoke() => Dispatcher.UIThread.Post(() => { if (!stopped) action(); });
        native.Click += (_, _) => Invoke();
        local.Click += (_, _) => Invoke();
        menu.Add(native);
        context.Items.Add(local);
        items.Add((native, local, label));
    }
    void Divider()
    {
        menu.Add(new NativeMenuItemSeparator());
        context.Items.Add(new Separator());
    }
    internal void Configure(int m, int s)
    {
        prefs.Minutes = m;
        prefs.Seconds = s;
        clock.Configure(Time, m, s);
        Save();
        Pulse();
    }
    internal void ToggleReminders()
    {
        if (asleep || stopped)
            return;
        clock.SetRemindersOff(Time, !clock.RemindersOff);
        ScheduleChanged();
    }
    internal void ToggleTimer()
    {
        if (stopped || asleep || displaying || !clock.ToggleTimer(Time))
            return;
        ScheduleChanged();
    }
    void ScheduleChanged()
    {
        nextBusy = 0;
        ball.SetBadge(clock);
        Save();
        Pulse();
    }
    internal void ToggleHide()
    {
        prefs.Hidden = !prefs.Hidden;
        if (prefs.Hidden)
        {
            panel.Hide();
            ball.Hide();
        }
        else if (!asleep && !displaying)
            ball.Dock();
        Save();
        UpdateHit();
    }
    internal void Save()
    {
        foreach (var entry in items)
        {
            entry.Native.Header = entry.Label();
            entry.Local.Header = entry.Label();
        }
        if (loadFailed)
            return;
        prefs.RemindersOff = clock.RemindersOff;
        prefs.PausedRemainingMs = clock.PausedRemainingMs;
        prefs.PausedDurationMs = clock.PausedDurationMs;
        prefs.Monitor = Layout.Id(ball.Monitor);
        prefs.Height = ball.Fraction;
        prefs.West = ball.West;
        prefs.LastScene = scenes.Last;
        prefs.SceneQueue = scenes.Remaining;
        try
        {
            prefs.Store(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SerializationException) { home.Warn(); }
    }
    public void Recover()
    {
        if (stopped || asleep)
            return;
        if (prefs.Hidden)
            ToggleHide();
        if (!displaying)
            ball.Dock();
        OpenPanel();
    }
    internal void OnPanelDeactivated()
    {
        // AppKit can resign the key window before the pet receives pointer-down.
        // Keep the panel visible until the event has reached its destination.
        if (!stopped && panel.IsVisible)
            dismiss.Start();
    }
    internal void CompleteDeactivation()
    {
        if (!dismiss.IsEnabled)
            return;
        dismiss.Stop();
        // A press owned by the pet ends in either Clicked or Moving, even on a long hold.
        if (!stopped && panel.IsVisible && !ball.Tracking)
            panel.Hide();
    }
    void ClosePanel()
    {
        dismiss.Stop();
        home.Dismiss(() => panel.Hide());
    }
    internal void OpenPanel()
    {
        if (stopped || asleep)
            return;
        if (displaying)
        {
            ball.PlaceVisit(reminder);
            return;
        }
        dismiss.Stop();
        if (!panel.IsVisible || home.Closing)
            home.Reveal(ball.West);
        home.Refresh(clock, Time);
        ball.PlacePanel(panel);
        panel.Activate();
    }
    internal void ShowNow()
    {
        if (asleep || displaying || stopped)
            return;
        panel.Hide();
        clock.Now(Time);
        Pulse();
    }
    void DisplaysChanged(object sender, EventArgs e)
    {
        if (stopped || ball.Screens.All.Count == 0)
            return;
        ball.Monitor = Find(prefs.Monitor);
        if (ball.IsVisible)
            ball.Dock();
        if (panel.IsVisible)
            ball.PlacePanel(panel);
        if (displaying)
            ball.PlaceVisit(reminder);
        UpdateHit();
    }
    void UpdateHit()
    {
        if (stopped)
            return;
        bool needsPointer = !asleep && (ball.IsVisible || reminder.IsVisible);
        if (pointerTimer.IsEnabled != needsPointer)
            pointerTimer.IsEnabled = needsPointer;
        if (!needsPointer)
            return;
        if (ball.IsVisible)
            desktop.HitTest(ball, ball.Hit, ball.Tracking || context.IsOpen);
        if (reminder.IsVisible)
            desktop.HitTest(reminder, visit.Interactive, visit.Touching);
        // Keep the desktop responsive when approaching the pet, sample less often when idle.
        int ms = reminder.IsVisible || ball.Tracking || ball.Near ? 24 : 55;
        if (pointerTimer.Interval.TotalMilliseconds != ms)
            pointerTimer.Interval = TimeSpan.FromMilliseconds(ms);
    }
    internal void Pulse()
    {
        if (stopped)
            return;
        long now = Time;
        var current = desktop.State;
        if (current != system)
        {
            system = current;
            asleep = (system & 1) != 0;
            panel.Hide();
            clock.Sleep(now, asleep);
            if (asleep)
                ball.Hide();
            else if (!prefs.Hidden)
                ball.Dock();
            busy = false;
            nextBusy = 0;
        }
        if (now >= nextSignal)
        {
            nextSignal = now + 500;
            if (!asleep && gate.Consume())
                Recover();
        }
        if (clock.State == Phase.Quiet || (clock.State == Phase.Focus && clock.SecondsLeft(now) <= 1))
        {
            if (now >= nextBusy)
            {
                busy = prefs.AvoidFullscreen && desktop.Busy(ball, ball.Monitor);
                nextBusy = now + 500;
            }
        }
        clock.Tick(now, busy, visit.Touching);
        var state = clock.State;
        bool visible = state is Phase.Arrive or Phase.Ask or Phase.Rest or Phase.Linger or Phase.Leave;
        if (visible && !displaying)
        {
            panel.Hide();
            ball.Hide();
            currentScene = scenes.Draw();
            currentLine = scenes.Line(currentScene);
            visit.Prepare(currentScene, currentLine, ball.West);
            visit.Frame(clock, now, prefs.Seconds);
            ball.PlaceVisit(reminder);
            displaying = true;
            Save();
            UpdateHit();
        }
        else if (!visible && displaying)
        {
            visit.CancelTouch();
            reminder.Hide();
            displaying = false;
            if (!prefs.Hidden && !asleep)
                ball.Dock();
        }
        if (visible)
            visit.Frame(clock, now, prefs.Seconds);
        if (panel.IsVisible)
            home.Refresh(clock, now);
        if (previous != state)
        {
            UpdateHit();
            timer.Interval = TimeSpan.FromMilliseconds(state switch
            {
                Phase.Arrive or Phase.Leave => 16,
                Phase.Ask or Phase.Linger => 32,
                Phase.Rest => 65,
                _ => 250
            });
        }
        if (previous != state || !visible)
        {
            string text = "悄悄来 · " + (asleep ? "已休眠" : visible ? "休息时间" : clock.RemindersOff ? "提醒已取消" :
                clock.TimerPaused ? "计时已暂停 · 剩余 " + Home.Format(clock.SecondsLeft(now)) :
                state == Phase.Quiet ? "全屏免打扰" : "下次 " + DateTime.Now.AddSeconds(clock.SecondsLeft(now)).ToString("HH:mm"));
            if (tray.ToolTipText != text)
                tray.ToolTipText = text;
        }
        previous = state;
    }
    public void Exit()
    {
        Dispose();
        life.Shutdown();
    }
    public void Dispose()
    {
        if (stopped)
            return;
        stopped = true;
        home.Hidden();
        visit.CancelTouch();
        dismiss.Stop();
        timer.Stop();
        pointerTimer.Stop();
        ball.Screens.Changed -= DisplaysChanged;
        desktop.Dispose();
        tray.IsVisible = false;
        tray.Dispose();
        foreach (var window in new Layer[] { panel, reminder, ball })
        {
            window.ShuttingDown = true;
            window.Close();
        }
    }
}
