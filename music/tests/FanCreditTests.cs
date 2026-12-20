using System;
using Windows.Media;

namespace Visualizer
{
    internal static class FanCreditTests
    {
        private static readonly AudioFrame Playing = new AudioFrame { Active = true };
        private static readonly AudioFrame Quiet = new AudioFrame();
        private static readonly YouTubeFrame None = new YouTubeFrame();

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new Exception("Fan credit: " + reason);
        }

        private static void Labels()
        {
            var credit = new FanCredit();
            var profile = new Progress();
            var player = new MediaFrame { Available = true, Playing = true, Source = "chrome.exe",
                Duration = 180, Position = 12, EstimatedPosition = 12 };
            player.SetTrack("First light", "Sample", null, MediaPlaybackType.Video);
            var video = new YouTubeFrame { Active = true, Title = player.Title, Browser = "chrome",
                Duration = 180, Position = 12, Evidence = "song" };

            credit.Tick(profile, 0, Playing);
            const string audio = "Earning fans · Audio active";
            Check(credit.Status(MediaFrame.Empty, None) == audio, "no Windows session");
            Check(credit.Status(player, None) == audio, "video without helper");
            Check(credit.Status(player, video) == "Earning fans · YouTube song", "optional song label");
            video.Evidence = "category";
            Check(credit.Status(player, video).StartsWith("Earning fans · YouTube"), "category without beat");
            video.Position = 45;
            Check(credit.Status(player, video) == audio, "unrelated helper timeline");
            video.Position = 12;
            player.MetadataValid = false;
            Check(credit.Status(player, video) == audio, "stale metadata");
            player.Source = "LocalPlayer";
            player.SetTrack("Untitled", null, null, MediaPlaybackType.Music);
            Check(credit.Status(player, None) == "Earning fans · Music player", "unknown player without artist");
            player.Paused = true;
            player.Playing = false;
            Check(credit.Status(player, None) == audio, "paused session masked another audio source");
            Check(!profile.Dirty, "reading status awarded time");
            credit.Tick(profile, 400, Quiet);
            Check(!profile.Dirty && credit.Status(player, video) == "Fans paused · Waiting for sound",
                "labels awarded time during silence");
        }

        public static void Run()
        {
            Labels();
            // The animation timer can tick many times per Windows media poll.
            // No title, player, browser helper, vocals or BPM is necessary.
            var credit = new FanCredit();
            var profile = new Progress();
            int saves = 0;
            for (int t = 0; t <= 60000; t += 30)
            {
                if (credit.Tick(profile, t, Playing)) saves++;
                credit.Tick(profile, t, Playing);
            }
            Check(saves == 1 && profile.Minutes == 1 && profile.Fans == 250 && profile.FanPoints == 250,
                "one minute of output should count exactly once");

            // A pause, hidden stage or demo feeds an inactive frame. Coast
            // through the animation without giving credit for that interval.
            var rest = new AudioFrame { RecentAudio = true, Bpm = 120, BeatConfidence = 1 };
            for (int t = 60030; t <= 90000; t += 30) credit.Tick(profile, t, rest);
            credit.Tick(profile, 90400, Playing);
            credit.Tick(profile, 120000, Playing);
            Check(profile.Fans == 250 && profile.Minutes == 1, "silence, resume or clock gap counted");
            for (int t = 120400; t <= 180000; t += 400) credit.Tick(profile, t, Playing);
            Check(profile.Fans == 500 && profile.Minutes == 2, "credit failed to resume");
            Console.WriteLine("PASS  Audio-only fan credit, optional labels, silence, resume and elapsed-time accounting");
        }
    }
}
