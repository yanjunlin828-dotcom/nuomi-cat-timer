using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SkiaSharp;
using System.Reflection;

namespace Nuomi;

internal sealed class Atlas
{
    public readonly Bitmap Image;
    readonly byte[] alpha;
    public Atlas(string name, bool mask = true)
    {
        using var input = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("缺少素材 " + name);
        Image = new Bitmap(input);
        if (!mask)
            return;
        input.Position = 0;
        using var pixels = SKBitmap.Decode(input);
        alpha = new byte[pixels.Width * pixels.Height];
        // Read the alpha channel in place instead of allocating a second full RGBA copy.
        if (pixels.ColorType is SKColorType.Bgra8888 or SKColorType.Rgba8888)
        {
            var bytes = pixels.GetPixelSpan();
            for (int y = 0; y < pixels.Height; ++y)
                for (int x = 0; x < pixels.Width; ++x)
                    alpha[y * pixels.Width + x] = bytes[y * pixels.RowBytes + x * 4 + 3];
        }
        else
        {
            var colors = pixels.Pixels;
            for (int i = 0; i < colors.Length; i++)
                alpha[i] = colors[i].Alpha;
        }
    }
    public bool Opaque(int x, int y) => x >= 0 && x < Image.PixelSize.Width && y >= 0 && y < Image.PixelSize.Height
        && alpha[y * Image.PixelSize.Width + x] > 24;
    public void Draw(DrawingContext d, Rect crop, Rect box)
    {
        var size = Image.Size;
        var kx = size.Width / Image.PixelSize.Width;
        var ky = size.Height / Image.PixelSize.Height;
        d.DrawImage(Image, new Rect(crop.X * kx, crop.Y * ky, crop.Width * kx, crop.Height * ky), box);
    }
}

internal static class Art
{
    static readonly Lazy<Atlas> skin = new(() => new("skin.png", false));
    static readonly Lazy<Atlas> poses = new(() => new("poses.png"));
    static readonly Lazy<Atlas> steps = new(() => new("steps.png"));
    public static Atlas Skin => skin.Value;
    public static Atlas Poses => poses.Value;
    public static Atlas Steps => steps.Value;
    public static readonly Geometry Head = Geometry.Parse("M1081 197 C1026 160 953 185 946 246 Q944 270 958 288 Q954 308 955 326 L955 368 Q958 415 1008 417 L1148 417 Q1197 416 1200 368 V314 Q1200 296 1196 286 C1239 214 1150 146 1081 197 Z");
    public static readonly Geometry Rim = Geometry.Parse("M439 118 C276 10 58 105 58 277 Q58 324 85 360 Q74 394 74 424 V952 Q74 1044 158 1046 H700 Q786 1046 786 953 V424 Q786 389 778 362 Q808 318 808 265 C808 102 584 14 439 118Z");
    public static readonly FontFamily Font = new(OperatingSystem.IsMacOS() ? "PingFang SC, Helvetica Neue" : "Microsoft YaHei UI, Segoe UI");
    public static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse("#" + hex));
    public static LinearGradientBrush Fade(string a, string b) => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = new GradientStops { new GradientStop(Color.Parse("#" + a), 0), new GradientStop(Color.Parse("#" + b), 1) }
    };
    public static T Place<T>(Canvas canvas, T item, double x, double y, double w, double h) where T : Control
    {
        Canvas.SetLeft(item, x);
        Canvas.SetTop(item, y);
        item.Width = w;
        item.Height = h;
        canvas.Children.Add(item);
        return item;
    }
    public static TextBlock Text(string line, double size, string color = "582509", bool bold = true) => new()
    {
        Text = line,
        FontSize = size,
        FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
        FontFamily = Font,
        Foreground = Brush(color),
        TextAlignment = TextAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };
    public static Border Label(TextBlock t) => new() { Child = t, IsHitTestVisible = false };
    public static DropShadowEffect Shadow(double depth, double blur, byte a = 48) => new()
    {
        OffsetY = depth,
        OffsetX = 0,
        BlurRadius = blur,
        Color = Color.FromArgb(a, 148, 65, 19)
    };
    public static CandyButton Candy(string text, double size, bool? coral, Action action, string name = null, bool peach = false, bool option = false)
        => new(text, size, coral, action, name, peach, option);
}

internal sealed class Cover : Control
{
    readonly IBrush paper = Art.Fade("FFF5E9", "FEEAD7");
    public override void Render(DrawingContext d)
    {
        using (d.PushGeometryClip(Art.Rim))
        {
            var rect = new Rect(0, 0, 1402, 1122);
            Art.Skin.Draw(d, rect, rect);
            d.DrawRectangle(paper, null, new Rect(96, 453, 669, 560), 37, 37);
            foreach (int x in new[] { 128, 680 })
                using (d.PushClip(new Rect(x, 481, 62, 109)))
                    Art.Skin.Draw(d, rect, rect);
        }
    }
}

internal sealed class Avatar : Control
{
    static Matrix ToControl(double w, double h) => Matrix.CreateTranslation(-943, -176) * Matrix.CreateScale(w / 269, h / 244);
    public static bool Inside(Point p) => Art.Head.FillContains(new Point(943 + (p.X - 3) * 269 / 58, 176 + (p.Y - 4) * 244 / 55));
    public override void Render(DrawingContext d)
    {
        using (d.PushTransform(ToControl(Bounds.Width, Bounds.Height)))
        using (d.PushGeometryClip(Art.Head))
        {
            var rect = new Rect(0, 0, 1402, 1122);
            Art.Skin.Draw(d, rect, rect);
        }
    }
    internal static PeachSprite PeachIcon(double size)
    {
        var sprite = new PeachSprite();
        sprite.Set(new Pose(23, size / 2, size * .91, size / 248, false, 0));
        return sprite;
    }
    public static WindowIcon Icon(bool peach = false)
    {
        Control avatar = peach ? PeachIcon(64) : new Avatar();
        avatar.Measure(new Size(64, 60));
        avatar.Arrange(new Rect(0, 0, 64, 60));
        using var bmp = new RenderTargetBitmap(new PixelSize(64, 64));
        bmp.Render(avatar);
        using var buf = new MemoryStream();
        bmp.Save(buf, PngBitmapEncoderOptions.Default);
        buf.Position = 0;
        return new WindowIcon(buf);
    }
}
