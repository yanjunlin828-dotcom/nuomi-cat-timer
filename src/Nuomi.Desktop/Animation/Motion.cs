namespace Nuomi;

// Frame indices 0–11 are in poses, 12–27 in steps. (X,Y) is the paw anchor.
internal readonly record struct Pose(int Frame, double X, double Y, double Scale, bool Right, double Shade);
internal static class Motion
{
    internal static readonly int[,] Actions = {
                {10,20,352,356},{374,15,695,355},{728,110,1078,350},
                {0,377,350,690},{372,382,663,688},{709,376,1066,685},
                {13,711,350,1010},{377,713,684,1012},{715,707,1068,1016},
                {0,1029,383,1392},{390,1030,672,1398},{682,1050,1072,1406}
            };
    internal static readonly int[,] Steps = {
                {15,20,306,296},{345,21,616,290},{643,23,921,285},{949,17,1233,292},
                {10,338,310,602},{342,332,628,601},{646,329,935,586},{958,327,1243,601},
                {11,625,302,930},{328,626,614,932},{630,621,926,927},{942,624,1239,933},
                {12,978,314,1217},{325,980,623,1215},{634,981,944,1215},{948,1006,1248,1216}
            };

    internal static (int X, int Y, int W, int H) Crop(int frame)
    {
        var cells = frame < 12 ? Actions : Steps;
        int i = frame < 12 ? frame : frame - 12;
        return (cells[i, 0], cells[i, 1], cells[i, 2] - cells[i, 0], cells[i, 3] - cells[i, 1]);
    }
    static double Clamp(double x)
    {
        return Math.Max(0, Math.Min(1, x));
    }
    internal static double Ease(double x)
    {
        x = Clamp(x);
        return x * x * (3 - 2 * x);
    }
    static double Arc(double x)
    {
        x = Clamp(x);
        return 4 * x * (1 - x);
    }
    static double Bounce(double x)
    {
        return Arc(x - Math.Floor(x));
    }

    public static Pose At(int scene, bool west, Phase phase, double t, double pat)
    {
        bool resting = phase == Phase.Rest;
        double x = 177, y = 317;
        bool right = west;
        int frame;
        double scale;
        if (phase == Phase.Arrive || phase == Phase.Leave)
        {
            bool outwards = phase == Phase.Leave;
            double u = outwards ? Clamp(t / .59) : Clamp(t / 1.68);
            double distance = outwards ? 282 * u * (.5 + .5 * u) : 282 * (1 - u) * (1 - .53 * u);
            x += (west ? -1 : 1) * distance;
            if (outwards)
                right = !right;
            int row = outwards ? 0 : scene == 3 ? 2 : scene == 2 ? 1 : 0;
            double stride = outwards ? 120 : scene == 3 ? 83 : scene == 1 ? 106 : 92;
            double step = Math.Abs((outwards ? distance : 282 - distance) / stride);
            int index = (int)Math.Floor(step * 4) % 4;
            if (!outwards && u >= 1)
                index = 3;
            frame = 12 + 4 * row + index;
            scale = row == 2 ? .51 : .56;
            double height = row == 2 ? 4 : !outwards && scene == 1 ? 18 : 8;
            y -= Bounce(2 * step + .5) * height * (outwards ? 1 : 1 - Ease((u - .87) / .13));
        }
        else if (resting)
        {
            int idx = t < .3 ? 0 : t < .59 ? 1 : t < 1.35 ? 2 : 3;
            frame = 24 + idx;
            scale = .57;
            y -= 1.2 * (1 + Math.Sin(t * 2.4));
        }
        else
        {
            int n = 0;
            switch (scene)
            {
                case 0: // Paw up, knead in pairs, then chin on the pillow.
                    n = t < .55 ? 0 : t < 3.45 ? 1 : t < 6.2 ? 2 : t % 5 < 1.2 ? 1 : 2;
                    if (n == 1)
                        y -= 3 * Bounce(t * 2.6);
                    scale = n == 2 ? .50 : .493;
                    break;
                case 1: // Inspect, hug, then present the bun.
                    n = t < .95 ? 0 : t < 2.15 ? 1 : t % 4.6 < 1.2 ? 1 : 2;
                    y -= 10 * Arc((t - .88) / .46) + 6 * Arc((t - 2) / .48);
                    scale = .495;
                    break;
                case 2: // Skid to a stop, drop the croissant and wave.
                    n = t < .27 ? 0 : t < 1.2 ? 1 : 2;
                    x += (right ? 1 : -1) * 10 * Arc(t / .65);
                    y -= 6 * Arc(t / .3);
                    scale = .493;
                    break;
                default: // The baker approaches, presents the tray, takes a bow.
                    n = t < .5 ? 0 : t < 2 ? 1 : t % 5.4 < 1.6 ? 1 : 2;
                    scale = .443;
                    break;
            }
            frame = 3 * scene + n;
            y -= 1.2 * (1 + Math.Sin(t * 3.4));
            if (pat < .46)
                y -= 13 * Arc(pat / .46);
        }

        return new Pose(frame, x, y, scale, right, Clamp(1 - (317 - y) / 28));
    }
}
