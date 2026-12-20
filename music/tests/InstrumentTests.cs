using System;

namespace Visualizer
{
    internal static class InstrumentTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Instruments: " + message);
        }

        public static void Run()
        {
            Unlocks();
            Selection();
            FromAudio();
        }

        private static void Unlocks()
        {
            var profile = new Progress();
            for (int i = 0; i < InstrumentModels.PartCount - 1; i++)
            {
                var mode = PerformanceMode.Guitar + i;
                var item = Progress.Instrument(mode);
                int level = i % 6 + 1;
                Check(item.RequiredLevel == level && item.Style == i && item.Stat == Stat.Performance, "catalog");
                Check(!profile.Unlocked(item) && !Progress.CanPerform(mode, level - 1), "early unlock");
                Check(Progress.CanPerform(mode, level), "missed unlock");
                Check(!profile.Equip(item.Kind, i) && profile.CostumeStyle == 0, "instrument overwrote costume");
            }
            Check(!Progress.CanPerform((PerformanceMode)99, 6), "unknown mode");
        }

        private static void Selection()
        {
            var show = new Performance { Skill = 2 };
            var media = new MediaFrame { Available = true, Playing = true, Source = "Fixture", Title = "First song" };
            var sound = new AudioFrame { Active = true, BeatConfidence = 1, Bpm = 120 };
            int frame = 0;
            Action<int> advance = frames => {
                while (frames-- > 0)
                {
                    sound.Beats = frame / 15.0;
                    show.Update(frame++ / 30.0, sound, media);
                    Check(Progress.CanPerform(show.Part, show.Skill), "locked instrument displayed");
                }
            };

            sound.Instruments = new InstrumentScores { Bass = 0.53, Drums = 0.93 };
            advance(200);
            Check(show.Lead == PerformanceMode.Drums && show.PlayingGuitar, "locked lead should fall back to guitar");
            sound.Vocals = 0.85;
            advance(40);
            Check(show.Singing && !show.PlayingInstrument, "locked drum track with vocals should use mic");
            show.Mode = PerformanceMode.Drums;
            advance(60);
            Check(!show.PlayingInstrument, "forced a locked instrument");
            show.Mode = PerformanceMode.Auto;
            show.Skill = 4;
            advance(30);
            Check(show.Singing && show.Part == PerformanceMode.Drums, "mid-track promotion");
            sound.Instruments = new InstrumentScores { Bass = 0.90 };
            advance(20);
            Check(show.Part == PerformanceMode.Drums, "brief bass fill changed instrument");
            advance(100);
            Check(show.Singing && show.Part == PerformanceMode.Bass, "sustained change missed");
            sound.Instruments = new InstrumentScores { Keytar = 0.5, Bass = 0.5 };
            advance(180);
            Check(!show.PlayingInstrument && show.Singing, "ambiguous accompaniment");
            sound.Instruments = new InstrumentScores { Keytar = 0.9 };
            advance(120);
            Check(show.Part == PerformanceMode.Keytar && show.Singing, "keytar with vocal");
            media.Playing = false;
            media.Paused = true;
            sound.Active = false;
            advance(120);
            Check(!show.Singing && show.Part == PerformanceMode.Keytar && show.State == Act.Pause, "lost part at pause");
            media.Paused = false;
            media.Playing = true;
            media.Title = "Second song";
            sound.Active = true;
            sound.Instruments = new InstrumentScores();
            advance(1);
            Check(show.SongEnded && show.Dancing && !show.Singing && !show.WearingHeadset, "gapless vocals");
            advance(120);
            Check(show.Dancing && !show.PlayingInstrument && show.Lead == PerformanceMode.Auto, "carryover");

            show.Skill = 6;
            for (int i = 0; i < InstrumentModels.PartCount - 1; i++)
            {
                show.Mode = PerformanceMode.Guitar + i;
                advance(35);
                Check(show.Part == show.Mode && show.Singing && show.WearingHeadset &&
                    show.InstrumentMix == 1, "manual vocal accompaniment");
                sound.Vocals = 0;
                advance(30);
                Check(show.Part == show.Mode && !show.Singing && show.WearingHeadset, "manual solo");
                sound.Vocals = 0.85;
            }
        }

        private static void FromAudio()
        {
            const int rate = 48000;
            var voice = VocalCue.Render(rate, 10, 220);
            var parts = new float[4][];
            for (int i = 0; i < 4; i++) parts[i] = InstrumentAudioTests.Render(i);
            var analyzer = new AudioAnalyzer(rate);
            var show = new Performance { Skill = 4 };
            int frame = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                // A continuous stream with no metadata or authored switch cues.
                // The lead changes first. Each time, a voice enters five seconds later.
                int solo = 0, together = 0;
                for (int j = 0; j < parts[i].Length; j++)
                {
                    analyzer.Push(0.68f * parts[i][j] + 0.21f * parts[(i + 1) % 4][j] +
                        (j >= rate * 5 ? 0.55f * voice[j] : 0));
                    if (j % 1600 != 1599) continue;
                    show.Update(frame++ / 30.0, analyzer.Read(), MediaFrame.Empty);
                    if (show.Part != PerformanceMode.Guitar + i) continue;
                    if (show.Singing && j > rate * 5) together++;
                    if (!show.Singing) solo++;
                }
                Check(together >= 45 && solo >= 10, "missing sung or solo part in mix " + i);
            }
        }
    }
}
