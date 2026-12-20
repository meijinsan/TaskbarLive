using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using MediaPlaybackType = Windows.Media.MediaPlaybackType;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Playback = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Visualizer
{
    internal enum Transport { Previous, PlayPause, Next }
    internal enum PlayerCommand { None, Previous, Play, Pause, Toggle, Next }

    internal struct MediaFrame
    {
        public bool Available, Playing, Paused, Ended;
        public bool CanPrevious, CanPlay, CanPause, CanToggle, CanNext;
        public bool MetadataValid;
        public MediaPlaybackType? PlaybackType;
        public string Source, Title, Artist;
        public double Position, Duration, EstimatedPosition;
        internal object SessionKey, TrackKey;
        internal long SampleNumber;

        public static readonly MediaFrame Empty = new MediaFrame {
            Source = String.Empty, Title = String.Empty, Artist = String.Empty
        };

        public bool Can(Transport action) { return Command(action) != PlayerCommand.None; }

        // Keep beat evidence local to one play even when the UI misses a
        // short intervening track, a seek back or an autoplay transition.
        internal void ObserveAfter(MediaFrame previous, bool continuous)
        {
            SampleNumber = previous.SampleNumber + 1;
            TrackKey = null;
            if (!Available || !MetadataValid || Ended || !(Playing || Paused) || SessionKey == null ||
                String.IsNullOrWhiteSpace(Source) || String.IsNullOrWhiteSpace(Title)) return;
            bool same = continuous && previous.TrackKey != null && previous.SessionKey == SessionKey &&
                Source == previous.Source && Title == previous.Title && Artist == previous.Artist &&
                PlaybackType == previous.PlaybackType && Math.Abs(Duration - previous.Duration) < 1 &&
                Position >= previous.Position - 1;
            TrackKey = same ? previous.TrackKey : new object();
        }

        internal PlayerCommand Command(Transport action)
        {
            if (!Available) return PlayerCommand.None;
            if (action == Transport.Previous && CanPrevious) return PlayerCommand.Previous;
            if (action == Transport.Next && CanNext) return PlayerCommand.Next;
            if (action == Transport.PlayPause)
            {
                // Prefer the explicit operation. Never retry a failed one as a toggle.
                if (Playing && CanPause) return PlayerCommand.Pause;
                if (!Playing && CanPlay) return PlayerCommand.Play;
                if (CanToggle) return PlayerCommand.Toggle;
            }
            return PlayerCommand.None;
        }

        public void SetTrack(string title, string artist, string albumArtist, MediaPlaybackType? type = null)
        {
            Title = (title ?? String.Empty).Trim();
            if (String.IsNullOrWhiteSpace(artist)) artist = albumArtist;
            Artist = (artist ?? String.Empty).Trim();
            PlaybackType = type;
            MetadataValid = Title.Length != 0;
        }

        // Either Windows property can identify a video, even when the player
        // advertises itself as a music app. Unknown is weaker than a named type.
        internal void IncludePlaybackType(MediaPlaybackType? player)
        {
            if (!player.HasValue || PlaybackType == MediaPlaybackType.Video) return;
            if (!PlaybackType.HasValue || PlaybackType == MediaPlaybackType.Unknown ||
                player == MediaPlaybackType.Video ||
                (PlaybackType == MediaPlaybackType.Music && player != MediaPlaybackType.Unknown))
                PlaybackType = player;
        }

        public void SetPlayback(Playback state, double start, double end, double position)
        {
            Available = true;
            Duration = Math.Max(0, end - start);
            Position = Math.Max(0, position - start);
            if (Duration > 0) Position = Math.Min(Position, Duration);
            EstimatedPosition = Position;
            Playing = state == Playback.Playing;
            Paused = state == Playback.Paused;
            if (state == Playback.Closed || state == Playback.Changing) MetadataValid = false;
            // Some players leave a completed song paused on its last frame.
            Ended = state == Playback.Stopped || state == Playback.Closed ||
                (Paused && Duration > 0 && Duration - Position <= Math.Min(1, Duration * 0.05));
        }
    }

    // Windows exposes the player's own labels and timeline. All calls stay on
    // a background thread so an unresponsive media app cannot stall animation.
    internal sealed class MediaSource : IDisposable
    {
        internal interface IPlayer
        {
            MediaFrame Read();
            bool Send(PlayerCommand command);
        }

        private readonly object gate = new object();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private const int TimeoutMs = 1000;
        private long metadataUntil;
        private MediaFrame latest = MediaFrame.Empty;
        private string status = "Checking media controls";
        private Transport? pending;
        private MediaFrame expected;
        private Transport previousAction;
        private long repeatAt, clearAt;
        private string feedback = "";
        private volatile bool stopping;

        public MediaSource() : this(null) { }

        internal MediaSource(IPlayer player)
        {
            var worker = new Thread(() => Poll(player)) { IsBackground = true, Name = "Media controls" };
            worker.Start();
        }

        public MediaFrame Read()
        {
            lock (gate)
            {
                var frame = latest;
                // The previous song must not keep qualifying while a Windows
                // query stalls. Keep its playback controls usable independently.
                if (!frame.Available || clock.ElapsedMilliseconds >= metadataUntil) frame.MetadataValid = false;
                return frame;
            }
        }
        public string Status { get { lock (gate) return status; } }
        public string Feedback
        {
            get
            {
                lock (gate) return pending.HasValue ? "Sending…" : clock.ElapsedMilliseconds < clearAt ? feedback : "";
            }
        }

        internal static string Validate(Transport action, MediaFrame shown, MediaFrame current)
        {
            if (!shown.Available || !current.Available) return "No player";
            if (shown.SessionKey == null || shown.SessionKey != current.SessionKey || shown.Source != current.Source ||
                shown.Title != current.Title || shown.Artist != current.Artist || shown.Playing != current.Playing ||
                shown.Paused != current.Paused || shown.Ended != current.Ended || current.Position < shown.Position - 2)
                return "Playback changed";
            return shown.Can(action) && current.Can(action) ? "" : "Control unavailable";
        }

        // Retain one intent, including the exact session and track the user saw.
        // Wake the worker even when it is between regular playback polls.
        public bool Request(Transport action, MediaFrame shown)
        {
            lock (gate)
            {
                if (stopping || pending.HasValue) return false;
                string error = Validate(action, shown, latest);
                if (error != "") { Finish(error); return false; }
                if (action == previousAction && clock.ElapsedMilliseconds < repeatAt) return false;
                pending = action;
                expected = shown;
                Monitor.Pulse(gate);
                return true;
            }
        }

        private void Finish(string message)
        {
            pending = null;
            expected = MediaFrame.Empty;
            feedback = message;
            clearAt = clock.ElapsedMilliseconds + 2200;
        }

        private void Publish(MediaFrame frame, string message, int interval, long sampledAt = 0)
        {
            lock (gate)
            {
                if (stopping) return;
                frame.ObserveAfter(latest, clock.ElapsedMilliseconds < metadataUntil);
                latest = frame;
                metadataUntil = sampledAt + TimeoutMs;
                status = message;
                if (!frame.Available && pending.HasValue) Finish("Player unavailable");
                if (!pending.HasValue) Monitor.Wait(gate, interval);
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                stopping = true;
                latest = MediaFrame.Empty;
                Finish("");
                Monitor.Pulse(gate);
            }
        }

        private void Poll(IPlayer player)
        {
            while (!stopping)
            {
                try { Watch(player ?? new WindowsPlayer()); }
                catch (UnauthorizedAccessException)
                {
                    Publish(MediaFrame.Empty, "Media access denied", 15000);
                }
                catch (Exception)
                {
                    // A player can disappear during a read. Reconnect and
                    // let loopback drive the performance in the meantime.
                    Publish(MediaFrame.Empty, "Media controls unavailable", 3000);
                }
            }
        }

        private void Watch(IPlayer player)
        {
            while (!stopping)
            {
                // Take the request before polling. A click during an in-flight
                // poll must receive another fresh check before it is dispatched.
                Transport? action;
                MediaFrame target;
                lock (gate) { action = pending; target = expected; }
                long sampledAt = clock.ElapsedMilliseconds;
                MediaFrame frame = player.Read();
                if (stopping) return;
                if (action.HasValue)
                {
                    string error = Validate(action.Value, target, frame);
                    if (error == "")
                    {
                        try
                        {
                            if (!player.Send(frame.Command(action.Value))) error = "Player declined";
                        }
                        catch (Exception) { error = "Player unavailable"; }
                    }
                    lock (gate)
                    {
                        if (stopping) return;
                        previousAction = action.Value;
                        if (error == "" && action != Transport.PlayPause) latest.TrackKey = null;
                        repeatAt = clock.ElapsedMilliseconds + (action.Value == Transport.PlayPause ? 200 : 550);
                        Finish(error);
                    }
                    continue; // Read the result immediately, without retrying a command.
                }
                string message = !frame.Available ? "No media session" :
                    frame.Playing ? "Playing" : frame.Ended ? "Stopped" :
                    frame.Paused ? "Paused" : "Media session idle";
                Publish(frame, message, frame.Available ? 400 : 750, sampledAt);
            }
        }

        // The session chosen for the keyboard's play button may be paused
        // while another app is playing. Read labels only for the winner.
        internal static T Select<T>(T current, Func<IEnumerable<T>> sessions,
            Func<T, Playback> playback, out Playback state) where T : class
        {
            state = current == null ? Playback.Closed : playback(current);
            if (state == Playback.Playing) return current;
            foreach (T candidate in sessions())
            {
                if (candidate == current || playback(candidate) != Playback.Playing) continue;
                state = Playback.Playing;
                return candidate;
            }
            return current;
        }

        private sealed class WindowsPlayer : IPlayer
        {
            private readonly Manager manager = Complete(Manager.RequestAsync());
            private Session session;
            private object key;

            private Session Selected()
            {
                Playback state;
                return Select(manager.GetCurrentSession(), manager.GetSessions,
                    s => s.GetPlaybackInfo().PlaybackStatus, out state);
            }

            public MediaFrame Read()
            {
                Session selected = Selected();
                // Two tabs of the same browser can have identical app IDs and
                // track labels. Keep the native object on this thread only.
                if (selected != session) { session = selected; key = new object(); }
                if (session == null) return MediaFrame.Empty;
                var frame = Sample(session);
                frame.SessionKey = key;
                return frame;
            }

            public bool Send(PlayerCommand command)
            {
                // The selected session may have changed during the async label read.
                if (session == null || session != Selected()) return false;
                switch (command)
                {
                    case PlayerCommand.Previous: return Complete(session.TrySkipPreviousAsync());
                    case PlayerCommand.Play: return Complete(session.TryPlayAsync());
                    case PlayerCommand.Pause: return Complete(session.TryPauseAsync());
                    case PlayerCommand.Toggle: return Complete(session.TryTogglePlayPauseAsync());
                    case PlayerCommand.Next: return Complete(session.TrySkipNextAsync());
                    default: return false;
                }
            }
        }

        private static MediaFrame Sample(Session session)
        {
            MediaFrame frame = MediaFrame.Empty;
            frame.Source = session.SourceAppUserModelId ?? String.Empty;
            try
            {
                var track = Complete(session.TryGetMediaPropertiesAsync());
                if (track != null) frame.SetTrack(track.Title, track.Artist, track.AlbumArtist, track.PlaybackType);
            }
            catch (Exception)
            {
                // Missing labels still leave usable pause and stop signals.
            }
            var time = session.GetTimelineProperties();
            var info = session.GetPlaybackInfo();
            frame.IncludePlaybackType(info.PlaybackType);
            Playback state = info.PlaybackStatus;
            if (time == null) frame.SetPlayback(state, 0, 0, 0);
            else frame.SetPlayback(state, time.StartTime.TotalSeconds,
                time.EndTime.TotalSeconds, time.Position.TotalSeconds);
            if (time != null && frame.Playing && frame.Duration > 0)
            {
                double age = (DateTimeOffset.UtcNow - time.LastUpdatedTime).TotalSeconds;
                if (age > 0 && age < frame.Duration)
                    frame.EstimatedPosition += age * (info.PlaybackRate ?? 1);
            }
            var controls = info.Controls;
            if (controls != null && state != Playback.Closed && state != Playback.Changing)
            {
                frame.CanPrevious = controls.IsPreviousEnabled;
                frame.CanPlay = controls.IsPlayEnabled;
                frame.CanPause = controls.IsPauseEnabled;
                frame.CanToggle = controls.IsPlayPauseToggleEnabled;
                frame.CanNext = controls.IsNextEnabled;
            }
            return frame;
        }

        // Use WinRT's completion callback directly with the split WinMetadata
        // files included in Windows. This avoids requiring a separate SDK.
        private static T Complete<T>(IAsyncOperation<T> operation)
        {
            var done = new TaskCompletionSource<bool>();
            operation.Completed = (op, state) => done.TrySetResult(true);
            if (!done.Task.Wait(TimeoutMs))
            {
                operation.Cancel();
                throw new TimeoutException();
            }
            try { return operation.GetResults(); }
            finally { operation.Close(); }
        }
    }
}
