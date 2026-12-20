using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The finish changes the handle. Keep the light the same exact hue
        // as the audience, including when the player chooses a dark color.
        internal const int DefaultLightstick = 0x16ffb7;

        internal static int LightstickColor(Idol member)
        {
            return member.InstrumentColor < 0 ? DefaultLightstick : Idol.Fabrics[member.InstrumentColor];
        }

        // Shared with the fans. Alternate left and right, hold the light
        // upright at the crest of the wave, then bring it back down.
        private static double ConductorSweep(double beat)
        {
            if (beat < 5) return -Math.Cos(beat * Math.PI);
            if (beat < 6) return 1 - Performance.Ease((beat - 5) * 2);
            return -Performance.Ease(beat - 6);
        }

        private static double BatonBeat(Performance player)
        {
            var pose = player.Pose;
            return (player.LightstickSolo ? Math.Floor(player.LightstickBeat) : pose.Count) + .25 * pose.Frame;
        }

        internal static double LightstickSweep(Performance player)
        {
            if (!player.Dancing) return 0;
            double beat = BatonBeat(player);
            return player.LightstickSolo ? ConductorSweep(beat) :
                (new BatonMark(beat, false).Angle + .21) / .78;
        }

        private struct BatonMark
        {
            public readonly int X, Y;
            public readonly double Angle;

            public BatonMark(double beat, bool solo)
            {
                if (solo)
                {
                    double arc = ConductorSweep(beat);
                    double settle = Performance.Ease((beat - 6.55) / 1.45);
                    X = -16 + Round(4 * arc);
                    Y = -19 + Round(5 * Math.Max(0, -arc) + 4 * settle);
                    Angle = .89 * arc + .21 * settle;
                }
                else
                {
                    // Two brisk downbeats, then a slower reach to the rail.
                    double arc = -Math.Cos(beat * Math.PI);
                    double reach = Math.Max(0, -Math.Sin(beat * Math.PI / 2));
                    X = -17 + Round(2 * arc - 3 * reach);
                    Y = -8 + Round(3 * arc + 7 * reach);
                    Angle = -.21 + .47 * arc - .78 * reach;
                }
            }
        }

        private void Conduct(Performance s, int x, int y, int cloth, int skin)
        {
            bool solo = s.LightstickSolo;
            var pose = s.Pose;
            double beat = BatonBeat(s);
            var mark = new BatonMark(beat, solo);
            int gx = x + (s.Dancing ? mark.X : -11);
            int gy = y + (s.Dancing ? mark.Y : 12);
            int ex = x - (s.Dancing ? 14 : 10), ey = y + (gy - y) / 2 + 4;
            s.Joints.Place(Joint.LeftWrist, ref gx, ref gy);
            s.Joints.Place(Joint.Elbow, ref ex, ref ey);
            double angle = s.Joints.Slope(s.Dancing ? mark.Angle : -1.05);
            int model = instrumentOwner.Model(PerformanceMode.Lightstick);
            int color = LightstickColor(instrumentOwner);
            var paint = new InstrumentPaint(instrumentOwner, color);
            int trim = paint.Trim(Ice), metal = paint.Inlay(Edge);
            int length = model == 1 || model == 2 ? 13 : 18;
            double dx = Math.Sin(angle), dy = -Math.Cos(angle);
            int tx = gx + Round(length * dx), ty = gy + Round(length * dy);
            if (solo && s.Motion > .8) BatonTrail(x, y, beat, color, length);
            int pulse = s.Dancing && pose.Frame == 0 ? 1 : 0;
            Glow(gx + Round(12 * dx), gy + Round(12 * dy), 8 + pulse + (solo ? 2 : 0),
                color, s.Dancing ? .67 + .18 * pulse : .3);
            Arm(x - 4, y, ex, ey, gx, gy, cloth, skin);
            int a = gx + Round(6 * dx), b = gy + Round(6 * dy);
            int u = gx - Round(5 * dx), v = gy - Round(5 * dy);
            Bar(u, v, a, b, Ink, 2);
            Bar(u, v, a, b, metal, 1);
            Bar(u, v, a, b, trim);
            if (model == 1 || model == 2)
                BatonLamp(tx, ty, dx, dy, model, color, trim);
            else if (model == 3)
            {
                // Tapered blade with a crossguard and three bright vents.
                Bar(a, b, tx, ty, Ink, 3);
                Bar(a, b, tx, ty, color, 2);
                Bar(tx, ty, tx + Round(3 * dx), ty + Round(3 * dy), Ink, 1);
                Bar(a, b, tx + Round(3 * dx), ty + Round(3 * dy), Mix(color, White, .76));
                for (int i = 0; i < 3; i++)
                    Dot(a + Round(dx * (3 + i * 3) + 2 * dy), b + Round(dy * (3 + i * 3) - 2 * dx), trim);
                Bar(a - Round(5 * dy), b + Round(5 * dx), a + Round(5 * dy), b - Round(5 * dx), Ink, 1);
                Bar(a - Round(5 * dy), b + Round(5 * dx), a + Round(5 * dy), b - Round(5 * dx), trim);
            }
            else
            {
                int spread = model == 4 ? 3 : 0;
                for (int i = -spread; i <= spread; i += 6)
                {
                    int hx = tx + Round(i * dy), hy = ty - Round(i * dx);
                    Bar(a, b, hx, hy, Ink, 2);
                    Bar(a, b, hx, hy, color, 1);
                    Bar(a, b, hx, hy, Mix(color, White, .68));
                    Dot(hx, hy, White);
                }
            }
            Oval(a, b, 2, 2, trim);
            Box(a - 1, b - 1, 3, 3, metal);
            Dot(a, b, White);
            FinishDetail(u, v, paint);
            Box(gx - 2, gy - 1, 5, 3, skin);
            Box(gx - 2, gy - 2, 2, 2, skin);
            if (pulse != 0 && solo) Spark(tx - 4, ty - 2, 2, White);

            // The other arm invites a response. Keep the light in view
            // while this hand waves to the audience on Three Islands.
            double up = !s.Dancing ? 0 : solo ? .8 - .2 * ConductorSweep(beat) :
                .5 - .5 * Math.Cos(beat * Math.PI / 2);
            int palmX = x + Round(9 + 12 * up - 6 * up * up);
            int palmY = y + 12 - Round(28 * up);
            int elbow = x + 11 + Round(3 * up), bend = y + 6 - Round(13 * up);
            s.Joints.Place(Joint.MicElbow, ref elbow, ref bend);
            s.Joints.Place(Joint.RightWrist, ref palmX, ref palmY);
            if (!PlayingArm(x, y, elbow, bend, palmX, palmY, cloth, skin)) return;
            int tip = palmY + (palmY < y ? -3 : 2);
            Bar(palmX, palmY, palmX + 2, tip, Ink, 2);
            Bar(palmX, palmY, palmX + 2, tip, skin, 1);
            Dot(palmX + 3, tip, Mix(skin, White, .5));
            if (palmY < y)
            {
                Bar(palmX - 1, palmY, palmX - 2, palmY - 3, Ink, 1);
                Bar(palmX - 1, palmY, palmX - 2, palmY - 3, skin);
                Box(palmX - 2, palmY + 2, 4, 1, trim);
            }
        }

        // Sample the last half-beat from the same path as the hand. This
        // makes the trail independent of frame rate and repaint frequency.
        private void BatonTrail(int x, int y, double beat, int color, int length)
        {
            for (int i = 0; i < 17 && i < beat * 32; i++)
            {
                var mark = new BatonMark(beat - i / 32.0, true);
                int u = x + mark.X + Round(length * Math.Sin(mark.Angle));
                int v = y + mark.Y - Round(length * Math.Cos(mark.Angle));
                double glow = 1 - i / 17.0;
                Glow(u, v, 4, color, .48 * glow);
                Light(u, v, White, .7 * glow);
                if (i == 11) Spark(u - 1, v - 2, 1, Mix(color, White, .45));
            }
        }

        // Cross-sections of the two molded light housings, measured from
        // their centers. The lamp rotates as one piece with the handle.
        private static readonly int[] BatonHeart = { 0, 4, 5, 6, 6, 6, 5, 4, 3, 2, 1, 0, -1 };
        private static readonly int[] BatonStar = { 0, 0, 1, 1, 2, 7, 6, 5, 4, 3, 4, 4, 4, 5 };

        private void BatonLamp(int x, int y, double dx, double dy, int model, int color, int trim)
        {
            bool heart = model == 1;
            int[] widths = heart ? BatonHeart : BatonStar;
            for (int v = -9; v <= 9; v++)
            for (int u = -9; u <= 9; u++)
            {
                int row = (heart ? 6 : 7) - Round(dx * u + dy * v), side = Round(dx * v - dy * u);
                if (row < 1 || row >= widths.Length) continue;
                int col = Math.Abs(side);
                int gap = heart ? 3 - row : 2 * row - 22;
                int nearest = Math.Min(widths[row] - col, col - gap);
                if (nearest < 0) continue;
                int ink = nearest == 0 ? Ink : nearest == 1 || row == 5 && !heart ? trim : color;
                if (row == 4 && side <= -2 && side >= -4 && heart) ink = White;
                Dot(x + u, y + v, ink);
            }
            if (!heart) Spark(x, y, 1, Mix(color, White, .62));
        }
    }
}
