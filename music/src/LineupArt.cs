using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Visualizer
{
    // Shared with the display in Studio Session.
    internal static class PixelAlphabet
    {
        internal static readonly int[][] Letters = {
            new[]{14,17,17,31,17,17,17}, new[]{30,17,17,30,17,17,30}, new[]{15,16,16,16,16,16,15},
            new[]{30,17,17,17,17,17,30}, new[]{31,16,16,30,16,16,31}, new[]{31,16,16,30,16,16,16},
            new[]{15,16,16,23,17,17,15}, new[]{17,17,17,31,17,17,17}, new[]{31,4,4,4,4,4,31},
            new[]{7,2,2,2,2,18,12}, new[]{17,18,20,24,20,18,17}, new[]{16,16,16,16,16,16,31},
            new[]{17,27,21,21,17,17,17}, new[]{17,25,25,21,19,19,17}, new[]{14,17,17,17,17,17,14},
            new[]{30,17,17,30,16,16,16}, new[]{14,17,17,17,21,18,13}, new[]{30,17,17,30,20,18,17},
            new[]{15,16,16,14,1,1,30}, new[]{31,4,4,4,4,4,4}, new[]{17,17,17,17,17,17,14},
            new[]{17,17,17,17,17,10,4}, new[]{17,17,17,21,21,27,17}, new[]{17,17,10,4,10,17,17},
            new[]{17,17,10,4,4,4,4}, new[]{31,1,2,4,8,16,31}
        };
    }

    internal sealed partial class Stage
    {
        // Use the actual performer, including the active solo, hands and gear.
        // The editor supplies its own floor and light rig.
        internal Bitmap PortraitFrame(Performance show, Idol star)
        {
            alignment = 2;
            Array.Clear(pixels, 0, pixels.Length);
            Performer(show, star, 0);
            return Finish();
        }
    }

    internal sealed partial class LineupEditor
    {
        private static Color Rgb(int value) { return Color.FromArgb(unchecked((int)0xff000000) | value); }
        private static readonly Color Night = Rgb(0x090a1c), NamePlate = Rgb(0x1b1e3b),
            Paper = Rgb(0xf6f6ff), Dim = Rgb(0xa5aed3), Cyan = Rgb(0x58f1fa), Pink = Rgb(0xff579b),
            Edge = Rgb(0x575e92), Wire = Rgb(0x383e67), Iris = Rgb(0xb699ff);
        private readonly Font body = new Font("Segoe UI", 14, GraphicsUnit.Pixel);
        private readonly Font strong = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font small = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font display = new Font("Segoe UI", 22, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font micro = new Font("Consolas", 14, FontStyle.Bold, GraphicsUnit.Pixel);

        private static void TextAt(Graphics g, string value, Font font, Color ink, int x, int y, int w, int h,
            StringAlignment align = StringAlignment.Near)
        {
            PixelUI.Text(g, value, font, ink, new Rectangle(x, y, w, h), align);
        }

        private static void Fill(Graphics g, Color color, int x, int y, int w, int h)
        {
            using (var brush = new SolidBrush(color)) g.FillRectangle(brush, x, y, w, h);
        }

        private static void Plate(Graphics g, Rectangle r, int cut, Color fill, Color line)
        {
            PixelUI.Panel(g, r, fill, line, cut);
        }

        private static void Glint(Graphics g, int x, int y, int size, Color color)
        {
            Fill(g, color, x - size, y - 1, size * 2, 2);
            Fill(g, color, x - 1, y - size - 1, 2, size * 2 + 2);
            if (size > 3) Fill(g, Paper, x - 2, y - 2, 4, 4);
        }
        private static void PixelTitle(Graphics g, string word, int x, int y, int size, Color ink)
        {
            using (var brush = new SolidBrush(ink))
            foreach (char ch in word)
            {
                if (ch == ' ') { x += size * 4; continue; }
                int[] bits = PixelAlphabet.Letters[ch - 'A'];
                for (int v = 0; v < 7; v++)
                for (int u = 0; u < 5; u++)
                    if ((bits[v] & (16 >> u)) != 0) g.FillRectangle(brush, x + u * size, y + v * size, size, size);
                x += size * 6 + 1;
            }
        }

        private static void Emblem(Graphics g, int x, int y)
        {
            string[] art = { "        p        ", "       pp        ", "   c   pw   c    ",
                "    c pwwp c     ", " pppppwwwwppppp  ", "  pwwwwwwwwwwp   ", "   pwwwwwwwwp    ",
                "cc  pwwwwwwp  cc ", "   cpwwwwwwpc    ", "   pwwp  pwwp    ", "   pwp    pwp    ", "   pp      pp    " };
            for (int j = 0; j < art.Length; j++)
            for (int i = 0; i < art[j].Length; i++)
            {
                char c = art[j][i];
                if (c != ' ') Fill(g, c == 'c' ? Cyan : c == 'p' ? Pink : Paper, x + i * 3, y + j * 3, 3, 3);
            }
        }

        private void RepaintScene()
        {
            if (scene == null) scene = new Bitmap(WidthPx, HeightPx);
            using (var g = Graphics.FromImage(scene))
            {
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                g.Clear(Night);
                for (int i = 0; i < HeightPx; i += 4) Fill(g, Rgb(0x11132b), 0, i, WidthPx, 1);
                DrawHeader(g);
                if (inModels) ModelPanel(g);
                else if (inOutfits) OutfitPanel(g);
                else if (inBook) Fill(g, Night, 20, 76, 984, 451);
                else if (Editing) DetailPanels(g);
                else OverviewPanel(g);
                Fill(g, Edge, 20, 534, 984, 1);
                Fill(g, Pink, 20, 533, 96, 3);
                for (int k = 0; k < 3; k++) Fill(g, Pink, 121 + k * 8, 533, 4, 3);
                string hint = Editing ? profile.CostumeStyle == 0 ?
                    "Click a color to open the palette. Outfit color sets all clothing pieces." :
                    Star.PersonalOutfit ? "This idol will wear her personal outfit. Save lineup to apply it." :
                    "Changing clothes switches this idol to her personal outfit." :
                    "Select an idol to edit. Use the arrows below to swap positions.";
                if (Editing && Draft.Roles[Id] == PerformanceMode.Lightstick)
                    hint = "Choose a color beside Finish. During her solo, a wave of that color crosses the crowd.";
                if (Editing && Draft.Roles[Id] == PerformanceMode.DualLightsticks)
                    hint = "Set the first light beside Finish. Stick 2 can match the outfit or use its own color.";
                if (Editing && Draft.Roles[Id] <= PerformanceMode.Vocals)
                {
                    if (Star.Dance == (int)DanceRoutine.Prism + 1)
                        hint = "Prism uses a headset. Choose Prism and Sync on each singer for matching poses.";
                    if (Star.Dance == (int)DanceRoutine.Cascade + 1)
                        hint = "Synced Cascade singers pass the arm pattern along the line while stepping in time.";
                    if (Star.Dance == (int)DanceRoutine.PocketStep + 1)
                        hint = "Pocket Step runs in double time. Turn on Sync to match the swivels, crosses and kicks.";
                }
                if (inOutfits) hint = "Save or replace a shared outfit with this idol’s personal clothing and accessory.";
                if (inBook) hint = BookHint();
                if (inModels) hint = modelHint;
                if (!Editing && Draft.Count == 1) hint = profile.MaxMembers == 1 ?
                    "Select your idol to edit. Leadership 1 opens the next position." :
                    "Select your idol to edit. Use + to bring another member onstage.";
                int venue = profile.StageFor(Draft.Count);
                if (!Editing && SpecialStages.Members(venue) != 0)
                    hint = Progress.Find(UpgradeKind.Stage, venue).Name + "    ·    " + SpecialStages.Description(venue);
                if (Editing && !inOutfits && !inBook && !inModels && SpecialStages.FixedCast(venue))
                    hint = "This stage has fixed parts. Your instrument choice still applies at regular venues.";
                if (Picking) hint = dyeLabel == "Lightstick" ?
                    "The crowd echoes this color during her solo. Pick a shade or type a hex or RGB value." :
                    dyeLabel == "Second lightstick" ?
                    "Pick a separate glow for Stick 2 or choose Use outfit color to follow outfit changes." :
                    dyeLabel == "Whole outfit" ?
                    "This color will replace individual clothing dyes. Cancel keeps them." :
                    "Drag to pick a shade or enter a six-digit hex code or RGB values from 0 to 255.";
                bool invalid = Editing && !Picking && !save.Enabled;
                Glint(g, 33, 566, 5, invalid ? Pink : Cyan);
                TextAt(g, invalid ? "Enter a stage name to keep editing." : hint, body,
                    invalid ? Pink : Dim, 50, 543, inBook ? 513 : 635, 45);
            }
            Invalidate(true);
        }

        private void DrawHeader(Graphics g)
        {
            Fill(g, Rgb(0x14162e), 0, 0, WidthPx, 64);
            for (int x = inOutfits || Picking ? 422 : Editing ? 354 : 292; x < (inOutfits ? 464 : 562); x += 12)
            for (int i = 0; i < 7; i++) Fill(g, Rgb(0x22264a), x + i * 3, 42 - i * 4, 4, 4);
            Fill(g, Edge, 0, 64, WidthPx, 1);
            Fill(g, Cyan, 0, 63, 232, 3);
            for (int i = 0; i < 4; i++) Fill(g, Cyan, 237 + 9 * i, 63, 4, 3);
            string heading = inModels ? "MODELS" : Picking ? "COLOR STUDIO" : inBook ? "LOOKBOOK" :
                inOutfits ? "SAVED OUTFITS" : Editing ? "EDIT IDOL" : "LINEUP";
            int origin = Editing ? 166 : 85;
            if (!Editing) Emblem(g, 22, 14);
            PixelTitle(g, heading, origin + 2, 25, 3, Rgb(0x633ca3));
            PixelTitle(g, heading, origin, 22, 3, Paper);
            if (Editing)
            {
                if (inModels)
                {
                    TextAt(g, Star.Name, display, Paper, 535, 10, 237, 43, StringAlignment.Far);
                    TextAt(g, profile.FanPoints.ToString("N0") + " FP", display, Cyan, 790, 10, 211, 43, StringAlignment.Far);
                    return;
                }
                if (inOutfits || inBook) TextAt(g, Star.Name, display, Cyan, inBook ? 691 : 484,
                    10, inBook ? 97 : 291, 43, StringAlignment.Far);
                TextAt(g, (slot + 1).ToString("00") + "  /  " + Draft.Count.ToString("00"), micro, Paper,
                    834, 14, 134, 36, StringAlignment.Center);
                return;
            }
            string[] heart = { " 11 11 ", "1111111", "1111111", " 11111 ", "  111  ", "   1   " };
            for (int j = 0; j < heart.Length; j++)
            for (int i = 0; i < heart[j].Length; i++)
                if (heart[j][i] == '1') Fill(g, Pink, 578 + i * 3, 25 + j * 3, 3, 3);
            TextAt(g, "FAN RATE", micro, Dim, 608, 13, 76, 39);
            TextAt(g, (110 - 10 * Draft.Count) + "%", strong, Paper, 685, 13, 52, 39);
            Fill(g, Edge, 744, 20, 1, 26);
            TextAt(g, "ON STAGE", micro, Dim, 822, 13, 80, 39);
            TextAt(g, Draft.Count + " / " + profile.MaxMembers, strong, Paper, 904, 13, 64, 39);
        }

        private void OverviewPanel(Graphics g)
        {
            Frame(g, new Rectangle(20, 79, 984, 374));
            Landscape(g, new Rectangle(23, 82, 978, 368));
            for (int i = 0; i < Draft.Count; i++)
            {
                var b = bounds[spots[i]];
                int cx = b.X + b.Width / 2;
                TextAt(g, (i + 1).ToString("00"), micro, Dim, cx - 28, b.Bottom + 1, 56, 26, StringAlignment.Center);
            }
            PixelTitle(g, "FORMATION", 35, 484, 2, Paper);
            TextAt(g, "LEADERSHIP", micro, Dim, 880, 466, 124, 23, StringAlignment.Center);
            TextAt(g, "LV. " + profile.Level(Stat.Leadership), strong, Cyan, 880, 487, 124, 25, StringAlignment.Center);
        }

        private void DetailPanels(Graphics g)
        {
            Frame(g, new Rectangle(20, 76, 315, 449));
            Landscape(g, new Rectangle(23, 145, 309, 320));
            Fill(g, NamePlate, 33, 96, 289, 41);
            Fill(g, Edge, 33, 136, 289, 1);
            TextAt(g, "STAGE NAME", micro, Cyan, 32, 79, 290, 18, StringAlignment.Center);
            Fill(g, Rgb(0x12152b), 348, 77, 656, 448);
            if (Picking) { PaintPalette(g); return; }
            string[] categories = { "PERFORMANCE", "APPEARANCE", "WARDROBE" };
            int[] starts = { 74, 168, 332 };
            for (int i = 0; i < categories.Length; i++)
            {
                int y = starts[i];
                Fill(g, Wire, 358, y + 10, 631, 1);
                Fill(g, NamePlate, 349, y, 140, 20);
                Fill(g, i == 1 ? Pink : Cyan, 349, y, 4, 20);
                TextAt(g, categories[i], micro, i == 1 ? Pink : Cyan, 361, y, 132, 19);
            }
            string[] labels = { "Instrument", "Finish", "Haircut", "Hair color", "Skin", "Accessory",
                "Outfit", "Hat", "Top", "Bottom", "Shoes" };
            int[] rows = { 95, 130, 189, 224, 259, 294, 353, 388, 423, 458, 493 };
            for (int i = 0; i < rows.Length; i++)
                TextAt(g, labels[i], strong, Paper, 360, rows[i], 101, 29);
            string[] rightLabels = { "Stance", Draft.Roles[Id] == PerformanceMode.DualLightsticks ? "Stick 2" : "Dance",
                "Fringe", "Highlights", "Eyes", "Ears / tail" };
            for (int i = 0; i < rightLabels.Length; i++)
                TextAt(g, rightLabels[i], strong, Paper, 674, rows[i], 112, 29);
        }

        private static void Frame(Graphics g, Rectangle r)
        {
            Plate(g, r, 14, Rgb(0x141730), Rgb(0x97a2cc));
            r.Inflate(-3, -3);
            Plate(g, r, 12, Night, Wire);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (scene == null) return;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(scene, new Rectangle(0, TitleHeight, ClientSize.Width, ClientSize.Height - TitleHeight),
                0, 0, WidthPx, HeightPx, GraphicsUnit.Pixel);
        }
    }
}
