using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Visualizer
{
    internal static class YouTubeSignalTests
    {
        private const string Song = "{\"title\":\"  夜空 \\\"星\\\"  \",\"position\":25.5,\"duration\":120," +
            "\"browser\":\"chrome\",\"evidence\":\"song\"}";

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("YouTube helper: " + message);
        }

        private static MemoryStream Packet(byte[] bytes)
        {
            var stream = new MemoryStream();
            byte[] header = BitConverter.GetBytes(bytes.Length);
            stream.Write(header, 0, header.Length);
            stream.Write(bytes, 0, bytes.Length);
            stream.Position = 0;
            return stream;
        }

        private sealed class FragmentedInput : MemoryStream
        {
            public override int Read(byte[] buffer, int offset, int count)
            {
                return base.Read(buffer, offset, Math.Min(count, 3));
            }

            public override int ReadByte() { throw new InvalidOperationException("Expected block reads"); }
        }

        private static void BackToBack()
        {
            using (var stream = new FragmentedInput())
            {
                string longTitle = new string('星', 120);
                foreach (string message in new[] { Song, "{}", Song.Replace("夜空", longTitle), Song.Replace("chrome", "edge") })
                    using (var packet = Packet(Encoding.UTF8.GetBytes(message))) packet.CopyTo(stream);
                stream.Position = 0;
                var frames = new System.Collections.Generic.List<YouTubeFrame>();
                int status = YouTubeHost.Run(stream, frame => { frames.Add(frame); return true; });
                Check(status == 0 && frames.Count == 5 && frames[0].Title == "夜空 \"星\"" &&
                    !frames[1].Active && frames[2].Title == longTitle + " \"星\"" &&
                    frames[3].Browser == "edge" && !frames[4].Active, "consecutive packets and disconnect");
            }
        }

        public static void Run()
        {
            BackToBack();
            var json = Encoding.UTF8.GetBytes(Song);
            var sample = YouTubeHost.Parse(json);
            Check(sample.Active && sample.Title == "夜空 \"星\"" && sample.Browser == "chrome" &&
                sample.Position == 25.5 && sample.Duration == 120, "Unicode heartbeat");
            Check(!YouTubeHost.Parse(Encoding.UTF8.GetBytes("{}")).Active, "clear message");
            Check(YouTubeFrame.BrowserName(0) == null && YouTubeFrame.BrowserName(-1) == null &&
                YouTubeFrame.BrowserName(Int32.MaxValue) == null, "unknown browser code");
            string channel = ".Test." + Guid.NewGuid().ToString("N");
            using (var host = new YouTubeSignal(channel))
            {
                Check(host.Publish(sample), "host cannot publish before the app starts");
                using (var first = new YouTubeSignal(channel))
                    Check(first.Read().Title == sample.Title, "app started after host");
                using (var app = new YouTubeSignal(channel))
                using (var other = new YouTubeSignal(channel))
                {
                    var frame = app.Read();
                    Check(frame.Active && frame.Title == sample.Title && frame.Duration == 120 &&
                        frame.Position == 25.5 && frame.Browser == "chrome" && frame.Evidence == "song", "app restart");
                    string category = Song.Replace("chrome", "edge").Replace("song", "category");
                    var edge = YouTubeHost.Parse(Encoding.UTF8.GetBytes(category));
                    Check(other.Publish(edge) && host.Publish(new YouTubeFrame()) &&
                        app.Read().Browser == "edge" && app.Read().Evidence == "category",
                        "older host cleared the newer signal");
                    byte[] firefoxJson = Encoding.UTF8.GetBytes(Song.Replace("chrome", "firefox"));
                    var firefox = YouTubeHost.Parse(firefoxJson);
                    Check(sample.BrowserCode == 1 && edge.BrowserCode == 2 && firefox.BrowserCode == 3,
                        "browser codes changed");
                    Check(host.Publish(firefox) && other.Publish(new YouTubeFrame()), "Firefox publish");
                    frame = app.Read();
                    Check(frame.Active && frame.Browser == "firefox" && frame.Evidence == "song" &&
                        frame.Title == sample.Title && frame.Position == 25.5 && frame.Duration == 120,
                        "Firefox heartbeat");
                    Check(host.Publish(new YouTubeFrame()) && !app.Read().Active, "explicit clear");
                    Check(YouTubeHost.Run(Packet(firefoxJson), host) == 0 && !app.Read().Active, "Firefox disconnect");
                    Check(host.Publish(sample) && !app.Read(Stopwatch.GetTimestamp() + Stopwatch.Frequency * 3).Active &&
                        !app.Read().Active, "expired heartbeat");
                    Check(YouTubeHost.Run(Packet(json), host) == 0 && !app.Read().Active, "disconnect");

                    foreach (string bad in new[] { "[]", "{\"title\":\"alone\"}", Song.Replace("chrome", "other"),
                        Song.Replace("chrome", "Firefox"), Song.Replace("chrome", "firefox.exe"),
                        Song.Replace("song", "music"), Song.Replace(",\"evidence\":\"song\"", ""),
                        Song.Replace("夜空", new string('A', 513)), Song.Replace("夜空", "\\n"),
                        Song.Replace("120", "\"120\""), Song.Replace("120", "86401"), Song.Replace("120", "0"),
                        Song.Replace("25.5", "120"), Song.Replace("25.5", "-1"), Song.Replace("25.5", "1e999"),
                        Song.Replace("{", "{\"title\":\"duplicate\","), Song.Replace("{", "{\"extra\":0,") })
                    {
                        Check(host.Publish(sample) && YouTubeHost.Run(Packet(Encoding.UTF8.GetBytes(bad)), host) != 0 &&
                            !app.Read().Active, "accepted invalid payload");
                    }
                    Check(YouTubeHost.Run(Packet(new byte[] { 0xff, 0xff }), host) != 0, "invalid UTF-8");
                    Check(YouTubeHost.Run(new MemoryStream(new byte[] { 3, 0 }), host) != 0, "short header");
                    Check(YouTubeHost.Run(new MemoryStream(new byte[] { 3, 0, 0, 0, 123, 125 }), host) != 0, "short body");
                    Check(YouTubeHost.Run(new MemoryStream(BitConverter.GetBytes(Int32.MaxValue)), host) != 0,
                        "oversized body");
                }
            }
        }
    }
}
