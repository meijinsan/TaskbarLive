using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using System.Text;

namespace Visualizer
{
    internal sealed class Idol
    {
        // Existing indices are part of saved member and outfit records.
        public static readonly string[] Styles = { "Twin tails", "Bob", "Side pony", "Long",
            "High pony", "Space buns", "Twin braids", "Ringlets", "Pixie", "Mermaid waves",
            "Wolf cut", "Hime cut", "Cloud puffs", "Bubble pony",
            "Angle bob", "Glass straight", "Soft perm" };
        public static readonly string[] Fringes = { "Auto", "Layered", "Blunt", "Side sweep",
            "Curtain", "Choppy", "Heart curl", "Asymmetric" };
        public static readonly string[] TraitNames = { "None", "Horse ears", "Horse tail", "Ears + tail" };
        public static readonly string[] Outfits = { "Star dress", "Flight jacket", "Sailor suit",
            "Street beat", "Campus club", "Summer fest", "Neon racer", "Rose ballet",
            "March leader", "Amp up", "Comet gala", "Royal ball",
            "Candy hop", "Velvet paws", "Victory lap", "Circuit club", "Wisteria", "Ice queen",
            "Safety Pin", "Garage Tape", "Feedback", "Night Shift", "First Light", "Afterimage",
            "Blue Hour", "Merlot", "Ivory Keys", "Switchback", "Black Ice", "Backbeat",
            "Chromatic", "Vector", "Parallax", "Mercury", "Moonlit", "Quicksilver",
            "Ruby Tails", "Lace Waltz", "Night Bloom", "Red Cadet", "Ivory Cavalier" };
        public static readonly string[] Tops = { "Star bodice", "Flight jacket", "Sailor top",
            "Hoodie", "School blazer", "Festival wrap", "Racing jacket", "Lace bodice",
            "Cadet jacket", "Studded biker", "Comet cape", "Pearl bodice",
            "Candy blouse", "Velvet bolero", "Track jacket", "LED jacket", "Wisteria wrap", "Crystal mantle",
            "Slashed tee", "Boxy bomber", "Patch vest", "Satin tuxedo", "Diagonal jacket", "Prism collar",
            "Crepe wrap", "Satin bodice", "Dinner jacket", "Moto jacket", "Storm shell", "Scarf vest",
            "Spectrum wrap", "Chevron shell", "Kite bodice", "Foil bolero", "Folded collar", "Chrome vest",
            "Ruby halter", "Ribbon corset", "Velvet bodice", "Jabot jacket", "Crimson capelet" };
        public static readonly string[] Bottoms = { "Star skirt", "Flight shorts", "Sailor skirt",
            "Track pants", "Plaid skirt", "Petal skirt", "Speed shorts", "Rose tutu",
            "Parade pleats", "Chain shorts", "Prism skirt", "Ball skirt",
            "Candy ruffles", "Velvet tails", "Track pleats", "Circuit skirt", "Flower tiers", "Icicle skirt",
            "Tartan kilt", "Cargo pants", "Frayed shorts", "Split tails", "Flared trousers", "Prism tiers",
            "Cocktail skirt", "Satin gown", "Dress trousers", "Riding pants", "Shell pants", "Ripped jeans",
            "Kaleido flare", "Prism shorts", "Angle skirt", "Mirror flutes", "Glass pleats", "Fan culottes",
            "Split coattails", "Lace bustle", "Puff breeches", "Cadet shorts", "Ivory breeches" };
        public const int RubyTails = 36, LaceWaltz = 37, NightBloom = 38, RedCadet = 39, IvoryCavalier = 40;
        public static bool IsKao(int style) { return style >= RubyTails && style <= IvoryCavalier; }
        public static readonly string[] Hats = { "None", "Beret", "Baseball cap", "Mini top hat",
            "Beanie", "Captain cap", "Lace bonnet", "Parade shako" };
        public static readonly string[] ShoeStyles = { "Boots", "High-tops", "Platforms",
            "Leg warmers", "Mary Janes", "Lace-ups" };
        public static readonly string[] Accessories = { "Ribbon", "Headphones", "Crown", "None",
            "Star pins", "Rose clip", "Halo", "Glasses", "Wing clip", "Fox mask",
            "Heart shades", "Bolt pin", "Crescent", "Bunny ears", "Cat ears", "Rosette",
            "LED visor", "Butterfly", "Crystal antlers", "Safety pins", "Cross tape", "Prism drop",
            "Pearl comb", "Aviators" };
        public static int OutfitLevel(int i)
        {
            if (IsKao(i)) return 3;
            if (i >= 30) return i < 33 ? 1 : 2;
            if (i >= 24) return i == 24 || i == 27 ? 0 : i <= 26 ? 1 : i - 26;
            if (i >= 18) return Math.Min(3, i - 18);
            if (i >= 12) return i == 12 ? 0 : i <= 14 ? 1 : i <= 16 ? 2 : 3;
            return i < 4 ? 0 : i < 7 ? 1 : i < 10 ? 2 : 3;
        }
        public static int AccessoryLevel(int i)
        {
            if (i == 22 || i == 23) return 0;
            if (i >= 19) return i == 19 ? 0 : i == 20 ? 1 : 3;
            if (i >= 13) return i <= 14 ? 0 : i == 15 ? 1 : i <= 17 ? 2 : 3;
            if (i <= 6) return Math.Max(0, i - 3);
            return i == 7 ? 0 : i <= 9 ? 1 : i <= 11 ? 2 : 3;
        }
        public static int HatLevel(int i) { return Math.Max(0, i - 4); }
        public static int ShoeLevel(int i) { return Math.Max(0, i - 3); }
        public static readonly ColorPalette HairColors = new ColorPalette(0x1dabc9, 0xd64577, 0x825ace, 0x344169, 0xf7b34f, 0xc47052, 0xb7bddf, 0x30ac83);
        public static readonly ColorPalette Fabrics = new ColorPalette(0xff407d, 0x16c8db, 0x8857ff, 0xff863e, 0x40d48d, 0x3968e9, 0xffcb39, 0xe4e8fc);
        public static readonly ColorPalette SkinColors = new ColorPalette(0xffd4b0, 0xffe5ce, 0xefb789, 0xdc9467, 0xb97251, 0x945137, 0x743f35, 0x5c332d);
        public static readonly ColorPalette Eyes = new ColorPalette(0x3086e6, 0xa04fed, 0xbd6043, 0x158d79, 0xdd4c7f, 0xd68521, 0x394266, 0x25c1d3);
        public string Name = "Mira";
        public int Style, Outfit, Accessory, Hair = 2, Fabric, Skin, Eye;
        public int Fringe, Highlight = -1, Traits, Dance;
        public static readonly string[] InstrumentFinishes = { "Classic", "Neon", "Gilded", "Sakura", "Midnight", "Arcade" };
        // A -1 follows the outfit or the item's original artist palette.
        public int InstrumentFinish, InstrumentColor = -1, SecondLightColor = -1, AccessoryColor = -1;
        public bool LeftHanded;
        // One immutable digit per part keeps member copies independent and
        // lets Auto pick up each instrument's last equipped model.
        private string models = new string('0', InstrumentModels.PartCount);
        public int Model(PerformanceMode part)
        {
            return IsPlayablePart(part) ? models[(int)part - 1] - '0' : 0;
        }

        public void SetModel(PerformanceMode part, int index)
        {
            if (!IsPlayablePart(part) || (uint)index >= InstrumentModels.Count) return;
            if (Model(part) == index) return;
            var next = models.ToCharArray();
            next[(int)part - 1] = (char)('0' + index);
            models = new string(next);
        }

        private static bool IsPlayablePart(PerformanceMode part)
        {
            return part > PerformanceMode.Auto && (int)part <= InstrumentModels.PartCount;
        }

        public void CopyModelsFrom(Idol other) { models = other.models; }
        public int Hat, Top = -1, Bottom = -1, Shoes;
        public int HatColor = -1, TopColor = -1, BottomColor = -1, ShoeColor = -1;
        public bool PersonalOutfit;
        public Idol Copy() { return (Idol)MemberwiseClone(); }

        public void SetOutfit(int set)
        {
            Outfit = set;
            Top = Bottom = -1;
            Hat = set == RedCadet ? 1 : 0;
            Shoes = 0;
            SetFabric(IsKao(set) ? Fabrics.FromRgb(set == NightBloom ? 0x99243f : 0xc41f3e) : Fabric);
        }

        public void SetFabric(int index)
        {
            Fabric = index;
            HatColor = TopColor = BottomColor = ShoeColor = -1;
        }

        // Keep the original eight-field idol records intact. Append one
        // optional line per member so a missing field can't shift the roster.
        internal string WardrobeLine()
        {
            return String.Join(",", new[] { InstrumentFinish, InstrumentColor, AccessoryColor,
                Hat, HatColor, Top, TopColor, Bottom, BottomColor, Shoes, ShoeColor, PersonalOutfit ? 1 : 0,
                Fringe, Highlight, Traits, Dance }) + "," + models + (LeftHanded ? ",1" : ",0") +
                (SecondLightColor < 0 ? "" : "," + SecondLightColor);
        }

        internal void ReadWardrobe(string line)
        {
            string[] fields = line.Split(',');
            InstrumentFinish = Settings.Choice(fields, 0, InstrumentFinishes.Length);
            InstrumentColor = Fabrics.Read(fields, 1, -1);
            AccessoryColor = Fabrics.Read(fields, 2, -1);
            Hat = Settings.Choice(fields, 3, Hats.Length);
            HatColor = Fabrics.Read(fields, 4, -1);
            Top = Settings.Choice(fields, 5, Outfits.Length, -1);
            TopColor = Fabrics.Read(fields, 6, -1);
            Bottom = Settings.Choice(fields, 7, Outfits.Length, -1);
            BottomColor = Fabrics.Read(fields, 8, -1);
            Shoes = Settings.Choice(fields, 9, ShoeStyles.Length);
            ShoeColor = Fabrics.Read(fields, 10, -1);
            PersonalOutfit = Settings.Choice(fields, 11, 2) == 1;
            Fringe = Settings.Choice(fields, 12, Fringes.Length);
            Highlight = HairColors.Read(fields, 13, -1);
            Traits = Settings.Choice(fields, 14, TraitNames.Length);
            Dance = Settings.Choice(fields, 15, DanceStyles.Names.Length);
            string saved = fields.Length > 16 ? fields[16] : "";
            LeftHanded = Settings.Choice(fields, 17, 2) == 1;
            SecondLightColor = Fabrics.Read(fields, 18, -1);
            for (int i = 0; i < InstrumentModels.PartCount; i++)
            {
                int model = i < saved.Length ? saved[i] - '0' : 0;
                SetModel((PerformanceMode)(i + 1), (uint)model < InstrumentModels.Count ? model : 0);
            }
        }

        internal void LimitWardrobe(int level)
        {
            if (AccessoryLevel(Accessory) > level) Accessory = 0;
            if (OutfitLevel(Outfit) > level) Outfit = 0;
            if (OutfitLevel(Top) > level) Top = -1;
            if (OutfitLevel(Bottom) > level) Bottom = -1;
            if (HatLevel(Hat) > level) Hat = 0;
            if (ShoeLevel(Shoes) > level) Shoes = 0;
        }

        public void Append(List<string> lines)
        {
            lines.AddRange(new[] { Name, Style.ToString(), Outfit.ToString(), Accessory.ToString(),
                Hair.ToString(), Fabric.ToString(), Skin.ToString(), Eye.ToString() });
        }

        public void Read(string[] fields, int i)
        {
            if (i < fields.Length && !String.IsNullOrWhiteSpace(fields[i]) && fields[i].Length <= 20)
                Name = fields[i].Trim();
            Style = Settings.Choice(fields, i + 1, Styles.Length);
            Outfit = Settings.Choice(fields, i + 2, Outfits.Length);
            Accessory = Settings.Choice(fields, i + 3, Accessories.Length);
            Hair = HairColors.Read(fields, i + 4);
            Fabric = Fabrics.Read(fields, i + 5);
            Skin = SkinColors.Read(fields, i + 6);
            Eye = Eyes.Read(fields, i + 7);
        }
    }

    internal sealed class Settings
    {
        public Roster Group = new Roster();
        public Idol Star { get { return Group.Idols[0]; } set { Group.Idols[0] = value; } }
        public int Scale, Alignment = 2;
        public string Display = "";
        public bool HideFullScreen;
        public bool FanControls = true;
        // Preserve field 14 for profiles shared with 1.0.0. It no longer affects fan credit.
        private bool legacyRhythm = true;
        public PerformanceMode Performance { get { return Group.Roles[0]; } set { Group.Roles[0] = value; } }
        public static readonly string FileName = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), Program.ProfileName, "settings.txt");
        private string path = FileName;
        private bool restoring;

        internal static int Choice(string[] fields, int i, int count, int fallback = 0)
        {
            int n;
            return i < fields.Length && Int32.TryParse(fields[i], out n) && n >= 0 && n < count ? n : fallback;
        }

        internal void Read(string[] fields)
        {
            if (fields.Length < 1 || fields[0] != "1") return;
            Group = new Roster();
            Star.Read(fields, 1);
            Scale = Choice(fields, 9, Layout.Compact + 1);
            Alignment = Choice(fields, 10, 3, 2);
            HideFullScreen = Choice(fields, 11, 2) == 1;
            Display = fields.Length > 12 ? fields[12] : "";
            // Field 13 belonged to the retired stage mixer. Keep later fields in place.
            legacyRhythm = Choice(fields, 14, 2, 1) == 1;
            Performance = (PerformanceMode)Choice(fields, 15, InstrumentModels.PartCount + 1);
            Group.Read(fields);
            FanControls = Choice(fields, Roster.EndOfSettings, 2, 1) == 1;
            // Stances follow the existing fan control flag, in persistent member ID order.
            for (int id = 0; id < Roster.Capacity; id++)
                Group.Styles[id] = (PlayingStyle)Choice(fields, Roster.EndOfSettings + 1 + id, (int)PlayingStyle.Poise + 1);
            int wardrobe = Roster.EndOfSettings + 1 + Roster.Capacity;
            for (int id = 0; id < Roster.Capacity && wardrobe + id < fields.Length; id++)
                if (!String.IsNullOrEmpty(fields[wardrobe + id])) Group.Idols[id].ReadWardrobe(fields[wardrobe + id]);
            Group.Outfits.Read(fields, wardrobe + Roster.Capacity);
        }

        internal string[] Lines()
        {
            var lines = new List<string> { "1" };
            Star.Append(lines);
            lines.AddRange(new[] { Scale.ToString(), Alignment.ToString(),
                HideFullScreen ? "1" : "0", Display, "0", legacyRhythm ? "1" : "0",
                ((int)Performance).ToString() });
            Group.Append(lines);
            lines.Add(FanControls ? "1" : "0");
            foreach (PlayingStyle style in Group.Styles) lines.Add(((int)style).ToString());
            foreach (Idol idol in Group.Idols) lines.Add(idol.WardrobeLine());
            Group.Outfits.Append(lines);
            return lines.ToArray();
        }

        public void Load()
        {
            Load(FileName);
        }

        internal void Load(string file)
        {
            path = file;
            restoring = false;
#if DEV_BUILD
            // Show the full band on the first launch. Saved dev edits take precedence.
            Alignment = 0;
            Group.Count = Roster.Capacity;
            Group.Formation = 1;
            Group.Order = new[] { 1, 2, 0, 3, 4 };
            Group.Roles = new[] { PerformanceMode.Vocals, PerformanceMode.Guitar,
                PerformanceMode.Violin, PerformanceMode.Piano, PerformanceMode.Drums };
#endif
            bool missing, backupMissing;
            if (TryLoad(file, out missing)) return;
            if (TryLoad(file + ".bak", out backupMissing)) restoring = true;
            else if (!missing || !backupMissing) path = null;
        }

        private bool TryLoad(string file, out bool missing)
        {
            missing = false;
            try
            {
                // Open directly. File.Exists can also return false on access errors.
                if (new FileInfo(file).Length > 65536) return false;
                var fields = File.ReadAllLines(file, new UTF8Encoding(false, true));
                if (!ValidSnapshot(fields)) return false;
                Read(fields);
                return true;
            }
            catch (FileNotFoundException) { missing = true; }
            catch (DirectoryNotFoundException) { missing = true; }
            catch (DecoderFallbackException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            return false;
        }

        // Read intentionally defaults invalid individual choices. Validate a
        // candidate separately so those defaults never replace a good backup.
        private static bool ValidSnapshot(string[] fields)
        {
            const int roster = Roster.EndOfSettings;
            const int wardrobe = roster + 1 + Roster.Capacity;
            const int outfits = wardrobe + Roster.Capacity;
            int n = fields.Length;
            if (n < 9 || fields[0] != "1") return false;
            // Older files end after the original idol, lineup, fan controls,
            // stances or wardrobe. Reject partially written groups of records.
            if (n > 16 && n != roster && n != roster + 1 && n != wardrobe &&
                n != outfits && n != outfits + 1 + OutfitLibrary.Capacity) return false;
            var parsed = new Settings();
            parsed.Read(fields);
            string[] normalized = parsed.Lines();
            for (int i = 0; i < n; i++)
            {
                if (fields[i].IndexOf('\0') >= 0) return false;
                if (fields[i].Trim() == normalized[i] || (i == 13 && fields[i] == "1")) continue;
                if (i < wardrobe || i >= outfits) return false;
                // Wardrobe options and instrument model digits were appended
                // over time. Match only the fields stored by that version.
                var saved = fields[i].Split(',');
                var current = normalized[i].Split(',');
                if (saved.Length < 11 || saved.Length > current.Length) return false;
                for (int j = 0; j < saved.Length; j++)
                    if (j == 16 ? saved[j].Length == 0 || !current[j].StartsWith(saved[j], StringComparison.Ordinal)
                                : saved[j] != current[j]) return false;
            }
            return true;
        }

        public bool Save()
        {
            if (path == null) return false;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                try
                {
                    using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        using (var writer = new StreamWriter(output, new UTF8Encoding(false, true), 1024, true))
                            foreach (string line in Lines()) writer.WriteLine(line);
                        output.Flush(true);
                    }
                    if (File.Exists(path)) File.Replace(temp, path, restoring ? null : path + ".bak");
                    else File.Move(temp, path);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
                restoring = false;
                return true;
            }
            catch (EncoderFallbackException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (SecurityException) { }
            return false;
        }

        // An explicit group equip clears only the per-idol switches. Keep
        // each member's saved garments and dyes available for the next edit.
        internal bool EquipCostume(Progress progress, int style)
        {
            int previous = progress.CostumeStyle;
            if (!progress.EquipAndSave(UpgradeKind.Costume, style)) return false;
            if (!Group.HasPersonalOutfits) return true;
            var prior = Group;
            Group = prior.Copy();
            foreach (var member in Group.Idols) member.PersonalOutfit = false;
            Array.Clear(Group.Outfits.Cycle, 0, Roster.Capacity);
            if (Save()) return true;
            Group = prior;
            progress.EquipAndSave(UpgradeKind.Costume, previous);
            return false;
        }
    }
}
