using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Media;
using static Nuomi.Art;

namespace Nuomi;

internal sealed partial class Home
{
    Border timerHint;
    TextBlock timerCaption;
    Control pauseMark, playMark;
    bool keyboardHint, showTimerResult;

    Button BuildTimerCat()
    {
        // Keep the clickable area fixed while the drawn cat nods or stretches.
        // Both the cat and the small hint belong to a single keyboard stop.
        var target = new Canvas();
        Place(target, new Border { Background = Brushes.Transparent },
            peach ? 100 : 53, peach ? 0 : 48, peach ? 490 : 488, peach ? 370 : 290);
        var label = new Canvas();
        string ink = peach ? "74566F" : "8C4218";
        pauseMark = Place(label, Icon("M4 3 V25 M18 3 V25", 7, ink), 22, 16, 23, 30);
        var play = Icon("M3 3 L22 14 L3 25 Z", 5, ink);
        play.Fill = Brush(ink);
        playMark = Place(label, play, 21, 16, 26, 30);
        timerCaption = Text("", 34, ink);
        Place(label, Label(timerCaption), 50, 0, 119, 60);
        timerHint = Place(target, new Border
        {
            Background = Brush(peach ? "F0E6F3" : "FFE1AF"),
            CornerRadius = new CornerRadius(30),
            Child = label,
            IsVisible = false
        }, peach ? 0 : 52, peach ? 0 : 10, 180, 60);
        var button = Place(sheet, new Button
        {
            Template = new FuncControlTemplate<Button>((_, _) => target),
            Cursor = new Cursor(StandardCursorType.Hand),
            FocusAdorner = null
        }, peach ? 87 : 128, peach ? 72 : 102, peach ? 590 : 541, peach ? 370 : 338);
        button.GotFocus += (_, e) =>
        {
            keyboardHint = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
            UpdateTimerCat();
        };
        button.LostFocus += (_, _) => { keyboardHint = false; showTimerResult = false; UpdateTimerCat(); };
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsPointerOverProperty)
            {
                showTimerResult = false;
                UpdateTimerCat();
            }
            if (e.Property == Button.IsPressedProperty)
                DrawKitty();
        };
        button.Click += (_, _) =>
        {
            if (editor != null || Closing || !button.IsEnabled)
                return;
            // Keep the result under the pointer. Showing “暂停” immediately
            // after resuming would make a running clock look paused.
            showTimerResult = true;
            ToggleTimer();
            React(doze: displayedPhase == Phase.Paused);
        };
        return button;
    }

    void UpdateTimerCat()
    {
        bool paused = displayedPhase == Phase.Paused;
        bool off = displayedPhase == Phase.Disabled;
        timerCat.IsEnabled = displayedPhase is Phase.Focus or Phase.Paused or Phase.Disabled;
        string action = paused ? "继续计时" : off ? "开始计时" : "暂停计时";
        AutomationProperties.SetName(timerCat, timerCat.IsEnabled ? action : "勿扰中");
        bool hot = timerCat.IsPointerOver || keyboardHint;
        bool showAction = hot && !showTimerResult;
        timerHint.IsVisible = timerCat.IsEnabled && (paused || hot);
        (timerCaption.Text, playMark.IsVisible) = displayedPhase switch
        {
            Phase.Disabled => ("开始", true),
            Phase.Paused => showAction ? ("继续", true) : ("已暂停", false),
            _ => showAction ? ("暂停", false) : ("计时中", true)
        };
        pauseMark.IsVisible = !playMark.IsVisible;
    }

    void ChangeReminders()
    {
        CloseEditor();
        showTimerResult = false;
        ToggleReminders();
        React(doze: displayedPhase == Phase.Disabled);
    }
}
