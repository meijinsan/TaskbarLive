using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private const int BarLeft = Center + 5 - 120;
        private const int Walnut = 0x301923, Charcoal = 0x190f1a, Copper = 0xbd6037;

        // Room coordinates run from 0 to 240. The back wall spans 40..200.
        // The stools stop at row 57, leaving a clear floor to the platform.
        private const int BackFloor = 52, PlatformBack = 76;

        private void JazzRoom(Performance show)
        {
            const int x = BarLeft;
            double on = show.StagePosition, pulse = show.ScenePulse * on;
            Box(x - 1, 4, 243, 108, Charcoal);
            JazzWalls();
            JazzFloor();
            JazzCounter();
            BarService(show.Now);

            // Small lights over the distant bar, a larger pair close to the stage.
            JazzPendant(x + 51, 19, 3, on, pulse);
            JazzPendant(x + 99, 19, 3, on, pulse);
            JazzPendant(x + 147, 19, 3, on, pulse);
            JazzPendant(x + 18, 26, 5, on, pulse);
            JazzPendant(x + 222, 26, 5, on, pulse);
            Oval(x + 111, 101, 75, 7, 0x321420);
            Oval(x + 111, 100, 74, 6, 0x974230);
            Oval(x + 111, 100, 71, 5, 0x481727);
            Box(x, 111, 241, 17, 0x26151f);
            Box(x, 111, 241, 1, 0xdc8440);
            Box(x, 113, 241, 2, Walnut);
            for (int j = -3; j <= 3; j++)
            {
                int u = x + 120 + 20 * j;
                Box(u - 8, 116, 17, 10, 0x5d2c27);
                Box(u - 7, 117, 15, 8, 0x351a20);
                Box(u - 4, 117, 9, 2, 0xe58239);
                Glow(u, 118, 9, 0xfa6927, .23 + .23 * pulse);
            }
            DrawStairs(0xbb6a3c, 0x8b4131);
        }

        private void JazzWalls()
        {
            const int x = BarLeft;
            Box(x + 1, 6, 239, 61, 0x2e1821);
            // Ceiling joists taper toward the bar. A copper duct follows the
            // front beam, leaving the sightline to the back wall open.
            for (int j = 0; j < 9; j++)
            {
                int u = x + 16 + 26 * j;
                Bar(u, 6, x + 48 + 18 * j, 17, Charcoal, 1);
                Bar(u + 2, 6, x + 49 + 18 * j, 17, 0x633128);
            }
            Box(x + 2, 8, 237, 6, Charcoal);
            Box(x + 3, 9, 235, 4, 0x4e2625);
            Box(x + 3, 10, 235, 1, 0x733328);
            for (int i = 12; i < 239; i += 27) Box(x + i, 8, 2, 6, Charcoal);
            Box(x + 40, 16, 161, 36, 0x4d2427);
            Box(x + 40, 17, 161, 1, 0x89422d);
            Box(x + 40, 49, 161, 3, Charcoal);

            // Panelled side walls and framed records, outside the aisle.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 39; j++)
                {
                    int u = x + 120 + side * (80 + j);
                    int top = 16 - j / 10, bottom = BackFloor + j / 3;
                    Box(u, top, 1, bottom - top, Mix(0x71332b, Walnut, j / 41.0));
                    int rail = 41 + j / 6;
                    Box(u, rail, 1, bottom - rail, j % 10 < 2 ? Charcoal : 0x43202a);
                    Dot(u, rail, 0xa94f31);
                    Dot(u, rail + 2, Walnut);
                    Box(u, bottom - 3, 1, 3, Charcoal);
                    Dot(u, bottom - 3, 0x8c402d);
                }
                for (int i = 0; i < 2; i++)
                {
                    int u = x + 120 + side * (89 + 23 * i), v = 32 + 4 * i;
                    int r = 4 + i;
                    Box(u - r - 2, v - r - 3, 2 * r + 5, 2 * r + 7, Charcoal);
                    Box(u - r - 1, v - r - 2, 2 * r + 3, 2 * r + 5, 0x995133);
                    Box(u - r, v - r - 1, 2 * r + 1, 2 * r + 3, 0x321c29);
                    Oval(u, v, r - 1, r, i == 0 ? Copper : 0x171221);
                    Oval(u, v, 1, 1, i == 0 ? Walnut : Copper);
                    Dot(u, v, 0xffbc69);
                    Bar(u - 2, v - 1, u - 1, v - 3, 0xf3914d);
                }
            }
            // Amber light through the slatted glass beside the end of the bar.
            Box(x + 158, 19, 37, 33, Charcoal);
            Box(x + 160, 20, 33, 31, 0x8a412c);
            Box(x + 162, 22, 29, 29, Walnut);
            for (int j = 0; j < 7; j++)
                Box(x + 164, 24 + 3 * j, 25, 2, Mix(0xd0773d, 0x75302a, j / 7.0));
            Box(x + 175, 22, 2, 28, Walnut);
            Box(x + 163, 46, 26, 3, 0x5a2d28);
            Box(x + 179, 38, 1, 4, 0xffb656);
            Glow(x + 177, 34, 21, 0xf58238, .22);
        }

        private void JazzCounter()
        {
            const int x = BarLeft + 42, width = 110;
            // All three cabinets and the counter run parallel to the far wall.
            Box(x, 19, width, 31, Charcoal);
            for (int bank = 0; bank < 3; bank++)
            for (int row = 0; row < 2; row++)
            {
                int left = x + 3 + bank * 36, shelf = 28 + row * 9;
                Box(left, shelf - 7, 32, 7, 0x562626);
                Box(left, shelf - 4, 32, 4, 0xb4512b);
                Box(left, shelf, 32, 1, 0xe69549);
                for (int i = 0; i < 7; i++)
                {
                    int u = left + 2 + i * 4 + i / 2, n = (i * 7 + bank + 3 * row) % 5;
                    int h = 3 + n % 2;
                    int glass = n == 0 ? 0x303536 : n == 1 ? 0x562527 : 0x81331e;
                    Box(u - 1, shelf - h, 3, h, glass);
                    Box(u, shelf - h - 2, 1, 3, glass);
                    Dot(u, shelf - h - 2, 0xe48743);
                    Box(u - 1, shelf - 2, 2, 1, n % 2 == 0 ? 0xf1ac56 : 0xc45c31);
                }
            }
            Box(x - 3, 39, width + 6, 15, Charcoal);
            Box(x - 4, 39, width + 8, 3, 0x9b452a);
            Box(x - 4, 41, width + 8, 1, 0xf39d50);
            Box(x - 2, 43, width + 4, 1, 0x6b2e25);
            for (int i = 0; i < 6; i++)
            {
                int u = x + 10 + 18 * i;
                Box(u - 8, 45, 16, 7, 0x532326);
                Box(u - 7, 46, 14, 5, 0x311725);
                Box(u - 9, 51, 18, 1, 0x905030);
                // Red leather stools, brass rings and small cast shadows.
                Oval(u + 1, 57, 7, 1, Walnut);
                Box(u - 1, 49, 3, 9, Charcoal);
                Box(u, 49, 1, 7, 0xd57e43);
                Oval(u, 54, 3, 1, Charcoal);
                Box(u - 2, 54, 5, 1, 0xad6040);
                Oval(u, 57, 4, 1, Charcoal);
                Box(u - 2, 56, 4, 1, 0x804129);
                Oval(u, 49, 5, 2, Charcoal);
                Oval(u, 48, 4, 1, 0xa4342d);
                Box(u - 2, 47, 5, 1, 0xf28448);
                Box(u - 3, 49, 7, 1, 0x70232a);
            }
        }

        private void JazzFloor()
        {
            const int x = BarLeft;
            // The walking aisle wraps around a low, bevelled stage. Planks
            // widen toward the camera and catch reflections under the lamps.
            // Every seam points at the same spot on the far wall. Rasterize
            // the rows between seams so even the shallow diagonals stay solid.
            for (int y = BackFloor; y <= 110; y++)
            {
                int depth = y - BackFloor;
                int half = Math.Min(119, 80 + depth * 3);
                double width = 8 + depth * .32;
                for (int i = -10; i < 10; i++)
                {
                    int left = Round(i * width), right = Math.Min(half + 1, Round((i + 1) * width));
                    if (right <= -half || left > half) continue;
                    int shade = Mix(0x381922, 0x873627, .26 + ((i + 10) * 3 % 7) * .047);
                    int j = Math.Max(-half, left);
                    Box(x + 120 + j, y, right - j, 1, shade);
                    if (left >= -half)
                    {
                        int seam = Math.Max(1, Round(Math.Abs(i) * .32));
                        Box(x + 120 + left, y, seam, 1, Walnut);
                        Dot(x + 120 + left + seam, y, 0x763429);
                    }
                }
            }
            for (int j = 0; j < 4; j++)
            for (int i = 0; i < 20; i++)
            {
                int u = x + 54 + 42 * j + Round((j - 1.5) * i * 1.2);
                int length = 3 + (i * 13 + j) % 9;
                double shine = (20 - i) * (i % 3 == 0 ? .023 : .012);
                for (int k = -length; k <= length; k++)
                    Light(u + k, 58 + i, 0xff9b50, shine);
            }
            Glow(x + 46, 62, 23, 0xef7836, .18);
            Glow(x + 180, 61, 22, 0xef7836, .22);
            // A shallow stage raised above the aisle. Keep the rim outside
            // the piano legs and leave an entrance on either side.
            for (int y = PlatformBack; y <= 110; y++)
            {
                int half = Math.Min(119, 82 + (y - PlatformBack) * 2);
                int u = x + 120 - half;
                int board = (y - PlatformBack) % 8;
                int shade = board == 0 ? 0x4f1e24 : board == 1 ? 0x843527 : 0x702927;
                Box(u, y, 2 * half + 1, 1, y == PlatformBack ? 0xdf8046 : shade);
                if (half < 119)
                {
                    Box(u, y, 2, 1, Copper);
                    Box(x + 119 + half, y, 2, 1, Copper);
                }
            }
            Glow(x + 64, 93, 36, 0xff8a39, .20);
            Glow(x + 166, 93, 36, 0xff8a39, .20);
        }

        private void JazzPendant(int x, int y, int r, double on, double pulse)
        {
            Box(x - 1, 6, 2, y - 6, Charcoal);
            Oval(x, y - r - 3, r - 1, 2, Charcoal);
            Oval(x, y, r + 1, r + 3, Walnut);
            Glow(x, y + 2, r * 3 + 3, 0xff6220, .42 + .3 * on + .10 * pulse);
            Oval(x, y, r, r + 2, 0xff641f);
            Oval(x, y + 1, r - 1, r, 0xffc245);
            for (int j = -r; j <= r; j += 3) Box(x - r + 1, y + j, 2 * r - 1, 1, 0xfb9230);
            Oval(x, y + 1, Math.Max(1, r / 2), r - 1, 0xfff3a9);
            Box(x - r / 2, y + r + 2, r + 1, 1, 0x832d20);
        }

        // Small, independent shifts in light. Sample by time so repainting a
        // frame or opening a preview cannot speed the flames up.
        private static double CandleLight(double time, int seed)
        {
            double t = time * (4 + seed % 3) + seed * .61;
            double n = Math.Floor(t);
            double a = Math.Sin(n * 43.63 + seed) * 891.37;
            double b = Math.Sin((n + 1) * 43.63 + seed) * 891.37;
            a -= Math.Floor(a);
            b -= Math.Floor(b);
            return a + (b - a) * Performance.Ease(t - n);
        }

        private void Votive(int x, int y, double now, int seed, int radius)
        {
            double flicker = CandleLight(now, seed);
            double light = .4 + .26 * flicker;
            int wax = y - radius * 2, wick = wax - 2;
            int lean = Round((CandleLight(now * .65, seed + 2) - .5) * 2);
            Oval(x, y, radius + 3, 2, 0x49202a);
            Box(x - radius - 1, wax - 1, radius * 2 + 3, y - wax + 1, 0x592333);
            Box(x - radius, wax, radius * 2 + 1, y - wax, 0xba4c24);
            Box(x - radius + 1, wax, radius * 2 - 1, y - wax - 1, 0xff9636);
            Box(x - radius, wax - 1, radius * 2 + 1, 1, 0xffca65);
            Dot(x, wax, Charcoal);
            Glow(x, wick, radius * 5, 0xff7422, light);
            Glow(x, wick, radius * 3, 0xffbc4e, light);
            Oval(x, wick - 1, 1, 2, 0xffb833);
            Bar(x, wick, x + lean, wick - 2 - Round(flicker * 2), 0xfff4ae);
            Dot(x, wick - 1, White);
            Box(x - radius + 1, wax + 1, 1, radius, 0xffe196);
            for (int j = 1; j < 5; j++)
            {
                int w = j % 2 + radius - 2;
                Box(x - w + lean, y + j, 2 * w + 1, 1, Mix(0x9a4023, 0xffd66e, light - .1 * j));
            }
        }

        private void JazzTable(int x, int y, int width, int offset, int seed, double now)
        {
            // The near edge is just below the frame. Keep the middle open
            // for the singer's feet and both exit stairs clear.
            Oval(x, y + 3, width + 1, 8, Charcoal);
            Oval(x, y + 1, width, 7, 0x924023);
            Oval(x, y, width, 7, Charcoal);
            Oval(x, y, width - 2, 6, 0x592127);
            Oval(x, y, width - 5, 5, 0x752d23);
            Bar(x - width + 8, y - 2, x + width - 8, y - 2, 0x5b2020);
            Box(x - width + 9, y + 3, width + 4, 1, 0x581924);
            Glow(x + offset, y, 16, 0xf77c26, .38);
            Votive(x + offset, y, now, seed, 3);
        }
    }
}
