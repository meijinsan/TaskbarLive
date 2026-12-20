using System;

namespace Visualizer
{
    // Compare the whole mix before checking unlocks. A locked drum solo
    // must not turn a weak background bass line into a confident lead.
    internal sealed class InstrumentLead
    {
        private readonly double[] levels = new double[4];
        private PerformanceMode candidate;
        private double stable, absent;
        public PerformanceMode Current { get; private set; }

        public void Reset()
        {
            Array.Clear(levels, 0, levels.Length);
            Current = candidate = PerformanceMode.Auto;
            stable = absent = 0;
        }

        public void Observe(InstrumentScores scores, double seconds)
        {
            double blend = 1 - Math.Exp(-seconds / 0.65);
            levels[0] += (scores.Guitar - levels[0]) * blend;
            levels[1] += (scores.Bass - levels[1]) * blend;
            levels[2] += (scores.Keytar - levels[2]) * blend;
            levels[3] += (scores.Drums - levels[3]) * blend;
            int best = 0;
            double other = 0;
            for (int i = 1; i < levels.Length; i++)
            {
                if (levels[i] > levels[best])
                {
                    other = levels[best];
                    best = i;
                }
                else other = Math.Max(other, levels[i]);
            }

            var next = PerformanceMode.Guitar + best;
            bool holding = next == Current;
            if (levels[best] < (holding ? 0.23 : 0.30) || levels[best] - other < (holding ? 0.04 : 0.10))
                next = PerformanceMode.Auto;
            if (next != candidate)
            {
                candidate = next;
                stable = 0;
            }
            stable += seconds;
            absent = next == Current ? 0 : absent + seconds;
            // Brief fills and syllables shouldn't trigger a change of props.
            if (next != PerformanceMode.Auto && stable >= 1.5) Current = next;
            else if (absent >= 2.5) Current = PerformanceMode.Auto;
        }
    }
}
