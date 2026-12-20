using System;
using System.Threading;
using MediaPlaybackType = Windows.Media.MediaPlaybackType;
using Playback = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Visualizer
{
    internal static class MediaTests
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Media controls: " + message);
        }

        public static void Run()
        {
            var frame = MediaFrame.Empty;
            Check(!frame.Available && !frame.Playing && !frame.Ended, "empty session");
            frame.SetTrack("  A Song  ", " 星空 ", "Various");
            Check(frame.Title == "A Song" && frame.Artist == "星空", "artist precedence");
            frame.SetTrack("Track 2", "  ", " Sample Band ");
            Check(frame.Artist == "Sample Band", "album artist fallback");
            frame.SetTrack(null, null, null);
            Check(frame.Title == "" && frame.Artist == "", "no stale labels");

            frame.SetPlayback(Playback.Playing, 10, 130, 15);
            Check(frame.Available && frame.Playing && !frame.Paused && !frame.Ended &&
                frame.Position == 5 && frame.Duration == 120, "offset timeline");
            frame.SetPlayback(Playback.Paused, 10, 130, 80);
            Check(frame.Paused && !frame.Ended && !frame.Playing, "ordinary pause");
            frame.SetPlayback(Playback.Paused, 10, 130, 129.6);
            Check(frame.Ended, "pause at end");
            frame.SetPlayback(Playback.Playing, 10, 130, 131);
            Check(frame.Position == 120 && !frame.Ended, "playing at endpoint");
            frame.SetPlayback(Playback.Paused, 0, 0, 45);
            Check(!frame.Ended && frame.Duration == 0, "unknown duration");
            frame.SetPlayback(Playback.Stopped, 10, 0, 0);
            Check(frame.Ended && frame.Position == 0 && frame.Duration == 0, "stop with reset timeline");
            frame.SetPlayback(Playback.Closed, 0, 0, 0);
            Check(frame.Ended && !frame.Playing, "close");

            Playback state;
            Func<string, Playback> read = s => s == "old" ? Playback.Paused : Playback.Playing;
            var sessions = new[] { "old", "new" };
            string selected = MediaSource.Select("old", () => sessions, read, out state);
            Check(selected == "new" && state == Playback.Playing, "skip paused session");
            selected = MediaSource.Select("current", () => sessions, read, out state);
            Check(selected == "current", "prefer active Windows selection");
            selected = MediaSource.Select("old", () => new[] { "old" }, read, out state);
            Check(selected == "old" && state == Playback.Paused, "preserve pause signal");
            selected = MediaSource.Select(null, () => sessions, read, out state);
            Check(selected == "new", "unselected player");
            selected = MediaSource.Select(null, () => new string[0], read, out state);
            Check(selected == null, "no player");
            Metadata();
            Controls();
        }

        private static void Metadata()
        {
            var frame = MediaFrame.Empty;
            frame.SetPlayback(Playback.Playing, 0, 120, 10);
            frame.CanPause = true;
            frame.IncludePlaybackType(MediaPlaybackType.Music);
            Check(!frame.MetadataValid && frame.Can(Transport.PlayPause), "type alone made labels valid");
            frame.SetTrack("Song", "Sample", null);
            Check(frame.MetadataValid && !frame.PlaybackType.HasValue, "missing type");
            frame.IncludePlaybackType(MediaPlaybackType.Unknown);
            Check(frame.PlaybackType == MediaPlaybackType.Unknown, "explicit unknown type");
            frame.IncludePlaybackType(MediaPlaybackType.Music);
            Check(frame.PlaybackType == MediaPlaybackType.Music, "playback type fallback");
            frame.IncludePlaybackType(MediaPlaybackType.Video);
            Check(frame.PlaybackType == MediaPlaybackType.Video, "player reported video");
            frame.SetTrack("Clip", null, null, MediaPlaybackType.Video);
            frame.IncludePlaybackType(MediaPlaybackType.Music);
            Check(frame.PlaybackType == MediaPlaybackType.Video, "track reported video");
            frame.SetTrack("Photo", null, null, MediaPlaybackType.Image);
            frame.IncludePlaybackType(MediaPlaybackType.Music);
            Check(frame.PlaybackType == MediaPlaybackType.Image, "non-music track");
            frame.SetTrack(" ", "Sample", null, MediaPlaybackType.Music);
            Check(!frame.MetadataValid, "blank title");
            frame.SetTrack("Song", "Sample", null, MediaPlaybackType.Music);
            frame.SetPlayback(Playback.Changing, 0, 0, 0);
            Check(!frame.MetadataValid, "session changing tracks");

            frame.SetPlayback(Playback.Playing, 0, 120, 10);
            frame.SetTrack("Song", "Sample", null, MediaPlaybackType.Music);
            var player = new Player { Frame = frame };
            using (var source = new MediaSource(player))
            {
                Check(SpinWait.SpinUntil(() => source.Read().MetadataValid, 2000), "first metadata sample");
                lock (player) // Simulate a player stalled on the next read.
                {
                    Check(SpinWait.SpinUntil(() => !source.Read().MetadataValid, 2000), "stale metadata retained");
                    Check(source.Read().Can(Transport.PlayPause), "label timeout disabled controls");
                }
                Check(SpinWait.SpinUntil(() => source.Read().MetadataValid, 2000), "metadata did not recover");
            }
        }

        // The real polling loop runs against these snapshots. No Windows media
        // session is opened, even if the test machine is playing a song.
        private sealed class Player : MediaSource.IPlayer
        {
            public MediaFrame Frame;
            public PlayerCommand Last;
            public int Calls;
            public bool Decline;

            public MediaFrame Read() { lock (this) return Frame; }
            public bool Send(PlayerCommand command)
            {
                Last = command;
                Calls++;
                if (Decline) return false;
                Frame.Position++;
                return true;
            }
        }

        private static void Dispatch(MediaFrame shown, Transport action, PlayerCommand command, bool decline = false)
        {
            var player = new Player { Frame = shown, Decline = decline };
            using (var source = new MediaSource(player))
            {
                Check(SpinWait.SpinUntil(() => source.Read().Available, 2000), "player did not connect");
                Check(source.Request(action, source.Read()), "button rejected " + command);
                if (action == Transport.Next)
                    Check(!source.Request(action, shown), "duplicate skip queued");
                Check(SpinWait.SpinUntil(() => source.Feedback != "Sending…", 2000), "worker did not finish");
                Check(player.Calls == 1 && player.Last == command, "wrong command or duplicate dispatch");
                Check((source.Feedback.Length > 0) == decline, "result feedback");
                if (!decline)
                    Check(SpinWait.SpinUntil(() => source.Read().Position > shown.Position, 2000), "no refresh");
            }
        }

        private static void Changed(MediaFrame shown, MediaFrame current)
        {
            var player = new Player { Frame = shown };
            using (var source = new MediaSource(player))
            {
                Check(SpinWait.SpinUntil(() => source.Read().Available, 2000), "initial track");
                // Change the underlying player while the UI still has the old
                // frame. The worker must validate again after the click.
                lock (player)
                {
                    player.Frame = current;
                    Check(source.Request(Transport.Next, shown), "expected a queued click");
                }
                Check(SpinWait.SpinUntil(() => source.Feedback != "Sending…", 2000), "stale click timed out");
                Check(source.Feedback.Length > 0 && player.Calls == 0, "stale command reached the player");
            }
        }

        private static void Controls()
        {
            var song = new MediaFrame { Available = true, Playing = true, Source = "Player", Title = "First",
                Position = 50, SessionKey = new object(), CanPrevious = true, CanNext = true,
                CanPlay = true, CanPause = true, CanToggle = true };
            Dispatch(song, Transport.Previous, PlayerCommand.Previous);
            Dispatch(song, Transport.Next, PlayerCommand.Next);
            Dispatch(song, Transport.PlayPause, PlayerCommand.Pause);
            Dispatch(song, Transport.PlayPause, PlayerCommand.Pause, true);
            var pause = song;
            pause.Playing = false;
            pause.Paused = true;
            Dispatch(pause, Transport.PlayPause, PlayerCommand.Play);
            pause.CanPlay = false;
            Dispatch(pause, Transport.PlayPause, PlayerCommand.Toggle);
            pause.CanToggle = false;
            Check(!pause.Can(Transport.PlayPause), "pause-only player cannot resume");

            var changed = song;
            changed.SessionKey = new object();
            Changed(song, changed);
            changed = song;
            changed.Title = "Second";
            Changed(song, changed);
            changed = song;
            changed.CanNext = false;
            Changed(song, changed);
            Changed(song, MediaFrame.Empty);
            using (var source = new MediaSource(new Player { Frame = changed }))
            {
                Check(SpinWait.SpinUntil(() => source.Read().Available, 2000), "disabled player");
                Check(!source.Request(Transport.Next, changed), "disabled skip");
                Check(!source.Request(Transport.Previous, MediaFrame.Empty), "missing session");
                changed.Title = "Old";
                Check(!source.Request(Transport.Previous, changed), "stale UI track");
            }
        }
    }
}
