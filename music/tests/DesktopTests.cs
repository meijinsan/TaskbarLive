using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class DesktopTests
    {
        private static void CaptureMenu(ToolStrip bar, string name)
        {
            using (var image = new Bitmap(bar.Width, bar.Height))
            {
                bar.DrawToBitmap(image, bar.ClientRectangle);
                image.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name + ".png"),
                    System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point point);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

        private static void Demote(Overlay stage)
        {
            // HWND_BOTTOM, keeping the test window's position, size and focus.
            Check(SetWindowPos(stage.Handle, new IntPtr(1), 0, 0, 0, 0, 0x13) &&
                (GetWindowLong(stage.Handle, -20) & 8) == 0, "could not demote the test stage");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Desktop: " + message);
        }

        // No mouse or keyboard messages are sent to other apps.
        public static void Run()
        {
            using (var stage = new Stage())
            {
                var show = new Performance();
                show.Rehearse(0);
                show.Rehearse(3);
                foreach (Screen screen in Screen.AllScreens)
                foreach (int scale in new[] { 0, Layout.Compact, 1, 2 })
                for (int position = 0; position < 3; position++)
                {
                    var plan = new Layout(Desktop.Area(screen), scale, position);
                    CheckScreen(screen, plan, stage.Draw(show, new Idol(), plan));
                }
            }
            CheckHost();
        }

        private static void Pump(int milliseconds)
        {
            var timer = Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < milliseconds)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
        }

        private static T Read<T>(Live app, string field)
        {
            return (T)typeof(Live).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
        }

        private static void CheckHost()
        {
            // Dev seeds a dirty profile. Give it a real save target so the tray
            // can show normal status without touching the player's progress.
            string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tray-" + Guid.NewGuid().ToString("N"));
            string folder = Path.Combine(root, Program.ProfileName);
            string file = Path.Combine(folder, "progress.txt");
            try { CheckMenuHost(Progress.LoadProfile(root)); }
            finally
            {
                if (File.Exists(file)) File.Delete(file);
                if (File.Exists(file + ".bak")) File.Delete(file + ".bak");
                if (Directory.Exists(folder)) Directory.Delete(folder);
                if (Directory.Exists(root)) Directory.Delete(root);
            }
        }

        private static void CheckMenuHost(Progress profile)
        {
            int skill = profile.Level(Stat.Performance);
            using (var open = new EventWaitHandle(false, EventResetMode.AutoReset))
            using (var app = new Live(open, true, profile))
            {
                Pump(2500);
                var show = Read<Performance>(app, "show");
                Check(show.Dancing, "timer did not start rehearsal");
                // Exercise the real animation timer without saving any settings.
                var settings = Read<Settings>(app, "settings");
                var stage = Read<Overlay>(app, "overlay");
                Demote(stage);
                settings.Performance = PerformanceMode.Guitar;
                Pump(460);
                Check(skill > 0 ? show.PlayingGuitar : !show.PlayingInstrument && !show.Singing,
                    "guitar availability during rehearsal");
                settings.Performance = PerformanceMode.Vocals;
                Pump(460);
                Check(!show.PlayingGuitar && show.Singing, "rehearsal vocal setting");
                Check((GetWindowLong(stage.Handle, -20) & Overlay.Styles) == Overlay.Styles,
                    "stage timer did not restore the demoted window");
                open.Set();
                var menu = Read<ContextMenuStrip>(app, "menu");
                var opening = Stopwatch.StartNew();
                while (!menu.Visible && opening.ElapsedMilliseconds < 1500) Pump(20);
                Check(menu.Visible && menu.Items[0].Text.StartsWith(Program.Title), "second launch menu");
                ToolStripMenuItem helper = null;
                ToolStripMenuItem audience = null;
                int lineupEntries = 0;
                bool paused = false, audienceSigns = false;
                foreach (ToolStripItem item in menu.Items)
                {
                    if (item.Text == "Lineup…" && item.Enabled) lineupEntries++;
                    Check(!item.Text.StartsWith("Customize idol", StringComparison.OrdinalIgnoreCase),
                        "separate idol editor still present in the tray");
                    Check(item.Text != "Performance" && item.Text.IndexOf("rehearsal", StringComparison.OrdinalIgnoreCase) < 0,
                        "retired tray command");
                    if (item.Text == "Hover over fans for playback signs") audienceSigns = true;
                    Check(!item.Text.Contains("stage LEDs"), "retired stage control preference");
                    if (item.Text == "Fans paused · Demo") paused = true;
                    if (item.Text == "YouTube helper") helper = item as ToolStripMenuItem;
                    if (item.Text == "Preview audience") audience = item as ToolStripMenuItem;
                }
                Check(lineupEntries == 1, "expected one combined Lineup command");
                Check(paused && audienceSigns && helper != null, "fan status, audience signs or helper submenu missing");
                helper.ShowDropDown();
                CaptureMenu(menu, "Tray");
                CaptureMenu(helper.DropDown, "TrayHelper");
                foreach (string browser in new[] { "Chrome", "Edge", "Firefox" })
                {
                    bool found = false;
                    foreach (ToolStripItem item in helper.DropDownItems)
                        if (item is ToolStripMenuItem && item.Text.Contains(browser + " host")) found = true;
                    Check(found, "missing " + browser + " host control");
                }
                helper.HideDropDown();
                foreach (ToolStripItem item in helper.DropDownItems)
                    Check(!item.Text.Contains("steady beat"), "retired fan credit filter");
                menu.Close();
#if DEV_BUILD
                Check(audience != null && audience.DropDownItems.Count == Progress.Ranks.Length + 1, "audience menu");
                for (int rank = 0; rank < Progress.Ranks.Length; rank++)
                {
                    audience.DropDownItems[rank + 1].PerformClick();
                    Pump(75);
                    Check(Read<Stage>(app, "stage").Fans == Progress.Attendance[rank] && profile.Rank == 6,
                        "preview did not persist across frames or changed real rank");
                }
                audience.DropDownItems[0].PerformClick();
                Check(Read<Stage>(app, "stage").Fans == profile.Audience, "restore audience");
#else
                Check(audience == null, "dev audience preview appeared in production");
#endif
                // The command-line demo now ends on its own.
                var waiting = Stopwatch.StartNew();
                while (Read<Stopwatch>(app, "rehearsal") != null && waiting.Elapsed.TotalSeconds < 32) Pump(200);
                Pump(1450);
                var audio = Read<AudioSource>(app, "audio");
                var media = Read<MediaSource>(app, "media");
                Check(audio != null && media != null, "live inputs did not start");
                Console.WriteLine("PASS  Rehearsal, menu and return to live mode. {0}. {1}.", audio.Status, media.Status);
            }
        }

        private static void CheckScreen(Screen screen, Layout plan, Bitmap frame)
        {
            var area = Desktop.Area(screen);
            var bounds = new Rectangle(plan.Location, plan.Size);
            Check(area.Contains(bounds) && bounds.Bottom == area.Bottom, "stage outside work area");
            var focus = Desktop.GetForegroundWindow();
            using (var window = new Overlay(plan, Program.Title))
            {
                int center = plan.Alignment == 0 ? Stage.W - 1 - Stage.Center :
                    plan.Alignment == 1 ? Stage.Center - Stage.CenterShift : Stage.Center;
                int u = center * frame.Width / Stage.W, v = (Stage.H - 7) * frame.Height / Stage.H;
                Check(frame.GetPixel(u, v).A >= 250, "missing stage platform");
                var point = new Point(bounds.Left + u * plan.Scale, bounds.Top + v * plan.Scale);
                var underneath = WindowFromPoint(point);
                window.Present(frame);
                Application.DoEvents();
                Check(IsWindowVisible(window.Handle), "stage did not appear");
                Check((GetWindowLong(window.Handle, -20) & Overlay.Styles) == Overlay.Styles,
                    "layered, topmost or click-through styles missing");
                // An idle stage has no new pixels to present. Its display
                // check must repair the window without a redraw.
                Demote(window);
                window.EnsureTopmost();
                Check((GetWindowLong(window.Handle, -20) & Overlay.Styles) == Overlay.Styles,
                    "stage did not recover with the same styles");
                Desktop.Rect actual;
                Check(Desktop.GetWindowRect(window.Handle, out actual) && actual.Bounds == bounds, "wrong position");
                Check(WindowFromPoint(point) == underneath && underneath != window.Handle, "stage intercepted input");
                Check(Desktop.GetForegroundWindow() == focus, "stage took focus");
                window.Hide();
                window.EnsureTopmost();
                Check(!IsWindowVisible(window.Handle), "stage did not hide");
                window.Present(frame);
                Check(IsWindowVisible(window.Handle) && Desktop.GetForegroundWindow() == focus, "show after hiding");
            }
            Console.WriteLine("PASS  {0} × {1} {2} stage, idle z-order recovery, click-through, focus and hide/show",
                plan.Size.Width, plan.Size.Height, new[] { "left", "center", "right" }[plan.Alignment]);
        }
    }
}
