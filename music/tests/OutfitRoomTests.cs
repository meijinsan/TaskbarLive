using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class OutfitRoomTests
    {
        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("Saved outfits: " + reason);
        }

        private static void Shot(LineupEditor form, string file)
        {
            Application.DoEvents();
            using (var image = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file + ".png"), ImageFormat.Png);
            }
        }

        public static void Run()
        {
            // Empty path gives a fresh debut or the unlocked Dev profile.
            var profile = Progress.LoadProfile(String.Empty);
            var source = new Roster { Count = profile.MaxMembers };
            bool group = profile.Equip(UpgradeKind.Costume, 2);
            if (group) Array.Reverse(source.Order);
            Roster saved;
            using (var form = new LineupEditor(source, profile))
            {
                form.Show();
                var controls = form.Controls;
                Action<string> click = key => {
                    Check(controls[key].Visible && controls[key].Enabled, "missing button " + key);
                    ((Button)controls[key]).PerformClick();
                };
                Action<string, int> choose = (key, index) => {
                    click(key);
                    var menu = controls[key].ContextMenuStrip;
                    menu.Items[index].PerformClick();
                    menu.Close();
                };
                click("member0");
                int owner = source.Order[0];
                var library = form.Draft.Outfits;
                var member = form.Draft.Idols[owner];
                click("savedOutfits");
                Check(!controls["wearOutfit0"].Visible && !controls["cycleOutfits"].Enabled &&
                    !controls["stageName"].Visible, "empty library");
                click("storeOutfit0");
                Check(library.Match(member) == 0 && !controls["cycleOutfits"].Enabled &&
                    !member.PersonalOutfit, "store changed member");
                for (int i = 1; i < OutfitLibrary.Capacity; i++)
                {
                    click("outfitBack");
                    choose("outfit", i % Idol.Outfits.Length);
                    PaletteTests.Choose(form, "outfit", i);
                    choose("hat", i);
                    choose("shoes", i % Idol.ShoeStyles.Length);
                    choose("accessory", i == 1 ? 1 : 3);
                    if (i == 2) PaletteTests.Choose(form, "top", 7);
                    if (i == 3) PaletteTests.Choose(form, "shoe", 0);
                    click("savedOutfits");
                    click("storeOutfit" + i);
                }
                Check(library.Count == 4 && library.Match(member) == 3 && controls["cycleOutfits"].Enabled,
                    "full library");
                if (group)
                {
                    click("nextMember");
                    int id = source.Order[1];
                    var other = form.Draft.Idols[id];
                    click("wearOutfit1");
                    click("cycleOutfits");
                    Check(library.Match(other) == 1 && other.PersonalOutfit && library.Cycle[id] &&
                        !library.Cycle[owner] && other.Hair == source.Idols[id].Hair, "another idol or identity");
                    click("outfitBack");
                    click("groupOutfit");
                    Check(!library.Cycle[id] && !other.PersonalOutfit, "group costume kept cycling");
                    click("savedOutfits");
                    click("previousMember");
                }
                click("cycleOutfits");
                Check(library.Cycle[owner] && member.PersonalOutfit && source.Outfits.Count == 0,
                    "cycle leaked changes");
                Shot(form, "SavedOutfits");
                click("saveLineup");
                Check(form.DialogResult == DialogResult.OK, "save from outfit page");
                saved = form.Draft;
            }
            using (var form = new LineupEditor(saved, profile))
            {
                form.Show();
                Action<string> click = key => ((Button)form.Controls[key]).PerformClick();
                click("member0");
                click("savedOutfits");
                click("storeOutfit0");
                Check(form.Draft.Outfits.Slots[0].Hat == 3, "replace");
                for (int i = 1; i < OutfitLibrary.Capacity; i++) click("clearOutfit" + i);
                Check(form.Draft.Outfits.Count == 1 && !form.Controls["cycleOutfits"].Enabled &&
                    !form.Draft.Outfits.Cycle[source.Order[0]], "clear and disable cycle");
                Shot(form, "OneSavedOutfit");
                click("cancel");
                Check(form.DialogResult == DialogResult.Cancel && saved.Outfits.Count == 4 &&
                    saved.Outfits.Slots[0].Hat == 0 && saved.Outfits.Cycle[source.Order[0]], "cancel leaked");
            }
            Console.WriteLine("PASS  Four shared outfits, member selection, cycling, replacement, clear, save and cancel");
        }
    }
}
