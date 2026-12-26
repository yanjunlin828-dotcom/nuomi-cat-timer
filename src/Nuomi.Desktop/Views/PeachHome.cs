using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using static Nuomi.Art;

namespace Nuomi;

internal sealed class PawProgress : Control
{
    static readonly IBrush track = Brush("FFDFE9"), fill = Brush("FFB1C9"), paw = Brush("F69CB8");
    static readonly Geometry pad = Geometry.Parse("M-17 13 Q-21 7 -14 1 Q-11 -2 -8 -6 Q0 -15 8 -6 Q11 -2 14 1 Q21 7 17 13 Q14 19 7 17 Q0 15 -7 17 Q-14 19 -17 13Z");
    internal double Value { get; private set; }
    public void Update(double value)
    {
        value = Math.Clamp(value, 0, 1);
        if (Math.Abs(value - Value) < .00001)
            return;
        Value = value;
        InvalidateVisual();
    }
    public override void Render(DrawingContext d)
    {
        double width = Bounds.Width - 48;
        double x = 24 + width * Value;
        d.DrawRectangle(track, null, new Rect(24, 25, width, 12), 6, 6);
        d.DrawRectangle(fill, null, new Rect(24, 25, x - 24, 12), 6, 6);
        using var translate = d.PushTransform(Matrix.CreateTranslation(x, 33));
        Stamp(d, paw);
    }
    internal static void Stamp(DrawingContext d, IBrush paw)
    {
        d.DrawGeometry(paw, null, pad);
        foreach (int side in new[] { -1, 1 })
        {
            d.DrawEllipse(paw, null, new Point(side * 18, -9), 5.4, 6.1);
            d.DrawEllipse(paw, null, new Point(side * 7, -19), 5.8, 6.8);
        }
    }
}

internal sealed partial class Home
{
    internal double Progress => progress?.Value ?? 0;

    (PeachSprite, PawProgress, Button, Button, Button) BuildPeach(Action hide)
    {
        Place(sheet, new Border
        {
            Background = Brush("FFF8F8"),
            CornerRadius = new(78),
            Effect = new DropShadowEffect
            {
                BlurRadius = 30, OffsetY = 5, OffsetX = 0,
                Color = Color.FromArgb(44, 79, 54, 93)
            }
        }, 44, 30, 776, 1060);
        var kitty = Place(sheet, new PeachSprite { IsHitTestVisible = false }, 187, 72, 490, 370);
        kitty.Set(new Pose(49, 245, 370, 1.2, false, 0));
        var close = Place(sheet, Candy("", 40, null, hide, "收起面板"), 707, 50, 98, 98);
        close.Decorate(Icon("M2 2 L32 32 M2 32 L32 2", 7, "A98F9E"));
        Place(sheet, dashboard, 0, 0, 864, 1120);
        Place(dashboard, dial, 158, 462, 548, 143);
        Place(dashboard, Label(status), 158, 465, 548, 139);
        var bar = Place(dashboard, new PawProgress { IsHitTestVisible = false }, 115, 617, 634, 62);
        var gap = PeachRow(true, 700);
        var rest = PeachRow(false, 800);
        var toggle = Place(dashboard, Candy("取消提醒", 46, false, ChangeReminders), 93, 927, 325, 103);
        var now = Place(dashboard, Candy("立即提醒", 46, true, () => { CloseEditor(); Now(); }), 446, 927, 325, 103);
        now.PointerEntered += (_, _) => { lookingUp = true; DrawKitty(); };
        now.PointerExited += (_, _) => { lookingUp = false; DrawKitty(); };
        return (kitty, bar, gap, rest, toggle);
    }

    internal static string TimeIcon(bool gap) => gap ?
            "M43,26 A18,18 0 1 1 7,26 A18,18 0 1 1 43,26 M25,15 L25,26 33,29 M12,40 L8,46 M38,40 L42,46 M3,12 Q3,4 13,3 M37,3 Q46,4 47,12" :
            "M8 3 H42 M8 47 H42 M11 3 C11 21 21 18 22 25 C21 31 11 30 11 47 M39 3 C39 19 29 19 28 25 C29 31 39 31 39 47 M17 39 H33";

    Button PeachRow(bool gap, int y)
    {
        string title = gap ? "提醒间隔" : "休息时长";
        string path = TimeIcon(gap);
        Place(dashboard, Icon(path, 5, "966F84"), 134, y + 14, 51, 52);
        Place(dashboard, Label(Text(title, 44, "674F60")), 202, y + 4, 198, 70);
        Place(dashboard, Candy("", 30, null, () => Choose(gap), title), 115, y - 4, 628, 87);
        var selector = Place(dashboard, Art.Candy("", 43, false, () => Choose(gap), title + "选项", true, true),
            472, y, 271, 78);
        selector.Decorate(Icon("M2 2 L13 13 L24 2", 6, "90697E"), 26);
        return selector;
    }
}
