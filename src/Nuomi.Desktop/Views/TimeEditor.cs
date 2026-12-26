using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using static Nuomi.Art;

namespace Nuomi;

// Peach edits a draft in place. The original calico skin keeps its popup.
internal sealed partial class TimeEditor : Canvas
{
    readonly TextBox numberBox;
    readonly TextBlock hint;
    readonly Action<int> commit;
    readonly int min, max, original;
    readonly int[] presets;
    readonly CandyButton[] buttons = new CandyButton[4];
    readonly string heading, unit, range;
    Border input;
    bool error, stopped;

    bool Gap { get; }
    internal bool Inline { get; }

    internal TimeEditor(bool gap, int current, bool peach, Action<int> commit, Action cancel)
    {
        this.commit = commit;
        Gap = gap;
        Inline = peach;
        original = current;
        (min, max) = gap ? (1, 180) : (5, 600);
        presets = gap ? [20, 30, 45, 60] : [60, 120, 300, 600];
        unit = gap ? "分钟" : "秒";
        heading = gap ? "提醒间隔" : "休息时长";
        range = $"{min}–{max} {unit}";
        hint = Text("", peach ? 34 : 36, peach ? "684F61" : "582509", !peach);
        numberBox = CreateNumberField(current.ToString(CultureInfo.InvariantCulture));
        if (peach)
            BuildInline(cancel);
        else
            BuildCalicoPopup(cancel);
        RefreshDraft(false);
        numberBox.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                error = false;
                RefreshDraft(true);
            }
            if (e.Property == IsFocusedProperty || e.Property == IsPointerOverProperty)
                PaintInput();
        };
        AddHandler(KeyDownEvent, OnKey, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        DetachedFromVisualTree += (_, _) => Stop();
    }

    TextBox CreateNumberField(string value)
    {
        var box = new TextBox
        {
            Text = value, MaxLength = 3, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0),
            FontFamily = Font, FontWeight = FontWeight.Bold, FontSize = Inline ? 119 : 44,
            VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center,
            Background = Brushes.Transparent, BorderBrush = Brushes.Transparent, BorderThickness = new Thickness(0),
            Foreground = Brush(Inline ? "674F60" : "582509"),
            SelectionBrush = Brush(Inline ? "FFB9D1" : "FFD493"),
            SelectionForegroundBrush = Brush(Inline ? "522F45" : "582509"),
            CaretBrush = Brush(Inline ? "C04679" : "AD5720"),
            FocusAdorner = null, CornerRadius = new CornerRadius(32)
        };
        // Keep the native text presenter, shortcuts and IME. The outer frame
        // owns all colors including the Fluent focused / pointer-over states.
        box.TemplateApplied += (_, args) =>
        {
            if (args.NameScope.Find<Border>("PART_BorderElement") is { } border)
            {
                border.Background = Brushes.Transparent;
                border.BorderBrush = Brushes.Transparent;
                border.BorderThickness = new Thickness(0);
            }
        };
        AutomationProperties.SetName(box, "自定义" + unit);
        AutomationProperties.SetHelpText(box, range);
        return box;
    }

    internal void Ready()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (stopped)
                return;
            if (Inline)
                Focus();
            else
            {
                numberBox.Focus();
                numberBox.SelectAll();
            }
        }, DispatcherPriority.Input);
    }

    void BuildCalicoPopup(Action cancel)
    {
        Place(this, new Border
        {
            Background = Brush("FFF7EA"),
            CornerRadius = new CornerRadius(42),
            BorderThickness = new Thickness(4),
            BorderBrush = Brush("FBB265"),
            Effect = Shadow(10, 38, 85)
        }, 0, 0, 626, 316);
        Place(this, Label(hint), 14, 24, 515, 58);
        var close = Place(this, Candy("", 40, null, cancel, "取消编辑"), 526, 13, 80, 80);
        close.Decorate(Home.Icon("M3 3 L29 29 M3 29 L29 3", 7, "8F5230"));
        AddPresets(28, 97, 145, 134, 79);
        input = Place(this, new Border
        {
            CornerRadius = new CornerRadius(36), BorderThickness = new Thickness(4), Child = numberBox
        }, 30, 202, 201, 84);
        Place(this, Label(Text(unit, 38, "8F5230", false)), 238, 213, 111, 61);
        Place(this, Candy("确定", 41, true, Confirm), 380, 201, 214, 86);
    }

    void AddPresets(double x, double y, double pitch, double width, double height)
    {
        for (int i = 0; i < presets.Length; i++)
        {
            var v = presets[i];
            string label = Gap ? v + " 分" : Home.Duration(v);
            buttons[i] = Place(this, Candy(label, Inline ? 39 : 36, v == original,
                () =>
                {
                    if (Inline)
                        SetNumber(v);
                    else
                        commit(v);
                }, peach: Inline), x + i * pitch, y, width, height);
        }
    }

    int ReadNumber() => int.TryParse(numberBox.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : -1;
    bool Valid(int n) => n >= min && n <= max;

    void Confirm()
    {
        int n = ReadNumber();
        if (Valid(n))
        {
            commit(n);
            return;
        }
        error = true;
        numberBox.Focus();
        numberBox.SelectAll();
        RefreshDraft(false);
    }

    void RefreshDraft(bool animate)
    {
        hint.Text = error ? $"请输入 {min}–{max} 之间的整数" :
            Inline ? range : heading + "  ·  " + range;
        hint.Foreground = Brush(error ? "B12C50" : Inline ? "896779" : "582509");
        int n = ReadNumber();
        if (Inline)
        {
            UpdateNumber(n, animate);
            for (int i = 0; i < presets.Length; i++)
            {
                bool active = n == presets[i];
                buttons[i].Surface(Brush(active ? "FFB6CF" : "F6E9F0"), 46);
            }
        }
        PaintInput();
    }

    void PaintInput()
    {
        bool focus = numberBox.IsFocused, hover = numberBox.IsPointerOver;
        string line = error ? "D44362" : focus ? (Inline ? "DA6996" : "DC812C") :
            hover ? (Inline ? "E597B8" : "E99D53") : Inline ? "F4BFD4" : "F4C991";
        input.BorderBrush = Brush(line);
        input.Background = Inline && !focus && !hover ? Brushes.Transparent :
            Brush(Inline ? (focus ? "FFE8F0" : "FFF0F5") : "FFEAD5");
        if (Inline)
            ShowDigits(focus);
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && (numberBox.IsFocused || Inline && e.Source is not Button))
        {
            e.Handled = true;
            Confirm();
        }
        else if (Inline && e.KeyModifiers == KeyModifiers.None)
        {
            if (e.Key is Key.Up or Key.Down)
            {
                Step(e.Key == Key.Up ? 1 : -1);
                e.Handled = true;
            }
            else if (!numberBox.IsFocused && e.Key is (>= Key.D0 and <= Key.D9) or (>= Key.NumPad0 and <= Key.NumPad9))
            {
                numberBox.Focus();
                numberBox.SelectAll();
            }
        }
    }

    internal void Stop()
    {
        stopped = true;
        repeat?.Stop();
        roll.Stop();
        slide.Stop();
    }
}
