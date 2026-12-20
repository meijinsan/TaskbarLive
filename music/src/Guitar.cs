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
        // The left hand changes chords just before the pick comes down.
        private static readonly int[] GuitarFrets = { 18, 18, 22, 22, 16, 16, 20, 23, 19, 19, 23, 23, 17, 20, 22, 17 };
        private static readonly int[] SoloFrets = { 18, 16, 14, 16, 13, 11, 13, 11, 10, 12, 10, 13, 15, 13, 16, 18 };
        private static readonly int[] BassFrets = { 21, 24, 23, 21, 26, 26, 23, 20, 21, 24, 23, 21, 26, 24, 22, 19 };
        private static readonly int[] PickStroke = { 2, 5, -1, -5 };
        private static readonly int[] BassPluck = { 0, 1, -2, -3 };

        private void Guitar(Performance show, int shoulder, int top, int hip, int waist, int cloth, int skin, int angle)
        {
            bool play = show.Dancing;
            bool bass = show.Part == PerformanceMode.Bass;
            bool acoustic = show.Part == PerformanceMode.Acoustic, banjo = show.Part == PerformanceMode.Banjo;
            var pose = show.Pose;
            var pick = show.Stroke;
            int frame = bass ? pose.Frame : pick.Frame, count = bass ? pose.Count : pick.Count;
            int chord = frame == 3 ? (count + 1) % 16 : count;
            double bow = show.Bow;
            int x = hip + 7 + Round(bow * 4), y = waist + 2 + Round(bow * 4);
            double slope = 0.55 - 0.47 * bow;
            if (play) slope = angle * 0.01 + 0.1 * Round(4 * (1 - show.InstrumentMix));
            if (bass) slope *= 0.47;
            if (acoustic) slope *= 0.57;
            if (banjo) slope *= 0.92;
            slope = show.Joints.Slope(slope);
            int nut = Round((bass ? 40 : banjo ? 37 : 32) / Math.Sqrt(1 + slope * slope));
            int color = (cloth >> 16) > ((cloth >> 8) & 255) ? 0x18e7f0 : 0xff406c;
            if (bass) color = Mix(0xff8b24, 0xffeb66, play ? show.Sound.Bass : 0.5);
            if (acoustic) color = 0xf2a143;
            if (banjo) color = 0xbc552e;
            var paint = new InstrumentPaint(instrumentOwner, color);
            color = bass && play && paint.Tinted ? Mix(paint.Body, White, 0.25 * show.Sound.Bass) : paint.Body;
            int shade = Mix(skin, 0x80204b, 0.4);

            // The strap runs from the far shoulder to the strap button.
            Bar(shoulder - 3, top, x + 6, y, Ink, 1);
            Bar(shoulder - 3, top, x + 6, y, paint.Trim(color));
            int[] frets = bass ? BassFrets : show.Soloing ? SoloFrets : GuitarFrets;
            int fret = play ? frets[chord] : (bass ? 22 : 18);
            fret = Math.Min(show.Joints.Value(Joint.Fret, fret), nut - 3);
            int gripX = x - fret, gripY = y - Round(fret * slope);
            int elbowX = (shoulder - 5 + gripX) / 2;
            int elbowY = (top + gripY) / 2 + 8;
            Arm(shoulder - 4, top, elbowX, elbowY, gripX, gripY + 2, cloth, skin);
            if (acoustic || banjo) FolkStrings(x, y, nut, slope, banjo, paint);
            else ElectricGuitar(x, y, nut, slope, color, bass, paint);

            // Fingertips curl over the strings, thumb just above the neck.
            Box(gripX - 2, gripY + 1, 5, 3, Ink);
            Box(gripX - 1, gripY + 1, 3, 2, shade);
            for (int k = -1; k <= 1; k++)
                Box(gripX + k, gripY + Round(k * slope), 1, 3, k == 0 ? shade : skin);
            Box(gripX - 1, gripY - 3, 2, 2, skin);

            // Strike, follow through, release, cock the wrist. Bass players
            // keep the palm close to the pickups and alternate fingers.
            int stroke = play ? (bass ? BassPluck[frame] : PickStroke[frame]) : 0;
            if (banjo) stroke = (count % 2 == 0 ? -1 : 1) * stroke / 2;
            stroke = show.Joints.Value(Joint.Stroke, stroke);
            int pickX = x - (banjo ? 1 : 4) - stroke / 2, pickY = y - Round((x - pickX) * slope) + stroke;
            if (!PlayingArm(shoulder, top, x + 5, y - 9 + stroke / 2, pickX, pickY, cloth, skin)) return;
            Box(pickX - 1, pickY, 3, 2, skin);
            if (bass)
            {
                // Alternate fingertips over the pickups.
                int finger = play && count % 2 == 1 ? 1 : -1;
                Box(pickX + finger, pickY + 1, 1, 3, skin);
                Dot(pickX - finger, pickY + 2, shade);
            }
            else if (banjo)
            {
                int finger = play ? count % 3 - 1 : 0;
                Box(pickX - 1 + finger, pickY + 1, 1, 2, shade);
                Dot(pickX + finger, pickY + 2, Steel);
            }
            else Dot(pickX - 1, pickY + 1, Gold);
            if (play && show.Motion > 0.8 && frame == 0 && (!show.Soloing || count % 2 == 0))
                Spark(x + 6, y + 5, 1, Ice);
            if (play && show.InstrumentMix < 1)
            {
                int u = x - nut, v = y - Round(nut * slope);
                Glow(u, v, 13, color, 0.75 * (1 - show.InstrumentMix));
                Spark(u - 4, v - 7, 2, Gold);
            }
        }

        // Draw in the instrument's coordinates to keep the strings lined
        // up with the bridge at every angle, even at a one-pixel scale.
        private void ElectricGuitar(int x, int y, int nut, double slope, int color, bool bass, InstrumentPaint paint)
        {
            int dark = bass && !paint.Tinted ? 0x63324b : Mix(color, Ink, 0.46);
            int shine = paint.Trim(Mix(color, White, 0.66));
            int model = instrumentOwner.Model(bass ? PerformanceMode.Bass : PerformanceMode.Guitar);
            string[] body = model == 0 ? (bass ? BassBody : GuitarBody) :
                ElectricBodies[(bass ? 4 : 0) + model - 1];
            double shear = slope / (1 + slope * slope);
            int center = model == 0 ? 6 : body.Length / 2;
            for (int rowIndex = 0; rowIndex < body.Length; rowIndex++)
            {
                int v = rowIndex - center;
                string row = body[rowIndex];
                int origin = Round(v * shear) + 11;
                for (int col = 0; col < row.Length; col++)
                {
                    char p = row[col];
                    if (p == '.') continue;
                    int u = col - origin;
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
                    Dot(x + u, y + v + Round(slope * u), c);
                }
            }
            int badge = model == 4 && !bass ? 1 : model == 3 && bass ? 3 : 7;
            FinishDetail(x + badge, y + Round(slope * badge), paint);
            int tip = nut + (bass ? 12 : 7);
            for (int i = -3; i <= tip; i++)
            {
                int u = x - i, v = y - Round(i * slope);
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

        private void FolkStrings(int x, int y, int nut, double slope, bool banjo, InstrumentPaint paint)
        {
            int rim = paint.Trim(banjo ? 0xd7d9e8 : 0xffdd98);
            int dark = Mix(paint.Body, Ink, 0.52);
            var part = banjo ? PerformanceMode.Banjo : PerformanceMode.Acoustic;
            int model = instrumentOwner.Model(part);
            if (model != 0)
            {
                if (banjo) BanjoPot(x, y, model, paint, rim, dark);
                else AcousticBody(x, y, slope, model, paint, rim, dark);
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
                    int u = x + k - 12, v = y + Round((k - 12) * slope), h = AcousticBouts[k];
                    Box(u, v - h - 1, 1, 2 * h + 4, Ink);
                    Box(u, v - h, 1, 2 * h + 2, dark);
                    Box(u, v - h, 1, 2 * h, paint.Body);
                    Dot(u, v - h, rim);
                    Dot(u, v + h - 1, paint.Inlay(rim));
                }
                int hole = y - Round(3 * slope);
                Oval(x - 3, hole, 4, 4, rim);
                Oval(x - 3, hole, 3, 3, dark);
                Oval(x - 3, hole, 2, 2, Ink);
                Box(x - 2, hole + 3, 3, 2, dark);
            }
            FinishDetail(x + 7, y + Round(7 * slope) + (banjo ? -1 : 2), paint);
            for (int i = -4; i <= nut + 6; i++)
            {
                int u = x - i, v = y - Round(i * slope);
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
