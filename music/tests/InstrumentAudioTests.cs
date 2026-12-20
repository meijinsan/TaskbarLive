using System;

namespace Visualizer
{
    internal static class InstrumentAudioTests
    {
        private const int Rate = 48000;
        private const double Tau = 2 * Math.PI;
        private static readonly int[] Roots = { 43, 45, 42, 47, 43, 45, 42, 47, 45, 38 };
        private static readonly int[] Riff = { 62, 59, 61, 57, 61, 57, 59, 62, 62, 59, 64, 61, 57, 61, 62, 59, 61, 64, 62, 66 };

        private static double Hz(int note) { return 440 * Math.Pow(2, (note - 69) / 12.0); }

        // Ten seconds of original 120 BPM mono PCM. Match RMS levels so turning
        // up one part of a mix really does make it the loudest instrument.
        public static float[] Render(int index)
        {
            if (index < 0 || index >= 4) throw new ArgumentOutOfRangeException("index");
            var samples = new float[Rate * 10];
            var random = new Random(212);
            double power = 0, last = 0;
            for (int beat = 0; beat < 20; beat++)
            {
                int root = Roots[beat / 2];
                double guitar = Hz(Riff[beat]), bass = Hz(root);
                double third = Hz(root + (root == 42 || root == 47 ? 15 : 16));
                double fifth = Hz(root + 19);
                for (int i = 0; i < Rate / 2; i++)
                {
                    double t = i / (double)Rate;
                    double wave;
                    if (index == 0)
                    {
                        // A picked lead. The upper partials die away fastest.
                        double p = Tau * guitar * t + 0.19 * Math.Sin(Tau * 5.2 * t);
                        wave = 0;
                        for (int h = 1; h <= 10; h++)
                            wave += Math.Sin(h * p) * Math.Exp(-(2.7 + 0.31 * h) * t) / h;
                        wave *= Math.Min(1, t * 400) * Math.Min(1, (0.5 - t) * 65);
                    }
                    else if (index == 1)
                    {
                        double p = Tau * bass * t;
                        wave = (Math.Sin(p) + 0.31 * Math.Sin(2 * p) + 0.12 * Math.Sin(3 * p))
                            * Math.Exp(-1.8 * t) * Math.Min(1, t * 90) * Math.Min(1, (0.5 - t) * 28);
                    }
                    else if (index == 2)
                    {
                        // Three sustained keys with a soft octave layer.
                        double u = t + 0.5 * (beat % 2);
                        wave = (Math.Sin(Tau * 2 * bass * u) + 0.88 * Math.Sin(Tau * third * u)
                            + 0.75 * Math.Sin(Tau * fifth * u) + 0.18 * Math.Sin(Tau * 2 * third * u))
                            * Math.Min(1, 19 * u) * Math.Min(1, 13 * (1 - u));
                    }
                    else
                    {
                        double noise = random.NextDouble() * 2 - 1;
                        double kick = Math.Sin(Tau * (52 * t + 2 * (1 - Math.Exp(-55 * t))));
                        wave = kick * Math.Exp(-14 * t)
                            + 0.32 * (noise - last) * Math.Exp(-32 * (t % 0.25));
                        if (beat % 2 == 1)
                            wave += (0.43 * noise + 0.35 * Math.Sin(Tau * 186 * t)) * Math.Exp(-22 * t);
                        wave = Math.Tanh(wave * 1.6);
                        last = noise;
                    }
                    samples[beat * (Rate / 2) + i] = (float)wave;
                    power += wave * wave;
                }
            }
            double gain = 0.12 / Math.Sqrt(power / samples.Length);
            for (int i = 0; i < samples.Length; i++) samples[i] *= (float)gain;
            return samples;
        }

        public static void Run()
        {
            var parts = new float[4][];
            for (int i = 0; i < parts.Length; i++) parts[i] = Render(i);
            var voice = VocalCue.Render(Rate, 10, 220);
            CheckLead(-1, voice, 1, null, 0);
            for (int i = 0; i < parts.Length; i++)
            {
                CheckLead(i, parts[i], 0.05f, null, 0);
                // Approximately equal RMS levels for voice and instrument.
                CheckLead(i, parts[i], 0.85f, voice, 0.72f);
                for (int other = 0; other < parts.Length; other++)
                    if (i != other) CheckLead(i, parts[i], 0.70f, parts[other], 0.27f);
            }
            Contrasts();
        }

        private static void Contrasts()
        {
            // A strong pulse need not be a drum. A short kick can share the
            // frequency of a held bass note. A steady saw has string-like harmonics.
            var pulse = new float[6 * Rate];
            var kick = new float[pulse.Length];
            var saw = new float[pulse.Length];
            var noise = new float[pulse.Length];
            var random = new Random(813);
            for (int i = 0; i < pulse.Length; i++)
            {
                double t = i / (double)Rate;
                pulse[i] = (float)(0.18 * Math.Sin(Tau * 440 * t) * Math.Exp(-2.7 * (t % 0.5)));
                kick[i] = (float)(0.48 * Math.Sin(Tau * 55 * t) * Math.Exp(-14 * (t % 0.5)));
                saw[i] = (float)(0.18 * (t * 330 % 1 - 0.5));
                noise[i] = (float)(0.18 * (2 * random.NextDouble() - 1));
            }
            CheckLead(-1, pulse, 1, null, 0);
            CheckLead(-1, noise, 1, null, 0);
            CheckLead(3, kick, 1, null, 0);
            CheckLead(2, saw, 1, null, 0);
        }

        private static void CheckLead(int lead, float[] part, float gain, float[] other, float level)
        {
            var analyzer = new AudioAnalyzer(Rate);
            var totals = new double[4];
            int count = 0;
            for (int i = 0; i < part.Length; i++)
            {
                analyzer.Push(gain * part[i] + (other == null ? 0 : level * other[i]));
                if (i < Rate || i % 480 != 479) continue;
                InstrumentScores s = analyzer.Read().Instruments;
                if (!(s.Guitar >= 0 && s.Guitar <= 1 && s.Bass >= 0 && s.Bass <= 1 &&
                    s.Keytar >= 0 && s.Keytar <= 1 && s.Drums >= 0 && s.Drums <= 1))
                    throw new InvalidOperationException("Instrument score out of range");
                totals[0] += s.Guitar;
                totals[1] += s.Bass;
                totals[2] += s.Keytar;
                totals[3] += s.Drums;
                count++;
            }
            if (lead >= 0 && totals[lead] <= 0.30 * count)
                throw new InvalidOperationException("Weak instrument evidence for " + lead);
            for (int i = 0; i < totals.Length; i++)
            {
                if (lead < 0 && totals[i] >= 0.30 * count)
                    throw new InvalidOperationException("False lead for " + i);
                if (lead >= 0 && i != lead && totals[lead] <= totals[i] + 0.10 * count)
                    throw new InvalidOperationException("Instrument " + i + " overtook " + lead);
            }
            for (int i = 0; i < Rate / 2; i++) analyzer.Push(0);
            InstrumentScores quiet = analyzer.Read().Instruments;
            if (quiet.Guitar + quiet.Bass + quiet.Keytar + quiet.Drums != 0)
                throw new InvalidOperationException("Instrument evidence survived silence");
        }
    }
}
