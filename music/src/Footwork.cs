using System;

namespace Visualizer
{
    internal partial struct DancePose
    {
        // Each key is one half-beat. Hold a contact long enough to read
        // at 30 fps, then lift only the foot moving to the next mark.
        public static DancePose Footwork(int pattern, double beat, int offset = 0)
        {
            double step = beat * 2;
            int count = (int)step;
            double phase = step - count;
            int frame = phase < 0.31 ? 0 : phase < 0.52 ? 1 : phase < 0.77 ? 2 : 3;
            return new DancePose(count, frame, DanceRoutine.Pop, DanceRoutine.Pop, pattern + 1, offset % 8 != 0);
        }

        public bool FootHit(bool left)
        {
            if (run == 0 || Frame > 1) return false;
            if (Count == 0) return !offsetSteps || Frame == 1;
            Drawing a = Runs[run - 1][Count - 1], b = Key;
            return left ? b.LeftLift == 0 && (a.Left != b.Left || a.LeftLift > 0) :
                b.RightLift == 0 && (a.Right != b.Right || a.RightLift > 0);
        }

        public bool HeelDig { get { return run == 2 && Frame < 2 && (Count == 2 || Count == 5); } }

        private static readonly Drawing[][] Runs = {
            new[] {
                // Crossover. Travel right over the planted boot, reverse
                // the crossing leg, then open into a kick and hold.
                //          hip dip lean  boots       elbow   hand
                new Drawing( -3, 2,-1, -10,0,  9,0, -11, 5, -17, 8, Hand.Fist, Look.Front),
                new Drawing( -7, 1, 2, -10,0, -3,0, -13, 0, -19,-5, Hand.Palm, Look.Front),
                new Drawing( -1, 0, 3,   4,0, -3,0, -12,-4, -15,-13,Hand.Palm, Look.Front, Mic.Hip),
                new Drawing(  7, 3, 2,   4,0, 14,0, -12,-2, -22,-5, Hand.Point, Look.Front, Mic.Spread),
                new Drawing( 10, 0,-2,   1,10,14,0, -12,-6, -16,-15,Hand.Point, Look.Wink, Mic.Spread),
                new Drawing(  8, 2,-3,   2,0, 14,0, -12, 2, -20, 5, Hand.Palm, Look.Front),
                new Drawing(  0, 1,-3,   2,0, -6,0, -11, 4,  -7,10, Hand.Fist, Look.Crowd),
                new Drawing( -9, 3,-2, -16,0, -6,0, -14, 1, -22, 2, Hand.Point, Look.Crowd),
                new Drawing(-10, 0, 2, -16,0,  0,9, -11,-6, -13,-16,Hand.Fist, Look.Front, Mic.High),
                new Drawing( -6, 2, 2, -16,0, -2,0, -12,-2, -19,-7, Hand.Palm, Look.Front, Mic.Open),
                new Drawing(  0, 1, 3,   6,0, -2,0, -11, 5,  -8,11, Hand.Fist, Look.Front, Mic.Hip),
                new Drawing(  8, 3,-1,   6,0, 14,0, -12,-1, -21, 1, Hand.Palm, Look.Crowd),
                new Drawing(  9, 0, 3,   1,12,14,0, -11,-5, -17,-12,Hand.Point, Look.Crowd),
                new Drawing(  5, 0, 3, -17,10,14,0, -12,-1, -22,-2, Hand.Point, Look.Wink, Mic.Spread),
                new Drawing(  0, 4,-2, -10,0, 14,0, -11, 6, -18,11, Hand.Fist, Look.Front, Mic.Low),
                new Drawing(  0, 1, 0, -10,0,  9,0, -12,-5, -17,-12,Hand.Peace, Look.Smile)
            },
            new[] {
                // Heel switch. Two out-in heel digs, a running exchange
                // with the trailing foot tucked up, then a low sweep.
                new Drawing(  3, 1, 2, -10,0,  9,0, -12, 1, -18, 6, Hand.Palm, Look.Front),
                new Drawing(  6, 0,-1,   1,10, 9,0, -10, 6,  -7,13, Hand.Fist, Look.Front),
                new Drawing(  1, 2, 3, -17,0,  9,0, -12, 4, -20, 9, Hand.Point, Look.Crowd, Mic.Hip),
                new Drawing(  5, 1,-2,  -3,0,  9,0, -12,-3, -18,-7, Hand.Palm, Look.Front, Mic.Hip),
                new Drawing( -2, 0,-2,  -3,0,  4,11,-12,-8, -14,-17,Hand.Fist, Look.Wink, Mic.Open),
                new Drawing(  1, 2,-3,  -3,0, 17,0, -12, 1, -21, 0, Hand.Palm, Look.Front, Mic.Open),
                new Drawing(  0, 1, 1,  -3,0,  4,0, -10, 5,  -5, 5, Hand.Fist, Look.Front),
                new Drawing( -4, 0, 2, -12,0,  4,0, -10,-2, -13,-10,Hand.Fist, Look.Crowd),
                new Drawing( -8, 0, 1, -12,0, -2,12,-11, 6, -16,11, Hand.Fist, Look.Crowd),
                new Drawing( -2, 2,-2, -12,0,  8,0, -12, 0, -21,-3, Hand.Palm, Look.Front, Mic.Hip),
                new Drawing(  5, 0,-2,   0,12, 8,0, -10,-6, -14,-14,Hand.Fist, Look.Front, Mic.Hip),
                new Drawing(  0, 2, 2,  -8,0,  8,0, -12, 2, -21, 4, Hand.Palm, Look.Front),
                new Drawing( -5, 0,-1,  -8,0,  0,11,-10, 6,  -7,12, Hand.Fist, Look.Front),
                new Drawing( -2, 3,-3,  -8,0, 16,4, -12, 6, -21,10, Hand.Palm, Look.Crowd, Mic.Low),
                new Drawing(  1, 4, 2,  -8,0,  9,0, -12, 2, -20,-2, Hand.Palm, Look.Front, Mic.Spread),
                new Drawing(  0, 0, 0, -10,0,  9,0, -11,-6, -15,-15,Hand.Point, Look.Wink, Mic.High)
            },
            new[] {
                // Jump run. Close, split and rebound, sprint side to side,
                // then tuck both knees for a final wide landing.
                new Drawing(  0, 3, 0, -10,0,  9,0, -11, 5, -17,12, Hand.Fist, Look.Front, Mic.Low),
                new Drawing(  0, 2, 0,  -3,0,  3,0, -11,-4, -15,-11,Hand.Palm, Look.Front, Mic.Open),
                new Drawing( -2, 4,-2, -16,0, 15,0, -12,-1, -22,-2, Hand.Palm, Look.Front, Mic.Spread),
                new Drawing(-10, 0,-2, -16,0, -4,11,-10, 6,  -7,12, Hand.Fist, Look.Crowd),
                new Drawing( -7, 2, 2, -16,0,  0,0, -11,-5, -13,-13,Hand.Fist, Look.Front),
                new Drawing(  1, 1, 3,   7,0,  0,0, -12, 2, -19, 7, Hand.Palm, Look.Front),
                new Drawing(  9, 2, 2,   7,0, 15,0, -11,-3, -19,-9, Hand.Palm, Look.Front, Mic.Open),
                new Drawing( 10, 0,-2,   2,12,15,0, -10,-8, -12,-17,Hand.Point, Look.Wink, Mic.Hip),
                new Drawing(  2, 4,-1,  -9,0, 15,0, -12, 6, -19,11, Hand.Fist, Look.Crowd, Mic.Low),
                new Drawing( -4, 1,-2,  -9,0, -1,0, -12,-2, -19,-7, Hand.Palm, Look.Front),
                new Drawing( -3, 3,-1, -14,0, -1,0, -11,-6, -15,-15,Hand.Fist, Look.Front),
                new Drawing(  0, 2, 2, -14,0, 14,0, -12,-1, -21,-2, Hand.Palm, Look.Front, Mic.Spread),
                new Drawing(  0, 5,-1,  -4,0,  4,0, -11, 6, -17,12, Hand.Fist, Look.Crowd, Mic.Low),
                new Drawing(  0,-7, 0, -12,9, 14,16,-11,-6, -16,-15,Hand.Point, Look.Smile, Mic.High),
                new Drawing(  0, 4,-2, -10,0,  9,0, -12, 6, -19,10, Hand.Palm, Look.Front, Mic.Low),
                new Drawing(  0, 1, 0, -10,0,  9,0, -12,-2, -22,-3, Hand.Palm, Look.Smile, Mic.Spread)
            }
        };

        private Drawing FootworkDrawing()
        {
            Drawing a = Key, b = Next;
            // An independent dancer may be halfway through a crossing step
            // at either boundary. Hop to or from the solo's central mark.
            if (offsetSteps && ((Count == 0 && Frame == 0) || (Count == 15 && Frame >= 2)))
            {
                a.Dip = -3;
                a.LeftLift = 4;
                a.RightLift = 6;
                return a;
            }
            if (Frame < 2) return a;
            double t = Frame == 2 ? 0.31 : 0.76;
            bool left = a.Left != b.Left || a.LeftLift != b.LeftLift;
            bool right = a.Right != b.Right || a.RightLift != b.RightLift;
            a.Hip = Between(a.Hip, b.Hip, t);
            a.Lean = Between(a.Lean, b.Lean, t);
            a.Left = Between(a.Left, b.Left, t);
            a.Right = Between(a.Right, b.Right, t);
            if (left && right)
            {
                // Spring off both feet for a split. For the big tuck,
                // preserve the upward impulse through the extra half-beat.
                bool tuck = b.Dip < 0, land = a.Dip < 0;
                a.Dip = tuck ? (Frame == 2 ? 0 : -5) : land ? (Frame == 2 ? -6 : -2) : -4;
                a.LeftLift = Math.Max(-a.Dip, Between(a.LeftLift, b.LeftLift, t) + 3);
                a.RightLift = Math.Max(-a.Dip, Between(a.RightLift, b.RightLift, t) + 5);
            }
            else
            {
                a.Dip = Between(a.Dip, b.Dip, t);
                int lift = Frame == 2 ? 6 : 4;
                if (left) a.LeftLift = Math.Max(lift, Between(a.LeftLift, b.LeftLift, t));
                if (right) a.RightLift = Math.Max(lift, Between(a.RightLift, b.RightLift, t));
            }
            a.ElbowX = Between(a.ElbowX, b.ElbowX, t);
            a.ElbowY = Between(a.ElbowY, b.ElbowY, t);
            a.HandX = Between(a.HandX, b.HandX, t);
            a.HandY = Between(a.HandY, b.HandY, t);
            if (Frame == 3) a.Fingers = b.Fingers;
            return a;
        }
    }
}
