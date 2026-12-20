using System;

namespace Visualizer
{
    internal struct AudioFrame
    {
        public bool Active, RecentAudio, HeldTone;
        public double Level, Bass, Mid, High, Beats, Pulse, Bpm, BeatConfidence, Vocals, Energy;
        public InstrumentScores Instruments;
    }

    // Both the playback reader and the offline preview feed this same sample clock.
    // Keep only filter state and a short history of attack strengths.
    internal sealed class AudioAnalyzer
    {
        // Heuristic cutoff between the irregular and steady synthetic test clips.
        // Regular non-musical sounds can score highly too.
        internal const double ReliableBeat = 0.65;
        internal const int ResetAfterMilliseconds = 2000;
        private const int HopsPerSecond = 100;
        private const int TrackEvery = 20;
        private const int ResetAfter = ResetAfterMilliseconds * HopsPerSecond / 1000;
        private readonly int rate;
        private readonly Crossover bass, treble;
        private readonly InstrumentDetector instruments = new InstrumentDetector();
        private readonly VocalDetector voice;
        private readonly DanceEnergy energy = new DanceEnergy();
        private int samples, clock, sounding, quiet;
        private double total, low, middle, high, peak;
        private double lastBass, lastMid, lastHigh;
        private readonly double[] attacks = new double[500];
        private readonly double[] scores = new double[88];
        private int head, elapsed;
        private double period = 50, goal = 50, correction, candidate;
        private int confirmations;
        private bool tracking;
        private AudioFrame frame;

        public AudioAnalyzer(int sampleRate, double beats = 0)
        {
            rate = sampleRate;
            bass = new Crossover(190, rate);
            treble = new Crossover(3200, rate);
            voice = new VocalDetector(rate, instruments);
            frame.Beats = beats;
            frame.Bpm = 120;
        }

        public AudioFrame Read() { return frame; }

        // A gapless song change needs fresh evidence even without two seconds
        // of silence. Keep the beat count monotonic and the audio gates intact.
        public void ResetTempo()
        {
            elapsed = confirmations = 0;
            peak = correction = candidate = 0;
            period = goal = 50;
            tracking = false;
            frame.Bpm = 120;
            frame.BeatConfidence = 0;
            energy.Reset();
            frame.Energy = 0;
            Array.Clear(attacks, 0, attacks.Length);
        }

        public void Push(float sample)
        {
            if (Single.IsNaN(sample) || Single.IsInfinity(sample)) sample = 0;
            double b, m, h, upper;
            bass.Split(sample, out b, out upper);
            treble.Split(upper, out m, out h);
            voice.Push(m);
            total += (double)sample * sample;
            low += b * b;
            middle += m * m;
            high += h * h;
            samples++;
            clock += HopsPerSecond;
            if (clock < rate) return;
            clock -= rate;
            Update(Math.Sqrt(total / samples), Math.Sqrt(low / samples),
                Math.Sqrt(middle / samples), Math.Sqrt(high / samples));
            samples = 0;
            total = low = middle = high = 0;
        }

        private void Update(double rms, double b, double m, double h)
        {
            if (rms > 0.0005)
            {
                quiet = 0;
                if (++sounding >= 38) { frame.Active = true; sounding = 38; }
            }
            else
            {
                if (++quiet >= 23) { frame.Active = false; sounding = 0; }
                if (quiet == ResetAfter) ResetTempo();
                if (quiet >= ResetAfter || elapsed == 0)
                {
                    frame = new AudioFrame { Beats = frame.Beats, Bpm = 120 };
                    return;
                }
            }

            // Hold short notes across two UI frames. This flag is only for an
            // existing dance, never for starting a show or earning fans.
            frame.RecentAudio = quiet < 6;
            // A falling peak reference follows different listening volumes. The mid
            // envelope includes vocals and instruments, not isolated voice activity.
            peak = Math.Max(0.008, Math.Max(rms, peak * 0.996));
            frame.Level = Follow(frame.Level, rms / peak);
            frame.Bass = Follow(frame.Bass, 1.25 * b / peak);
            frame.Mid = Follow(frame.Mid, 1.45 * m / peak);
            frame.High = Follow(frame.High, 2.5 * h / peak);

            double rise = 1.5 * Math.Max(0, b - lastBass) + 0.6 * Math.Max(0, m - lastMid)
                + 0.8 * Math.Max(0, h - lastHigh);
            lastBass = Math.Max(b, lastBass * 0.89);
            lastMid = Math.Max(m, lastMid * 0.89);
            lastHigh = Math.Max(h, lastHigh * 0.89);
            head = (head + 1) % attacks.Length;
            attacks[head] = Math.Max(0, rise / peak - 0.05);
            if (elapsed++ == 0) frame.Beats = Math.Ceiling(frame.Beats);
            else
            {
                // Move the dancers and audience continuously between estimates.
                // A new tempo takes effect over many 10 ms hops, never in one frame.
                double limit = period * (elapsed < 250 ? 0.008 : 0.002);
                period += Math.Max(-limit, Math.Min(limit, (goal - period) * 0.06));
                frame.Beats += (1 + correction) / period;
            }
            // Wait for enough audio to compare a quick subdivision against
            // the full beat, even if playback began just after a downbeat.
            if (elapsed % TrackEvery == 0 && elapsed >= 120) Track();
            if (!frame.Active) frame.BeatConfidence = 0;
            frame.Vocals = frame.Active ? voice.Confidence : 0;
            frame.HeldTone = frame.Active && voice.HeldTone;
            InstrumentScores scores = instruments.Update(b, m, h, quiet);
            frame.Instruments = frame.Active ? scores : new InstrumentScores();
            // Sample on the audio thread so dropped UI frames cannot soften the dance.
            if (elapsed % 3 == 0) frame.Energy = energy.Observe(frame, scores.Drums);
            frame.Bpm = 60 * HopsPerSecond / period;
            double phase = frame.Beats - Math.Floor(frame.Beats);
            double pulse = Math.Max(Math.Exp(-phase * period / 10), 1 - (1 - phase) * period / 3);
            frame.Pulse = pulse * Math.Max(0, 1 - quiet / 23.0);
        }

        private static double Follow(double value, double target)
        {
            return value + (Math.Min(1, target) - value) * (target > value ? 0.7 : 0.18);
        }

        // Match attacks roughly 0.32–0.86 s apart. Allow two hops of jitter, then
        // interpolate between bins to follow fractional periods like 128 BPM.
        private void Track()
        {
            int best = 0;
            for (int lag = 31; lag <= 87; lag++)
            {
                double score = 0;
                for (int age = 0; age < attacks.Length - lag - 2; age++)
                {
                    double attack = Attack(age);
                    if (attack <= 0) continue;
                    int other = age + lag;
                    score += attack * (Attack(other) + 0.75 * (Attack(other - 1) + Attack(other + 1))
                        + 0.25 * (Attack(other - 2) + Attack(other + 2)));
                }
                scores[lag] = score;
                if (lag >= 32 && lag <= 86 && score > scores[best]) best = lag;
            }
            correction *= 0.5;
            frame.BeatConfidence = 0;
            if (scores[best] < 0.03) { confirmations = 0; return; }
            // A repeated kick/snare pair also matches at half speed. Prefer the
            // individual beats when their support is nearly as strong.
            int half = (best + 1) / 2;
            if (half >= 32 && scores[half] > scores[best] * 0.90) best = half;
            int current = Math.Max(32, Math.Min(86, (int)Math.Round(goal)));
            // Alternating kick strengths can make every second beat the
            // strongest match. Keep the original grid while it still repeats.
            bool halfTime = tracking && Math.Abs(best - 2 * goal) < 3;
            // A faster pulse also repeats at the slower interval. Let a
            // consistent run of evenly spaced new beats challenge that tie.
            bool doubleTime = tracking && Math.Abs(2 * best - goal) < 3;
            if (tracking && !doubleTime && Math.Abs(best - current) > 2 &&
                scores[current] > scores[best] * (halfTime ? 0.18 : 0.85))
                best = current;
            double left = scores[best - 1], right = scores[best + 1];
            double offset = (right - left) / Math.Max(0.001, 2 * (2 * scores[best] - left - right));
            double target = best + Math.Max(-0.5, Math.Min(0.5, offset));
            // Evaluate the observed pulse before letting it steer the animation.
            // A free-running or held tempo alone must never count as evidence.
            double x = 0, y = 0, weight = 0;
            for (int age = 0; age < Math.Min(400, target * 6); age++)
            {
                double attack = Attack(age);
                if (attack <= 0) continue;
                double angle = 2 * Math.PI * (age / target - frame.Beats);
                x += attack * Math.Cos(angle);
                y += attack * Math.Sin(angle);
                weight += attack;
            }
            double alignment = weight > 0 ? Math.Sqrt(x * x + y * y) / weight : 0;
            double confidence = alignment > 0.2 ? Confidence(best, alignment) : 0;
            bool nearby = tracking && Math.Abs(target - goal) <= 0.04 * goal;
            if (confidence < (tracking && !nearby ? 0.20 : 0.08))
            {
                confirmations = 0;
                return;
            }
            if (nearby)
                goal += (target - goal) * 0.22;
            else
            {
                // Confirm across multiple observations. A genuine change with
                // no intervening attacks can still establish a slower tempo.
                if (Math.Abs(candidate - target) > target * 0.035) confirmations = 0;
                candidate = target;
                int required = !tracking ? 3 : halfTime ? 30 : doubleTime ? 15 : 8;
                if (++confirmations < required) return;
                goal = target;
                tracking = true;
            }
            confirmations = 0;
            if (Math.Abs(period - target) > 0.04 * period) return;
            frame.BeatConfidence = confidence;

            // Phase is a small timing trim, not another tempo estimator.
            double error = Math.Atan2(y, x) / (2 * Math.PI);
            double trim = elapsed < 400 ? 0.12 : 0.05;
            correction += 0.5 * Math.Max(-trim, Math.Min(trim, error * period / 55));
        }

        // Score the observed attacks separately from the free-running dance
        // clock. A steady fallback tempo or an isolated drum hit is insufficient.
        private double Confidence(int lag, double alignment)
        {
            // Normalize by the same smoothed correlation at zero lag and
            // subtract the average match across candidate beat periods.
            double power = 0, background = 0;
            for (int i = 32; i <= 86; i++) background += scores[i] / 55;
            int covered = 0, previous = -1;
            for (int age = 0; age < attacks.Length; age++)
            {
                if (age == HopsPerSecond && covered == 0) return 0;
                double a = Attack(age);
                if (a <= 0) continue;
                power += a * a;
                if (age > 0) power += 1.5 * a * Attack(age - 1);
                if (age > 1) power += 0.5 * a * Attack(age - 2);
                // Count distinct seconds containing a substantial attack.
                int second = age / HopsPerSecond;
                if (a >= 0.08 && second != previous) { previous = second; covered++; }
            }
            // Full support takes four seconds of attacks, a repeat strength of
            // 0.75, and a circular mean of at least 0.4 on the estimated beat.
            double repeat = Math.Max(0, scores[lag] - background) / Math.Max(0.15, power);
            return Math.Min(1, repeat / 0.75) * Math.Min(1, alignment / 0.4) * Math.Min(1, covered / 4.0);
        }

        private double Attack(int age)
        {
            int index = head - age;
            return attacks[index < 0 ? index + attacks.Length : index];
        }

        // A second-order Butterworth low/high pair shares a single delay line.
        private sealed class Crossover
        {
            private readonly double lp, hp, a1, a2;
            private double z1, z2;

            public Crossover(double hz, int sampleRate)
            {
                double k = Math.Tan(Math.PI * hz / sampleRate);
                hp = 1 / (1 + Math.Sqrt(2) * k + k * k);
                lp = k * k * hp;
                a1 = 2 * (k * k - 1) * hp;
                a2 = (1 - Math.Sqrt(2) * k + k * k) * hp;
            }

            public void Split(double sample, out double low, out double high)
            {
                double v = sample - a1 * z1 - a2 * z2;
                low = lp * (v + 2 * z1 + z2);
                high = hp * (v - 2 * z1 + z2);
                z2 = z1;
                z1 = Math.Abs(v) < 1e-25 ? 0 : v;
            }
        }
    }
}
