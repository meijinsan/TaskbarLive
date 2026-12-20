using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void Panel(int x, int y, int w, int h, int edge, int face)
        {
            Box(x, y, w, h, Ink);
            Box(x + 1, y + 1, w - 2, h - 2, edge);
            Box(x + 2, y + 2, w - 4, h - 4, face);
        }

        // Low skyline and a station crossing. Leave the sky transparent
        // between the cables, the signal and the pool of streetlamp light.
        private void StreetCorner(double beat, double on, double pulse)
        {
            for (int i = 0; i < 14; i++)
            {
                int x = Rear - 98 + 14 * i, y = 40 + i * 17 % 27;
                int color = i % 2 == 0 ? 0x2d2b59 : 0x343768;
                Box(x, y, 15, 87 - y, color);
                Box(x + 3, y - 4, 7, 4, color);
                Box(x, y, 15, 1, 0x706897);
                for (int j = 0; j < 27; j++)
                {
                    int v = y + 3 + 5 * (j / 3);
                    if (v >= 82) break;
                    int lamp = (i * 11 + j * 3) % 7;
                    Box(x + 2 + j % 3 * 4, v, 2, 2, lamp > 2 ? Night : lamp == 0 ? 0xde907d : 0x668ed5);
                }
            }
            // An amber lamp on one side and an overhead traffic light on the other.
            for (int i = 0; i <= 180; i++)
            {
                int y = 12 + i / 15 + i * (180 - i) / 650;
                Dot(Rear - 90 + i, y, Ink);
                Dot(Rear - 90 + i, y + 4 + i / 42, Steel);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                int x = Rear + s * 90;
                Box(x - 2, 9, 5, 84, Ink);
                Box(x - 1, 11, 2, 80, Edge);
                Box(x - 3, 68, 7, 25, Rim);
                Box(x - 7, 14, 15, 3, Ink);
                Box(x - 5, 12, 2, 3, Edge);
                Box(x + 3, 12, 2, 3, Edge);
            }
            int post = Rear - 90;
            Bar(post, 37, post + 13, 24, Ink, 1);
            Bar(post, 36, post + 13, 23, Edge);
            Box(post + 12, 22, 22, 5, Ink);
            Box(post + 14, 23, 18, 1, Steel);
            Box(post + 14, 26, 18, 2, Warm);
            int lampColor = ConcertColor == 0 ? Gold : ConcertColor;
            Glow(post + 23, 27, 20, lampColor, 0.42 + on * 0.24 + ConcertPulse * 0.19);
            Beam(Center, post + 23, 28, lampColor, 0.13 + on * 0.23 + ConcertPulse * 0.12);
            int signal = Rear + 45;
            Box(signal, 31, 46, 4, Ink);
            Box(signal, 32, 44, 1, Steel);
            Panel(signal, 28, 29, 11, Edge, Night);
            for (int i = 0; i < 3; i++)
            {
                int x = signal + 6 + i * 8;
                bool active = i == (on > 0 ? 0 : 2);
                int lamp = i == 0 ? 0x43ffc1 : i == 1 ? Gold : Rose;
                Oval(x, 33, 2, 2, Mix(Rim, lamp, active ? 1 : 0.21));
                if (active) Glow(x, 33, 9, lamp, 0.53 + 0.25 * pulse);
            }
            // A vending machine with two rows of cans and an illuminated slot.
            Panel(Rear + 62, 49, 25, 41, 0xff8076, 0xb73b56);
            Box(Rear + 65, 53, 19, 15, Ice);
            for (int j = 0; j < 10; j++)
            {
                int x = Rear + 66 + j % 5 * 4, y = 54 + j / 5 * 7;
                Box(x, y, 2, 4, j % 3 == 0 ? Rose : j % 2 == 0 ? 0x276cd7 : 0xe49a45);
                Dot(x, y + 5, Ink);
            }
            Box(Rear + 77, 71, 6, 3, Night);
            Dot(Rear + 78, 72, Aqua);
            Box(Rear + 67, 82, 15, 5, Rim);
            Box(Rear + 68, 83, 13, 2, Ink);
            Glow(Rear + 73, 58, 18, Aqua, on * 0.26);
            Glow(Center, 71, 32, 0xff9973, on * (0.34 + 0.1 * Math.Cos(beat)));
        }

        // Keep the same steps, deck and apron at every stop. Only
        // the first two venues trade the stage lights for pavement or a rug.
        private void LocalFloor(double on)
        {
            if (Venue == 5)
            {
                Oval(Center, Deck - 1, 61, 7, 0x4b2336);
                Oval(Center, Deck - 1, 59, 6, 0xe89659);
                Oval(Center, Deck - 1, 54, 5, 0x992f4a);
                Oval(Center, Deck - 1, 47, 4, 0xcf5661);
                for (int i = -5; i <= 5; i++) Dot(Center + i * 8, Deck + 3, Warm);
                return;
            }
            for (int i = -4; i <= 4; i++)
            {
                int x = Rear + i * 18;
                for (int j = 0; j < 8; j++)
                    Box(x - 6 + i * j / 3 - j / 2, 95 + j, 12 + j / 3, 1, Mix(0x71738e, Ice, on * 0.44));
            }
            // Portable amplifier and a velvet-lined open case, with a few coins.
            int amp = Rear - 87;
            Box(amp + 8, 75, 9, 4, Ink);
            Box(amp + 9, 76, 7, 1, Edge);
            Panel(amp, 78, 25, 20, Edge, Rim);
            for (int i = 0; i < 5; i++) Box(amp + 4 + 4 * i, 81, 2, 1, Gold);
            for (int j = 0; j < 6; j++)
                for (int i = 0; i < 9; i++) Dot(amp + 4 + i * 2 + j % 2, 84 + j * 2, Steel);
            int lid = Center + 51;
            Panel(lid, 93, 40, 10, 0x985773, 0x672c52);
            Panel(lid - 4, 101, 43, 6, Edge, 0xb43d62);
            for (int i = 0; i < 5; i++) Box(lid + 5 + 6 * i, 103 + i % 2, 3, 1, Gold);
        }

        private void CoffeeShop(double beat, double on)
        {
            int light = Mix(0xc27a5b, Warm, on);
            int patrons = Round(Math.Min(1, on * 4) * 2);
            for (int s = -1; s <= 1; s += 2)
            {
                int x = Rear + s * 62;
                Panel(x - 28, 31, 57, 61, 0x8d5342, 0x482841);
                for (int j = 0; j < 38; j++)
                    Box(x - 24, 35 + j, 49, 1, Mix(0x9e4954, light, 1 - j / 49.0));
                for (int i = -1; i <= 1; i++) Box(x + i * 13 - 1, 35, 3, 38, 0x59363d);
                Box(x - 24, 51, 49, 3, 0x59363d);
                Box(x - 27, 73, 55, 2, 0xdb8b59);
                for (int i = -2; i <= 2; i++)
                {
                    int u = x + 11 * i;
                    Bar(u, 35, u, 41 + Math.Abs(i) * 2, Rim);
                    Oval(u, 42 + Math.Abs(i) * 2, 2, 2, Warm);
                    Glow(u, 42 + Math.Abs(i) * 2, 9, ConcertColor == 0 ? Gold : ConcertColor,
                        on * (0.6 + ConcertPulse * 0.23));
                }
                // Silhouettes at the counter and a potted plant.
                for (int i = 0; i < patrons; i++)
                {
                    int u = x + s * (17 - 13 * i);
                    Oval(u, 63 + 2 * i, 4, 4, 0x43243a);
                    Oval(u, 73, 6, 7, 0x43243a);
                    Bar(u, 72, u - s * 6, 68, 0x43243a, 1);
                }
                Box(x - 10, 74, 20, 3, 0x372334);
                Box(x - 2, 74, 4, 18, 0x372334);
                int pot = x + s * 29;
                for (int i = -2; i <= 2; i++)
                {
                    int v = 62 + i * i * 4;
                    Bar(pot, 83, pot + i * 4, v, 0x176054, 1);
                    Oval(pot + i * 4, v, 3, 5, i % 2 == 0 ? 0x4aab77 : 0x398d74);
                }
                Panel(pot - 6, 81, 13, 12, 0xe99d67, 0xad5944);
                Box(pot - 7, 81, 15, 3, 0xf4b875);
            }
            // Striped awning. Match each scallop to a single strip of fabric.
            for (int i = -93; i <= 93; i++)
            {
                int x = Rear + i, n = (i + 93) % 11 - 5;
                int baseY = 33 - n * n / 6;
                bool cream = ((i + 93) / 11) % 2 == 0;
                Box(x, 14, 1, baseY - 12, Ink);
                Box(x, 16, 1, 11, cream ? 0xffdea3 : 0x258e81);
                Box(x, 27, 1, baseY - 26, cream ? 0xd99866 : 0x156157);
            }
            Oval(Rear, 22, 19, 19, 0x45273b);
            Oval(Rear, 22, 17, 17, 0xeaa565);
            Oval(Rear, 22, 16, 16, 0x164448);
            Oval(Rear + 7, 24, 4, 4, Warm);
            Oval(Rear + 7, 24, 2, 2, 0x164448);
            Oval(Rear - 1, 23, 7, 7, Warm);
            Box(Rear - 9, 15, 17, 5, 0x164448);
            Box(Rear - 10, 30, 19, 1, light);
            for (int i = -1; i <= 1; i++)
                for (int j = 0; j < 6; j++)
                    Dot(Rear + i * 4 + Round(Math.Sin(beat * 1.5 + j * 0.9)), 13 + j, light);
            Glow(Center, 69, 36, 0xffb369, 0.18 + on * 0.2);
        }

        private void MallStage(double beat, double on, int accent)
        {
            int rim = Mix(0x7b94b2, Ice, on);
            int shoppers = Round(Math.Min(1, on * 4) * 8);
            // A barrel-vaulted glass skylight with openings between the ribs.
            for (int i = -102; i <= 102; i++)
            {
                int x = Rear + i, y = 7 + i * i / 354;
                Box(x, y, 1, 2, rim);
                Box(x, y + 14, 1, 4, Steel);
                Box(x, y + 15, 1, 1, rim);
                if (i % 17 == 0) Bar(x, y, x - i / 14, y + 15 - Math.Abs(i) / 26, rim);
                for (int j = 2; j <= 13; j++) Light(x, y + j, accent, 0.08 + on * 0.19 + ConcertPulse * 0.16);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    int x = Rear + s * (26 + i * 10), y = 57 + i % 3;
                    if (i >= 8 - shoppers)
                    {
                        Oval(x, y, 3, 4, Steel);
                        Oval(x, y + 10, 5, 7, i % 2 == 0 ? Steel : Rim);
                    }
                    Box(x - 5, 62, 10, 2, rim);
                    for (int j = 0; j < 10; j++)
                        for (int k = 0; k < 9; k++) Light(x - 5 + j, 64 + k, accent, 0.29);
                    Box(x, 64, 1, 9, Edge);
                    Box(x - 5, 73, 10, 6, Steel);
                    Box(x - 5, 74, 10, 2, rim);
                }
                int post = Rear + s * 81;
                Panel(post - 4, 39, 10, 53, rim, Steel);
                int banner = Rear + s * 39;
                int fabric = s < 0 ? Rose : 0x00c5ad;
                for (int i = -9; i <= 9; i++)
                    Box(banner + i, 22, 1, 23 + Math.Abs(i) / 2, fabric);
                Box(banner - 10, 22, 21, 2, Ink);
                Oval(banner - 3, 31, 3, 3, White);
                Oval(banner + 3, 31, 3, 3, White);
                for (int i = 0; i <= 5; i++) Box(banner - 5 + i, 33 + i, 11 - 2 * i, 1, White);
                for (int i = 0; i < 3; i++)
                {
                    int x = post + (i - 1) * 10 + Round(2 * Math.Sin(beat + i)), y = 25 + (i - 1) * (i - 1) * 10;
                    int c = i == 0 ? accent : i == 1 ? 0xff7dab : Gold;
                    Bar(post, 56, x, y + 6, Edge);
                    Oval(x, y, 6, 8, Ink);
                    Oval(x, y, 5, 7, c);
                    Box(x - 2, y - 4, 2, 3, White);
                    Box(x - 1, y + 8, 3, 2, c);
                }
                Beam(Rear, banner, 42, fabric, on * 0.26);
            }
            Glitter(beat, accent, on);
        }

        private void LiveHouse(double on, double pulse, int accent)
        {
            // Brickwork, a low gantry and a neon lightning bolt. The cone
            // highlights and edge lights kick with the drum pulse.
            int hot = Mix(0x9d366b, accent, on);
            for (int s = -1; s <= 1; s += 2)
            {
                int color = s < 0 ? Aqua : accent;
                int neon = Mix(0x624577, color, on);
                for (int j = 0; j < 13; j++)
                for (int i = 0; i < 6; i++)
                {
                    int u = 16 + i * 12 + j % 2 * 6;
                    if (u < 37 && j < 10 && j > 2) continue;
                    Box(Rear + s * u - 5, 22 + j * 5, 11, 4, (i * 7 + j) % 3 == 0 ? 0x503058 : 0x382347);
                }
                for (int i = 0; i < 7; i++)
                {
                    int u = Rear + s * (11 + 12 * i);
                    Bar(u, 14, u + s * 6, 21, Edge);
                    Bar(u + s * 6, 21, u + s * 12, 14, Steel);
                }
                for (int j = 0; j < 2; j++)
                {
                    int y = 13 + 9 * j;
                    Bar(Rear, y, Rear + s * 94, y, Ink, 1);
                    Bar(Rear, y, Rear + s * 94, y, Steel);
                }
                int x = Rear + s * 76;
                Box(x - 1, 22, 3, 17, Edge);
                Panel(x - 14, 34, 29, 57, neon, Night);
                for (int i = 0; i < 2; i++)
                {
                    int y = 49 + i * 26;
                    Oval(x, y, 12, 12, Ink);
                    Oval(x, y, 11, 11, Steel);
                    Oval(x, y, 10, 10, Rim);
                    int radius = 7 + Round(pulse * 2);
                    Oval(x, y, radius, radius, neon);
                    Oval(x, y, radius - 1, radius - 1, Night);
                    Oval(x, y, 3, 3, Steel);
                    Box(x - 2, y - 2, 3, 1, Edge);
                    Glow(x, y, 15, color, on * pulse * 0.42);
                }
                for (int i = 0; i < 3; i++)
                {
                    int u = Rear + s * (33 + i * 7), y = 38 + i * 6;
                    Bar(u, y, u + s * 9, y - 9, Ink, 2);
                    Bar(u, y, u + s * 9, y - 9, neon, 1);
                    Bar(u, y, u + s * 9, y - 9, Mix(neon, White, on * 0.7));
                    Glow(u, y, 12, color, on * 0.45);
                }
            }
            Oval(Rear, 24, 20, 20, Ink);
            Oval(Rear, 24, 18, 18, hot);
            Oval(Rear, 24, 16, 16, Night);
            Glow(Rear, 24, 27, accent, on * (0.34 + pulse * 0.36));
            for (int i = 0; i < 15; i++)
            {
                Box(Rear + 2 - i * 3 / 4, 11 + i, 7 + i / 3, 1, Mix(hot, White, on * 0.85));
                Box(Rear + 7 - i, 22 + i, 3 + (14 - i) / 2, 1, Mix(hot, White, on * 0.85));
            }
        }

        private void OpenAir(double beat, double on, double pulse, int accent)
        {
            // Sunset stripes over a distant ridge, framed by flagpoles.
            for (int j = -30; j <= 30; j++)
            {
                if (j > 2 && j % 5 < 2) continue;
                int r = Round(Math.Sqrt(900 - j * j));
                int color = Mix(0xffdf87, 0xfb4979, (j + 30) / 60.0);
                Box(Rear - r, 46 + j, 2 * r + 1, 1, Mix(0x834764, color, on));
            }
            Glow(Rear, 46, 43, 0xff8b53, on * 0.44);
            for (int s = -1; s <= 1; s += 2)
            {
                int post = Rear + s * 76;
                int flag = s < 0 ? 0x00c5b4 : accent;
                for (int i = 0; i <= 86; i++)
                {
                    int y = 65 - i / 7 - Round(6 * Math.Cos(0.13 * i + s));
                    Box(Rear + s * i, y, 1, 84 - y, 0x593770);
                    Box(Rear + s * i, y + 1, 1, 2, 0xa45680);
                    int u = 70 - Round(3 * Math.Cos(0.21 * i)) - i / 15;
                    Box(Rear + s * i, u, 1, 85 - u, 0x31365b);
                }
                if (on > 0 && pulse > 0) Firework(s, beat, on);
                for (int i = 0; i < 9; i++)
                {
                    int y = 20 + i * 8;
                    Bar(post - 4, y, post + 4, y + 8, Steel);
                    Bar(post + 4, y, post - 4, y + 8, Edge);
                    if (i % 2 == 0) Box(post - 4, y, 9, 1, Edge);
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    int x = post + 5 * i;
                    Box(x - 1, 18, 3, 74, Ink);
                    Box(x, 18, 1, 74, Mix(Edge, White, on));
                }
                Box(post - 1, 5, 3, 15, Rim);
                for (int i = 0; i < 23; i++)
                {
                    int y = 6 + Round(2 * Math.Sin(beat + i * 0.24));
                    Box(post + i * s, y, 1, 12 - i / 2, flag);
                    Dot(post + i * s, y, Warm);
                }
                // The sag in the line keeps each pennant hanging vertically.
                for (int i = 0; i <= 76; i++)
                {
                    int x = Rear + s * i, y = 7 + i * (115 - i) / 220;
                    Dot(x, y, Edge);
                    int h = 9 - 2 * Math.Abs(i % 11 - 5);
                    if (h > 0) Box(x, y + 1, 1, h, i / 11 % 2 == 0 ? flag : Warm);
                }
                for (int i = 0; i < 4; i++)
                {
                    int y = 36 + i * 9;
                    Panel(post - 5, y - 4, 11, 8, Steel, Rim);
                    Box(post - 3, y - 2, 7, 3, Mix(Edge, Warm, on));
                    Glow(post, y, 12, flag, on * (0.48 + 0.18 * Math.Sin(beat * Math.PI + i)));
                }
            }
        }

        private void ConcertHall(double beat, double on, int accent)
        {
            int gilt = Mix(0xb2754e, accent, on);
            for (int s = -1; s <= 1; s += 2)
            {
                // Paired balconies, with two rows of velvet seats.
                for (int j = 0; j < 2; j++)
                for (int i = 0; i < 54; i++)
                {
                    int x = Rear + s * (30 + i), y = 53 + j * 23 - i * i / 280;
                    Box(x, y - 3, 1, 11, 0x55213c);
                    if (i % 7 == 3)
                    {
                        Oval(x, y - 6, 3, 4, 0x8e3156);
                        Box(x - 1, y - 9, 3, 1, 0xdc6065);
                    }
                    Dot(x, y, gilt);
                    Box(x, y + 6, 1, 2, gilt);
                    if (i % 9 == 3) Box(x, y + 2, 1, 3, Warm);
                }
                // The top swag gets deeper and the side folds gather
                // against a gold rope at waist height.
                for (int i = 0; i < 98; i++)
                {
                    int x = Rear + s * i;
                    int y = 10 + Round(15 * Math.Sin(i * Math.PI / 106)) + i / 12;
                    int shade = Mix(0x681539, 0xed3c56, 0.5 + 0.42 * Math.Cos(i * 0.48));
                    if (i >= 57)
                    {
                        int bottom = Math.Min(92, 10 + (i - 56) * 2);
                        Box(x, 11, 1, bottom - 10, shade);
                        Dot(x, bottom - 1, gilt);
                        int fold = 58 + (95 - i) / 2;
                        if (i >= 70) Box(x, fold, 1, 92 - fold, shade);
                    }
                    Box(x, 5, 1, y - 2, Ink);
                    Box(x, 6, 1, y - 7, shade);
                    Box(x, y, 1, 2, gilt);
                    if (i % 5 == 2) Box(x, y + 2, 1, 2, 0xca7948);
                }
                int tassel = Rear + s * 84;
                Bar(tassel, 58, tassel + s * 12, 55, gilt, 1);
                Box(tassel - 1, 58, 2, 12, gilt);
                Oval(tassel, 71, 2, 4, gilt);
                for (int i = 0; i < 4; i++)
                {
                    int x = Rear + s * (4 + i * 5), y = 26 - i * 2;
                    Bar(Rear, 18, x, y, gilt);
                    Box(x, y - 3, 1, 9, gilt);
                    Oval(x, y - 4, 1, 2, Warm);
                    Glow(x, y - 4, 10, Gold, on * 0.62);
                    Dot(x, y + 6, Ice);
                }
            }
            Bar(Rear, 5, Rear, 32, gilt, 1);
            Prism(Rear, 29, 8, on, 0.5 + 0.5 * Math.Sin(beat), accent);
        }

        private void Arena(double beat, double on, double pulse, int accent)
        {
            Halo(on, accent, beat, pulse);
            int lights = Crowd.Lightsticks(Fans);
            for (int s = -1; s <= 1; s += 2)
            {
                int color = ConcertColor == 0 ? (s < 0 ? Aqua : Rose)
                    : Mix(ConcertColor, White, 0.28 * ConcertPulse);
                // Raked LED boards show two mirrored scrolling waveforms.
                for (int i = 0; i < 54; i++)
                {
                    int x = Rear + s * (48 + i);
                    int y = 16 + i / 5;
                    int h = 49 - i / 4;
                    Box(x, y, 1, h, Ink);
                    Box(x, y + 2, 1, h - 4, Mix(0x322559, color, on * 0.15));
                    Dot(x, y + 1, Mix(Steel, color, on));
                    Dot(x, y + h - 2, Mix(Steel, accent, on));
                    if (i < 3 || i > 50 || i % 3 == 0) continue;
                    int mid = y + h / 2;
                    double wave = Math.Sin(0.18 * i - beat * 1.7) + 0.36 * Math.Cos(0.38 * i + beat);
                    int height = 1 + Round(Math.Abs(wave) * 11 * on);
                    for (int j = -height; j <= height; j += 2)
                    {
                        int c = Mix(color, accent, Math.Abs(j) / 13.0);
                        Dot(x, mid + j, Mix(Steel, c, on));
                    }
                    Dot(x, mid, Mix(Edge, White, on));
                }
                // Three sweeping tiers of distant penlights.
                for (int tier = 0; tier < 3; tier++)
                for (int i = 0; i < 65; i++)
                {
                    int x = Rear + s * (37 + i), y = 71 + tier * 8 - i * i / 340;
                    Box(x, y - 5, 1, 8, Night);
                    if (i % 2 == 0 && on > 0 && (tier * 17 + i * 7) % Progress.Attendance[5] < lights)
                    {
                        int c = ConcertColor == 0 ? Shells[(tier * 7 + i * 3) % Shells.Length] : color;
                        double wave = 0.5 + 0.5 * Math.Cos(i * 0.14 - beat * 3 + tier);
                        double gain = ConcertColor == 0 ? 0.36 + wave * 0.64 : 0.46 + wave * 0.24 + ConcertPulse * 0.30;
                        Box(x, y - 3 - Round(2 * wave), 1, 3, Mix(Steel, c, on * gain));
                    }
                    Dot(x, y + 1, Mix(Steel, color, on));
                }
                for (int i = 0; i < 3; i++)
                {
                    int x = Rear + s * (5 + i * 6);
                    int y = 15 + i * 4;
                    Bar(x, y, x + 32 * s, y - 9, Ink, 2);
                    Bar(x, y, x + 32 * s, y - 9, Mix(Edge, color, on), 1);
                    Dot(x + 32 * s, y - 9, White);
                }
            }
            Prism(Rear, 16, 14, on, pulse, accent);
        }
    }
}
