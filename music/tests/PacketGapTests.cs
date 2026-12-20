using System;

namespace Visualizer
{
    internal static class PacketGapTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Packet gap: " + message);
        }

        public static void Run()
        {
            var last = new AudioFrame { Active = true, RecentAudio = true, Beats = 9.5, Bpm = 126 };
            var stale = AudioSource.Current(last, System.Diagnostics.Stopwatch.Frequency);
            Check(AudioSource.Current(last, 0).Active && !stale.Active && !stale.RecentAudio &&
                stale.Beats == last.Beats && stale.Bpm == last.Bpm, "stalled device kept producing activity");
            const int rate = 22050; // alternating 220 and 221 sample hops
            var gap = new PacketGap(rate);
            Check(gap.Idle && gap.AfterDrain(5000, false) == 0, "padded initial idle");
            Check(gap.AfterDrain(5050, true) == 0 && !gap.Idle, "first packet");
            Check(gap.AfterDrain(5079, false) == 0, "padded normal jitter");
            Check(gap.AfterDrain(5240, true) == 0, "double counted queued packets");
            int total = 0;
            for (int t = 0; t <= 400; t += 8) total += gap.AfterDrain(5240 + t, false);
            Check(total == rate * 4 / 10 && gap.AfterDrain(5640, false) == 0, "gap accumulated rounding error");
            Check(gap.AfterDrain(9000, true) == 0, "padded a stalled poll with a backlog");
            int bounded = gap.AfterDrain(900000, false);
            Check(bounded >= rate * AudioAnalyzer.ResetAfterMilliseconds / 1000 &&
                bounded <= rate * (AudioAnalyzer.ResetAfterMilliseconds + 10) / 1000 &&
                gap.Idle && gap.AfterDrain(910000, false) == 0, "failed to stop after the silence timeout");
            Check(gap.AfterDrain(920000, true) == 0 && gap.AfterDrain(920100, false) == rate / 10, "idle restart");
            ShortRest();
        }

        private static void ShortRest()
        {
            const int rate = 16000;
            var analyzer = new AudioAnalyzer(rate);
            var gap = new PacketGap(rate);
            // A steady 150 BPM kick over a sustained note, then one missing beat.
            for (int i = 0; i < rate * 8; i++)
            {
                double t = i / (double)rate, phase = (i % 6400) / (double)rate;
                analyzer.Push((float)(0.04 * Math.Sin(2 * Math.PI * 345 * t) +
                    0.4 * Math.Sin(2 * Math.PI * 70 * phase) * Math.Exp(-24 * phase)));
            }
            var before = analyzer.Read();
            Check(before.Active && Math.Abs(before.Bpm - 150) < 2, "fixture tempo");
            gap.AfterDrain(8000, true);
            for (int t = 8016; t <= 8400; t += 16)
                for (int n = gap.AfterDrain(t, false); n > 0; n--) analyzer.Push(0);
            var rest = analyzer.Read();
            Check(!rest.Active && rest.BeatConfidence == 0, "missing packets kept fan evidence alive");
            Check(Math.Abs(rest.Bpm - before.Bpm) < 2 && Math.Abs(rest.Beats - before.Beats - 1) < 0.1,
                "missing packets lost the clock");
            for (int n = gap.AfterDrain(12000, false); n > 0; n--) analyzer.Push(0);
            Check(gap.Idle && !analyzer.Read().Active && analyzer.Read().Bpm == 120, "idle reset");
        }
    }
}
