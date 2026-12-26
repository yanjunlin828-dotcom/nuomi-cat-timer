using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using static Nuomi.Art;

namespace Nuomi;

internal sealed partial class Home
{
    readonly Canvas dashboard = new();
    readonly Tween change = new(), reaction = new(), visibility = new();
    Control accent;
    int defaultFrame = 49, reactionFrame = -1;
    double nesting, nod;
    bool lookingUp;
    long editStart;
    internal bool Closing { get; private set; }

    void DrawKitty()
    {
        if (sleeper == null)
            return;
        int frame = lookingUp ? 53 : defaultFrame;
        if (editor?.Inline == true)
        {
            var cycle = (Environment.TickCount64 - editStart) % 4100;
            frame = nesting < .65 || cycle > 3800 ? 52 : cycle > 3520 ? 54 : 53;
        }
        if (reactionFrame >= 0)
            frame = reactionFrame;
        double press = timerCat?.IsPressed == true ? .045 : nod;
        sleeper.Set(new Pose(frame, 245, 370 - 64 * nesting, 1.2 - .18 * nesting - press, false, 0));
    }

    void ShowEditor()
    {
        ClearReaction();
        editStart = Environment.TickCount64;
        var inline = editor;
        dashboard.IsEnabled = false;
        dashboard.IsHitTestVisible = false;
        change.Play(215, t =>
        {
            nesting = Tween.Ease(t);
            DrawKitty();
            // Fade the countdown out first. Two superimposed numbers are hard to read.
            dashboard.Opacity = Math.Max(0, 1 - 4 * t);
            dashboard.IsVisible = t < .25;
            double enter = Tween.Ease(Math.Clamp((t - .25) / .75, 0, 1));
            inline.Opacity = enter;
            inline.RevealDigits(enter);
        });
    }

    void ShowDashboard(bool animate)
    {
        change.Stop();
        dashboard.IsEnabled = dashboard.IsVisible = dashboard.IsHitTestVisible = true;
        double from = nesting;
        void Restore(double t)
        {
            double u = Tween.Ease(t);
            dashboard.Opacity = .30 + .70 * u;
            nesting = from * (1 - u);
            DrawKitty();
        }
        if (animate)
            change.Play(180, Restore);
        else
            Restore(1);
    }

    Control BounceTarget => peach ? dashboard : sheet;

    void ClearReaction()
    {
        reaction.Stop();
        BounceTarget.RenderTransform = null;
        if (accent != null)
            sheet.Children.Remove(accent);
        accent = null;
        nod = 0;
        reactionFrame = -1;
    }

    void React(bool doze)
    {
        ClearReaction();
        if (doze)
            accent = Label(Text("Z z", 43, peach ? "946CA2" : "A14F1F"));
        else
        {
            var heart = Icon("M25 46 C16 38 2 28 2 16 C2 3 17 0 25 11 C34 0 48 3 48 16 C48 28 34 38 25 46Z", 4, "F28BAA");
            heart.Fill = Brush("FFBAD1");
            accent = heart;
        }
        Place(sheet, accent, 545, 162, doze ? 84 : 53, 56);
        var move = new TranslateTransform();
        accent.RenderTransform = move;
        var pop = new ScaleTransform();
        BounceTarget.RenderTransformOrigin = RelativePoint.Center;
        BounceTarget.RenderTransform = pop;
        reaction.Play(760, t =>
        {
            reactionFrame = doze
                ? t < .17 ? 52 : t < .39 ? 54 : t < .61 ? 50 : 49
                : t < .15 ? 52 : t < .58 ? 53 : t < .85 ? 54 : 49;
            double u = Math.Min(1, t * 3);
            nod = .045 * (1 - Tween.Ease(u)) - .024 * Math.Sin(Math.PI * u);
            DrawKitty();
            move.Y = -105 * Tween.Ease(t);
            move.X = 28 * t;
            accent.Opacity = Math.Clamp(Math.Min(t * 8, (1 - t) * 3), 0, 1);
            pop.ScaleX = pop.ScaleY = 1 - .035 * (1 - Tween.Ease(u));
            if (t >= 1)
            {
                ClearReaction();
                DrawKitty();
            }
        });
    }

    internal void Reveal(bool west)
    {
        ResetVisibility();
        if (!peach)
            return;
        var scale = new ScaleTransform();
        sheet.RenderTransform = scale;
        sheet.RenderTransformOrigin = new RelativePoint(west ? .06 : .94, .5, RelativeUnit.Relative);
        visibility.Play(200, t =>
        {
            sheet.Opacity = .32 + .68 * Math.Min(1, 2.5 * t);
            scale.ScaleX = scale.ScaleY = .90 + .10 * Tween.Ease(t) + .018 * Math.Sin(Math.PI * t);
        });
    }

    internal void Dismiss(Action hide)
    {
        if (!peach)
        {
            hide();
            return;
        }
        if (Closing)
            return;
        Closing = true;
        IsHitTestVisible = false;
        var scale = new ScaleTransform();
        sheet.RenderTransform = scale;
        visibility.Play(105, t =>
        {
            sheet.Opacity = 1 - t;
            scale.ScaleX = scale.ScaleY = 1 - .075 * t;
            if (t >= 1)
                hide();
        });
    }

    void ResetVisibility()
    {
        visibility.Stop();
        sheet.RenderTransform = null;
        sheet.Opacity = 1;
        Closing = false;
        IsHitTestVisible = true;
    }

    internal void Hidden()
    {
        ResetVisibility();
        lookingUp = false;
        keyboardHint = showTimerResult = false;
        ClearReaction();
        CloseEditor(false);
        if (peach)
            ShowDashboard(false);
    }
}
