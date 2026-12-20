using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private const int TierCenter = Center + 5, TierTop = 65;
        private const int TierSky = 0x6258ff, TierBlue = 0x24216e, TierGold = 0xffcd66;

        private void TierStage(Performance show, Idol idol)
        {
            double front = CastApproach(show);
            double on = show.StagePosition * (0.58 + 0.42 * show.Motion);
            // During the exit the inner pair ride their riser down together.
            // Bring it back up once the last member has cleared the stairs.
            double lift = show.SideStairs ? Performance.Ease((front - 0.73) / 0.27)
                + 1 - Performance.Ease(front / 0.24) : 1;
            double walk = show.SideStairs ? Math.Min(1, front / 0.73) : front;
            int upper = Deck - Round((Deck - TierTop) * lift);
            int accent = ConcertColor == 0 ? 0xc485ff : ConcertColor;
            TierSkyline(show.SceneBeat, on, show.ScenePulse, accent);
            TerraceWings(show, on, accent);
            TierFloor(upper, show.SceneBeat, on, show.ScenePulse, accent);
            if (front <= 0 || Band == null) return;
            // Upper pair first. Upper and lower stations are staggered so
            // a drum kit on either level leaves all four faces in view.
            for (int row = 1; row >= 0; row--)
            for (int side = -1; side <= 1; side += 2)
            {
                int slot = side < 0 ? row : 3 - row;
                if (slot >= Band.Count) continue;
                Performance s = Band.Shows[slot];
                Idol star = Band.Members[slot];
                int x = TierCenter + side * (row == 1 ? 28 : 82);
                int y = row == 1 && walk >= 1 ? upper : Deck;
                double scale = row == 1 && walk >= 1 ? 0.84 - 0.08 * lift : 0.84;
                if (walk < 1 && show.SideStairs)
                    WalkStairs(s, star, walk, x, y, scale, TierCenter - show.ExitSide * 82);
                else if (front < 1 && !show.SideStairs)
                    StageLift(s, star, front - row * 0.29 * front * (1 - front), x,
                        row == 1 ? TierTop : Deck, row == 1 ? 0.76 : 0.84, 26);
                else
                {
                    CapturePerformer(s, star, 0);
                    ProjectCel(x, y, scale);
                }
            }
        }

        private void TierSkyline(double beat, double on, double pulse, int accent)
        {
            int blue = Mix(0x373264, TierSky, on);
            int rim = Mix(0x595784, accent, on);
            int gold = Mix(0x82697c, TierGold, on);
            int sparkle = Mix(gold, White, on * (0.38 + pulse * 0.55));
            // An open, shallow fan of indigo scrims sweeps down to two
            // vertical speaker stacks. Luminous pinstripes pick out the edge.
            for (int u = -110; u <= 110; u++)
            {
                int x = TierCenter + u;
                int top = 8 + u * u / 325;
                int panel = Mix(0x141634, TierBlue, on * (0.8 + 0.2 * Math.Cos(u * 0.4)));
                Box(x, top, 1, Deck - top, panel);
                Box(x, top, 1, 4, Ink);
                Dot(x, top + 1, rim);
                Dot(x, top + 5, blue);
                if (u % 8 == 0)
                    Box(x - 1, top + 4, 3, 2, (u / 8 + (int)beat) % 3 == 0 ? sparkle : blue);
            }
            for (int n = 0; n < 34; n++)
            {
                int u = (n * 37 % 201) - 100;
                int y = 17 + u * u / 325 + (n * 23 % 42);
                int color = Mix(Steel, Ice, on * (0.47 + 0.47 * Math.Cos(n + beat * 1.7)));
                if (n % 6 == 0) Spark(TierCenter + u, y, 1, color);
                else Dot(TierCenter + u, y, color);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int n = 0; n < 3; n++)
                {
                    int foot = TierCenter + side * (34 + n * 19) + Round(17 * Math.Cos(beat * 0.62 + n * 0.45));
                    int top = TierCenter + side * (51 + n * 20);
                    Beam(foot, top, 4 + 3 * n, n == 1 ? Ice : Lilac, on * (0.26 + pulse * 0.21));
                }
                // Keep both trails in the open arch between the balconies.
                {
                    double t = (beat / 4 + (side > 0 ? 0.34 : 0)) % 1;
                    int x = TierCenter + side * (6 + Round(46 * t));
                    int y = 4 + Round(5 * t * t);
                    double intensity = on * Math.Min(Performance.Ease(t * 4), Performance.Ease((1 - t) * 4));
                    for (int i = 0; i < 14 && intensity > 0; i++)
                    {
                        double f = Math.Max(0, t - i / 46.0);
                        int h = 4 + Round(5 * f * f);
                        Light(x - side * i, h, Gold, intensity * (1 - i / 14.0));
                        Light(x - side * i, h + 2, Ice, intensity * (1 - i / 14.0));
                    }
                    Glow(x, y, 8, Warm, 0.74 * intensity);
                    if (intensity > 0.3) Spark(x, y, 2, sparkle);
                }
                int stack = TierCenter + side * 108;
                Panel(stack - 10, 48, 21, 48, blue, Night);
                for (int i = 0; i < 2; i++)
                {
                    int y = 61 + i * 20;
                    Oval(stack, y, 8, 8, Ink);
                    Oval(stack, y, 7, 7, rim);
                    Oval(stack, y, 6, 6, TierBlue);
                    Oval(stack, y, 3, 3, Ink);
                    Oval(stack, y, 1, 1, sparkle);
                    Glow(stack, y, 8, accent, pulse * 0.48);
                }
                Box(stack - 10, 46, 21, 3, Ink);
            }
            int cx = TierCenter, cy = 25;
            Glow(cx, cy, 23, TierSky, on * (0.56 + 0.4 * pulse));
            for (int j = -13; j <= 13; j++)
            {
                int half = 1 + Round(11 * Math.Pow(1 - Math.Abs(j) / 13.0, 2.6));
                Box(cx - half - 1, cy + j, half * 2 + 3, 1, Ink);
                Box(cx - half, cy + j, half * 2 + 1, 1, gold);
                Box(cx - half, cy + j, half, 1, sparkle);
            }
            Spark(cx, cy, 4, Mix(Edge, White, on));
            Glow(cx, cy, 10, Ice, on * (0.4 + pulse * 0.54));
        }

        private void TierFloor(int upper, double beat, double on, double pulse, int accent)
        {
            int gold = Mix(0x776688, TierGold, on);
            int bright = Mix(gold, White, on * (0.25 + .55 * pulse));
            int rim = Mix(0x444773, accent, on);
            int blue = Mix(TierBlue, TierSky, 0.25 + 0.46 * on);
            int silver = Mix(0x646086, 0xd7def3, on);
            int strip = Mix(0x9755dc, White, pulse * 0.69);
            // Foreshortened runway over a double row of footlights.
            for (int v = 0; v <= 18; v++)
            {
                int w = 105 + v / 2;
                int y = Deck - 10 + v;
                int color = Mix(0x39395e, silver, 0.6 + v / 55.0);
                Box(TierCenter - w, y, w * 2 + 1, 1, v == 18 ? Ink : v % 6 == 0 ? silver : color);
                for (int n = -6; n <= 6; n++) Dot(TierCenter + n * w / 6, y, silver);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Oval(TierCenter + side * 82, Deck, 24, 5, blue);
                Oval(TierCenter + side * 82, Deck, 23, 4, silver);
                Oval(TierCenter + side * 82, Deck, 19, 3, Mix(silver, Ice, on * .61));
            }
            Panel(TierCenter - 102, 111, 205, 17, blue, Night);
            for (int n = -9; n <= 9; n++)
            {
                int tint = Mix(blue, rim, 0.5 + 0.48 * Math.Cos(beat * Math.PI - n * .55));
                int x = TierCenter + 10 * n;
                Bar(x - 4, 114, x, 121, tint, 1);
                Bar(x, 121, x + 4, 114, tint, 1);
                Box(x - 3, 111, 7, 1, bright);
                Glow(x, 111, 9, strip, on * (0.36 + pulse * 0.24));
            }
            // The center platform carries a luminous staircase as it
            // telescopes. Two fans of light run down the side panels.
            int height = Deck - upper;
            if (height > 0)
            {
                for (int v = 0; v < height; v++)
                {
                    int y = upper + v;
                    int width = 54 + v / 5;
                    int stairs = 15 + v / 2;
                    Box(TierCenter - width, y, 2 * width + 1, 1, Ink);
                    int step = v % 5 == 0 ? silver : v % 5 == 1 ? strip : TierBlue;
                    Box(TierCenter - stairs, y, 2 * stairs + 1, 1, step);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Box(TierCenter + side * stairs - 1, y, 3, 1, gold);
                        Dot(TierCenter + side * (stairs + 1), y, bright);
                        for (int j = 0; j < 4; j++)
                        {
                            int dx = stairs + 5 + j * (width - stairs - 6) / 4;
                            int tint = Mix(TierBlue, rim, on * (.5 + .48 * Math.Cos(.26 * v - 2 * beat + j)));
                            Box(TierCenter + side * dx - 1, y, 3, 1, v % 4 == 0 ? blue : tint);
                        }
                    }
                }
            }
            for (int v = -5; v <= 4; v++)
            {
                int w = 54 - Math.Max(-v, 0);
                int color = v == 4 ? strip : v == 3 ? Ink : v == -5 ? rim : silver;
                Box(TierCenter - w, upper + v, 2 * w + 1, 1, color);
            }
            for (int side = -1; side <= 1; side += 2)
                Oval(TierCenter + 28 * side, upper, 20, 2, Mix(silver, Ice, on * 0.6));
            for (int i = -5; i <= 5; i++)
                Glow(TierCenter + i * 10, upper + 6, 9, strip, on * (0.33 + pulse * 0.4));
            DrawStairs(bright, rim);
        }
    }
}
