using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using static Nuomi.Art;

namespace Nuomi;

internal sealed partial class TimeEditor
{
    sealed class Print : Control
    {
        static readonly IBrush pink = Brush("E37A9E");
        public override void Render(DrawingContext d)
        {
            using var offset = d.PushTransform(Matrix.CreateTranslation(24, 26));
            PawProgress.Stamp(d, pink);
        }
    }

    readonly Tween roll = new(), slide = new();
    DispatcherTimer repeat;
    CandyButton less, more;
    Print marker;
    Canvas numbers;
    Dial before, after;
    Border underline;
    int shown = -1, previousPreset = -1;
    double wheel;
    long held;

    internal void RevealDigits(double progress)
    {
        var move = numbers.RenderTransform as TranslateTransform;
        if (move == null)
            numbers.RenderTransform = move = new TranslateTransform();
        move.Y = (1 - progress) * 40;
    }

    void BuildInline(Action cancel)
    {
        Focusable = true;
        FocusAdorner = null;
        Place(this, Home.Icon(Home.TimeIcon(Gap), 5, "B16B87"), 303, 19, 52, 52);
        Place(this, Label(Text(heading, 46, "704E61")), 360, 7, 208, 74);
        less = Adjust(-1, 108);
        input = Place(this, new Border
        {
            BorderThickness = new Thickness(4), CornerRadius = new CornerRadius(48), Child = numberBox
        }, 250, 90, 364, 171);
        numbers = Place(this, new Canvas { IsHitTestVisible = false, ClipToBounds = true }, 259, 101, 346, 149);
        before = Place(numbers, new Dial(true), 0, 5, 346, 139);
        after = Place(numbers, new Dial(true), 0, 5, 346, 139);
        underline = Place(this, new Border { IsHitTestVisible = false, CornerRadius = new CornerRadius(4) }, 361, 258, 142, 6);
        more = Adjust(1, 638);
        Place(this, Label(hint), 120, 272, 624, 59);
        AddPresets(94, 389, 173, 157, 88);
        marker = Place(this, new Print { IsHitTestVisible = false, IsVisible = false }, 0, 338, 48, 49);
        Place(this, Candy("取消", 46, false, cancel, peach: true), 93, 537, 325, 103);
        var ok = Place(this, Candy("确定", 46, true, Confirm, peach: true), 446, 537, 325, 103);
        ((TextBlock)ok.Tag).Margin = new Thickness(0, 0, 56, 0);
        var heart = Home.Icon("M22 39 C17 34 2 24 2 13 C2 1 16 -2 22 9 C29 -2 42 1 42 13 C42 24 27 34 22 39Z", 5, "A34F71");
        ok.Decorate(heart, 83);
        input.AddHandler(PointerWheelChangedEvent, (_, e) =>
        {
            // A trackpad sends fractional deltas. One notch always means one unit.
            if (Math.Sign(wheel) != Math.Sign(e.Delta.Y))
                wheel = 0;
            wheel += e.Delta.Y;
            int steps = (int)wheel;
            if (steps != 0)
            {
                wheel -= steps;
                Step(Math.Clamp(steps, -5, 5));
            }
            e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        numberBox.GotFocus += (_, e) =>
        {
            if (e.NavigationMethod == NavigationMethod.Pointer)
                Dispatcher.UIThread.Post(() =>
                {
                    if (!stopped && numberBox.IsFocused)
                        numberBox.SelectAll();
                }, DispatcherPriority.Input);
            else
                numberBox.SelectAll();
        };
        ToolTip.SetTip(input, "点击输入数字，或滚动调节" + unit);
    }

    CandyButton Adjust(int sign, double x)
    {
        var button = Place(this, Candy("", 47, false, () => Step(sign),
            (sign < 0 ? "减少一" : "增加一") + unit, true), x, 117, 118, 118);
        button.Surface(Fade("FFE3EC", "FFCBDD"), 59);
        var mark = Home.Icon(sign < 0 ? "M3 25 H47" : "M3 25 H47 M25 3 V47", 9, "97526F");
        mark.Width = mark.Height = 50;
        button.Decorate(mark);
        button.ClickMode = ClickMode.Press;
        button.PropertyChanged += (_, e) =>
        {
            if (e.Property != Button.IsPressedProperty)
                return;
            repeat?.Stop();
            if (!button.IsPressed || stopped)
                return;
            held = Environment.TickCount64;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            repeat = timer;
            timer.Tick += (_, _) =>
            {
                if (stopped || timer != repeat || !button.IsPressed || !button.IsEffectivelyEnabled)
                {
                    timer.Stop();
                    return;
                }
                if (button.IsPointerOver || button.IsFocused)
                    Step(sign);
                long elapsed = Environment.TickCount64 - held;
                timer.Interval = TimeSpan.FromMilliseconds(elapsed < 1150 ? 115 : elapsed < 2300 ? 70 : 40);
            };
            timer.Start();
        };
        return button;
    }

    void Step(int delta)
    {
        int number = ReadNumber();
        SetNumber(Math.Clamp((number < 0 ? original : number) + delta, min, max));
    }

    void SetNumber(int value)
    {
        if (numberBox.IsFocused)
            Focus();
        numberBox.Text = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    void ShowDigits(bool focus)
    {
        bool edit = focus || !Valid(ReadNumber());
        numberBox.Opacity = edit ? 1 : 0;
        numbers.IsVisible = !edit;
        input.BorderThickness = edit ? new Thickness(4) : new Thickness(0);
        underline.IsVisible = !edit;
        underline.Background = Brush(numberBox.IsPointerOver ? "DD779B" : "F4B5CD");
    }

    void UpdateNumber(int n, bool animate)
    {
        less.IsEnabled = n != min;
        more.IsEnabled = n != max;
        int selected = Array.IndexOf(presets, n);
        if (selected != previousPreset)
        {
            slide.Stop();
            marker.IsVisible = selected >= 0;
            double start = GetLeft(marker), end = 148.5 + 173 * selected;
            if (animate && selected >= 0 && previousPreset >= 0)
            {
                slide.Play(225, t =>
                {
                    SetLeft(marker, start + (end - start) * Tween.Ease(t));
                    SetTop(marker, 338 - Math.Sin(t * Math.PI) * 14);
                });
            }
            else
            {
                SetLeft(marker, end);
                SetTop(marker, 338);
            }
            previousPreset = selected;
        }
        if (n == shown)
            return;
        int old = shown;
        shown = n;
        roll.Stop();
        if (!Valid(n))
            return;
        after.Set(n.ToString());
        if (!animate || !Valid(old) || numberBox.IsFocused)
        {
            before.IsVisible = false;
            SetTop(after, 5);
            return;
        }
        int direction = n > old ? 1 : -1;
        before.Set(old.ToString());
        before.IsVisible = true;
        int duration = repeat?.IsEnabled == true ? Math.Min(120, (int)repeat.Interval.TotalMilliseconds) : 170;
        roll.Play(duration, t =>
        {
            double u = Tween.Ease(t);
            SetTop(before, 5 - direction * 149 * u);
            SetTop(after, 5 + direction * 149 * (1 - u));
            before.IsVisible = t < 1;
        });
    }
}
