using System;
using System.Runtime.InteropServices;

namespace Visualizer
{
    internal static class AudioTests
    {
        public static void Run()
        {
            var analyzer = new AudioAnalyzer(48000);
            Tone(analyzer, 800, 200);
            Tone(analyzer, 0, 500);
            Check(!analyzer.Read().Active, "A short alert started the show");
            Tone(analyzer, 65, 500);
            AudioFrame low = analyzer.Read();
            Check(low.Active && low.Bass > 0.8 && low.Mid < 0.3, "Bass response");
            Tone(analyzer, 800, 500);
            AudioFrame mid = analyzer.Read();
            Check(mid.Mid > 0.8 && mid.Bass < 0.2 && mid.High < 0.3, "Mid response");
            Tone(analyzer, 9000, 500);
            Check(analyzer.Read().High > 0.8 && analyzer.Read().Mid < 0.3, "Treble response");
            Tone(analyzer, 0, 100);
            Check(analyzer.Read().Active, "Lost the beat in a short rest");
            Tone(analyzer, 0, 200);
            Check(!analyzer.Read().Active && analyzer.Read().Pulse == 0, "Silence release");
            double beats = analyzer.Read().Beats;
            Tone(analyzer, 0, 2500);
            Tone(analyzer, 300, 500);
            Check(analyzer.Read().Active && analyzer.Read().Beats > beats, "Restart after idle");

            foreach (int bpm in new[] { 90, 120, 128, 160 }) Rhythm(bpm);
            UnreliableBeats();
            foreach (int bits in new[] { 16, 24, 32 }) Stereo(bits, false);
            Stereo(32, true);
        }

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        private static void Tone(AudioAnalyzer analyzer, int hz, int milliseconds)
        {
            for (int i = 0; i < milliseconds * 48; i++)
                analyzer.Push((float)(0.15 * Math.Sin(2 * Math.PI * hz * i / 48000)));
        }

        private static void Rhythm(int bpm)
        {
            const int rate = 44100;
            var analyzer = new AudioAnalyzer(rate);
            double beats = 0;
            // A steady midrange note, four-on-the-floor kick and offbeat hats.
            for (int i = 0; i < rate * 16; i++)
            {
                double t = i / (double)rate, kick = t % (60.0 / bpm);
                double sum = 0.07 * Math.Sin(2 * Math.PI * 461 * t)
                    + 0.32 * Math.Sin(2 * Math.PI * 60 * kick) * Math.Exp(-24 * kick)
                    + 0.14 * Math.Sin(2 * Math.PI * 5000 * t) * Math.Exp(-44 * (t % (30.0 / bpm)));
                analyzer.Push((float)sum);
                if (i % 441 != 440) continue;
                AudioFrame sample = analyzer.Read();
                Check(sample.Beats >= beats, "Beat clock ran backwards");
                Check(sample.BeatConfidence >= 0 && sample.BeatConfidence <= 1, "Invalid beat confidence");
                beats = sample.Beats;
                if (t < 5) continue;
                Check(sample.BeatConfidence >= AudioAnalyzer.ReliableBeat, "Missed repeated attacks at " + bpm);
                Check(Math.Abs(sample.Bpm - bpm) < 2, "Lost synthetic tempo " + bpm);
                double error = sample.Beats - t * bpm / 60;
                Check(Math.Abs(error - Math.Round(error)) < 0.1, "Drifted off the beat");
                if (kick > 0.02 && kick < 0.04)
                    Check(sample.Pulse > 0.55, "Missed a kick");
            }
            for (int i = 0; i < rate / 3; i++) analyzer.Push(0);
            Check(analyzer.Read().BeatConfidence == 0, "Confidence survived silence");
        }

        private static void UnreliableBeats()
        {
            const int rate = 16000;
            var silence = new AudioAnalyzer(rate);
            for (int i = 0; i < rate * 6; i++) silence.Push(0);
            Check(silence.Read().Bpm == 120 && silence.Read().BeatConfidence == 0, "Default tempo gained confidence");

            // A bass tone can produce regular ripples in a 10 ms envelope.
            // The midrange tone exercises the free-running 120 BPM dance clock.
            foreach (int hz in new[] { 65, 440 })
            {
                var tone = new AudioAnalyzer(rate);
                for (int i = 0; i < rate * 8; i++)
                {
                    tone.Push((float)(0.2 * Math.Sin(2 * Math.PI * hz * i / rate)));
                    if (i % 160 == 159)
                        Check(tone.Read().BeatConfidence < AudioAnalyzer.ReliableBeat, "Tone earned beat confidence");
                }
                Check(tone.Read().Active && tone.Read().Beats > 10, "Tone stopped the dance clock");
            }

            // Model irregular voiced syllables above a soft sustained sound.
            // Vary onset spacing, level and pitch without using recorded audio.
            foreach (int seed in new[] { 3, 7, 11 })
            {
                var random = new Random(seed);
                var speech = new AudioAnalyzer(rate);
                double next = 0, start = 0, hz = 0, level = 0;
                for (int i = 0; i < rate * 12; i++)
                {
                    double t = i / (double)rate;
                    if (t >= next)
                    {
                        hz = random.Next(120, 320);
                        level = random.Next(20, 55) / 100.0;
                        start = t;
                        next = t + random.Next(95, 430) / 1000.0;
                    }
                    double age = t - start;
                    double sum = level * Math.Exp(-23 * age) * (Math.Sin(2 * Math.PI * (hz + age * 15) * age)
                        + 0.42 * Math.Sin(2 * Math.PI * hz * 2.1 * age)) + 0.006 * Math.Sin(2 * Math.PI * 345 * t);
                    speech.Push((float)sum);
                    if (i % 160 == 159)
                        Check(speech.Read().BeatConfidence < AudioAnalyzer.ReliableBeat, "Irregular bursts looked steady");
                }
                Check(speech.Read().Active, "Irregular input was too quiet to test");
            }
        }

        private static unsafe void Stereo(int bits, bool floating)
        {
            // Synthetic stereo WAVEFORMATEXTENSIBLE, alternating positive and
            // negative samples on the right and exact zero on the left.
            byte* header = stackalloc byte[40];
            int bytes = bits / 8;
            *(ushort*)header = 0xfffe;
            *(short*)(header + 2) = 2;
            *(int*)(header + 4) = 48000;
            *(short*)(header + 12) = (short)(bytes * 2);
            *(short*)(header + 14) = (short)bits;
            *(short*)(header + 16) = 22;
            Guid sub = new Guid((floating ? "00000003" : "00000001") + "-0000-0010-8000-00aa00389b71");
            Marshal.StructureToPtr(sub, (IntPtr)(header + 24), false);
            var format = new AudioFormat((IntPtr)header);
            var analyzer = new AudioAnalyzer(format.Rate);
            byte* packet = stackalloc byte[480 * 8];
            for (int i = 0; i < 480; i++)
            {
                byte* data = packet + 2 * i * bytes;
                for (int j = 0; j < 2 * bytes; j++) data[j] = 0;
                if (floating) *(float*)(data + bytes) = (i % 2 == 0) ? 0.5f : -0.5f;
                else data[2 * bytes - 1] = (byte)((i % 2 == 0) ? 64 : 192);
            }
            for (int i = 0; i < 50; i++) format.Process((IntPtr)packet, 480, analyzer);
            AudioFrame frame = analyzer.Read();
            Check(frame.Active && frame.High > 0.9 && frame.Bass < 0.1, "Stereo decode");
            format.Process(IntPtr.Zero, 48000 / 3, analyzer);
            Check(!analyzer.Read().Active, "Silent WASAPI packet");
        }
    }
}
