using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nuomi;

partial class Checks
{
    static void PeachChecks()
    {
        var demo = new Canvas { Width = 768, Height = 512, Background = Art.Fade("D9DDFD", "E7EAFF") };
        var home = Art.Place(demo, new Home(() => { }, 20, 20, true), (384 - Home.PanelWidth) / 2.0, (512 - Home.PanelHeight) / 2.0, Home.PanelWidth, Home.PanelHeight);
        long tick = 4200;
        var visit = Art.Place(demo, new Visit(true, () => tick), 379, 161, 354, 332);
        var edge = Art.Place(demo, new PeachSprite { ClipToBounds = true }, 704, 38, 64, 64);
        edge.Set(new Pose(16, 46, 61, .26, false, 0));
        var clock = new BreakClock(0, 20, 20);
        var offer = new BreakClock(0, 20, 20);
        offer.Now(0);
        offer.Tick(1900, false);
        visit.Prepare(0, "", false);
        visit.Contact = () => offer.Interact(tick);
        visit.Begin = () => offer.Begin(tick);
        visit.Pat = () => visit.Pet(tick);
        visit.Later = () => offer.Later(tick);
        visit.Finish = () => offer.Finish(tick);
        home.Changed = (m,s) => clock.Configure(0, m, s);
        home.ToggleReminders = () => { clock.SetRemindersOff(0, !clock.RemindersOff); home.Refresh(clock, 0); };
        home.Now = () => clock.Now(0);
        var w = new Window { Width = 768, Height = 512, Content = demo, WindowDecorations = WindowDecorations.None };
        w.Show();
        void Draw(long now)
        {
            tick = now;
            visit.Frame(offer, now, 20);
            Pump(w);
        }
        home.Refresh(clock, 0);
        Draw(3700);
        Check(!home.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "悄悄来"), "no heading on peach panel");
        Check(visit.CurrentFrame == 13, "stretch at invitation");
        // Repeated unpressed pointer movements over the head and body must
        // neither replace the idle frames nor renew the fifteen-second visit.
        var leftBefore = offer.SecondsLeft(tick);
        for (int i = 0; i < 20; i++)
        {
            w.MouseMove(new Point(379 + (i % 2 == 0 ? 130 : 206), 161 + (i < 10 ? 162 : 246)));
            Draw(3700 + i * 24);
            if (visit.CurrentFrame != 13 || visit.Touching)
                throw new Exception("unpressed mouse motion interrupted the original stretch");
        }
        Check(visit.Height == 332 && offer.SecondsLeft(tick) <= leftBefore,
            "original reminder bounds and idle timeout survive repeated mouse movement");
        Draw(4200);
        foreach (double k in new[] { 1, 1.25, 1.5, 2 })
        {
            string name = "peach" + (100 * k);
            Save(demo, name, k);
            using var img = SkiaSharp.SKBitmap.Decode(Path.Combine("artifacts", "checks", name + ".png"));
            var pink = img.GetPixel((int)(445 * k), (int)((254) * k));
            if (pink.Red < 235 || pink.Green > 210 || pink.Blue < 175)
                throw new Exception("Peach button out of place at " + k);
        }
        Check(true, "peach button remains aligned at four DPI settings");
        Check(visit.Interactive(new(130, 98)) && !visit.Interactive(new(27, 9)) && !visit.Interactive(new(17, 250)), "peach bubble click-through");
        home.Refresh(clock, 600000);
        Check(home.Progress == .5, "paw follows real deadline");
        Pump(w);
        // Use the design canvas coordinates so resizing the panel keeps the same targets.
        void HitHome(double x, double y) => Hit(w, home.Bounds.X + x * home.Bounds.Width / 864,
            home.Bounds.Y + y * home.Bounds.Height / 1120);
        HitHome(607, 739);
        var field = demo.GetVisualDescendants().OfType<TextBox>().Single();
        using (var wait = new CancellationTokenSource(260))
            Avalonia.Threading.Dispatcher.UIThread.MainLoop(wait.Token);
        Pump(w);
        Save(demo, "peach-editor", 1.5);
        field.Text = "180";
        HitHome(606, 978);
        Check(clock.SecondsLeft(0) == 10800, "peach custom interval");
        home.Refresh(clock, 0);
        HitHome(255, 978);
        Check(clock.RemindersOff, "peach cancel reminders");
        home.Refresh(clock, 0);
        Pump(w);
        Save(demo, "peach-cancelled", 1);
        Check(Math.Abs(home.Bounds.Width - Home.PanelWidth) < 1 && Math.Abs(home.Bounds.Height - Home.PanelHeight) < 1, "compact editor and controls at actual panel scale");
        HitHome(255, 978);
        HitHome(608, 978);
        Check(!clock.RemindersOff && clock.State == Phase.Arrive, "peach resume and manual reminder");
        home.Refresh(clock, 0);
        // Refresh the original preview settings by selecting the 20 minute preset.
        HitHome(607, 739);
        HitHome(171, 823);
        HitHome(606, 978);
        home.Refresh(new BreakClock(0, 20, 20), 600000);
        void Pat(long ms)
        {
            tick = ms;
            Hit(w, 379 + 172, 161 + 254);
            Draw(ms + 140);
        }
        Pat(4250);
        Check(visit.CurrentFrame == 33, "rub on tap");
        Pat(4500);
        Pat(4750);
        Draw(5500);
        Check(visit.CurrentFrame == 38 && offer.Since == 1900, "three taps lift fish without delaying rest");
        Save(demo, "peach-fish", 1.5);
        Draw(6500);
        Check(visit.CurrentFrame == 39, "fish cuddle");
        Hit(w, 474, 252);
        Draw(7000);
        Check(offer.State == Phase.Rest && visit.CurrentFrame == 41, "kneading after rest starts");
        Draw(9000);
        Save(demo, "peach-rest", 1.5);
        Check(visit.CurrentFrame >= 49, "asleep on cushion");
        Hit(w, 548, 255);
        Draw(9330);
        Check(offer.State == Phase.Leave && visit.CurrentFrame == 47, "jump after rest");
        offer = new BreakClock(0, 20, 20);
        offer.Now(0);
        offer.Tick(1900, false);
        visit.Prepare(3, "", true);
        Draw(2600);
        Hit(w, 631, 255);
        Draw(2800);
        Check(offer.State == Phase.Leave && visit.CurrentFrame == 29, "droopy ears after snooze");
        offer.Tick(3200, false);
        // Exit takes 600ms, so halfway between re-dock and the original snooze deadline is 152900.
        home.Refresh(offer, 152900);
        Check(home.Progress == .5 && offer.SecondsLeft(152900) == 150, "snooze has own progress range");
        offer = new BreakClock(0, 20, 5);
        offer.Now(0);
        offer.Tick(1900, false);
        visit.Prepare(0, "", false);
        Draw(16850);
        var belly = new Point(379 + 172, 161 + 254);
        void Press(long stamp)
        {
            tick = stamp;
            w.MouseMove(belly);
            w.MouseDown(belly, MouseButton.Left);
            Pump(w);
        }
        void Release(long stamp)
        {
            tick = stamp;
            w.MouseUp(belly, MouseButton.Left);
            Pump(w);
        }
        Press(16850);
        Check(visit.Touching && !visit.Stroking, "contact before the original idle deadline");
        offer.Tick(16900, false, visit.Touching);
        Draw(17210);
        Check(visit.Stroking && visit.CurrentFrame == 33 && offer.State == Phase.Ask, "hold on awake cat squints and stays");
        w.MouseMove(belly + new Vector(18, -6), RawInputModifiers.LeftMouseButton);
        Draw(17810);
        Check(visit.CurrentFrame == 34, "petting rub animation");
        Save(visit, "petting-awake", 2);
        offer.Tick(34850, false, visit.Touching);
        Release(35000);
        Draw(35200);
        Check(!visit.Touching && !visit.Stroking && visit.CurrentFrame == 35 && offer.SecondsLeft(35200)==15, "happy release and fresh idle time");
        offer.Begin(35500);
        Draw(35600);
        Draw(38000);
        Check(visit.Interactive(new Point(172,254)) && !visit.Interactive(new Point(5,180)), "sleeping cat accepts petting but transparent corners pass through");
        Hit(w, belly.X, belly.Y);
        Draw(38300);
        Check(visit.CurrentFrame == 53 && offer.SecondsLeft(38300)==3, "sleepy peek on tap without changing rest");
        Press(38600);
        w.MouseMove(belly + new Vector(-16, 2), RawInputModifiers.LeftMouseButton);
        Draw(38700);
        Check(visit.Stroking && visit.CurrentFrame == 50, "a deliberate stroke starts immediately");
        Draw(39300);
        Save(visit, "petting-asleep", 2);
        offer.Tick(40500, false, visit.Touching);
        Draw(40500);
        Check(offer.State==Phase.Linger && visit.Touching, "wake without dropping the gesture");
        Release(41200);
        Draw(42000);
        offer.Tick(56199,false);
        Check(offer.State==Phase.Linger, "release after waking gives full grace");
        offer.Tick(56200,false);
        Draw(56200);
        Check(offer.State==Phase.Leave && !visit.Touching, "return after fifteen idle seconds");
        for (int i = 0; i < PeachMotion.Count; i++)
        {
            Rect c = PeachAtlas.Crop(i);
            var sheet = PeachAtlas.Sheet(i);
            var sz = sheet.Image.PixelSize;
            if (c.X < 0 || c.Y < 0 || c.Right > sz.Width || c.Bottom > sz.Height)
                throw new Exception("Crop outside sheet " + i);
            int pixels = 0;
            for (int y = (int)c.Y; y < c.Bottom; y++)
                for (int x = (int)c.X; x < c.Right; x++)
                    if (sheet.Opaque(x, y))
                    {
                        if (x == c.Left || y == c.Top || x == c.Right - 1 || y == c.Bottom - 1)
                            throw new Exception("Clipped artwork " + i + " at " + x + ", " + y);
                        pixels++;
                    }
            if (pixels < 18000)
                throw new Exception("Missing illustration " + i);
        }
        Check(true, $"{PeachMotion.Count} unclipped transparent silhouettes");
        if (Environment.GetEnvironmentVariable("NUOMI_MOVIE") == "1")
            Movie(w, demo, home, edge, visit);
        w.Close();
    }
    // Side-by-side product preview. Render the production controls with a deterministic clock.
    // This opt-in export never simulates input in external apps.
    static void Movie(Window w, Canvas demo, Home home, PeachSprite edge, Visit visit)
    {
        Directory.CreateDirectory("artifacts/checks/movie");
        demo.Children.Remove(home);
        home = Art.Place(demo, new Home(() => { }, 20, 5, true), (384 - Home.PanelWidth) / 2.0, (512 - Home.PanelHeight) / 2.0, Home.PanelWidth, Home.PanelHeight);
        var timer = new BreakClock(0, 20, 5);
        var reminder = new BreakClock(0, 20, 5);
        visit.Prepare(0, "", false);
        for (int i = 0; i < 24 * 18; i++)
        {
            int now = i * 1000 / 24;
            home.Refresh(timer, 510000 + now);
            if (i == 48)
                reminder.Now(now);
            reminder.Tick(now, false);
            if (i == 144 || i == 164 || i == 182)
                visit.Pet(now);
            if (i == 264)
                reminder.Begin(now);
            visit.IsVisible = reminder.State != Phase.Focus;
            if (visit.IsVisible)
                visit.Frame(reminder, now, 5);
            edge.IsVisible = !visit.IsVisible;
            var ms = now < 2000 ? now : now - 16625;
            int f = ms switch { < 180 => 16, < 380 => 18, < 570 => 19, < 860 => 20, < 1200 => 22, < 1600 => 23, _ => 18 };
            var rect = PeachAtlas.Crop(f);
            double w2 = rect.Width * .128;
            edge.Set(new Pose(f, 64 - w2 + 3 + 11 * (1 - Motion.Ease(ms / 440.0)),
                32 + rect.Height * .128, .256, false, 0));
            Pump(w);
            Save(demo, $"movie/frame{i:0000}", 1.5);
        }
    }
}
