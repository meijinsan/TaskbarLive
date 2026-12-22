using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Project the neck toward the player's fingering hand. Left docking
        // reflects the stage after the cast has been drawn.
        private int NeckSide { get { return instrumentOwner.LeftHanded ? KeyDirection : -KeyDirection; } }
        private const int AmpOffset = 18, AmpHeight = 10;

        private struct GuitarMove
        {
            public double Raise, Spin, Flip;
            public bool Braced;
            public bool Away { get { return Spin > .25 && Spin < .75; } }
            public bool Behind { get { return Flip > .25 && Flip < .75; } }

            // Accents leave space for the chosen stance and picking rhythm.
            // Like the stance, a manual choice keeps synchronized players together.
            public static GuitarMove At(Performance s, int neck, ref PlayingPose pose)
            {
                var move = new GuitarMove();
                double beat = (s.GestureBeat +
                    (s.Style == PlayingStyle.Auto ? 8 * s.MemberId : 0)) % 32;
                var body = pose.Body;
                if (beat >= 4 && beat < 8)
                {
                    // Settle onto the bent knee, pass through center, then
                    // snap to the other side. The shoulders counterbalance.
                    double weight = Performance.Ease(Math.Min(beat - 4, 8 - beat) * 2);
                    double pulse = Math.Sin(Math.PI * beat);
                    double shift = Math.Sin(pulse * Math.PI / 2);
                    body.Hip += Round((7 * shift - body.Hip) * weight);
                    body.Lean += Round((-6 * shift - body.Lean) * weight);
                    body.Dip += Round((2 + 3 * (1 - Math.Abs(pulse)) - body.Dip) * weight);
                    // Finish a step-touch before shifting weight over a boot.
                    body.Left += Round((Math.Min(-9, body.Left) - body.Left) * weight);
                    body.Right += Round((Math.Max(9, body.Right) - body.Right) * weight);
                    body.LeftLift = Round(body.LeftLift * (1 - weight));
                    body.RightLift = Round(body.RightLift * (1 - weight));
                    pose.Drift = Round(-4 * Math.Cos(Math.PI * beat) * weight);
                    pose.Angle += Round(14 * shift * neck * weight);
                }
                else if (beat >= 9 && beat < 14)
                {
                    double brace = Performance.Ease(Math.Min(beat - 9, 14 - beat) / .8);
                    move.Raise = Performance.Ease(Math.Min(beat - 9.75, 13.75 - beat) / 1.25);
                    body.Hip += Round((-2 * neck - body.Hip) * brace);
                    body.Lean += Round((3 * neck - body.Lean) * brace);
                    body.Dip += Round((1 - body.Dip) * brace);
                    // Without a cabinet the step lands in a grounded lunge.
                    int height = s.UsesAmp ? AmpHeight : 0;
                    int lift = Round(brace * height + 4 * Math.Sin(brace * Math.PI));
                    move.Braced = brace > 0 && lift >= height;
                    if (neck > 0)
                    {
                        body.Left += Round((-AmpOffset - body.Left) * brace);
                        body.Right += Round((10 - body.Right) * brace);
                        body.LeftLift = lift;
                        body.RightLift = 0;
                    }
                    else
                    {
                        body.Right += Round((AmpOffset - body.Right) * brace);
                        body.Left += Round((-10 - body.Left) * brace);
                        body.RightLift = lift;
                        body.LeftLift = 0;
                    }
                    pose.Chin -= Round(2 * move.Raise);
                }
                else if (beat >= 20 && beat < 22)
                {
                    // One pivot. Bring the trailing foot through, show the
                    // back of the costume, and step out on the other side.
                    move.Spin = Performance.Ease((beat - 20) / 2);
                    double a = move.Spin * 2 * Math.PI;
                    double turn = Math.Sin(a), weight = Performance.Ease(Math.Min(beat - 20, 22 - beat) * 2);
                    body.Hip = Round(body.Hip * (1 - weight));
                    body.Lean += Round((2 * turn - body.Lean) * weight);
                    body.Left += Round((-6 * Math.Cos(a) - body.Left) * weight);
                    body.Right += Round((6 * Math.Cos(a) - body.Right) * weight);
                    body.LeftLift = Round(6 * Math.Max(0, turn));
                    body.RightLift = Round(6 * Math.Max(0, -turn));
                    pose.Drift += Round((-5 - pose.Drift) * weight);
                    if (weight > .5) pose.Front = Math.Abs(turn) < .4;
                }
                else if (beat >= 28 && beat < 30)
                {
                    move.Flip = Performance.Ease((beat - 28) / 2);
                    body.Lean -= Round(4 * neck * Math.Sin(move.Flip * Math.PI * 2));
                    body.Dip += Round(2 * Math.Sin(move.Flip * Math.PI));
                }
                pose.Body = body;
                return move;
            }
        }

        private void GuitarAmp(Performance s)
        {
            int h = Round(AmpHeight * RigRise(s));
            if (h == 0) return;
            int x = Center - NeckSide * AmpOffset, y = Deck - h;
            int piping = new InstrumentPaint(instrumentOwner, Edge).Trim(0xe9ba79);
            RigBox(x - 8, y, 17, 11, Ink);
            RigBox(x - 7, y + 1, 15, 8, 0x393344);
            RigBox(x - 6, y + 1, 13, 2, 0x1c182b);
            for (int i = -5; i <= 1; i += 3) RigBox(x + i, y + 1, 1, 1, piping);
            RigBox(x + 5, y + 1, 1, 1, Mix(Rose, White, s.ScenePulse));
            RigBox(x - 6, y + 3, 13, 6, 0x75605d);
            for (int j = 3; j < 9; j++)
                for (int i = -6 + (j & 1); i <= 6; i += 2)
                    RigBox(x + i, y + j, 1, 1, 0x372c3b);
            RigBox(x - 2, y + 4, 5, 2, Ink);
            RigBox(x - 1, y + 4, 3, 1, piping);
            RigBox(x - 6, y + 9, 13, 1, piping);
        }
    }
}
