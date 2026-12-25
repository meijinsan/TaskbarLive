using System;
using System.Collections.Generic;
using System.IO;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Isolate the cloth so a sleeve, knee or cape cannot affect a hem check.
        internal int[] HemProfile(int style, int raised)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Skirt(style, Center, Deck - 24, Rose, new HemMotion(0, raised, 0, 0));
            var edge = new List<int>();
            for (int dx = -24; dx <= 24; dx++)
            for (int y = Deck; y >= Deck - 24; y--)
            {
                if (pixels[y * W + Center + dx] == 0) continue;
                edge.Add(y);
                break;
            }
            return edge.ToArray();
        }
    }

    internal static class WardrobeTests
    {
        private static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Wardrobe: " + detail);
        }

        public static void Run()
        {
            Profiles();
            Layers();
            Hems();
            NewCollections();
            SaveAndEquip();
            Console.WriteLine("PASS  Modular looks, color overrides, group costumes, legacy saves and five-member round trip");
        }

        private static void Hems()
        {
            using (var stage = new Stage())
            for (int style = -3; style < Idol.Bottoms.Length; style++)
            {
                if (style == 3 || style == 6 || style == 9 || Stage.FittedLegs(style)) continue;
                int[] hem = stage.HemProfile(style, 0);
                Check(hem.Length >= 16 && new HashSet<int>(hem).Count >= 3, "flat skirt " + style);
                int run = 1;
                for (int i = 1; i < hem.Length; i++)
                {
                    run = hem[i] == hem[i - 1] ? run + 1 : 1;
                    Check(run * 2 < hem.Length, "straight hemline " + style);
                }
                int[] left = stage.HemProfile(style, -9), right = stage.HemProfile(style, 9);
                Check(SideDrop(left, -1) < SideDrop(right, -1) &&
                    SideDrop(right, 1) < SideDrop(left, 1), "skirt ignored raised knee " + style);
            }
        }

        // Compare several columns so a scallop moving across a sample
        // as the side seam shortens cannot mask the lift.
        private static int SideDrop(int[] edge, int side)
        {
            int total = 0;
            for (int i = 2; i <= 7; i++) total += edge[edge.Length / 2 + i * side];
            return total;
        }

        private static void NewCollections()
        {
            var show = new Performance(choreographySeed: 27) { Mode = PerformanceMode.Vocals, Skill = 6 };
            show.Rehearse(0);
            show.Rehearse(3.25);
            var levels = new[] { 0, 1, 2, 3, 3, 3, 0, 1, 1, 0, 2, 3, 1, 1, 1, 2, 2, 2, 3, 3, 3, 3, 3 };
            using (var stage = new Stage())
            for (int i = 18; i < 18 + levels.Length; i++)
            {
                var look = Lookbook.Looks[i];
                int level = levels[i - 18];
                Check(Lookbook.Level(look) == level, "Lookbook gate " + i);
                var original = new Settings { Star = look.Copy() };
                original.Group.Outfits.Store(0, original.Star);
                var loaded = new Settings();
                loaded.Read(original.Lines());
                loaded.Star.LimitWardrobe(level);
                Check(loaded.Star.Outfit == i && loaded.Star.Accessory == look.Accessory &&
                    loaded.Group.Outfits.Match(loaded.Star) == 0, "Look did not round trip " + i);
                int hash = stage.DancerHash(show, loaded.Star);
                loaded.Star.TopColor = 1;
                Check(hash != stage.DancerHash(show, loaded.Star), "missing top tint " + i);
                loaded.Star.TopColor = -1;
                loaded.Star.BottomColor = 1;
                Check(hash != stage.DancerHash(show, loaded.Star), "missing bottom tint " + i);
                if (level == 0) continue;
                loaded.Star.Top = loaded.Star.Bottom = i;
                loaded.Star.LimitWardrobe(level - 1);
                Check(loaded.Star.Outfit == 0 && loaded.Star.Top == -1 && loaded.Star.Bottom == -1,
                    "separates bypassed Style " + level);
                Check(loaded.Star.Style == look.Style && loaded.Star.Fringe == look.Fringe &&
                    loaded.Star.Hair == look.Hair && loaded.Star.Highlight == look.Highlight,
                    "loaded haircut or color lost with locked clothes " + i);
            }
        }

        private static void Profiles()
        {
            var initial = new Settings { FanControls = false };
            var group = initial.Group;
            group.Count = 3;
            Array.Reverse(group.Order);
            group.Styles[4] = PlayingStyle.Step;
            for (int i = 0; i < Roster.Capacity; i++)
            {
                Idol s = group.Idols[i];
                s.Style = Idol.Styles.Length - 1 - i;
                s.InstrumentFinish = i % 3;
                s.InstrumentColor = i;
                s.AccessoryColor = i + 1;
                s.Hat = i % Idol.Hats.Length;
                s.HatColor = i + 2;
                s.Top = Idol.Tops.Length - 1 - i;
                s.Bottom = Idol.Bottoms.Length - 1 - (i + 1) % Roster.Capacity;
                s.Shoes = (i + 1) % Idol.ShoeStyles.Length;
                s.TopColor = i + 3;
                s.BottomColor = 7 - i;
                s.ShoeColor = 6 - i;
                s.PersonalOutfit = i % 2 != 0;
            }
            var lines = initial.Lines();
            var parsed = new Settings();
            parsed.Read(lines);
            Check(String.Join("\n", lines) == String.Join("\n", parsed.Lines()), "round trip changed a field");
            var draft = parsed.Group.Copy();
            Idol star = draft.Idols[4];
            star.SetFabric(5);
            Check(star.Fabric == 5 && star.TopColor == -1 && star.BottomColor == -1 &&
                star.ShoeColor == -1 && star.HatColor == -1 && star.Top == group.Idols[4].Top &&
                star.Bottom == group.Idols[4].Bottom &&
                star.AccessoryColor == 5 && star.InstrumentColor == 4, "whole outfit color");
            star.Hat = 2;
            star.TopColor = 3;
            star.SetOutfit(2);
            Check(star.Outfit == 2 && star.Top == -1 && star.Bottom == -1 && star.Hat == 0 &&
                star.Shoes == 0 && star.TopColor == -1 && star.AccessoryColor == 5, "preset reset");
            Check(parsed.Group.Idols[4].WardrobeLine() == group.Idols[4].WardrobeLine(), "draft leaked");

            int start = Roster.EndOfSettings + 1 + Roster.Capacity;
            lines[start + 1] = String.Join(",", lines[start + 1].Split(','), 0, 11);
            parsed.Read(lines);
            Check(!parsed.Group.Idols[1].PersonalOutfit && parsed.Group.Idols[1].ShoeColor == 5 &&
                parsed.Group.Idols[3].PersonalOutfit, "pre-switch wardrobe records changed the group outfit");
            lines[start] = "9,11,-2,x,8,99,?," + Idol.Bottoms.Length + ",99,-3,abc";
            lines[start + 1] = "2,7";
            parsed.Read(lines);
            Check(parsed.Star.WardrobeLine() == new Idol().WardrobeLine(), "malformed fields");
            Check(parsed.Group.Idols[1].InstrumentColor == 7 && parsed.Group.Idols[1].HatColor == -1 &&
                parsed.Group.Idols[2].WardrobeLine() == group.Idols[2].WardrobeLine(), "truncated member");
            Array.Resize(ref lines, start);
            parsed.Read(lines);
            Check(!parsed.FanControls && parsed.Group.Count == 3 && parsed.Group.Styles[4] == PlayingStyle.Step &&
                parsed.Group.Idols[1].Outfit == 1 && parsed.Group.Idols[1].Top == -1 &&
                parsed.Group.Idols[4].ShoeColor == -1, "pre-wardrobe save");
        }

        private static void Layers()
        {
            var show = new Performance(choreographySeed: 1) { Mode = PerformanceMode.Vocals, Skill = 6 };
            show.Rehearse(0);
            show.Rehearse(show.ArrivalLength);
            show.Rehearse(3.24);
            using (var stage = new Stage())
            {
                var star = new Idol();
                var shapes = new HashSet<int>();
                foreach (var choice in new Action<Idol>[] {
                    s => {}, s => s.Top = 1, s => s.Top = 2, s => s.Bottom = 1, s => s.Bottom = 2,
                    s => s.Shoes = 1, s => s.Shoes = 2, s => s.Hat = 1, s => s.Hat = 2, s => s.Hat = 3,
                    s => s.ShoeColor = 4, s => s.TopColor = 4, s => s.BottomColor = 4,
                    s => { s.Hat = 2; s.HatColor = 4; } })
                {
                    Idol copy = star.Copy();
                    choice(copy);
                    Check(shapes.Add(stage.DancerHash(show, copy)), "repeated garment or tint");
                }
                for (int i = 0; i < Idol.Accessories.Length; i++)
                {
                    var copy = new Idol { Accessory = i, Hat = 3 };
                    int before = stage.DancerHash(show, copy);
                    copy.AccessoryColor = 4;
                    Check((before != stage.DancerHash(show, copy)) == (i != 3), "accessory tint " + i);
                }
                // Hold the fringe and dye constant to compare the actual cuts.
                var cuts = new HashSet<int>();
                for (int i = 0; i < Idol.Styles.Length; i++)
                {
                    var cut = new Idol { Style = i, Fringe = 1, Accessory = 3 };
                    int hash = stage.DancerHash(show, cut);
                    Check(cuts.Add(hash), "repeated haircut " + i);
                    cut.Highlight = 4;
                    Check(hash != stage.DancerHash(show, cut), "missing hair highlights " + i);
                }
                var tops = new HashSet<int>();
                var bottoms = new HashSet<int>();
                for (int i = 0; i < Idol.Outfits.Length; i++)
                {
                    Check(tops.Add(stage.DancerHash(show, new Idol { Top = i })), "repeated top " + i);
                    Check(bottoms.Add(stage.DancerHash(show, new Idol { Bottom = i })), "repeated bottom " + i);
                }
                var custom = new Idol { Hat = 2, HatColor = 3, Top = 1, Bottom = 2, Shoes = 1,
                    TopColor = 5, BottomColor = 3, ShoeColor = 1 };
                int personal = stage.DancerHash(show, custom);
                for (stage.Costume = 1; stage.Costume <= 3; stage.Costume++)
                {
                    Check(stage.DancerHash(show, star) == stage.DancerHash(show, custom), "group outfit override");
                    custom.AccessoryColor = 4;
                    Check(stage.DancerHash(show, star) != stage.DancerHash(show, custom), "lost personal accessory");
                    custom.AccessoryColor = -1;
                    int uniform = stage.DancerHash(show, star);
                    custom.PersonalOutfit = true;
                    Check(stage.DancerHash(show, custom) == personal && stage.DancerHash(show, star) == uniform,
                        "individual clothing did not reach stage or affected another member");
                    stage.PreviewGroupCostume = true;
                    Check(stage.DancerHash(show, custom) == uniform, "costume preview ignored the selected item");
                    stage.PreviewGroupCostume = custom.PersonalOutfit = false;
                }
            }
        }

        private static void SaveAndEquip()
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wardrobe-" + Guid.NewGuid() + ".txt");
            string profile = file + ".progress";
            try
            {
                var progress = Progress.Load(profile);
                for (int i = 0; i <= 1200; i++) progress.Tick(i * 1000L, true);
                Check(progress.TrainAndSave(Stat.Style) && progress.TrainAndSave(Stat.Leadership) &&
                    progress.EquipAndSave(UpgradeKind.Costume, 1), "group outfit fixture");
                var settings = new Settings();
                settings.Load(file);
                settings.Group.Count = 2;
                settings.Group.Order = new[] { 1, 0, 2, 3, 4 };
                settings.Group.Idols[1].TopColor = 7;
                settings.Group.Idols[1].PersonalOutfit = true;
                Check(settings.Save(), "personal outfit save");
                var next = new Settings();
                next.Load(file);
                next.Group.LimitTo(progress);
                Check(next.Group.Order[0] == 1 && next.Group.Idols[1].PersonalOutfit &&
                    next.Group.Idols[1].TopColor == 7 && !next.Star.PersonalOutfit, "reordered outfit lost on reload");
                Check(!next.EquipCostume(progress, 3) && next.Group.HasPersonalOutfits, "locked outfit cleared switches");
                using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
                    Check(!next.EquipCostume(progress, 0) && next.Group.HasPersonalOutfits &&
                        progress.CostumeStyle == 1, "failed save cleared a personal outfit");
                Check(Progress.Load(profile).CostumeStyle == 1 && next.EquipCostume(progress, 1), "reapply group outfit");
                settings.Load(file);
                Check(!settings.Group.HasPersonalOutfits && settings.Group.Idols[1].TopColor == 7,
                    "reapplying the group costume erased clothes or failed to persist");
            }
            finally
            {
                File.Delete(file);
                File.Delete(file + ".bak");
                File.Delete(profile);
                File.Delete(profile + ".bak");
            }
        }
    }
}
