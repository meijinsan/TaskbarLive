using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;
using Windows.Media;

namespace Visualizer
{
    // The same sustained audio that starts the show earns fans. The
    // optional player and browser reports only describe what's playing.
    internal sealed class FanCredit
    {
        private bool listening;

        public bool Tick(Progress profile, long now, AudioFrame sound)
        {
            listening = sound.Active;
            return profile.Tick(now, listening);
        }

        public string Status(MediaFrame player, YouTubeFrame video)
        {
            if (!listening) return "Fans paused · Waiting for sound";
            if (player.Available && player.Playing && !player.Paused && !player.Ended && player.MetadataValid)
            {
                if (Matches(player, video))
                    return video.Evidence == "song" ? "Earning fans · YouTube song" : "Earning fans · YouTube Music category";
                if (player.PlaybackType == MediaPlaybackType.Music) return "Earning fans · Music player";
            }
            return "Earning fans · Audio active";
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
            if (!video.Active || !video.Valid() || player.Title != video.Title || String.IsNullOrEmpty(player.Source))
                return false;
            if (!MatchesBrowser(player.Source, video.Browser)) return false;

            // Windows players can leave the position at the last seek. Compare
            // the reported time or its estimate at the current playback rate.
            return player.Duration > 0 && Math.Abs(video.Duration - player.Duration) <= 2 &&
                (Math.Abs(video.Position - player.Position) <= 4 ||
                 Math.Abs(video.Position - player.EstimatedPosition) <= 4);
        }
    }
}
