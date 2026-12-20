using System;

namespace Visualizer
{
    // A wordless test voice. The pitches are semitones from A, with durations
    // in eighth notes at 120 BPM. Use 220 Hz for the eight bars of ShowSong.
    internal static class VocalCue
    {
        private const double Tau = 2 * Math.PI;
        private const int Rest = 99;
        private static readonly int[] Melody = {
             2,2,  5,2,  2,1,  0,1, -2,2,
             4,2,  0,3, Rest,1, 0,1,  2,1,
             0,2,  0,2, -3,2,  0,1,  4,1,
             5,4,  2,3, Rest,1,
             2,2,  5,1,  2,2,  0,1, -2,2,
             4,2,  0,3,  2,1,  4,1,  0,1,
             0,2,  4,3,  0,1,  2,1,  4,1,
             5,7, Rest,1
        };

        // Three broad vocal resonances per vowel, in Hz.
        private static readonly int[,] Vowels = {
            { 790, 1320, 2810 }, { 530, 1950, 2620 }, { 330, 2310, 3020 },
            { 520,  970, 2550 }, { 350,  810, 2450 }
        };

        public static float[] Render(int rate, double seconds, double pitch)
        {
            var output = new float[(int)Math.Round(rate * seconds)];
            var random = new Random(806);
            double previous = pitch;
            for (int slot = 0, note = 0; slot * 0.25 < seconds; note = (note + 2) % Melody.Length)
            {
                int steps = Melody[note], length = Melody[note + 1];
                if (steps != Rest)
                {
                    double target = pitch * Math.Pow(2, steps / 12.0);
                    Syllable(output, rate, slot * 0.25, length * 0.25 - 0.024,
                        target, previous, random, false);
                    previous = target;
                }
                slot += length;
            }
            return output;
        }

        public static float[] Speech(int rate, double seconds)
        {
            var output = new float[(int)Math.Round(rate * seconds)];
            var random = new Random(130);
            double previous = 165;
            for (double start = 0; start < seconds; )
            {
                double length = random.Next(90, 265) * 0.001;
                double target = random.Next(125, 225);
                Syllable(output, rate, start, length, target, previous, random, true);
                previous = target;
                start += length + random.Next(15, 95) * 0.001;
                if (random.Next(6) == 0) start += 0.18;
            }
            return output;
        }

        private static double Resonance(double distance)
        {
            return 1 / (1 + distance * distance);
        }

        // Shape a harmonic buzz with the vowel's formants. Normalize each
        // vowel so a resonance crossing a harmonic doesn't cause a level jump.
        private static double[] Spectrum(int size, double pitch, int vowel)
        {
            double power = 0;
            var weight = new double[size];
            for (int i = 0; i < size; i++)
            {
                double hz = (i + 1) * pitch;
                double color = 4.2 * Resonance((hz - Vowels[vowel, 0]) / 90)
                    + 3.6 * Resonance((hz - Vowels[vowel, 1]) / 125)
                    + 2.6 * Resonance((hz - Vowels[vowel, 2]) / 165);
                weight[i] = (0.5 + color) / (i + 1);
                power += weight[i] * weight[i];
            }
            for (int i = 0; i < size; i++) weight[i] /= Math.Sqrt(power);
            return weight;
        }

        private static double Ease(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return x * x * (3 - 2 * x);
        }

        private static void Syllable(float[] output, int rate, double start, double length,
            double pitch, double previous, Random random, bool speech)
        {
            int first = (int)Math.Round(start * rate);
            int count = Math.Min(output.Length - first, (int)Math.Round(length * rate));
            int size = Math.Min(36, (int)(Math.Min(4500, 0.39 * rate) / pitch));
            int vowel = random.Next(5);
            var onset = Spectrum(size, pitch, (vowel + 1) % 5);
            var sustain = Spectrum(size, pitch, vowel);
            double gain = 0.29 + 0.07 * random.NextDouble();
            double speed = 5.1 + 0.7 * random.NextDouble();
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                double t = i / (double)rate, left = (count - 1 - i) / (double)rate;
                double mix = Ease(t / 0.11);
                double hz = pitch + (previous - pitch) * 0.35 * (1 - Ease(t / 0.065));
                double vibrato = Math.Sin(Tau * speed * t + 0.18 * Math.Sin(11 * t));
                hz *= speech ? 1.13 - 0.26 * t / length :
                    1 - 0.035 * Math.Exp(-50 * t) + 0.018 * Ease(t / 0.16) * vibrato;
                phase += Tau * hz / rate;
                if (phase >= Tau) phase -= Tau;

                // sin((n+1)p) = 2 cos(p) sin(np) - sin((n-1)p).
                double wave = 0, twice = 2 * Math.Cos(phase), last = 0, harmonic = Math.Sin(phase);
                for (int n = 0; n < size; n++)
                {
                    wave += harmonic * (onset[n] + mix * (sustain[n] - onset[n]));
                    double next = twice * harmonic - last;
                    last = harmonic;
                    harmonic = next;
                }
                double air = (random.NextDouble() - 0.5) * (0.025 + 0.28 * (1 - mix));
                double envelope = Ease(t / 0.024) * Ease(left / 0.055) * (1 - 0.13 * t / length);
                output[first + i] = (float)(gain * envelope * Math.Tanh(wave + air));
            }
        }
    }
}
