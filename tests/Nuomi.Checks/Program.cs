using Avalonia;
using Avalonia.Headless;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Nuomi;

class Harness : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
}
partial class Checks
{
    static int total;
    internal static void Check(bool ok, string label)
    {
        if (!ok)
            throw new Exception("FAILED: " + label);
        Console.WriteLine("PASS " + label);
        total++;
    }
    static void Save(Control root, string name, double factor = 1)
    {
        var size = new PixelSize((int)Math.Ceiling(root.Bounds.Width * factor), (int)Math.Ceiling(root.Bounds.Height * factor));
        using var shot = new RenderTargetBitmap(size, new Vector(96 * factor, 96 * factor));
        shot.Render(root);
        shot.Save(Path.Combine("artifacts", "checks", name + ".png"), PngBitmapEncoderOptions.Default);
    }
    static void Pump(Window w)
    {
        Dispatcher.UIThread.RunJobs();
        w.UpdateLayout();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
    static void MakeIcon()
    {
        string dir = Path.Combine("artifacts", "checks", "Peach.iconset");
        Directory.CreateDirectory(dir);
        foreach (var n in new[] { 16, 32, 128, 256, 512 })
        foreach (var density in new[] { 1, 2 })
        {
            int size = n * density;
            var canvas = new Canvas { Width = size, Height = size };
            Art.Place(canvas, Avatar.PeachIcon(size), 0, 0, size, size);
            canvas.Measure(new Size(size, size));
            canvas.Arrange(new Rect(0, 0, size, size));
            using var bmp = new RenderTargetBitmap(new PixelSize(size, size));
            bmp.Render(canvas);
            bmp.Save(Path.Combine(dir, $"icon_{n}x{n}" + (density == 2 ? "@2x" : "") + ".png"), PngBitmapEncoderOptions.Default);
        }
    }
    internal static void PackIcons()
    {
        string dir = Path.Combine("artifacts", "checks");
        byte[] Icon(int n, bool doubleScale = false) => File.ReadAllBytes(Path.Combine(dir, "Peach.iconset", $"icon_{n}x{n}" + (doubleScale ? "@2x" : "") + ".png"));
        using var mac = new MemoryStream();
        void Chunk(string id, byte[] data)
        {
            mac.Write(System.Text.Encoding.ASCII.GetBytes(id));
            mac.Write(BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder(data.Length + 8)));
            mac.Write(data);
        }
        foreach (var (n, code, retina) in new[] { (16, "icp4", "ic11"), (32, "icp5", "ic12"), (128, "ic07", "ic13"), (256, "ic08", "ic14"), (512, "ic09", "ic10") })
        {
            Chunk(code, Icon(n));
            Chunk(retina, Icon(n, true));
        }
        var payload = mac.ToArray();
        mac.SetLength(0);
        mac.Position = 0;
        Chunk("icns", payload);
        File.WriteAllBytes(Path.Combine(dir, "Peach.icns"), mac.ToArray());
        using var win = new BinaryWriter(File.Create(Path.Combine(dir, "Peach.ico")));
        byte[][] frames = [Icon(16), Icon(32), Icon(32, true), Icon(128), Icon(256)];
        int[] dims = [16, 32, 64, 128, 0];
        win.Write((ushort)0);
        win.Write((ushort)1);
        win.Write((ushort)frames.Length);
        int offset = 6 + 16 * frames.Length;
        for (int i = 0; i < frames.Length; i++)
        {
            win.Write((byte)dims[i]);
            win.Write((byte)dims[i]);
            win.Write((ushort)0);
            win.Write((ushort)1);
            win.Write((ushort)32);
            win.Write(frames[i].Length);
            win.Write(offset);
            offset += frames[i].Length;
        }
        foreach (var frame in frames)
            win.Write(frame);
    }
    static void Hit(Window w, double x, double y)
    {
        Point p = new(x, y);
        w.MouseMove(p);
        w.MouseDown(p, MouseButton.Left);
        w.MouseUp(p, MouseButton.Left);
        Pump(w);
    }
    public static void Main()
    {
        Directory.CreateDirectory("artifacts/checks");
        AppBuilder.Configure<Harness>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        MakeIcon();
        PackIcons();
        var bag = new Repertoire(new Random(13));
        int last = -1;
        for (int r = 0; r < 100; r++)
        {
            int seen = 0;
            for (int i = 0; i < 4; i++)
            {
                int n = bag.Draw();
                if (n == last)
                    throw new Exception("Repeating at boundary");
                seen |= 1 << n;
                last = n;
                var restore = new Repertoire(new Random(r + 1));
                restore.Restore(bag.Last, bag.Remaining);
                bag = restore;
            }
            if (seen != 15)
                throw new Exception("Missing scene");
        }
        Check(true, "100 shuffle rounds with restarts");
        var clock = new BreakClock(0, 20, 20);
        int seconds = 20;
        var sheet = new Canvas { Background = Art.Brush("F1E9ED"), Width = 714, Height = 475 };
        var home = Art.Place(sheet, new Home(() => { }, 20, 20), 10, 8, 354, 459);
        home.Changed = (m, s) => { seconds = s; clock.Configure(0, m, s); };
        home.ToggleReminders = () => { clock.SetRemindersOff(0, !clock.RemindersOff); home.Refresh(clock, 0); };
        home.ToggleTimer = () => { clock.ToggleTimer(0); home.Refresh(clock, 0); };
        home.Now = () => clock.Now(0);
        home.Refresh(clock, 0);
        var visit = Art.Place(sheet, new Visit(), 350, 127, 354, 332);
        Art.Place(sheet, new Avatar(), 500, 45, 58, 55);
        var offer = new BreakClock(0, 20, 20);
        offer.Now(0);
        offer.Tick(1900, false);
        visit.Prepare(0, "我来踩奶，你去看看窗外吧。", true);
        visit.Frame(offer, 2750, 20);
        var w = new Window { WindowDecorations = WindowDecorations.None, Content = sheet, Width = 714, Height = 475 };
        w.Show();
        Pump(w);
        foreach (double scale in new[] { 1, 1.25, 1.5, 2 })
        {
            var shot = "layout" + (100 * scale);
            Save(sheet, shot, scale);
            using var pixels = SkiaSharp.SKBitmap.Decode(Path.Combine("artifacts", "checks", shot + ".png"));
            var red = pixels.GetPixel((int)(409 * scale), (int)(216 * scale));
            if (red.Red < 205 || red.Green > 175 || red.Blue > 165)
                throw new Exception("Button not in expected bounds at " + scale);
        }
        Check(true, "button stays inside bubble at 100, 125, 150 and 200 percent");
        Check(visit.Interactive(new Point(135, 92)) && !visit.Interactive(new Point(38, 164)), "button and click-through corner");
        Check(Avatar.Inside(new(32, 32)) && !Avatar.Inside(new(1, 2)), "avatar hit outline");
        Hit(w, 152, 143);
        Check(clock.TimerPaused && !clock.RemindersOff, "calico head pauses without cancellation");
        Save(sheet, "calico-timer-pause", 1.5);
        Hit(w, 213, 142);
        Check(!clock.TimerPaused && clock.State == Phase.Focus, "calico body resumes the countdown");
        Hit(w, 245, 289);
        Save(sheet, "editor", 1.5);
        TextBox Field() => sheet.GetVisualDescendants().OfType<TextBox>().SingleOrDefault();
        Check(Field() != null, "edit interval");
        Field().Text = "181";
        Hit(w, 250, 235);
        Check(Field() != null && clock.SecondsLeft(0) == 1200, "invalid interval rejected");
        Field().Text = "180";
        Hit(w, 250, 235);
        Check(Field() == null && clock.SecondsLeft(0) == 10800, "maximum interval");
        Hit(w, 242, 334);
        Save(sheet, "calico-rest-presets", 1.5);
        Hit(w, 216, 235);
        Check(Field() == null && seconds == 300 && clock.SecondsLeft(0) == 10800, "calico five-minute choice updates rest only");
        Hit(w, 242, 334);
        Field().Text = "600";
        Hit(w, 252, 280);
        Check(Field() == null && seconds == 600, "maximum duration");
        Hit(w, 110, 389);
        home.Refresh(clock, 0);
        Pump(w);
        Check(clock.RemindersOff, "cancel reminders button");
        Save(sheet, "calico-cancelled", 1.5);
        Hit(w, 110, 389);
        Hit(w, 254, 389);
        Check(!clock.RemindersOff && clock.State == Phase.Arrive, "resume and trigger");
        bool pat = false;
        visit.Pat = () => { pat = true; visit.Pet(2750); };
        visit.Begin = () => offer.Begin(2800);
        visit.Finish = () => offer.Finish(3200);
        visit.Later = () => offer.Later(2900);
        Hit(w, 515, 363);
        Check(pat, "pat");
        visit.Frame(offer, 2890, 20);
        Pump(w);
        Save(sheet, "pat", 1.5);
        Hit(w, 445, 229);
        Check(offer.State == Phase.Rest, "start rest");
        visit.Frame(offer, 4800, 20);
        Pump(w);
        Save(sheet, "rest", 1.5);
        Hit(w, 528, 229);
        Check(offer.State == Phase.Leave, "end early");
        for (int scene = 0; scene < 4; scene++)
        {
            offer = new BreakClock(0, 1, 5);
            offer.Now(0);
            visit.Prepare(scene, bag.Line(scene), scene % 2 == 0);
            visit.Frame(offer, 800, 20);
            Pump(w);
            Save(visit, "walk" + scene);
            offer.Tick(1900, false);
            visit.Frame(offer, 3100, 20);
            Pump(w);
            Save(visit, "scene" + scene);
            Hit(w, 598, 229);
            if (offer.State != Phase.Leave)
                throw new Exception("snooze");
            offer.Tick(3500, false);
            if (offer.SecondsLeft(3500) != 300)
                throw new Exception("snooze deadline");
        }
        Check(true, "render and snooze all four scenes");
        w.Close();
        PeachChecks();
        InterfaceChecks();
        SystemChecks.Run();
        Console.WriteLine(total + " checks passed.");
    }
}
