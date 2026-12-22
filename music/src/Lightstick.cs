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

        // Keep the member's own rhythm running under the group cue. The
        // first and last counts ease both arms and the torso into position.
        internal struct BatonMark
        {
            public readonly double Beat, SoloBeat, Blend, Cue, Angle, Sweep;
            public readonly int X, Y;

            public static BatonMark At(Performance player)
            {
                var pose = player.Pose;
                double frame = .25 * pose.Frame;
                return new BatonMark(pose.Count + frame,
                    player.LightstickSolo ? Math.Floor(player.LightstickBeat) + frame : 0);
            }

            public BatonMark(double beat, double soloBeat)
            {
                Beat = beat;
                SoloBeat = soloBeat;
                Blend = Performance.Ease(Math.Min(soloBeat, 8 - soloBeat));
                // Two full sweeps, with a brief hold on the left for the
                // pickup and release. Match the trail to this same path.
                double phase = Math.Max(0, Math.Min(1, (soloBeat - 1) / 6));
                Cue = -Math.Cos(phase * 4 * Math.PI);

                double arc = -Math.Cos(beat * Math.PI);
                double reach = Math.Max(0, -Math.Sin(beat * Math.PI / 2));
                double x = -17 + 2 * arc - 3 * reach, y = -8 + 3 * arc + 7 * reach;
                double angle = -.21 + .47 * arc - .78 * reach;
                X = Round(x + (-9 + 12 * Cue - x) * Blend);
                Y = Round(y + (-19 + 4 * Cue * Cue - 6 * Cue - y) * Blend);
                Angle = angle + (1.17 * Cue - angle) * Blend;
                Sweep = (angle + .21) / .78 * (1 - Blend) + Cue * Blend;
            }
        }

        private void Conduct(Performance s, int x, int y, int cloth, int skin)
        {
            var mark = BatonMark.At(s);
            double cue = mark.Cue, blend = mark.Blend;
            int gx = x + (s.Dancing ? mark.X : -11);
            int gy = y + (s.Dancing ? mark.Y : 12);
            int ex = x - (s.Dancing ? 14 : 10), ey = y + (gy - y) / 2 + 4;
            ex += Round((x - 12 + cue - ex) * blend);
            ey += Round((y - 13 + 9 * Math.Max(0, -cue) - ey) * blend);
            s.Joints.Place(Joint.LeftWrist, ref gx, ref gy);
            s.Joints.Place(Joint.Elbow, ref ex, ref ey);
            double angle = s.Joints.Slope(s.Dancing ? mark.Angle : -1.05);
            int model = instrumentOwner.Model(PerformanceMode.Lightstick);
            int color = LightstickColor(instrumentOwner);
            int length = BatonLength(model);
            if (blend > 0 && s.Motion > .8) BatonTrail(x, y, mark, color, length);
            Arm(x - 4, y, ex, ey, gx, gy, cloth, skin);
            DrawBaton(s, model, color, length, gx, gy, angle, blend, skin);
            int trim = new InstrumentPaint(instrumentOwner, color).Trim(Ice);

            // The other arm invites a response. Keep the light in view
            // while this hand waves to the audience on Three Islands.
            double up = !s.Dancing ? 0 : .5 - .5 * Math.Cos(mark.Beat * Math.PI / 2);
            int palmX = x + Round(9 + 12 * up - 6 * up * up);
            int palmY = y + 12 - Round(28 * up);
            int elbow = x + 11 + Round(3 * up), bend = y + 6 - Round(13 * up);
            palmX += Round((x + 16 + 6 * cue - palmX) * blend);
            palmY += Round((y - 14 + 8 * cue * cue + 3 * cue - palmY) * blend);
            elbow += Round((x + 12 + 3 * cue - elbow) * blend);
            bend += Round((y - 6 + 4 * cue - bend) * blend);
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

        private static int BatonLength(int model)
        {
            return model == 1 || model == 2 ? 13 : 18;
        }

        private void DrawBaton(Performance s, int model, int color, int length, int gx, int gy,
            double angle, double blend, int skin)
        {
            var paint = new InstrumentPaint(instrumentOwner, color);
            int trim = paint.Trim(Ice), metal = paint.Inlay(Edge);
            double dx = Math.Sin(angle), dy = -Math.Cos(angle);
            int tx = gx + Round(length * dx), ty = gy + Round(length * dy);
            int pulse = s.Dancing && s.Pose.Frame == 0 ? 1 : 0;
            Glow(gx + Round(12 * dx), gy + Round(12 * dy), 8 + pulse + Round(2 * blend),
                color, s.Dancing ? .67 + .18 * pulse : .3);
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
            if (pulse != 0 && blend > .5) Spark(tx - 4, ty - 2, 2, White);
        }

        // Sample the last half-beat from the same path as the hand. This
        // makes the trail independent of frame rate and repaint frequency.
        private void BatonTrail(int x, int y, BatonMark current, int color, int length)
        {
            for (int i = 0; i < 17 && i < current.SoloBeat * 32; i++)
            {
                var mark = new BatonMark(current.Beat - i / 32.0, current.SoloBeat - i / 32.0);
                int u = x + mark.X + Round(length * Math.Sin(mark.Angle));
                int v = y + mark.Y - Round(length * Math.Cos(mark.Angle));
                double glow = (1 - i / 17.0) * current.Blend;
                Glow(u, v, 4, color, .48 * glow);
                Light(u, v, White, .7 * glow);
                if (i == 11 && current.Blend > .5) Spark(u - 1, v - 2, 1, Mix(color, White, .45));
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
