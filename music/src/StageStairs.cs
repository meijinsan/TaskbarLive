using System;
using System.Drawing;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The same marks guide the painter and the boots. Tread zero is
        // flush with the deck. The last tread meets the bottom of the frame.
        private const int Treads = 5, Run = 4, Drop = 4;
        private static Point Tread(int side, int index)
        {
            return new Point(Center + 5 + side * (86 + Run * Math.Min(index, Treads)),
                Deck + 4 + index * Drop);
        }

        private void DrawStairs(int edge, int strip)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int n = 0; n <= Treads; n++)
            {
                Point p = Tread(side, n);
                int r = 11 + n;
                Box(p.X - r - 1, p.Y - 1, 2 * r + 3, H - p.Y + 1, Ink);
                Box(p.X - r, p.Y, 2 * r + 1, 1, Mix(Steel, edge, 0.45));
                Box(p.X - r, p.Y + 1, 2 * r + 1, 1, Mix(Rim, strip, 0.25));
                Box(p.X - r, p.Y + 2, 2 * r + 1, 1, Night);
                for (int end = -1; end <= 1; end += 2)
                {
                    int x = p.X + end * (r - 1);
                    Box(x - 1, p.Y, 3, 1, edge);
                    Dot(x, p.Y + 1, strip);
                }
            }
        }

        private struct StairStep
        {
            public Point Left, Right;
            public double Swing, Sway;
            public int Floor, Crossing;
        }

        // The first pair is the standing pose. After crossing the deck
        // each successive boot lands exactly one riser lower.
        private static Point Footfall(int side, int index, int strides, int x, int y, int stance)
        {
            if (index >= strides) return Tread(side, index - strides);
            if (index < 0) return new Point(x - side * stance, y);
            Point top = Tread(side, 0);
            x += side * stance;
            return new Point(x + Round((top.X - x) * index / (double)strides),
                y + Round((top.Y - y) * index / (double)strides));
        }

        private void WalkStairs(Performance s, Idol star, double front, int x, int y, double scale, int lastX)
        {
            // One shared distance keeps the procession spaced. Allow room
            // to turn toward the apron even for the outermost member.
            const int turn = 14, perStep = 10, fade = 32;
            int side = s.ExitSide, landing = Tread(side, 0).X;
            int approach = side * (landing - x) + turn;
            int total = side * (landing - lastX) + turn + Treads * perStep + fade;
            double distance = (1 - front) * total;
            double beyond = distance - approach - Treads * perStep;
            if (beyond >= fade) return;

            int strides = Math.Max(1, Round(approach / (23 * scale)));
            int stance = Round((s.PlayingInstrument ? 9 : 5) * scale);
            double beat = distance < approach ? strides * distance / approach :
                strides + (distance - approach) / perStep;
            int index = (int)beat;
            double t = beat - index;
            Point from = Footfall(side, index - 1, strides, x, y, stance);
            Point plant = Footfall(side, index, strides, x, y, stance);
            Point to = Footfall(side, index + 1, strides, x, y, stance);

            // Keep one foot planted while its partner swings over the stair.
            // The entire pose is a function of distance so it can reverse
            // mid-stride when a paused song resumes.
            x = Round((plant.X + from.X + (to.X - from.X) * t) / 2);
            y = Round((plant.Y + from.Y + (to.Y - from.Y) * t) / 2);
            double arc = Math.Sin(Math.PI * t);
            double reach = Performance.Ease(t);
            var fixedBoot = new Point(Round((plant.X - x) / scale), Round((plant.Y - y) / scale));
            var movingBoot = new Point(Round((from.X + (to.X - from.X) * reach - x) / scale),
                Round((from.Y + (to.Y - from.Y) * reach - y) / scale - 6 * arc));
            int leg = index % 2 == 0 ? -side : side;
            var step = new StairStep {
                Left = leg < 0 ? movingBoot : fixedBoot,
                Right = leg > 0 ? movingBoot : fixedBoot,
                Floor = fixedBoot.Y, Swing = -leg * arc,
                Sway = leg * (2 * t - 1) * Performance.Ease(distance / 10)
            };
            CapturePerformer(s, star, distance / scale, step);
            double dim = Performance.Ease(beyond / fade);
            ProjectCel(x, y, scale, opacity: 1 - dim);
        }
    }
}
