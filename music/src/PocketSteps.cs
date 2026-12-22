using System;

namespace Visualizer
{
    internal partial struct DancePose
    {
        internal bool PocketStep { get { return routine == DanceRoutine.PocketStep; } }
        private bool PocketMotion { get { return PocketStep || next == DanceRoutine.PocketStep; } }

        private double PocketTiming { get { return Performance.Ease(pocketPhase); } }

        private static Drawing Pocket(int hip, int dip, int lean, int left, int liftL, int right, int liftR,
            int kneeL, int kneeR, int front = 0, Look eyes = Look.Front, Mic mic = Mic.Pocket, int turn = 1)
        {
            // Keep the wrists at the waistband while the shoulders counter the hips.
            var d = new Drawing(hip, dip, lean, left, liftL, right, liftR,
                -10 - lean, 5 + lean, -6 - lean, 12, Hand.Fist, eyes, mic);
            d.LeftKnee = kneeL;
            d.RightKnee = kneeR;
            d.FrontLeg = front;
            // On a cross the toes follow the travelling leg. During the
            // heel swivels they can pivot with the ankle still on its mark.
            d.LeftToe = left > right || left > hip + 3 ? 1 : -turn;
            d.RightToe = right < left || right < hip - 3 ? -1 : turn;
            if (mic == Mic.Open)
            {
                d.ElbowX = -11; d.ElbowY = 5; d.HandX = -17; d.HandY = -1;
                d.Fingers = Hand.Palm;
            }
            if (mic == Mic.Hip)
            {
                d.ElbowX = -12; d.ElbowY = 6; d.HandX = -8; d.HandY = 10;
                d.Fingers = Hand.Palm;
            }
            if (mic == Mic.Clasp)
            {
                d.ElbowX = -8; d.ElbowY = 7; d.HandX = 2; d.HandY = 16;
            }
            return d;
        }

        // Each pair of drawings is one dance count. Follow the same lead
        // through all 32 counts, including the asymmetrical double flicks.
        private static Drawing[] PocketSteps()
        {
            return new[] {
                // 1–4. Both heels swivel. Let the knees open over the toes
                // and knock in on the rebound, then spring into the cross.
                Pocket( 0,1, 0, -10,0,  9,0, -1, 1),
                Pocket( 2,0,-1,  -6,0,  5,0,  2,-2, turn:-1),
                Pocket( 4,2,-2,  -4,0,  3,0, -3, 3),
                Pocket( 2,0,-1,  -7,0,  6,0,  3,-3, turn:-1),
                Pocket(-2,2, 1,  -7,0,  6,0, -2, 2),
                Pocket(-4,0, 2, -10,0,  2,0,  2,-2, turn:-1),
                Pocket(-3,2, 2, -10,0,  2,0, -2, 1),
                Pocket( 3,0,-2,   9,4,  2,0, -3, 0,-1),

                // 5–8. Throw each leg out, thread it across the standing
                // shin, swap the leading knee, then jump the feet apart.
                Pocket( 6,2,-3,   9,0, 20,6, -2,-1,-1),
                Pocket( 3,0,-1,   9,0, -1,2, -2, 3, 1),
                Pocket(-3,1, 2, -15,6, -1,0,  0, 0, 1),
                Pocket(-4,0, 2,   4,5, -1,0, -5, 0,-1),
                Pocket(-1,2, 1,   4,0, -6,3, -1, 3,-1),
                Pocket( 3,0,-2,   4,0,  9,5,  0,-3, 1),
                Pocket( 2,2,-1,  -3,0,  4,0,  1,-1, turn:0),
                Pocket( 0,1, 0, -13,0, 12,0,  0, 0),

                // 9–12. Snap shut and open. Keep the heel turns going under
                // the shoulder and elbow accents during the close-up.
                Pocket(-1,1, 1,  -4,0,  3,0,  0, 0, turn:0),
                Pocket( 2,2,-1, -10,0,  9,0,  1,-1),
                Pocket( 5,2,-3,  -4,0,  9,0,  2,-2, turn:-1),
                Pocket( 3,0,-2,  -4,0,  4,0, -2, 2),
                Pocket( 1,2, 0,  -8,0,  4,0,  1,-2, turn:-1),
                Pocket(-3,0, 2,  -8,0,  4,0, -2, 2),
                Pocket(-5,2, 3,  -8,0,  1,0,  2,-2, turn:-1),
                Pocket(-3,0, 2,  -5,0,  1,0, -2, 2),

                // 13–16. Close, cross, tap wide and turn the tapping toe
                // out. Take the next step all the way through to the right.
                Pocket( 1,2,-1,  -3,0,  3,0, -2,-2, turn:0),
                Pocket( 2,0,-1,   5,0, -3,0, -2, 2,-1),
                Pocket( 2,1,-1,  -4,0,  5,0,  1, 0, turn:0),
                Pocket(-2,2, 2, -14,0,  5,0,  2, 0, turn:-1),
                Pocket(-4,1, 2, -10,0,  5,0, -3, 0),
                Pocket( 1,0,-1,  -1,0,  5,0,  0, 0, turn:0),
                Pocket( 4,2,-2,  10,0,  5,0, -3,-1,-1),
                Pocket( 5,1,-2,  13,0,  1,0, -2, 1,-1),

                // 17–20. Open and gather to either side, counterlean, dip,
                // then fold the free shin back and swing it under the knee.
                Pocket( 1,2,-1, -13,0,  8,0,  0, 1),
                Pocket(-3,1, 3, -13,0, -7,0,  2, 2, turn:0),
                Pocket( 1,2,-1, -13,0, 12,0,  0, 1),
                Pocket( 5,0,-3,  11,0,  4,0, -2, 1,-1),
                Pocket( 3,3,-2,  11,0,  4,0, -3,-2,-1),
                Pocket(-1,2, 0,  -5,0,  7,2,  0,-3, 1),
                Pocket(-4,0, 1,  -5,0, 12,13, 0,-9, 1),
                Pocket(-4,1, 1,  -5,0,-11,4,  0,-4, 1),

                // 21–24. Straight kick to the left, recoil to the right.
                // Transfer weight to the other leg and lunge wide.
                Pocket(-4,0, 3,  -5,0,-24,13, 0,-2, 1,Look.Smile),
                Pocket(-4,2, 1,  -5,0, -4,2,  0,-4, 1),
                Pocket(-4,0,-1,  -5,0, 11,11, 0,-6, 1),
                Pocket(-2,1, 1,  -5,0,  3,0,  0, 0, turn:0),
                Pocket(-2,3, 2, -16,0,  3,0,  1, 4, turn:-1),
                Pocket( 2,1,-1,  -3,0,  3,0,  1, 0, turn:0),
                Pocket( 3,0,-2, -10,9,  3,0,  6, 0,-1),
                Pocket( 1,2,-1,   4,0, -3,0, -1, 1,-1),

                // 25–28. Two heel flicks on the right, two on the left.
                // Always pass through the crossed ankles between flicks.
                Pocket(-3,0, 2,  -4,0, 11,10, 0,-6, 1),
                Pocket(-1,2, 1,  -4,0, -8,0,  0, 3, 1),
                Pocket(-3,0, 2,  -4,0, 10,11, 0,-6, 1),
                Pocket( 0,2, 0,   4,0, -4,0, -1, 2, 1),
                Pocket( 3,0,-2, -11,10, 4,0,  6, 0,-1),
                Pocket( 1,2,-1,   4,0, -3,0, -2, 1,-1),
                Pocket( 3,0,-2, -10,10, 4,0,  6, 0,-1),
                Pocket( 3,1,-1,  -6,4,  4,0,  2, 0,-1, turn:0),

                // 29–32. Knee across, step down, flick behind. Raise both
                // elbows on the last knee lift and sweep the wrists down.
                Pocket( 3,0,-2,   7,11, 4,0, -7, 0,-1),
                Pocket( 1,1,-1,  -5,0,  4,0, -2, 0,-1),
                Pocket(-3,0, 2,  -5,0, 10,10, 0,-6, 1),
                Pocket(-3,1, 1,  -5,0,  2,4,  0,-3, 1),
                Pocket(-1,0, 0,  -5,0, -6,10, 0, 2, 1,Look.Smile,Mic.Open),
                Pocket( 1,1,-1,   5,0,-11,4,  0, 1, 1,Look.Smile,Mic.Hip),
                Pocket( 2,1,-1,   5,0,-10,0,  0, 1, 1,Look.Front,Mic.Clasp),
                Pocket( 2,1,-1,   5,0,-10,0,  0, 1, 1,Look.Front,Mic.Clasp)
            };
        }

        private static int PocketLift(int start, int end, int travel, double t)
        {
            int lift = Between(start, end, t);
            if (travel == 0 || t <= 0 || t >= 1) return lift;
            // Clear the deck during a transfer. Close heel changes only
            // need a pixel of clearance, even when both boots move.
            int height = Math.Min(3, 1 + travel / 8);
            int clearance = (int)Math.Round(4 * t * (1 - t) * height);
            if (travel * Math.Min(t, 1 - t) >= .5) clearance = Math.Max(1, clearance);
            return Math.Max(lift, clearance);
        }

        private Drawing PocketDrawing()
        {
            var a = Key;
            var b = Next;
            double t = PocketTiming;
            // Land on the shared marks just ahead of an outgoing downbeat.
            double feet = next == DanceRoutine.PocketStep ? t : Performance.Ease(pocketPhase * 1.25);
            a.LeftLift = PocketLift(a.LeftLift, b.LeftLift, Math.Abs(b.Left - a.Left), feet);
            a.RightLift = PocketLift(a.RightLift, b.RightLift, Math.Abs(b.Right - a.Right), feet);
            a.Left = Between(a.Left, b.Left, feet);
            a.Right = Between(a.Right, b.Right, feet);
            a.LeftKnee = Between(a.LeftKnee, b.LeftKnee, feet);
            a.RightKnee = Between(a.RightKnee, b.RightKnee, feet);
            a.LeftToe = Between(a.LeftToe, b.LeftToe, feet);
            a.RightToe = Between(a.RightToe, b.RightToe, feet);
            if (a.FrontLeg == 0 || (a.Left < a.Right && b.FrontLeg != 0)) a.FrontLeg = b.FrontLeg;
            a.Hip = Between(a.Hip, b.Hip, t);
            a.Dip = Between(a.Dip, b.Dip, t);
            int hop = Math.Min(a.LeftLift, a.RightLift);
            if (hop > 0)
            {
                a.Motion = Move.Hop;
                a.Dip -= hop;
            }
            a.Lean = Between(a.Lean, b.Lean, t);
            a.ElbowX = Between(a.ElbowX, b.ElbowX, t);
            a.ElbowY = Between(a.ElbowY, b.ElbowY, t);
            a.HandX = Between(a.HandX, b.HandX, t);
            a.HandY = Between(a.HandY, b.HandY, t);
            if (t > .5) a.Fingers = b.Fingers;
            return a;
        }
    }
}
