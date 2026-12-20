using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Visualizer
{
    internal static class Movie
    {
        private const int Rate = ShowSong.Rate, Fps = 30, SamplesPerFrame = Rate / Fps;
        private const int Width = Stage.W, Height = Stage.H;

        public static void Render(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            float[] song = ShowSong.Render();
            int start = 20 * SamplesPerFrame, end = start + song.Length;
            var audio = new short[end + 12 * Rate]; // quiet interval, departure and lingering fans
            for (int i = 0; i < song.Length; i++)
                audio[start + i] = (short)Math.Round(song[i] * short.MaxValue);
            WriteWave(Path.Combine(outputDirectory, "show.wav"), audio);

            var analyzer = new AudioAnalyzer(Rate);
            var show = new Performance();
            var look = new Idol();
            var bounds = new Rectangle(0, 0, Width, Height);
            var pixels = new byte[Width * Height * 4];
            // Four separate career snapshots compressed into the demonstration.
            // The app never fast-forwards real listening or equips rewards itself.
            var career = new Progress();
            var player = new MediaFrame { Available = true, Playing = true, CanPrevious = true,
                CanPause = true, CanNext = true };
            var signs = new RequestState();
            int elapsed = 0, last = -1;
            using (var rankFont = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var detailFont = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var stage = new Stage { Requests = signs })
            using (var backdrop = new LinearGradientBrush(bounds, Color.FromArgb(10, 13, 34),
                Color.FromArgb(50, 35, 85), LinearGradientMode.Vertical))
            using (var frame = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(frame))
            using (var video = File.Create(Path.Combine(outputDirectory, "show.bgra")))
            {
                // Read only up to each frame's timestamp, including the silent tail.
                int cursor = 0;
                for (int at = 0; at < audio.Length; at += SamplesPerFrame)
                {
                    while (cursor < at) analyzer.Push(audio[cursor++] / (float)short.MaxValue);
                    show.Update((double)at / Rate, analyzer.Read(), new MediaFrame {
                        Available = true, Playing = at >= start && at < end, Ended = at >= end
                    });
                    double t = (at - start) / (double)Rate;
                    int chapter = Math.Min(3, Math.Max(0, (int)(t / 4)));
                    if (last != chapter)
                    {
                        int goal = Progress.Milestones[chapter * 2] * 60;
                        while (elapsed <= goal) career.Tick(elapsed++ * 1000L, true);
                        stage.Fans = career.Audience;
                        stage.Venue = 4 + chapter * 2;
                        stage.Costume = chapter;
                        last = chapter;
                    }
                    var point = Point.Empty;
                    if (t >= 8.5 && t < 11.65)
                    {
                        int offset = t < 9.5 ? 0 : t < 10.3 ? -48 : 48;
                        point = new Point(RequestState.Anchor(stage.Fans) + offset, t < 9 ? 107 : 84);
                    }
                    signs.Update(at * 1000L / Rate, stage.Fans, show.State, point, player);
                    Bitmap scene = stage.Draw(show, look);
                    if (at == start + 11 * Rate)
                        Taskbar(scene, Path.Combine(outputDirectory, "AudienceControls.png"));
                    graphics.FillRectangle(backdrop, bounds);
                    graphics.DrawImageUnscaled(scene, 0, 0);
                    if (at == 49 * Rate / 10)
                    {
                        SaveStills(outputDirectory, scene, frame);
                        var compact = new Layout(new Rectangle(0, 0, 1920, 1080), Layout.Compact, 2);
                        var small = stage.Draw(show, look, compact);
                        small.Save(Path.Combine(outputDirectory, "TaskbarLive-compact.png"), ImageFormat.Png);
                        Taskbar(scene, Path.Combine(outputDirectory, "Desktop.png"));
                        Taskbar(small, Path.Combine(outputDirectory, "Compact.png"));
                    }
                    if (t >= 0 && t < 16.0)
                    {
                        graphics.DrawString(String.Format("Rank {0}    /    {1:N0} fans",
                            Progress.Ranks[career.Rank], career.Fans), rankFont, Brushes.White, 15, 15);
                        string text = chapter == 0 ? "Debut" : Progress.Milestones[career.Rank] + " minutes listened";
                        graphics.DrawString(text, detailFont, Brushes.LightCyan, 15, 36);
                    }
                    if (!point.IsEmpty) Pointer(graphics, point.X, point.Y);
                    WriteFrame(video, frame, bounds, pixels);
                }
            }
        }

        private static void WriteFrame(Stream video, Bitmap frame, Rectangle bounds, byte[] pixels)
        {
            BitmapData data = frame.LockBits(bounds, ImageLockMode.ReadOnly, frame.PixelFormat);
            try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
            finally { frame.UnlockBits(data); }
            video.Write(pixels, 0, pixels.Length);
        }

        public static void RenderGuitar(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            float[] band = ShowSong.Render();
            float[] voice = VocalCue.Render(Rate, 6.0, 220);
            int start = 18 * SamplesPerFrame, end = start + band.Length;
            int vocalStart = end - voice.Length;
            var audio = new short[end + 12 * Rate];
            for (int at = start; at < end; at++)
            {
                double sample = 0.65 * band[at - start];
                if (at >= vocalStart)
                {
                    int distance = Math.Min(at - vocalStart, end - at - 1);
                    sample += voice[at - vocalStart] * Performance.Ease(distance / (0.10 * Rate));
                }
                audio[at] = (short)Math.Round(short.MaxValue * Math.Max(-1, Math.Min(1, sample)));
            }
            WriteWave(Path.Combine(outputDirectory, "Guitar.wav"), audio);

            var analyzer = new AudioAnalyzer(Rate);
            var show = new Performance { Skill = 1 };
            var look = new Idol();
            var player = new MediaFrame { Available = true, Source = "Preview", SessionKey = new object(),
                TrackKey = new object(), Duration = band.Length / (double)Rate };
            player.SetTrack("Soundcheck", look.Name, null, Windows.Media.MediaPlaybackType.Music);
            var bounds = new Rectangle(0, 0, Width, Height);
            var pixels = new byte[Width * Height * 4];
            var crop = new Rectangle(Stage.Center - 52, Stage.Deck - 88, 104, 96);
            const int zoom = 6, gap = 12;
            var panel = new Rectangle(0, 0, crop.Width * zoom, crop.Height * zoom);
            using (var stage = new Stage { Venue = 2, Costume = 1, Fans = 75 })
            using (var backdrop = new LinearGradientBrush(bounds, Color.FromArgb(9, 12, 33),
                Color.FromArgb(68, 41, 109), LinearGradientMode.Vertical))
            using (var frame = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(frame))
            using (var detail = new Bitmap(panel.Width * 2 + gap, panel.Height))
            using (var closeup = Graphics.FromImage(detail))
            using (var video = File.Create(Path.Combine(outputDirectory, "Guitar.bgra")))
            {
                closeup.Clear(Color.FromArgb(9, 12, 33));
                closeup.InterpolationMode = InterpolationMode.NearestNeighbor;
                closeup.PixelOffsetMode = PixelOffsetMode.Half;
                bool guitar = false, singing = false;
                int cursor = 0;
                for (int at = 0; at < audio.Length; at += SamplesPerFrame)
                {
                    // Feed the exact exported PCM to the live detector. Cue times
                    // choose stills only. The performance decides which prop to use.
                    while (cursor < at) analyzer.Push(audio[cursor++] / (float)short.MaxValue);
                    player.Playing = at >= start && at < end;
                    player.Ended = at >= end;
                    player.Position = player.EstimatedPosition = Math.Min(player.Duration, Math.Max(0, at - start) / (double)Rate);
                    player.SampleNumber++;
                    show.Update(at / (double)Rate, analyzer.Read(), player);
                    graphics.FillRectangle(backdrop, bounds);
                    graphics.DrawImageUnscaled(stage.Draw(show, look), 0, 0);
                    WriteFrame(video, frame, bounds, pixels);

                    if (!guitar && at >= 8 * Rate + 3 * SamplesPerFrame && at < vocalStart &&
                        show.Dancing && show.PlayingGuitar && show.GuitarMix >= 0.99)
                    {
                        frame.Save(Path.Combine(outputDirectory, "Guitar.png"), ImageFormat.Png);
                        closeup.DrawImage(frame, panel, crop, GraphicsUnit.Pixel);
                        guitar = true;
                    }
                    if (!singing && at >= start + 12 * Rate + 6 * SamplesPerFrame && show.Singing)
                    {
                        panel.Offset(panel.Width + gap, 0);
                        closeup.DrawImage(frame, panel, crop, GraphicsUnit.Pixel);
                        singing = true;
                    }
                }
                if (!guitar || !singing || show.State != Act.Empty)
                    throw new InvalidOperationException("Expected guitar, singing and an empty stage in the audio-driven preview.");
                detail.Save(Path.Combine(outputDirectory, "GuitarDetail.png"), ImageFormat.Png);
            }
        }

        // Four two-bar phrases in the same key. The backing and the wordless
        // melody share a clock so each instrument gets a short solo and a duet.
        public static void RenderInstruments(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            var parts = new[] { PerformanceMode.Guitar, PerformanceMode.Bass,
                PerformanceMode.Keytar, PerformanceMode.Drums };
            var accents = new[] { Color.FromArgb(255, 125, 169), Color.FromArgb(255, 212, 128),
                Color.FromArgb(196, 163, 255), Color.FromArgb(255, 156, 101) };
            // Change the mix, never the performer's instrument. The same
            // audio goes to the detector and to the exported soundtrack.
            const int phrase = Rate * 8;
            var tracks = new float[parts.Length][];
            for (int i = 0; i < tracks.Length; i++) tracks[i] = InstrumentAudioTests.Render(i);
            float[] voice = VocalCue.Render(Rate, 8, 220);
            int end = phrase * parts.Length;
            var audio = new short[end + 12 * Rate];
            for (int i = 0; i < end; i++)
            {
                int index = i / phrase, j = i % phrase;
                double t = j / (double)Rate;
                double gain = Performance.Ease((t - 4) / 0.08) * Performance.Ease((7.96 - t) / 0.18);
                double blend = 0.68 * tracks[index][j] + 0.21 * tracks[(index + 1) % 4][j] +
                    0.55 * gain * voice[j];
                double sample = 1.32 * blend * Performance.Ease(Math.Min(t, 8 - t) / 0.016);
                audio[i] = (short)Math.Round(short.MaxValue * Math.Max(-1, Math.Min(1, sample)));
            }
            WriteWave(Path.Combine(outputDirectory, "Instruments.wav"), audio);

            var analyzer = new AudioAnalyzer(Rate);
            var show = new Performance { Skill = 4 };
            var look = new Idol();
            var player = new MediaFrame { Available = true, Source = "Preview", Duration = end / (double)Rate };
            player.SetTrack("Soundcheck", look.Name, null, Windows.Media.MediaPlaybackType.Music);
            var view = new Rectangle(Width - 384, 0, 384, Height);
            var bounds = new Rectangle(0, 0, view.Width * 2, view.Height * 2);
            var pixels = new byte[bounds.Width * bounds.Height * 4];
            using (var stage = new Stage { Fans = 75, Costume = 1 })
            using (var fill = new LinearGradientBrush(bounds, Color.FromArgb(9, 12, 33),
                Color.FromArgb(65, 39, 106), LinearGradientMode.Vertical))
            using (var nameFont = new Font("Segoe UI", 36, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var rankFont = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var labelFont = new Font("Segoe UI", 18, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var frame = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb))
            using (var strip = new Bitmap(bounds.Width, bounds.Height))
            using (var g = Graphics.FromImage(frame))
            using (var still = Graphics.FromImage(strip))
            using (var video = File.Create(Path.Combine(outputDirectory, "Instruments.bgra")))
            {
                g.PixelOffsetMode = still.PixelOffsetMode = PixelOffsetMode.Half;
                g.InterpolationMode = still.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.TextRenderingHint = still.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                still.Clear(Color.FromArgb(13, 14, 36));
                int cursor = 0, captured = 0;
                for (int at = 0; at < audio.Length; at += SamplesPerFrame)
                {
                    while (cursor < at) analyzer.Push(audio[cursor++] / (float)short.MaxValue);
                    player.Playing = at < end;
                    player.Ended = !player.Playing;
                    player.Position = player.EstimatedPosition = Math.Min(player.Duration, at / (double)Rate);
                    player.SampleNumber++;
                    show.Update(at / (double)Rate, analyzer.Read(), player);
                    int part = show.PlayingInstrument ? (int)show.Part - (int)PerformanceMode.Guitar : -1;
                    if (part >= 0) stage.Venue = part;
                    g.FillRectangle(fill, bounds);
                    g.DrawImage(stage.Draw(show, look), bounds, view, GraphicsUnit.Pixel);
                    if (player.Playing)
                    using (var accent = new SolidBrush(part < 0 ? Color.Aquamarine : accents[part]))
                    {
                        string name = part < 0 ? "Listening" : parts[part].ToString();
                        string rank = part < 0 ? "" : "PERFORMANCE " + Progress.Instrument(show.Part).RequiredLevel;
                        g.DrawString(part < 0 ? "AUTO" : "AUTO   /   " + rank, rankFont, accent, 36, 48);
                        g.DrawString(name, nameFont, Brushes.White, 32, 66);
                        for (int i = 0; i < parts.Length; i++)
                        {
                            int x = 38 + i * 38;
                            g.FillRectangle(Brushes.DarkSlateBlue, x, 130, 32, 3);
                            if (i == part) g.FillRectangle(accent, x, 130, 32, 3);
                        }

                        // Crop from the actual 2× performance, on a sung syllable.
                        if (captured == part && at / phrase == part && at % phrase >= 5 * Rate &&
                            show.Singing && show.Part == parts[part] &&
                            show.InstrumentMix >= 0.99 && show.Now % 3.7 > 0.15)
                        {
                            int left = part * 192;
                            var source = new Rectangle(2 * (Stage.Center - view.X) - 94, 2, 188, 208);
                            still.DrawImage(frame, new Rectangle(left + 2, 0, 188, 208), source, GraphicsUnit.Pixel);
                            still.FillRectangle(accent, left + 2, 208, 188, 2);
                            still.DrawString(name, labelFont, Brushes.White, left + 12, 220);
                            still.DrawString("LV. " + Progress.Instrument(show.Part).RequiredLevel,
                                rankFont, accent, left + 135, 223);
                            captured++;
                        }
                    }
                    WriteFrame(video, frame, bounds, pixels);
                }
                if (captured != parts.Length || show.State != Act.Empty)
                    throw new InvalidOperationException("Missing a sung instrument phrase or the closing exit.");
                strip.Save(Path.Combine(outputDirectory, "Instruments.png"), ImageFormat.Png);
            }
        }

        private static void Pointer(Graphics graphics, int x, int y)
        {
            graphics.TranslateTransform(x, y);
            var pointer = new[] { new Point(0, 0), new Point(0, 11), new Point(3, 8),
                new Point(5, 12), new Point(7, 11), new Point(5, 7), new Point(9, 7) };
            graphics.FillPolygon(Brushes.White, pointer);
            graphics.DrawPolygon(Pens.Black, pointer);
            graphics.ResetTransform();
        }

        private static void SaveStills(string directory, Bitmap scene, Bitmap frame)
        {
            scene.Save(Path.Combine(directory, "TaskbarLive-size.png"), ImageFormat.Png);
            using (var still = new Bitmap(Width * 2, Height * 2))
            using (var g = Graphics.FromImage(still))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(frame, new Rectangle(Point.Empty, still.Size),
                    new Rectangle(Point.Empty, frame.Size), GraphicsUnit.Pixel);
                still.Save(Path.Combine(directory, "TaskbarLive.png"), ImageFormat.Png);
            }
        }

        // Composite the real overlay at 1:1 onto an illustrated taskbar.
        // No screenshot or private desktop information enters the preview.
        private static void Taskbar(Bitmap art, string path)
        {
            const int width = 736, baseline = 152;
            using (var proof = new Bitmap(width, baseline + 40))
            using (var g = Graphics.FromImage(proof))
            using (var fill = new SolidBrush(Color.FromArgb(37, 38, 42)))
            using (var pen = new Pen(Color.Gainsboro, 1.4f))
            using (var font = new Font("Segoe UI", 12, GraphicsUnit.Pixel))
            {
                g.Clear(Color.FromArgb(24, 24, 24));
                g.DrawImageUnscaled(art, width - art.Width - 8, baseline - art.Height);
                g.FillRectangle(fill, 0, baseline, width, 40);
                g.DrawLine(Pens.DarkSlateGray, 0, baseline, width, baseline);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int y = baseline + 20;
                g.DrawLines(pen, new[] { new Point(577, y + 2), new Point(582, y - 3), new Point(587, y + 2) });
                g.DrawRectangle(pen, 608, y - 6, 15, 10);
                g.DrawLine(pen, 615, y + 4, 615, y + 7);
                g.DrawLine(pen, 611, y + 7, 619, y + 7);
                g.FillPolygon(Brushes.Gainsboro, new[] { new Point(636, y - 2), new Point(639, y - 2),
                    new Point(644, y - 6), new Point(644, y + 6), new Point(639, y + 2), new Point(636, y + 2) });
                g.DrawArc(pen, 639, y - 6, 12, 12, -50, 100);
                g.DrawArc(pen, 636, y - 9, 18, 18, -50, 100);
                g.DrawString("7:30 PM", font, Brushes.WhiteSmoke, 670, y - 8);
                proof.Save(path, ImageFormat.Png);
            }
        }

        private static void WriteWave(string path, short[] samples)
        {
            int bytes = samples.Length * sizeof(short);
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write(Encoding.ASCII.GetBytes("RIFF"));
                file.Write(36 + bytes);
                file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16); // PCM format chunk
                file.Write((short)1);
                file.Write((short)1); // mono
                file.Write(Rate);
                file.Write(2 * Rate);
                file.Write((short)2);
                file.Write((short)16);
                file.Write(Encoding.ASCII.GetBytes("data"));
                file.Write(bytes);
                foreach (short sample in samples) file.Write(sample);
            }
        }
    }
}
