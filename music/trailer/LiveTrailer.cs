using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

namespace Visualizer
{
    // Uses a scripted transport. No real media sessions or saved profiles.
    internal sealed partial class LiveTrailer : IDisposable
    {
        const int W = 1920, H = 1080, Fps = 60;
        const double Beat = 60.0 / 128;
        static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
        readonly bool minute;
        readonly bool emily;
        readonly string Film;
        readonly Bitmap frame = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
        readonly Bitmap outgoing = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
        int lastScene;
        readonly TrailerSkyline sky = new TrailerSkyline();
        readonly Stage stage = new Stage { Band = new Lineup() };
        readonly Roster group = new Roster { Count = 5, Formation = 2, Order = new[] { 1, 2, 0, 3, 4 },
            Roles = new[] { PerformanceMode.Vocals, PerformanceMode.Guitar, PerformanceMode.Bass,
                PerformanceMode.Drums, PerformanceMode.Keytar } };
        readonly Layout center = new Layout(new Rectangle(0, 0, W, H), 1, 1);
        readonly Layout right = new Layout(new Rectangle(0, 0, W, H), 1, 2);
        readonly Performance show = new Performance(StageRoute.Lift, 17) { Skill = 6, Mode = PerformanceMode.Vocals };
        readonly RequestState signs;
        readonly RosterShot editor;
        readonly Bitmap logo = TitleMark();
        readonly Bitmap bar = Taskbar();
        MediaFrame song = new MediaFrame { Available = true, Playing = true, Title = "City lights",
            Source = "Trailer", SessionKey = new object(), CanNext = true, CanPause = true, CanPrevious = true };
        bool pressed, skipped;
        Point cursor;
        double b, t, tick, hit;

        LiveTrailer(string edition)
        {
            emily = edition == "pixel";
            minute = emily || edition == "60";
            Film = Path.Combine(Dir, emily ? "TaskbarLive-1.0-Emily-Pixel" :
                minute ? "TaskbarLive-Trailer-60s" : "TaskbarLive-Trailer");
            if (minute) PrepareTour();
            if (emily) PrepareEmily();
            group.Styles[1] = PlayingStyle.Lunge;
            group.Styles[2] = PlayingStyle.Wide;
            group.Idols[1].InstrumentFinish = 1;
            group.Idols[3].InstrumentFinish = 2;
            group.Idols[4].InstrumentFinish = 1;
            editor = new RosterShot(group.Copy());
            signs = new RequestState((action, player) => skipped = action == Transport.Next);
            stage.Requests = signs;
            // A six-count lead-in places the island crossing on the third
            // count of the trio shot, with both landings visible.
            for (int i = emily ? 0 : minute ? -169 : -225; i < 0; i++) Advance(i);
        }

        // Supply a scripted player and beat envelope so pickups, pose changes
        // and camera cuts stay locked to the original score on every render.
        void Advance(int frameIndex)
        {
            if (emily) { AdvanceEmily(frameIndex); return; }
            t = frameIndex / (double)Fps;
            b = t / Beat;
            tick = b - Math.Floor(b / 8) * 8;
            hit = Math.Exp(-6 * (b - Math.Floor(b)));
            int last = minute ? 124 : 60;
            bool ending = b >= last;
            double beats = Math.Min(last, b) + 8;
            var audio = new AudioFrame { Beats = beats, Bpm = 128 };
            if (!ending)
            {
                audio.Active = audio.RecentAudio = true;
                audio.BeatConfidence = 1;
                audio.Pulse = hit;
                audio.Energy = b < 8 || b >= 46 ? 0.93 : b < 16 ? 0.43 : 0.62;
                audio.Vocals = 0.90;
                audio.Level = 0.48 + 0.5 * hit;
                audio.Bass = 0.27 + 0.57 * hit + 0.21 * Math.Cos(b * 0.85);
                audio.High = 0.46 + 0.32 * Math.Sin(b * 0.73);
                audio.Mid = 0.41 + 0.24 * Math.Sin(b * Math.PI);
            }
            if (ending) { song.Ended = true; song.Playing = false; }
            int next = minute ? 64 : 48;
            if (minute) TourAudio(ref audio);
            if (b >= next) song.Title = "Encore";
            song.Position = t + 8 * Beat;
            show.Update(song.Position, audio, song);
            // Respect the shared upgrade budget in each career snapshot.
            // The coffee shop duo starts on microphones. The mall trio
            // has bought both the guitar and bass.
            if (minute) TourCast(audio);
            else
            {
                group.Count = b < 8 ? 5 : b < 32 ? 1 : b < 34 ? 2 : b < 36 ? 3 : 5;
                group.Roles[1] = b >= 32 && b < 34 ? PerformanceMode.Vocals : PerformanceMode.Guitar;
            }
            stage.Band.Bind(show, group);
            if (b >= next - 8 && b < next)
            {
                int a = RequestState.Anchor(60);
                double u = Ease((tick - 0.35) / 1.5);
                cursor = new Point(a + R(77 * (1 - u) + 8 + 48 * Ease((tick - 3.55) / 1.42)),
                    R(42 + 69 * u - 19 * Ease((tick - 2.5) / 0.73)));
                signs.Update((long)(t * 1000), 60, Act.Live, cursor, song);
                if (tick >= 7.36 && !pressed) pressed = signs.Press(cursor);
                if (tick >= 7.75 && !skipped && !signs.Release(cursor))
                    throw new InvalidOperationException("Simulated Next sign missed.");
            }
            if (b >= next && signs.Lift > 0) signs.Dismiss();
        }

        void Render()
        {
            if (emily) { EmilyFrame(); return; }
            int scene = (int)b / 8;
            bool wipe = scene >= 1 && scene <= (minute ? 6 : 4);
            if (lastScene != scene && wipe)
            {
                using (var copy = Graphics.FromImage(outgoing)) copy.DrawImageUnscaled(frame, 0, 0);
            }
            lastScene = scene;
            using (var g = Graphics.FromImage(frame))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                double night = scene == 0 ? 0.64 : Ease((b - 8) / (minute ? 56.0 : 37.0));
                if (scene != 1) Image(g, sky.Draw(t, night), 0, 0, W, H);
                if (minute) TourScene(g, scene);
                else switch (scene)
                {
                    case 0: Headline(g, false); break;
                    case 1: Debut(g); break;
                    case 2: Wardrobe(g); break;
                    case 3: Lineup(g); break;
                    case 4: Career(g); break;
                    case 5: Requests(g); break;
                    case 6: Finale(g); break;
                    case 7: Headline(g, true); break;
                }
                if (wipe) Cut(g, tick, 1 + (scene - 1) % Colors.Length);
                if (!minute && (scene == 6 || scene == 7))
                    Box(g, Paper, 0, 0, W, H, R(162 * (1 - Ease(tick / 0.57))));
                double fade = minute ? 127.3 : 63.3;
                if (b >= fade) Box(g, Ink, 0, 0, W, H, R(255 * Ease((b - fade) / 0.63)));
            }
        }

        void Produce(string encoder)
        {
            bool proof = encoder == "--proof";
            int frames = (minute ? 60 : 30) * Fps;
            int cover = emily ? 3420 : 111;
            var stills = emily ? EmilyStills : minute ? TourStills : new[] { 2.4, 5.6, 9.8, 14.6, 17.8, 22.4, 24.6, 26.4, 30.1, 32.7, 34.9, 36.6, 38.6,
                41.2, 43.5, 46.4, 48.75, 50.4, 52.7, 55.2, 58.5, 61.7 };
            int columns = minute ? 5 : 3;
            using (var board = new Bitmap(480 * columns, 270 * ((stills.Length + columns - 1) / columns)))
            using (var sheet = Graphics.FromImage(board))
            {
                int current = 0;
                sheet.InterpolationMode = InterpolationMode.HighQualityBicubic;
                Process process = null;
                if (!proof)
                {
                    if (minute && !emily) TrailerScore.WriteEncore(Film + ".wav");
                    else if (!minute) TrailerScore.Write(Film + ".wav");
                    string args = "-hide_banner -v error -y -f rawvideo -pixel_format bgra -video_size 1920x1080 " +
                        "-framerate 60 -i pipe:0 -i \"" + Film + ".wav\" -c:v libx264 -preset veryfast -threads 8 " +
                        "-crf 16 -pix_fmt yuv420p -colorspace bt709 -color_trc bt709 -color_primaries bt709 " +
                        "-vf scale=out_color_matrix=bt709 -c:a aac -b:a " + (emily ? "256k" : "224k") +
                        " -movflags +faststart \"" + Film + ".mp4\"";
                    process = Process.Start(new ProcessStartInfo(encoder, args) {
                        CreateNoWindow = true, UseShellExecute = false, RedirectStandardInput = true });
                }
                try
                {
                    var bytes = new byte[W * H * 4];
                    for (int i = 0; i < frames; i++)
                    {
                        Advance(i);
                        bool still = current < stills.Length && (emily ? t : b) >= stills[current];
                        if (proof && !still && i != cover) continue;
                        Render();
                        if (still)
                        {
                            sheet.DrawImage(frame, new Rectangle(current % columns * 480, current / columns * 270, 480, 270));
                            if (proof) frame.Save(Path.Combine(Dir, "Shot" + current.ToString("00") + ".png"), ImageFormat.Png);
                            current++;
                        }
                        if (i == cover) frame.Save(Film + "-Cover.png", ImageFormat.Png);
                        if (proof) continue;
                        var data = frame.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, frame.PixelFormat);
                        try { Marshal.Copy(data.Scan0, bytes, 0, bytes.Length); }
                        finally { frame.UnlockBits(data); }
                        process.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                        if (i % 225 == 0) Console.WriteLine("Shot {0}/{1}", i / 225 + 1, frames / 225);
                    }
                    if (emily) CheckEmily();
                    else if (!skipped || show.State != Act.Break || (minute && booth.State != Act.Empty))
                        throw new InvalidOperationException("Check the sign and bow cues.");
                }
                finally
                {
                    if (process != null)
                    {
                        process.StandardInput.Close();
                        process.WaitForExit();
                        int status = process.ExitCode;
                        process.Dispose();
                        if (status != 0) throw new InvalidOperationException("Video encoding failed.");
                    }
                }
                board.Save(Path.Combine(Dir, "Proof.png"), ImageFormat.Png);
            }
        }

        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                using (var film = new LiveTrailer(args.Length > 1 ? args[1] : "30")) film.Produce(args[0]);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                Environment.ExitCode = 1;
            }
        }

        public void Dispose()
        {
            if (sleeve!=null) sleeve.Dispose();
            editor.Dispose();
            stage.Dispose();
            sky.Dispose();
            logo.Dispose();
            bar.Dispose();
            outgoing.Dispose();
            frame.Dispose();
        }
    }
}
