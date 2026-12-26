using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Nuomi;

internal static class PeachAtlas
{
    // Coordinates measured from the opaque silhouettes, with transparent margin for anti-aliasing.
    // Play has five, not four, poses in its final row. Keep the eye, heart and motion accents.
    static readonly Rect[] crops =
    [
        new(40,75,244,212), new(339,79,247,206), new(643,72,255,212), new(947,62,264,220),
        new(37,364,245,207), new(342,364,248,208), new(647,352,256,224), new(951,349,266,224),
        new(49,650,238,232), new(354,655,239,228), new(665,653,237,231), new(973,650,237,236),
        new(39,958,237,245), new(320,959,265,243), new(639,975,253,224), new(932,1052,298,145),

        new(59,60,212,226), new(371,60,213,225), new(677,58,213,223), new(977,55,229,228),
        new(51,356,230,228), new(370,356,214,227), new(668,359,226,224), new(972,372,238,211),
        new(60,647,204,268), new(373,648,215,262), new(671,645,214,271), new(995,649,216,263),
        new(54,993,235,218), new(335,999,256,211), new(632,1023,268,191), new(940,1048,289,167),

        new(59,72,237,225), new(357,68,235,229), new(671,70,235,228), new(979,25,235,273),
        new(61,386,231,230), new(367,377,225,239), new(681,356,217,257), new(938,422,298,191),
        new(22,672,270,236), new(337,676,263,232), new(635,694,271,213), new(943,711,277,196),
        new(26,999,211,208), new(254,977,224,230), new(505,984,218,222), new(744,938,209,260), new(974,996,246,218),

        new(63,130,409,281), new(548,118,409,293), new(1036,114,407,297),
        new(64,600,408,299), new(548,605,409,294), new(1034,611,411,288)
    ];
    static readonly Lazy<Atlas> stride = new(() => new("peach-stride.png"));
    static readonly Lazy<Atlas> edge = new(() => new("peach-edge.png"));
    static readonly Lazy<Atlas> play = new(() => new("peach-play.png"));
    static readonly Lazy<Atlas> dream = new(() => new("peach-dream.png"));
    internal static Rect Crop(int frame) => crops[frame];
    internal static Atlas Sheet(int frame) => frame switch
    {
        < 16 => stride.Value, < 32 => edge.Value, < 49 => play.Value, _ => dream.Value
    };
}

internal sealed class PeachSprite : Control
{
    static readonly IBrush ground = Art.Brush("22685887");
    Pose pose;
    Rect box;
    internal int FrameIndex => pose.Frame;

    public void Set(Pose value)
    {
        if (value == pose)
            return;
        pose = value;
        var crop = PeachAtlas.Crop(pose.Frame);
        double w = crop.Width * pose.Scale, h = crop.Height * pose.Scale;
        box = new Rect(pose.X - w / 2, pose.Y - h, w, h);
        InvalidateVisual();
    }
    public bool Inside(Point point)
    {
        if (pose.Scale <= 0 || !box.Contains(point))
            return false;
        var crop = PeachAtlas.Crop(pose.Frame);
        int x = (int)((point.X - box.X) / pose.Scale);
        int y = (int)((point.Y - box.Y) / pose.Scale);
        return x < crop.Width && y < crop.Height &&
            PeachAtlas.Sheet(pose.Frame).Opaque((int)crop.X + (pose.Right ? (int)crop.Width - 1 - x : x), (int)crop.Y + y);
    }
    public override void Render(DrawingContext d)
    {
        if (pose.Scale <= 0)
            return;
        if (pose.Shade > 0)
            using (d.PushOpacity(pose.Shade))
                d.DrawEllipse(ground, null, new Rect(pose.X - 79, 295, 158, 22));
        using (d.PushTransform(pose.Right ? new Matrix(-1, 0, 0, 1, 2 * pose.X, 0) : Matrix.Identity))
            PeachAtlas.Sheet(pose.Frame).Draw(d, PeachAtlas.Crop(pose.Frame), box);
    }
}
