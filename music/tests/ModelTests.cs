using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class ModelTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Models: " + message);
        }

        public static void Run()
        {
            Drawings();
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "model-test-" + Guid.NewGuid() + ".txt");
            try
            {
                var starter = Progress.Load(path);
                Check(starter.OwnsModel(PerformanceMode.Vocals, 0) && !starter.BuyModelAndSave(PerformanceMode.Vocals, 1),
                    "starter access and funds");
                for (int n = 0; n <= 120; n++) starter.Tick(n * 1000L, true);
                Check(starter.FanPoints == 500 && !starter.BuyModelAndSave(PerformanceMode.Guitar, 1) &&
                    starter.BuyModelAndSave(PerformanceMode.Vocals, 3) && starter.FanPoints == 0 &&
                    starter.Fans == 500 && !starter.BuyModelAndSave(PerformanceMode.Vocals, 4), "part or balance gate");
                // 10 hours at solo speed. A pre-model save must retain its exact balance.
                File.WriteAllText(path, "2\n36000000\n10\n3\n360000000\n125000\n6\n3\n6\n");
                var p = Progress.Load(path);
                long points = p.FanPoints, fans = p.Fans;
                Check(points == 875000 && fans == 1000000 && p.StageStyle == 10 && !p.OwnsModel(PerformanceMode.Vocals, 3),
                    "0.21 migration");
                const PerformanceMode guitar = PerformanceMode.Guitar;
                Check(!p.BuyModelAndSave(guitar, -1) && !p.BuyModelAndSave(guitar, 5) &&
                    !p.BuyModelAndSave(PerformanceMode.Auto, 1) && !p.BuyModelAndSave((PerformanceMode)88, 1), "invalid purchase");
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    Check(!p.BuyModelAndSave(guitar, 1) && !p.OwnsModel(guitar, 1) && p.FanPoints == points,
                        "failed write charged FP");
                var settings = new Settings();
                settings.Group.Count = 5;
                settings.Performance = settings.Group.Roles[4] = PerformanceMode.DualLightsticks;
                settings.Star.InstrumentColor = Idol.Fabrics.FromRgb(0xd5267e);
                settings.Group.Idols[4].InstrumentColor = Idol.Fabrics.FromRgb(0x35e6b1);
                for (int i = 1; i <= InstrumentModels.PartCount; i++)
                {
                    var part = (PerformanceMode)i;
                    Check(p.OwnsModel(part, 0) && !p.BuyModelAndSave(part, 0) && !p.BuyModelAndSave(part, 2) &&
                        !p.BuyModelAndSave(part, 4), "initial tier " + part);
                    var names = new HashSet<string>();
                    for (int j = 0; j < InstrumentModels.Count; j++)
                    {
                        Check(names.Add(InstrumentModels.Name(part, j)), "duplicate name");
                        if (j == 0) continue;
                        if (j == 3) Check(!p.BuyModelAndSave(part, 4), "cross-branch shortcut");
                        Check(p.BuyModelAndSave(part, j) && !p.BuyModelAndSave(part, j), "missing or duplicate purchase");
                        points -= j % 2 == 1 ? 500 : 3500;
                        p = Progress.Load(path);
                        Check(p.OwnsModel(part, j) && p.FanPoints == points && p.Fans == fans && p.MaxMembers == 5,
                            "ownership or FP after reload");
                    }
                    for (int member = 0; member < 5; member++)
                        settings.Group.Idols[member].SetModel(part, (i + member) % 5);
                }
                var saved = new Settings();
                saved.Read(settings.Lines());
                saved.Group.LimitTo(p);
                Check(String.Join("\n", saved.Lines()) == String.Join("\n", settings.Lines()), "per-member choices changed");
                var draft = saved.Group.Copy();
                draft.Idols[0].SetModel(guitar, 4);
                Check(saved.Star.Model(guitar) == 2 && draft.Idols[1].Model(guitar) == 3, "draft leaked");
                draft.LimitTo(new Progress());
                Check(draft.Idols[0].Model(guitar) == 0 && draft.Idols[0].Model(PerformanceMode.Vocals) == 0,
                    "invalid equipment survived ownership check");
                var previous = new Idol();
                previous.ReadWardrobe("5,0,0,2,3,4,2,1,0,3,4,1,4,0,1,8");
                Check(previous.Model(guitar) == 0 && previous.Dance == 8, "old settings");
                // A truncated new record must not be mistaken for an older model list.
                var truncated = File.ReadAllLines(path);
                truncated[9] = truncated[9].Substring(0, 40);
                File.WriteAllLines(path, truncated);
                var recovered = Progress.Load(path);
                Check(recovered.Dirty && recovered.FanPoints == points + 3500 &&
                    recovered.OwnsModel(PerformanceMode.DualLightsticks, 3) && !recovered.OwnsModel(PerformanceMode.DualLightsticks, 4),
                    "malformed ownership ignored backup");
                MigrateModels(path);
#if DEV_BUILD
                var dev = Progress.LoadProfile(String.Empty);
                for (int i = 1; i <= InstrumentModels.PartCount; i++)
                    for (int j = 0; j < InstrumentModels.Count; j++)
                        Check(dev.OwnsModel((PerformanceMode)i, j), "Dev unlock");
#endif
            }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
            }
            Console.WriteLine("PASS  21 model trees, 84 unlocks, FP, rollback, older saves, backup and per-member equipment");
        }

        private static void MigrateModels(string path)
        {
            // Version 4 recorded two branch depths for the microphone and
            // eighteen instruments. Leave the final accordion digits intact.
            string tiers = "2102" + new string('0', 32) + "21";
            File.WriteAllText(path, "4\n36000000\n10\n3\n360000000\n125000\n6\n3\n6\n" + tiers + "\n9\n");
            var profile = Progress.Load(path);
            Check(profile.FanPoints == 875000 && profile.Fans == 1000000 &&
                profile.StageFor(1) == SpecialStages.Studio && profile.StageFor(4) == SpecialStages.Terrace &&
                profile.OwnsModel(PerformanceMode.Guitar, 4) && profile.OwnsModel(PerformanceMode.Accordion, 3) &&
                profile.OwnsModel(PerformanceMode.Lightstick, 0) && !profile.OwnsModel(PerformanceMode.Lightstick, 1) &&
                !profile.OwnsModel(PerformanceMode.Lightstick, 3), "0.27 progress migration");
            var previous = new Idol();
            previous.ReadWardrobe("5,0,0,2,3,4,2,1,0,3,4,1,4,0,1,8,24" + new string('0', 16) + "3");
            Check(previous.Model(PerformanceMode.Guitar) == 4 && previous.Model(PerformanceMode.Accordion) == 3 &&
                previous.Model(PerformanceMode.Lightstick) == 0, "0.27 wardrobe migration");
            Check(profile.BuyModelAndSave(PerformanceMode.Lightstick, 1), "first lightstick purchase");
            var saved = File.ReadAllLines(path);
            Check(saved[0] == "6" && saved[9] == tiers + "1000" && saved[10] == "9" &&
                Progress.Load(path).FanPoints == 874500, "lightstick purchase changed older progress");
            saved[0] = "5";
            saved[9] = tiers + "12";
            File.WriteAllLines(path, saved);
            var single = Progress.Load(path);
            Check(single.OwnsModel(PerformanceMode.Lightstick, 4) && !single.OwnsModel(PerformanceMode.DualLightsticks, 1) &&
                single.BuyModelAndSave(PerformanceMode.DualLightsticks, 1) &&
                File.ReadAllLines(path)[9] == tiers + "1210" && Progress.Load(path).FanPoints == 874000,
                "single lightstick save lost ownership or points");
        }

        private static void Drawings()
        {
            using (var stage = new Stage())
            for (var part = PerformanceMode.Vocals; (int)part <= InstrumentModels.PartCount; part++)
            {
                var sample = new Performance(choreographySeed: 12) { Mode = part, Skill = 6 };
                sample.Rehearse(0);
                sample.Rehearse(sample.ArrivalLength);
                sample.Rehearse(sample.ArrivalLength + .4);
                var star = new Idol();
                for (int finish = 0; finish < Idol.InstrumentFinishes.Length; finish++)
                foreach (var tint in new[] { -1, Idol.Fabrics.FromRgb(0x71fed1) })
                {
                    star.InstrumentFinish = finish;
                    star.InstrumentColor = tint;
                    var shapes = new HashSet<int>();
                    for (int model = 0; model < InstrumentModels.Count; model++)
                    {
                        star.SetModel(part, model);
                        Check(shapes.Add(stage.DancerHash(sample, star)),
                            "indistinguishable model preview for " + InstrumentModels.Name(part, model));
                    }
                }
            }
        }

        private static void Shot(Form room, string title)
        {
            Application.DoEvents();
            using (var bitmap = new Bitmap(room.Width, room.Height))
            {
                room.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, title + ".png"), ImageFormat.Png);
            }
        }

        public static void Desktop(Progress profile)
        {
            var source = new Roster { Count = 3, Order = new[] { 1, 0, 2, 3, 4 } };
            source.Roles[0] = source.Roles[1] = PerformanceMode.Guitar;
            var lead = source.Idols[0];
            Lookbook.ApplyHair(Lookbook.Looks[9], lead);
            OutfitLibrary.Dress(Lookbook.Looks[12], lead);
            lead.InstrumentFinish = 1;
            source.Idols[1].SetModel(PerformanceMode.Guitar, 4);
            var initialPoints = profile.FanPoints;
            const PerformanceMode guitar = PerformanceMode.Guitar;
            using (var room = new LineupEditor(source, profile))
            {
                room.OpenModels(guitar);
                room.Show();
                var c = room.Controls;
                Action<string> click = key => {
                    Check(c[key].Visible && c[key].Enabled, "missing " + key);
                    ((Button)c[key]).PerformClick();
                };
                click("model2");
                Check(!c["modelAction"].Enabled && !c["saveLineup"].Visible, "skipped parent");
                click("model1");
                click("modelAction");
                Check(profile.FanPoints == initialPoints, "preview spent points");
                click("model3");
                click("modelAction");
                Check(profile.FanPoints == initialPoints, "stale confirmation");
                click("model1");
                click("modelAction");
                click("modelAction");
                Check(profile.FanPoints == initialPoints - 500 && profile.OwnsModel(guitar, 1) &&
                    room.Draft.Idols[0].Model(guitar) == 0, "purchase changed assignment");
                click("modelAction");
                click("model2");
                Shot(room, "ModelTree");
                click("modelAction");
                click("modelAction");
                click("modelAction");
                Check(profile.FanPoints == initialPoints - 4000 && room.Draft.Idols[0].Model(guitar) == 2, "upgrade");
                click("prevPart");
                Shot(room, "MicModels");
                click("prevPart");
                Check(c["modelPart"].Text == "Dual lightsticks" && c["model4"].AccessibleName.Contains("Prism fans"), "dual part wrap");
                Shot(room, "DualModels");
                click("prevPart");
                Check(c["modelPart"].Text == "Lightstick" && c["model4"].AccessibleName.Contains("Twin prism"), "part wrap");
                Shot(room, "LightstickModels");
                click("prevPart");
                Check(c["modelPart"].Text == "Accordion" && !c["modelAction"].Enabled, "locked part");
                click("modelDone");
                Check(c["stageName"].Text == "Mira" && room.Draft.Roles[0] == guitar, "lead after reorder or changed part");
                click("previousMember");
                click("models");
                click("model1");
                click("modelAction");
                click("modelDone");
                click("shuffle");
                click("reset");
                Check(room.Draft.Idols[1].Model(guitar) == 1 && profile.FanPoints == initialPoints - 4000,
                    "shared ownership or reset");
                click("lookbook");
                click("nextLooks");
                click("look13");
                Shot(room, "Encore");
                click("useBoth");
                Check(room.Draft.Idols[1].Accessory == 14 && room.Draft.Idols[1].Outfit == 13, "cat look");
                click("lookbook");
                click("remixLooks");
                click("look23");
                Check(!c["look12"].Visible && !c["useBoth"].Enabled && c["useHair"].Enabled, "Remix gate");
                click("look19");
                Shot(room, "Remix");
                click("useBoth");
                Check(room.Draft.Idols[1].Outfit == 19 && room.Draft.Idols[1].Style == 5, "Remix look");
                click("lookbook");
                Check(c["look19"].Visible && !c["look13"].Visible, "reopened on wrong page");
                click("noirLooks");
                click("look29");
                Check(!c["look19"].Visible && !c["useBoth"].Enabled && c["useHair"].Enabled, "Noir gate");
                click("look25");
                Shot(room, "Noir");
                click("useBoth");
                Check(room.Draft.Idols[1].Outfit == 25, "Noir dress");
                click("lookbook");
                Check(c["look25"].Visible && !c["look19"].Visible, "reopened on wrong Noir page");
                click("prismLooks");
                click("look34");
                Check(!c["look25"].Visible && !c["useClothes"].Enabled && !c["useBoth"].Enabled &&
                    c["useHair"].Enabled, "Prism gate");
                click("useHair");
                var member = room.Draft.Idols[1];
                var cut = Lookbook.Looks[34];
                Check(member.Outfit == 25 && member.Style == cut.Style && member.Fringe == cut.Fringe &&
                    member.Hair == cut.Hair && member.Highlight == cut.Highlight, "Prism hair only");
                click("lookbook");
                click("prismLooks");
                click("look31");
                Shot(room, "Prism");
                click("useClothes");
                Check(member.Outfit == 31 && member.Style == cut.Style && member.Hair == cut.Hair &&
                    member.Model(guitar) == 1 && room.Draft.Idols[0].Outfit == 12, "Prism clothes leaked");
                click("lookbook");
                Check(c["look31"].Visible && !c["look25"].Visible, "reopened on wrong Prism page");
                click("kaoLooks");
                click("look40");
                Check(!c["look31"].Visible && !c["useClothes"].Enabled && !c["useHair"].Visible &&
                    !c["useBoth"].Visible && c["look36"].Visible, "Kao page or clothing gate");
                click("firstLooks");
                Check(c["look11"].Visible && !c["look18"].Visible && !c["look25"].Visible &&
                    !c["look31"].Visible && !c["look40"].Visible && c["useHair"].Visible, "return to originals");
                click("bookBack");
                click("cancel");
                Check(lead.Model(guitar) == 0 && source.Idols[1].Outfit == 1 && source.Idols[1].Style == 1 &&
                    room.DialogResult == DialogResult.Cancel, "cancel changed lineup");
            }
            using (var room = new LineupEditor(source, profile))
            {
                room.Show();
                ((Button)room.Controls["member0"]).PerformClick();
                ((Button)room.Controls["models"]).PerformClick();
                ((Button)room.Controls["model2"]).PerformClick();
                Check(room.Controls["modelAction"].Text == "Equip model", "cancel refunded purchase");
                ((Button)room.Controls["modelAction"]).PerformClick();
                ((Button)room.Controls["modelsBack"]).PerformClick();
                ((Button)room.Controls["role"]).PerformClick();
                var menu = room.Controls["role"].ContextMenuStrip;
                var lightstick = menu.Items[(int)PerformanceMode.Lightstick];
                Check(lightstick.Enabled && lightstick.Text == "Lightstick", "missing crowd leader");
                lightstick.PerformClick();
                menu.Close();
                ((Button)room.Controls["instrumentColor"]).PerformClick();
                Check(room.Controls["hex"].Text == "#" + Stage.DefaultLightstick.ToString("X6"), "wrong initial glow");
                room.Controls["hex"].Text = "#8021FF";
                ((Button)room.Controls["defaultColor"]).PerformClick();
                Check(room.Controls["hex"].Text == "#" + Stage.DefaultLightstick.ToString("X6"), "wrong reset glow");
                room.Controls["hex"].Text = "#34D5EC";
                ((Button)room.Controls["applyColor"]).PerformClick();
                Shot(room, "LightstickEdit");
                var c = room.Controls;
                Action<string> click = key => ((Button)c[key]).PerformClick();
                Action<string, int> select = (key, index) => {
                    click(key);
                    var choices = c[key].ContextMenuStrip;
                    Check(choices.Items[index].Enabled, "disabled " + key);
                    choices.Items[index].PerformClick();
                    choices.Close();
                };
                select("role", (int)PerformanceMode.DualLightsticks);
                var performer = room.Draft.Idols[1];
                int cloth = performer.Fabric;
                Check(c["secondLightColor"].Visible && !c["dance"].Visible, "missing Stick 2 control");
                click("secondLightColor");
                Check(c["hex"].Text == "#" + Idol.Fabrics[cloth].ToString("X6"), "wrong second light default");
                c["hex"].Text = "#FEA125";
                click("cancelColor");
                Check(performer.SecondLightColor == -1, "second light preview leaked");
                click("secondLightColor");
                c["hex"].Text = "#FEA125";
                click("applyColor");
                Shot(room, "SecondLightEdit");
                Check(performer.Fabric == cloth && Idol.Fabrics[performer.SecondLightColor] == 0xfea125 &&
                    Idol.Fabrics[performer.InstrumentColor] == 0x34d5ec, "lightstick dyes linked");
                click("secondLightColor");
                click("defaultColor");
                Check(c["hex"].Text == "#" + Idol.Fabrics[cloth].ToString("X6"), "reset missed outfit");
                click("cancelColor");
                select("role", (int)PerformanceMode.Vocals);
                Check(!c["secondLightColor"].Visible && c["dance"].Visible, "Stick 2 blocked Dance");
                select("dance", (int)DanceRoutine.PocketStep + 1);
                Check(c["dance"].Text == "Pocket Step", "missing pocket steps");
                Shot(room, "PocketStepEdit");
                select("role", (int)PerformanceMode.Lightstick);
                ((Button)room.Controls["lookbook"]).PerformClick();
                ((Button)room.Controls["prismLooks"]).PerformClick();
                ((Button)room.Controls["look32"]).PerformClick();
                ((Button)room.Controls["useBoth"]).PerformClick();
                ((Button)room.Controls["saveLineup"]).PerformClick();
                Check(room.Draft.Idols[1].Outfit == 32 && room.Draft.Idols[1].Style == Lookbook.Looks[32].Style,
                    "save dropped Prism look");
                Check(room.Draft.Roles[1] == PerformanceMode.Lightstick &&
                    Idol.Fabrics[room.Draft.Idols[1].InstrumentColor] == 0x34d5ec, "lost lightstick or wave color");
                Check(Idol.Fabrics[room.Draft.Idols[1].SecondLightColor] == 0xfea125 &&
                    room.Draft.Idols[1].Dance == (int)DanceRoutine.PocketStep + 1, "lost Stick 2 or dance selection");
                Check(room.Draft.Idols[1].Model(guitar) == 2 && room.DialogResult == DialogResult.OK, "save dropped model");
            }
            Console.WriteLine("PASS  Model previews, confirmation, unlocks, shared choices, Encore, Remix, Noir, Prism, save and cancel");
        }
    }
}
