using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class RequestTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Playback controls: " + message);
        }

        private static MediaFrame Track()
        {
            return new MediaFrame { Available = true, Playing = true, Source = "Fixture", Title = "First",
                SessionKey = new object(), CanPrevious = true, CanPlay = true, CanPause = true, CanNext = true };
        }

        public static void Run()
        {
            WardrobeTests.Run();
            Placement();
            JazzTables();
            StudioMixer();
            var saved = new Settings { FanControls = false, Performance = PerformanceMode.Drums };
            saved.Group.Styles[0] = PlayingStyle.Wide;
            saved.Group.Styles[4] = PlayingStyle.Poise;
            string[] lines = saved.Lines();
            lines[13] = "1"; // An older profile with the retired stage controls enabled.
            lines[14] = "0"; // Previous YouTube beat option, kept for older builds.
            var settings = new Settings();
            settings.Read(lines);
            Check(!settings.FanControls && settings.Lines()[13] == "0" && settings.Lines()[14] == "0" &&
                settings.Performance == PerformanceMode.Drums, "legacy flag shifted or overrode saved preferences");
            Check(settings.Group.Styles[0] == PlayingStyle.Wide && settings.Group.Styles[4] == PlayingStyle.Poise,
                "offstage stance lost");
            lines[Roster.EndOfSettings + 1] = "99";
            settings.Read(lines);
            Check(settings.Group.Styles[0] == PlayingStyle.Auto && settings.Group.Styles[4] == PlayingStyle.Poise,
                "invalid stance affected another member");
            Array.Resize(ref lines, Roster.EndOfSettings + 1);
            settings.Read(lines);
            Check(!settings.FanControls && Array.TrueForAll(settings.Group.Styles, s => s == PlayingStyle.Auto),
                "profile without stances");
            Array.Resize(ref lines, Roster.EndOfSettings);
            settings.Read(lines);
            Check(settings.FanControls && new Settings().FanControls, "upgrade defaults");

            string commands = "";
            var signs = new RequestState((action, player) => commands += player.Command(action).ToString());
            var track = Track();
            var front = new Point(RequestState.Anchor(15), 105);
            signs.Update(0, 15, Act.Live, front, track);
            signs.Update(179, 15, Act.Live, front, track);
            Check(signs.Lift == 0 && !signs.Press(front), "early hover");
            signs.Update(200, 15, Act.Live, Point.Empty, track);
            signs.Update(400, 15, Act.Live, front, track, true);
            signs.Update(800, 15, Act.Live, front, track, true);
            Check(!signs.Interactive, "opened while dragging through the audience");
            signs.Update(900, 15, Act.Live, front, track);
            signs.Update(1120, 15, Act.Live, front, track);
            Check(signs.Tuck(1) > 0 && signs.Tuck(1) < 1 && signs.BoardLift(1) == 0 && !signs.Interactive,
                "lightstick should lower before the board appears");
            signs.Update(1200, 15, Act.Live, front, track);
            Check(signs.Tuck(1) == 1 && signs.BoardLift(1) > signs.BoardLift(0) &&
                signs.BoardLift(0) > signs.BoardLift(2) && !signs.Press(front), "staggered lift or early click");
            signs.Update(1350, 15, Act.Live, front, track);
            Check(signs.Interactive && signs.Lift == 1 && signs.Highlight(1) == 1, "missing highlight");
            var next = new Point(signs.X(2), 82);
            signs.Update(1500, 16, Act.Live, next, track);
            Check(signs.X(2) == next.X && signs.Highlight(2) == 1, "moved under the pointer");
            Check(signs.Press(next) && !signs.Release(front), "drag across two signs");
            Check(signs.Press(next), "press next");
            track.Title = "Second";
            signs.Update(1510, 16, Act.Live, next, track, true);
            Check(!signs.Release(next), "stale target");
            track.CanNext = false;
            signs.Update(1520, 16, Act.Live, next, track);
            Check(!signs.Press(next) && commands == "", "disabled command");
            Check(signs.Press(front) && signs.Release(front), "pause");
            track.Playing = false;
            track.Paused = true;
            signs.Update(1600, 16, Act.Pause, front, track);
            Check(signs.Press(front) && signs.Release(front) && commands == "PausePlay", "paused player");
            signs.Update(1610, 16, Act.Pause, Point.Empty, track);
            signs.Update(1720, 16, Act.Pause, Point.Empty, track);
            Check(!signs.Interactive, "late input dismissal");
            signs.Update(1830, 16, Act.Pause, Point.Empty, track);
            Check(signs.BoardLift(1) > 0 && signs.BoardLift(1) < 1 && signs.Tuck(1) == 1 &&
                !signs.Press(front), "lowering sign still clickable or lightstick returned early");
            signs.Update(1960, 16, Act.Pause, Point.Empty, track);
            Check(signs.Lift == 0, "signs never lowered");
            foreach (Act act in new[] { Act.Empty, Act.Entrance, Act.Exit })
            {
                signs.Update(2000, 15, act, front, track);
                signs.Update(2600, 15, act, front, track);
                Check(!signs.Interactive && signs.Lift == 0, "controls without a settled crowd");
            }
            for (int fans = 5; fans <= 75; fans++)
            foreach (int x in new[] { RequestState.Anchor(fans), 380, RequestState.FirstSeat(fans) })
            {
                signs.Dismiss();
                signs.Update(0, fans, Act.Pause, new Point(x, 115), track);
                signs.Update(400, fans, Act.Pause, new Point(x, 115), track);
                Check(signs.Interactive && signs.X(0) > 21 && signs.X(2) < 360, "front-row bounds");
                Check(signs.X(0) >= RequestState.FirstSeat(fans) - 12 && signs.X(2) <= 345,
                    "outside sign beyond the last occupied seat");
            }
            signs.Update(500, 75, Act.Live, Point.Empty, track);
            signs.Update(690, 75, Act.Live, Point.Empty, track);
            double lowering = signs.Lift;
            signs.Update(720, 75, Act.Live, new Point(signs.X(1), 86), track);
            Check(signs.Lift > lowering && signs.Lift < 1, "returning pointer should reverse the gesture");
            signs.Update(840, 75, Act.Live, new Point(signs.X(1), 86), track);
            signs.Update(870, 75, Act.Exit, Point.Empty, track);
            Check(!signs.Interactive && signs.Lift > 0 && signs.Lift < 1, "crowd exit should lower signs safely");
            Console.WriteLine("PASS  Sign timing, paused controls, hover bounds, stale clicks, drag cancellation and preferences");
        }

        private static void Placement()
        {
            var seats = new bool[5, Stage.W];
            var arrivals = new bool[Crowd.Capacity + 1];
            int left = 0, right = 0, rail = 0;
            foreach (var seat in Crowd.Centered)
            {
                Check(seat.Arrival > 0 && !arrivals[seat.Arrival] && !seats[seat.Row, seat.X], "duplicate center seat");
                seats[seat.Row, seat.X] = arrivals[seat.Arrival] = true;
                if (seat.Row >= 3) rail++;
                else if (seat.X < Stage.CenterShift) left++;
                else if (seat.X >= Stage.W - Stage.CenterShift) right++;
                else Check(false, "a flank seat moved onto the stage");
            }
            Check(left == right && left + right + rail == Crowd.Capacity && rail == 19, "center audience totals");

            var signs = new RequestState();
            var track = Track();
            var show = new Performance();
            var sound = new AudioFrame { Active = true, Beats = 4, Energy = 0.5, Bpm = 120 };
            var idol = new Idol();
            show.Update(0, sound, track);
            show.Update(show.ArrivalLength, sound, track);
            using (var stage = new Stage { Requests = signs })
            for (int fans = 5; fans <= Crowd.Capacity; fans++)
            foreach (int alignment in new[] { 0, 1, 2 })
            {
                int anchor = RequestState.Anchor(fans, alignment);
                int[] points = alignment == 1 ? new[] { anchor, Crowd.Mirror(anchor) }
                    : alignment == 0 ? new[] { anchor, Crowd.Mirror(380), Crowd.Mirror(RequestState.FirstSeat(fans)) }
                    : new[] { anchor, 380, RequestState.FirstSeat(fans) };
                foreach (int x in points)
                {
                    signs.Dismiss();
                    var pointer = new Point(x, 105);
                    signs.Update(0, fans, Act.Live, pointer, track, alignment: alignment);
                    signs.Update(500, fans, Act.Live, pointer, track, alignment: alignment);
                    Check(signs.Interactive && signs.X(0) > 27 && signs.X(2) < Stage.W - 28 &&
                        Math.Abs(signs.Center - x) <= 102, "clipped or unreachable controls at " + fans +
                        " fans, position " + alignment + ", pointer " + x + ", anchor " + signs.Center);
                    CheckScales(signs, alignment);
                    if ((fans == 5 || fans == 75) && (x == anchor || alignment == 1))
                    {
                        stage.Fans = fans;
                        var frame = stage.Draw(show, idol, new Layout(new Rectangle(0, 0, 1920, 1080), 1, alignment));
                        // The skip bars are on the outside of the arrows. A
                        // reflected icon or a missing carrier fails this check.
                        Check(frame.GetPixel(signs.X(0) - 8, 92).R == 255 &&
                            frame.GetPixel(signs.X(1) + 4, 85).R == 0x28 &&
                            frame.GetPixel(signs.X(2) + 8, 92).R == 255, "art and targets disagree");
                    }
                }
            }
            signs.Dismiss();
            var deck = new Point(Stage.W / 2, 104);
            signs.Update(0, 75, Act.Live, deck, track, alignment: 1);
            signs.Update(500, 75, Act.Live, deck, track, alignment: 1);
            Check(signs.Lift == 0, "center stage opened playback controls");
            Console.WriteLine("PASS  Split seating, upright playback signs and scaled targets across all positions");
        }

        private static void JazzTables()
        {
            Check(RequestState.RoomCenter(0) == Crowd.Mirror(RequestState.RoomCenter(2)) &&
                RequestState.RoomCenter(1) == RequestState.RoomCenter(2) - Stage.CenterShift,
                "table anchor did not follow the stage");
            foreach (int alignment in new[] { 0, 1, 2 })
            {
                string sent = "";
                var signs = new RequestState((action, player) => sent += player.Command(action));
                var track = Track();
                var table = new Point(RequestState.RoomCenter(alignment), 115);
                var row = new Point(RequestState.Anchor(75, alignment), 105);
                signs.Update(0, 3, Act.Live, row, track, false, alignment, ControlStyle.Bubbles);
                signs.Update(500, 3, Act.Live, row, track, false, alignment, ControlStyle.Bubbles);
                Check(signs.Lift == 0, "invisible front row opened bubbles");
                signs.Update(600, 3, Act.Live, table, track, false, alignment, ControlStyle.Bubbles);
                signs.Update(779, 3, Act.Live, table, track, false, alignment, ControlStyle.Bubbles);
                Check(signs.Lift == 0, "early table hover");
                signs.Update(1100, 3, Act.Live, table, track, false, alignment, ControlStyle.Bubbles);
                Check(signs.Bubbles && signs.Interactive && signs.Hit(table) < 0 &&
                    signs.X(0) < signs.X(1) && signs.X(1) < signs.X(2), "table target order or click-through");
                CheckScales(signs, alignment);
                var prev = new Point(signs.X(0), RequestState.BubbleY);
                var middle = new Point(signs.X(1), RequestState.BubbleY);
                var next = new Point(signs.X(2), RequestState.BubbleY);
                var show = new Performance();
                show.Rehearse(0);
                show.Rehearse(3);
                using (var stage = new Stage { Venue = SpecialStages.Jazz, Fans = 3, Requests = signs })
                {
                    var frame = stage.Draw(show, new Idol(), new Layout(new Rectangle(0, 0, 1920, 1080), 1, alignment));
                    // Outer stop bars and both pause strokes must stay under the
                    // corresponding targets even when the room is reflected.
                    Check(frame.GetPixel(prev.X - 8, prev.Y).R == 0x34 &&
                        frame.GetPixel(next.X + 8, next.Y).R == 0x34 &&
                        frame.GetPixel(middle.X - 4, middle.Y).R == 0x34 &&
                        frame.GetPixel(middle.X + 4, middle.Y).R == 0x34 &&
                        frame.GetPixel(middle.X, middle.Y).R == 255, "bubble icons missed their targets");
                }
                signs.Update(1300, 3, Act.Live, next, track, false, alignment, ControlStyle.Bubbles);
                Check(signs.Hot == 2 && signs.Press(next) && !signs.Release(prev), "drag between bubbles");
                Check(signs.Press(next), "next bubble disabled");
                track.Title = "New song";
                signs.Update(1310, 3, Act.Live, next, track, true, alignment, ControlStyle.Bubbles);
                Check(!signs.Release(next), "stale bubble click");
                track.CanNext = false;
                signs.Update(1320, 3, Act.Live, next, track, false, alignment, ControlStyle.Bubbles);
                Check(!signs.Press(next) && signs.Press(middle) && signs.Release(middle), "disabled next or pause");
                track.Playing = false;
                track.Paused = true;
                signs.Update(1500, 3, Act.Pause, middle, track, false, alignment, ControlStyle.Bubbles);
                Check(signs.Press(middle) && signs.Release(middle) && sent == "PausePlay", "paused bubble");
                Check(signs.Press(prev), "missing previous bubble");
                signs.Update(1510, 75, Act.Pause, row, track, true, alignment);
                Check(!signs.Bubbles && signs.Lift == 0 && !signs.Release(prev), "press survived venue change");
                signs.Update(1600, 75, Act.Pause, row, track, false, alignment);
                signs.Update(2100, 75, Act.Pause, row, track, false, alignment);
                Check(signs.Interactive, "normal signs did not return");
                signs.Update(2110, 3, Act.Pause, table, track, false, alignment, ControlStyle.Bubbles);
                Check(!signs.Interactive && signs.Lift == 0, "stale signs appeared over tables");
            }
            Console.WriteLine("PASS  Jazz table hover, thought bubble actions, player changes and venue switches");
        }

        private static void StudioMixer()
        {
            Check(RequestState.MixerAnchor(0) == Crowd.Mirror(RequestState.MixerAnchor(2)) &&
                RequestState.MixerAnchor(1) == RequestState.MixerAnchor(2) - Stage.CenterShift,
                "mixer did not follow the studio");
            foreach (int alignment in new[] { 0, 1, 2 })
            {
                string sent = "";
                var mixer = new RequestState((action, player) => sent += player.Command(action));
                var track = Track();
                var middle = new Point(RequestState.MixerAnchor(alignment), RequestState.MixerY);
                mixer.Update(0, 0, Act.Live, middle, track, false, alignment, ControlStyle.Mixer);
                Check(mixer.Mixer && mixer.Interactive && mixer.Hot == 1 && mixer.TargetBands == 1 &&
                    mixer.X(0) < middle.X && mixer.X(1) == middle.X && middle.X < mixer.X(2),
                    "instant mixer activation or pad order failed");
                CheckScales(mixer, alignment);
                var prev = new Point(mixer.X(0), middle.Y);
                var next = new Point(mixer.X(2), middle.Y);
                Check(mixer.Press(prev) && !mixer.Release(next), "drag between mixer pads");
                Check(mixer.Press(prev) && mixer.Release(prev) && mixer.Press(middle) && mixer.Release(middle) &&
                    mixer.Press(next) && mixer.Release(next), "mixer control disabled during playback");
                track.Playing = false;
                track.Paused = true;
                mixer.Update(100, 0, Act.Pause, middle, track, false, alignment, ControlStyle.Mixer);
                Check(mixer.Press(middle) && mixer.Release(middle) && sent == "PreviousPauseNextPlay",
                    "wrong mixer actions " + sent);
                Check(mixer.Press(next), "next pad missing while paused");
                track.Title = "Another song";
                mixer.Update(200, 0, Act.Pause, next, track, true, alignment, ControlStyle.Mixer);
                Check(!mixer.Release(next), "stale mixer click");
                track.CanNext = false;
                mixer.Update(300, 0, Act.Pause, next, track, false, alignment, ControlStyle.Mixer);
                Check(!mixer.Press(next) && mixer.Press(prev), "mixer ignored player capabilities");
                mixer.Update(400, 3, Act.Pause, prev, track, true, alignment, ControlStyle.Bubbles);
                Check(!mixer.Release(prev) && mixer.Pressed == -1 && !mixer.Interactive, "stale pad after venue change");
                mixer.Update(500, 0, Act.Live, middle, MediaFrame.Empty, false, alignment, ControlStyle.Mixer);
                Check(!mixer.Interactive && !mixer.Press(middle), "mixer captured clicks without a player");
                for (int mask = 0; mask < 8; mask++)
                {
                    track.CanPrevious = (mask & 1) != 0;
                    track.CanPlay = (mask & 2) != 0;
                    track.CanNext = (mask & 4) != 0;
                    mixer.Update(550 + mask, 0, Act.Pause, middle, track, false, alignment, ControlStyle.Mixer);
                    Check(mixer.TargetMask == mask && mixer.Interactive == (mask != 0),
                        "mixer targets ignored player capabilities " + mask);
                }
                foreach (Act act in new[] { Act.Bow, Act.Break, Act.Exit, Act.Empty, Act.Entrance })
                {
                    mixer.Update(600, 0, act, middle, track, false, alignment, ControlStyle.Mixer);
                    Check(mixer.Interactive && mixer.Press(middle) && mixer.Release(middle),
                        "resume unavailable during " + act);
                }
            }
            Console.WriteLine("PASS  Studio mixer pads, scaled edges, playback availability and stale presses");
        }

        private static void CheckScales(RequestState signs, int alignment)
        {
            foreach (int scale in new[] { 0, Layout.Compact, 1, 2, 3, 4 })
                ScaledTargets(signs, new Layout(new Rectangle(-3040, -890, 3040, 1440), scale, alignment));
            ScaledTargets(signs, new Layout(new Rectangle(-360, 0, 360, 640), 0, alignment));
        }

        private static void ScaledTargets(RequestState signs, Layout plan)
        {
            for (int i = 0; i < 3; i++)
            {
                var cell = SignControls.Project(plan, signs.Target(i));
                if (signs.Bubbles)
                {
                    var middle = new Point(cell.Left + cell.Width / 2, cell.Top + cell.Height / 2);
                    Check(signs.Hit(SignControls.Logical(plan, cell.Location)) == -1 &&
                        signs.Hit(SignControls.Logical(plan, new Point(cell.Right - 1, cell.Bottom - 1))) == -1 &&
                        signs.Hit(SignControls.Logical(plan, new Point(middle.X, cell.Top))) == i &&
                        signs.Hit(SignControls.Logical(plan, new Point(cell.Left, middle.Y))) == i &&
                        signs.Hit(SignControls.Logical(plan, new Point(cell.Right, middle.Y))) == -1,
                        "rounded bubble edges");
                    continue;
                }
                Check(signs.Hit(SignControls.Logical(plan, cell.Location)) == i &&
                    signs.Hit(SignControls.Logical(plan, new Point(cell.Right - 1, cell.Bottom - 1))) == i &&
                    signs.Hit(SignControls.Logical(plan, new Point(cell.Right, cell.Top))) == -1,
                    "scaled playback target edges");
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr key, IntPtr point);

        private static void Mouse(SignControls form, Point point, bool down)
        {
            Point local = form.PointToClient(point);
            SendMessage(form.Handle, down ? 0x201 : 0x202, down ? new IntPtr(1) : IntPtr.Zero,
                new IntPtr((local.Y << 16) | (local.X & 0xffff)));
        }

        // Send mouse messages only to our own temporary form. Its command
        // callback records a string and has no connection to a real player.
        public static void DesktopClicks()
        {
            foreach (var screen in Screen.AllScreens)
            foreach (int scale in new[] { Layout.Compact, 1, 2 })
            foreach (int alignment in new[] { 0, 1, 2 })
            foreach (var style in new[] { ControlStyle.Signs, ControlStyle.Bubbles, ControlStyle.Mixer })
            {
                string sent = "";
                var player = Track();
                var plan = new Layout(Desktop.Area(screen), scale, alignment);
                bool bubbles = style == ControlStyle.Bubbles, mixer = style == ControlStyle.Mixer;
                int fans = mixer ? 0 : bubbles ? 3 : 75;
                int anchor = mixer ? RequestState.MixerAnchor(alignment) :
                    bubbles ? RequestState.RoomCenter(alignment) : RequestState.Anchor(fans, alignment);
                int y = mixer ? RequestState.MixerY : bubbles ? 115 : 105;
                var front = SignControls.Project(plan, new Rectangle(anchor, y, 1, 1)).Location;
                var original = WindowFromPoint(front);
                var focus = Desktop.GetForegroundWindow();
                using (var form = new SignControls((action, frame) => sent += frame.Command(action).ToString()))
                {
                    form.Track(plan, front, 0, Act.Live, fans, player, "", style);
                    if (mixer) Check(form.Visible, "mixer waited for a hover");
                    else Check(!form.Visible && original == WindowFromPoint(front), "premature hit area");
                    form.Track(plan, front, 400, Act.Live, fans, player, "", style);
                    Application.DoEvents();
                    Check(form.Visible && Desktop.GetForegroundWindow() == focus, "focus changed on hover");
                    if (bubbles) Check(WindowFromPoint(front) == original, "table intercepted input");
                    var points = new Point[3];
                    for (int i = 0; i < 3; i++)
                    {
                        var r = SignControls.Project(plan, form.Signs.Target(i));
                        var point = points[i] = new Point(r.Left + r.Width / 2, r.Top + r.Height / 2);
                        var hit = WindowFromPoint(point);
                        Check(hit == form.Handle, "missed " + style + " " + i + " at scale " + scale + ", alignment " +
                            alignment + " (window found: " + (hit != IntPtr.Zero) + ", in bounds: " +
                            form.Bounds.Contains(point) + ", in region: " + form.Region.IsVisible(form.PointToClient(point)) + ")");
                        Check(WindowFromPoint(new Point(r.Right, point.Y)) != form.Handle, "gap intercepted input");
                        if (bubbles) Check(WindowFromPoint(r.Location) != form.Handle, "bubble corner intercepted input");
                        Mouse(form, point, true);
                        Mouse(form, point, false);
                    }
                    Mouse(form, points[0], true);
                    Mouse(form, points[2], false);
                    player.Playing = false;
                    player.Paused = true;
                    form.Track(plan, points[1], 500, Act.Pause, fans, player, "", style);
                    Mouse(form, points[1], true);
                    Mouse(form, points[1], false);
                    Mouse(form, points[2], true);
                    player.SessionKey = new object();
                    form.Track(plan, points[2], 550, Act.Live, fans, player, "", style);
                    Mouse(form, points[2], false);
                    Check(sent == "PreviousPauseNextPlay", "wrong simulated commands " + sent);
                    if (mixer)
                    {
                        // Change the player capabilities without a layout or venue change.
                        player.CanPrevious = player.CanNext = false;
                        form.Track(plan, front, 570, Act.Empty, fans, player, "", style);
                        Check(WindowFromPoint(points[0]) != form.Handle && WindowFromPoint(points[1]) == form.Handle &&
                            WindowFromPoint(points[2]) != form.Handle, "disabled skip pads intercepted input");
                        player.CanNext = true;
                        player.CanPlay = false;
                        form.Track(plan, front, 580, Act.Empty, fans, player, "", style);
                        Check(WindowFromPoint(points[0]) != form.Handle && WindowFromPoint(points[1]) != form.Handle &&
                            WindowFromPoint(points[2]) == form.Handle, "mixer region did not follow new capabilities");
                    }
                    form.Track(plan, front, 600, Act.Exit, fans, mixer ? MediaFrame.Empty : player, "", style);
                    Check(!form.Visible && WindowFromPoint(front) == original &&
                        Desktop.GetForegroundWindow() == focus, "dismissal or focus");
                }
            }
            Console.WriteLine("PASS  Signs, bubbles and mixer pads, click-through gaps and simulated clicks on every display");
        }
    }
}
