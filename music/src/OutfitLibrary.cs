using System;
using System.Collections.Generic;

namespace Visualizer
{
    // One library per lineup. Slots contain garments and the accessory only.
    // Neither an outfit nor its place in the rotation follows a stage position.
    internal sealed class OutfitLibrary
    {
        public const int Capacity = 4;
        public readonly Idol[] Slots = new Idol[Capacity];
        public readonly bool[] Cycle = new bool[Roster.Capacity];

        public int Count
        {
            get
            {
                int count = 0;
                foreach (var slot in Slots) if (slot != null) count++;
                return count;
            }
        }

        public OutfitLibrary Copy()
        {
            var copy = new OutfitLibrary();
            for (int i = 0; i < Capacity; i++)
                if (Slots[i] != null) copy.Store(i, Slots[i]);
            Array.Copy(Cycle, copy.Cycle, Cycle.Length);
            return copy;
        }

        internal static void Dress(Idol source, Idol target)
        {
            target.Outfit = source.Outfit;
            target.Fabric = source.Fabric;
            target.Accessory = source.Accessory;
            target.AccessoryColor = source.AccessoryColor;
            target.Hat = source.Hat;
            target.HatColor = source.HatColor;
            target.Top = source.Top;
            target.TopColor = source.TopColor;
            target.Bottom = source.Bottom;
            target.BottomColor = source.BottomColor;
            target.Shoes = source.Shoes;
            target.ShoeColor = source.ShoeColor;
            target.PersonalOutfit = true;
        }

        public void Store(int index, Idol member)
        {
            var look = new Idol();
            Dress(member, look);
            Slots[index] = look;
        }

        public void Clear(int index)
        {
            Slots[index] = null;
            if (Count < 2) Array.Clear(Cycle, 0, Cycle.Length);
        }

        public void Wear(int index, Idol member)
        {
            if (Slots[index] != null) Dress(Slots[index], member);
        }

        public Idol Preview(int index, Idol member)
        {
            var copy = member.Copy();
            Wear(index, copy);
            return copy;
        }

        public void SetCycle(int id, bool enabled)
        {
            Cycle[id] = enabled && Count >= 2;
        }

        public int Match(Idol member)
        {
            for (int i = 0; i < Capacity; i++)
            {
                var look = Slots[i];
                if (look != null && look.Outfit == member.Outfit && look.Fabric == member.Fabric &&
                    look.Accessory == member.Accessory && look.AccessoryColor == member.AccessoryColor &&
                    look.Hat == member.Hat && look.HatColor == member.HatColor &&
                    look.Top == member.Top && look.TopColor == member.TopColor &&
                    look.Bottom == member.Bottom && look.BottomColor == member.BottomColor &&
                    look.Shoes == member.Shoes && look.ShoeColor == member.ShoeColor) return i;
            }
            return -1;
        }

        public bool Advance(Roster group)
        {
            bool changed = false;
            for (int id = 0; id < group.Count; id++)
            {
                if (!Cycle[id]) continue;
                var member = group.Idols[id];
                int current = Match(member);
                for (int step = 1; step <= Capacity; step++)
                {
                    int next = (current + step) % Capacity;
                    if (Slots[next] == null || next == current || Match(Slots[next]) != next) continue;
                    Wear(next, member);
                    changed = true;
                    break;
                }
            }
            return changed;
        }

        internal void Append(List<string> lines)
        {
            lines.Add(String.Join(",", Array.ConvertAll(Cycle, enabled => enabled ? "1" : "0")));
            foreach (var s in Slots)
                lines.Add(s == null ? "-" : String.Join(",", new[] {
                    s.Outfit, s.Fabric, s.Accessory, s.AccessoryColor, s.Hat, s.HatColor,
                    s.Top, s.TopColor, s.Bottom, s.BottomColor, s.Shoes, s.ShoeColor }));
        }

        internal void Read(string[] lines, int start)
        {
            if (start >= lines.Length) return;
            var choices = (lines[start] ?? "").Split(',');
            for (int i = 0; i < Capacity && start + 1 + i < lines.Length; i++)
            {
                var fields = (lines[start + 1 + i] ?? "").Split(',');
                if (fields.Length != 12) continue;
                Store(i, new Idol {
                    Outfit = Settings.Choice(fields, 0, Idol.Outfits.Length),
                    Fabric = Idol.Fabrics.Read(fields, 1),
                    Accessory = Settings.Choice(fields, 2, Idol.Accessories.Length),
                    AccessoryColor = Idol.Fabrics.Read(fields, 3, -1),
                    Hat = Settings.Choice(fields, 4, Idol.Hats.Length),
                    HatColor = Idol.Fabrics.Read(fields, 5, -1),
                    Top = Settings.Choice(fields, 6, Idol.Outfits.Length, -1),
                    TopColor = Idol.Fabrics.Read(fields, 7, -1),
                    Bottom = Settings.Choice(fields, 8, Idol.Outfits.Length, -1),
                    BottomColor = Idol.Fabrics.Read(fields, 9, -1),
                    Shoes = Settings.Choice(fields, 10, Idol.ShoeStyles.Length),
                    ShoeColor = Idol.Fabrics.Read(fields, 11, -1)
                });
            }
            for (int id = 0; id < Cycle.Length; id++) SetCycle(id, Settings.Choice(choices, id, 2) == 1);
        }
    }
}
