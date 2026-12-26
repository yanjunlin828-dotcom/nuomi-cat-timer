using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Nuomi;
using static Nuomi.Art;

partial class Checks
{
    static void InterfaceChecks()
    {
        var root = new Canvas { Width = 355, Height = 440, Background = Fade("E7E8FF", "F6EDF7") };
        var w = new Window { Content = root, Width = 355, Height = 440, WindowDecorations = WindowDecorations.None };
        var panel = Place(root, new Home(() => { }, 20, 60, true), 30, 28, Home.PanelWidth, Home.PanelHeight);
        panel.Refresh(new BreakClock(0, 20, 60), 420000);
        w.Show();
        Pump(w);
        int changes = 0, minutes = 20, seconds = 60;
        var clock = new BreakClock(0, minutes, seconds);
        panel.Changed = (m, s) =>
        {
            changes++;
            (minutes, seconds) = (m, s);
            clock.Configure(420000, m, s);
            panel.Refresh(clock, 420000);
        };
        panel.ToggleReminders = () => { clock.SetRemindersOff(420000, !clock.RemindersOff); panel.Refresh(clock, 420000); };
        long time = 420000;
        panel.ToggleTimer = () => { clock.ToggleTimer(time); panel.Refresh(clock, time); };
        Point At(Home h, double x, double y) => new(h.Bounds.X + x * Home.PanelWidth / 864.0,
            h.Bounds.Y + y * Home.PanelHeight / 1120.0);
        void Click(Home h, double x, double y)
        {
            var p = At(h, x, y);
            Hit(w, p.X, p.Y);
        }
        void Wait(int ms)
        {
            using var until = new CancellationTokenSource(ms);
            Avalonia.Threading.Dispatcher.UIThread.MainLoop(until.Token);
            Pump(w);
        }
        void KeyTap(PhysicalKey key)
        {
            w.KeyPressQwerty(key, RawInputModifiers.None);
            w.KeyReleaseQwerty(key, RawInputModifiers.None);
            Pump(w);
        }
        TextBox Field(Home h) => h.GetVisualDescendants().OfType<TextBox>().SingleOrDefault();
        Save(root, "peach-main", 2);
        Check(!panel.GetVisualDescendants().OfType<Button>().Any(b => b.Content is "A" or "B"),
            "no comparison selector in the main panel");
        var cat = panel.GetVisualDescendants().OfType<PeachSprite>().Single();
        var dial = panel.GetVisualDescendants().OfType<Dial>().Single();
        var dashboard = (Canvas)dial.Parent;
        bool HasButton(string name) => panel.GetVisualDescendants().OfType<Button>()
            .Any(b => AutomationProperties.GetName(b) == name && b.IsEffectivelyVisible && b.IsEffectivelyEnabled);
        bool HasLabel(string text) => panel.GetVisualDescendants().OfType<TextBlock>()
            .Any(label => label.Text == text && label.IsEffectivelyVisible);
        Check(HasButton("取消提醒") && HasButton("暂停计时"), "separate cancel and cat controls are accessible");
        var head = At(panel, 329, 218);
        w.MouseMove(head);
        Pump(w);
        Check(HasLabel("暂停"), "hover explains what a pat will do");
        Save(root, "peach-timer-hover", 2);
        w.MouseDown(head, MouseButton.Right);
        w.MouseUp(head, MouseButton.Right);
        Pump(w);
        Check(clock.State == Phase.Focus && clock.Since == 0, "hover and right click leave the timer alone");
        Click(panel, 329, 218);
        Check(clock.State == Phase.Paused && HasButton("继续计时") && HasButton("取消提醒") &&
            cat.FrameIndex == 52 && dashboard.RenderTransform is ScaleTransform { ScaleX: < 1 },
            "pat the head to pause with a blink and the same dashboard bounce");
        Wait(200);
        Check(HasLabel("已暂停"), "paused badge gives immediate confirmation");
        Save(root, "peach-timer-nod", 2);
        w.MouseMove(new Point(348, 223));
        time += 4000000;
        clock.Tick(time, false);
        panel.Refresh(clock, time);
        Wait(630);
        Save(root, "peach-timer-paused", 2);
        Check(dial.IsVisible && AutomationProperties.GetName(dial) == "剩余 13:00" &&
            ToolTip.GetTip(dial) is "计时已暂停，点小猫继续" && panel.Progress == .35 &&
            dashboard.RenderTransform == null && cat.FrameIndex == 49,
            "pause settles to sleep with time and paw visible and frozen");
        w.MouseMove(At(panel, 558, 268));
        Pump(w);
        Check(HasLabel("继续"), "returning to a paused cat offers resume");
        Click(panel, 558, 268);
        Check(clock.State == Phase.Focus && HasButton("暂停计时") && panel.Progress == .35 &&
            dashboard.RenderTransform is ScaleTransform { ScaleX: < 1 }, "pat the body to continue with a bounce");
        Wait(210);
        Check(HasLabel("计时中"), "resume confirms the new running state under the pointer");
        Save(root, "peach-timer-wake", 2);
        panel.Refresh(clock, time + 1000);
        Check(AutomationProperties.GetName(dial) == "剩余 12:59" && panel.Progress > .35,
            "resumed dial and paw advance from the paused value");
        time += 1000;
        Click(panel, 390, 385);
        Click(panel, 390, 385);
        Check(clock.State == Phase.Focus && clock.SecondsLeft(time) == 779, "two quick taps replace the previous reaction");
        var catButton = panel.GetVisualDescendants().OfType<Button>().Single(b => AutomationProperties.GetName(b) == "暂停计时");
        catButton.Focus();
        KeyTap(PhysicalKey.Space);
        Check(clock.TimerPaused, "keyboard activates the same cat target");
        KeyTap(PhysicalKey.Space);
        Check(!clock.TimerPaused, "keyboard resumes without resetting");
        time = 420000;
        clock = new BreakClock(0, minutes, seconds);
        panel.Refresh(clock, time);
        Click(panel, 607, 739);
        w.MouseMove(new Point(345, 225));
        Wait(285);
        Save(root, "peach-inline", 2);
        Check(Field(panel)?.Text == "20" && changes == 0, "inline editor loads configured minutes");
        var frame = Field(panel).GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PART_BorderElement");
        Check(frame.Background == Brushes.Transparent && frame.BorderThickness == new Thickness(0),
            "no Fluent system frame behind edited digits");
        Check(panel.GetVisualDescendants().OfType<PeachSprite>().Single().FrameIndex == 53, "kitten peeks while editing");
        Click(panel, 359, 252);
        Check(Field(panel)?.Text == "20" && !clock.TimerPaused && changes == 0, "editor cat cannot accidentally change the timer or lose the draft");
        Field(panel).Focus();
        Click(panel, 519, 814);
        Check(Field(panel)?.Text == "45" && changes == 0, "peach preset is a draft");
        Click(panel, 697, 565);
        Check(Field(panel)?.Text == "46" && changes == 0, "plus adds one minute");
        Click(panel, 167, 565);
        Check(Field(panel)?.Text == "45", "minus subtracts one minute");
        var number = At(panel, 430, 565);
        w.MouseMove(number);
        w.MouseWheel(number, new Vector(0, -.5), RawInputModifiers.None);
        w.MouseWheel(number, new Vector(0, -.5), RawInputModifiers.None);
        Pump(w);
        Check(Field(panel)?.Text == "44" && changes == 0, "fractional wheel input adjusts one unit");
        KeyTap(PhysicalKey.Digit1);
        w.KeyTextInput("1");
        Pump(w);
        KeyTap(PhysicalKey.Digit2);
        w.KeyTextInput("2");
        Pump(w);
        Check(Field(panel)?.Text == "12", "direct typing starts a fresh entry and keeps the first digit");
        Click(panel, 430, 565);
        Check(Field(panel).IsFocused, "click digits to type");
        Field(panel).Text = "181";
        Click(panel, 605, 978);
        Check(Field(panel).IsFocused && changes == 0, "invalid minutes stay in editor");
        Wait(240);
        Save(root, "peach-input-error", 1.5);
        w.KeyTextInput("180");
        KeyTap(PhysicalKey.Enter);
        Check(changes == 1 && minutes == 180 && seconds == 60 && Field(panel) == null, "Enter applies only the edited minutes");
        Click(panel, 607, 840);
        Wait(260);
        int[] restMinutes = [1, 2, 5, 10];
        var restOptions = panel.GetVisualDescendants().OfType<TimeEditor>().Single()
            .GetVisualDescendants().OfType<Button>().Where(b => b.Content is string s && s.EndsWith(" 分钟"))
            .OrderBy(b => b.Bounds.X).Select(b => b.Content).ToArray();
        Check(restOptions.SequenceEqual(restMinutes.Select(m => m + " 分钟")), "rest choices are 1, 2, 5 and 10 minutes in order");
        for (int i = 0; i < restMinutes.Length; i++)
        {
            Click(panel, 173 + i * 173, 823);
            Check(Field(panel)?.Text == (restMinutes[i] * 60).ToString() && changes == 1,
                $"{restMinutes[i]} minute rest preset drafts the correct number of seconds");
        }
        w.MouseMove(new Point(345, 225));
        Wait(260);
        Save(root, "peach-rest-presets", 2);
        Click(panel, 249, 980);
        Check(Field(panel) == null && changes == 1 && seconds == 60, "cancel discards duration");
        Click(panel, 607, 840);
        Click(panel, 430, 565);
        w.KeyTextInput("4");
        Click(panel, 607, 978);
        Check(changes == 1 && Field(panel)?.Text == "4", "minimum rest duration enforced");
        w.KeyTextInput("600");
        Click(panel, 697, 565);
        Click(panel, 605, 978);
        Check(changes == 2 && minutes == 180 && seconds == 600, "stepper cannot overflow 600 seconds");
        Click(panel, 607, 840);
        var minus = At(panel, 167, 565);
        w.MouseMove(minus);
        w.MouseDown(minus, MouseButton.Left);
        Wait(470);
        w.MouseUp(minus, MouseButton.Left);
        Pump(w);
        string afterHold = Field(panel).Text;
        Wait(160);
        Check(int.Parse(afterHold) < 599 && Field(panel).Text == afterHold && changes == 2, "held button repeats and stops on release");
        panel.CloseEditor();
        Click(panel, 242, 980);
        Check(clock.RemindersOff && HasButton("恢复提醒") && HasButton("开始计时") && !dial.IsVisible, "peach cancels reminders");
        Wait(815);
        Save(root, "peach-timer-cancelled", 2);
        Click(panel, 345, 259);
        Check(!clock.RemindersOff && clock.SecondsLeft(time) == 10800 && dial.IsVisible, "cat starts a new countdown after cancellation");
        Click(panel, 242, 980);
        Click(panel, 242, 980);
        Check(!clock.RemindersOff, "peach restores reminders");
        Click(panel, 348, 230);
        panel.Hidden();
        Check(dashboard.RenderTransform == null && cat.FrameIndex == 49 && clock.TimerPaused,
            "closing the panel stops visual reactions without changing pause");
        w.Close();
    }
}
