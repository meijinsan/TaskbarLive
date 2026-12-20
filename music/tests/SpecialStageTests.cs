using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class SpecialStageTests
    {
        private static readonly string Output = AppDomain.CurrentDomain.BaseDirectory;
        private static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException("Special stages: " + why);
        }

        private static void Profile(Action<Progress, string> exercise)
        {
            string path = Path.Combine(Output, "venue-" + Guid.NewGuid() + ".txt");
            try
            {
                // Pre-stage (0.22) save with a model already bought.
                File.WriteAllText(path, "3\n36000000\n13\n0\n360000000\n125500\n6\n3\n6\n1" +
                    new string('0', 37) + "\n");
                exercise(Progress.Load(path), path);
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
            }
        }

        private static void Choices(Progress p, string path)
        {
            Check(p.StageStyle == 13 && p.OwnsModel(PerformanceMode.Vocals, 1), "0.22 profile");
            const UpgradeKind stage = UpgradeKind.Stage;
            for (int n = 1; n <= 5; n++)
            {
                p.ActiveMembers = n;
                Check(p.StageStyle == 13, "changing size lost ordinary venue");
                for (int k = 1; k <= 5; k++)
                {
                    int venue = SpecialStages.Studio + k - 1;
                    Check(p.CanEquipStage(venue) == (n == k), "size gate");
                    Check(p.EquipAndSave(stage, venue) == (n == k), "wrong-size equip");
                }
                p = Progress.Load(path);
                p.ActiveMembers = n;
                Check(p.StageStyle == 13 + n && p.FanPoints == 874500 && p.Fans == 1000000 &&
                    p.OwnsModel(PerformanceMode.Vocals, 1), "save/restore or accidental charge");
            }
            p.ActiveMembers = 2;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                Check(!p.EquipAndSave(stage, 10) && p.StageStyle == SpecialStages.Jazz, "failed write changed the stage");
            Check(p.EquipAndSave(stage, 10), "return to ordinary venue");
            p = Progress.Load(path);
            for (int n = 1; n <= 5; n++)
                Check(p.StageFor(n) == (n == 2 ? 10 : 13 + n), "independent choices");
            string[] fields = File.ReadAllLines(path);
            fields[10] = "32";
            File.WriteAllLines(path, fields);
            var recovered = Progress.Load(path);
            Check(recovered.Dirty && recovered.StageFor(2) == SpecialStages.Jazz &&
                recovered.FanPoints == p.FanPoints, "invalid special selection ignored backup");
        }

        private static void Clock()
        {
            var show = new Performance();
            var media = new MediaFrame { Available = true, Playing = true, Title = "A", Source = "Player" };
            for (int i = 0; i <= 120; i++)
                show.Update(i * .05, new AudioFrame { Active = true, Beats = i * .1, Bpm = 120 }, media);
            double start = show.StageBeat;
            Check(Math.Abs(start - 12) < .001 && start == show.OrbitBeat, "platform lost tempo");
            media.Playing = false;
            media.Paused = true;
            show.Update(6.1, new AudioFrame(), media);
            show.Update(8.1, new AudioFrame(), media);
            Check(show.State == Act.Pause && show.StageBeat == start && show.OrbitBeat == start &&
                !show.OrbitCall && show.SceneBeat > start, "pause drift or false bow");
            media.Paused = false;
            media.Playing = true;
            show.Update(8.2, new AudioFrame { Active = true, Beats = 0, Bpm = 90 }, media);
            Check(Math.Abs(show.StageBeat - start - .15) < .001, "resumed with a jump");
            double stop = show.OrbitBeat;
            media.Playing = false;
            media.Ended = true;
            show.Update(8.3, new AudioFrame(), media);
            show.Update(9.8, new AudioFrame(), media);
            Check(show.OrbitBeat == stop && show.OrbitCall && show.OrbitWalk == 1 &&
                show.OrbitPose(show, false).Bow > .9, "front row did not bow on a stopped ring");
            show.Update(16.4, new AudioFrame(), media);
            Check(show.State == Act.Exit && show.OrbitBeat == stop, "departure or ring drift");
            show.Update(20.1, new AudioFrame(), media);
            Check(show.State == Act.Empty && show.StageBeat == 0 && !show.OrbitCall, "idle reset");
        }

        private static int Hash(Bitmap b, int x0, int y0, int w, int h)
        {
            int hash = 0;
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                hash = unchecked(hash * 31 + b.GetPixel(x, y).ToArgb());
            return hash;
        }

        private static void Performances()
        {
            var settings = new Settings();
            var group = settings.Group;
            group.Roles = new[] { PerformanceMode.Acoustic, PerformanceMode.Piano, PerformanceMode.Vocals,
                PerformanceMode.Drums, PerformanceMode.Bass };
            var scenes = new HashSet<int>();
            using (var stage = new Stage { Band = new Lineup(), Fans = 75, Promotion = "Rank S" })
            for (int n = 1; n <= 5; n++)
            {
                group.Count = n;
                string before = String.Join("\n", settings.Lines());
                stage.Venue = SpecialStages.Studio + n - 1;
                var dance = new Performance { Skill = 6, Mode = group.Roles[0] };
                int legs = 0;
                foreach (double time in new[] { 0, 1.5, 3.2, 3.72, 5.1, 9.5, 12, 13.5, 17, 21.2, 24 })
                {
                    dance.Rehearse(time);
                    stage.Band.Bind(dance, group);
                    var frame = stage.Draw(dance, settings.Star);
                    if (n <= 2)
                        Check(Hash(frame, 0, 0, 335, Stage.H) == 0, "unexpected crowd or signs outside the room");
                    if (time == 3.2)
                    {
                        Check(scenes.Add(Hash(frame, 386, 0, 250, Stage.H)), "duplicate special stage");
                        if (n == 2) legs = Hash(frame, 457, 78, 43, 13);
                    }
                    if (time == 3.72 && n == 2) Check(legs != Hash(frame, 457, 78, 43, 13), "static piano singer");
                    if (time == 24 && n > 2) Check(Hash(frame, 0, 0, 380, Stage.H) != 0, "other venues lost regulars");
                }
                Check(before == String.Join("\n", settings.Lines()), "staging changed saved member data");
            }
        }

        private static void Seating()
        {
            Check(SpecialStages.Attendance(SpecialStages.Studio, 75) == 0 &&
                SpecialStages.Attendance(SpecialStages.Jazz, 5) == 3 &&
                SpecialStages.Attendance(SpecialStages.Jazz, 75) == 3 &&
                SpecialStages.Attendance(SpecialStages.Islands, 75) == 75, "room capacity");
            var group = new Roster { Count = 3 };
            var show = new Performance { Mode = PerformanceMode.Vocals };
            show.Rehearse(0);
            show.Rehearse(3);
            using (var stage = new Stage { Venue = SpecialStages.Islands, Band = new Lineup(), Fans = 0 })
            {
                stage.Band.Bind(show, group);
                // Compare the exact same pose and lights with the three banks
                // empty and occupied. Keep the samples clear of the runways.
                var empty = stage.Draw(show, group.Idols[0]);
                int left = Hash(empty, 401, 22, 60, 40);
                int right = Hash(empty, 561, 22, 60, 40);
                int center = Hash(empty, 497, 68, 28, 22);
                int walkway = Hash(empty, 482, 94, 58, 6);
                int front = Hash(empty, 450, 115, 120, 13);
                stage.Fans = 60;
                var filled = stage.Draw(show, group.Idols[0]);
                Check(Hash(filled, 401, 22, 60, 40) != left && Hash(filled, 561, 22, 60, 40) != right &&
                    Hash(filled, 497, 68, 28, 22) != center, "missing triangle audience");
                Check(Hash(filled, 482, 94, 58, 6) != walkway, "pit hidden behind the runway");
                Check(Hash(filled, 450, 115, 120, 13) != front, "missing front rail");
            }
        }

        private static void Candlelight()
        {
            var show = new Performance();
            var left = new HashSet<int>();
            var right = new HashSet<int>();
            using (var stage = new Stage { Venue = SpecialStages.Jazz, Fans = 0 })
            {
                var idol = new Idol();
                for (int i = 0; i < 20; i++)
                {
                    show.Update(i / 10.0, new AudioFrame(), MediaFrame.Empty);
                    var frame = stage.Draw(show, idol);
                    int a = Hash(frame, Stage.Center - 54, 108, 15, 19);
                    int b = Hash(frame, Stage.Center + 50, 105, 15, 19);
                    left.Add(a);
                    right.Add(b);
                    frame = stage.Draw(show, idol);
                    Check(a == Hash(frame, Stage.Center - 54, 108, 15, 19) &&
                        b == Hash(frame, Stage.Center + 50, 105, 15, 19), "unstable candle on repaint");
                }
            }
            Check(left.Count > 4 && right.Count > 4, "frozen candlelight without music");
        }

        private static void BarService()
        {
            var show = new Performance();
            var idol = new Idol();
            using (var stage = new Stage { Venue = SpecialStages.Jazz, Fans = 3 })
            {
                int x = Stage.Center + 9;
                int first = 0;
                foreach (int round in new[] { 0, 1 })
                {
                    var poses = new HashSet<int>();
                    foreach (double time in new[] { 1.4, 3.7, 5.5, 6.6 })
                    {
                        show.Update(8 * round + time, new AudioFrame(), MediaFrame.Empty);
                        var frame = stage.Draw(show, idol);
                        int pose = Hash(frame, x - 23, 21, 47, 34);
                        Check(poses.Add(pose), "static bar service");
                        if (time != 3.7) continue;
                        int side = round == 0 ? 1 : -1;
                        Check(frame.GetPixel(x + side * 8, 32).R == 255 &&
                            frame.GetPixel(x - side * 8, 32).R != 255, "pour missed its glass");
                        if (round == 0) first = pose;
                    }
                }
                show.Update(19.7, new AudioFrame(), MediaFrame.Empty);
                Check(Hash(stage.Draw(show, idol), x - 23, 21, 47, 34) == first, "bar service did not loop");
            }
        }

        private static void Studio()
        {
            var display = Stage.StudioDisplay(2);
            var star = new Idol();
            var reactions = new HashSet<int>();
            using (var stage = new Stage { Venue = SpecialStages.Studio })
            {
                Func<Performance, int> screen = s => Hash(stage.Draw(s, star), display.X, display.Y,
                    display.Width, display.Height);
                // Chat follows audio even when no Windows media session exists.
                foreach (int style in new[] { 0, 1, 2, 3 })
                {
                    var show = new Performance();
                    var signal = new AudioFrame { Active = true, Bpm = 120, Vocals = style == 0 ? .85 : 0,
                        Energy = style == 1 ? .9 : .1, Bass = style == 2 ? .9 : 0 };
                    show.Update(0, signal, MediaFrame.Empty);
                    signal.Beats = 8;
                    show.Update(4, signal, MediaFrame.Empty);
                    int state = screen(show);
                    Check(reactions.Add(state) && screen(show) == state, "studio audio reaction or repaint");
                    signal.Vocals = 1;
                    show.Update(4, signal, MediaFrame.Empty);
                    Check(screen(show) == state, "existing messages changed with an audio sample");
                }
                var live = new Performance();
                int idle = screen(live);
                live.Rehearse(0);
                live.Rehearse(4);
                int before = screen(live);
                star.Name = "星 & Sky";
                Check(screen(live) != before, "chat ignored the soloist");
                live.Rehearse(4.86);
                int mid = screen(live);
                live.Update(5, new AudioFrame(), new MediaFrame { Available = true, Paused = true });
                live.Update(6, new AudioFrame(), new MediaFrame { Available = true, Paused = true });
                Check(live.State == Act.Pause && screen(live) == mid, "chat jumped during pause");
                live.Rehearse(7);
                Check(screen(live) != mid, "chat failed to resume");
                live.Rehearse(12);
                int bow = screen(live);
                live.Rehearse(13);
                Check(screen(live) != bow, "missing chat curtain call");
                live.Rehearse(24);
                Check(screen(live) == idle, "studio monitor stayed live after exit");
            }
        }

        public static void Run()
        {
            var starter = new Progress();
            Check(starter.CanEquipStage(SpecialStages.Studio) && !starter.CanEquipStage(SpecialStages.Jazz),
                "solo venue at debut");
            Profile(Choices);
            Clock();
            Performances();
            Seating();
            Candlelight();
            BarService();
            Studio();
            Console.WriteLine("PASS  Studio chat reactions, pause and encore, and both rounds of jazz bar service");
            Console.WriteLine("PASS  Five special stages, size gates, old saves, jazz tables, candlelight, triangle seating and rotating curtain call");
        }

        public static void Editor()
        {
            Profile(delegate(Progress p, string path) {
                var settings = new Settings();
                var group = settings.Group;
                group.Count = p.ActiveMembers = 2;
                group.Roles[0] = PerformanceMode.Acoustic;
                group.Roles[1] = PerformanceMode.Drums;
                bool lineup = false;
                using (var room = new Backstage(p, () => settings.Star, delegate {}, null, () => group.Roles[0],
                    mode => group.Roles[0] = mode, () => lineup = true, settings))
                {
                    room.Show();
                    Action<string> click = name => ((Button)room.Controls[name]).PerformClick();
                    click("stages");
                    click("specials");
                    Check(room.Controls["item18"].Visible && !room.Controls["item13"].Visible, "special page");
                    click("item18");
                    click("equip");
                    Check(p.StageStyle == 13 && group.Count == 2 && !room.Controls["equip"].Enabled, "quintet preview leaked");
                    click("unlock");
                    Check(lineup, "size mismatch shortcut");
                    click("item15");
                    click("equip");
                    Check(p.StageStyle == SpecialStages.Jazz && group.Roles[0] == PerformanceMode.Acoustic &&
                        group.Roles[1] == PerformanceMode.Drums, "duo staging changed roles");
                    Application.DoEvents();
                    using (var image = new Bitmap(room.Width, room.Height))
                    {
                        room.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                        image.Save(Path.Combine(Output, "Specials.png"), ImageFormat.Png);
                    }
                    click("instruments");
                    Check(room.Controls["item7"].Visible && room.Controls["item7"].AccessibleName.Contains("Acoustic guitar"),
                        "acoustic guitar not visible in Variety");
                    click("stages");
                    Check(room.Controls["item15"].Visible, "return to equipped page");
                    group.Count = p.ActiveMembers = 3;
                    room.RefreshLineup();
                    Check(p.StageStyle == 13 && room.Controls["equip"].Enabled, "new lineup selection");
                    click("equip");
                    Check(p.StageStyle == SpecialStages.Islands, "trio equip");
                    room.Close();
                }
            });
            Console.WriteLine("PASS  Backstage special previews, lineup shortcut, equipment changes and acoustic guitar");
        }
    }
}
