using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class ClubTests
    {
        private static readonly string Output = AppDomain.CurrentDomain.BaseDirectory;
        private static void Check(bool condition, string error)
        {
            if (!condition) throw new InvalidOperationException(error);
        }

        private static void Listen(Progress p, int seconds)
        {
            for (int i = 0; i <= seconds; i++) p.Tick(i * 1000L, true);
        }

        private static int Fingerprint(Bitmap scene, Rectangle area)
        {
            int hash = 0;
            for (int j = area.Top; j < area.Bottom; j++)
            for (int i = area.Left; i < area.Right; i++)
                hash = unchecked(31 * hash + scene.GetPixel(i, j).ToArgb());
            return hash;
        }

        public static void Run()
        {
            var idle = new Performance();
            var dance = new Performance();
            dance.Rehearse(0);
            dance.Rehearse(dance.ArrivalLength);
            dance.Rehearse(4.23);
            var venue = new HashSet<int>();
            var clothes = new HashSet<int>();
            var crowds = new HashSet<int>();
            var idol = new Idol();
            using (var stage = new Stage())
            {
                for (int n = 0; n <= 3; n++)
                {
                    stage.Venue = n;
                    Check(venue.Add(Fingerprint(stage.Draw(idle, idol), new Rectangle(390, 0, 250, 108))), "Duplicate waiting stage");
                    stage.Venue = 0;
                    stage.Costume = n;
                    Check(clothes.Add(Fingerprint(stage.Draw(dance, idol), new Rectangle(478, 61, 70, 43))), "Duplicate costume");
                }
                for (int n = 4; n <= 13; n++)
                {
                    stage.Venue = n;
                    Check(venue.Add(Fingerprint(stage.Draw(idle, idol), new Rectangle(390, 0, 250, 108))), "Duplicate venue");
                }
                stage.Venue = 0;
                for (int n = 5; n <= 75; n++)
                {
                    stage.Fans = n;
                    Check(crowds.Add(Fingerprint(stage.Draw(dance, idol), new Rectangle(0, 68, Stage.W, 60))), "Invisible crowd change");
                }
                Examples(stage, idol, dance);
            }
        }

        private static void Examples(Stage stage, Idol idol, Performance show)
        {
            using (var image = new Bitmap(Stage.W + 32, 4 * (Stage.H + 8)))
            using (var g = Graphics.FromImage(image))
            {
                g.Clear(Color.FromArgb(15, 16, 35));
                for (int i = 0; i < 4; i++)
                {
                    stage.Fans = Progress.Attendance[i * 2];
                    stage.Venue = stage.Costume = i;
                    int y = i * (Stage.H + 8);
                    g.DrawImageUnscaled(stage.Draw(show, idol), 16, y);
                }
                image.Save(Path.Combine(Output, "Rewards.png"), ImageFormat.Png);
            }
        }

        private static void Shot(Form form, string file)
        {
            using (var shot = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                shot.Save(Path.Combine(Output, file + ".png"), ImageFormat.Png);
            }
        }

        public static void TestDesktop()
        {
            string path = Path.Combine(Output, "demo-" + Guid.NewGuid() + ".txt");
            try
            {
                var profile = Progress.Load(path);
                Listen(profile, 150 * 60);
                var star = new Idol();
                int saves = 0;
                PerformanceMode part = PerformanceMode.Auto;
                bool opened = false;
                var modelPart = PerformanceMode.Auto;
                using (var room = new Backstage(profile, () => star, () => saves++,
                    () => "Earning fans · Audio active", () => part, p => part = p, () => opened = true,
                    openModels: selected => modelPart = selected))
                {
                    room.Show();
                    Application.DoEvents();
                    Action<string> click = name => ((Button)room.Controls[name]).PerformClick();
                    click("lineup");
                    Check(opened, "lineup shortcut");
                    click("statLeadership");
                    click("train");
                    click("train");
                    Check(profile.MaxMembers == 3 && profile.FanPoints == profile.Fans - 6000, "leadership purchase");
                    Shot(room, "Career");
                    click("statStyle");
                    click("train");
                    click("statPerformance");
                    for (int i = 0; i < 4; i++) click("train");
                    Check(profile.Level(Stat.Style) == 1 && profile.Level(Stat.Performance) == 4, "shared rewards");
                    click("stages");
                    var equip = (Button)room.Controls["equip"];
                    click("item7");
                    Check(!equip.Enabled, "Locked stage can be equipped");
                    click("themes");
                    click("item13");
                    Check(!equip.Enabled, "locked observatory can be equipped");
                    click("item11");
                    Check(equip.Enabled, "arcade missing at Leadership 2");
                    Shot(room, "ThemeRoom");
                    click("local");
                    click("item6");
                    equip.PerformClick();
                    Application.DoEvents();
                    Shot(room, "Backstage");
                    click("costumes");
                    ((Button)room.Controls["item1"]).PerformClick();
                    equip.PerformClick();
                    ((Button)room.Controls["item2"]).PerformClick();
                    Application.DoEvents();
                    Shot(room, "Outfits");
                    click("instruments");
                    ((Button)room.Controls["item3"]).PerformClick();
                    Application.DoEvents();
                    Shot(room, "InstrumentRoom");
                    equip.PerformClick();
                    Check(part == PerformanceMode.Drums && !equip.Enabled, "unlocked drum selection");
                    click("moreParts");
                    click("item11");
                    Check(!equip.Enabled, "locked harp can be equipped");
                    click("item9");
                    equip.PerformClick();
                    Check(part == PerformanceMode.DJ && !equip.Enabled, "DJ assignment");
                    Shot(room, "MoreParts");
                    click("stats");
                    click("instruments");
                    Check(room.Controls["item9"].Visible && !room.Controls["item2"].Visible, "equipped page lost");
                    click("extraParts");
                    click("item17");
                    Check(!equip.Enabled, "locked accordion equipped");
                    click("item14");
                    click("models");
                    Check(modelPart == PerformanceMode.Trumpet && part == PerformanceMode.DJ, "preview reassigned part");
                    equip.PerformClick();
                    Check(part == PerformanceMode.Trumpet && !equip.Enabled, "trumpet assignment");
                    Shot(room, "Winds");
                    click("item18");
                    click("models");
                    Check(modelPart == PerformanceMode.Lightstick && part == PerformanceMode.Trumpet, "lightstick preview");
                    equip.PerformClick();
                    Check(part == PerformanceMode.Lightstick && !equip.Enabled, "lightstick assignment");
                    click("stats");
                    click("instruments");
                    Check(room.Controls["item18"].Visible && room.Controls["item12"].Visible &&
                        room.Controls["item18"].AccessibleName == "Lightstick, Equipped", "lightstick page lost");
                    Shot(room, "Lightstick");
                    click("item19");
                    click("models");
                    Check(modelPart == PerformanceMode.DualLightsticks && part == PerformanceMode.Lightstick &&
                        equip.Enabled, "dual lightstick preview");
                    equip.PerformClick();
                    Check(part == PerformanceMode.DualLightsticks && !equip.Enabled, "dual lightstick assignment");
                    Shot(room, "DualLights");
                    ((Button)room.Controls["auto"]).PerformClick();
                    Check(part == PerformanceMode.Auto && equip.Enabled, "automatic selection");
                    room.Close();
                }
                using (var room = new Backstage(new Progress(), () => star, () => saves++,
                    null, () => part, p => part = p))
                {
                    room.Show();
                    Check(!room.Controls["train"].Enabled, "can spend with no FP");
                    Shot(room, "StarterStats");
                    foreach (Control c in room.Controls) if (c.Text == "Instruments") ((Button)c).PerformClick();
                    ((Button)room.Controls["item2"]).PerformClick();
                    Application.DoEvents();
                    Shot(room, "LockedInstrument");
                    var equip = (Button)room.Controls["equip"];
                    equip.PerformClick();
                    Check(!equip.Enabled && part == PerformanceMode.Auto, "locked keytar equipped");
                    ((Button)room.Controls["extraParts"]).PerformClick();
                    ((Button)room.Controls["item18"]).PerformClick();
                    Check(!equip.Enabled && room.Controls["unlock"].Visible &&
                        part == PerformanceMode.Auto, "locked lightstick equipped");
                    room.Close();
                }
                var restored = Progress.Load(path);
                Check(saves == 9 && restored.StageStyle == 6 && restored.CostumeStyle == 1 &&
                    restored.Fans == profile.Fans && restored.FanPoints == profile.FanPoints, "Backstage persistence");
                Check(profile.TrainAndSave(Stat.Leadership) && profile.TrainAndSave(Stat.Leadership), "quintet");
                PaletteTests.Desktop(profile);
                ModelTests.Desktop(profile);
                var roster = new Roster();
                var outfits = new Settings();
                outfits.Load(path + ".settings");
                using (var room = new LineupEditor(roster, profile))
                {
                    room.Show();
                    Action<string> click = key => ((Button)room.Controls[key]).PerformClick();
                    Action<string, int> choose = (key, index) => {
                        click(key);
                        var menu = room.Controls[key].ContextMenuStrip;
                        Check(menu.Items[index].Enabled, "unavailable choice in " + key);
                        menu.Items[index].PerformClick();
                        menu.Close();
                    };
                    for (int i = 0; i < 4; i++) click("addMember");
                    Check(!room.Controls["addMember"].Enabled && roster.Count == 1 && room.Draft.Count == 5, "lineup draft");
                    click("formation1");
                    Check(room.Draft.Formation == 1 && room.Controls["member2"].Bottom > room.Controls["member1"].Bottom,
                        "chevron center mark");
                    click("formation2");
                    Check(room.Draft.Formation == 2 && room.Controls["member0"].Bottom > room.Controls["member1"].Bottom,
                        "staggered front row");
                    click("member0");
                    Check(room.Controls["stance"].Enabled && room.Draft.Styles[0] == PlayingStyle.Auto, "Auto stance");
                    choose("stance", (int)PlayingStyle.Step);
                    click("back");
                    click("right0");
                    click("right1");
                    Check(room.Draft.Order[2] == 0 && roster.Order[0] == 0, "move the lead into the center");

                    click("member0");
                    var name = room.Controls["stageName"];
                    Check(name.Text == "Sora" && !room.Controls["stance"].Enabled, "select the new left vocalist");
                    click("role");
                    var roles = room.Controls["role"].ContextMenuStrip;
                    Check(!roles.Items[(int)PerformanceMode.Auto].Enabled && !roles.Items[(int)PerformanceMode.Violin].Enabled,
                        "lead-only Auto and locked violin");
                    roles.Close();
                    click("sync");
                    choose("role", (int)PerformanceMode.Guitar);
                    Check(room.Controls["stance"].Enabled && room.Draft.Styles[1] == PlayingStyle.Auto, "stance followed the slot");
                    choose("stance", (int)PlayingStyle.Wide);
                    var hand = room.Controls["handedness"];
                    Check(hand.Visible, "missing handedness menu");
                    foreach (Control other in room.Controls)
                        if (other != hand && other.Visible)
                            Check(!hand.Bounds.IntersectsWith(other.Bounds), "handedness overlaps " + other.Name);
                    choose("handedness", 1);
                    Check(room.Draft.Idols[1].LeftHanded && !roster.Idols[1].LeftHanded,
                        "picking hand did not stay in the draft");
                    choose("finish", 1);
                    PaletteTests.Choose(room, "instrument", 0);
                    choose("accessory", 1);
                    PaletteTests.Choose(room, "accessory", 7);
                    Check(!room.Draft.HasPersonalOutfits, "non-clothing edit removed the group costume");
                    choose("hat", 1);
                    Check(room.Draft.Idols[1].PersonalOutfit && !room.Draft.Idols[0].PersonalOutfit,
                        "hat was hidden by the group costume");
                    click("groupOutfit");
                    Check(!room.Draft.HasPersonalOutfits && room.Draft.Idols[1].Hat == 1, "switch erased a personal hat");
                    click("personalOutfit");
                    Check(room.Draft.Idols[1].PersonalOutfit, "personal outfit switch");
                    choose("top", 2);
                    choose("bottom", 1);
                    var top = room.Controls["top"];
                    top.ContextMenuStrip.Show(top, new Point(0, top.Height));
                    Check(top.ContextMenuStrip.Items[0].Text == "Star bodice", "right-click opened a stale menu");
                    top.ContextMenuStrip.Items[Idol.Tops.Length].PerformClick();
                    top.ContextMenuStrip.Close();
                    Check(room.Draft.Idols[1].Top == -1 && room.Draft.Idols[1].Bottom == 1, "individual outfit default");
                    choose("top", 2);
                    choose("shoes", 2);
                    PaletteTests.Choose(room, "top", 0);
                    choose("outfit", 1);
                    var guitarist = room.Draft.Idols[1];
                    Check(guitarist.Top == -1 && guitarist.Bottom == -1 && guitarist.Hat == 0 &&
                        guitarist.Shoes == 0 && guitarist.TopColor == -1, "outfit preset did not reset the pieces");
                    Check(!room.Controls["hatColor"].Enabled && room.Controls["bottom"].Text == "Outfit default",
                        "hat colors or inherited skirt in preset");
                    choose("hat", 2);
                    choose("top", 1);
                    choose("bottom", 2);
                    choose("shoes", 1);
                    PaletteTests.Choose(room, "hat", 6);
                    PaletteTests.Choose(room, "top", 6);
                    PaletteTests.Choose(room, "bottom", 6);
                    PaletteTests.Choose(room, "shoe", 6);
                    PaletteTests.Choose(room, "outfit", 1);
                    Check(guitarist.Fabric == 1 && guitarist.HatColor == -1 && guitarist.TopColor == -1 &&
                        guitarist.BottomColor == -1 && guitarist.ShoeColor == -1 && guitarist.InstrumentColor == 0 &&
                        guitarist.AccessoryColor == 7, "outfit dye did not reset just clothing colors");
                    PaletteTests.Choose(room, "hat", 2);
                    click("groupOutfit");
                    PaletteTests.Choose(room, "top", 2);
                    Check(guitarist.PersonalOutfit, "dye did not activate the personal outfit");
                    PaletteTests.Choose(room, "bottom", 0);
                    PaletteTests.Choose(room, "bottom", -1);
                    PaletteTests.Choose(room, "shoe", 7);
                    Check(guitarist.Hat == 2 && guitarist.Top == 1 && guitarist.Bottom == 2 && guitarist.Shoes == 1 &&
                        guitarist.HatColor == 2 && guitarist.TopColor == 2 && guitarist.BottomColor == -1 &&
                        guitarist.ShoeColor == 7 && guitarist.InstrumentFinish == 1, "mixed clothing or independent colors");
                    Application.DoEvents();
                    Shot(room, "Editor");

                    click("nextMember");
                    Check(name.Text == "Emi" && !room.Controls["stance"].Enabled, "next member did not refresh");
                    Check(!hand.Enabled && hand.Text == "Right hand" && guitarist.LeftHanded,
                        "picking hand did not follow the idol");
                    choose("role", (int)PerformanceMode.Bass);
                    Check(hand.Enabled, "picking hand stayed disabled on bass");
                    choose("stance", (int)PlayingStyle.Sway);
                    click("nextMember");
                    Check(name.Text == "Mira" && room.Controls["stance"].Text == "Step", "lead lost her stance");
                    choose("role", (int)PerformanceMode.Vocals);
                    Check(!room.Controls["stance"].Enabled && room.Draft.Styles[0] == PlayingStyle.Step &&
                        room.Draft.Styles[1] == PlayingStyle.Wide && roster.Styles[0] == PlayingStyle.Auto,
                        "stance lost on microphone, moved with slot or leaked into saved roster");
                    click("nextMember");
                    choose("role", (int)PerformanceMode.Drums);
                    click("nextMember");
                    choose("role", (int)PerformanceMode.Keytar);
                    choose("stance", (int)PlayingStyle.Lunge);
                    click("previousMember");
                    Check(name.Text == "Rin", "previous member did not follow formation");
                    click("back");
                    click("removeMember");
                    Check(room.Draft.Count == 4 && !room.Controls["member4"].Visible, "offstage member still displayed");
                    click("addMember");
                    Check(room.Controls["member4"].Visible && room.Draft.Roles[4] == PerformanceMode.Keytar &&
                        room.Draft.Styles[4] == PlayingStyle.Lunge, "offstage member lost her part");
                    Application.DoEvents();
                    Shot(room, "Lineup");
                    Check(room.Draft.Formation == 2 && room.Draft.Order[2] == 0 &&
                        !room.Draft.Sync[1] && room.Draft.Roles[1] == PerformanceMode.Guitar &&
                        room.Draft.Roles[3] == PerformanceMode.Drums && roster.Sync[1] &&
                        roster.Idols[1].InstrumentColor == -1, "roles, position, appearance and sync");
                    click("saveLineup");
                    Check(room.DialogResult == DialogResult.OK, "save lineup");
                    outfits.Group = room.Draft;
                    Check(outfits.Save(), "save edited clothes");
                }
                outfits.Load(path + ".settings");
#if DEV_BUILD
                using (var room = new LineupEditor(outfits.Group, Progress.LoadProfile(String.Empty)))
                {
                    room.Show();
                    ((Button)room.Controls["member0"]).PerformClick();
                    ((Button)room.Controls["role"]).PerformClick();
                    var parts = room.Controls["role"].ContextMenuStrip;
                    parts.Items[(int)PerformanceMode.Violin].PerformClick();
                    parts.Close();
                    var hand = (Button)room.Controls["handedness"];
                    Check(hand.Enabled && hand.Text == "Left hand", "violin lost the saved picking hand");
                    hand.PerformClick();
                    hand.ContextMenuStrip.Items[0].PerformClick();
                    hand.ContextMenuStrip.Close();
                    Check(!room.Draft.Idols[1].LeftHanded && outfits.Group.Idols[1].LeftHanded,
                        "violin bow hand did not update independently");
                    Shot(room, "ViolinEdit");
                    var member = room.Draft.Idols[1];
                    int hair = member.Hair, cut = member.Style;
                    ((Button)room.Controls["lookbook"]).PerformClick();
                    ((Button)room.Controls["kaoLooks"]).PerformClick();
                    ((Button)room.Controls["look39"]).PerformClick();
                    Shot(room, "KaoLooks");
                    ((Button)room.Controls["useClothes"]).PerformClick();
                    Check(member.Outfit == Idol.RedCadet && member.Hat == 1 && member.Hair == hair &&
                        member.Style == cut && member.PersonalOutfit, "Kao fitting changed haircut or lost beret");
                    ((Button)room.Controls["lookbook"]).PerformClick();
                    Check(room.Controls["look40"].Visible && !room.Controls["look35"].Visible,
                        "reopened on wrong Kao page");
                    ((Button)room.Controls["bookBack"]).PerformClick();
                    ((Button)room.Controls["cancel"]).PerformClick();
                }
#endif
                using (var room = new LineupEditor(outfits.Group, restored))
                {
                    room.Show();
                    ((Button)room.Controls["member0"]).PerformClick();
                    Check(room.Draft.Idols[1].PersonalOutfit && room.Draft.Idols[1].TopColor == 2 &&
                        !room.Draft.Idols[0].PersonalOutfit, "personal outfit changed after reopening");
                    ((Button)room.Controls["saveLineup"]).PerformClick();
                    Check(room.Draft.Idols[1].PersonalOutfit, "saving without an edit hid a personal outfit");
                }
                using (var room = new Backstage(profile, () => outfits.Star, () => saves++, settings: outfits))
                {
                    room.Show();
                    ((Button)room.Controls["costumes"]).PerformClick();
                    var equip = (Button)room.Controls["equip"];
                    Check(equip.Enabled && equip.Text == "Equip for all" && outfits.Group.HasPersonalOutfits,
                        "cannot explicitly restore the selected group costume");
                    equip.PerformClick();
                    outfits.Load(path + ".settings");
                    Check(!equip.Enabled && !outfits.Group.HasPersonalOutfits && outfits.Group.Idols[1].TopColor == 2,
                        "group costume did not persist or erased personal clothes");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                File.Delete(path + ".settings");
                File.Delete(path + ".settings.bak");
            }
            Console.WriteLine("PASS  Backstage previews, equipment, lineup edits and fan retention");
        }
    }
}
