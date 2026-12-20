using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The stationary eight-sided roof and gallery provide a visual
        // reference for the moving deck, even when the crowd is dense.
        private void OrbitHall(double beat, double on, double pulse, int color)
        {
            int trim = Mix(0x9b6881, Gold, on);
            int lamp = Mix(Steel, Mix(color, White, pulse * 0.58), on);
            int violet = Mix(0x362554, 0xac62ff, on);
            for (int u = -122; u <= 122; u++)
            {
                int d = Math.Abs(u), x = HubX + u;
                int eave = 23 + Math.Min(48, d) / 12 - Math.Max(0, d - 48) / 14;
                int wall = 24 + d * d / 630;
                Box(x, wall, 1, HubY - wall, 0x19102e);
                for (int row = 0; row < 2; row++)
                {
                    int y = 35 + row * 14 + d * d / 570;
                    Box(x, y, 1, 2, 0x392652);
                    Dot(x, y + 2, Mix(Rim, row == 0 ? violet : lamp, on * 0.75));
                    if (d % 21 >= 16) continue;
                    for (int j = 1; j <= 3; j++)
                    {
                        int seed = (u * u + 33 * j + 11 * row + d * (j + 2)) % 37;
                        if (seed > 12) continue;
                        int c = seed < 3 ? trim : seed < 9 ? violet : lamp;
                        Dot(x, y - 3 * j + seed % 2, Mix(Rim, c, on * (0.3 + seed % 4 * 0.15)));
                    }
                }
                int top = 8 + d * 12 / 100;
                Box(x, top - 1, 1, eave + 6 - top, Ink);
                Box(x, top, 1, eave - top, d > 48 ? 0x3e285f : 0x59316e);
                Dot(x, top, Edge);
                Box(x, eave - 2, 1, 2, 0x291e47);
                Dot(x, eave, trim);
                Dot(x, eave + 3, Mix(Rim, lamp, 0.54));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 1; i <= 12; i++)
                {
                    int d = i * 10, x = HubX + side * d;
                    Bar(HubX + side * (d / 5), 10 + d / 42, x, 22 + Math.Min(48, d) / 12 -
                        Math.Max(0, d - 48) / 14, i % 5 == 0 ? trim : 0x251739);
                }
                int mast = HubX + side * 112;
                Box(mast - 5, 24, 11, 58, Ink);
                Box(mast - 4, 25, 1, 56, Steel);
                Box(mast + 4, 25, 1, 56, Steel);
                for (int i = 0; i < 6; i++)
                {
                    int y = 26 + i * 9;
                    Bar(mast - 3, y, mast + 3, y + 8, 0x623578);
                    Bar(mast + 3, y, mast - 3, y + 8, Rim);
                    Box(mast - 1, y + 1, 3, 2, i % 2 == 0 ? lamp : violet);
                }
                for (int i = 0; i < 3; i++)
                {
                    int x = HubX + side * (55 + i * 21), y = 30 - i * 2;
                    int c = i == 0 ? Mix(Steel, 0xff1a3c, on) :
                        i == 1 ? Mix(Steel, White, on) : Mix(Steel, 0xff3462, on);
                    if (on > 0)
                    {
                        int to = HubX + side * (65 + Round(41 * Math.Sin(beat * 0.39 + i * 2.1)));
                        Beam(x, to, y, c, on * (0.42 + 0.24 * pulse));
                        Glow(x, y, 11, c, on * 0.84);
                    }
                    Box(x - 4, y - 2, 9, 4, Ink);
                    Box(x - 3, y - 1, 7, 2, c);
                    Box(x - 2, y, 5, 1, Mix(c, White, on));
                }
            }
            Box(HubX - 11, 7, 23, 4, Ink);
            Box(HubX - 9, 8, 19, 2, trim);
            Oval(HubX, 5, 5, 4, Ink);
            Oval(HubX, 5, 4, 3, trim);
            Bar(HubX, 0, HubX, 3, trim);
            Dot(HubX - 2, 4, Warm);
        }

        private void Turntable(double angle, double on, double pulse, int color)
        {
            int light = Mix(0x664264, Mix(color, White, pulse * 0.48), on);
            int amber = Mix(0x896177, Gold, on);
            // A low, fixed apron meets the usual side staircases.
            Box(HubX - 112, 84, 225, H - 84, Ink);
            Box(HubX - 108, 98, 217, 11, 0x432147);
            Box(HubX - 108, 105, 217, 1, amber);
            for (int i = -12; i <= 12; i++)
            {
                int x = HubX + 8 * i;
                Box(x - 3, 111, 7, 15, 0x312144);
                Box(x - 2, 112, 5, 12, Rim);
                Box(x - 1, 118, 3, 3, light);
            }
            DrawStairs(amber, light);
            Oval(HubX, HubY + 6, 123, 30, Ink);
            Oval(HubX, HubY + 5, 121, 30, amber);
            Oval(HubX, HubY + 4, 121, 30, 0x612048);
            Oval(HubX, HubY + 2, 122, 30, Ink);
            Oval(HubX, HubY, 121, 30, light);
            Oval(HubX, HubY, 116, 29, Ink);
            Oval(HubX, HubY, 113, 27, 0x6b3768);
            Oval(HubX, HubY, 110, 26, 0x291c48);
            Oval(HubX, HubY, 98, 23, Mix(0x3d254c, color, on * 0.17));
            Oval(HubX, HubY, 72, 17, 0x1a1736);
            for (int n = 0; n < 10; n++)
            {
                double a = angle + Turn * n / 10;
                double x = Math.Sin(a), z = Math.Cos(a);
                if ((n & 1) == 1)
                {
                    Bar(HubX + Round(40 * x), HubY + Round(9 * z),
                        HubX + Round(111 * x), HubY + Round(26 * z), amber);
                }
                else
                {
                    var star = Band == null || Band.Count < 5 ? null : Band.Members[n / 2];
                    int hue = star == null ? light : Mix(light, Idol.Fabrics[star.Fabric], on * 0.7);
                    int u = HubX + Round(OrbitRadius * x), v = HubY + Round((Deck - HubY) * z);
                    Oval(u, v, 19, 5, Ink);
                    Oval(u, v, 18, 4, hue);
                    Oval(u, v, 17, 3, Mix(Rim, hue, 0.35));
                }
            }
            // Curved segments on the moving fascia share the riders' angle.
            for (int i = 0; i < 40; i++)
            {
                double a = angle + Turn * i / 40;
                if (Math.Cos(a) < 0) continue;
                double b = a + Turn / 54;
                int u = HubX + Round(120 * Math.Sin(a)), v = HubY + Round(30 * Math.Cos(a));
                int x = HubX + Round(120 * Math.Sin(b)), y = HubY + Round(30 * Math.Cos(b));
                int hue = i % 8 == 0 ? amber : i % 2 == 1 ? light : Mix(Rim, light, 0.42);
                Bar(u, v + 2, x, y + 2, hue, 1);
                if (i % 8 == 0) Spark(u, v + 2, 1, Mix(amber, White, on));
            }
        }

        // Faceted blooms on the wraparound screen. Their width follows
        // the projected panel, so petals fold away around the two edges.
        private void OrbitTower(double angle, double on, double pulse, int color, double walk)
        {
            int lamp = Mix(0x603d68, Mix(0xff226c, color, 0.35), on);
            int amber = Mix(0x85607d, Gold, on);
            Oval(HubX, HubY, 51, 10, Ink);
            Oval(HubX, HubY, 49, 9, amber);
            Oval(HubX, HubY, 48, 8, 0x301741);
            for (int i = 0; i < 8; i++)
            {
                double a = angle + Turn * (i - 0.5) / 8, b = a + Turn / 8;
                int x0 = HubX + Round(46 * Math.Sin(a)), x1 = HubX + Round(46 * Math.Sin(b));
                if (x1 <= x0) continue;
                int y0 = 18 + Round(6 * Math.Cos(a)), y1 = 18 + Round(6 * Math.Cos(b));
                int mid = (x0 + x1) / 2, y = (y0 + y1) / 2 + 29;
                int hue = i % 2 == 0 ? lamp : Mix(0x493458, 0xa05fff, on);
                hue = Mix(hue, Night, walk * 0.42);
                for (int x = x0; x <= x1; x++)
                {
                    int top = y0 + Round((y1 - y0) * (x - x0) / (double)(x1 - x0));
                    Box(x, top - 3, 1, 64, Ink);
                    Box(x, top + 2, 1, 54, Mix(Night, hue, 0.14 + 0.09 * (i % 2)));
                    Dot(x, top, amber);
                    Dot(x, top + 58, lamp);
                    if ((x - x0) % 4 == 0)
                        for (int j = 5; j <= 54; j += 5) Dot(x, top + j, Mix(Rim, hue, 0.26));
                }
                Box(x0, y0 + 3, 1, 52, amber);
                if (x1 - x0 < 6) continue;
                int radius = Math.Max(1, (x1 - x0) / 2 - 2);
                for (int v = -21; v <= 21; v++)
                {
                    int h = Math.Abs(v);
                    if (h <= 13)
                    {
                        // Four folded petals point toward the corners.
                        int a0 = Round(radius * Math.Max(0, (h - 5) / 10.0));
                        int a1 = Round(radius * Math.Min(0.85, 0.29 + h / 14.0));
                        int fold = (a0 + a1) / 2;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            int u = mid + side * a0;
                            int tip = mid + side * a1;
                            int split = mid + side * fold;
                            Bar(u, y + v, split, y + v, Mix(hue, Night, 0.52));
                            Bar(split, y + v, tip, y + v, Mix(hue, Night, v < 0 ? 0.18 : 0.31));
                            Dot(tip, y + v, hue);
                        }
                    }
                    int core = Round(radius * 0.39 * (1 - Math.Abs(h - 10) / 10.0));
                    if (core > 0)
                    {
                        Box(mid - core, y + v, core + 1, 1, Mix(hue, White, v < 0 ? 0.51 * on : 0.25 * on));
                        Box(mid, y + v, core + 1, 1, Mix(hue, Night, v < 0 ? 0.04 : 0.25));
                    }
                    if (h < 5)
                    {
                        int w = Round(radius * (1 - Math.Abs(v) / 5.0));
                        Box(mid - w, y + v, 2 * w + 1, 1, Mix(hue, White, on * (v < 0 ? 0.34 : 0.12)));
                    }
                }
                if (radius >= 5)
                {
                    Oval(mid, y, 3, 3, Ink);
                    Spark(mid, y, 2, Mix(amber, White, on * (pulse + walk * 0.6)));
                    Glow(mid, y, radius, 0xffcede, on * pulse * 0.24);
                }
            }
            Oval(HubX, 16, 46, 6, Ink);
            Oval(HubX, 16, 44, 5, amber);
            Oval(HubX, 16, 42, 4, 0x372249);
            for (int i = -6; i <= 6; i++)
                Box(HubX + 6 * i - 1, 16 + Round(3 * Math.Cos(i * 0.24)), 3, 1, lamp);
        }
    }
}
