using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void VenueBackdrop(int style, double beat, double on, double pulse, int accent)
        {
            switch (style)
            {
                case 1: MoonGarden(beat, on, pulse, accent); break;
                case 2: PrismClub(beat, on, pulse, accent); break;
                case 3: Festival(beat, on, pulse, accent); break;
                case 4: StreetCorner(beat, on, pulse); break;
                case 5: CoffeeShop(beat, on); break;
                case 6: MallStage(beat, on, accent); break;
                case 7: LiveHouse(on, pulse, accent); break;
                case 8: OpenAir(beat, on, pulse, accent); break;
                case 9: ConcertHall(beat, on, accent); break;
                case 10: Arena(beat, on, pulse, accent); break;
                case 11: NeonArcade(beat, on, pulse, accent); break;
                case 12: SunsetPier(beat, on, pulse, accent); break;
                case 13: Observatory(beat, on, pulse, accent); break;
            }
        }

        // A low garland, runway arrows or a pair of lantern stands. Leave the
        // middle of the deck open for the soloist and the front fascia clear.
        private void VenueTrim(int style, double beat, double on, double pulse, int accent)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                if (style == 1)
                {
                    for (int i = 0; i < 7; i++)
                        Blossom(Rear + s * (50 + 8 * i), 86 + (i < 3 ? i : 6 - i) * 2, i, on);
                }
                else if (style == 2)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        int x = Center + 5 + s * (61 + i * 9);
                        double sweep = 0.5 + 0.5 * Math.Cos(beat * Math.PI + i * 1.25);
                        int c = Mix(0x71569e, Mix(accent, Aqua, sweep), on * (0.83 + pulse * 0.17));
                        for (int j = -3; j <= 3; j++)
                        {
                            int u = x + s * Round(1.5 * Math.Abs(j));
                            Box(u - 2, 101 + j, 5, 1, Ink);
                            Box(u - 1, 101 + j, 2, 1, c);
                        }
                    }
                }
                else if (style == 3)
                {
                    int x = Rear + s * 96;
                    Box(x - 5, 92, 11, 5, Ink);
                    Box(x - 4, 93, 9, 1, Gold);
                    Box(x - 2, 65, 5, 27, Ink);
                    Box(x - 1, 65, 2, 27, 0x9e3842);
                    Box(x - 5, 67, 11, 3, Ink);
                    Box(x - 4, 68, 9, 1, Gold);
                    Oval(x, 65, 1, 1, Gold);
                    Lantern(x, 78, on, pulse, accent);
                }
                else if (style == 10)
                {
                    // Chasing lights mark both edges of the arena runway.
                    for (int i = 0; i < 6; i++)
                    {
                        int x = Rear - i * 2 + s * (51 + i * 5), y = 92 + i * 3;
                        double wave = 0.5 + 0.5 * Math.Cos(beat * Math.PI - i);
                        int color = ConcertColor == 0 ? Mix(s < 0 ? Aqua : Rose, White, wave)
                            : Mix(ConcertColor, White, wave * 0.38 + ConcertPulse * 0.27);
                        Box(x - 4, y, 9, 2, Ink);
                        Box(x - 3, y, 7, 1, Mix(Steel, color, on));
                        Glow(x, y, 6, color, on * wave * 0.48);
                    }
                }
            }
        }

        private void MoonGarden(double beat, double on, double pulse, int accent)
        {
            int gilt = Mix(0xa38468, accent, on);
            for (int s = -1; s <= 1; s += 2)
            {
                // A scalloped canopy with strings of pearls and hanging stars.
                for (int i = 6; i <= 95; i++)
                {
                    int x = Rear + s * i, y = 9 + Round(i * i * 0.0038);
                    int hem = 5 + Round(4 * Math.Abs(Math.Sin((i - 10) * Math.PI / 28)));
                    Box(x, y, 1, hem + 1, Ink);
                    Box(x, y + 2, 1, hem - 2, Mix(0x22264f, 0x364896, on));
                    Dot(x, y + 1, gilt);
                    Dot(x, y + hem, i % 3 == 0 ? Warm : 0x9674ab);
                    if (i % 9 == 0) Dot(x, y + 4, Mix(Edge, Ice, on));
                }
                for (int k = 0; k < 3; k++)
                {
                    int i = 24 + 28 * k, x = Rear + s * i;
                    int y = 18 + Round(i * i * 0.0038);
                    double shine = on * (0.6 + 0.4 * Math.Cos(k * 2 + beat * 1.7));
                    Box(x, y, 1, 8, gilt);
                    Glow(x, y + 8, 8, Gold, shine * 0.44);
                    Spark(x, y + 8, 2, Mix(gilt, White, shine));
                    Blossom(x + s * 14, y - 1 + 3 * k, k, on);
                }
            }

            // The off-centre cutout leaves a fine gold rim on the crescent.
            Glow(Rear, 15, 16, accent, on * (0.5 + 0.3 * pulse));
            Oval(Rear, 15, 13, 13, Ink);
            Oval(Rear, 15, 12, 12, gilt);
            Oval(Rear, 15, 11, 11, 0x1c2253);
            Oval(Rear - 1, 15, 9, 9, Mix(gilt, 0xfff4c7, 0.72 * on));
            Oval(Rear + 3, 13, 7, 7, 0x1c2253);
            Glow(Rear + 4, 13, 7, Gold, on * 0.52);
            Spark(Rear + 4, 13, 2, gilt);
        }

        private void Blossom(int x, int y, int n, double on)
        {
            int flower = Mix(0xa77da8, n % 2 == 0 ? 0xff98bc : 0xe8d1ff, on);
            for (int s = -1; s <= 1; s += 2)
            {
                Bar(x, y, x + s * 5, y + 2, 0x154451, 1);
                Bar(x, y, x + s * 5, y + 1, 0x54ba9b);
            }
            Oval(x, y, 3, 3, 0x803975);
            Box(x - 1, y - 3, 3, 6, flower);
            Box(x - 3, y - 1, 7, 2, flower);
            Box(x - 1, y - 1, 3, 2, Gold);
            Dot(x, y - 1, White);
        }

        private void PrismClub(double beat, double on, double pulse, int accent)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                for (int pass = 1; pass >= 0; pass--)
                for (int i = 0; i < 3; i++)
                {
                    int x = Rear + s * (8 + i * 9), y = 9 + 4 * i;
                    double wave = 0.5 + 0.5 * Math.Cos(beat * Math.PI - i * 1.3);
                    int c = pass > 0 ? Ink : Mix(0x7258bc, Mix(accent, Aqua, wave), on);
                    int elbow = x + s * 33;
                    Bar(x, y, elbow, y + 7, c, pass);
                    Bar(elbow, y + 7, elbow + s * 40, y + 47, c, pass);
                }
                Prism(Rear + s * 57, 23, 10, on, pulse, Aqua);
                Prism(Rear + s * 90, 45, 8, on, pulse, accent);
            }
            Prism(Rear, 17, 15, on, pulse, accent);
        }

        private void Prism(int x, int y, int r, double on, double pulse, int color)
        {
            int edge = Mix(Edge, Ice, on);
            int bright = Mix(0x594491, color, 0.45 + 0.55 * on);
            Glow(x, y, r + 6, color, on * (0.4 + pulse * 0.5));
            for (int j = -r; j <= r; j++)
            {
                int w = r - Math.Abs(j);
                Box(x - w - 1, y + j, w * 2 + 3, 1, Ink);
                Box(x - w, y + j, w * 2 + 1, 1, bright);
                if (w < 2) continue;
                Box(x - w + 2, y + j, 2 * w - 3, 1, Night);
                int inner = w - 5 + Round(pulse * 2);
                if (inner <= 0) continue;
                Box(x - inner, y + j, inner, 1, j <= 0 ? edge : bright);
                Box(x, y + j, inner, 1, j <= 0 ? bright : Mix(Night, bright, 0.56));
            }
        }

        private void Festival(double beat, double on, double pulse, int accent)
        {
            int red = Mix(0x832e40, accent, 0.4 + 0.6 * on);
            for (int s = -1; s <= 1; s += 2)
            {
                if (on > 0 && pulse > 0) Firework(s, beat, on);
                // Upturned lacquered eaves and brass-capped uprights.
                int post = Rear + s * 40;
                Box(post - 3, 13, 7, 67, Ink);
                Box(post - 2, 13, 4, 67, red);
                Box(post - 3, 30, 7, 2, Gold);
                Box(post - 3, 73, 7, 2, Gold);
                for (int i = 0; i <= 56; i++)
                {
                    int x = Rear + s * i, y = 11 - Round(7 * Math.Pow(i / 56.0, 4));
                    Box(x, y, 1, 8, Ink);
                    Box(x, y + 2, 1, 2, 0x52325a);
                    Dot(x, y + 4, Gold);
                    Box(x, y + 5, 1, 2, red);
                }
                Box(Rear + (s < 0 ? -46 : 0), 21, 47, 5, Ink);
                Box(Rear + (s < 0 ? -45 : 0), 22, 46, 2, red);
                for (int i = 0; i < 3; i++)
                {
                    int x = Rear + s * (29 + 23 * i), y = 31 + i * 6;
                    Bar(post, 19, x, y - 8, 0xac654a);
                    Lantern(x, y, on, pulse, accent);
                }
            }
            Oval(Rear, 18, 9, 9, Ink);
            Oval(Rear, 18, 8, 8, Gold);
            Oval(Rear, 18, 7, 7, 0x8f2945);
            Blossom(Rear, 18, 0, on);
        }

        private void Lantern(int x, int y, double on, double pulse, int color)
        {
            Glow(x, y, 13, 0xff973e, on * (0.44 + pulse * 0.4));
            int lit = Mix(0xc44a37, color, on);
            Oval(x, y, 6, 8, Ink);
            Oval(x, y, 5, 7, 0xb32c3b);
            Oval(x, y, 4, 6, lit);
            Oval(x, y, 3, 5, Mix(lit, 0xffd879, 0.28 + on * 0.72));
            for (int j = -4; j <= 4; j += 4) Box(x - 4, y + j, 9, 1, lit);
            Box(x - 3, y - 8, 7, 2, Ink);
            Box(x - 3, y + 7, 7, 2, Ink);
            Box(x - 2, y + 7, 5, 1, Gold);
            Box(x, y + 9, 1, 3, lit);
        }

        // On each beat one shell opens while the opposite shell falls away.
        // Draw a short trail along each spark's expanding, gravity-bent path.
        private static readonly int[] Shells = { 0xff74b7, Gold, Aqua, 0x99ff9c, 0xc180ff };

        private void Firework(int side, double beat, double on)
        {
            int offset = side < 0 ? 0 : 1;
            double age = (beat + offset) % 2;
            // During launch, aim at the following burst's coordinates.
            int n = Round(beat - age) + (age > 1.45 ? 4 : 2);
            int x = Rear + side * (78 + n * 7 % 13), y = 20 + n * 3 % 5;
            int color = Shells[n % Shells.Length];
            if (age > 1.45)
            {
                int rocketY = 75 - Round((age - 1.45) * (75 - y) / 0.55);
                for (int k = 0; k < 11; k++) Light(x, rocketY + k, Gold, (1 - k / 11.0) * on);
                Glow(x, rocketY, 4, Gold, 0.7 * on);
                Dot(x, rocketY, White);
                return;
            }
            Glow(x, y, 10, color, on * Math.Max(0, 0.87 - 2 * age));
            double radius = 3 + 17 * age * (2 - age);
            double fade = Math.Min(1, (1.45 - age) * 2.4) * on;
            for (int i = 0; i < 20; i++)
            {
                double a = i * Math.PI / 10 + n * 0.76;
                double dx = Math.Sin(a), dy = Math.Cos(a);
                for (int k = 0; k < 6; k++)
                {
                    double r = (radius - k * 0.8) * (i % 2 == 0 ? 1 : 0.63);
                    int u = x + Round(dx * r), v = y + Round(dy * r + 6 * age * age - k * age * 0.5);
                    if (k == 0 && i % 2 == 0) Glow(u, v, 3, color, 0.42 * fade);
                    Light(u, v, k == 0 ? Warm : color, fade * (1 - k / 6.0));
                }
            }
        }
    }
}
