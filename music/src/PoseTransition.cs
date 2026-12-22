using System;

namespace Visualizer
{
    // Keep the last drawing for each performer. A pause can happen in the
    // air or halfway through a pickup, and a quick resume can interrupt the
    // landing. Interpolate the joints, never the finished sprite.
    internal enum Joint
    {
        Hip, Chest, Head, Drift, LeftFoot, RightFoot, Elbow, Hand, MicElbow,
        MicHand, MicTip, Slope, Fret, Stroke, LeftWrist, RightWrist, LeftStick,
        RightStick, BowTip, Bridge, LeftKnee, RightKnee, Count
    }

    internal sealed class PoseTransition
    {
        private readonly double[] last = new double[2 * (int)Joint.Count];
        private readonly double[] from = new double[2 * (int)Joint.Count];
        private bool drawn, dancing, pocket;
        private PerformanceMode part;
        private double started, previousTime, duration, amount;

        internal void Begin(Performance show)
        {
            bool nextPocket = show.Dancing && !show.PlayingInstrument && show.Pose.PocketStep;
            if (!drawn || show.Part != part || show.StagePosition < 1 ||
                show.Now < previousTime || show.Now - previousTime > 0.5)
                duration = 0;
            else if (dancing != show.Dancing)
            {
                Array.Copy(last, from, last.Length);
                started = show.Now;
                duration = show.Dancing ? 0.40 : 0.50;
            }
            else if (pocket != nextPocket)
            {
                // A solo or a live style edit can override the planned pickup,
                // including midway through an offset singer's kick.
                Array.Copy(last, from, last.Length);
                started = show.Now;
                duration = Math.Max(.14, Math.Min(.30, .45 * 60 / Math.Max(1, show.Sound.Bpm)));
            }
            pocket = nextPocket;
            dancing = show.Dancing;
            drawn = true;
            part = show.Part;
            previousTime = show.Now;
            amount = duration == 0 ? 1 : Performance.Ease((show.Now - started) / duration);
        }

        private double Move(int i, double target)
        {
            return last[i] = amount >= 1 ? target : from[i] + (target - from[i]) * amount;
        }

        internal double Slope(double target) { return Move((int)Joint.Slope * 2, target); }
        internal int Value(Joint joint, int target) { return (int)Math.Round(Move((int)joint * 2, target)); }

        internal void Place(Joint joint, ref int x, ref int y)
        {
            int i = 2 * (int)joint;
            x = (int)Math.Round(Move(i, x));
            y = (int)Math.Round(Move(i + 1, y));
        }
    }
}
