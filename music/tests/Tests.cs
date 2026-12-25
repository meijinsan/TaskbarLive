using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visualizer
{
    internal static class Tests
    {
        private static readonly string Output = AppDomain.CurrentDomain.BaseDirectory;

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                if (Array.IndexOf(args, "--movie") >= 0) { Movie.Render(Output); return 0; }
                if (Array.IndexOf(args, "--guitar") >= 0) { Movie.RenderGuitar(Output); return 0; }
                if (Array.IndexOf(args, "--instruments") >= 0) { Movie.RenderInstruments(Output); return 0; }
                if (Array.IndexOf(args, "--studio") >= 0)
                {
                    Application.EnableVisualStyles();
                    Studio();
                    return 0;
                }
                AudioTests.Run();
                PacketGapTests.Run();
                TempoTests.Run();
                Console.WriteLine("PASS  Dance cadence, changing accents, short rests, packet gaps and tempo changes");
                VoiceTests.Run();
                InstrumentAudioTests.Run();
                InstrumentTests.Run();
                Console.WriteLine("PASS  Four lead instruments, fan unlocks, mixed-audio switching and simultaneous vocals");
                Console.WriteLine("PASS  Synthetic vocals, speech, instrumental breaks, guitar transitions and overrides");
                MediaTests.Run();
                PerformanceTests.Run();
                using (var stage = new Stage()) stage.CheckLullArt();
                OutfitLibraryTests.Run();
                RequestTests.Run();
                FanCreditTests.Run();
                YouTubeSignalTests.Run();
                YouTubeSetupTests.Run();
                Startup();
                Console.WriteLine("PASS  Fan eligibility, YouTube helper signals, native messaging and setup checks");
                ProgressTests.Run();
                ModelTests.Run();
                using (var stage = new Stage()) stage.CheckKeyboardArt();
                using (var stage = new Stage()) stage.CheckStageMotion();
                SpecialStageTests.Run();
                HeadphoneTests.Run();
                IslandWaveTests.Run();
                TerraceTests.Run();
                ClubTests.Run();
                ConcertLightTests.Run();
                CrowdWaveTests.Run();
                Console.WriteLine("PASS  Fan ranks, saved unlocks, venue, costume and crowd rendering");
                Console.WriteLine("PASS  Audio formats, beat timing, media state and performance transitions");
                Wardrobe();
                SettingsTests.Run();
                CrashLogTests.Run();
                PaletteTests.Run();
                Placement();
                DanceTests.Run();
                InstrumentTimingTests.Run();
                Render();
                LineupAndApplause();
                PositionTests.Run();
                if (Array.IndexOf(args, "--desktop") >= 0)
                {
                    Application.EnableVisualStyles();
                    DesktopTests.Run();
                    RequestTests.DesktopClicks();
                    Studio();
                }
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        private static void Studio()
        {
            SpecialStageTests.Editor();
            ClubTests.TestDesktop();
            Editor();
            OutfitRoomTests.Run();
        }

        private static void Check(bool ok, string text)
        {
            if (!ok) throw new InvalidOperationException(text);
        }

        private static void Startup()
        {
            // No writes to the account running the tests.
            string exe = Application.ExecutablePath;
            string command = "\"" + exe + "\"";
            Check(WindowsStartup.State(null, null) == false &&
                WindowsStartup.State(RegistryValueKind.String, command.ToUpperInvariant()) == true &&
                WindowsStartup.State(RegistryValueKind.String, exe) == null &&
                WindowsStartup.State(RegistryValueKind.String, command + " --demo") == null &&
                WindowsStartup.State(RegistryValueKind.ExpandString, command) == null &&
                WindowsStartup.State(RegistryValueKind.DWord, 1) == null, "startup ownership");
            Console.WriteLine("PASS  Start with Windows defaults off and recognizes only its own quoted command");
        }

        private static void Wardrobe()
        {
            var settings = new Settings { Scale = 3, Display = "Synthetic", Alignment = 1, HideFullScreen = true,
                Performance = PerformanceMode.Drums,
                Star = new Idol { Name = "星 & Sky", Skin = 7, Hair = 5, Style = 3, Fabric = 1, Eye = 4,
                    Outfit = 2, Accessory = 3 } };
            var loaded = new Settings();
            loaded.Read(settings.Lines());
            Check(String.Join("\n", settings.Lines()) == String.Join("\n", loaded.Lines()), "Settings round trip");
            loaded.Read(new[] { "1", "  ", "-1", "99", "missing", "8" });
            Check(loaded.Star.Style == 0 && loaded.Star.Outfit == 0 && loaded.Star.Hair == 0 &&
                loaded.Star.Name.Length > 0 && loaded.Alignment == 2 && loaded.Lines()[14] == "1" &&
                loaded.Performance == PerformanceMode.Auto, "Corrupt settings");
            Console.WriteLine("PASS  Settings round trip, Unicode name and recovery");
        }

        private static void Placement()
        {
            foreach (var area in new[] { new Rectangle(0, 0, 360, 640), new Rectangle(0, 0, Stage.W, 480),
                new Rectangle(-1366, 40, 1366, 728), new Rectangle(0, -1080, 3840, 1040) })
            for (int scale = 0; scale <= Layout.Compact; scale++)
            for (int alignment = 0; alignment <= 2; alignment++)
            {
                var plan = new Layout(area, scale, alignment);
                var bounds = new Rectangle(plan.Location, plan.Size);
                Check(area.Contains(bounds) && bounds.Bottom == area.Bottom, "Stage outside the work area");
                Check(plan.Alignment == alignment && (alignment == 0 ? bounds.Left == area.Left :
                    alignment == 2 ? bounds.Right == area.Right :
                    Math.Abs((bounds.Left - area.Left) - (area.Right - bounds.Right)) <= 1),
                    "Stage missed its anchor");
                if (scale == 0 || scale == Layout.Compact)
                {
                    int expected = area.Width >= 1600 && scale == 0 ? Stage.W : Math.Min(area.Width, 480);
                    Check(plan.Scale == 1 && plan.Size.Width == expected, "Unexpected compact or automatic sizing");
                }
            }
            Console.WriteLine("PASS  Taskbar alignment, compact and auto size, bounds at every scale");
        }

        private static int Ink(Bitmap image, Rectangle region, int minAlpha = 1)
        {
            int count = 0;
            for (int y = region.Top; y < region.Bottom; y++)
            for (int x = region.Left; x < region.Right; x++)
                if (image.GetPixel(x, y).A >= minAlpha) count++;
            return count;
        }

        private static int Hash(Bitmap image, Rectangle? region = null)
        {
            var bounds = region ?? new Rectangle(Point.Empty, image.Size);
            int hash = 0;
            for (int y = bounds.Top; y < bounds.Bottom; y++)
            for (int x = bounds.Left; x < bounds.Right; x++)
                hash = unchecked(hash * 31 + image.GetPixel(x, y).ToArgb());
            return hash;
        }

        private static void Render()
        {
            using (var stage = new Stage())
            {
                var show = new Performance(choreographySeed: 1) { DanceStyle = (int)DanceRoutine.Pop + 1 };
                var star = new Idol();
                var frame = stage.Draw(show, star);
                var crowd = new Rectangle(0, Stage.H / 2, 360, Stage.H / 2);
                var aboveCrowd = new Rectangle(0, 0, crowd.Width, crowd.Top);
                var frontRow = new Rectangle(0, Stage.H - 24, crowd.Width, 24);
                var performer = new Rectangle(Stage.Center - 32, Stage.Deck - 72, 64, 72);
                var backdrop = new Rectangle(Stage.Center - 80, Stage.Deck - 80, 160, 64);
                Check(frame.GetPixel(Stage.Center, Stage.H - 7).A == 255 && Ink(frame, crowd) == 0,
                    "Waiting stage must have a platform and an empty audience area");
                var venue = new Rectangle(360, 0, Stage.W - 360, Stage.H);
                int empty = Hash(frame, venue);
                show.Rehearse(0);
                show.Rehearse(show.ArrivalLength);
                // Count eight has an open-eyed pose in all Pop phrases.
                // A smiling or blinking frame cannot test an iris color.
                const double portraitTime = 3.60;
                show.Rehearse(portraitTime);
                frame = stage.Draw(show, star);
                Check(Ink(frame, aboveCrowd) == 0, "Desktop covered above the crowd");
                Check(Ink(frame, backdrop, 255) < backdrop.Width * backdrop.Height * 0.95, "Solid wall behind the idol");
                Check(Ink(frame, frontRow) > 0, "No audience during playback");
                var small = new Layout(new Rectangle(0, 0, 1920, 1080), Layout.Compact, 2);
                var compact = stage.Draw(show, star, small);
                Check(compact.Size == new Size(480, 96) && compact.GetPixel(50, 45).A == 0 &&
                    compact.GetPixel(380, 90).A > 240, "Compact transparency or platform");
                int cheering = Hash(frame, frontRow), dancing = Hash(frame, performer), original = Hash(frame);
                var distinct = new HashSet<int>();
                foreach (Action<Idol> edit in new Action<Idol>[] {
                    s => {}, s => s.Style = 1, s => s.Style = 2, s => s.Style = 3,
                    s => s.Outfit = 1, s => s.Outfit = 2, s => s.Accessory = 1, s => s.Accessory = 2,
                    s => s.Accessory = 3, s => s.Eye = 2, s => s.Fabric = 2, s => s.Hair = 1, s => s.Skin = 4,
                    s => s.Name = "夜空", s => s.Name = new String('W', 20) })
                {
                    Idol change = star.Copy();
                    edit(change);
                    frame = stage.Draw(show, change);
                    if (change.Name != star.Name)
                        Check(Hash(frame) == original, "A stage name changed the concert artwork");
                    else Check(distinct.Add(Hash(frame)), "Appearance did not change the frame");
                }
                for (int i = 0; i <= 630; i++)
                {
                    show.Rehearse(portraitTime + i / 30.0);
                    frame = stage.Draw(show, star);
                    if (i == 10)
                    {
                        Check(Hash(frame, frontRow) != cheering, "Crowd stayed still");
                        Check(Hash(frame, performer) != dancing, "Performer stayed still");
                    }
                }
                Check(show.State == Act.Empty && show.Lingering && Hash(frame, venue) == empty,
                    "Idol or crowd left on stage");
                var friends = new Rectangle(208, 68, 88, 60);
                var phone = new Rectangle(296, 68, 62, 60);
                int chat = Hash(frame, friends), scrolling = Hash(frame, phone);
                foreach (int attendance in Progress.Attendance)
                {
                    stage.Fans = attendance;
                    frame = stage.Draw(show, star);
                    foreach (int x in new[] { 232, 274, 334 })
                        Check(frame.GetPixel(x, 104).A == 255, "Missing regular at " + attendance);
                    Check(Ink(frame, new Rectangle(0, 0, 208, Stage.H)) == 0 && Ink(frame, aboveCrowd) == 0 &&
                        Hash(frame, venue) == empty && Hash(frame, friends) == chat && Hash(frame, phone) == scrolling,
                        "Idle audience changed with rank");
                }
                show.Rehearse(show.Now + 4);
                frame = stage.Draw(show, star);
                Check(Hash(frame, friends) != chat && Hash(frame, phone) != scrolling, "Idle audience stayed still");
                compact = stage.Draw(show, star, small);
                Check(Ink(compact, new Rectangle(0, 0, 150, 96)) == 0 &&
                    Ink(compact, new Rectangle(156, 52, 113, 44)) > 200, "Compact regulars");
                Console.WriteLine("PASS  Transparency, costumes, crowd and idol motion, three animated regulars at every rank");
            }
        }

        private static void LineupAndApplause()
        {
            var settings = new Settings();
            var draft = settings.Group;
            draft.Count = 5;
            draft.Formation = 1;
            draft.Order = new[] { 3, 1, 0, 2, 4 };
            draft.Idols[2].Name = "星 & Sky";
            draft.Idols[2].Accessory = 6;
            draft.Sync[3] = false;
            draft.Roles[2] = PerformanceMode.Piano;
            draft.Roles[4] = PerformanceMode.Violin;
            var fresh = new Settings();
            fresh.Read(settings.Lines());
            var band = fresh.Group;
            Check(band.Count == 5 && band.Formation == 1 && band.Order[0] == 3 &&
                band.Idols[2].Name == "星 & Sky" && band.Idols[2].Accessory == 6 &&
                !band.Sync[3] && band.Roles[4] == PerformanceMode.Violin, "roster persistence");
            var reduced = band.Copy();
            reduced.LimitTo(new Progress());
            Check(reduced.Count == 1 && reduced.Roles[4] == PerformanceMode.Vocals && reduced.Idols[2].Accessory == 0,
                "roster escaped profile locks");
            var loud = new AudioFrame { Active = true, Bpm = 160, Energy = 1, BeatConfidence = 1 };
            for (int skill = 0; skill < 3; skill++)
            {
                var dancer = new Performance { Skill = skill };
                for (int i = 0; i < 210; i++)
                {
                    loud.Beats = i / 12.0;
                    dancer.Update(i / 30.0, loud, MediaFrame.Empty);
                }
                Check(DanceStyles.Level((int)dancer.Routine + 1) <= skill && dancer.PlayingGuitar == (skill > 0),
                    "Performance did not gate dance moves and automatic guitar");
            }
            var song = new MediaFrame { Available = true, Playing = true, Title = "Opening" };
            var stop = new MediaFrame { Available = true, Ended = true };
            var crowd = new Rectangle(0, 70, 350, 20);
            var full = new Rectangle(Stage.Center - 114, 24, 228, 85);
            var entrances = new HashSet<int>();
            using (var stage = new Stage { Band = new Lineup(), Venue = 10, Fans = 75 })
            foreach (StageRoute route in Enum.GetValues(typeof(StageRoute)))
            {
                var show = new Performance(route) { Skill = 6, Mode = PerformanceMode.Vocals };
                var layout = new Layout(new Rectangle(0, 0, 1280, 720), Layout.Compact, 2);
                var venue = new Rectangle(360, 0, Stage.W - 360, Stage.H);
                int empty = Hash(stage.Draw(show, fresh.Star), venue);
                show.Update(0, loud, song);
                show.Update(0.63, loud, song);
                stage.Band.Bind(show, band);
                Check(entrances.Add(Hash(stage.Draw(show, fresh.Star), full)), "duplicate arrival art");
                show.Update(show.ArrivalLength, loud, song);
                var formations = new HashSet<int>();
                for (int f = 0; f < 3; f++)
                {
                    band.Formation = f;
                    stage.Band.Bind(show, band);
                    Check(formations.Add(Hash(stage.Draw(show, fresh.Star), full)), "duplicate formation");
                    Check(stage.Band.Shows[1].Pose.Count == show.Pose.Count &&
                        stage.Band.Shows[0].Pose.Count != show.Pose.Count && stage.Band.Shows[3].Part == PerformanceMode.Piano &&
                        stage.Band.Shows[4].Part == PerformanceMode.Violin, "synchronization or dedicated parts");
                }
                show.Update(3, new AudioFrame(), stop);
                show.Update(3.55, new AudioFrame(), stop);
                stage.Band.Bind(show, band);
                int cheers = Ink(stage.Draw(show, fresh.Star), crowd);
                show.Update(6, new AudioFrame(), stop);
                stage.Band.Bind(show, band);
                Check(cheers > Ink(stage.Draw(show, fresh.Star), crowd) && show.State == Act.Break,
                    "lightsticks did not peak above the resting crowd");
                show.Update(11.7, new AudioFrame(), stop);
                stage.Band.Bind(show, band);
                stage.Draw(show, fresh.Star, layout);
                show.Update(11 + show.ExitLength, new AudioFrame(), stop);
                stage.Band.Bind(show, band);
                Check(show.Lingering && Hash(stage.Draw(show, fresh.Star), venue) == empty, "ensemble left artifacts");
            }
            Console.WriteLine("PASS  Five-member roster, shared skill gates, formations, three routes and cheering");
        }

        private static void Editor()
        {
            // Exercise the microphone-only debut in either build.
            var profile = new Progress();
            var roster = new Roster();
            Roster saved;
            using (var form = new LineupEditor(roster, profile))
            {
                form.Show();
                Application.DoEvents();
                Check(form.Controls["member0"].Visible && !form.Controls["member1"].Visible &&
                    !form.Controls["removeMember"].Enabled && !form.Controls["addMember"].Enabled, "starter lineup");
                using (var shot = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                    shot.Save(Path.Combine(Output, "StarterLineup.png"), ImageFormat.Png);
                }
                Action<string> click = key => ((Button)form.Controls[key]).PerformClick();
                click("member0");
                var entry = (TextBox)form.Controls["stageName"];
                var save = (Button)form.Controls["saveLineup"];
                Check(entry.Visible && !form.Controls["member0"].Visible && !form.Controls["nextMember"].Visible &&
                    !form.Controls["previousMember"].Visible, "solo member page");
                click("role");
                var roles = form.Controls["role"].ContextMenuStrip;
                Check(roles.Items[(int)PerformanceMode.Auto].Enabled && roles.Items[(int)PerformanceMode.Vocals].Enabled &&
                    !roles.Items[(int)PerformanceMode.Guitar].Enabled, "starter part unlocks");
                roles.Close();
                click("accessory");
                var accessories = form.Controls["accessory"].ContextMenuStrip;
                Check(accessories.Items[3].Enabled && !accessories.Items[4].Enabled, "starter accessory unlocks");
                accessories.Close();
                entry.Text = " ";
                Check(!save.Enabled && !form.Controls["back"].Enabled, "blank stage name");
                entry.Text = "Nova";
                PaletteTests.Choose(form, "skin", 2);
                PaletteTests.Choose(form, "instrument", 4);
                click("shuffle");
                var shuffled = form.Draft.Idols[0];
                Check(shuffled.Name == "Nova" && shuffled.Skin == 2 && shuffled.InstrumentColor == 4 &&
                    Idol.AccessoryLevel(shuffled.Accessory) == 0, "shuffle changed identity, mic color or unlocked a paid accessory");
                click("reset");
                var idol = form.Draft.Idols[0];
                Check(idol.Name == "Nova" && idol.Style == 0 && idol.Fabric == 0 && idol.InstrumentColor == 4,
                    "reset did not retain name and equipment");
                click("hair");
                var hair = form.Controls["hair"].ContextMenuStrip;
                hair.Items[2].PerformClick();
                hair.Close();
                PaletteTests.Choose(form, "hair", 3);
                PaletteTests.Choose(form, "skin", 2);
                PaletteTests.Choose(form, "eye", 4);
                Check(roster.Idols[0].Style == 0 && roster.Idols[0].Name == "Mira" &&
                    roster.Idols[0].InstrumentColor == -1, "preview mutated saved roster");
                save.PerformClick();
                saved = form.Draft;
                Check(form.DialogResult == DialogResult.OK && saved.Idols[0].Name == "Nova" &&
                    saved.Idols[0].Style == 2 && saved.Idols[0].Hair == 3 && saved.Idols[0].Skin == 2 &&
                    saved.Idols[0].Eye == 4, "save from member page");
            }
            using (var form = new LineupEditor(saved, profile))
            {
                form.Show();
                ((Button)form.Controls["member0"]).PerformClick();
                form.Controls["stageName"].Text = "Discard";
                ((Button)form.Controls["reset"]).PerformClick();
                ((Button)form.Controls["cancel"]).PerformClick();
                Check(form.DialogResult == DialogResult.Cancel && saved.Idols[0].Name == "Nova" &&
                    saved.Idols[0].Style == 2, "cancel overwrote settings");
            }
            Console.WriteLine("PASS  Starter lineup, member preview, unlocks, shuffle, reset, save and cancel");
        }
    }
}
