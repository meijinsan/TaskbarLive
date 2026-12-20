using System;
using System.IO;

namespace Visualizer
{
    internal static class ProgressTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Progress: " + message);
        }

        public static void Run()
        {
            BuildProfile();
            Clock();
            Milestones();
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid() + ".txt");
            try { Persistence(path); Training(path); }
            finally
            {
                File.Delete(path);
                File.Delete(path + ".bak");
            }
        }

        private static void BuildProfile()
        {
            string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "profile-" + Guid.NewGuid());
            string folder = Path.Combine(root, Program.ProfileName);
            string prefs = Path.Combine(folder, "settings.txt");
            var profile = Progress.LoadProfile(root);
            var settings = new Settings();
            settings.Load(prefs);
            settings.Group.LimitTo(profile);
            Check(Path.GetFileName(Path.GetDirectoryName(Settings.FileName)) == Program.ProfileName,
                "settings and progress use different profiles");
            Check(Program.MenuEvent == @"Local\TaskbarLive.ShowMenu.1", "builds must share one overlay");
#if DEV_BUILD
            Check(Program.ProfileName == "TaskbarLive.Dev", "dev profile collides with regular app");
            Check(profile.Rank == 6 && profile.Fans == 1000000 && profile.FanPoints == 1000000 &&
                profile.Audience == 75 && profile.StageStyle == 10 && profile.MaxMembers == 5 &&
                settings.Group.Count == 5 && settings.Alignment == 0, "dev opening lineup");
            foreach (Stat stat in Enum.GetValues(typeof(Stat)))
                Check(profile.Level(stat) == Progress.MaxLevel(stat), "dev level " + stat);
            foreach (Upgrade item in Progress.Catalog)
                Check(profile.Unlocked(item), "dev locked " + item.Name);
            foreach (PerformanceMode mode in Enum.GetValues(typeof(PerformanceMode)))
                Check(Progress.CanPerform(mode, profile.Level(Stat.Performance)), "dev role " + mode);
            try
            {
                Check(profile.EquipAndSave(UpgradeKind.Stage, 5) && profile.EquipAndSave(UpgradeKind.Costume, 3),
                    "dev equipment save");
                settings.Group.Count = 2;
                settings.Group.Idols[1].Accessory = 6;
                File.WriteAllLines(prefs, settings.Lines());
                var saved = Progress.LoadProfile(root);
                var next = new Settings();
                next.Load(prefs);
                next.Group.LimitTo(saved);
                Check(saved.StageStyle == 5 && saved.CostumeStyle == 3 && next.Group.Count == 2 &&
                    next.Group.Idols[1].Accessory == 6 && !Directory.Exists(Path.Combine(root, "TaskbarLive")),
                    "dev edits did not persist independently");
            }
            finally
            {
                File.Delete(prefs);
                File.Delete(Path.Combine(folder, "progress.txt"));
                File.Delete(Path.Combine(folder, "progress.txt.bak"));
                if (Directory.Exists(folder)) Directory.Delete(folder);
                if (Directory.Exists(root)) Directory.Delete(root);
            }
#else
            Check(Program.ProfileName == "TaskbarLive", "regular profile changed");
            Check(profile.Rank == 0 && profile.Fans == 0 && profile.StageStyle == 4 && profile.MaxMembers == 1 &&
                settings.Group.Count == 1 && settings.Alignment == 2, "regular opening lineup");
            foreach (Stat stat in Enum.GetValues(typeof(Stat)))
                Check(profile.Level(stat) == 0, "regular starting level " + stat);
#endif
            Console.WriteLine("PASS " + Program.Title + " starting profile and unlocks");
        }

        private static void Clock()
        {
            var progress = new Progress();
            Check(!progress.Dirty && progress.Fans == 0 && progress.Audience == 5, "new account");
            progress.Tick(0, false);
            progress.Tick(120000, false);
            progress.Tick(121000, true);
            progress.Tick(181000, true);
            progress.Tick(182000, false);
            progress.Tick(183000, true);
            progress.Tick(182000, true);
            progress.Tick(184000, true);
            Check(!progress.Dirty, "idle, sleep, a backwards clock or a transition earned time");
            for (int i = 1; i < 60; i++)
                Check(!progress.Tick(184000 + i * 1000, true), "early minute");
            progress.Tick(243999, true);
            Check(progress.Dirty && progress.RemainderSeconds == 59 && progress.Fans == 249, "partial minute");
            Check(progress.Tick(244000, true) && !progress.Tick(244000, true), "minute boundary");
            Check(progress.Fans == 250 && progress.Minutes == 1 && progress.RemainderSeconds == 0, "fan count");
        }

        private static void Milestones()
        {
            var progress = new Progress();
            int[] seats = { 5, 10, 20, 32, 46, 60, 75 };
            int[] minutes = { 0, 4, 20, 60, 120, 300, 600 };
            int[] fans = { 0, 1000, 10000, 50000, 100000, 500000, 1000000 };
            Check(!progress.Unlocked(null) && !progress.Unlocked(new Upgrade(0, UpgradeKind.Stage, 1, "Fake", 0)) &&
                !progress.Equip((UpgradeKind)123, 0) && !progress.Equip(UpgradeKind.Stage, 11), "invalid item");

            int second = 0;
            progress.Tick(0, true);
            for (int rank = 0; rank < minutes.Length - 1; rank++)
            {
                Check(!progress.Equip(UpgradeKind.Stage, rank + 5), "early unlock");
                int stage = progress.StageStyle, costume = progress.CostumeStyle;
                int step = (minutes[rank + 1] - minutes[rank]) * 6;
                for (int tenth = 1; tenth <= 10; tenth++)
                {
                    for (int i = 1; i <= step; i++) progress.Tick(++second * 1000L, true);
                    Check(progress.Fans == fans[rank] + (fans[rank + 1] - fans[rank]) * tenth / 10 &&
                        progress.Audience == seats[rank] + (seats[rank + 1] - seats[rank]) * tenth / 10,
                        "interpolation");
                    if (tenth < 10) Check(progress.Rank == rank, "early promotion");
                }
                Check(progress.Rank == rank + 1 && progress.StageStyle == stage && progress.CostumeStyle == costume,
                    "promotion changed the selected style");
                foreach (var item in Progress.Catalog)
                    Check(progress.Unlocked(item) == (item.RequiredLevel == 0), "rank bought a reward");
                Check(progress.FanPoints == fans[rank + 1] && progress.StageStyle == 4, "automatic purchase");
            }
            for (int i = 0; i < 60; i++) progress.Tick(++second * 1000L, true);
            Check(Progress.Ranks[progress.Rank] == 'S' && progress.Fans == 1002000 && progress.Audience == 75,
                "post-S growth");
        }

        private static void Persistence(string path)
        {
            File.WriteAllText(path, "1\n1200875\n1\n0\n");
            var progress = Progress.Load(path);
            Check(progress.Dirty && progress.FanPoints == 10014 && progress.Level(Stat.Performance) == 3 &&
                progress.Level(Stat.Style) == 1 && progress.Level(Stat.Leadership) == 2 &&
                progress.Save() && !progress.Dirty, "old profile migration");
            progress = Progress.Load(path);
            Check(progress.Fans == 10014 && progress.FanPoints == 10014 &&
                progress.Rank == 2 && progress.StageStyle == 1, "reload");
            progress.Tick(0, true);
            progress.Tick(125, true);
            Check(progress.RemainderSeconds == 1 && progress.Fans == 10016, "partial second lost on restart");

            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Check(!progress.EquipAndSave(UpgradeKind.Costume, 1) && !progress.EquipAndSave(UpgradeKind.Stage, 0),
                    "locked file allowed a change");
                Check(progress.Dirty && progress.Fans == 10016 && progress.StageStyle == 1 &&
                    progress.CostumeStyle == 0, "failed change mutated the account");
            }
            Check(progress.EquipAndSave(UpgradeKind.Costume, 1) && progress.EquipAndSave(UpgradeKind.Stage, 0),
                "retry after failure");
            progress = Progress.Load(path);
            Check(progress.Minutes == 20 && progress.RemainderSeconds == 1 && progress.Fans == 10016 &&
                progress.Audience == 20 && progress.StageStyle == 0 && progress.CostumeStyle == 1, "saved styles");

            File.WriteAllText(path, "1\n60000\n2\n0"); // A locked stage cannot be selected.
            progress = Progress.Load(path);
            Check(progress.Dirty && progress.Fans == 10016 && progress.StageStyle == 1 &&
                progress.Save() && !Progress.Load(path).Dirty, "backup recovery");
            File.Delete(path + ".bak");
            File.WriteAllText(path, "broken");
            progress = Progress.Load(path);
            progress.Tick(0, true);
            progress.Tick(1000, true);
            Check(!progress.Save() && File.ReadAllText(path) == "broken", "overwrote unreadable data");
        }

        private static void Training(string path)
        {
            File.Delete(path);
            var p = Progress.Load(path);
            Check(p.MaxMembers == 1 && p.StageStyle == 4 && p.FanPoints == 0 &&
                !p.Unlocked(Progress.Instrument(PerformanceMode.Guitar)) && !p.TrainAndSave(Stat.Performance) &&
                !p.TrainAndSave((Stat)500), "new account");
            for (int s = 0; s <= 120; s++) p.Tick(s * 1000L, true);
            Check(p.FanPoints == 500 && p.TrainAndSave(Stat.Performance) && p.FanPoints == 0 &&
                p.Fans == 500 && p.Unlocked(Progress.Instrument(PerformanceMode.Guitar)) &&
                !p.TrainAndSave(Stat.Style) && p.Level(Stat.Style) == 0, "first purchase");
            p = Progress.Load(path);
            Check(p.Level(Stat.Performance) == 1 && p.FanPoints == 0 && p.MaxMembers == 1, "purchase reload");
            for (int s = 0; s <= 36000; s++) p.Tick(s * 1000L, true);
            long points = p.FanPoints, fans = p.Fans;
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Check(!p.TrainAndSave(Stat.Style) && p.FanPoints == points && p.Level(Stat.Style) == 0 &&
                    p.Dirty, "failed payment changed the balance");
            }
            foreach (Stat stat in Enum.GetValues(typeof(Stat)))
            {
                while (p.Level(stat) < Progress.MaxLevel(stat))
                {
                    int level = p.Level(stat) + 1;
                    points -= Progress.Cost(stat, level);
                    Check(p.TrainAndSave(stat) && p.Fans == fans && p.FanPoints == points &&
                        p.Level(stat) == level && !p.Dirty, "purchase");
                    p = Progress.Load(path);
                    Check(p.Level(stat) == level && p.FanPoints == points && p.Fans == fans, "saved balance");
                    foreach (var item in Progress.Catalog)
                        Check(p.Unlocked(item) == (p.Level(item.Stat) >= item.RequiredLevel), "wrong stat unlock");
                }
                Check(!p.TrainAndSave(stat) && p.FanPoints == points, "charged at max level");
            }
            for (int venue = 11; venue <= 13; venue++)
                Check(p.EquipAndSave(UpgradeKind.Stage, venue) && Progress.Load(path).StageStyle == venue &&
                    p.FanPoints == points, "theme equip and reload");
            Check(p.MaxMembers == 5 && p.EquipAndSave(UpgradeKind.Stage, 10) &&
                p.EquipAndSave(UpgradeKind.Costume, 3) && p.FanPoints == points, "equipment");
            p.Tick(0, true);
            for (int size = 1; size <= 5; size++)
            {
                p.ActiveMembers = size;
                Check(p.Fans == fans, "recomputed old fans");
                for (int i = 1; i <= 60; i++) p.Tick(((size - 1) * 60 + i) * 1000L, true);
                fans += (11 - size) * 200;
                Check(p.Fans == fans, "lineup earning rate");
            }
            Check(p.Save(), "save variable earning rate");
            p = Progress.Load(path);
            Check(p.Minutes == 607 && p.Fans == fans && p.FanPoints == points + 8000 &&
                p.StageStyle == 10 && p.CostumeStyle == 3, "variable rate reload");
            Console.WriteLine("PASS  Shared levels, purchases, old saves, rollback and 1–5 member fan rates");
        }
    }
}
