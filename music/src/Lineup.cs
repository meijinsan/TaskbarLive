using System;
using System.Collections.Generic;

namespace Visualizer
{
    // Persistent member IDs are independent of left-to-right position.
    internal sealed class Roster
    {
        public const int Capacity = 5;
        // Two header fields, position and sync per member, plus four role/look records.
        public const int EndOfSettings = 16 + 2 + Capacity * 2 + (Capacity - 1) * 9;
        public int Count = 1, Formation;
        public int[] Order = { 0, 1, 2, 3, 4 };
        public bool[] Sync = { true, true, true, true, true };
        public PlayingStyle[] Styles = new PlayingStyle[Capacity];
        public PerformanceMode[] Roles = { PerformanceMode.Auto, PerformanceMode.Vocals,
            PerformanceMode.Vocals, PerformanceMode.Vocals, PerformanceMode.Vocals };
        public Idol[] Idols = {
            new Idol(),
            new Idol { Name = "Sora", Style = 1, Hair = 0, Accessory = 1, Fabric = 1, Outfit = 1 },
            new Idol { Name = "Emi", Style = 2, Hair = 4, Accessory = 3, Fabric = 3, Eye = 2, Skin = 2 },
            new Idol { Name = "Rin", Style = 3, Hair = 1, Accessory = 2, Fabric = 2, Outfit = 2, Eye = 1 },
            new Idol { Name = "Yui", Style = 1, Hair = 6, Fabric = 5, Eye = 3, Skin = 3 }
        };

        public OutfitLibrary Outfits = new OutfitLibrary();
        public bool HasPersonalOutfits
        {
            get { return Array.Exists(Idols, member => member.PersonalOutfit) || Array.IndexOf(Outfits.Cycle, true) >= 0; }
        }

        public Roster Copy()
        {
            var copy = (Roster)MemberwiseClone();
            copy.Order = (int[])Order.Clone();
            copy.Sync = (bool[])Sync.Clone();
            copy.Styles = (PlayingStyle[])Styles.Clone();
            copy.Roles = (PerformanceMode[])Roles.Clone();
            copy.Idols = Array.ConvertAll(Idols, i => i.Copy());
            copy.Outfits = Outfits.Copy();
            return copy;
        }

        public void LimitTo(Progress profile)
        {
            Count = Math.Min(Count, profile.MaxMembers);
            foreach (var look in Outfits.Slots)
                if (look != null) look.LimitWardrobe(profile.Level(Stat.Style));
            for (int i = 0; i < Capacity; i++)
            {
                if (!Progress.CanPerform(Roles[i], profile.Level(Stat.Performance)))
                    Roles[i] = i == 0 ? PerformanceMode.Auto : PerformanceMode.Vocals;
                Idols[i].LimitWardrobe(profile.Level(Stat.Style));
                if (DanceStyles.Level(Idols[i].Dance) > profile.Level(Stat.Performance)) Idols[i].Dance = 0;
                for (int part = 1; part <= InstrumentModels.PartCount; part++)
                {
                    var mode = (PerformanceMode)part;
                    if (!profile.OwnsModel(mode, Idols[i].Model(mode))) Idols[i].SetModel(mode, 0);
                }
            }
        }

        // The original 16 settings lines still carry idol 0 and her part.
        public void Append(List<string> lines)
        {
            lines.Add(Count.ToString());
            lines.Add(Formation.ToString());
            for (int id = 0; id < Capacity; id++)
            {
                lines.Add(Order[id].ToString());
                lines.Add(Sync[id] ? "1" : "0");
                if (id == 0) continue;
                lines.Add(((int)Roles[id]).ToString());
                Idols[id].Append(lines);
            }
        }

        public void Read(string[] lines)
        {
            if (lines.Length < 18) return;
            Count = Math.Max(1, Settings.Choice(lines, 16, Capacity + 1, 1));
            Formation = Settings.Choice(lines, 17, 3);
            int used = 0, cursor = 18;
            for (int id = 0; id < Capacity; id++)
            {
                int slot = Settings.Choice(lines, cursor++, Capacity, id);
                if ((used & (1 << slot)) != 0) used = -1;
                used |= 1 << slot;
                Order[id] = slot;
                Sync[id] = Settings.Choice(lines, cursor++, 2, 1) == 1;
                if (id == 0) continue;
                Roles[id] = (PerformanceMode)Math.Max(1, Settings.Choice(lines, cursor++, InstrumentModels.PartCount + 1));
                Idols[id].Read(lines, cursor);
                cursor += 8;
            }
            if (used < 0) for (int i = 0; i < Capacity; i++) Order[i] = i;
        }
    }

    // Reuse the same drawing state between frames. Changing formation only
    // remaps the occupied slots, so a benched member keeps her appearance.
    internal sealed class Lineup
    {
        public int Count, Formation;
        public readonly Idol[] Members = new Idol[Roster.Capacity];
        public readonly Performance[] Shows = new Performance[Roster.Capacity];
        private readonly Performance[] byId = new Performance[Roster.Capacity];

        public Lineup()
        {
            for (int i = 1; i < byId.Length; i++) byId[i] = new Performance();
        }

        public void Bind(Performance lead, Roster group)
        {
            Count = group.Count;
            Formation = group.Formation;
            // Each independent part has its own two-beat offset. Stay within
            // both the 16-beat instrumental loop and the 32-beat dance phrase.
            lead.PhraseOffset = group.Sync[0] || Count == 1 ? 0 : 2;
            byId[0] = lead;
            int placed = 0;
            int relay = 0;
            foreach (int id in group.Order)
            {
                if (id >= Count) continue;
                Members[placed] = group.Idols[id];
                if (id != 0) byId[id].Follow(lead, group.Roles[id], group.Sync[id] ? 0 : (id + 1) * 2);
                byId[id].MemberId = id;
                byId[id].Style = group.Styles[id];
                byId[id].DanceStyle = group.Idols[id].Dance;
                // Cascade is a canon in stage order. Only the arms lag.
                // Skip other parts so there are no holes in the sequence.
                byId[id].RelayOrder = group.Sync[id] && !byId[id].PlayingInstrument &&
                    byId[id].Routine == DanceRoutine.Cascade ? relay++ : 0;
                Shows[placed++] = byId[id];
            }
            lead.Solos.Assign(byId, Count);
        }
    }
}
