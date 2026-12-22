using System;

namespace Visualizer
{
    // Half-beat accents in shoulder space. Angles run clockwise from vertical.
    // Mirror a whole accent, including the weight transfer, to change lead arms.
    internal struct WotaPose
    {
        internal struct Hand
        {
            public double X, Y, Angle;

            public Hand(double x, double y, double degrees)
            {
                X = x; Y = y; Angle = degrees * Math.PI / 180;
            }

            public static Hand Between(Hand a, Hand b, double t)
            {
                a.X += (b.X - a.X) * t;
                a.Y += (b.Y - a.Y) * t;
                a.Angle += (b.Angle - a.Angle) * t;
                return a;
            }
        }

        public Hand Left, Right;
        public double Shift, Dip;

        private WotaPose(int shift, int dip, int lx, int ly, int la, int rx, int ry, int ra)
        {
            Shift = shift; Dip = dip;
            Left = new Hand(lx, ly, la);
            Right = new Hand(rx, ry, ra);
        }

        private WotaPose Mirror(bool flip)
        {
            if (!flip) return this;
            var result = this;
            result.Shift = -Shift;
            result.Left = Right;
            result.Right = Left;
            result.Left.X *= -1; result.Left.Angle *= -1;
            result.Right.X *= -1; result.Right.Angle *= -1;
            return result;
        }

        private static readonly WotaPose[] Swing = {
            new WotaPose( 7, 3,   9,  6,  76,  22, -4,  64),
            new WotaPose( 5, 4,   1, 11,  32,  19,  5, 100),
            new WotaPose( 0, 6, -13, 11, -88,  13, 11,  88),
            new WotaPose(-5, 4, -21,  4,-107,  -5,  9, -58)
        };
        private static readonly WotaPose[] Circle = {
            new WotaPose( 0, 4,   6,  8,  43,  -6,  6, -43),
            new WotaPose( 0, 6,  -9, 13,-143,   9, 13, 143),
            new WotaPose( 0, 3, -22,  0, -86,  22,  0,  86),
            new WotaPose( 0, 1, -16,-13, -38,  16,-13,  38),
            new WotaPose( 0, 0,  -7,-18,  22,   7,-18, -22),
            new WotaPose( 0, 1, -16,-12, -48,  16,-12,  48),
            new WotaPose( 0, 3, -21,  3,-106,  21,  3, 106),
            new WotaPose( 0, 5, -10, 10,  40,  10, 10, -40)
        };
        private static readonly bool[] Points = { false, true, true, false, true, false, false, true };

        private static WotaPose Key(int half)
        {
            // OAD swings take two counts per side, low through the middle.
            if (half < 16) return Swing[half % 4].Mirror((half & 4) != 0);
            // Romance alternates a diagonal point and a bent arm at the waist.
            if (half < 32)
            {
                var point = (half & 1) == 0 ? new WotaPose(6, 2, -10, 10, -104, 17, -13, 39)
                    : new WotaPose(1, 5, -17, 5, -49, 11, 8, 85);
                return point.Mirror(Points[(half - 16) / 2]);
            }
            // Thunder Snake climbs in six cuts, then opens both arms.
            if (half < 43)
            {
                int cut = (half - 32) / 2;
                var strike = (half & 1) == 0 ?
                    new WotaPose(6, 6 - cut, 12, 9 - 3 * cut, 96 - 9 * cut, 16, 11, 125) :
                    new WotaPose(0, 5 - cut / 2, -8, 6, -18, 8, 6, 18);
                return strike.Mirror((cut & 1) != 0);
            }
            // Cross at the chest, sweep down, then draw two overhead arcs.
            return Circle[half % 8];
        }

        public static WotaPose At(double beat)
        {
            double time = beat * 2;
            int frame = (int)Math.Floor(time);
            double t = Performance.Ease(time - frame);
            var a = Key(frame & 63);
            var b = Key((frame + 1) & 63);
            a.Left = Hand.Between(a.Left, b.Left, t);
            a.Right = Hand.Between(a.Right, b.Right, t);
            a.Shift += (b.Shift - a.Shift) * t;
            a.Dip += (b.Dip - a.Dip) * t;
            return a;
        }
    }

    internal sealed partial class Stage
    {
        private void DualLightsticks(Performance s, int x, int y, int cloth, int skin)
        {
            int model = instrumentOwner.Model(PerformanceMode.DualLightsticks);
            int length = BatonLength(model) - 2;
            int primary = LightstickColor(instrumentOwner);
            int secondary = Idol.Fabrics[instrumentOwner.SecondLightColor < 0 ?
                instrumentOwner.Fabric : instrumentOwner.SecondLightColor];
            double beat = s.GestureBeat;
            bool active = s.Dancing && islandWave == 0;
            var pose = WotaPose.At(beat);
            double solo = s.LightstickSolo ? BatonMark.At(s).Blend : 0;
            if (active && !Waving && s.Motion > .8)
                WotaTrails(x, y, beat, pose, length, primary, secondary, solo);

            // Paint the cutting arm last as it crosses the other wrist.
            int first = pose.Left.X > 0 ? 1 : -1;
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? first : -first;
                var hand = side < 0 ? pose.Left : pose.Right;
                if (!active) hand = new WotaPose.Hand(side * 11, 11, side * 123);
                if (side > 0 && Waving)
                {
                    // Keep hold of the second light on the catwalk and in rests.
                    double lift = islandWave + (1 - islandWave) * greeting.Lift;
                    double sweep = greeting.Sweep + (islandSweep - greeting.Sweep) * islandWave;
                    var wave = new WotaPose.Hand(17 + 4 * sweep, -10 - 6 * islandWave, 20 + 42 * sweep);
                    hand = WotaPose.Hand.Between(hand, wave, lift);
                }
                int gx = x + Round(hand.X), gy = y + Round(hand.Y);
                int shoulder = x + side * 4;
                double reach = Math.Sqrt((gx - shoulder) * (gx - shoulder) + hand.Y * hand.Y);
                double bend = Math.Sqrt(Math.Max(0, 100 - .25 * reach * reach));
                int ex = (shoulder + gx) / 2 + side * Round(bend * .7);
                int ey = (gy + y) / 2 + Round(bend * .8);
                s.Joints.Place(side < 0 ? Joint.LeftWrist : Joint.RightWrist, ref gx, ref gy);
                s.Joints.Place(side < 0 ? Joint.Elbow : Joint.MicElbow, ref ex, ref ey);
                int angle = s.Joints.Value(side < 0 ? Joint.LeftStick : Joint.RightStick, Round(hand.Angle * 100));
                Arm(shoulder, y, ex, ey, gx, gy, cloth, skin);
                DrawBaton(s, model, side < 0 ? primary : secondary, length, gx, gy, angle / 100.0, solo, skin);
            }
        }

        // Trace both moving tips back along the phrase. Sampling the same
        // path on every repaint avoids stale trails after a pause or seek.
        private void WotaTrails(int x, int y, double beat, WotaPose current, int length,
            int primary, int secondary, double solo)
        {
            // Sample densely enough to keep the arcs connected when the wrists
            // turn through a half-circle between two accents.
            const int samples = 36;
            for (int i = 1; i <= samples; i++)
            {
                var prior = WotaPose.At(beat - i / 96.0);
                int u = x + Round(prior.Shift) - Round(current.Shift);
                int v = y + Round(prior.Dip) - Round(current.Dip);
                double strength = (1 - i / (samples + 1.0)) * (.78 + .2 * solo);
                WotaTip(u, v, prior.Left, length, primary, strength);
                WotaTip(u, v, prior.Right, length, secondary, strength);
            }
        }

        private void WotaTip(int x, int y, WotaPose.Hand hand, int length, int color, double strength)
        {
            int u = x + Round(hand.X + length * Math.Sin(hand.Angle));
            int v = y + Round(hand.Y - length * Math.Cos(hand.Angle));
            Glow(u, v, 3, color, strength * .55);
            Light(u, v, Mix(color, White, .64), strength);
        }
    }
}
