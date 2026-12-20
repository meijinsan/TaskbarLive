using System;

namespace Visualizer
{
    internal static class VoiceTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Performance mode: " + message);
        }

        public static void Run()
        {
            var band = ShowSong.Render();
            var speech = VocalCue.Speech(ShowSong.Rate, 8);
            Check(VoicedFraction(band, ShowSong.Rate, null) < 0.05, "instrumental lead looked like vocals");
            Check(VoicedFraction(speech, ShowSong.Rate, null) < 0.05, "irregular syllables looked sung");
            Check(VoicedFraction(speech, ShowSong.Rate, band) < 0.10, "speech with backing looked sung");

            foreach (int pitch in new[] { 150, 220, 330 })
            {
                var voice = VocalCue.Render(ShowSong.Rate, 8, pitch);
                Check(VoicedFraction(voice, ShowSong.Rate, band) > 0.25, "lost mixed voice at " + pitch);
            }
            foreach (int rate in new[] { 16000, 44100, 48000 })
            {
                var tone = new float[rate * 5];
                for (int i = 0; i < tone.Length; i++) tone[i] = (float)(0.23 * (2.0 * i * 240 / rate % 2 - 1));
                Check(VoicedFraction(tone, rate, null) < 0.05, "constant sawtooth at " + rate);
                Check(VoicedFraction(VocalCue.Render(rate, 5, 220), rate, null) > 0.4, "lost solo voice at " + rate);
            }
            LiveMix(band);
            Timing();
        }

        private static double VoicedFraction(float[] input, int rate, float[] backing)
        {
            var a = new AudioAnalyzer(rate);
            int frames = 0, voiced = 0;
            for (int i = 0; i < input.Length; i++)
            {
                a.Push(input[i] + (backing == null ? 0 : 0.65f * backing[i]));
                if (i % (rate / 100) != 0) continue;
                var sound = a.Read();
                Check(sound.Vocals >= 0 && sound.Vocals <= 1, "invalid vocal score");
                if (sound.Vocals >= 0.55) voiced++;
                frames++;
            }
            for (int i = 0; i < rate / 2; i++) a.Push(0);
            Check(!a.Read().Active && a.Read().Vocals == 0, "vocal score survived silence");
            return voiced / (double)frames;
        }

        private static void LiveMix(float[] band)
        {
            const int rate = ShowSong.Rate;
            var voice = VocalCue.Render(rate, 6, 220);
            var a = new AudioAnalyzer(rate);
            var show = new Performance { Skill = 1 };
            int switches = 0;
            bool sang = false;
            for (int i = 0; i < band.Length; i++)
            {
                a.Push(0.65f * band[i] + (i < rate * 10 ? 0 : voice[i - rate * 10]));
                if (i % (rate / 30) != 0) continue;
                bool before = show.PlayingGuitar;
                double t = i / (double)rate;
                show.Update(t, a.Read(), MediaFrame.Empty);
                if (before != show.PlayingGuitar) switches++;
                if (t < 5) Check(!show.PlayingGuitar, "premature guitar");
                if (t > 6 && t < 10) Check(show.PlayingGuitar && !show.Singing, "instrumental break");
                if (t > 11.5) Check(!show.PlayingGuitar, "missed return to vocals");
                if (t > 10 && show.Singing) sang = true;
            }
            Check(sang && switches == 2, "unexpected number of prop changes");
        }

        private static void Timing()
        {
            var show = new Performance { Skill = 1 };
            var sound = new AudioFrame { Active = true, BeatConfidence = 1, Bpm = 120, Vocals = 1 };
            var track = new MediaFrame { Available = true, Playing = true, Title = "First", Source = "Test" };
            int frame = 0;
            Action<int> advance = count => {
                for (int i = 0; i < count; i++) show.Update(frame++ / 30.0, sound, track);
            };
            advance((int)Math.Ceiling(show.ArrivalLength * 30) + 5);
            Check(show.Singing && !show.PlayingGuitar, "opening vocal");
            sound.Vocals = 0;
            advance(100);
            Check(!show.PlayingGuitar && !show.Singing, "short break between phrases");
            sound.Active = false;
            track.Playing = false;
            track.Paused = true;
            advance(150);
            Check(show.State == Act.Pause && !show.PlayingGuitar, "pause counted as instrumental");
            sound.Active = true;
            track.Playing = true;
            track.Paused = false;
            advance(15);
            Check(!show.PlayingGuitar, "short break plus pause selected guitar");
            advance(60);
            Check(show.GuitarMix == 1, "did not draw guitar");
            sound.Vocals = 1;
            advance(2);
            Check(show.PlayingGuitar, "short vocal spike caused a switch");
            sound.Vocals = 0;
            track.Title = "Second";
            advance(1);
            Check(show.SongEnded && show.Dancing && !show.Singing, "missed gapless handoff");
            advance(100);
            Check(!show.PlayingGuitar, "instrument leaked into next song");

            show.Mode = PerformanceMode.Guitar;
            sound.Vocals = 1;
            advance(30);
            Check(show.PlayingGuitar && show.Singing, "guitar override prevented singing");
            show.Mode = PerformanceMode.Vocals;
            sound.Vocals = 0;
            advance(180);
            Check(!show.PlayingGuitar && show.Singing, "mic override");
            show.Mode = PerformanceMode.Auto;
            sound.BeatConfidence = 0;
            advance(180);
            Check(!show.PlayingGuitar, "unpitched sound alone triggered guitar");
            sound.HeldTone = true;
            advance(60);
            Check(show.PlayingGuitar, "melodic passage without a steady beat");
        }
    }
}
