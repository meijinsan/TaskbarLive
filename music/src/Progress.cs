using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;

namespace Visualizer
{
    internal enum UpgradeKind { Stage, Costume, Instrument }
    internal enum Stat { Performance, Style, Leadership }

    internal sealed class Upgrade
    {
        public readonly int Id, RequiredLevel, Style;
        public readonly Stat Stat;
        public readonly string Name;
        public readonly UpgradeKind Kind;

        public Upgrade(int id, UpgradeKind kind, int style, string name, int requiredLevel)
        {
            Id = id;
            Kind = kind;
            Style = style;
            Name = name;
            Stat = kind == UpgradeKind.Instrument ? Stat.Performance :
                kind == UpgradeKind.Costume ? Stat.Style : Stat.Leadership;
            RequiredLevel = requiredLevel;
        }
    }

    // All changes run on the UI thread. Fans never decrease. Only a successful
    // training purchase spends points and raises the group's shared level.
    internal sealed class Progress
    {
        public const string Ranks = "FEDCBAS";
        public static readonly int[] Thresholds = { 0, 1000, 10000, 50000, 100000, 500000, 1000000 };
        public static readonly int[] Milestones = { 0, 4, 20, 60, 120, 300, 600 };
        // Attendance is visual only. It follows the same fan clock as rank.
        internal static readonly int[] Attendance = { 5, 10, 20, 32, 46, 60, 75 };
        public static readonly Upgrade[] Catalog = {
            new Upgrade(0, UpgradeKind.Stage, 1, "Moon garden", 1),
            new Upgrade(1, UpgradeKind.Stage, 2, "Prism club", 3),
            new Upgrade(2, UpgradeKind.Stage, 3, "Firework festival", 6),
            new Upgrade(3, UpgradeKind.Costume, 1, "Stardust", 1),
            new Upgrade(4, UpgradeKind.Costume, 2, "Rose parade", 2),
            new Upgrade(5, UpgradeKind.Costume, 3, "Aurora", 3),
            new Upgrade(6, UpgradeKind.Instrument, 0, "Electric guitar", 1),
            new Upgrade(7, UpgradeKind.Instrument, 1, "Bass guitar", 2),
            new Upgrade(8, UpgradeKind.Instrument, 2, "Keytar", 3),
            new Upgrade(9, UpgradeKind.Instrument, 3, "Drums", 4),
            new Upgrade(10, UpgradeKind.Stage, 0, "First light", 0),
            new Upgrade(11, UpgradeKind.Stage, 4, "Street Corner", 0),
            new Upgrade(12, UpgradeKind.Stage, 5, "Coffee Shop", 1),
            new Upgrade(13, UpgradeKind.Stage, 6, "Mall Stage", 2),
            new Upgrade(14, UpgradeKind.Stage, 7, "Underground Live House", 3),
            new Upgrade(15, UpgradeKind.Stage, 8, "Festival Stage", 4),
            new Upgrade(16, UpgradeKind.Stage, 9, "Concert Hall", 5),
            new Upgrade(17, UpgradeKind.Stage, 10, "Arena", 6),
            new Upgrade(18, UpgradeKind.Instrument, 4, "Keyboard", 5),
            new Upgrade(19, UpgradeKind.Instrument, 5, "Violin", 6),
            new Upgrade(20, UpgradeKind.Instrument, 6, "Tambourine", 1),
            new Upgrade(21, UpgradeKind.Instrument, 7, "Acoustic guitar", 2),
            new Upgrade(22, UpgradeKind.Instrument, 8, "Banjo", 3),
            new Upgrade(23, UpgradeKind.Instrument, 9, "DJ decks", 4),
            new Upgrade(24, UpgradeKind.Instrument, 10, "Saxophone", 5),
            new Upgrade(25, UpgradeKind.Instrument, 11, "Harp", 6),
            new Upgrade(26, UpgradeKind.Stage, 11, "Neon arcade", 2),
            new Upgrade(27, UpgradeKind.Stage, 12, "Sunset pier", 4),
            new Upgrade(28, UpgradeKind.Stage, 13, "Observatory", 5),
            new Upgrade(29, UpgradeKind.Instrument, 12, "Cowbell", 1),
            new Upgrade(30, UpgradeKind.Instrument, 13, "Maracas", 2),
            new Upgrade(31, UpgradeKind.Instrument, 14, "Trumpet", 3),
            new Upgrade(32, UpgradeKind.Instrument, 15, "Flute", 4),
            new Upgrade(33, UpgradeKind.Instrument, 16, "Trombone", 5),
            new Upgrade(34, UpgradeKind.Instrument, 17, "Accordion", 6),
            new Upgrade(35, UpgradeKind.Stage, SpecialStages.Studio, "Studio Session", 0),
            new Upgrade(36, UpgradeKind.Stage, SpecialStages.Jazz, "Velvet Jazz Bar", 1),
            new Upgrade(37, UpgradeKind.Stage, SpecialStages.Islands, "Three Islands", 2),
            new Upgrade(38, UpgradeKind.Stage, SpecialStages.Terrace, "Star Terrace", 3),
            new Upgrade(39, UpgradeKind.Stage, SpecialStages.Orbit, "Budokan Orbit", 4),
            new Upgrade(40, UpgradeKind.Instrument, 18, "Lightstick", 1),
            new Upgrade(41, UpgradeKind.Instrument, 19, "Dual lightsticks", 2),
            new Upgrade(42, UpgradeKind.Stage, SpecialStages.Podcast, "Podcast", 0)
        };
        private static readonly int[][] Prices = {
            new[] { 0, 500, 2500, 12500, 30000, 50000, 80000 },
            new[] { 0, 500, 5000, 35000 },
            new[] { 0, 1000, 5000, 20000, 50000, 200000, 500000 }
        };
        private static readonly string[][] Rewards = {
            new[] { "Microphone · Sway and Pop", "Guitar, tambourine, cowbell, lightstick · Twirl, Sweet",
                "Bass, acoustic, maracas, dual lights · Rally, Waltz, Prism, Cascade", "Keytar, banjo, trumpet · Locking, Pocket Step",
                "Drums, DJ decks, flute · House", "Keyboard, saxophone, trombone · Cheer",
                "Violin, harp, accordion · Rock" },
            new[] { "8 looks · Ears, pins, pearls and aviators", "Stardust · Star pins, rosette and 11 looks",
                "Rose parade · Visor, butterfly and 10 looks", "Aurora · Halo, antlers and 12 looks" },
            new[] { "Solo · Street Corner", "Duo · Coffee Shop", "Trio · Mall Stage",
                "Quartet · Underground Live House", "Quintet · Festival Stage", "Concert Hall", "Arena" }
        };

        private readonly string path;
        private long listenedMs, lastMs, fanClock, spent;
        private int[] levels = new int[3];
        // Two branch depths per part, in stable role order. Depth zero
        // means the starter only. Ownership is shared by the whole group.
        private string modelTiers = new string('0', 2 * InstrumentModels.PartCount);
        private bool wasListening, restoring;
        private int activeMembers = 1;
        public int ActiveMembers
        {
            get { return activeMembers; }
            set { activeMembers = Math.Max(1, Math.Min(MaxMembers, value)); }
        }
        public int MaxMembers { get { return Math.Min(5, 1 + Level(Stat.Leadership)); } }
        public long FanPoints { get { return Fans - spent; } }
        public int Level(Stat stat) { return levels[(int)stat]; }
        public static int MaxLevel(Stat stat) { return Prices[(int)stat].Length - 1; }
        public static int Cost(Stat stat, int level)
        {
            return level < 1 || level > MaxLevel(stat) ? 0 : Prices[(int)stat][level];
        }
        public static string Reward(Stat stat, int level) { return Rewards[(int)stat][level]; }

        public int Minutes { get { return (int)(listenedMs / 60000); } }
        public int RemainderSeconds { get { return (int)(listenedMs / 1000 % 60); } }
        public int Rank
        {
            get
            {
                int rank = 0;
                while (rank + 1 < Milestones.Length && fanClock >= Milestones[rank + 1] * 600000L) rank++;
                return rank;
            }
        }

        // Integer interpolation keeps each boundary exact. After S, fans continue
        // to join at 2,000 per minute while the visible crowd stays at capacity.
        private long WithinRank(int rank, int units)
        {
            long elapsed = fanClock - Milestones[rank] * 600000L;
            return elapsed * units / ((Milestones[rank + 1] - Milestones[rank]) * 600000L);
        }

        public long Fans
        {
            get
            {
                int rank = Rank;
                if (rank == Ranks.Length - 1)
                    return Thresholds[rank] + (fanClock - Milestones[rank] * 600000L) / 300;
                return Thresholds[rank] + WithinRank(rank, Thresholds[rank + 1] - Thresholds[rank]);
            }
        }

        public int Audience
        {
            get
            {
                int rank = Rank;
                if (rank == Ranks.Length - 1) return Attendance[rank];
                return Attendance[rank] + (int)WithinRank(rank, Attendance[rank + 1] - Attendance[rank]);
            }
        }
        // A size change never destroys a preference. The last ordinary
        // venue remains the default for sizes without a special engagement.
        private int regularStage = 4, specials, podcasts;
        public int StageStyle { get { return StageFor(ActiveMembers); } }
        internal int RegularStage { get { return regularStage; } }
        internal int StageFor(int count)
        {
            if (count < 1 || count > MaxMembers) return regularStage;
            int bit = 1 << (count - 1);
            if ((podcasts & bit) != 0) return SpecialStages.Podcast;
            return (specials & bit) != 0 ? SpecialStages.Studio + count - 1 : regularStage;
        }
        internal bool CanEquipStage(int style)
        {
            return (SpecialStages.Members(style) == 0 || SpecialStages.Fits(style, ActiveMembers)) &&
                Unlocked(Find(UpgradeKind.Stage, style));
        }
        public int CostumeStyle { get; private set; }
        public bool Dirty { get; private set; }

        public Progress() { }
        private Progress(string fileName) : this() { path = fileName; }

        public bool Tick(long nowMs, bool listening)
        {
            // Both ends of a short interval must be live. A new run, pause, sleep
            // or stalled UI cannot give credit for unobserved playback.
            if (nowMs < lastMs) { wasListening = false; return false; }
            long delta = nowMs - lastMs;
            bool credit = wasListening && listening && delta > 0 && delta <= 2000;
            lastMs = nowMs;
            wasListening = listening;
            if (!credit || Minutes == Int32.MaxValue) return false;
            int before = Minutes;
            listenedMs += delta;
            // Tenths of a millisecond preserve partial credit across lineup changes.
            fanClock += delta * (11 - activeMembers);
            Dirty = true;
            return Minutes != before;
        }

        public bool Unlocked(Upgrade item)
        {
            return item != null && item.Id >= 0 && item.Id < Catalog.Length &&
                Catalog[item.Id] == item && Level(item.Stat) >= item.RequiredLevel;
        }

        public static Upgrade Find(UpgradeKind kind, int style)
        {
            foreach (Upgrade item in Catalog)
                if (item.Kind == kind && item.Style == style) return item;
            return null;
        }

        public static Upgrade Instrument(PerformanceMode mode)
        {
            return Find(UpgradeKind.Instrument, (int)mode - (int)PerformanceMode.Guitar);
        }

        public static bool CanPerform(PerformanceMode mode, int skill)
        {
            if (mode == PerformanceMode.Auto || mode == PerformanceMode.Vocals) return true;
            Upgrade item = Instrument(mode);
            return item != null && skill >= item.RequiredLevel;
        }

        private static int Branch(PerformanceMode part, int model)
        {
            return ((int)part - 1) * 2 + (model - 1) / 2;
        }

        public bool OwnsModel(PerformanceMode part, int model)
        {
            if (part < PerformanceMode.Vocals || (int)part > InstrumentModels.PartCount ||
                (uint)model >= InstrumentModels.Count || !CanPerform(part, Level(Stat.Performance))) return false;
            return model == 0 || modelTiers[Branch(part, model)] - '0' >= (InstrumentModels.Requires(model) == 0 ? 1 : 2);
        }

        public bool BuyModelAndSave(PerformanceMode part, int model)
        {
            int price = InstrumentModels.Price(model);
            if (price == 0 || FanPoints < price || OwnsModel(part, model) ||
                !OwnsModel(part, InstrumentModels.Requires(model))) return false;
            var tiers = modelTiers.ToCharArray();
            tiers[Branch(part, model)]++;
            var next = (Progress)MemberwiseClone();
            next.modelTiers = new string(tiers);
            next.spent += price;
            next.Dirty = true;
            if (!next.Save()) return false;
            modelTiers = next.modelTiers;
            spent = next.spent;
            Dirty = restoring = false;
            return true;
        }

        private bool Available(UpgradeKind kind, int style)
        {
            // Instruments use the Performance preference. Never write their
            // indices into the two saved stage and costume slots.
            if (kind != UpgradeKind.Stage && kind != UpgradeKind.Costume) return false;
            return (kind == UpgradeKind.Costume && style == 0) || Unlocked(Find(kind, style));
        }

        public bool TrainAndSave(Stat stat)
        {
            if ((uint)stat >= levels.Length) return false;
            int price = Cost(stat, Level(stat) + 1);
            if (price == 0 || FanPoints < price) return false;
            var next = (Progress)MemberwiseClone();
            next.levels = (int[])levels.Clone();
            next.levels[(int)stat]++;
            next.spent += price;
            next.Dirty = true;
            if (!next.Save()) return false;
            levels = next.levels;
            spent = next.spent;
            Dirty = restoring = false;
            return true;
        }

        public bool Equip(UpgradeKind kind, int style)
        {
            if (!Available(kind, style)) return false;
            if (kind == UpgradeKind.Stage)
            {
                if (!CanEquipStage(style)) return false;
                Dirty |= StageStyle != style;
                int bit = 1 << (ActiveMembers - 1);
                specials &= ~bit;
                podcasts &= ~bit;
                if (style == SpecialStages.Podcast) podcasts |= bit;
                else if (SpecialStages.Members(style) != 0) specials |= bit;
                else regularStage = style;
            }
            else
            {
                Dirty |= CostumeStyle != style;
                CostumeStyle = style;
            }
            return true;
        }

        public bool EquipAndSave(UpgradeKind kind, int style)
        {
            var next = (Progress)MemberwiseClone();
            if (!next.Equip(kind, style) || !next.Save()) return false;
            regularStage = next.regularStage;
            specials = next.specials;
            podcasts = next.podcasts;
            CostumeStyle = next.CostumeStyle;
            Dirty = restoring = false;
            return true;
        }

        public static Progress Load()
        {
            return LoadProfile(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        }

        internal static Progress LoadProfile(string local)
        {
            var profile = String.IsNullOrEmpty(local) ? new Progress() :
                Load(Path.Combine(local, Program.ProfileName, "progress.txt"));
#if DEV_BUILD
            // Seed an ordinary, writable S-rank profile. All equipment and menus
            // still use the normal unlock checks and save path for this edition.
            if (profile.Rank < Ranks.Length - 1)
            {
                profile.regularStage = 10;
                profile.listenedMs = Math.Max(profile.listenedMs, Milestones[Ranks.Length - 1] * 60000L);
                profile.fanClock = profile.listenedMs * 10;
                profile.Dirty = true;
            }
            foreach (Stat stat in Enum.GetValues(typeof(Stat)))
            {
                if (profile.Level(stat) == MaxLevel(stat)) continue;
                profile.levels[(int)stat] = MaxLevel(stat);
                profile.Dirty = true;
            }
            string unlocked = new string('2', profile.modelTiers.Length);
            if (profile.modelTiers != unlocked) { profile.modelTiers = unlocked; profile.Dirty = true; }
#endif
            return profile;
        }

        internal static Progress Load(string path)
        {
            try
            {
                path = Path.GetFullPath(path);
                var progress = new Progress(path);
                bool primary = File.Exists(path), backup = File.Exists(path + ".bak");
                if (!primary && !backup) return progress;
                if (primary && progress.Read(path)) return progress;
                if (backup && progress.Read(path + ".bak"))
                {
                    progress.Dirty = progress.restoring = true;
                    return progress;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            // Never overwrite unreadable data with a blank account.
            return new Progress();
        }

        private bool Read(string file)
        {
            if (new FileInfo(file).Length > 256) return false;
            string[] fields = File.ReadAllLines(file);
            var culture = CultureInfo.InvariantCulture;
            const NumberStyles digits = NumberStyles.None;
            int stage, costume;
            bool legacy = fields.Length == 4 && fields[0] == "1";
            bool hasPodcasts = fields.Length == 12 && fields[0] == "7";
            bool current = hasPodcasts || (fields.Length == 11 && fields[0] == "6");
            bool hasSpecials = current || (fields.Length == 11 && (fields[0] == "4" || fields[0] == "5"));
            bool hasModels = hasSpecials || (fields.Length == 10 && fields[0] == "3");
            if ((!legacy && !hasModels && (fields.Length != 9 || fields[0] != "2")) ||
                !Int64.TryParse(fields[1], digits, culture, out listenedMs) || listenedMs / 60000 > Int32.MaxValue ||
                !Int32.TryParse(fields[2], digits, culture, out stage) ||
                !Int32.TryParse(fields[3], digits, culture, out costume))
                return false;
            if (legacy)
            {
                // Old profiles keep their wardrobe, instruments, venues and dances.
                // The initial balance is the existing fan count. No purchases are replayed.
                fanClock = listenedMs * 10;
                spent = 0;
                int rank = Rank;
                if (stage > 3) return false;
                levels = new[] { Math.Min(4, Math.Max(2, rank + 1)),
                    rank >= 5 ? 3 : rank >= 4 ? 2 : rank >= 2 ? 1 : 0, rank };
            }
            else
            {
                if (!Int64.TryParse(fields[4], digits, culture, out fanClock) ||
                    fanClock < listenedMs * 6 || fanClock > listenedMs * 10 ||
                    !Int64.TryParse(fields[5], digits, culture, out spent) || spent > Fans) return false;
                for (int i = 0; i < levels.Length; i++)
                    if (!Int32.TryParse(fields[6 + i], digits, culture, out levels[i]) ||
                        levels[i] > MaxLevel((Stat)i)) return false;
            }
            if (SpecialStages.Members(stage) != 0 || !Available(UpgradeKind.Stage, stage) ||
                !Available(UpgradeKind.Costume, costume)) return false;
            int savedSpecials = 0;
            if (hasSpecials && (!Int32.TryParse(fields[10], digits, culture, out savedSpecials) ||
                savedSpecials >= (1 << MaxMembers))) return false;
            int savedPodcasts = 0;
            if (hasPodcasts && (!Int32.TryParse(fields[11], digits, culture, out savedPodcasts) ||
                savedPodcasts >= (1 << Math.Min(2, MaxMembers)) || (savedPodcasts & savedSpecials) != 0)) return false;
            if (hasModels)
            {
                string tiers = fields[9];
                // Validate each version before padding newly added branches.
                // A truncated current save must still fall back to its backup.
                int width = current ? modelTiers.Length : fields[0] == "5" ?
                    (int)PerformanceMode.Lightstick * 2 : (int)PerformanceMode.Accordion * 2;
                if (tiers.Length != width) return false;
                for (int i = 0; i < tiers.Length; i++)
                {
                    if (tiers[i] < '0' || tiers[i] > '2') return false;
                    if (tiers[i] != '0' && !CanPerform((PerformanceMode)(i / 2 + 1), Level(Stat.Performance)))
                        return false;
                }
                modelTiers = tiers.PadRight(modelTiers.Length, '0');
            }
            Dirty = legacy;
            regularStage = stage;
            specials = savedSpecials;
            podcasts = savedPodcasts;
            CostumeStyle = costume;
            return true;
        }

        public bool Save()
        {
            if (path == null) return false;
            if (!Dirty) return true;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // Preserve v6 compatibility until a second choice is actually used.
                string format = (podcasts == 0 ? "6" : "7") + "\n{0}\n{1}\n{2}\n{3}\n{4}\n{5}\n{6}\n{7}\n{8}\n{9}\n" +
                    (podcasts == 0 ? "" : "{10}\n");
                byte[] data = Encoding.UTF8.GetBytes(String.Format(CultureInfo.InvariantCulture, format,
                    listenedMs, regularStage, CostumeStyle, fanClock, spent, levels[0], levels[1], levels[2], modelTiers, specials, podcasts));
                // Flush a sibling before replacing the prior snapshot. During
                // recovery preserve the last good backup until the next save.
                try
                {
                    using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        output.Write(data, 0, data.Length);
                        output.Flush(true);
                    }
                    if (File.Exists(path)) File.Replace(temp, path, restoring ? null : path + ".bak");
                    else File.Move(temp, path);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
                Dirty = restoring = false;
                return true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            return false;
        }
    }
}
