using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Automation;
using static Nuomi.Art;

namespace Nuomi;

internal sealed class Cat : Control
{
    Pose pose;
    Rect box;
    readonly RadialGradientBrush ground = new()
    {
        GradientStops = new GradientStops {new GradientStop(Color.FromArgb(90,125,65,27),0),
            new GradientStop(Color.FromArgb(0,125,65,27),1)}
    };
    Atlas Sheet => pose.Frame < 12 ? Poses : Steps;
    public void Set(Pose next)
    {
        pose = next;
        var crop = Motion.Crop(pose.Frame);
        var w = crop.W * pose.Scale;
        var h = crop.H * pose.Scale;
        box = new Rect(pose.X - w / 2, pose.Y - h, w, h);
        InvalidateVisual();
    }
    public bool Inside(Point p)
    {
        if (!box.Contains(p) || pose.Scale <= 0)
            return false;
        var c = Motion.Crop(pose.Frame);
        int x = (int)((p.X - box.X) / pose.Scale), y = (int)((p.Y - box.Y) / pose.Scale);
        return x < c.W && y < c.H && Sheet.Opaque(c.X + (pose.Right ? x : c.W - 1 - x), c.Y + y);
    }
    public override void Render(DrawingContext d)
    {
        if (pose.Scale <= 0)
            return;
        var crop = Motion.Crop(pose.Frame);
        using (d.PushOpacity(pose.Shade))
            d.DrawEllipse(ground, null, new Rect(pose.X - 76, 301, 152, 19));
        using (d.PushTransform(pose.Right ? Matrix.Identity : new Matrix(-1, 0, 0, 1, 2 * pose.X, 0)))
            Sheet.Draw(d, new Rect(crop.X, crop.Y, crop.W, crop.H), box);
    }
}

internal sealed partial class Visit : Canvas
{
    public Action Begin, Later, Finish, Pat;
    readonly Cat cat = new();
    readonly PeachSprite peachCat;
    readonly bool peach;
    long rewardAt = -10000;
    int pats;
    bool rested, deferred;
    internal int CurrentFrame => peachCat?.FrameIndex ?? -1;
    internal static readonly string[] Invitations = ["陪我看看远处吧", "一起歇一小会儿", "抬头看看窗外吧", "眨眨眼，伸个懒腰"];
    bool OnCat(Point point) => peach ? peachCat.Inside(point) : cat.Inside(point);
    readonly TextBlock caption = Text("", 14, "8F5230", false), title = Text("", 19);
    readonly Border bubble;
    readonly Affection affection = new();
    readonly Button start, later;
    readonly TranslateTransform bounce = new();
    int scene;
    long patted = -5000;
    bool west;
    Phase state;
    string message;
    public Visit(bool peach = false, Func<long> time = null)
    {
        this.time = time ?? (() => lastFrame);
        this.peach = peach;
        Width = 354;
        Height = 332;
        ClipToBounds = true;
        Background = Brushes.Transparent;
        if (peach)
        {
            peachCat = Place(this, new PeachSprite(), 0, 0, 354, 332);
            AutomationProperties.SetName(peachCat, "轻点、长按或来回摸摸小猫");
        }
        else
        {
            Place(this, cat, 0, 0, 354, 332);
            AutomationProperties.SetName(cat, "轻点、长按或来回摸摸小猫");
        }
        var inside = new Canvas();
        bubble = Place(this, new Border
        {
            Child = inside,
            CornerRadius = new(28),
            Background = Fade("FFFDF6", "FFF0DD"),
            BorderBrush = Brush("FBB265"),
            BorderThickness = new(2),
            Effect = Shadow(4, 10),
            RenderTransform = bounce
        }, 25, 7, 304, peach ? 115 : 129);
        if (peach)
        {
            bubble.Background = Brush("FFF8F8");
            bubble.BorderThickness = new Thickness(0);
            bubble.CornerRadius = new(35);
            bubble.Effect = new DropShadowEffect { BlurRadius = 11, OffsetX = 0, OffsetY = 4,
                Color = Color.FromArgb(42, 84, 60, 117) };
            title.Foreground = Brush("644959");
            title.FontSize = 22;
            title.FontWeight = FontWeight.SemiBold;
        }
        Place(inside, new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(peach ? "M0,0 L14,19 Q17,23 20,19 L34,0 Z" : "M1,1 Q12,8 3,18 Q24,15 31,1"),
            Fill = Brush(peach ? "FFF8F8" : "FFF0DD"),
            Stroke = peach ? null : Brush("FBB265"),
            StrokeThickness = 2,
            IsHitTestVisible = false
        }, peach ? 135 : 126, peach ? 111 : 125, 34, 22);
        Place(inside, Label(title), 24, peach ? 10 : 9, 252, peach ? 43 : 29);
        if (!peach) Place(inside, Label(caption), 2, 43, 296, 28);
        Place(inside, Candy("×", 21, null, () => Finish(), "跳过本次提醒", peach), 262, 4, 33, 33);
        start = Place(inside, Candy("", peach ? 18 : 14, true, () => { if (state == Phase.Ask) Begin(); else Finish(); }, peach: peach), 17, peach ? 58 : 76, 140, peach ? 45 : 37);
        later = Place(inside, Candy("5 分钟后", peach ? 18 : 14, false, () => { deferred = true; Later(); }, peach: peach), 165, peach ? 58 : 76, 118, peach ? 45 : 37);
        Place(this, affection, 0, 0, 354, 332);
        RegisterTouch();
    }
    internal static bool InRound(Point p, Rect rect, double r)
    {
        if (!rect.Contains(p))
            return false;
        double dx = p.X - Math.Clamp(p.X, rect.Left + r, rect.Right - r), dy = p.Y - Math.Clamp(p.Y, rect.Top + r, rect.Bottom - r);
        return dx * dx + dy * dy <= r * r;
    }
    public bool Interactive(Point p) => (bubble.IsVisible && InRound(p, new Rect(25, 7 + bounce.Y, 304, bubble.Height), peach ? 35 : 28))
        || (CanPet && OnCat(p));
    public void Prepare(int index, string line, bool left)
    {
        CancelTouch();
        scene = index;
        message = peach ? Invitations[index] : line;
        deferred = rested = false;
        rewardAt = -10000;
        pats = 0;
        west = left;
        patted = -5000;
        state = Phase.Focus;
    }
    public void Pet(long now)
    {
        if (!CanPet || (peach && now - rewardAt < 3150))
            return;
        releasedAt = -10000;
        pats = state == Phase.Rest ? 0 : now - patted < 1200 ? pats + 1 : 1;
        patted = now;
        if (peach && pats >= 3)
        {
            rewardAt = now;
            pats = 0;
        }
    }
    public void Frame(BreakClock clock, long now, int length)
    {
        lastFrame = now;
        if (state != clock.State)
        {
            state = clock.State;
            if (!CanPet || state == Phase.Rest)
                CancelTouch();
            if (state is Phase.Rest or Phase.Linger)
            {
                patted = rewardAt = releasedAt = -10000;
                pats = 0;
            }
        }
        bool rest = state == Phase.Rest, ask = state == Phase.Ask, awake = state == Phase.Linger;
        if (rest)
            rested = true;
        UpdateTouch(now);
        double reward = (now - rewardAt) * .001;
        double t = (now - clock.Since) * .001, pat = (now - patted) * .001;
        double after = (now - releasedAt) * .001;
        bool rub = Stroking || after < .85;
        bubble.IsVisible = CanPet;
        if (bubble.IsVisible)
        {
            later.IsVisible = clock.CanSnooze;
            Canvas.SetLeft(start, later.IsVisible ? 17 : 80);
            start.Content = rest ? "提前结束" : awake ? "回去吧" : "休息 " + Home.Duration(length);
            string response = Stroking ? "呼噜噜，好舒服" : after < .85 ? "还想再蹭一下" :
                peach && reward < 3.15 ? "小鱼分你一半！" : pat < 1.6 ? "再摸摸我呀" : null;
            if (!peach)
            {
                title.Text = rest ? "陪你歇一会儿" : awake ? "休息好啦" : "休息一下吧";
                caption.Text = rest ? "还剩 " + Home.Format(clock.SecondsLeft(now)) + (rub ? "  ·  呼噜噜…" : "  ·  慢慢呼吸") :
                    response ?? (awake ? "再陪你一会儿" : message);
            }
            else
                title.Text = rest ? "还剩 " + Home.Format(clock.SecondsLeft(now)) :
                    response ?? (awake ? "休息好啦" : message);
            double lift = ask ? Motion.Ease(t / .24) : 1;
            bubble.Opacity = lift;
            bounce.Y = 9 * (1 - lift);
        }
        var pose = peach
            ? PeachMotion.At(scene, west, state, t, pat, reward, rested, deferred)
            : Motion.At(scene, west, state, t, pat);
        if (CanPet)
            pose = PetPose(pose, now, rest, pat, after);
        if (peach)
            peachCat.Set(pose);
        else
            cat.Set(pose);
        affection.Update(now, CanPet, rest, Stroking, strokeAt, releasedAt, patted,
            touchPoint, west, peach && reward < 3.15);
    }
}
