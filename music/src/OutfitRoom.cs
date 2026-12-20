using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Visualizer
{
    internal sealed partial class LineupEditor
    {
        // The shared rack belongs to the lineup draft. The wearer follows
        // the member arrows, including after the group has been reordered.
        private readonly List<Control> outfitControls = new List<Control>();
        private readonly StudioButton[] storeLook = new StudioButton[OutfitLibrary.Capacity],
            wearLook = new StudioButton[OutfitLibrary.Capacity], clearLook = new StudioButton[OutfitLibrary.Capacity];
        private readonly Performance fitting = new Performance();
        private StudioButton openOutfits, outfitBack, cycleOutfits;
        private bool inOutfits;

        private void BuildOutfits()
        {
            openOutfits = ButtonAt(details, "savedOutfits", "Saved outfits", 671, 14, 117, 39,
                () => ShowOutfits(true));
            hints.SetToolTip(openOutfits, "Share up to four outfits and change looks after leaving the stage.");
            outfitBack = ButtonAt(outfitControls, "outfitBack", "‹  Edit idol", 20, 14, 124, 39,
                () => ShowOutfits(false));
            // One pose keeps the boots, hat and clothing easy to compare.
            fitting.Update(1, new AudioFrame(), MediaFrame.Empty);
            for (int i = 0; i < OutfitLibrary.Capacity; i++)
            {
                int index = i, x = 26 + i * 246;
                wearLook[i] = ButtonAt(outfitControls, "wearOutfit" + i, "Wear", x, 351, 234, 40,
                    delegate { Draft.Outfits.Wear(index, Star); RefreshMember(); });
                storeLook[i] = ButtonAt(outfitControls, "storeOutfit" + i, "", x, 398, 114, 36,
                    delegate { Draft.Outfits.Store(index, Star); RefreshMember(); });
                clearLook[i] = ButtonAt(outfitControls, "clearOutfit" + i, "Clear", x + 120, 398, 114, 36,
                    delegate { Draft.Outfits.Clear(index); RefreshMember(); });
                hints.SetToolTip(clearLook[i], "Remove this outfit from the shared slots. Idols keep their clothes.");
                clearLook[i].AccessibleName = "Clear outfit " + (i + 1);
            }
            cycleOutfits = ButtonAt(outfitControls, "cycleOutfits", "", 32, 463, 254, 42, delegate {
                Draft.Outfits.SetCycle(Id, !Draft.Outfits.Cycle[Id]);
                if (Draft.Outfits.Cycle[Id]) Star.PersonalOutfit = true;
                RefreshMember();
            });
            updateFields.Add(UpdateOutfits);
        }

        private void ShowOutfits(bool open)
        {
            inOutfits = open;
            ShowPage(slot);
            (open ? outfitBack : openOutfits).Focus();
        }

        private void UpdateOutfits()
        {
            if (!inOutfits) return;
            var library = Draft.Outfits;
            int worn = profile.CostumeStyle != 0 && !Star.PersonalOutfit ? -1 : library.Match(Star);
            for (int i = 0; i < OutfitLibrary.Capacity; i++)
            {
                bool filled = library.Slots[i] != null;
                wearLook[i].Visible = clearLook[i].Visible = filled;
                wearLook[i].Text = worn == i ? "Wearing" : "Wear";
                wearLook[i].Primary = worn == i;
                wearLook[i].AccessibleName = wearLook[i].Text + " outfit " + (i + 1);
                storeLook[i].Text = filled ? "Replace" : "Save outfit";
                storeLook[i].AccessibleName = storeLook[i].Text + " in slot " + (i + 1);
                Place(storeLook[i], 26 + i * 246, filled ? 398 : 351, filled ? 114 : 234, filled ? 36 : 40);
            }
            cycleOutfits.Enabled = library.Count >= 2;
            cycleOutfits.Primary = library.Cycle[Id];
            cycleOutfits.Text = "Cycle after exit  ·  " + (cycleOutfits.Primary ? "On" : "Off");
            cycleOutfits.AccessibleName = Star.Name + " · " + cycleOutfits.Text;
        }

        private void OutfitPanel(Graphics g)
        {
            Frame(g, new Rectangle(20, 79, 984, 260));
            Landscape(g, new Rectangle(23, 82, 978, 254));
            for (int i = 0; i < OutfitLibrary.Capacity; i++)
            {
                int x = 20 + 246 * i, cx = x + 123;
                if (i > 0) Fill(g, Wire, x, 82, 1, 254);
                bool filled = Draft.Outfits.Slots[i] != null;
                var look = filled ? Draft.Outfits.Preview(i, Star) : null;
                Color tint = filled ? Rgb(Idol.Fabrics[look.Fabric]) : Edge;
                TextAt(g, (i + 1).ToString("00"), micro, filled ? Cyan : Dim, x + 17, 89, 34, 26);
                TextAt(g, filled ? Idol.Outfits[look.Outfit] : "Empty slot", strong, filled ? Paper : Dim,
                    x + 48, 89, 147, 26);
                if (filled)
                {
                    int[] colors = { look.TopColor, look.BottomColor, look.ShoeColor };
                    for (int k = 0; k < colors.Length; k++)
                        Fill(g, colors[k] < 0 ? tint : Rgb(Idol.Fabrics[colors[k]]), x + 191 + k * 13, 97, 10, 10);
                }
                var state = g.Save();
                g.TranslateTransform(cx, 72);
                Pod(g, 0, 237, 81, tint, wearLook[i].Primary);
                g.Restore(state);
                if (filled)
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(stage.PortraitFrame(fitting, look), new Rectangle(cx - 114, 69, 228, 255),
                        new Rectangle(Stage.Center - 38, Stage.Deck - 80, 76, 85), GraphicsUnit.Pixel);
                }
                else
                {
                    // An empty hanger keeps unused slots separate from the
                    // actual costumes each member can try on.
                    Fill(g, Dim, cx - 6, 181, 12, 4);
                    Fill(g, Dim, cx - 9, 185, 4, 5);
                    Fill(g, Dim, cx + 5, 185, 4, 9);
                    Fill(g, Dim, cx - 1, 193, 8, 4);
                    Fill(g, Dim, cx - 2, 196, 4, 9);
                    for (int step = 0; step < 10; step++)
                    {
                        Fill(g, Dim, cx - 2 + step * 4, 204 + step * 2, 6, 4);
                        Fill(g, Dim, cx - 4 - step * 4, 204 + step * 2, 6, 4);
                    }
                    Fill(g, Dim, cx - 40, 225, 80, 4);
                }
            }
            Plate(g, new Rectangle(20, 450, 984, 68), 10, Rgb(0x12152b), Wire);
            TextAt(g, cycleOutfits.Enabled ? "This idol wears the next saved outfit after leaving the stage." :
                "Save at least two outfits to cycle through them.", body, Dim, 306, 462, 539, 44);
            TextAt(g, Draft.Outfits.Count + " / " + OutfitLibrary.Capacity + " SHARED", micro, Cyan,
                846, 462, 139, 44, StringAlignment.Far);
        }
    }
}
