using System;

namespace Visualizer
{
    internal partial struct DancePose
    {
        internal bool SquareHands { get { return routine == DanceRoutine.Prism || routine == DanceRoutine.Cascade; } }

        private Drawing StepAt(DanceRoutine style, int at)
        {
            var row = Steps[(int)style];
            var body = row[at];
            int count = at & 7;
            if (style != DanceRoutine.Cascade || relay == 0 || count == 0 || count == 7) return body;
            // Repeat the opening arm shape until this singer's cue, keeping
            // the legs and weight transfers in unison. Close together on 8.
            var arms = row[at - Math.Min(relay, count)];
            body.ElbowX = arms.ElbowX;
            body.ElbowY = arms.ElbowY;
            body.HandX = arms.HandX;
            body.HandY = arms.HandY;
            body.Fingers = arms.Fingers;
            body.Microphone = arms.Microphone;
            return body;
        }

        // Sharp wrist stops, parallel forearms, picture frames and diagonal
        // cuts. Each traveling foot moves alone and returns before the other.
        private static Drawing[] PrismSteps()
        {
            var frame = new Drawing( 0, 0, 0, -10,0, 9,0, -13, 0,-13,-9, Hand.Stop,  Look.Front, Mic.Frame);
            var line  = new Drawing( 0, 0, 0, -10,0, 9,0, -12,-1,-21,-1, Hand.Blade, Look.Front, Mic.Line);
            var fold  = new Drawing( 0, 1, 0, -10,0, 9,0, -12, 3, -4, 3, Hand.Fist,  Look.Closed,Mic.Fold);
            var stair = new Drawing(-3, 1, 1, -10,0, 9,0, -12, 0,-21, 0, Hand.Stop,  Look.Crowd, Mic.Shelf);
            var peak  = new Drawing( 0, 0, 0, -10,0, 9,0, -12,-5,-12,-15,Hand.Stop,  Look.Front, Mic.Peak);
            var dash  = new Drawing( 3, 2,-2, -10,0, 9,0,  -6, 9,-15, 9, Hand.Blade, Look.Front, Mic.Line);
            var close = new Drawing( 0, 1, 0, -10,0, 9,0, -12, 4,-12,13, Hand.Fist,  Look.Front, Mic.Drop);
            var lStep = new Drawing(-6, 0,-1, -10,0,-3,4, -13, 0,-13,-9, Hand.Blade, Look.Crowd, Mic.Shelf);
            var lHold = new Drawing(-7, 1, 2, -10,0,-3,0, -11,-6,-16,-14,Hand.Point, Look.Front, Mic.Low);
            var lTilt = new Drawing(-6, 0, 1, -10,0,-3,0,  -6, 9,-15, 9, Hand.Stop,  Look.Front, Mic.Peak);
            var rStep = new Drawing( 5, 0, 1,   2,4, 9,0,  -6, 9,-15, 9, Hand.Blade, Look.Front, Mic.Frame);
            var rHold = new Drawing( 6, 1,-2,   2,0, 9,0, -12, 4,-18,11, Hand.Blade, Look.Front, Mic.High);
            var rTilt = new Drawing( 6, 0,-1,   2,0, 9,0, -12,-5,-12,-15,Hand.Stop,  Look.Crowd, Mic.Shelf);
            return new[] {
                frame, line, stair, fold, dash, line, peak, close,
                close, lStep, lHold, frame, rStep, rHold, peak, fold,
                peak, dash, fold, line, lStep, lTilt, lHold, frame,
                line, rStep, rTilt, rHold, fold, peak, stair, close,
                fold, peak, frame, line, stair, dash, frame, close,
                frame, rStep, rTilt, fold, lStep, lTilt, stair, line,
                close, line, fold, dash, rStep, rHold, rTilt, peak,
                stair, lStep, lTilt, lHold, line, fold, peak, frame
            };
        }

        // The second singer catches the first singer's diagonal a beat
        // later. A low sweep opens up, passes overhead and comes to rest.
        private static Drawing[] CascadeSteps()
        {
            var rest  = new Drawing( 0,1, 0, -10,0,  9,0, -10, 6, -6,12,Hand.Fist,  Look.Front, Mic.Hip);
            var curl  = new Drawing( 0,0, 0, -10,0,  9,0, -12, 2, -4, 1,Hand.Fist,  Look.Closed,Mic.Fold);
            var low   = new Drawing(-2,2,-1, -10,0,  9,0, -11, 6,-18,12,Hand.Blade, Look.Crowd, Mic.Low);
            var reach = new Drawing(-4,0,-1, -10,0,  9,0, -12,-3,-20,-8,Hand.Palm,  Look.Crowd, Mic.Fold);
            var open  = new Drawing( 0,0, 0, -10,0,  9,0, -13, 0,-22, 0,Hand.Blade, Look.Front, Mic.Line);
            var rise  = new Drawing( 0,0, 0, -10,0,  9,0, -11,-6,-16,-14,Hand.Palm, Look.Front, Mic.High);
            var top   = new Drawing( 0,0, 0, -10,0,  9,0, -11,-7,-11,-16,Hand.Stop, Look.Front, Mic.Peak);
            var fall  = new Drawing( 4,0, 1, -10,0,  9,0, -12, 2, -5, 5,Hand.Fist,  Look.Front, Mic.Open);
            var lArc  = new Drawing(-6,0, 1, -10,0,  0,6, -12,-4,-18,-11,Hand.Point,Look.Front, Mic.Drop);
            var lTap  = new Drawing(-5,1,-1, -10,0, -2,0, -12, 0,-21, 0,Hand.Stop,  Look.Crowd, Mic.Frame);
            var rArc  = new Drawing( 6,0,-1,   0,6,  9,0,  -9, 7,-13,15,Hand.Blade, Look.Front, Mic.High);
            var rTap  = new Drawing( 5,1, 1,   1,0,  9,0, -13, 0,-13,-9,Hand.Stop,  Look.Front, Mic.Line);
            return new[] {
                rest, low, open, rise, top, fall, curl, rest,
                curl, reach, lArc, lTap, open, fall, low, rest,
                low, rArc, rTap, rise, open, reach, curl, rest,
                rest, top, rise, open, lArc, lTap, low, curl,
                curl, open, top, rise, fall, low, reach, rest,
                rest, rise, rArc, rTap, fall, top, open, curl,
                rest, lArc, lTap, top, rise, fall, low, curl,
                low, reach, open, top, rArc, rTap, fall, rest
            };
        }
    }
}
