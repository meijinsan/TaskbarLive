using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void JazzClub(Performance show, Idol idol)
        {
            JazzRoom(show);
            JazzGrand(show);
            bool duo = Band != null && Band.Count >= 2;
            SessionActor(show, duo ? Band.Members[1] : idol, SessionPart.Pianist);
            SessionActor(show, duo ? Band.Members[0] : idol, SessionPart.Crooner);
            JazzTables(show);
        }

        private const int PianoBlack = 0x0b0a19, PianoBrass = 0xe6a059;

        private void JazzGrand(Performance show)
        {
            // The tail, front corner and far cheek stand at different depths.
            PianoLeg(-56, 70, 99);
            PianoLeg(43, 70, 94);
            PianoLeg(5, 80, 106);
            PianoBench();

            // Pedal lyre below the keyboard, with a pair of braces and three pedals.
            for (int side = -1; side <= 1; side += 2)
            {
                int x = Center + 27 + side * 3;
                Bar(x + side * 9, 76, x, 95, PianoBlack, 1);
                Box(x - 1, 76, 3, 22, PianoBlack);
                Box(x, 80, 1, 15, 0x675267);
                Box(x - 1, 93, 3, 1, PianoBrass);
            }
            Box(Center + 22, 95, 11, 5, PianoBlack);
            for (int i = 0; i < 3; i++)
            {
                int u = Center + 24 + i * 4;
                Bar(u, 99, u + 4, 101, PianoBlack, 1);
                Bar(u, 99, u + 4, 101, PianoBrass);
                Box(u + 3, 101, 2, 1, 0xffedaa);
            }

            // A closed, pear-shaped soundbox. Light from the pendants catches
            // the curved rim and the bend in the polished lacquer.
            for (int i = -71; i <= 45; i++)
            {
                int u = Center + i;
                double tail = (i + 46.0) / 25;
                double arc = Math.Sqrt(Math.Max(0, 1 - tail * tail));
                int back = i < -46 ? 65 - Round(3 * arc) : 62 + (i + 46) / 48;
                int edge = i < -46 ? 65 + Round(3 * arc) :
                    i < 4 ? 68 - Round(2 * Math.Pow(Math.Sin(Math.PI * (i + 46) / 50), 2)) :
                    68 - (i - 4) / 8;
                int gloss = i == -68 || i == -65 || i == -16 || i == 0
                    ? 0x71586b : i < -60 || (i > -20 && i < -11) ? 0x362b43 : 0x171423;
                Box(u, edge, 1, 15, PianoBlack);
                Box(u, edge + 3, 1, 8, gloss);
                Dot(u, edge + 11, 0x473349);
                Dot(u, edge + 1, i < -57 || i > -14 ? PianoBrass : 0xa95e43);
                if (edge <= back) continue;
                Box(u, back, 1, edge - back, 0x272136);
                Dot(u, back, 0xc18368);
                if (edge - back > 2) Dot(u, edge - 1, 0x61516b);
                for (int y = back + 1; y < edge - 1; y++)
                {
                    int reflection = (i + 82 + y) % 36;
                    if (reflection <= 6) Dot(u, y, reflection < 2 ? 0x58425a : 0x372b42);
                }
            }
            // A gold lyre badge sits on the exposed side of the grand.
            for (int i = -1; i <= 1; i += 2)
            {
                Bar(Center - 7 + i * 3, 71, Center - 7 + i, 74, PianoBrass);
                Dot(Center - 7 + i * 2, 70, 0xffde94);
            }
            Box(Center - 7, 70, 1, 6, PianoBrass);
            Box(Center - 9, 75, 5, 1, PianoBrass);
            PianoKeys();
            Glow(Center - 46, 57, 30, 0xffac65, show.StagePosition * .10);
        }

        private void PianoLeg(int offset, int top, int floor)
        {
            int u = Center + offset;
            Oval(u, floor, 6, 1, 0x270e1c);
            for (int y = top; y < floor - 2; y++)
            {
                int radius = y < top + 6 ? 4 : y < top + 11 ? 3 : 2;
                Box(u - radius, y, radius * 2 + 1, 1, PianoBlack);
                Dot(u - radius + 1, y, 0x685569);
            }
            Box(u - 3, top + 6, 7, 1, 0x905d3f);
            Box(u - 2, floor - 5, 5, 2, PianoBrass);
            Box(u - 2, floor - 3, 5, 3, PianoBlack);
            Box(u - 1, floor - 2, 3, 2, 0xb87a3d);
            Dot(u - 1, floor - 2, 0xffebaa);
        }

        private void PianoBench()
        {
            for (int i = 0; i < 2; i++)
            {
                int u = Center + 45 + 18 * i;
                Box(u, 86 - i * 2, 4, 18, PianoBlack);
                Box(u + 1, 90 - i * 2, 1, 11, 0x5a4358);
                Box(u, 101 - i * 2, 4, 1, PianoBrass);
            }
            for (int i = 0; i < 27; i++)
            {
                int u = Center + 41 + i, v = 83 - i / 7;
                Box(u, v, 1, 8, PianoBlack);
                if (i == 0 || i == 26) continue;
                Box(u, v + 1, 1, 4, 0x902141);
                Dot(u, v + 1, 0xfa7c76);
            }
        }

        // The keys run away from the viewer to the right. The black keys,
        // key slip, music desk and the pianist's hands share this projection.
        private static int KeyLine(int along) { return 75 - along / 6; }

        private void PianoKeys()
        {
            for (int i = -2; i < 44; i++)
            {
                int x = Center + 6 + i, y = KeyLine(i);
                Box(x - 2, y - 6, 1, 16, PianoBlack);
                Dot(x - 2, y - 6, PianoBrass);
                Box(x + 4, y, 1, 10, PianoBlack);
            }
            // Rasterize by depth so adjacent keys share the same edge at
            // native resolution, including the shallow angle of the key bed.
            for (int d = 0; d < 8; d++)
            for (int i = 0; i < 42; i++)
            {
                int x = Center + 5 + i + Math.Min(4, d), y = KeyLine(i) + d;
                int key = i / 3 % 7;
                bool black = key != 2 && key != 6 && i % 3 != 0;
                int color = d == 7 ? PianoBrass : d == 6 ? PianoBlack :
                    d == 5 ? (i % 3 == 0 ? 0x503342 : 0xc69883) :
                    d < 3 && black ? (d == 0 ? 0x403853 : PianoBlack) :
                    d >= 3 && i % 3 == 0 ? 0xb9948b : 0xfff3da;
                Dot(x, y, color);
                if (i > 0 && i % 6 == 0 && d < 4) Dot(x, y + 1, color);
            }
            for (int i = 0; i < 20; i++)
            {
                int u = Center + 5 + i, v = KeyLine(i + 5) - 6;
                int top = v - 11 + (i == 9 || i == 10 ? 1 : 0);
                Box(u, top - 1, 1, v - top + 3, PianoBlack);
                if (i == 0 || i == 19) continue;
                Box(u, top, 1, v - top, i == 9 || i == 10 ? 0xd2996c : 0xffdfa5);
                if (i % 10 > 1 && i % 10 < 8)
                    for (int k = 0; k < 3; k++) Dot(u, top + 2 + 3 * k, 0x9d6450);
            }
        }

        private void JazzHand(Performance show, int side, int x, int chest, int shoulder, int waist,
            double sit, int cloth, int skin)
        {
            // The far sleeve disappears behind the lapel. Keep the near
            // elbow under the shoulder and both wrists just over the keys.
            double phase = show.SceneBeat * Math.PI + side * .8;
            int key = 17 + side * 5 + Round(Math.Cos(phase * .5) * 3 * show.Motion);
            int u = Center + 9 + key;
            int v = KeyLine(key) + side * 2 - Round((1 + Math.Sin(phase * 2)) * show.Motion);
            int hand = x + side * 7;
            hand += Round((u - hand) * sit);
            int y = waist + Round((v - waist) * sit);
            int rest = chest + side * 8;
            int elbow = rest + Round(((chest + side * 4 + hand) / 2 + 3 - rest) * sit);
            int bend = shoulder + 8 + Round((side - 1) * sit);
            if (!PlayingArm(chest, shoulder, elbow, bend, hand, y, cloth, skin, side) || sit < .95) return;
            Box(hand - 2, y, 3, 2, skin);
            Dot(hand - 3, y + 2, skin);
            Dot(hand - 1, y + 2, skin);
        }

        private void JazzMicrophone(int chest, int shoulder, int hx, int hy, int cloth, int skin, double raised)
        {
            int u = hx - 11, v = hy + 5 + Round((1 - raised) * 9);
            Arm(chest - 4, shoulder, chest - 11, shoulder + 8, u, v + 8, cloth, skin);
            // A chrome ribbed grille, hinged yoke and short hand grip.
            Box(u - 1, v + 3, 3, 12, Ink);
            Box(u, v + 4, 1, 10, Edge);
            Box(u - 4, v - 4, 9, 9, Ink);
            Box(u - 3, v - 5, 7, 11, Ink);
            Box(u - 3, v - 3, 7, 7, 0xd6e4fa);
            Box(u - 2, v - 4, 5, 9, White);
            for (int i = -2; i <= 2; i += 2)
            {
                Box(u - 3, v + i, 3, 1, Steel);
                Box(u + 1, v + i, 3, 1, Steel);
            }
            Box(u - 1, v + 7, 4, 3, skin);
            Dot(u, v + 11, Gold);
        }
    }
}
