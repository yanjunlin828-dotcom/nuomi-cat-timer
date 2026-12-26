namespace Nuomi;

// A paw anchor stays on the floor as the silhouette changes. All times are seconds.
// Frame groups: run 0–7, yawn 8–11, stretch 12–15, peek 16–23, drag 24–27,
// sulk 28–31, rub 32–35, fish 36–39, knead 40–43, jump 44–48, pillow 49–54.
internal static class PeachMotion
{
    internal const int Count = 55;

    internal static int Dream(double t, bool wake)
    {
        // A longer pause at each end of the breath avoids a mechanical metronome.
        double cycle = t % 9;
        if (wake && cycle > 7.6)
            return cycle < 7.85 ? 52 : cycle < 8.55 ? 53 : 54;
        return (cycle % 3.8) switch
        {
            < 1.1 => 49, < 1.65 => 50, < 2.4 => 51, < 2.95 => 50, _ => 49
        };
    }

    public static Pose At(int scene, bool west, Phase phase, double t, double pat, double reward,
        bool rested, bool deferred)
    {
        const double center = 177, floor = 313;
        double side = west ? -1 : 1;
        Pose Ground(int f, double scale = .68, double lift = 0, double dx = 0, bool reverse = false)
            => new(f, center + side * dx, floor - lift, scale, west ^ reverse, Math.Clamp(1 - lift / 42, .15, 1));
        static double Jump(double u) => u >= 1 || u < 0 ? 0 : 4 * u * (1 - u);
        if (phase == Phase.Arrive)
        {
            double u = Math.Min(1, t / 1.62);
            double dx = 275 * (1 - u) * (1 - .36 * u);
            int step = (int)((275 - dx) / 18) % 8;
            if (u < 1)
                return Ground(step, .71, (scene == 1 ? 12 : 5) * Math.Abs(Math.Sin((275 - dx) * Math.PI / 72)), dx);
            return Ground(8, .68, 2 * Jump((t - 1.62) / .28));
        }
        if (phase == Phase.Leave)
        {
            if (rested)
            {
                double u = Math.Clamp((t - .18) / .415, 0, 1);
                int f = t < .08 ? 45 : t < .17 ? 46 : t < .26 ? 48 : 47;
                return Ground(f, .71, 38 * Jump(u), 280 * u * u, true);
            }
            if (deferred)
            {
                int f = t < .13 ? 28 : t < .23 ? 29 : t < .35 ? 30 : 31;
                return Ground(f, .66, 0, 280 * Motion.Ease((t - .18) / .42), true);
            }
            return Ground((int)(t * 18) % 8, .71, 6 * Math.Abs(Math.Sin(t * 14)), 278 * t * t / .35, true);
        }
        if (phase == Phase.Rest)
        {
            if (t < 1.2)
                return Ground(40 + (int)(t / .3) % 2, .69);
            if (t < 1.85)
                return Ground(t < 1.5 ? 42 : 43, .69);
            return Ground(Dream(t - 1.85, false), .46);
        }
        if (reward < 3.15)
        {
            int f = reward < .32 ? 36 : reward < .61 ? 37 : reward < 1.49 ? 38 : 39;
            return Ground(f, .62, 6 * Jump((reward - .6) / .45));
        }
        if (pat < 1.6)
        {
            int f = pat < .26 ? 33 : pat < .65 ? 34 : pat < 1.35 ? 35 : 33;
            return Ground(f, .61, 6 * Jump(pat / .38));
        }

        if (phase == Phase.Linger)
            return t < .34 ? Ground(53, .46) : Ground(t < .62 ? 44 : 32, .61);
        double breath = 1.2 * (1 - Math.Cos(t * 2.7));
        int frame = scene switch
        {
            0 => t switch { < .34 => 9, < .65 => 10, < 1.22 => 11, < 1.55 => 12, < 3.7 => 13, < 4.15 => 14, _ => 15 },
            1 => (t % 4) switch { < .48 => 8, < 1.25 => 46, < 1.52 => 45, < 2.45 => 46, _ => 9 },
            2 => t switch { < .32 => 8, < .53 => 12, < 3.2 => 13, < 3.68 => 14, < 8 => 15, _ => 14 },
            _ => (t % 5) switch { < .32 => 44, < .75 => 45, < 1.05 => 46, < 1.45 => 47, < 2.35 => 48, _ => 32 }
        };
        double hop = frame == 47 ? 9 * Jump((t % 5 - 1.05) / .4) : 0;
        return Ground(frame, frame == 47 ? .61 : frame >= 44 ? .73 : .68, breath + hop);
    }
}
