using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;
using Windows.Media;

namespace Visualizer
{
    // A beat in the desktop mix cannot tell us which app or video produced it.
    // Require evidence tied to the current play before advancing the fan clock.
    internal sealed class FanCredit
    {
        private object lastPlay, rhythmTrack;
        private long lastSample, rhythmStart, lastBeat;
        private double tempo, lastVideoPosition;
        public string Status { get; private set; }

        private static bool MusicPlayer(string source)
        {
            const StringComparison match = StringComparison.OrdinalIgnoreCase;
            return source.Equals("Spotify.exe", match) || source.Equals("Spotify", match) ||
                source.Equals("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", match) ||
                source.Equals("iTunes.exe", match) || source.Equals("iTunes", match) ||
                source.Equals("AppleInc.iTunes_nzyj5cx40ttqa!iTunes", match) ||
                source.Equals("AppleMusic.exe", match) ||
                source.StartsWith("AppleInc.AppleMusicWin_nzyj5cx40ttqa!", match);
        }

        private static bool Browser(string source, string app)
        {
            const StringComparison match = StringComparison.OrdinalIgnoreCase;
            return source.Equals(app, match) || source.StartsWith(app + ".", match);
        }

        // Windows can report Firefox's installation ID instead of its executable.
        // Look up custom installs once, and never infer Firefox from hex alone.
        private static readonly Lazy<HashSet<string>> FirefoxIds = new Lazy<HashSet<string>>(ReadFirefoxIds);

        private static HashSet<string> ReadFirefoxIds()
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                "Firefox", "firefox.exe", "Mozilla.Firefox_n80bbvh6b1yt2!App",
                "308046B0AF4A39CB", "E7CF176E110C211B" // Default 64-bit and 32-bit installs
            };
            foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (var root = RegistryKey.OpenBaseKey(hive, view))
                    using (var key = root.OpenSubKey(@"Software\Mozilla\Firefox\TaskBarIDs"))
                    {
                        if (key == null) continue;
                        foreach (string name in key.GetValueNames())
                        {
                            var id = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                            ulong value;
                            if (id != null && id.Length <= 16 && UInt64.TryParse(id, NumberStyles.AllowHexSpecifier,
                                CultureInfo.InvariantCulture, out value) && value != 0) ids.Add(id);
                        }
                    }
                }
                catch (Exception) { /* Optional install information can be unavailable. */ }
            }
            return ids;
        }

        private static bool MatchesBrowser(string source, string browser)
        {
            switch (browser)
            {
                case "chrome": return Browser(source, "Chrome") || Browser(source, "Google.Chrome");
                case "edge": return Browser(source, "MSEdge");
                case "firefox": return FirefoxIds.Value.Contains(source);
                default: return false;
            }
        }

        private static bool Matches(MediaFrame player, YouTubeFrame video)
        {
            if (!video.Active || !video.Valid() || player.Title != video.Title) return false;
            if (!MatchesBrowser(player.Source, video.Browser)) return false;

            // Windows players can leave the position at the last seek. Compare
            // the reported time or its estimate at the current playback rate.
            return player.Duration > 0 && Math.Abs(video.Duration - player.Duration) <= 2 &&
                (Math.Abs(video.Position - player.Position) <= 4 ||
                 Math.Abs(video.Position - player.EstimatedPosition) <= 4);
        }

        private bool SteadyBeat(long now, object track, AudioFrame sound)
        {
            if (!(sound.BeatConfidence >= AudioAnalyzer.ReliableBeat && sound.Bpm > 0))
            {
                rhythmTrack = null;
                return false;
            }
            if (track != rhythmTrack || now - lastBeat > 1000 || Math.Abs(tempo - sound.Bpm) > tempo * 0.04)
            {
                rhythmTrack = track;
                rhythmStart = now;
                tempo = sound.Bpm;
            }
            lastBeat = now;
            return now - rhythmStart >= 10000;
        }

        public bool Tick(Progress profile, long now, MediaFrame player, AudioFrame sound,
            YouTubeFrame video, bool includeRhythm)
        {
            bool playing = player.Available && player.Playing && !player.Paused && !player.Ended;
            bool track = playing && player.MetadataValid && player.TrackKey != null;
            bool native = track && player.PlaybackType == MediaPlaybackType.Music &&
                !String.IsNullOrWhiteSpace(player.Artist) && MusicPlayer(player.Source);
            bool matched = track && Matches(player, video);
            bool song = matched && video.Evidence == "song";
            bool checkBeat = matched && video.Evidence == "category" && includeRhythm && sound.Active;
            if (!checkBeat) rhythmTrack = null;
            bool beat = checkBeat && SteadyBeat(now, player.TrackKey, sound);
            Status = !playing ? "Waiting for music" :
                !track ? "Fans paused · No track details" :
                !sound.Active ? "Fans paused · Waiting for sound" :
                native ? "Earning fans · Music player" :
                song ? "Earning fans · YouTube song" :
                beat ? "Earning fans · Music category + beat" :
                checkBeat ? "Fans paused · Checking for a steady beat" :
                "Fans paused · Music unconfirmed";

            if (!sound.Active || !(native || song || beat))
            {
                lastPlay = null;
                return profile.Tick(now, false);
            }

            // The animation runs much faster than the media poll. Only credit
            // intervals between distinct observations of the same playing track.
            if (lastPlay == player.TrackKey && (lastSample == player.SampleNumber ||
                (matched && video.Position == lastVideoPosition))) return false;
            if (lastPlay != player.TrackKey || (matched && video.Position < lastVideoPosition))
                profile.Tick(now, false);
            lastPlay = player.TrackKey;
            lastVideoPosition = video.Position;
            lastSample = player.SampleNumber;
            return profile.Tick(now, true);
        }
    }
}
