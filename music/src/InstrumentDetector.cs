using System;

namespace Visualizer
{
    internal struct InstrumentScores
    {
        public double Guitar, Bass, Keytar, Drums;
    }

    // Timbre estimates for animation. An instrument family may share sounds
    // with another, so leave ambiguous scores for the performance to resolve.
    internal sealed class InstrumentDetector
    {
        private double guitar, keys;
        private double guitarPower, keysPower, low, mid, high;
        private double bassMean, middleMean, trebleMean, mean;

        private static double Ramp(double x, double from, double to)
        {
            return Math.Max(0, Math.Min(1, (x - from) / (to - from)));
        }

        private static bool Partial(double hz, double root)
        {
            if (root <= 0 || hz < root * 0.9) return false;
            return Math.Abs(hz - Math.Round(hz / root) * root) < 8 + 0.008 * hz;
        }

        // Share the existing 64 ms spectrum. Among pitched peaks, look for
        // one bright harmonic stack or several independent chord tones.
        // Discount partials already explained by a likely vowel.
        public void Spectrum(double[] peaks, double[] hz, double voice)
        {
            guitar = keys = 0;
            if (peaks == null) return;
            double energy = 0, picked = 0;
            for (int i = 7; i < peaks.Length; i++)
            {
                double root = peaks[i];
                if (root == 0) continue;
                if (Partial(hz[i], voice)) { energy += 0.4 * root * root; continue; }
                energy += root * root;
                if (root < 0.17 || hz[i] < 130 || hz[i] > 900) continue;
                double stack = root * root, brightness = 0;
                int overtones = 0;
                for (int j = i + 1; j < peaks.Length; j++)
                {
                    if (peaks[j] < 0.07 || !Partial(hz[j], hz[i]) || Partial(hz[j], voice)) continue;
                    stack += peaks[j] * peaks[j];
                    brightness += peaks[j];
                    overtones++;
                }
                double strength = stack * Math.Min(1, overtones / 3.0)
                    * Math.Min(1, brightness / (0.85 * root));
                if (strength > guitar)
                {
                    guitar = strength;
                    picked = overtones >= 3 ? hz[i] : 0;
                }
            }
            if (energy <= 0) return;
            double first = 0, second = 0, third = 0;
            for (int i = 7; i < peaks.Length; i++)
            {
                double a = peaks[i];
                if (a < 0.12 || hz[i] < 140 || hz[i] > 1300 ||
                    Partial(hz[i], voice) || Partial(hz[i], picked)) continue;
                if (a > first) { third = second; second = first; first = a; }
                else if (a > second) { third = second; second = a; }
                else if (a > third) third = a;
            }
            guitar = Math.Min(1, guitar / energy);
            keys = (first * first + second * second + third * third) / energy
                * Math.Min(1, (second + third) / Math.Max(0.30, first * 0.50));
        }

        // At each 10 ms hop, compare mean amplitude squared to mean power.
        // Held bass notes fill the window, short kicks and hats leave gaps.
        // This measures the actual transients independently of the beat clock.
        public InstrumentScores Update(double b, double m, double h, int quiet)
        {
            if (quiet >= 23)
            {
                low = mid = high = guitarPower = keysPower = 0;
                bassMean = middleMean = trebleMean = mean = 0;
                return new InstrumentScores();
            }
            const double alpha = 0.03;
            low += alpha * (b * b - low);
            mid += alpha * (m * m - mid);
            high += alpha * (h * h - high);
            guitarPower += alpha * (guitar * m * m - guitarPower);
            keysPower += alpha * (keys * m * m - keysPower);
            bassMean += alpha * (b - bassMean);
            middleMean += alpha * (m - middleMean);
            trebleMean += alpha * (h - trebleMean);
            mean += alpha * (Math.Sqrt(b * b + m * m + h * h) - mean);

            const double floor = 1e-9;
            double power = low + mid + high + floor;
            double held = Ramp(bassMean * bassMean / (low + floor), 0.40, 0.82);
            double kick = (1 - held) * Ramp(low / power, 0.04, 0.56);
            double hat = (1 - Ramp(trebleMean * trebleMean / (high + floor), 0.18, 0.72))
                * Ramp(high / power, 0.004, 0.10);
            double attack = 1 - Ramp(mean * mean / power, 0.24, 0.75);
            // A nearly constant harmonic buzz is more characteristic of a
            // sustained synth than a repeatedly picked string.
            double synth = 0.75 * Ramp(middleMean * middleMean / (mid + floor), 0.90, 0.985);
            return new InstrumentScores {
                Bass = held * Ramp(low / power, 0.23, 0.76),
                Drums = Math.Min(1, 0.68 * kick + 0.75 * hat + 0.54 * attack),
                Guitar = Math.Min(1, guitarPower * (1 - synth) / power),
                Keytar = Math.Min(1, (keysPower + synth * guitarPower) / power)
            };
        }
    }
}
