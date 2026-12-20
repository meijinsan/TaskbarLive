using System;

namespace Visualizer
{
    internal static class TempoTests
    {
        private const int Rate = 16000;
        private const double Tau = 2 * Math.PI;
        private enum Section { Accents, Offbeat, Quiet, Sparse, Slower, Faster, NewSong }

        public static void Run()
        {
            CheckClip(160, Section.Accents);
            CheckClip(120, Section.Offbeat);
            CheckClip(90, Section.Quiet);
            CheckClip(120, Section.Sparse);
            CheckClip(150, Section.Slower);
            CheckClip(120, Section.Faster);
            CheckClip(80, Section.Faster);
            CheckClip(160, Section.NewSong);
        }

        // Change only the middle eight seconds of a synthetic groove, or
        // sustain a real tempo change to the end. The backing tone keeps the
        // normal clips audible independently of the percussion.
        private static void CheckClip(int bpm, Section section)
        {
            var analyzer = new AudioAnalyzer(Rate);
            var show = new Performance { Mode = PerformanceMode.Vocals };
            int next = section == Section.Slower ? 100 : section == Section.Faster ? 160 :
                section == Section.NewSong ? 80 : bpm;
            int inactive = 0;
            double previous = 0;
            for (int i = 0; i < Rate * 22; i++)
            {
                if (i == Rate * 8 && section == Section.NewSong) analyzer.ResetTempo();
                double t = i / (double)Rate;
                bool middle = t >= 8 && t < 16;
                double beats = t < 8 ? t * bpm / 60 : (8 * bpm + (t - 8) * next) / 60;
                double phase = beats % 1;
                if (middle && section == Section.Offbeat) phase = (phase + 0.5) % 1;
                int tempo = t < 8 ? bpm : next;
                double age = phase * 60 / tempo;
                double level = middle && section == Section.Accents && (int)beats % 2 == 1 ? 0.22 : 1;
                double kick = 0.42 * level * Math.Sin(Tau * 65 * age) * Math.Exp(-24 * age);
                double mix = kick + 0.055 * Math.Sin(Tau * 430 * t) +
                    0.08 * Math.Sin(Tau * 5200 * t) * Math.Exp(-48 * (phase % 0.5) * 60 / tempo);
                if (middle && section == Section.Quiet) mix *= 0.015;
                if (middle && section == Section.Sparse) mix = t < 8.7 || age > 0.10 ? 0 : kick;
                analyzer.Push((float)mix);
                if ((i + 1) % (Rate / 100) != 0) continue;
                var sound = analyzer.Read();
                show.Update(t, sound, MediaFrame.Empty);
                if (t >= 5 && !show.Dancing)
                    throw new InvalidOperationException(section + " froze the dance at " + t);
                if (middle && !sound.Active)
                {
                    inactive++;
                    if (show.Singing || sound.BeatConfidence != 0)
                        throw new InvalidOperationException("Coasting created vocal or beat evidence");
                }
                if ((i + 1) % (Rate / 5) != 0) continue;
                // The animation consumes Beats, including phase correction.
                // The BPM label alone missed the old 72–168 swings at 120.
                double effective = (sound.Beats - previous) * 300;
                previous = sound.Beats;
                if (t < 5) continue;
                if (next == bpm && Math.Abs(effective - bpm) > 0.08 * bpm)
                    throw new InvalidOperationException(section + " changed the dance rate to " + effective + " at " + t);
                if ((t < 8 || t > (section == Section.NewSong ? 13 : 19)) &&
                    Math.Abs(sound.Bpm - tempo) > 2)
                    throw new InvalidOperationException(section + " missed the tempo at " + t + " (" + sound.Bpm + ")");
            }
            if (section == Section.Sparse && inactive < 500)
                throw new InvalidOperationException("Sparse fixture did not exercise the raw silence gate");
        }
    }
}
