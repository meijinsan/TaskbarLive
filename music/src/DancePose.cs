using System;

namespace Visualizer
{
    // Only the performer uses these drawings. The crowd and lights still
    // have the full-resolution beat clock.
    internal partial struct DancePose
    {
        public readonly int Count, Frame;
        private readonly int index, nextIndex;
        private readonly double pocketPhase;
        private readonly DanceRoutine routine, next;
        private readonly int run, relay;
        private readonly bool offsetSteps;

        private DancePose(int beat, int frame, DanceRoutine routine, DanceRoutine next, int run = 0,
            bool offsetSteps = false, int phrase = -1, int following = -1, int relay = 0, double phase = 0)
        {
            Count = beat & 15; // The instruments have a sixteen-beat part.
            Frame = frame;
            this.routine = routine;
            bool lastBeat = (beat & 7) == 7;
            if (routine == DanceRoutine.PocketStep)
            {
                // Two counts per beat, with a second drawing on each offbeat.
                // Start the outgoing pickup only when the conductor commits.
                bool exit = lastBeat && next != routine && phase >= .5;
                int part = exit ? 2 : (int)(phase * 4);
                index = Count * 4 + part;
                this.next = exit ? next : routine;
                nextIndex = exit ? Math.Max(0, following) * 8 : (index + 1) & 63;
                pocketPhase = exit ? (phase - .5) * 2 : phase * 4 - part;
            }
            else
            {
                index = phrase < 0 ? beat & 31 : phrase * 8 + (beat & 7);
                this.next = phrase < 0 || lastBeat ? next : routine;
                nextIndex = this.next == DanceRoutine.PocketStep ? 0 :
                    following < 0 ? (routine != next ? 0 : (index + 1) & 31) :
                    lastBeat ? following * 8 : index + 1;
                pocketPhase = (phase - .5) * 2;
            }
            this.run = run;
            this.relay = relay;
            this.offsetSteps = offsetSteps;
        }

        public static DancePose At(double beats, DanceRoutine routine,
            DanceRoutine? upcoming = null, int phrase = -1, int following = -1, int relay = 0)
        {
            double whole = Math.Floor(beats);
            double phase = beats - whole;
            // Hit on the beat, hold the silhouette, release, then wind up.
            return new DancePose((int)whole, phase < 0.25 ? 0 : phase < 0.57 ? 1 : phase < 0.80 ? 2 : 3,
                routine, upcoming ?? routine, phrase: phrase, following: following, relay: relay,
                phase: phase);
        }

        private Drawing Key { get { return run == 0 ? StepAt(routine, index) : Runs[run - 1][Count]; } }
        private Drawing Next
        {
            get
            {
                if (run != 0) return Runs[run - 1][Math.Min(15, Count + 1)];
                return StepAt(next, nextIndex);
            }
        }

        internal enum Hand { Fist, Point, Palm, Peace, Blade, Stop }
        internal enum Mic { Sing, Hip, Open, High, Low, Spread, Shoulder, Line, Arc, Drop, Close,
            Frame, Shelf, Fold, Peak, Pocket, Clasp }
        internal enum Look { Crowd, Front, Wink, Smile, Closed }
        internal enum Move { Step, Crouch, Jump, Land, Turn, Hop }

        public bool FacingFront { get { return Key.Eyes != Look.Crowd && (Frame < 3 || Next.Eyes != Look.Crowd); } }
        public bool Wink { get { return Key.Eyes == Look.Wink && Frame < 2; } }
        public bool Cheer { get { return Key.Eyes == Look.Smile && Frame < 3; } }
        public bool Closed { get { return Key.Eyes == Look.Closed && Frame < 3; } }
        public bool Back { get { return Key.Motion == Move.Turn && Frame < 2; } }
        public bool TurnRight { get { return Key.Motion == Move.Turn && Frame >= 2; } }

        internal struct Drawing
        {
            // Hip and boots are relative to center stage. The elbow and hand
            // are relative to the chest. Positive lift raises a boot.
            public int Hip, Dip, Lean, Left, LeftLift, Right, RightLift;
            public int LeftKnee, RightKnee, FrontLeg, LeftToe, RightToe;
            public int ElbowX, ElbowY, HandX, HandY;
            public Hand Fingers;
            public Look Eyes;
            public Mic Microphone;
            public Move Motion;

            public Drawing(int hip, int dip, int lean, int left, int leftLift, int right, int rightLift,
                int elbowX, int elbowY, int handX, int handY, Hand fingers, Look eyes = Look.Crowd,
                Mic microphone = Mic.Sing, Move motion = Move.Step)
            {
                Hip = hip; Dip = dip; Lean = lean;
                LeftKnee = RightKnee = FrontLeg = 0;
                LeftToe = -1; RightToe = 1;
                Left = left; LeftLift = leftLift; Right = right; RightLift = rightLift;
                ElbowX = elbowX; ElbowY = elbowY; HandX = handX; HandY = handY;
                Fingers = fingers;
                Eyes = eyes; Microphone = microphone; Motion = motion;
            }
        }

        private static int Between(int from, int to, double amount)
        {
            return from + (int)Math.Round((to - from) * amount);
        }

        public Drawing Vocal()
        {
            if (run != 0) return FootworkDrawing();
            if (PocketMotion) return PocketDrawing();
            Drawing a = Key;
            if (Frame == 0)
            {
                // A one-drawing squash on contact, then hold. The jump has
                // its own ascent and hang time rather than a planted accent.
                if (a.Motion == Move.Jump) { a.Dip += 2; a.LeftLift -= 2; a.RightLift -= 3; }
                else if (SquareHands)
                {
                    // Keep the shoulders level. Flick the wrist without
                    // repeating the full-body bounce on every count.
                    if (a.Fingers == Hand.Blade) a.HandY -= 2;
                    if (a.Fingers == Hand.Stop) a.HandX -= 2;
                }
                else if (routine == DanceRoutine.Rock)
                {
                    // A quick forward whip on the heavy beat, then pull back.
                    a.Dip += 2;
                    a.Lean -= 2;
                }
                else a.Dip += a.Motion == Move.Land ? 2 : 1;
                return a;
            }
            if (Frame == 1) return a;
            Drawing b = Next;
            double t = Frame == 2 ? 0.22 : 0.66;
            double arm = Frame == 2 ? 0.10 : 0.58;
            int pickup = Frame == 2 ? 3 : 4;
            if (SquareHands)
            {
                t = Frame == 2 ? .30 : .77;
                arm = Frame == 2 ? .04 : .74;
                pickup = Frame == 2 ? 4 : 2;
            }
            else if (routine == DanceRoutine.Locking)
            {
                // Hold the corners of the shape until the final pickup.
                t = Frame == 2 ? 0.08 : 0.76;
                arm = Frame == 2 ? 0 : 0.85;
            }
            else if (routine == DanceRoutine.House)
            {
                // Pull the loose heel up on the offbeat before the weight
                // shifts to the other side. Leave the support foot firm.
                t = Frame == 2 ? 0.38 : 0.84;
                pickup = Frame == 2 ? 8 : 4;
            }
            else if (routine == DanceRoutine.Waltz)
            {
                t = Frame == 2 ? 0.30 : 0.73;
                arm = Frame == 2 ? 0.36 : 0.78;
                pickup = 2;
            }
            a.Hip = Between(a.Hip, b.Hip, t);
            a.Lean = Between(a.Lean, b.Lean, t);
            a.Dip = Between(a.Dip, b.Dip, t);
            if (a.Left != b.Left) a.LeftLift = Math.Max(pickup, Between(a.LeftLift, b.LeftLift, t));
            if (a.Right != b.Right) a.RightLift = Math.Max(pickup, Between(a.RightLift, b.RightLift, t));
            a.Left = Between(a.Left, b.Left, t);
            a.Right = Between(a.Right, b.Right, t);
            // Keep both boots down for the crouch. Leave the deck together,
            // tuck one heel, then land on the left boot first.
            if (a.Motion == Move.Crouch)
            {
                bool crouch = Frame == 2;
                a.Dip = crouch ? 6 : -3;
                a.Left = crouch ? -10 : -12;
                a.Right = crouch ? 9 : 12;
                a.LeftLift = crouch ? 0 : 3;
                a.RightLift = crouch ? 0 : 6;
            }
            if (a.Motion == Move.Jump)
            {
                bool landing = Frame == 3;
                a.Dip = landing ? 0 : -7;
                a.LeftLift = landing ? 0 : 7;
                a.RightLift = landing ? 3 : 13;
                if (landing) a.Left = -10;
            }
            a.ElbowX = Between(a.ElbowX, b.ElbowX, arm);
            a.ElbowY = Between(a.ElbowY, b.ElbowY, arm);
            a.HandX = Between(a.HandX, b.HandX, arm);
            a.HandY = Between(a.HandY, b.HandY, arm);
            if (Frame == 3 && a.Fingers != b.Fingers) a.Fingers = Hand.Fist;
            return a;
        }

        public struct MicArm
        {
            public int ElbowX, ElbowY, X, Y, TipX, TipY;

            public MicArm(int ex, int ey, int x, int y, int dx, int dy)
            {
                ElbowX = ex; ElbowY = ey; X = x; Y = y; TipX = dx; TipY = dy;
            }
        }

        private MicArm Grip(Drawing key)
        {
            switch (key.Microphone)
            {
                case Mic.Hip:    return new MicArm(12, 6,  7, 11,  4,-4);
                case Mic.Open:   return new MicArm(11, 5, 17, -1,  5,-2);
                case Mic.High:   return new MicArm(11,-7, 15,-15,  2,-5);
                case Mic.Low:    return new MicArm(11, 6, 17, 11,  5, 2);
                case Mic.Spread: return new MicArm(12, 0, 20, -2,  5,-2);
                case Mic.Shoulder: return new MicArm(13, 1, 12, -8,  2,-6);
                case Mic.Line:   return new MicArm(12,-1, 21, -1,  6, 0);
                case Mic.Arc:    return new MicArm(12,-7,  8,-17, -4,-5);
                case Mic.Drop:   return new MicArm( 8, 8, 11, 16,  5, 3);
                case Mic.Close:  return new MicArm(12, 6,  5,  1, -4,-5);
                case Mic.Frame:  return new MicArm(13, 0, 13, -9,  0,-5);
                case Mic.Shelf:  return new MicArm( 6, 9, 15,  9,  5, 0);
                case Mic.Fold:   return new MicArm(12, 3,  3,  3, -5, 0);
                case Mic.Peak:   return new MicArm(12,-5, 12,-15,  1,-6);
                case Mic.Pocket: return new MicArm(10, 5 - key.Lean, 6 - key.Lean, 12, 3,-5);
                case Mic.Clasp:  return new MicArm( 8, 7, -2, 16, -4,-4);
                default:
                    int reach = key.Eyes == Look.Crowd ? 0 : 2;
                    int elbow = key.Motion == Move.Jump ? 11 : 5 + reach + (Frame == 0 ? 2 : 0);
                    return new MicArm(elbow, 7, -3 + reach, 1 + reach, -4, -5 - reach);
            }
        }

        public MicArm Microphone()
        {
            MicArm a = Grip(Key);
            if (!PocketMotion && (Frame < 2 || Key.Microphone == Next.Microphone)) return a;
            MicArm b = Grip(Next);
            double t = Frame == 2 ? 0.18 : 0.68;
            if (SquareHands) t = Frame == 2 ? .04 : .74;
            if (routine == DanceRoutine.Locking) t = Frame == 2 ? 0 : 0.85;
            if (routine == DanceRoutine.Waltz) t = Frame == 2 ? 0.36 : 0.78;
            if (PocketMotion) t = PocketTiming;
            a.ElbowX = Between(a.ElbowX, b.ElbowX, t);
            a.ElbowY = Between(a.ElbowY, b.ElbowY, t);
            a.X = Between(a.X, b.X, t);
            a.Y = Between(a.Y, b.Y, t);
            a.TipX = Between(a.TipX, b.TipX, t);
            a.TipY = Between(a.TipY, b.TipY, t);
            return a;
        }

        // The hair trails the change of direction, then drops into place.
        public int FollowThrough()
        {
            if (Key.Motion == Move.Turn) return Frame < 2 ? 8 : -8;
            if (PocketStep)
            {
                int last = Steps[(int)routine][(index + 63) & 63].Hip;
                return Between(last - Key.Hip, Key.Hip - Next.Hip, PocketTiming) / 2;
            }
            if (routine == DanceRoutine.Rock)
            {
                // Let the ponytails snap through a half-beat after the chin.
                int whip = Key.Lean < 0 ? 1 : -1;
                return whip * (Frame == 0 ? 7 : Frame == 1 ? 2 : Frame == 2 ? -2 : -4);
            }
            int previous = run == 0 ? (index % 8 == 0 ? 0 : Steps[(int)routine][index - 1].Hip) :
                Runs[run - 1][Math.Max(0, Count - 1)].Hip;
            int travel = Key.Hip - previous;
            if (Frame == 0) return Math.Max(-6, Math.Min(6, -travel / 2));
            if (Frame == 1) return Math.Sign(travel);
            int upcoming = Next.Hip - Key.Hip;
            return Frame == 2 ? 0 : -upcoming / 3;
        }
    }
}
