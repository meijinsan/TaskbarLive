using System;
using System.Collections.Generic;

namespace Visualizer
{
    internal static class TerraceTests
    {
        public static void Run()
        {
            using (var stage = new Stage { Venue = SpecialStages.Terrace, Band = new Lineup(), Fans = 0 })
                stage.CheckTerraceDancers();
            Console.WriteLine("PASS  Star Terrace dancers on both wings, lineup isolation, pauses and cast changes");
        }
    }

    internal sealed partial class Stage
    {
        private string TerraceLooks()
        {
            var looks = new List<string>();
            foreach (var member in terrace.Members)
            {
                member.Append(looks);
                looks.Add(member.WardrobeLine());
            }
            return String.Join("\n", looks);
        }

        internal void CheckTerraceDancers()
        {
            var settings = new Settings();
            var group = settings.Group;
            group.Count = 4;
            group.Roles = new[] { PerformanceMode.Guitar, PerformanceMode.Bass, PerformanceMode.Vocals,
                PerformanceMode.Drums, PerformanceMode.Piano };
            group.Idols[2].Dance = 7;
            group.Sync[2] = false;
            string saved = String.Join("\n", settings.Lines());
            var show = new Performance(choreographySeed: 27) { Skill = 6, Mode = settings.Performance };
            var media = new MediaFrame { Available = true, Playing = true, Source = "Fixture", Title = "A" };
            Action<double, double> draw = (seconds, beat) => {
                var sound = media.Playing ? new AudioFrame { Active = true, Beats = beat, Bpm = 120,
                    Vocals = .95, Energy = .8 } : new AudioFrame();
                show.Update(seconds, sound, media);
                Band.Bind(show, group);
                Draw(show, settings.Star);
            };
            draw(0, 0);
            draw(9, 18);
            if (terrace == null || terrace.Members.Length != 4 || terrace.Dancers.Length != 4 ||
                Band.Count != 4 || !Band.Shows[2].DanceSolo)
                throw new InvalidOperationException("Terrace cast or featured solo changed");

            string original = TerraceLooks();
            var frame = (int[])pixels.Clone();
            int inner = terrace.Dancers[0].PhraseOffset, outer = terrace.Dancers[1].PhraseOffset;
            if (inner != Band.Shows[2].PhraseOffset || inner == outer || (outer & 1) != 0 ||
                inner != terrace.Dancers[2].PhraseOffset || outer != terrace.Dancers[3].PhraseOffset)
                throw new InvalidOperationException("Mirrored dancers lost the vocalist's timing");
            for (int i = 0; i < 4; i++)
            {
                var actor = terrace.Dancers[i];
                var member = terrace.Members[i];
                if (!actor.DanceOnly || !actor.Dancing || actor.Singing || actor.PlayingInstrument ||
                    actor.DanceSolo || actor.WearingHeadset || actor.Routine != DanceRoutine.Locking ||
                    actor.StageBeat != show.StageBeat ||
                    Array.IndexOf(group.Idols, member) >= 0 || Band.Shows[i].Part != group.Roles[i])
                    throw new InvalidOperationException("Terrace guest took a band role or missed the beat");

                // Change only this guest, holding the lights and song still.
                // This catches missing dancers without relying on a palette or a specific pose.
                int hair = member.Hair;
                member.Hair = Idol.HairColors.FromRgb(Idol.HairColors[hair] ^ 0xffffff);
                Draw(show, settings.Star);
                member.Hair = hair;
                int side = i < 2 ? -1 : 1, changed = 0;
                for (int y = 0; y < 48; y++)
                for (int x = 58; x < 128; x++)
                {
                    int at = y * W + TierCenter + side * x;
                    if (pixels[at] != frame[at]) changed++;
                }
                if (changed == 0) throw new InvalidOperationException("Missing terrace dancer " + i);
            }
            Draw(show, settings.Star);
            for (int i = 0; i < frame.Length; i++)
                if (pixels[i] != frame[i]) throw new InvalidOperationException("Terrace changed on repaint");

            media.Playing = false;
            media.Paused = true;
            draw(9.1, 0);
            draw(10.1, 0);
            if (TerraceLooks() != original || Array.Exists(terrace.Dancers, d => d.Dancing))
                throw new InvalidOperationException("Terrace cast changed or kept dancing on pause");
            media.Paused = false;
            media.Playing = true;
            draw(10.2, 18.2);
            media.Title = "B";
            draw(10.3, 0);
            if (!show.SongEnded || TerraceLooks() != original || Array.Exists(terrace.Dancers, d => !d.Dancing))
                throw new InvalidOperationException("Gapless change interrupted the terrace cast");
            media.Playing = false;
            media.Ended = true;
            draw(11, 0);
            draw(23, 0);
            media.Ended = false;
            media.Playing = true;
            draw(24, 0);
            draw(28, 8);
            if (TerraceLooks() == original || saved != String.Join("\n", settings.Lines()))
                throw new InvalidOperationException("Terrace failed to refresh guests or modified the roster");

            group.Roles[2] = PerformanceMode.Acoustic;
            draw(29, 10);
            if (Array.Exists(terrace.Dancers, d => d.PlayingInstrument || !d.Dancing || d.Singing || d.DanceStyle != 0))
                throw new InvalidOperationException("Terrace guests stopped dancing with an instrumental quartet");
        }
    }
}
