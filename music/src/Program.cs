using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle(Visualizer.Program.Title)]
[assembly: AssemblyProduct(Visualizer.Program.Title)]
[assembly: AssemblyDescription("A pixel concert above the Windows taskbar")]
[assembly: AssemblyVersion("1.2.0.0")]

namespace Visualizer
{
    internal static class Program
    {
#if DEV_BUILD
        public const string Title = "Taskbar Live Dev";
        public const string ProfileName = "TaskbarLive.Dev";
#else
        public const string Title = "Taskbar Live";
        public const string ProfileName = "TaskbarLive";
#endif
        // One live overlay per Windows session, even across build variants.
        internal const string MenuEvent = @"Local\TaskbarLive.ShowMenu.1";

        [STAThread]
        private static void Main(string[] args)
        {
            bool first;
            using (var activate = new EventWaitHandle(false, EventResetMode.AutoReset,
                MenuEvent, out first))
            {
                if (!first) { activate.Set(); return; }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                try
                {
                    using (var app = new Live(activate, Array.IndexOf(args, "--demo") >= 0))
                        Application.Run(app);
                }
                catch (Exception error)
                {
                    string log = CrashLog.Write(error);
                    string detail = log == null ? "The crash log could not be saved." : "Crash log saved to\n" + log;
                    MessageBox.Show(Title + " could not continue.\n\n" + error.Message + "\n\n" + detail,
                        Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }

    internal sealed class Layout
    {
        // Values 1 through 4 retain the original saved integer pixel sizes.
        public const int Compact = 5;
        public readonly int Width, Height;
        public readonly int Scale, Alignment;
        public readonly Size Size;
        public readonly Point Location;

        public Layout(Rectangle area, int scale, int alignment)
        {
            bool small = scale == Compact || (scale == 0 && (area.Width < 1600 || area.Height < 800));
            int width = Math.Min(small ? Stage.W * 3 / 4 : Stage.W,
                Math.Min(area.Width, area.Height * Stage.W / Stage.H));
            Width = Math.Max(1, width);
            Height = Math.Max(1, Width * Stage.H / Stage.W);
            if (scale == 0 || small) scale = 1;
            int fit = Math.Min(area.Width / Width, area.Height / Height);
            Scale = Math.Max(1, Math.Min(scale, fit));
            Size = new Size(Width * Scale, Height * Scale);
            int room = Math.Max(0, area.Width - Size.Width);
            Alignment = alignment;
            int x = alignment == 0 ? 0 : alignment == 1 ? room / 2 : room;
            Location = new Point(area.Left + x, area.Bottom - Size.Height);
        }
    }

    internal sealed class Live : ApplicationContext
    {
        private readonly EventWaitHandle activate;
        private readonly Settings settings = new Settings();
        private readonly Stage stage = new Stage { Band = new Lineup() };
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly ContextMenuStrip menu = new PixelMenu();
        private LineupEditor editor;
        private Backstage backstage;
        private readonly SignControls signs;
        private readonly Progress progress;
        private readonly FanCredit credit = new FanCredit();
        private readonly YouTubeSignal youtube = new YouTubeSignal();
        private long nextSave;
        private long promotionUntil;
        private bool progressFailed;
        private Performance show;
        private AudioSource audio;
        private MediaSource media;
        private Stopwatch rehearsal;
        private Overlay overlay;
        private Layout layout;
#if DEV_BUILD
        private int previewRank = -1;
#endif
        private double checkAt;
        private bool hidden, occluded, saveFailed, idleDrawn;

        public Live(EventWaitHandle activate, bool demo, Progress profile = null)
        {
            this.activate = activate;
            var random = new Random();
            show = new Performance((StageRoute)random.Next(3), firstExitSide: random.Next(2) == 0 ? -1 : 1);
            if (profile == null) settings.Load();
            progress = profile ?? Progress.Load();
            settings.Group.LimitTo(progress);
            Action<Transport, MediaFrame> command = delegate(Transport action, MediaFrame target) {
                if (media != null) media.Request(action, target);
            };
            signs = new SignControls(command);
            stage.Requests = signs.Signs;
            ApplyLook();
            if (demo) rehearsal = new Stopwatch();
            menu.Items.Add(Program.Title);
            menu.Opening += delegate { signs.Dismiss(); RefreshMenu(); };
            tray.Icon = icon;
            tray.Text = Program.Title;
            tray.ContextMenuStrip = menu;
            tray.MouseDoubleClick += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left) ToggleHidden();
            };
            tray.Visible = true;
            timer.Tick += delegate { Advance(); };
            Advance();
            timer.Start();
        }

        private static ToolStripMenuItem Item(ToolStripItemCollection list, string text,
            Action action = null, bool selected = false, PixelMenu.Mark mark = PixelMenu.Mark.None)
        {
            var item = new ToolStripMenuItem(text) { Checked = selected, Tag = mark };
            if (action != null) item.Click += delegate { action(); };
            list.Add(item);
            return item;
        }

        private void RefreshMenu()
        {
            var list = menu.Items;
            while (list.Count > 0) list[0].Dispose();
            string version = typeof(Program).Assembly.GetName().Version.ToString(3);
            Item(list, Program.Title + " v" + version + " · " + settings.Star.Name.Replace("&", "&&"),
                mark: PixelMenu.Mark.Title).Enabled = false;
            string status = hidden ? "Stage hidden" : occluded ? "Hidden for full screen" :
                rehearsal != null ? "Silent demo" : audio == null ? "Starting" :
                !show.Dancing ? audio.Status : show.Sound.BeatConfidence >= AudioAnalyzer.ReliableBeat ?
                String.Format("On stage · About {0:0} BPM", show.Sound.Bpm) : "On stage · Listening for a beat";
            Item(list, status).Enabled = false;
            if (show.Dancing && !hidden && !occluded)
            {
                var part = Progress.Instrument(show.Part);
                string playing = part == null ? (show.Singing ? "Vocals" : "Dancing") :
                    part.Name + (show.Singing ? " + vocals" : "");
                bool specialCast = SpecialStages.FixedCast(stage.Venue);
                Item(list, "Performing · " + (specialCast ? Progress.Find(UpgradeKind.Stage, stage.Venue).Name : playing)).Enabled = false;
                var lead = Progress.Instrument(show.Lead);
                if (!specialCast && lead != null && !progress.Unlocked(lead))
                    Item(list, lead.Name + " detected · Performance " + lead.RequiredLevel + " required").Enabled = false;
            }
            if (media != null) Item(list, "Media · " + media.Status).Enabled = false;
            Item(list, FanStatus).Enabled = false;
            if (saveFailed) Item(list, "Settings apply to this session only").Enabled = false;
            if (progressFailed) Item(list, "Could not save listening progress").Enabled = false;
            list.Add(new ToolStripSeparator());
            Item(list, String.Format("Backstage…    Rank {0}   ·   {1:N0} fans   ·   {2:N0} FP",
                Progress.Ranks[progress.Rank], progress.Fans, progress.FanPoints), OpenBackstage, mark: PixelMenu.Mark.Star);
            Item(list, "Lineup…", OpenLineup, mark: PixelMenu.Mark.Lineup).AccessibleDescription =
                "Arrange the formation and customize each idol’s look, dance, instrument and stance.";
            var helper = Item(list, "YouTube helper", mark: PixelMenu.Mark.Play);
            YouTubeSetup.Populate(helper);
            Item(list, SpecialStages.UsesMixer(stage.Venue) ? "Enable soundboard controls" :
                stage.Venue == SpecialStages.Jazz ? "Hover over tables for playback bubbles" :
                "Hover over fans for playback signs", delegate {
                settings.FanControls = !settings.FanControls;
                Save();
            }, settings.FanControls, PixelMenu.Mark.Toggle);
#if DEV_BUILD
            var previewAudience = Item(list, "Preview audience", mark: PixelMenu.Mark.Heart);
            previewAudience.Enabled = SpecialStages.HasAudience(stage.Venue) && stage.Venue != SpecialStages.Jazz;
            var audience = previewAudience.DropDownItems;
            for (int index = -1; index < Progress.Ranks.Length; index++)
            {
                int rank = index;
                int guests = rank < 0 ? 0 : SpecialStages.Attendance(stage.Venue, Progress.Attendance[rank]);
                int lights = Crowd.Lightsticks(guests);
                string label = rank < 0 ? "Follow fan rank" :
                    String.Format("Rank {0}  ·  {1} fans  ·  {2} {3}", Progress.Ranks[rank],
                        guests, lights, lights == 1 ? "lightstick" : "lightsticks");
                Item(audience, label, delegate { previewRank = rank; ApplyAudience(); }, previewRank == rank);
            }
#endif
            Item(list, hidden ? "Show stage" : "Hide stage", ToggleHidden, mark: PixelMenu.Mark.Eye);
            Item(list, "Hide during full screen", delegate {
                settings.HideFullScreen = !settings.HideFullScreen;
                Save();
            }, settings.HideFullScreen, PixelMenu.Mark.Toggle);
            WindowsStartup.Bind(Item(list, "Start with Windows", mark: PixelMenu.Mark.Toggle));
            list.Add(new ToolStripSeparator());

            var screens = Item(list, "Display", mark: PixelMenu.Mark.Screen).DropDownItems;
            Item(screens, "Follow primary display", delegate { settings.Display = ""; Save(); }, settings.Display == "");
            foreach (Screen screen in Screen.AllScreens)
            {
                string device = screen.DeviceName;
                string label = device.Replace(@"\\.\DISPLAY", "Display ") + "  (" +
                    screen.Bounds.Width + " × " + screen.Bounds.Height + ")" + (screen.Primary ? "  Primary" : "");
                Item(screens, label, delegate { settings.Display = device; Save(); }, settings.Display == device);
            }
            var sizes = Item(list, "Pixel size", mark: PixelMenu.Mark.Scale).DropDownItems;
            Rectangle area = Desktop.Area(Desktop.Find(settings.Display));
            foreach (int scale in new[] { 0, Layout.Compact, 1, 2, 3, 4 })
            {
                var plan = new Layout(area, scale, settings.Alignment);
                string label = scale == 0 ? "Auto" : scale == Layout.Compact ? "Compact" : scale + "×";
                bool fits = scale == Layout.Compact || scale == 0 || scale <= plan.Scale;
                if (fits) label += "   " + plan.Size.Width + " × " + plan.Size.Height;
                Item(sizes, label, delegate { settings.Scale = scale; Save(); },
                    settings.Scale == scale).Enabled = fits;
            }
            var positions = Item(list, "Position", mark: PixelMenu.Mark.Position).DropDownItems;
            string[] names = { "Left", "Center", "Right" };
            for (int i = 0; i < names.Length; i++)
            {
                int position = i;
                Item(positions, names[i], delegate { settings.Alignment = position; Save(); }, settings.Alignment == i);
            }
            list.Add(new ToolStripSeparator());
            Item(list, "Exit " + Program.Title, ExitThread, mark: PixelMenu.Mark.Power);
        }

        private bool ActivateLineup()
        {
            if (editor == null || editor.IsDisposed) return false;
            if (editor.WindowState == FormWindowState.Minimized) editor.WindowState = FormWindowState.Normal;
            editor.Activate();
            return true;
        }

        private void ChoosePart(PerformanceMode mode)
        {
            if (!Progress.CanPerform(mode, progress.Level(Stat.Performance))) return;
            settings.Performance = mode;
            Save();
        }

        private void OpenBackstage()
        {
            if (ActivateLineup()) return;
            if (backstage == null || backstage.IsDisposed)
            {
                backstage = new Backstage(progress, () => settings.Star, ApplyLook, () => FanStatus,
                    () => settings.Performance, ChoosePart, OpenLineup, settings, part => EditLineup(part));
                backstage.Show();
            }
            if (backstage.WindowState == FormWindowState.Minimized) backstage.WindowState = FormWindowState.Normal;
            backstage.Activate();
        }

        private void OpenLineup() { EditLineup(null); }

        private void EditLineup(PerformanceMode? previewModels)
        {
            if (ActivateLineup()) return;
            var owner = backstage != null && !backstage.IsDisposed && backstage.Visible ? backstage : null;
            if (owner != null && owner.WindowState == FormWindowState.Minimized)
                owner.WindowState = FormWindowState.Normal;
            using (var room = new LineupEditor(settings.Group, progress))
            {
                editor = room;
                if (previewModels.HasValue) room.OpenModels(previewModels.Value);
                try
                {
                    if (room.ShowDialog(owner) != DialogResult.OK) return;
                }
                finally { editor = null; }
                settings.Group = room.Draft;
                ApplyLook();
                if (owner != null && !owner.IsDisposed) owner.RefreshLineup();
                Save();
            }
        }

        private void ApplyLook()
        {
            progress.ActiveMembers = settings.Group.Count;
            if (stage.Venue != progress.StageStyle) signs.Dismiss();
            stage.Venue = progress.StageStyle;
            stage.Costume = progress.CostumeStyle;
            ApplyAudience();
            progressFailed = false;
            idleDrawn = false;
        }

        private void ApplyAudience()
        {
            int attendance = progress.Audience;
#if DEV_BUILD
            if (previewRank >= 0) attendance = Progress.Attendance[previewRank];
#endif
            stage.Fans = SpecialStages.Attendance(stage.Venue, attendance);
        }

        private string FanStatus
        {
            get
            {
                if (hidden || occluded) return "Fans paused · Stage hidden";
                if (rehearsal != null) return "Fans paused · Demo";
                // Read optional labels only when the tray or Backstage needs them.
                var player = media == null ? MediaFrame.Empty : media.Read();
                var video = player.Playing && show.Sound.Active ? youtube.Read() : new YouTubeFrame();
                return credit.Status(player, video);
            }
        }

        private void Credit(AudioFrame sound)
        {
            long now = clock.ElapsedMilliseconds;
            int rank = progress.Rank;
            bool earned = credit.Tick(progress, now, sound);
            if (rank != progress.Rank) promotionUntil = now + 5000;
            stage.Promotion = now < promotionUntil ? "Rank " + Progress.Ranks[progress.Rank] : null;
            ApplyAudience();
            if (earned || (progress.Dirty && now >= nextSave))
            {
                progressFailed = !progress.Save();
                nextSave = now + 15000;
            }
        }

        private void Save()
        {
            saveFailed = !settings.Save();
            idleDrawn = false;
            checkAt = 0;
            Advance();
        }

        private void ToggleHidden()
        {
            hidden = !hidden;
            checkAt = 0;
            Advance();
        }

        private void StopInput()
        {
            signs.Dismiss();
            if (media != null) { media.Dispose(); media = null; }
            if (audio != null) { audio.Dispose(); audio = null; }
        }

        private void CheckDisplay()
        {
            Screen screen = Desktop.Find(settings.Display);
            occluded = settings.HideFullScreen && Desktop.FullScreen(screen);
            if (occluded) return;
            var next = new Layout(Desktop.Area(screen), settings.Scale, settings.Alignment);
            if (layout != null && next.Location == layout.Location && next.Size == layout.Size &&
                next.Alignment == layout.Alignment)
            {
                if (!menu.Visible) overlay.EnsureTopmost();
                return;
            }
            if (overlay != null) overlay.Dispose();
            layout = next;
            overlay = new Overlay(layout, Program.Title);
            idleDrawn = false;
        }

        private void Advance()
        {
            if (activate.WaitOne(0) && !menu.Visible) menu.Show(Cursor.Position);
            double now = clock.Elapsed.TotalSeconds;
            if (!hidden && now >= checkAt)
            {
                CheckDisplay();
                checkAt = now + 0.45;
            }
            if (hidden || occluded)
            {
                Credit(new AudioFrame());
                if (overlay != null) overlay.Hide();
                StopInput();
                if (rehearsal != null) rehearsal.Stop();
                idleDrawn = false;
                timer.Interval = 400;
                return;
            }

            MediaFrame player = MediaFrame.Empty;
            if (rehearsal == null && audio == null)
            {
                // Keep the three regulars on screen when a rehearsal hands
                // back to loopback capture or a hidden idle overlay returns.
                if (!show.Lingering) show = new Performance(show.NextRoute, firstExitSide: show.NextExitSide);
                audio = new AudioSource();
                media = new MediaSource();
            }
            show.Skill = progress.Level(Stat.Performance);
            show.Mode = settings.Performance;
            if (rehearsal != null)
            {
                Credit(new AudioFrame());
                rehearsal.Start();
                show.Rehearse(rehearsal.Elapsed.TotalSeconds, now);
                if (show.State == Act.Empty) rehearsal = null;
            }
            else
            {
                player = media.Read();
                AudioFrame output = audio.Read();
                show.Update(now, output, player);
                if (show.SongEnded) audio.ResetTempo();
                Credit(output);
            }
            if (show.ChangeOutfits && settings.Group.Outfits.Advance(settings.Group))
            {
                saveFailed = !settings.Save();
                if (backstage != null && !backstage.IsDisposed) backstage.RefreshLineup();
            }
            Point pointer = Cursor.Position;
            long tick = clock.ElapsedMilliseconds;
            string feedback = media == null ? "Rehearsal" : media.Feedback;
            bool mixer = SpecialStages.UsesMixer(stage.Venue);
            bool wasInteractive = signs.Signs.Interactive;
            if (settings.FanControls && !menu.Visible)
                signs.Track(layout, pointer, tick, show.State, stage.Fans, player, feedback,
                    mixer ? ControlStyle.Mixer :
                    stage.Venue == SpecialStages.Jazz ? ControlStyle.Bubbles : ControlStyle.Signs);
            else signs.Dismiss();
            // The regulars and the jazz candles share the existing 10 Hz idle poll.
            bool idle = show.State == Act.Empty;
            if (!idle || !idleDrawn || (show.Lingering && SpecialStages.HasAudience(stage.Venue)) || stage.Venue == SpecialStages.Jazz ||
                (mixer && (wasInteractive || signs.Signs.Interactive || menu.Visible)))
            {
                stage.Band.Bind(show, settings.Group);
                overlay.Present(stage.Draw(show, settings.Star, layout));
            }
            idleDrawn = idle;
            timer.Interval = idle ? 100 : 30;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                StopInput();
                signs.Dispose();
                youtube.Dispose();
                if (progress.Dirty) progress.Save();
                if (backstage != null) backstage.Dispose();
                if (editor != null) editor.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                icon.Dispose();
                if (overlay != null) overlay.Dispose();
                stage.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
