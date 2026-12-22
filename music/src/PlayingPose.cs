using System;

namespace Visualizer
{
    // Stored in the roster. Zero lets existing members start in Auto.
    internal enum PlayingStyle { Auto, Wide, Sway, Step, Lunge, Poise }

    // One wrist spins while the other keeps time. Both sticks rise on
    // the last pickup and land together on the next downbeat.
    internal struct DrumAccent
    {
        public double Beat, Lift, Drop, Impact;
        public int SpinSide;

        public DrumAccent(Performance show) : this()
        {
            double bar = show.GestureBeat % 16;
            Beat = bar % 8;
            if (Beat >= 4.5 && Beat < 6.75) SpinSide = bar < 8 ? -1 : 1;
            Drop = Performance.Ease((Beat - 7.76) / .24);
            Lift = Performance.Ease((Beat - 7) / .65) * (1 - Drop);
            Impact = Performance.Ease((.55 - Beat) / .55);
        }
    }

    // Feet and shoulders follow an eight-count phrase. Note timing stays
    // on the shared song clock, including during the faster solo strokes.
    internal struct PlayingPose
    {
        public PlayingStyle Style;
        public DancePose.Drawing Body;
        public int Chin, Drift, Angle;
        public bool Front, Wink;

        private struct Key
        {
            public int Hip, Lean, Dip, Left, Right, Chin, Angle;

            // Boot positions and hips are measured from the stage mark.
            // Lean is relative to the hips. Angle is neck rise per 100 px.
            public Key(int hip, int lean, int dip, int left, int right, int chin, int angle)
            {
                Hip = hip; Lean = lean; Dip = dip; Left = left; Right = right;
                Chin = chin; Angle = angle;
            }
        }

        private static readonly Key[][] Phrases = {
            // Wide: brace both knees, strike a chord, then raise the neck.
            new[] {
                new Key(-3,-3, 5,-14,13, 2, 34), new Key(-3,-2, 4,-14,13, 1, 36),
                new Key( 0, 1, 2,-14,13,-1, 59), new Key( 2, 2, 2,-14,13,-1, 69),
                new Key( 3,-3, 5,-14,13, 2, 38), new Key( 3,-3, 5,-14,13, 1, 38),
                new Key( 1, 1, 2,-14,13, 0, 52), new Key(-1, 3, 2,-14,13,-1, 72)
            },
            // Sway: lead with the hips, shoulders catch up a beat later.
            new[] {
                new Key(-5, 0, 1,-8, 8, 0, 45), new Key(-4,-3, 1,-8, 8, 1, 36),
                new Key(-1,-3, 0,-8, 8, 0, 41), new Key( 3,-2, 0,-8, 8,-1, 51),
                new Key( 5, 0, 1,-8, 8,-1, 59), new Key( 4, 3, 1,-8, 8, 0, 63),
                new Key( 1, 3, 0,-8, 8, 0, 58), new Key(-3, 2, 0,-8, 8, 0, 51)
            },
            // Step-touch to the right, then travel back to the left.
            new[] {
                new Key(-4, 2, 0,-10, 4,-1, 58), new Key( 0, 3, 3,-10,13, 1, 38),
                new Key( 6,-2, 0,  1,13, 0, 50), new Key( 6,-3, 0,  1,13,-1, 65),
                new Key( 1,-3, 3,-10,13, 1, 37), new Key(-5, 1, 0,-10, 4, 0, 49),
                new Key(-5, 2, 0,-10, 4,-1, 57), new Key(-4, 2, 0,-10, 4,-1, 58)
            },
            // Lunge: long forward leg, low attack, rock back on the heel.
            new[] {
                new Key(-7,-4, 6,-16, 7, 2, 24), new Key(-7,-4, 6,-16, 7, 2, 24),
                new Key(-6,-2, 5,-16, 7, 0, 34), new Key(-2, 2, 3,-16, 7,-1, 56),
                new Key( 1, 4, 1,-16, 7,-1, 73), new Key( 1, 4, 1,-16, 7,-1, 73),
                new Key(-1, 2, 2,-16, 7, 0, 51), new Key(-4,-2, 4,-16, 7, 1, 33)
            },
            // Poise: narrow stance, hip cocked, look up and hold the pose.
            new[] {
                new Key( 3,-3, 0,-4, 5, 1, 42), new Key( 3,-3, 0,-4, 5, 1, 42),
                new Key( 3,-2, 0,-4, 5,-1, 49), new Key( 3,-2, 0,-4, 5,-1, 49),
                new Key( 2,-1, 0,-4, 5,-1, 50), new Key(-2, 2, 1,-4, 5, 0, 62),
                new Key(-2, 2, 1,-4, 5, 0, 62), new Key( 0,-1, 0,-4, 5, 0, 46)
            }
        };

        private static PlayingStyle Resolve(PlayingStyle choice, int id, int beat)
        {
            if (choice != PlayingStyle.Auto) return choice;
            return PlayingStyle.Wide + ((beat / 8 + id * 2) % Phrases.Length);
        }

        private static Key Drawing(PlayingStyle style, PlayingStyle next, int count)
        {
            var phrase = Phrases[(int)style - 1];
            Key key = phrase[count];
            // Change stance one boot at a time. Step the right foot out
            // on seven, then bring the left to its new mark on eight.
            if (count == 7 && style != next)
            {
                key.Left = phrase[6].Left;
                key.Right = Phrases[(int)next - 1][0].Right;
            }
            return key;
        }

        private static int Mix(int a, int b, double t)
        {
            return a + (int)Math.Round((b - a) * t);
        }

        public static PlayingPose At(Performance show)
        {
            int id = show.MemberId;
            // Stagger automatic changes by member, even with Sync on.
            // An explicitly shared stance can still be performed in unison.
            int beat = Math.Max(0, (int)Math.Floor(show.Sound.Beats) + show.PhraseOffset +
                (show.Style == PlayingStyle.Auto ? id : 0));
            int count = beat & 7, frame = show.Pose.Frame;
            PlayingStyle style = Resolve(show.Style, id, beat);
            PlayingStyle next = Resolve(show.Style, id, beat + 8);
            Key a = Drawing(style, next, count);
            Key b = count == 7 ? Drawing(next, next, 0) : Drawing(style, next, count + 1);
            bool sway = style == PlayingStyle.Sway;
            double t = frame == 0 ? 0 : frame == 1 ? (sway ? 0.25 : 0) :
                frame == 2 ? (sway ? 0.5 : 0.22) : 0.72;
            int hip = Mix(a.Hip, b.Hip, t), lean = Mix(a.Lean, b.Lean, t);
            int dip = Mix(a.Dip, b.Dip, t), chin = Mix(a.Chin, b.Chin, t);
            int angle = Mix(a.Angle, b.Angle, t);
            int drift = frame < 2 ? 0 : (a.Hip + a.Lean - b.Hip - b.Lean) / 2;
            bool kit = show.Part == PerformanceMode.Drums;
            bool planted = kit || show.Part == PerformanceMode.Piano ||
                show.Part == PerformanceMode.DJ || show.Part == PerformanceMode.Harp;
            if (planted)
            {
                // At stationary instruments the shoulders do the reaching.
                // Keep the hips near the stand and both feet down.
                lean += hip / 3;
                hip /= 3;
                dip /= 2;
            }
            if (show.Routine == DanceRoutine.Sway || show.Routine == DanceRoutine.Waltz)
            {
                lean = Mix(0, lean, 0.65);
                dip = Mix(0, dip, 0.65);
            }
            if (show.Soloing && !show.LightstickSolo)
            {
                lean += kit ? -2 : 2;
                chin = kit ? 1 : -1;
                angle = Math.Min(82, angle + 14);
            }
            if (kit && show.Dancing)
            {
                var hit = new DrumAccent(show);
                dip += (int)Math.Round(3 * hit.Impact - 2 * hit.Lift);
                chin += (int)Math.Round(2 * (hit.Impact - hit.Lift));
            }
            bool wota = show.Part == PerformanceMode.DualLightsticks;
            if (wota)
            {
                // Keep the chosen stepping pattern, with a wider base for
                // the side swings. The shoulders lead each weight transfer.
                var cue = WotaPose.At(show.GestureBeat);
                hip = (int)Math.Round(hip * .3 + cue.Shift * .42);
                lean = (int)Math.Round(cue.Shift) - hip;
                dip = (int)Math.Round(cue.Dip);
                chin = dip >= 5 ? 1 : -1;
                drift = -lean;
            }
            else if (show.LightstickSolo)
            {
                var mark = Stage.BatonMark.At(show);
                lean = Mix(lean, (int)Math.Round(5 * mark.Cue), mark.Blend);
                hip = Mix(hip, (int)Math.Round(3 * mark.Cue), mark.Blend);
                dip = Mix(dip, (int)Math.Round(3 * mark.Cue * mark.Cue), mark.Blend);
                chin = Mix(chin, -1, mark.Blend);
            }
            var body = new DancePose.Drawing { Hip = hip, Lean = lean, Dip = dip };
            if (planted)
            {
                body.Right = kit ? 9 : 6;
                body.Left = -body.Right;
            }
            else
            {
                double step = frame < 2 ? 0 : frame == 2 ? 0.32 : 0.81;
                int lift = frame < 2 ? 0 : frame == 2 ? 4 : 2;
                body.Left = Mix(a.Left, b.Left, step);
                body.Right = Mix(a.Right, b.Right, step);
                if (wota) { body.Left -= 3; body.Right += 3; }
                if (a.Left != b.Left) body.LeftLift = lift;
                if (a.Right != b.Right) body.RightLift = lift;
                if (style == PlayingStyle.Step && (count == 2 || count == 5) && frame < 2)
                {
                    if (count == 2) body.LeftLift = 6; else body.RightLift = 6;
                }
            }
            bool wind = show.Part == PerformanceMode.Trumpet || show.Part == PerformanceMode.Trombone ||
                show.Part == PerformanceMode.Flute;
            bool front = (!wind || show.Singing) && chin <= 0 && (lean >= 0 || style == PlayingStyle.Poise);
            return new PlayingPose { Style = style, Body = body, Chin = chin, Drift = drift, Angle = angle,
                Front = front, Wink = front && ((beat + id * 3) & 15) == 3 && frame < 2 };
        }
    }
}
