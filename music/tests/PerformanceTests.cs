using System;

namespace Visualizer
{
    internal static class PerformanceTests
    {
        private static readonly AudioFrame Music = new AudioFrame { Active = true, Beats = 8, Bpm = 120 };
        private static readonly AudioFrame Quiet = new AudioFrame();

        public static void Run()
        {
            PauseAndStop();
            Gapless();
            BetweenSongs();
            Routes();
            Silence();
            PauseMotion();
            LullReactions();
            Deadline();
            InterruptedArrival();
            Rehearsal();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Performance: " + message);
        }

        private static MediaFrame Song(string title)
        {
            return new MediaFrame { Available = true, Playing = true, Source = "Player",
                Title = title, Artist = "Sample", Position = 4, Duration = 120 };
        }

        private static Performance Start(MediaFrame media)
        {
            var show = new Performance();
            show.Update(0, Quiet, media);
            Check(show.State == Act.Empty && !show.Lingering, "metadata alone started a show");
            show.Update(0.1, Music, media);
            Check(show.State == Act.Entrance && show.Entrance == 0, "missed entrance");
            show.Update(1.5, Music, media);
            Check(show.Entrance > 0 && show.Entrance < 1 && !show.Dancing, "entrance motion");
            show.Update(2.5, Music, media);
            Check(show.Dancing && show.Sound.Beats == Music.Beats, "dance lost the audio clock");
            return show;
        }

        private static void PauseAndStop()
        {
            var song = Song("One");
            var show = Start(song);
            var paused = song;
            paused.Playing = false;
            paused.Paused = true;
            show.Update(3, Quiet, paused);
            show.Update(7, Quiet, paused);
            Check(show.State == Act.Pause && !show.Dancing && !show.SongEnded && show.Applause == 0,
                "pause ended the performance");

            // Windows can resume the session before loopback has accumulated
            // enough samples to distinguish playback from a notification.
            show.Update(7.1, Quiet, song);
            show.Update(7.5, Music, song);
            Check(show.Dancing, "resuming after a short pause restarted or ended the show");
            paused.Ended = true;
            show.Update(16, Quiet, paused);
            Check(show.State == Act.Bow && show.SongEnded, "a pause at the last frame should finish the song");
            show.Update(16.8, Quiet, paused);
            Check(show.Bow > 0.95 && !show.Dancing && !show.SongEnded && show.Applause == 1, "bow is missing");
            show.Update(17.7, Quiet, paused);
            Check(show.State == Act.Break && show.Applause > 0 && show.Applause < 1, "applause did not fade");
            show.Update(18.4, Quiet, paused);
            Check(show.Applause == 0 && show.State == Act.Break, "audience did not settle");
            show.Update(23.99, Quiet, paused);
            Check(show.State == Act.Break && show.Departure == 0, "left before the grace period elapsed");
            show.Update(24.7, Quiet, paused);
            Check(show.State == Act.Exit && show.Departure > 0 && show.Departure < 1, "departure motion");
            show.Update(24 + show.ExitLength + 0.1, Quiet, paused);
            Check(show.State == Act.Empty, "the stage should clear after a bow");

            var stopped = song;
            stopped.Playing = false;
            stopped.Ended = true;
            show = Start(song);
            show.Update(3, Music, stopped);
            Check(show.State == Act.Bow, "explicit stop with a trailing audio buffer");
            show.Update(3.2, Music, stopped);
            Check(show.State == Act.Bow && !show.SongEnded, "lingering buffer restarted the song");
            show.Update(3.6, Music, stopped);
            Check(show.Dancing && !show.SongEnded, "stale stop blocked continuing music");

            paused.Ended = false;
            show = Start(song);
            show.Update(3, Quiet, paused);
            show.Update(50, Quiet, paused);
            Check(show.State == Act.Empty && show.Lingering, "abandoned pause left performers on stage");
        }

        private static void Gapless()
        {
            var show = Start(Song("One"));
            var next = Song("Two");
            show.Update(3, Music, next);
            Check(show.Dancing && show.SongEnded && show.Departure == 0 && show.Entrance == 1,
                "title change interrupted playback");
            show.Update(4, Music, next);
            Check(show.Dancing && !show.SongEnded && show.Applause > 0.95, "gapless cheering");
            show.Update(5, Music, next);
            show.Update(5.1, Music, next);
            show.Update(6.5, Music, next);
            Check(show.Dancing && show.Applause == 0, "cheering did not return to the beat");
            next.Source = "Second player";
            show.Update(7, Music, next);
            Check(show.SongEnded && show.Dancing, "switching players with identical labels");

            var unnamed = Song("");
            show = Start(unnamed);
            unnamed.Position = 119.6;
            show.Update(3, Music, unnamed);
            unnamed.Position = 0.3;
            show.Update(3.5, Music, unnamed);
            Check(show.SongEnded && show.Dancing, "repeat with a timeline and no title");

            var song = Song("One");
            song.Position = 119.6;
            show = Start(song);
            song.Position = song.Duration = 0;
            song.Title = "";
            show.Update(3, Music, song);
            Check(show.Dancing && !show.SongEnded, "temporarily missing details looked like a new song");
            show.Update(3.5, Music, Song("Two"));
            Check(show.Dancing && show.SongEnded, "lost title change after a missing sample");

            show = Start(MediaFrame.Empty);
            show.Update(3, Music, Song("One"));
            Check(show.Dancing && !show.SongEnded, "late metadata interrupted the first track");
            show.Update(3.5, Music, Song("Two"));
            Check(show.Dancing && show.SongEnded, "late metadata never attached to the first track");
        }

        private static MediaFrame Stopped()
        {
            var stop = Song("One");
            stop.Playing = false;
            stop.Ended = true;
            return stop;
        }

        private static void BetweenSongs()
        {
            foreach (double gap in new[] { 0.4, 1.1, 2.6, 4.95, 7.99 })
            {
                var show = Start(Song("One"));
                show.Update(3, Quiet, Stopped());
                var next = Song("Two");
                show.Update(3 + gap - 0.1, Quiet, next);
                Check(!show.Dancing && !show.SongEnded && show.Departure == 0, "metadata restarted the dance");
                show.Update(3 + gap, Music, next);
                Check(show.Dancing && !show.SongEnded && show.Route == StageRoute.Wing &&
                    show.NextRoute == StageRoute.Lift, "interrupted handoff after " + gap + " seconds");
                Check((show.Applause > 0) == (gap < 2.3), "handoff reset the applause");
            }

            var waiting = Start(Song("One"));
            waiting.Update(3, Quiet, Song("Two"));
            Check(waiting.SongEnded && !waiting.Dancing, "silent title change");
            waiting.Update(5, Quiet, MediaFrame.Empty);
            waiting.Update(6, Music, MediaFrame.Empty);
            Check(waiting.Dancing && !waiting.SongEnded, "missing session blocked the next song");

            var untagged = Start(MediaFrame.Empty);
            untagged.Update(5.2, Quiet, MediaFrame.Empty);
            untagged.Update(7.3, Music, MediaFrame.Empty);
            Check(untagged.Dancing && !untagged.SongEnded, "silence-only handoff");
        }

        private static void Routes()
        {
            int side = 1;
            var show = new Performance(firstExitSide: side) { Mode = PerformanceMode.Guitar, Skill = 1 };
            var member = new Performance();
            double t = 0;
            foreach (var route in new[] { StageRoute.Wing, StageRoute.Lift, StageRoute.Rear, StageRoute.Wing })
            {
                show.Update(t, Music, Song("One"));
                Check(show.Route == route && show.State == Act.Entrance && !show.SideStairs &&
                    show.ExitSide == side, "wrong entrance or next staircase");
                show.Update(t + 2, Music, Song("One"));
                show.Update(t + 3, Music, Song("Two"));
                Check(show.Dancing && show.PlayingGuitar && show.Route == route, "pinned part or route dropped");
                show.Update(t + 4, Quiet, Stopped());
                show.Update(t + 13.2, Quiet, Stopped());
                member.Follow(show, PerformanceMode.Drums, 0);
                Check(show.State == Act.Exit && show.SideStairs && show.ExitSide == side && show.PlayingGuitar &&
                    member.SideStairs && member.ExitSide == side, "wrong exit");
                double on = 1 - show.Departure;
                show.Update(t + 13.2, Music, Song("Three"));
                member.Follow(show, PerformanceMode.Drums, 0);
                Check(Math.Abs(show.StagePosition - on) < 0.0001 && show.Route == route &&
                    show.ReturningCrowd && Math.Abs(show.CrowdPosition - on) < 0.0001 &&
                    show.SideStairs && show.ExitSide == side && member.SideStairs && member.ExitSide == side &&
                    member.StagePosition == show.StagePosition, "late return jumped");
                show.Update(t + 16, Music, Song("Three"));
                Check(show.Dancing && show.PlayingGuitar && !show.SideStairs, "late return never finished");
                show.Update(t + 17, Quiet, Stopped());
                show.Update(t + 27, Quiet, Stopped());
                Check(show.SideStairs && show.ExitSide == side, "turnaround spent a stair choice");
                show.Update(t + 25 + show.ExitLength, Quiet, Stopped());
                Check(show.State == Act.Empty && show.Lingering && !show.PlayingInstrument &&
                    !show.SideStairs, "failed to clear stage");
                side = -side;
                t += 30;
            }
        }

        private static void Silence()
        {
            var stale = Song("Unrelated");
            stale.Paused = true;
            stale.Playing = false;
            foreach (var media in new[] { MediaFrame.Empty, stale })
            {
                var show = Start(media);
                Check(show.Dancing, "untagged audio blocked by a stale paused session");
                show.Update(4.5, Quiet, media);
                Check(show.State == Act.Live && !show.Dancing, "brief rest ended untagged playback");
                show.Update(4.8, Music, media);
                Check(show.Dancing, "rest interrupted the dance");
                show.Update(8, Quiet, media);
                Check(!show.SongEnded && show.State == Act.Live, "three seconds of quiet triggered a bow");
                show.Update(10.6, Quiet, media);
                Check(show.State == Act.Bow, "silence did not end untagged playback");
            }
            var song = Song("One");
            var tagged = Start(song);
            tagged.Update(6, Quiet, song);
            Check(tagged.State == Act.Live, "short break inside a known song");
            tagged.Update(8.5, Quiet, song);
            Check(tagged.State == Act.Bow, "stale playing flag held the stage forever");
        }

        private static void PauseMotion()
        {
            var first = Song("One");
            first.SessionKey = new object();
            var hold = first;
            hold.Paused = true;
            hold.Playing = false;
            foreach (var quiet in new[] { hold, MediaFrame.Empty, first })
            {
                var show = Start(first);
                var member = new Performance();
                var same = first;
                if (!quiet.Playing) same.SessionKey = new object();
                double previous = show.SceneBeat, strength = show.Motion;
                for (int frame = 0; frame <= 165; frame++)
                {
                    bool active = (frame >= 90 && frame < 114) || frame >= 121;
                    var playing = Music;
                    playing.Beats = (frame - 90) / 15.0;
                    playing.Pulse = 1;
                    show.Update(2.5 + frame / 30.0, active ? playing : Quiet, active ? same : quiet);
                    member.Follow(show, PerformanceMode.Piano, 0);
                    Check(!show.SongEnded && !show.ChangeOutfits && show.Applause == 0, "pause started another song");
                    Check(show.SceneBeat >= previous && show.SceneBeat - previous < 0.09, "clock skipped on pause");
                    Check(Math.Abs(show.Motion - strength) <= 0.101, "motion snapped");
                    Check(member.Motion == show.Motion && member.SceneBeat == show.SceneBeat, "band split");
                    if (frame == 85) Check(show.Motion == 0 && show.ScenePulse == 0, "never settled");
                    if (frame == 165) Check(show.Motion == 1 && show.Dancing, "never resumed");
                    previous = show.SceneBeat;
                    strength = show.Motion;
                }
            }
        }

        private static void LullReactions()
        {
            var song = Song("One");
            var paused = song;
            paused.Playing = false;
            paused.Paused = true;
            var show = Start(song);
            show.Skill = 6;
            var drummer = new Performance();
            show.Update(3, Quiet, paused);
            Check(show.Lull == 0, "pause snapped to waving");
            show.Update(3.4, Quiet, paused);
            Check(show.Lull > 0 && show.Lull < 1, "pause did not ease in");
            show.Update(4, Quiet, paused);
            drummer.Follow(show, PerformanceMode.Drums, 0);
            Check(show.LullCheer == .5 && drummer.Lull == 1 && !drummer.Dancing &&
                !drummer.Singing && drummer.Part == PerformanceMode.Drums, "paused band");
            double frozen = show.StageBeat;
            show.Update(5, Quiet, paused);
            Check(show.StageBeat == frozen && !show.SongEnded && !show.ChangeOutfits &&
                show.Applause == 0, "wave advanced the song or triggered full applause");
            show.Update(5.1, Music, song);
            Check(show.Dancing && show.Lull > 0 && show.Lull < 1, "abrupt resume");
            show.Update(5.5, Music, song);
            Check(show.Lull == 0 && show.Applause == 0, "wave outlasted dance pickup");

            var rest = Start(MediaFrame.Empty);
            rest.Update(3.25, Quiet, MediaFrame.Empty);
            Check(rest.Dancing && rest.Lull == 0, "brief musical rest triggered a greeting");
            rest.Update(4.5, Quiet, MediaFrame.Empty);
            Check(rest.LullCheer == .5 && !rest.SongEnded, "untagged gap lacked a quiet cheer");

            show = Start(song);
            show.Update(3, Quiet, paused);
            for (int tick = 1; tick <= 240; tick++)
            {
                show.Update(3 + tick / 30.0, Quiet, paused);
                Check(show.Applause == 0 && show.LullCheer <= .5, "held pause drew an ovation");
                if (show.Bow > .1) Check(show.Lull == 0, "still waving during a bow");
            }
            Check(show.State == Act.Exit && show.Lull == 0, "held pause changed the exit deadline");

            show = Start(song);
            show.Update(3, Quiet, paused);
            show.Update(4, Quiet, paused);
            show.Update(4.1, Quiet, Stopped());
            show.Update(4.6, Quiet, Stopped());
            Check(show.Lull == 0 && show.Applause == 1 && show.State == Act.Bow, "missing full farewell");
            show.Update(7.5, Quiet, Stopped());
            Check(show.Applause == 0 && show.LullCheer == .5, "no greeting while waiting between songs");
        }

        private static void Deadline()
        {
            var paused = Song("One");
            paused.Playing = false;
            paused.Paused = true;
            foreach (var state in new[] { paused, Stopped(), Song("One"), MediaFrame.Empty })
            {
                var show = Start(state.Available ? Song("One") : MediaFrame.Empty);
                show.Update(3, Music, state.Available ? Song("One") : MediaFrame.Empty);
                show.Update(3, Quiet, state);
                show.Update(8.8, Quiet, state);
                show.Update(10.999, Quiet, state);
                Check(show.State == Act.Break && show.StagePosition == 1, "premature exit");
                show.Update(11, Quiet, state);
                Check(show.State == Act.Exit && show.Departure == 0, "missed eight-second deadline");
                double mark = 1;
                for (int i = 1; i < show.ExitLength * 30; i++)
                {
                    show.Update(11 + i / 30.0, Quiet, state);
                    Check(show.StagePosition < mark && show.StagePosition >= mark - 0.022, "uneven departure");
                    mark = show.StagePosition;
                }
                show.Update(11 + show.ExitLength + 0.01, Quiet, state);
                Check(show.Lingering && show.State == Act.Empty, "did not finish the stair descent");
                show.Update(60, Quiet, Song("Two"));
                Check(show.Lingering && show.State == Act.Empty && !show.Dancing && show.Applause == 0,
                    "idle fans disappeared or metadata alone brought back the show");
                show.Update(61, Music, Song("Two"));
                Check(show.State == Act.Entrance && !show.Lingering && show.ReturningCrowd &&
                    show.CrowdPosition == 0, "idle fans did not rejoin the audience");
            }
            var late = Start(Song("One"));
            late.Update(3, Quiet, Song("One"));
            late.Update(7, Quiet, Stopped());
            late.Update(10.5, Quiet, Stopped());
            Check(late.State == Act.Exit, "late stop extended silence");
        }

        private static void InterruptedArrival()
        {
            foreach (StageRoute route in Enum.GetValues(typeof(StageRoute)))
            {
                var lead = new Performance(route);
                var member = new Performance();
                lead.Update(0, Music, Song("One"));
                double mark = 0;
                for (int i = 1; i <= 66; i++)
                {
                    bool shortStop = i >= 10 && i < 28;
                    lead.Update(i / 30.0, shortStop ? Quiet : Music, shortStop ? Stopped() : Song("One"));
                    member.Follow(lead, PerformanceMode.Guitar, 0);
                    Check(lead.StagePosition >= mark && lead.StagePosition < mark + 0.024 &&
                        member.StagePosition == lead.StagePosition && member.Route == route, "arrival jumped");
                    mark = lead.StagePosition;
                }
                Check(mark == 1 && lead.Dancing, "interrupted arrival never finished");
            }
        }

        private static void Rehearsal()
        {
            var show = new Performance();
            var sequence = new[] { Act.Entrance, Act.Live, Act.Bow, Act.Break, Act.Exit, Act.Empty };
            int changes = 0;
            for (int frame = 0; frame <= 24 * 30; frame++)
            {
                var before = show.State;
                show.Rehearse(frame / 30.0);
                if (show.State == before) continue;
                Check(changes < sequence.Length && show.State == sequence[changes], "rehearsal order");
                changes++;
            }
            Check(changes == sequence.Length, "rehearsal left performers on stage");
        }
    }
}
