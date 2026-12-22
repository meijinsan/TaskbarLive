using System;

namespace Visualizer
{
    internal static class InstrumentTimingTests
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Instrument timing: " + message);
        }

        private static AudioFrame Music(double beat, double bpm = 120)
        {
            return new AudioFrame { Active = true, Beats = beat, Bpm = bpm, Energy = 0.5, Vocals = 1 };
        }

        public static void Run()
        {
            foreach (var mode in new[] { PerformanceMode.Guitar, PerformanceMode.Drums,
                PerformanceMode.Acoustic, PerformanceMode.Banjo })
            {
                foreach (int bpm in new[] { 72, 90, 120, 160, 192 })
                foreach (double offset in new[] { 0.0, 0.011, 0.022 })
                    Contacts(mode, bpm, offset);
                Rotation(mode);
            }
            Drawings();
            InstrumentFinishTests.Run();
            Transitions();
            AutomaticLead();
            Console.WriteLine("PASS  Double-time strokes, solo rotation, fast contacts, pauses and track changes");
        }

        private static void AutomaticLead()
        {
            // The lead picks up a guitar after the dedicated player has
            // started a solo. The newcomer must not join or take that turn.
            var lead = new Performance { Mode = PerformanceMode.Auto, Skill = 6 };
            var group = new Roster { Count = 2 };
            group.Roles[1] = PerformanceMode.Guitar;
            var band = new Lineup();
            for (int frame = 0; frame <= 6 * 30; frame++)
            {
                var music = Music(frame / 15.0);
                music.Vocals = 0;
                music.BeatConfidence = 1;
                music.Instruments = new InstrumentScores { Guitar = 1 };
                lead.Update(frame / 30.0, music, MediaFrame.Empty);
                band.Bind(lead, group);
                if (frame >= 4 * 30)
                    Check(!lead.Soloing && band.Shows[1].Soloing, "Auto interrupted an ongoing solo");
            }
            Check(lead.PlayingGuitar && lead.StrokeRate == 2, "Auto guitar missed the double-time part");
        }

        private static void Contacts(PerformanceMode mode, int bpm, double offset)
        {
            var show = new Performance { Mode = mode, Skill = 6 };
            show.Update(0, Music(0, bpm), MediaFrame.Empty);
            int normal = 0, solo = 0;
            bool contact = false;
            for (int frame = 0; ; frame++)
            {
                double t = frame / 30.0 + offset, beat = t * bpm / 60;
                if (beat >= 12) break;
                show.Update(show.ArrivalLength + t, Music(beat, bpm), MediaFrame.Empty);
                if (beat < 5) continue;
                Check(show.StrokeRate == (beat < 8 ? 2 : 4), "wrong rate at " + bpm);
                Check(show.Pose.Count == (int)beat && show.Sound.Beats == beat, "body beat changed");
                if (show.Stroke.Frame == 0 && !contact)
                {
                    if (beat < 8) normal++;
                    else solo++;
                }
                contact = show.Stroke.Frame == 0;
            }
            Check(normal == 6 && solo == 16, mode + " missed a contact at " + bpm + " BPM");
        }

        private static void Rotation(PerformanceMode mode)
        {
            var group = new Roster { Count = 5 };
            var lead = new Performance { Mode = mode, Skill = 6 };
            var band = new Lineup();
            for (int i = 0; i < 5; i++) group.Roles[i] = mode;
            for (int frame = 0; frame < 80 * 8; frame++)
            {
                double beat = frame / 8.0;
                if (frame == 9 * 8) Array.Reverse(group.Order);
                if (frame == 25 * 8) group.Sync[1] = false;
                lead.Update(beat / 2, Music(beat + 43), MediaFrame.Empty);
                band.Bind(lead, group);
                for (int slot = 0; slot < 5; slot++)
                {
                    int id = group.Order[slot];
                    bool expected = beat >= 8 + 16 * id && beat < 14 + 16 * id;
                    Check(band.Shows[slot].Soloing == expected, "solo moved or overlapped for " + mode);
                    if (expected) Check(band.Shows[slot].Singing, "solo suppressed vocals");
                }
            }
        }

        private static void Drawings()
        {
            var idol = new Idol();
            using (var stage = new Stage())
            for (var role = PerformanceMode.Vocals; (int)role <= InstrumentModels.PartCount; role++)
            {
                // Use a normal-speed vocal drawing as the control. Pocket
                // Step intentionally moves inside a single body frame.
                var show = new Performance { Mode = role, Skill = 6, DanceStyle = (int)DanceRoutine.Twirl + 1 };
                show.Update(0, Music(0), MediaFrame.Empty);
                show.Update(show.ArrivalLength, Music(2 * show.ArrivalLength), MediaFrame.Empty);
                bool fast = role == PerformanceMode.Guitar || role == PerformanceMode.Drums ||
                    role == PerformanceMode.Acoustic || role == PerformanceMode.Banjo ||
                    role == PerformanceMode.DualLightsticks;
                foreach (int beat in new[] { 6, 8 })
                {
                    // Freeze the body drawing and wall clock. Only the hands
                    // of players with subdivided parts should change.
                    show.Update(beat / 2.0, Music(beat), MediaFrame.Empty);
                    int hit = stage.DancerHash(show, idol);
                    show.Update(beat / 2.0, Music(beat + 0.2), MediaFrame.Empty);
                    Check(show.Pose.Frame == 0 && (hit != stage.DancerHash(show, idol)) == fast,
                        "incorrect hand drawing in " + role);
                    Check(show.StrokeRate == (fast ? (beat == 6 ? 2 : 4) : 1), "unexpected speed in " + role);
                }
            }
        }

        private static void Transitions()
        {
            var show = new Performance { Mode = PerformanceMode.Drums, Skill = 6 };
            var media = new MediaFrame { Available = true, Playing = true, Title = "Track A" };
            show.Update(0, Music(0), media);
            show.Update(4, Music(8), media);
            Check(show.Soloing, "no opening solo");
            media.Playing = false;
            media.Paused = true;
            show.Update(4.3, new AudioFrame { Beats = 8 }, media);
            Check(!show.Soloing && show.StrokeRate == 1, "solo during pause");
            media.Playing = true;
            media.Paused = false;
            show.Update(9, Music(9), media);
            Check(show.Soloing, "lost the solo on resume");
            show.Update(11, Music(14, 180), media);
            Check(!show.Soloing, "tempo change extended a latched solo");
            show.Update(15, Music(24), media);
            Check(show.Soloing, "missing next solo");
            media.Title = "Track B";
            show.Update(15.5, Music(25), media);
            Check(show.SongEnded && show.StrokeRate == 2, "carried a solo across tracks");
            show.Update(19.5, Music(33), media);
            Check(show.Soloing, "new song did not restart the phrase");
        }
    }
}
