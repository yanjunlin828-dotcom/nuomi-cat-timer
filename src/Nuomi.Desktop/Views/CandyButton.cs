using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using static Nuomi.Art;

namespace Nuomi;

// Only run a timer while the visual is changing. A new gesture replaces the
// previous animation, including any completion callback it might have had.
internal sealed class Tween
{
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    Action<double> draw;
    long start;
    int duration;
    public Tween() => timer.Tick += (_, _) =>
    {
        double t = Math.Min(1, (Environment.TickCount64 - start) / (double)duration);
        var paint = draw;
        if (t >= 1)
            Stop();
        paint?.Invoke(t);
    };
    public void Play(int ms, Action<double> paint)
    {
        start = Environment.TickCount64;
        duration = ms;
        draw = paint;
        timer.Start();
        paint(0);
    }
    public void Stop()
    {
        timer.Stop();
        draw = null;
    }
    public static double Ease(double t) => 1 - (1 - t) * (1 - t) * (1 - t);
}

internal sealed class CandyButton : Button
{
    readonly Grid face = new() { IsHitTestVisible = false };
    readonly Border fill = new(), tint = new(), outline = new(), shade = new();
    readonly TextBlock title;
    readonly ScaleTransform scale = new();
    readonly TranslateTransform lift = new();
    readonly RotateTransform tilt = new();
    readonly Tween motion = new();
    readonly double size;
    readonly bool peach, plain, rotate;
    bool keyboardFocus;

    public CandyButton(string text, double size, bool? accent, Action action, string name, bool peach, bool option)
    {
        this.size = size;
        this.peach = peach;
        plain = accent == null;
        rotate = name is "收起面板" or "跳过本次提醒" or "取消编辑";
        title = Art.Text(text, size, peach ? "674F60" : accent == true ? "FFFFFF" : plain ? "8F5230" : "582509");
        if (peach)
            title.FontWeight = FontWeight.SemiBold;
        if (option)
            title.Margin = new Thickness(0, 0, 34, 0);
        if (!peach && !plain)
        {
            fill.BorderThickness = new Thickness(.6, size * .045, .6, size * .09);
            fill.BorderBrush = accent == true ? Fade("FFCCBA", "CB423A") : Fade("FFF6D8", "E89232");
            fill.Effect = Shadow(size * .12, size * .23);
        }
        Surface(plain ? Brushes.Transparent : peach ? Brush(option ? "FFE2EC" : accent == true ? "FFBAD1" : "E6DEEF")
            : accent == true ? Fade("FF9783", "E65B50") : Fade("FFE3AF", "FFBE66"),
            option ? size * .79 : size * 1.22);
        tint.Background = Brush(peach ? "CE507E" : "CB6123");
        tint.Opacity = 0;
        outline.BorderBrush = Brush(peach ? "C84F80" : "BC571C");
        outline.BorderThickness = new Thickness(size * .074);
        outline.Opacity = 0;
        shade.Background = Brush(peach ? "D28EAC" : "CE7D41");
        shade.Opacity = 0;
        shade.RenderTransform = new TranslateTransform(0, size * .13);
        face.Children.Add(shade);
        face.Children.Add(fill);
        face.Children.Add(tint);
        face.Children.Add(outline);
        face.Children.Add(title);
        face.RenderTransform = new TransformGroup { Children = { scale, tilt, lift } };
        face.RenderTransformOrigin = RelativePoint.Center;
        // Keep the pointer target still even while the artwork rises or springs back.
        Template = new FuncControlTemplate<Button>((_, _) => new Border { Background = Brushes.Transparent, Child = face });
        ClipToBounds = false;
        FocusAdorner = null;
        Content = text;
        Tag = title;
        Cursor = new Cursor(StandardCursorType.Hand);
        void Caption()
        {
            title.Text = Content?.ToString();
            AutomationProperties.SetName(this, name ?? title.Text);
        }
        Caption();
        Click += (_, _) => action();
        GotFocus += (_, e) => { keyboardFocus = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional; Animate(); };
        LostFocus += (_, _) => { keyboardFocus = false; Animate(); };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == ContentProperty)
                Caption();
            if (e.Property == IsPressedProperty || e.Property == IsPointerOverProperty)
                Animate(e.Property == IsPressedProperty && !IsPressed);
            if (e.Property == IsEffectivelyEnabledProperty)
                face.Opacity = IsEffectivelyEnabled ? 1 : .4;
        };
        DetachedFromVisualTree += (_, _) => motion.Stop();
    }

    public void Surface(IBrush brush, double radius)
    {
        fill.Background = brush;
        shade.CornerRadius = fill.CornerRadius = outline.CornerRadius = tint.CornerRadius = new CornerRadius(radius);
    }
    public void Decorate(Control mark, double right = 0)
    {
        mark.HorizontalAlignment = right == 0 ? HorizontalAlignment.Center : HorizontalAlignment.Right;
        mark.VerticalAlignment = VerticalAlignment.Center;
        mark.Margin = new Thickness(0, 0, right, 0);
        face.Children.Add(mark);
    }

    void Animate(bool release = false)
    {
        bool lively = peach, down = IsPressed, hot = IsPointerOver;
        bool pop = lively && release && hot;
        double target = down ? (lively ? .936 : .978) : lively && hot ? 1.038 : 1;
        double y = size * (down ? .085 : hot ? (lively ? -.135 : -.052) : 0);
        double color = down ? .235 : hot ? .118 : 0;
        double edge = keyboardFocus ? 1 : down ? .73 : hot && !plain ? .5 : 0;
        double shadow = hot && !plain && !down ? (lively ? .32 : .14) : 0;
        double angle = rotate && lively && hot ? (down ? 32 : 14) : 0;
        double from = scale.ScaleX, startY = lift.Y, startTint = tint.Opacity;
        double startEdge = outline.Opacity, startShade = shade.Opacity, startAngle = tilt.Angle;
        if (down)
        {
            // A tap can last less than a frame. Give even a fast click a visible response.
            from = Math.Min(from, lively ? .96 : .985);
            startTint = Math.Max(startTint, .18);
        }
        motion.Play(down ? 54 : pop ? 258 : lively ? 155 : 105, t =>
        {
            var u = Tween.Ease(t);
            double Mix(double a, double b) => a + (b - a) * u;
            double bounce = pop ? Math.Sin(t * 2.25 * Math.PI) * Math.Pow(1 - t, 2) : 0;
            scale.ScaleX = scale.ScaleY = Mix(from, target) + .073 * bounce;
            lift.Y = Mix(startY, y) - size * .095 * bounce;
            tilt.Angle = Mix(startAngle, angle);
            tint.Opacity = Mix(startTint, color);
            outline.Opacity = Mix(startEdge, edge);
            shade.Opacity = Mix(startShade, shadow);
        });
    }
}
