using System;
using Windows.Media;

namespace Visualizer
{
    internal static class FanCreditTests
    {
        private static readonly AudioFrame Beat = new AudioFrame { Active = true, Bpm = 120, BeatConfidence = 0.9 };
        private static readonly AudioFrame Voice = new AudioFrame { Active = true, Bpm = 120 };
        private static readonly YouTubeFrame None = new YouTubeFrame();

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Fan credit: " + reason);
        }

        private static MediaFrame Track(string source, MediaPlaybackType? type)
        {
            var frame = new MediaFrame { Available = true, Playing = true, SessionKey = new object(),
                Position = 12, EstimatedPosition = 12, Duration = 180, Source = source };
            frame.SetTrack("First light", "Sample", null, type);
            return frame;
        }

        private static YouTubeFrame Video(string evidence)
        {
            return new YouTubeFrame { Active = true, Title = "First light", Browser = "chrome",
                Duration = 180.2, Position = 13, Evidence = evidence };
        }

        private sealed class Playback
        {
            private readonly FanCredit gate = new FanCredit();
            public readonly Progress Profile = new Progress();
            private MediaFrame previous;
            private long now;

            public void Step(MediaFrame player, AudioFrame sound, YouTubeFrame video, int samples, bool rhythm = true)
            {
                for (int i = 0; i < samples; i++)
                {
                    player.ObserveAfter(previous, true);
                    gate.Tick(Profile, now, player, sound, video, rhythm);
                    previous = player;
                    now += 400;
                    player.Position += 0.4;
                    player.EstimatedPosition += 0.4;
                    video.Position += 0.4;
                }
            }
        }

        private static void Firefox()
        {
            var song = Video("song");
            song.Browser = "firefox";
            foreach (string id in new[] { "Firefox", "FIREFOX.EXE", "308046B0AF4A39CB",
                "e7cf176e110c211b", "Mozilla.Firefox_n80bbvh6b1yt2!App" })
            {
                var p = new Playback();
                p.Step(Track(id, MediaPlaybackType.Video), Voice, song, 151);
                Check(p.Profile.Fans == 250, "Firefox song " + id);
            }

            var blocked = new Playback();
            foreach (string id in new[] { "Chrome", "MSEdge", "FakeFirefox.exe", "Firefox.other",
                "ABCDEF0123456789", "308046B0AF4A39CB;PrivateBrowsingAUMID", "Mozilla.Firefox_other!App" })
                blocked.Step(Track(id, MediaPlaybackType.Music), Beat, song, 10);
            var browser = Track("308046B0AF4A39CB", MediaPlaybackType.Music);
            blocked.Step(browser, Beat, None, 10);
            blocked.Step(browser, Beat, Video("song"), 10);
            var category = song;
            category.Evidence = "category";
            blocked.Step(browser, Beat, category, 20);
            browser.Duration = 0;
            blocked.Step(browser, Beat, song, 10);
            browser.Duration = 180;
            browser.Position = browser.EstimatedPosition = 50;
            blocked.Step(browser, Beat, song, 10);
            Check(!blocked.Profile.Dirty, "Firefox accepted unrelated, unconfirmed or mistimed playback");
        }

        public static void Run()
        {
            Firefox();
            var chrome = Track("chrome.exe", MediaPlaybackType.Music);
            var confirmed = Video("song");
            var category = Video("category");
            var p = new Playback();
            p.Step(MediaFrame.Empty, Beat, None, 150);
            p.Step(chrome, Beat, None, 150);
            p.Step(Track("FakeSpotify.exe", MediaPlaybackType.Music), Beat, None, 150);
            p.Step(Track("iTunes.exe", MediaPlaybackType.Video), Beat, None, 10);
            p.Step(Track("Spotify.exe", null), Beat, None, 10);
            p.Step(chrome, Voice, category, 150);
            p.Step(chrome, Beat, category, 150, false);
            Check(!p.Profile.Dirty, "sound, type, category or BPM alone earned fans");

            foreach (string source in new[] { "Spotify.exe", "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify",
                "AppleMusic.exe", "AppleInc.AppleMusicWin_nzyj5cx40ttqa!App", "iTunes.exe" })
            {
                var native = Track(source, MediaPlaybackType.Music);
                var n = new Playback();
                n.Step(native, Voice, None, 151);
                Check(n.Profile.Fans == 250, "native song " + source);
                n.Step(native, new AudioFrame(), None, 30);
                native.MetadataValid = false;
                n.Step(native, Beat, None, 30);
                native.MetadataValid = true;
                native.Playing = false;
                native.Paused = true;
                n.Step(native, Beat, None, 30);
                Check(n.Profile.Fans == 250, "silent, stale or paused native player");
            }

            var mismatches = new[] { chrome, chrome, chrome, chrome, chrome, chrome, chrome };
            mismatches[0].Source = "MSEdge";
            mismatches[1].Title = "Tutorial";
            mismatches[2].Duration = 215;
            mismatches[3].Position = mismatches[3].EstimatedPosition = 32;
            mismatches[4].Ended = true;
            mismatches[5].SessionKey = null;
            mismatches[6].MetadataValid = false;
            foreach (var mismatch in mismatches) p.Step(mismatch, Beat, confirmed, 10);
            Check(!p.Profile.Dirty, "mismatched, stale or incomplete YouTube confirmation");
            var edge = confirmed;
            edge.Browser = "edge";
            p.Step(Track("MSEdge", MediaPlaybackType.Video), Voice, edge, 151);
            Check(p.Profile.Fans == 250, "quiet-tempo official music video");
            var ordinary = chrome;
            ordinary.Title = "Tutorial";
            p.Step(ordinary, Beat, confirmed, 5);
            p.Step(ordinary, Beat, None, 150);
            Check(p.Profile.Fans == 250, "autoplay video with the same beat");

            // Beat evidence must be continuous and cannot transfer between tabs.
            p = new Playback();
            p.Step(chrome, Beat, category, 23);
            chrome.SessionKey = new object();
            p.Step(chrome, Beat, category, 23);
            p.Step(chrome, Voice, category, 2);
            p.Step(chrome, Beat, category, 23);
            var faster = Beat;
            faster.Bpm = 160;
            p.Step(chrome, faster, category, 26);
            Check(!p.Profile.Dirty, "premature credit including the 10 s observation interval");
            chrome.Position += 10.4;
            category.Position += 10.4;
            p.Step(chrome, faster, category, 150);
            Check(p.Profile.Fans == 250, "stable Music upload did not earn a full minute");
            p.Step(chrome, faster, None, 30);
            p.Step(chrome, faster, category, 20);
            Check(p.Profile.Fans == 250, "expired signal retained rhythm history");

            var gate = new FanCredit();
            var profile = new Progress();
            chrome = Track("chrome.exe", MediaPlaybackType.Video);
            chrome.ObserveAfter(MediaFrame.Empty, false);
            for (int i = 0; i < 100; i++)
                gate.Tick(profile, i * 30, chrome, Beat, confirmed, true);
            Check(!profile.Dirty, "same media poll reused across animation ticks");
            for (int i = 1; i <= 5; i++)
            {
                chrome.ObserveAfter(chrome, true);
                gate.Tick(profile, 3000 + i * 400, chrome, Beat, confirmed, true);
            }
            Check(!profile.Dirty, "stalled player earned fans");
            var replay = chrome;
            replay.Position = 0;
            replay.ObserveAfter(chrome, true);
            Check(replay.TrackKey != chrome.TrackKey, "rewind retained rhythm evidence");
        }

    }
}
