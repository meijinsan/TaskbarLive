using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Offset horns and a pearl pickguard. The neck meets the cutaway
        // on the left, with the bridge three pixels right of the centre.
        private static readonly string[] GuitarBody = {
            ".####..........####....",
            ".#ahh##.......#hhhh#...",
            "..#aahh#######hhaaaa#..",
            "...#ahhwwhhhhhaaaaaab#.",
            "...#aawwwwwwwwaaaaaab#.",
            "....#aw#ww#wwwawwaaab#.",
            "....#aw#ww#wwwawwaaab#.",
            "....#aw#ww#wwwawwaaab#.",
            "....#aw#ww#wwwawwaabb#.",
            "...#ahwwwwwaagaaaabb#..",
            "..#ahwaaaaagaaaabbbb#..",
            ".#aabb######aabbbbb#...",
            ".####.......##bbb##....",
            "..............###......"
        };

        // The bass has one long horn, dark pickups and four in-line tuners.
        private static readonly string[] BassBody = {
            "#####....................",
            "#ahhh####......######....",
            ".##aahhhh######hhhaaa#...",
            "...##aaahhhhaaahaaaaaa#..",
            "....#abbbaabbbbaaaaaaab#.",
            "....#ab##bb##bbbaaaaaab#.",
            "....#ab##bb##bbbaaaaaab#.",
            "....#ab##bb##bbbaaaaabb#.",
            "....#abbbaabbbbggaaabb#..",
            "....#aahaaaaaaagaabbb#...",
            "...#aaab###aaaaabbbb#....",
            "...#####...###bbbbb#.....",
            "..............#####......"
        };

        // Neck height follows the stance. Fretting patterns span sixteen strokes.
        // The fretting hand changes chords just before the pick comes down.
        private static readonly int[] GuitarFrets = { 18, 18, 22, 22, 16, 16, 20, 23, 19, 19, 23, 23, 17, 20, 22, 17 };
        private static readonly int[] SoloFrets = { 18, 16, 14, 16, 13, 11, 13, 11, 10, 12, 10, 13, 15, 13, 16, 18 };
        private static readonly int[] BassFrets = { 21, 24, 23, 21, 26, 26, 23, 20, 21, 24, 23, 21, 26, 24, 22, 19 };
        private static readonly int[] PickStroke = { 2, 5, -1, -5 };
        private static readonly int[] BassPluck = { 0, 1, -2, -3 };

        private void Guitar(Performance show, int shoulder, int top, int hip, int waist, int cloth, int skin,
            int angle, GuitarMove move)
        {
            bool play = show.Dancing;
            bool bass = show.Part == PerformanceMode.Bass;
            bool acoustic = show.Part == PerformanceMode.Acoustic, banjo = show.Part == PerformanceMode.Banjo;
            int frame = bass ? show.Pose.Frame : show.Stroke.Frame, count = bass ? show.Pose.Count : show.Stroke.Count;
            int chord = frame == 3 ? (count + 1) % 16 : count;
            int side = NeckSide;
            double slope = play ? angle * .01 + .1 * Round(4 * (1 - show.InstrumentMix)) : .55 - .47 * show.Bow;
            slope *= bass ? .47 : acoustic ? .57 : banjo ? .92 : 1;
            double pitch = Math.Atan(slope);
            pitch = show.Joints.Slope(pitch + (Math.PI / 2 - pitch) * move.Raise);
            double orbit = 2 * Math.PI * (move.Spin + move.Flip);
            double depth = Math.Cos(orbit), sweep = Math.Sin(orbit);
            int reach = move.Flip > 0 ? 19 : 9;
            int x = hip + side * Round(reach * sweep - (7 + show.Bow * 4) * depth);
            int y = waist + 2 + Round(show.Bow * 4 - (move.Flip > 0 ? 7 : 2) * (1 - depth));
            x += Round((shoulder + side * 12 - x) * move.Raise);
            y += Round((Deck - (bass ? 26 : 35) - y) * move.Raise);
            var axe = new GuitarPlane(x, y, pitch, side * depth);
            int color = (cloth >> 16) > ((cloth >> 8) & 255) ? 0x18e7f0 : 0xff406c;
            if (bass) color = Mix(0xff8b24, 0xffeb66, play ? show.Sound.Bass : .5);
            if (acoustic) color = 0xf2a143;
            if (banjo) color = 0xbc552e;
            var paint = new InstrumentPaint(instrumentOwner, color);
            color = bass && play && paint.Tinted ? Mix(paint.Body, White, .25 * show.Sound.Bass) : paint.Body;
            int shade = Mix(skin, 0x80204b, .4);
            int nut = bass ? 40 : banjo ? 37 : 32;
            int[] frets = bass ? BassFrets : show.Soloing ? SoloFrets : GuitarFrets;
            int fret = play ? frets[chord] : (bass ? 22 : 18);
            fret = show.Joints.Value(Joint.Fret, fret + Round((15 - fret) * move.Raise));
            int stroke = play ? (bass ? BassPluck[frame] : PickStroke[frame]) : 0;
            if (banjo) stroke = (count % 2 == 0 ? -1 : 1) * stroke / 2;
            stroke = show.Joints.Value(Joint.Stroke, stroke);

            // Only the strap follows the instrument around the back on a throw.
            int hand = move.Away ? -side : side;
            int buttonX = axe.X(-6, 0), buttonY = axe.Y(-6, 0);
            Bar(shoulder + 3 * hand, top, buttonX, buttonY, Ink, 1);
            Bar(shoulder + 3 * hand, top, buttonX, buttonY, paint.Trim(color));
            bool released = move.Flip > .07 && move.Flip < .93;
            int gripX = axe.X(fret, 1), gripY = axe.Y(fret, 1);
            if (!released)
            {
                int elbowX = (shoulder + 5 * hand + gripX) / 2 + hand * Round(5 * move.Raise);
                int elbowY = (top + gripY) / 2 + Round(8 - 6 * move.Raise);
                Arm(shoulder + 4 * hand, top, elbowX, elbowY, gripX, gripY, cloth, skin);
            }
            DrawGuitar(axe, nut, color, bass, acoustic, banjo, paint);
            if (released)
            {
                if (!move.Behind) ReachForGuitar(shoulder, top, cloth, skin, move);
                return;
            }
            // Curl the fingertips across the strings, even at a vertical hold.
            Bar(axe.X(fret - 1, 2), axe.Y(fret - 1, 2), axe.X(fret + 1, 2), axe.Y(fret + 1, 2), Ink, 1);
            for (int k = -1; k <= 1; k++)
                Bar(axe.X(fret + k, 0), axe.Y(fret + k, 0), axe.X(fret + k, 2), axe.Y(fret + k, 2), k == 0 ? shade : skin);
            Box(axe.X(fret, -2) - 1, axe.Y(fret, -2) - 1, 2, 2, skin);

            int pick = (banjo ? 1 : 4) + stroke / 2;
            int pickX = axe.X(pick, stroke), pickY = axe.Y(pick, stroke);
            int ex = shoulder - hand * 11 + Round(hand * 11 * move.Raise);
            int ey = top + 6 + stroke / 2;
            if (Waving)
            {
                WaveArm(shoulder, top, ex, ey, pickX, pickY, cloth, skin, -hand);
                return;
            }
            Arm(shoulder - 4 * hand, top, ex, ey, pickX, pickY, cloth, skin);
            Box(pickX - 1, pickY, 3, 2, skin);
            if (bass)
            {
                int finger = hand * (play && count % 2 == 1 ? 1 : -1);
                Box(pickX + finger, pickY + 1, 1, 3, skin);
                Dot(pickX - finger, pickY + 2, shade);
            }
            else if (banjo)
            {
                int finger = play ? count % 3 - 1 : 0;
                Box(pickX + finger, pickY + 1, 1, 2, shade);
                Dot(pickX - hand, pickY + 2, Steel);
            }
            else Dot(pickX + hand, pickY + 1, Gold);
            if (play && show.Motion > .8 && frame == 0 && (!show.Soloing || count % 2 == 0))
                Spark(axe.X(-6, 5), axe.Y(-6, 5), 1, Ice);
            if (play && show.InstrumentMix < 1)
            {
                int u = axe.X(nut, 0), v = axe.Y(nut, 0);
                Glow(u, v, 13, color, .75 * (1 - show.InstrumentMix));
                Spark(u + side * 4, v - 7, 2, Gold);
            }
        }

        private void ReachForGuitar(int x, int y, int cloth, int skin, GuitarMove move)
        {
            double sweep = Math.Sin(2 * Math.PI * move.Flip) * NeckSide;
            for (int side = -1; side <= 1; side += 2)
            {
                double reach = side * sweep;
                Arm(x + 4 * side, y, x + 11 * side, y + 4 - Round(4 * reach),
                    x + side * Round(17 + 3 * reach), y - Round(4 + 6 * reach), cloth, skin);
            }
        }

        // A rigid local frame keeps both hands on the same model through a
        // lift, a turn edge-on and a catch. Positive u runs toward the nut.
        private struct GuitarPlane
        {
            public readonly int X0, Y0;
            public readonly double Cos, Sin, Width;
            public GuitarPlane(int x, int y, double pitch, double width)
            {
                X0 = x; Y0 = y;
                Cos = Math.Cos(pitch); Sin = Math.Sin(pitch);
                Width = (width < 0 ? -1 : 1) * Math.Max(.12, Math.Abs(width));
            }
            public int X(int u, int v) { return X0 + Round(Width * (u * Cos + v * Sin)); }
            public int Y(int u, int v) { return Y0 + Round(v * Cos - u * Sin); }
        }

        private int[] guitarInk;

        private void DrawGuitar(GuitarPlane a, int nut, int color, bool bass, bool acoustic, bool banjo, InstrumentPaint paint)
        {
            // Draw the flat artwork once into a reusable strip, then sample
            // backward so steep rotations cannot punch holes in the strings.
            const int pivot = 54, middle = 17;
            if (guitarInk == null) guitarInk = new int[W * (2 * middle + 1)];
            Array.Clear(guitarInk, 0, guitarInk.Length);
            var stage = pixels;
            try
            {
                pixels = guitarInk;
                if (acoustic || banjo) FolkStrings(pivot, middle, nut, banjo, paint);
                else ElectricGuitar(pivot, middle, nut, color, bass, paint);
            }
            finally { pixels = stage; }
            int tip = nut + (bass ? 12 : 7);
            int first = a.X(-17, -middle), last = a.X(tip, middle);
            int lo = Math.Min(first, last), hi = Math.Max(first, last);
            int bottom = a.Y(-17, middle);
            for (int y = a.Y(tip, -middle); y <= bottom; y++)
            for (int x = lo; x <= hi; x++)
            {
                double dx = (x - a.X0) / a.Width, dy = y - a.Y0;
                int u = Round(dx * a.Cos - dy * a.Sin), v = Round(dx * a.Sin + dy * a.Cos);
                if (u < -17 || u > tip || Math.Abs(v) > middle) continue;
                int ink = guitarInk[(middle + v) * W + pivot - u];
                if (ink != 0) Dot(x, y, ink);
            }
        }

        private void ElectricGuitar(int x, int y, int nut, int color, bool bass, InstrumentPaint paint)
        {
            int dark = bass && !paint.Tinted ? 0x63324b : Mix(color, Ink, 0.46);
            int shine = paint.Trim(Mix(color, White, 0.66));
            int model = instrumentOwner.Model(bass ? PerformanceMode.Bass : PerformanceMode.Guitar);
            string[] body = model == 0 ? (bass ? BassBody : GuitarBody) :
                ElectricBodies[(bass ? 4 : 0) + model - 1];
            int center = model == 0 ? 6 : body.Length / 2;
            for (int rowIndex = 0; rowIndex < body.Length; rowIndex++)
            {
                int v = rowIndex - center;
                string row = body[rowIndex];
                for (int col = 0; col < row.Length; col++)
                {
                    char p = row[col];
                    if (p == '.') continue;
                    int u = col - 11;
                    int c = p == '#' ? Ink : p == 'a' ? color : p == 'b' ? dark :
                        p == 'h' ? shine : p == 'g' ? paint.Trim(Gold) : p == 'i' ? paint.Inlay(Ice) : White;
                    // Racing stripes or a gold lozenge on the lower bout.
                    // Work in body coordinates so the decoration rotates too.
                    if (p == 'a' || p == 'b')
                    {
                        if (paint.Neon && (col + v == 17 || col + v == 19))
                            c = col + v == 17 ? Aqua : paint.Inlay(White);
                        if (paint.Gilded)
                        {
                            int radius = Math.Abs(col - 18) + Math.Abs(v);
                            if (radius <= 2) c = radius == 0 ? White : radius == 1 ? paint.Inlay(Gold) : Gold;
                        }
                    }
                    Dot(x + u, y + v, c);
                }
            }
            int badge = model == 4 && !bass ? 1 : model == 3 && bass ? 3 : 7;
            FinishDetail(x + badge, y, paint);
            int tip = nut + (bass ? 12 : 7);
            for (int i = -3; i <= tip; i++)
            {
                int u = x - i, v = y;
                if (i > nut)
                {
                    int r = i == tip || i == nut + 1 ? 1 : 2;
                    Box(u, v - r - 1, 1, r * 2 + 3, Ink);
                    Box(u, v - r, 1, r * 2 + 1, color);
                    Dot(u, v - r, shine);
                    if (bass && (i - nut) % 3 == 2)
                    {
                        Box(u, v - 5, 1, 3, Ink);
                        Box(u, v - 5, 2, 1, White);
                    }
                    else if (!bass && (i - nut) % 2 == 0)
                    {
                        Box(u - 1, v - 4, 2, 2, Ink);
                        Box(u - 1, v + 3, 2, 2, Ink);
                        Dot(u, v - 4, White);
                        Dot(u, v + 4, Gold);
                    }
                }
                else
                {
                    if (i >= 5) Box(u, v - 2, 1, 5, Ink);
                    if (i >= 5 && i % 3 == 0) Dot(u, v, paint.Inlay(Edge));
                    Dot(u, v - 1, i >= 5 ? paint.Trim(Gold) : Steel);
                    Dot(u, v + 1, i == nut ? Gold : White);
                    if (i == -3) Box(u, v - 2, 1, 5, Ink);
                }
            }
        }

        // The guitar has an hourglass waist, a round sound hole, binding
        // and a rosewood bridge. The banjo uses a stretched skin on a pot
        // with a ring of hooks and a short fifth string tuned on the neck.
        private static readonly int[] AcousticBouts = {
            2, 4, 5, 6, 6, 6, 6, 5, 4, 4, 4, 5, 6, 7, 8, 8, 8, 8, 8, 8, 7, 6, 5, 3
        };

        private void FolkStrings(int x, int y, int nut, bool banjo, InstrumentPaint paint)
        {
            int rim = paint.Trim(banjo ? 0xd7d9e8 : 0xffdd98);
            int dark = Mix(paint.Body, Ink, 0.52);
            var part = banjo ? PerformanceMode.Banjo : PerformanceMode.Acoustic;
            int model = instrumentOwner.Model(part);
            if (model != 0)
            {
                if (banjo) BanjoPot(x, y, model, paint, rim, dark);
                else AcousticBody(x, y, model, paint, rim, dark);
            }
            else if (banjo)
            {
                Oval(x, y, 11, 11, Ink);
                Oval(x, y, 10, 10, paint.Body);
                Oval(x, y, 8, 8, dark);
                Oval(x, y, 7, 7, rim);
                Oval(x, y, 6, 6, Mix(0xfff1d3, paint.Body, 0.19));
                for (int n = 0; n < 12; n++)
                {
                    double a = n * Math.PI / 6;
                    Dot(x + Round(Math.Cos(a) * 9), y + Round(Math.Sin(a) * 9), rim);
                }
            }
            else
            {
                for (int k = 0; k < AcousticBouts.Length; k++)
                {
                    int u = x + k - 12, v = y, h = AcousticBouts[k];
                    Box(u, v - h - 1, 1, 2 * h + 4, Ink);
                    Box(u, v - h, 1, 2 * h + 2, dark);
                    Box(u, v - h, 1, 2 * h, paint.Body);
                    Dot(u, v - h, rim);
                    Dot(u, v + h - 1, paint.Inlay(rim));
                }
                int hole = y;
                Oval(x - 3, hole, 4, 4, rim);
                Oval(x - 3, hole, 3, 3, dark);
                Oval(x - 3, hole, 2, 2, Ink);
                Box(x - 2, hole + 3, 3, 2, dark);
            }
            FinishDetail(x + 7, y + (banjo ? -1 : 2), paint);
            for (int i = -4; i <= nut + 6; i++)
            {
                int u = x - i, v = y;
                if (i > nut)
                {
                    Box(u, v - 3, 1, 7, Ink);
                    Box(u, v - 2, 1, 5, paint.Body);
                    if ((i - nut) % 2 == 0)
                    {
                        Box(u, v - 4, 1, 2, White);
                        Box(u, v + 3, 1, 2, rim);
                    }
                    continue;
                }
                if (i >= 7)
                {
                    Box(u, v - 2, 1, 5, Ink);
                    Box(u, v - 1, 1, 3, dark);
                    if (banjo && i == nut - 6)
                    {
                        Box(u, v - 5, 1, 4, Ink);
                        Box(u - 1, v - 5, 3, 2, rim);
                    }
                    if ((i - nut) % 5 == 0) Dot(u, v, White);
                }
                Dot(u, v - 1, i > 6 ? rim : 0x744238);
                Dot(u, v + 1, i > 6 ? paint.Inlay(Warm) : 0xa46740);
                if (i == -4)
                {
                    Box(u, v - 3, 2, 7, Ink);
                    Box(u, v - 2, 1, 5, rim);
                }
            }
        }
    }
}
