using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Nuomi;

internal sealed partial class Visit
{
    const int HoldMs = 350;
    readonly Func<long> time;
    public Action Contact;
    IPointer pointer;
    Point origin, touchPoint = new(177, 235);
    long lastFrame, downAt, strokeAt, releasedAt = -10000, lastMotion;
    double lean;
    internal bool Touching => pointer != null;
    internal bool Stroking { get; private set; }
    bool CanPet => state is Phase.Ask or Phase.Rest or Phase.Linger;

    void RegisterTouch()
    {
        PointerPressed += (_, e) =>
        {
            if (!CanPet || Touching || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;
            var point = e.GetPosition(this);
            if (!OnCat(point))
                return;
            downAt = time();
            touchPoint = origin = point;
            pointer = e.Pointer;
            pointer.Capture(this);
            Contact?.Invoke();
            e.Handled = true;
        };
        PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer)
                return;
            var point = e.GetCurrentPoint(this);
            touchPoint = point.Position;
            // Allow a little travel beyond the changing silhouette without losing a rub.
            if (!point.Properties.IsLeftButtonPressed || !new Rect(36, 132, 282, 200).Contains(touchPoint))
                EndTouch(false);
            else
                UpdateTouch(time());
            e.Handled = true;
        };
        PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer || e.InitialPressMouseButton != MouseButton.Left)
                return;
            UpdateTouch(time());
            EndTouch(true);
            e.Handled = true;
        };
        PointerCaptureLost += (_, e) =>
        {
            if (pointer == e.Pointer && pointer.Captured != this)
                EndTouch(false);
        };
    }

    void UpdateTouch(long now)
    {
        if (!Touching)
            return;
        var delta = touchPoint - origin;
        if (!Stroking && (now - downAt >= HoldMs || delta.X * delta.X + delta.Y * delta.Y >= 64))
        {
            Stroking = true;
            strokeAt = lastMotion = now;
            pats = 0;
            patted = rewardAt = releasedAt = -10000;
            lean = 0;
        }
        if (Stroking)
        {
            double target = Math.Clamp((touchPoint.X - 177) / 83, -1, 1);
            lean += (target - lean) * (1 - Math.Exp(-Math.Max(0, now - lastMotion) / 92.0));
            lastMotion = now;
        }
    }

    void ReleasePointer()
    {
        var held = pointer;
        pointer = null;
        if (held?.Captured == this)
            held.Capture(null);
    }

    void EndTouch(bool completed)
    {
        bool wasStroke = Stroking;
        if (wasStroke)
            releasedAt = time();
        Stroking = false;
        ReleasePointer();
        Contact?.Invoke();
        if (completed && !wasStroke)
            Pat?.Invoke();
    }

    internal void CancelTouch()
    {
        ReleasePointer();
        Stroking = false;
        releasedAt = -10000;
        lean = 0;
        affection.Clear();
    }

    Pose PetPose(Pose pose, long now, bool sleep, double pat, double after)
    {
        // Use the drawn face, paw and pillow variants. Keep the feet planted.
        if (!Stroking && after >= .85)
        {
            if (sleep && pat < 1.05)
            {
                if (!peach)
                    return pose with { Y = pose.Y - 2 * Math.Sin(Math.PI * pat / 1.05) };
                int f = pat < .2 ? 52 : pat < .66 ? 53 : 54;
                return new Pose(f, 177, 313, .46, west, 1);
            }
            return pose;
        }

        double t = (now - strokeAt) * .001;
        double strength = Stroking ? Motion.Ease(t / .23) : 1 - Motion.Ease(after / .85);
        double sway = Math.Sin(t * 3.9);
        if (!peach)
            return pose with { X = pose.X + strength * (lean * 5 + sway * 1.4),
                Y = pose.Y - strength * (sleep ? .65 : 2) * (1 - Math.Cos(t * 4.5)) };
        if (sleep)
        {
            int f = !Stroking ? 54 : (t % 3.4) switch
            {
                < .38 => 50, < 1 => 51, < 1.52 => 50, < 2.5 => 49, _ => 54
            };
            return new Pose(f, 177 + 1.5 * strength * lean, 313, .46, west, 1);
        }
        int frame = !Stroking ? (after < .46 ? 35 : 33) : (t % 3.1) switch
        {
            < .42 => 33, < 1.16 => 34, < 1.6 => 33, < 2.35 => 35, _ => 34
        };
        double shift = strength * (8 * lean + 2.5 * sway);
        return new Pose(frame, 177 + shift, 313 - 1.6 * strength * (1 - Math.Cos(t * 4.5)), .61, west, 1);
    }
}

// Decorative hearts rise from the point of contact and never intercept input.
internal sealed class Affection : Control
{
    static readonly Geometry Heart = Geometry.Parse("M0,8 C-2,6 -10,1 -9,-4 C-8,-9 -3,-10 0,-6 C3,-10 8,-9 9,-4 C10,1 2,6 0,8 Z");
    static readonly IBrush rose = Art.Brush("F47EA6"), pink = Art.Brush("FFACC4");
    static readonly Pen rim = new(Art.Brush("FFF6F7"), 1.3);
    readonly record struct Puff(long Born, Point Source, int Side, bool Soft, bool Single);
    readonly Puff[] puffs = new Puff[4];
    int count;
    long now, next, lastTap = -10000, lastStroke = -10000;

    internal Affection() => IsHitTestVisible = false;
    internal void Clear()
    {
        count = 0;
        lastTap = lastStroke = -10000;
        IsVisible = false;
    }
    void Emit(Point p, bool soft, bool single)
    {
        int side = Math.Abs(p.X - 177) > 24 ? Math.Sign(p.X - 177) : count % 2 == 0 ? 1 : -1;
        puffs[count++ % puffs.Length] = new Puff(now, p, side, soft, single);
    }

    internal void Update(long stamp, bool visible, bool sleep, bool stroking, long began,
        long released, long tapped, Point point, bool west, bool reward)
    {
        if (!visible)
        {
            Clear();
            return;
        }
        now = stamp;
        if (stroking && (lastStroke != began || now >= next))
        {
            lastStroke = began;
            next = now + (sleep ? 810 : 455);
            Emit(new Point(Math.Clamp(point.X, 64, 290), Math.Clamp(point.Y - 15, 174, 272)), sleep, false);
        }
        else if (!stroking && tapped != lastTap && now - tapped < 900 && !reward && tapped > released)
        {
            lastTap = tapped;
            Emit(new Point(west ? 107 : 247, sleep ? 207 : 184), sleep, true);
        }
        IsVisible = count != 0 && now - puffs[(count - 1) % puffs.Length].Born < 1460;
        if (IsVisible)
            InvalidateVisual();
    }

    public override void Render(DrawingContext d)
    {
        for (int i = 0; i < Math.Min(count, puffs.Length); i++)
        {
            var p = puffs[i];
            double t = (now - p.Born) / (p.Soft ? 1450.0 : 1050.0);
            if (t < 0 || t >= 1)
                continue;
            double u = Motion.Ease(t);
            // Drift past the cheeks rather than obscuring the cat’s eyes.
            double drift = Math.Clamp(80 - Math.Abs(p.Source.X - 177), 12, 68);
            double x = p.Source.X + p.Side * (8 + drift * (1 - Math.Pow(1 - t, 3)) + 3 * Math.Sin(t * 5));
            double y = p.Source.Y - (p.Soft ? 34 : 46) * u;
            double k = (p.Single ? 1.05 : p.Side > 0 ? .8 : .6) * (p.Soft ? .74 : 1)
                * (.46 + .54 * Motion.Ease(t / .2));
            using var opacity = d.PushOpacity((p.Soft ? .8 : 1) * (1 - Motion.Ease((t - .42) / .58)));
            using var translate = d.PushTransform(Matrix.CreateScale(k, k) * Matrix.CreateTranslation(x, y));
            d.DrawGeometry(p.Soft || p.Side < 0 ? pink : rose, rim, Heart);
        }
    }
}
