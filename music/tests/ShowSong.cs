using System;

namespace Visualizer
{
    // Original eight-bar cue in D major. Only the offline preview and tests use it.
    internal static class ShowSong
    {
        public const int Rate = 48000;
        private const int Beat = Rate / 2; // 120 BPM
        private const double Tau = 2 * Math.PI;
        private enum Voice { Lead, Bass, Keys, Bell }

        // Bass note and three keyboard notes per bar, in MIDI pitch numbers.
        private static readonly int[,] Band = {
            { 43, 59, 62, 66 }, { 45, 57, 61, 64 },
            { 42, 57, 61, 64 }, { 35, 57, 62, 66 },
            { 43, 59, 62, 66 }, { 45, 57, 61, 64 },
            { 45, 55, 61, 64 }, { 38, 57, 62, 66 }
        };

        // Eighth notes. A dash (-1) extends the previous note and a zero is a rest.
        private static readonly int[,] Hook = {
            { 74, 74,  0, 71, -1, 69, 71, 74 },
            { 76, -1, 73, 69, -1,  0, 69, 71 },
            { 73, 73,  0, 69, -1, 66, 69, 73 },
            { 74, -1, 78, -1, -1, 76, 74, 71 },
            { 74, 74,  0, 71, -1, 69, 71, 74 },
            { 76, -1, 73, 69, -1, 76, 78, 81 },
            { 79, -1, 76, 73, -1, 69, 71, 73 },
            { 74, -1, -1, -1, -1, -1, -1, -1 }
        };

        public static float[] Render()
        {
            var mix = new float[32 * Beat];
            var random = new Random(120);
            for (int bar = 0; bar < 8; bar++)
            {
                int start = bar * 4 * Beat;
                for (int slot = 0; slot < 8; slot++)
                {
                    int at = start + slot * Beat / 2;
                    int pitch = Hook[bar, slot];
                    if (pitch > 0)
                    {
                        int length = 1;
                        while (slot + length < 8 && Hook[bar, slot + length] == -1) length++;
                        Note(mix, at, Voice.Lead, pitch, length * .25 - .03, .21);
                    }
                    if (slot % 2 == 0)
                    {
                        Drums(mix, at, random, slot % 4 == 2 && bar != 7);
                        int root = Band[bar, 0];
                        Note(mix, at + Beat / 8, Voice.Bass, root, .39, .21);
                        if (slot == 2 || slot == 6)
                            Note(mix, at + Beat / 2, Voice.Bass, root + 12, .19, .10);
                    }
                    if (slot % 4 == 0)
                        for (int key = 1; key <= 3; key++)
                            Note(mix, at, Voice.Keys, Band[bar, key], .98, .067);
                    if (slot % 2 != 0 || bar == 7)
                        Note(mix, at, Voice.Bell, Band[bar, 1 + slot % 3] + 12, .46, .065);
                }
            }
            for (int i = 0; i < mix.Length; i++)
            {
                double fade = Math.Min(1, (mix.Length - i - 1) / (.34 * Rate));
                mix[i] = (float)(.95 * Math.Tanh(mix[i] * 1.32) * fade);
            }
            return mix;
        }

        private static void Note(float[] mix, int at, Voice voice, int pitch, double seconds, double gain)
        {
            double omega = Tau * 440 * Math.Pow(2, (pitch - 69) / 12.0);
            double attack = voice == Voice.Keys ? .075 : .006;
            int count = Math.Min((int)(seconds * Rate), mix.Length - at);
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / Rate;
                double p = omega * t;
                double envelope = Math.Min(1, t / attack) * Math.Min(1, (seconds - t) / .042);
                double wave;
                switch (voice)
                {
                    case Voice.Lead:
                        p += .32 * Math.Min(1, t * 4) * Math.Sin(Tau * 5.4 * t);
                        wave = Math.Sin(p) + .28 * Math.Sin(3 * p) + .12 * Math.Sin(5 * p);
                        envelope *= .63 + .37 * Math.Exp(-8 * t);
                        break;
                    case Voice.Bass:
                        wave = Math.Sin(p) + .38 * Math.Sin(2 * p) + .15 * Math.Sin(3 * p);
                        envelope *= Math.Exp(-2.6 * t);
                        break;
                    case Voice.Keys:
                        wave = .58 * Math.Sin(p) + .42 * Math.Sin(p * 1.004) + .24 * Math.Sin(p * 2);
                        envelope *= Math.Exp(-1.4 * t);
                        break;
                    default:
                        wave = Math.Sin(p + 1.4 * Math.Sin(2.01 * p) * Math.Exp(-18 * t));
                        envelope *= Math.Exp(-8 * t);
                        break;
                }
                float sample = (float)(wave * envelope * gain);
                mix[at + i] += sample;
                int echo = at + i + 3 * Beat / 4;
                if (voice == Voice.Lead && echo < mix.Length) mix[echo] += sample * .16f;
            }
        }

        private static void Drums(float[] mix, int at, Random random, bool snare)
        {
            double previous = 0, older = 0;
            for (int i = 0; i < Beat; i++)
            {
                double t = (double)i / Rate;
                double noise = random.NextDouble() * 2 - 1;
                // Two-sample differences keep the hats bright around 8–12 kHz.
                double high = noise - older;
                double body = noise + previous;
                older = previous;
                previous = noise;
                double kick = Math.Sin(Tau * (54 * t + 2.1 * (1 - Math.Exp(-58 * t))));
                double drum = .82 * kick * Math.Exp(-13 * t);
                if (snare)
                    drum += .34 * Math.Sin(Tau * 189 * t) * Math.Exp(-31 * t)
                        + .21 * body * Math.Exp(-17 * t);
                double hat = i < Beat / 2 ? .07 * Math.Exp(-96 * t) : .10 * Math.Exp(-35 * (t - .25));
                mix[at + i] += (float)((drum + high * hat) * Math.Min(1, t * 1000));
            }
        }
    }
}
