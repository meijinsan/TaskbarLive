using System;
using System.IO;

namespace Visualizer
{
    internal static class SettingsTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Settings: " + message);
        }

        private static Settings Load(string file)
        {
            var settings = new Settings();
            settings.Load(file);
            return settings;
        }

        public static void Run()
        {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Guid.NewGuid() + ".settings");
            string backup = file + ".bak";
            try
            {
                var first = Load(file);
                first.Star.Name = "星 & Sky";
                first.Star.SecondLightColor = Idol.Fabrics.FromRgb(0x123456);
                Check(first.Save() && !File.Exists(backup), "first save");
                string good = File.ReadAllText(file);
                Settings locked;
                using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
                    locked = Load(file);
                Check(!locked.Save() && File.ReadAllText(file) == good, "defaults replaced a locked primary");

                first.Star.Name = "Second";
                Check(first.Save() && File.ReadAllText(backup) == good, "backup not rotated");
                using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    locked = Load(file);
                    Check(locked.Star.Name == "星 & Sky" && !locked.Save(), "locked primary with backup");
                }
                var bad = first.Lines();
                bad[9] = "broken";
                File.WriteAllLines(file, bad);
                var restored = Load(file);
                Check(restored.Star.Name == "星 & Sky" && restored.Star.SecondLightColor == first.Star.SecondLightColor,
                    "failed to restore a Unicode name or custom dye");
                restored.Star.Name = "Restored";
                Check(restored.Save() && Load(file).Star.Name == "Restored" && File.ReadAllText(backup) == good,
                    "recovery replaced the good backup");
                restored.Star.Name = "Next";
                Check(restored.Save() && Load(backup).Star.Name == "Restored", "rotation did not resume");
                File.Delete(file);
                Check(Load(file).Star.Name == "Restored", "missing primary");

                File.Delete(backup);
                foreach (var corrupt in new[] { "", "bad header", "1\ntruncated", String.Join("\n", bad) })
                {
                    File.WriteAllText(file, corrupt);
                    Check(!Load(file).Save() && File.ReadAllText(file) == corrupt, "corrupt primary overwritten");
                }
                File.WriteAllText(backup, "invalid");
                Check(!Load(file).Save() && File.ReadAllText(backup) == "invalid", "corrupt backup overwritten");

                var legacy = first.Lines();
                legacy[13] = "1";
                int wardrobe = Roster.EndOfSettings + 1 + Roster.Capacity;
                for (int id = 0; id < Roster.Capacity; id++)
                    legacy[wardrobe + id] = String.Join(",", legacy[wardrobe + id].Split(','), 0, 16) +
                        "," + new string('0', 20);
                foreach (int length in new[] { legacy.Length, wardrobe + Roster.Capacity, wardrobe,
                    Roster.EndOfSettings + 1, Roster.EndOfSettings, 16, 9 })
                {
                    Array.Resize(ref legacy, length);
                    File.WriteAllLines(file, legacy);
                    Check(Load(file).Star.Name == "Second", "legacy file rejected at " + length + " lines");
                }
            }
            finally
            {
                File.Delete(file);
                File.Delete(backup);
            }
            Console.WriteLine("PASS  Locked and corrupt settings, recovery, backup rotation and legacy files");
        }
    }
}
