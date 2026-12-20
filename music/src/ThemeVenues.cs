using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Decorations stop at the top tread. Footlights, center spot and
        // staircases are composited later, on the same marks as other venues.
        private void ThemeFloorRow(int x, int j, int r, double on, double pulse, int accent, double beat)
        {
            int y = 92 + j;
            if (Venue == 12)
            {
                int board = Mix(0x473253, j % 4 == 0 ? 0xf3a677 : 0xae645b, on * .76);
                Box(x - r, y, 2 * r + 1, 1, j % 4 == 3 ? 0x3a2541 : board);
                // Offset the joints by half a board on alternate planks.
                for (int i = -4; i <= 4; i++)
                {
                    int joint = (i * 2 + j / 4 % 2) * (17 + j / 3);
                    if (Math.Abs(joint) >= r - 4) continue;
                    Dot(x + joint, y, Rim);
                    if (j % 4 == 1) Dot(x + joint + 2, y, Mix(Edge, Warm, on));
                }
                return;
            }
            int dark = Mix(0x22234a, accent, on * .15);
            Box(x - r, y, 2 * r + 1, 1, dark);
            if (Venue == 11 && j % 6 != 5)
            {
                for (int i = -6; i < 6; i++)
                {
                    int left = i * r / 6, w = (i + 1) * r / 6 - left - 1;
                    int tint = i < 0 && ConcertColor == 0 ? 0xff47ad : accent;
                    bool light = (i + j / 6 + (int)beat) % 2 == 0;
                    Box(x + left + 1, y, w, 1, Mix(Rim, tint, on * (light ? .46 + pulse * .23 : .06)));
                }
            }
        }

        private void FloorOrbits(double on, double pulse)
        {
            int gold = Mix(Steel, Gold, on * (.43 + pulse * .23));
            for (int i = 0; i < 3; i++)
            {
                int r = 65 + i * 15;
                for (int s = -1; s <= 1; s += 2)
                {
                    int prev = r;
                    for (int j = 1; j <= 5; j++)
                    {
                        int u = Round(r * Math.Sqrt(1 - j * j / 36.0));
                        int start = Center + 7 + (s > 0 ? u : -prev);
                        Box(start, 100 - j, prev - u + 1, 1, gold);
                        Box(start, 100 + j, prev - u + 1, 1, gold);
                        prev = u;
                    }
                    Spark(Center + 7 + s * r, 100, 2, Mix(gold, Ice, on));
                }
            }
        }

        // A pair of rhythm cabinets with a sweeping row of arrow targets.
        // The marquee is deliberately readable from either side of the desk.
        private void NeonArcade(double beat, double on, double pulse, int accent)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                int x = Rear + s * 82;
                int trim = Mix(0x625494, s > 0 || ConcertColor != 0 ? accent : 0xff4aae, on);
                int edge = Mix(trim, White, 0.12 + on * pulse * 0.46);
                Box(x - 15, 24, 31, 68, Ink);
                Box(x - 14, 25, 29, 65, trim);
                Box(x - 12, 27, 25, 62, 0x2f2454);
                Panel(x - 17, 22, 35, 13, edge, Night);
                for (int n = -1; n <= 1; n++)
                {
                    int c = Mix(trim, White, on * (n == 0 ? pulse : .6));
                    for (int y = -3; y <= 3; y++)
                        Box(x + n * 9 + s * (Math.Abs(y) - 2) - 1, 28 + y, 3, 1, c);
                }
                Box(x - 11, 36, 23, 23, Ink);
                for (int n = -3; n <= 3; n++)
                {
                    int height = 2 + Round(on * (2 + 4 * pulse + 2 * Math.Cos(n * 1.3 + beat * 3)));
                    for (int i = 0; i < height; i++)
                        Box(x + 3 * n - 1, 55 - 2 * i, 2, 1, Mix(trim, Gold, i / 9.0));
                }
                Box(x - 17, 62, 35, 8, Ink);
                Box(x - 16, 63, 33, 3, Edge);
                Box(x - 15, 67, 31, 1, edge);
                Box(x - s * 9, 59, 2, 6, Ice);
                Oval(x - s * 9, 59, 3, 3, Ink);
                Oval(x - s * 9, 59, 2, 2, Rose);
                Dot(x - s * 9 - 1, 58, White);
                for (int i = 0; i < 3; i++) Box(x + s * (2 + i * 4) - 1, 62, 3, 2, i == 1 ? Gold : trim);
                Oval(x, 80, 9, 9, Ink);
                Oval(x, 80, 7, 7, trim);
                Oval(x, 80, 6, 6, Rim);
                Oval(x, 80, 2, 2, edge);
                Glow(x, 28, 14, trim, .3 * on);
                for (int n = 0; n < 3; n++)
                {
                    int v = 17 + 6 * n, tip = Rear + s * (62 - n * 6);
                    Bar(Rear + 12 * s, 13 + n * 5, tip, v, Ink, 1);
                    Bar(Rear + 12 * s, 13 + n * 5, tip, v, trim);
                    Box(tip - 2, v - 2, 5, 5, Ink);
                    Box(tip - 1, v - 1, 3, 3, edge);
                    int u = Rear + s * (32 + n * 13), y = 39 + n * 6;
                    double flash = on * (.5 + .5 * Math.Cos(beat * Math.PI - n * 1.6));
                    int color = Mix(0x433664, n == 1 ? Gold : edge, flash);
                    Glow(u, y, 12, color, flash * .6);
                    for (int border = 1; border >= 0; border--)
                    for (int j = -6; j <= 6; j++)
                    {
                        int w = j <= 0 ? j + 6 : 2;
                        Box(u - w - border, y + j - border, 2 * (w + border) + 1, 1 + 2 * border,
                            border > 0 ? Ink : color);
                    }
                }
            }
            int pink = Mix(0x934478, 0xff3983, on);
            Glow(Rear, 15, 24, pink, on * (.35 + pulse * .52));
            for (int n = 0; n < 2; n++)
            for (int y = 0; y < 11; y++)
            {
                int w = y < 3 ? 9 + 2 * y : 21 - 2 * y, gap = y < 2 ? 3 - 2 * y : 0;
                for (int s = -1; s <= 1; s += 2)
                {
                    int u = Rear + (s == 1 ? gap : -w);
                    if (n == 0) Box(u - 2, 4 + y * 2, w - gap + 5, 6, Ink);
                    else Box(u, 6 + y * 2, w - gap + 1, 2, Mix(pink, White, on * (.4 * pulse + .22 - .032 * y)));
                }
            }
            Box(Rear - 8, 9, 4, 2, Ice);
            Box(Rear - 10, 11, 2, 4, Ice);
        }

        // Pier at high tide. Water and pier rails share the same horizon,
        // leaving the space above the wheel and the lighthouse transparent.
        private void SunsetPier(double beat, double on, double pulse, int accent)
        {
            const int sun = Rear + 31, horizon = 56;
            int peach = Mix(0x7d4764, 0xff866a, on), gold = Mix(0xbc786f, 0xffeb98, on);
            Glow(sun, 38, 38, peach, on * .42);
            for (int y = 13; y < horizon; y++)
            {
                int width = Round(Math.Sqrt(24 * 24 - (37 - y) * (37 - y)));
                Box(sun - width, y, width * 2 + 1, 1, Mix(gold, peach, (y - 13) / 43.0));
            }
            for (int i = 0; i < 6; i++)
            {
                int x = Rear - 30 + i * 18, y = 22 + i * 17 % 31;
                Box(x - 11, y, 23, 1, peach);
                Box(x - 6, y - 2, 12, 2, Mix(peach, gold, .36));
                Box(x - 4, y - 3, 6, 1, gold);
            }
            for (int i = 0; i < 3; i++)
            {
                int x = sun - 15 + i * 8, y = 32 - i * 4 + i % 2 * 7;
                Bar(x - 3, y - 1, x, y + 1, Rim);
                Bar(x, y + 1, x + 3, y - 1, Rim);
            }
            for (int j = 0; j < 36; j++)
            {
                int r = 96 - j / 7;
                Box(Rear - r, horizon + j, r * 2, 1, Mix(0x51436e, Mix(Rim, 0x279abe, on), .75 - j / 53.0));
                if (j % 2 == 0)
                {
                    int w = 4 + (j * 13 % 17), drift = Round(Math.Sin(beat + j * 2) * 5);
                    Box(sun - w + drift, horizon + j, 2 * w, 1, Mix(gold, peach, j / 36.0));
                    for (int k = 0; k < 4; k++)
                        Box(Rear - 91 + k * 43 + (j * 5 + k * 11) % 29 - drift, horizon + j, 7, 1, Mix(Edge, Ice, .3 * on));
                }
            }
            const int tower = Rear + 81;
            for (int j = 0; j < 34; j++)
            {
                int w = 4 + j / 11;
                Box(tower - w - 1, 27 + j, 2 * w + 3, 1, Night);
                Box(tower - w, 27 + j, 2 * w + 1, 1,
                    j / 8 % 2 == 0 ? Mix(Edge, Warm, on) : Mix(0x662e59, 0xe94e65, on));
                Box(tower + w - 2, 27 + j, 3, 1, j / 8 % 2 == 0 ? Edge : 0x94365d);
            }
            Oval(tower, 61, 16, 4, 0x332a54);
            Box(tower - 7, 25, 15, 3, Ink);
            Box(tower - 5, 17, 11, 8, Rim);
            Box(tower - 3, 18, 7, 6, gold);
            for (int j = 0; j < 7; j++) Box(tower - j, 10 + j, j * 2 + 1, 1, 0xa24561);
            Glow(tower, 21, 12, Gold, on * (.6 + .4 * pulse));
            Spark(tower, 21, 2, gold);

            const int cx = Rear - 57, cy = 38;
            for (int s = -1; s <= 1; s += 2)
            {
                Bar(cx, cy, cx + 19 * s, 79, Rim, 2);
                Bar(cx, cy, cx + 19 * s, 79, peach);
            }
            for (int i = -30; i <= 30; i++)
            {
                int h = Round(Math.Sqrt(900 - i * i));
                for (int s = -1; s <= 1; s += 2)
                {
                    Box(cx + i, cy + s * h - 1, 1, 3, 0x5c4573);
                    Box(cx + s * h - 1, cy + i, 3, 1, 0x5c4573);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                double angle = beat * .055 + i * Math.PI / 6;
                int x = cx + Round(30 * Math.Cos(angle)), y = cy + Round(30 * Math.Sin(angle));
                Bar(cx, cy, x, y, Mix(Steel, peach, .63));
                Box(x - 4, y - 2, 9, 8, Rim);
                Box(x - 3, y - 1, 7, 6, i % 2 == 0 ? Mix(Edge, Ice, on) : peach);
                Box(x - 2, y, 5, 2, Mix(Steel, gold, .83));
                Dot(x, y - 1, White);
            }
            Oval(cx, cy, 6, 6, Rim);
            Oval(cx, cy, 4, 4, gold);
            Spark(cx, cy, 2, peach);
            for (int i = -5; i <= 5; i++)
            {
                int x = Rear + i * 18;
                Box(x - 2, 69, 5, 23, 0x462640);
                Box(x - 2, 68, 5, 3, Mix(Edge, accent, on));
                if (i == 5) continue;
                for (int n = 1; n < 18; n++)
                {
                    int y = 69 + n * (18 - n) / 18;
                    Dot(x + n, y, Rim);
                    if (n % 4 == 0) Box(x + n, y + 1, 2, 2, gold);
                }
            }
        }

        // An open brass sky dial with a tilted ring planet. Draw the far
        // half of the ring before the disc so the two arcs pass behind it.
        private void Observatory(double beat, double on, double pulse, int accent)
        {
            int gold = Mix(0x966455, Gold, on), blue = Mix(0x403467, accent, on);
            for (int i = -101; i <= 101; i++)
            {
                int x = Rear + i, y = 9 + Round(i * i * .0064);
                Box(x, y - 1, 1, 4, Night);
                Dot(x, y, gold);
                Dot(x, y + 4, blue);
                if (i % 5 == 0) Box(x, y + 5, 1, i % 15 == 0 ? 7 : 3, gold);
                if (i % 15 == 0) Spark(x, y, 2, Mix(gold, Ice, on));
            }
            for (int i = 0; i < 42; i++)
            {
                int x = i * 23 % 147 - 73, y = 25 + i * 11 % 39 + x * x / 255;
                double phase = .48 + .52 * Math.Sin(beat * 1.1 + i);
                int c = Mix(Steel, Ice, on * phase);
                if (i % 7 == 0) Spark(Rear + x, y, 2, c);
                else Dot(Rear + x, y, c);
            }
            Glow(Rear, 22, 29, blue, on * (.45 + pulse * .28));
            for (int pass = -1; pass <= 1; pass += 2)
            {
                if (pass > 0)
                {
                    for (int i = -17; i <= 17; i++)
                    {
                        int w = Round(Math.Sqrt(289 - i * i));
                        int shade = Mix(0x503398, blue, (17 - i) / 34.0);
                        if (i == -7 || i == -6 || i == 10) shade = Mix(shade, Ice, .42);
                        Box(Rear - w - 1, 21 + i, 2 * w + 3, 1, Ink);
                        Box(Rear - w, 21 + i, 2 * w + 1, 1, shade);
                        Box(Rear - w, 21 + i, 1 + w / 4, 1, Mix(shade, Ice, .45));
                    }
                }
                for (int i = -35; i <= 35; i++)
                {
                    int y = 21 + Round(pass * Math.Sqrt(1225 - i * i) * .22 - i * .28);
                    Box(Rear + i, y - 2, 1, 5, Ink);
                    Box(Rear + i, y - 1, 1, 3, gold);
                    Dot(Rear + i, y - 1, Mix(gold, White, on));
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                int x = Rear + s * 82;
                double a = beat * .22 + s * Math.PI / 2;
                int moon = Rear + Round(Math.Cos(a) * 52), y = 23 + Round(Math.Sin(a) * 15);
                Glow(moon, y, 9, Ice, .32 * on);
                Oval(moon, y, 4, 4, Ink);
                Oval(moon, y, 3, 3, s == 1 ? gold : blue);
                Dot(moon - 1, y - 1, White);
                // Tripod and eyepiece.
                for (int i = -1; i <= 1; i++)
                {
                    Bar(x, 59, x + i * 12, 91, Rim, 2);
                    Bar(x, 59, x + i * 12, 91, gold);
                }
                Bar(x + s * 17, 64, x - s * 15, 48, Ink, 3);
                Bar(x + s * 17, 64, x - s * 15, 48, gold, 1);
                for (int j = -9; j <= 15; j++)
                {
                    int u = x - s * j, v = 56 - j / 2;
                    int h = j > 10 ? 8 : j > 0 ? 6 : 4;
                    Box(u, v - h - 1, 1, 2 * h + 3, Ink);
                    Box(u, v - h, 1, 2 * h + 1, j > 10 || Math.Abs(j) <= 1 ? gold : 0x413e80);
                    Box(u, v - h + 1, 1, 2, Mix(Edge, Ice, on));
                }
                Oval(x, 61, 4, 4, Rim);
                Oval(x, 61, 2, 2, gold);
                Glow(x - 16 * s, 47, 12, blue, (pulse * .33 + .42) * on);
            }
        }
    }
}
