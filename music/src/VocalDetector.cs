using System;

namespace Visualizer
{
    // A small streaming pitch detector for the *animation*. No audio leaves
    // this process. Every 32 ms, look for a sustained stack of harmonics with
    // energy in both the low and high vowel bands of the mixed output.
    internal sealed class VocalDetector
    {
        private const int Rate = 8000, Size = 512, Half = Size / 2;
        private const double Bin = (double)Rate / Size;
        private static readonly double[] Window = new double[Size];
        private static readonly double[] Cos = new double[Half], Sin = new double[Half];
        private static readonly int[] Reverse = new int[Size];
        private readonly double[] input = new double[Size], real = new double[Size], imag = new double[Size];
        private readonly double[] peaks = new double[Half], frequencies = new double[Half];
        private readonly double[] notes = new double[8], melody = new double[8];
        private readonly int sampleRate;
        private readonly InstrumentDetector instruments;
        private int head, clock, count, note;
        private double sum;

        public double Confidence { get; private set; }
        public bool HeldTone { get; private set; }

        static VocalDetector()
        {
            for (int i = 0; i < Size; i++)
            {
                Window[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / Size);
                Reverse[i] = (Reverse[i / 2] >> 1) + (i % 2) * Half;
                if (i >= Half) continue;
                Cos[i] = Math.Cos(2 * Math.PI * i / Size);
                Sin[i] = -Math.Sin(2 * Math.PI * i / Size);
            }
        }

        public VocalDetector(int rate, InstrumentDetector instruments)
        {
            sampleRate = rate;
            this.instruments = instruments;
        }

        // The analyzer already band-limits this signal. Average fractional
        // groups of samples to keep a fixed-size spectrum at every mix rate.
        public void Push(double middle)
        {
            clock += Rate;
            sum += middle;
            count++;
            if (clock < sampleRate) return;
            clock -= sampleRate;
            input[head++] = sum / count;
            sum = 0;
            count = 0;
            if (head == Size) head = 0;
            if (head != 0 && head != Half) return;
            double tone = Spectrum();
            double pitch = tone > 0 ? FindPitch() : 0;
            instruments.Spectrum(tone > 0 ? peaks : null, frequencies, pitch);
            notes[note] = pitch;
            melody[note] = tone;
            note = (note + 1) % notes.Length;

            // Speech often has harmonics, but rarely holds the same note.
            int held = 0, sustained = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                if (Math.Abs(notes[i] - pitch) < 0.035 * pitch) held++;
                if (Math.Abs(melody[i] - tone) < 0.025 * tone) sustained++;
            }
            HeldTone = sustained >= 5;
            if (held >= 5) Confidence = Math.Min(1, Confidence + 0.24);
            else Confidence = Math.Max(0, Confidence - 0.065);
        }

        private double Spectrum()
        {
            double energy = 0;
            for (int i = 0; i < Size; i++)
            {
                double x = input[(head + i) % Size] * Window[i];
                real[Reverse[i]] = x;
                imag[i] = 0;
                energy += x * x;
            }
            if (energy < 0.00002) return 0;

            // Radix-2 FFT. Tables and working buffers are reused across hops.
            for (int step = 1; step < Size; step *= 2)
            for (int offset = 0; offset < step; offset++)
            {
                int j = offset * Half / step;
                double c = Cos[j], s = Sin[j];
                for (int a = offset; a < Size; a += step * 2)
                {
                    int b = a + step;
                    double x = c * real[b] - s * imag[b], y = c * imag[b] + s * real[b];
                    real[b] = real[a] - x;
                    imag[b] = imag[a] - y;
                    real[a] += x;
                    imag[a] += y;
                }
            }
            for (int i = 0; i < Half; i++)
                real[i] = Math.Sqrt(real[i] * real[i] + imag[i] * imag[i]);

            double max = 0, tone = 0;
            for (int i = 7; i < Half - 1; i++)
            {
                double a = real[i - 1], b = real[i], c = real[i + 1];
                peaks[i] = 0;
                if (b <= a || b < c) continue;
                frequencies[i] = Bin * (i + 0.5 * (c - a) / (2 * b - a - c));
                peaks[i] = b;
                if (b > max) { max = b; tone = frequencies[i]; }
            }
            if (max < 0.01) return 0;
            for (int i = 7; i < Half - 1; i++) peaks[i] /= max;
            return tone;
        }

        private double FindPitch()
        {
            double pitch = 0, best = 0;
            for (int hz = 100; hz <= 620; hz += 2)
            {
                double weight = 0, estimate = 0, lower = 0, upper = 0, odd = 0, even = 0;
                int count = 0, baseNotes = 0;
                bool cluster = false;
                double prior = 0, resonance = 0;
                for (int h = 1; h <= 22 && hz * h < 3500; h++)
                {
                    int target = hz * h;
                    int center = (int)(target / Bin + 0.5);
                    int k = peaks[center - 1] > peaks[center] ? center - 1 : center;
                    if (peaks[center + 1] > peaks[k]) k = center + 1;
                    if (peaks[k] < 0.045 || Math.Abs(frequencies[k] - target) > 5 + 0.005 * target)
                    {
                        prior = 0;
                        continue;
                    }
                    if (h <= 5) baseNotes++;
                    // Adjacent overtones around a vowel resonance are more
                    // useful than widely spaced peaks from unrelated notes.
                    if (target >= 1200 && prior > 0) cluster = true;
                    if (h > 2 && target >= 800) resonance = Math.Max(resonance, peaks[k] - prior);
                    prior = peaks[k];
                    double strength = Math.Min(0.35, peaks[k]);
                    weight += strength;
                    estimate += strength * frequencies[k] / h;
                    if (target < 1200) lower += strength;
                    else upper += strength;
                    if (h % 2 == 1) odd += strength;
                    else even += strength;
                    count++;
                }
                // Requiring both odd and even partials rejects simple synth
                // leads and octave errors. A strong single tone is insufficient.
                if (count < 4 || baseNotes < 3 || !cluster || resonance < 0.06 ||
                    lower < 0.18 || upper < 0.105 || Math.Min(odd, even) < 0.12) continue;
                double score = weight * Math.Min(1, upper / 0.3);
                if (score <= best) continue;
                best = score;
                pitch = estimate / weight;
            }
            return pitch;
        }
    }
}
