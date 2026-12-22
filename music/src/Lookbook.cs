using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Visualizer
{
    // Editable examples. The member supplies her own face, skin, ears and
    // tail. Hair and wardrobe apply independently of the four saved looks.
    internal static class Lookbook
    {
        private static Idol Set(int outfit, int cut, int fringe, int hair, int shine, int accessory,
            int hat, int shoes, int fabric, int trim)
        {
            return new Idol {
                Outfit = outfit, Style = cut, Fringe = fringe, Hair = Idol.HairColors.FromRgb(hair),
                Highlight = Idol.HairColors.FromRgb(shine), Accessory = accessory,
                AccessoryColor = Idol.Fabrics.FromRgb(trim), Hat = hat, Shoes = shoes,
                Fabric = Idol.Fabrics.FromRgb(fabric), PersonalOutfit = true
            };
        }

        private static Idol Clothes(int outfit)
        {
            var look = new Idol { Accessory = 3, PersonalOutfit = true };
            look.SetOutfit(outfit);
            return look;
        }

        internal static readonly Idol[] Looks = {
            Set( 0,  0, 6, 0x9f4ac3, 0xffa3d7,  0, 0, 0, 0xff447d, 0xff306b),
            Set( 1,  1, 7, 0x983f32, 0xffb382,  1, 2, 2, 0xfb8137, 0xffba32),
            Set( 2,  2, 2, 0x253c72, 0x73c7ff,  2, 0, 0, 0x17adce, 0xffcf53),
            Set( 3,  5, 1, 0xc0b9df, 0x64f3dc,  7, 4, 1, 0x25b884, 0x4b2e73),
            Set( 4,  6, 3, 0x854742, 0xe99968,  7, 1, 4, 0x4557c2, 0x681e45),
            Set( 5, 11, 2, 0x262049, 0x8256b4,  9, 0, 4, 0xe33562, 0xce1840),
            Set( 6,  4, 3, 0xa14d29, 0xffb551,  4, 0, 1, 0xffbb26, 0x439aff),
            Set( 7,  7, 4, 0xe89c42, 0xffed9f,  5, 6, 3, 0xa37dfb, 0xd31a60),
            Set( 8,  8, 5, 0x198579, 0x98f5ee,  3, 5, 0, 0x2256b8, 0xffcf53),
            Set( 9, 10, 5, 0x262a4b, 0x08faba, 10, 0, 5, 0xe61357, 0xff4482),
            Set(10, 13, 6, 0x267f95, 0x9ffff1,  8, 3, 2, 0x119eb3, 0xffde64),
            Set(11,  9, 4, 0x9f95c3, 0xffa9dc, 12, 0, 4, 0x21ba84, 0xffc64b),
            Set(12, 12, 6, 0xe9945d, 0xffecc0, 13, 0, 3, 0xff5998, 0xff5897),
            Set(13,  3, 7, 0x37204e, 0xcd5bfd, 14, 0, 2, 0xc92978, 0x694387),
            Set(14,  4, 3, 0x813932, 0xf29f52, 15, 0, 1, 0x226fc7, 0xeb3346),
            Set(15,  1, 5, 0x17a594, 0xfff883, 16, 0, 5, 0x824cd8, 0x27fcd1),
            Set(16,  2, 2, 0x331f53, 0xd381ea, 17, 0, 4, 0xa750cd, 0xf487dc),
            Set(17,  9, 4, 0xb0bdef, 0xf4ffff, 18, 0, 0, 0x319ed0, 0x75e3ff),
            Set(18, 10, 5, 0x30273e, 0xff3657, 19, 0, 2, 0xef2444, 0xc4e3ff),
            Set(19,  5, 3, 0xc0491f, 0xffc568,  1, 0, 1, 0xc4f536, 0x52406f),
            Set(20,  8, 7, 0x27ab9b, 0xd1ffae, 20, 0, 5, 0x5377df, 0xff4087),
            Set(21, 11, 2, 0x312653, 0x7177ed, 21, 0, 2, 0x18cfe2, 0x44f7ff),
            Set(22,  4, 7, 0xb7acc9, 0xffefff, 21, 0, 1, 0xf13285, 0xff73b0),
            Set(23,  6, 4, 0x974581, 0xffbc9f, 12, 0, 4, 0x7e37ed, 0xffb944),
            Set(24,  1, 3, 0x5d3540, 0xb97e66, 22, 0, 2, 0x385796, 0xffdcad),
            Set(25,  9, 4, 0xc78c52, 0xffe6b5, 22, 0, 4, 0xa62c51, 0xffefe3),
            Set(26,  8, 1, 0x29314a, 0x6b86a5,  7, 0, 2, 0xf7f1ea, 0x433247),
            Set(27, 10, 5, 0xa2afc3, 0xeef6ff, 23, 0, 2, 0xff7934, 0xff9f61),
            Set(28, 11, 2, 0x323f63, 0x67edff, 16, 0, 5, 0x2bdade, 0x48f4ff),
            Set(29,  4, 7, 0x43223e, 0xf23947, 19, 0, 5, 0xda2745, 0xb6c7de),
            Set(30, 14, 4, 0x272266, 0x948bff,  4, 0, 4, 0x2754dc, 0xffca32),
            Set(31, 15, 2, 0x762747, 0xff8a9b,  3, 0, 2, 0x1538b8, 0xff4568),
            Set(32, 16, 3, 0xcb582b, 0xffda7c,  8, 0, 4, 0x2666e8, 0xffbe22),
            Set(33, 16, 3, 0x244661, 0x56eae6, 22, 0, 2, 0xc2cce8, 0x8bf7ef),
            Set(34, 14, 4, 0x73368a, 0xff91cf,  3, 0, 4, 0xb5c7ea, 0xffb4db),
            Set(35, 15, 2, 0x3d3294, 0xbebaff, 11, 0, 2, 0xa3b5d9, 0x84e8ff),
            Clothes(Idol.RubyTails), Clothes(Idol.LaceWaltz), Clothes(Idol.NightBloom),
            Clothes(Idol.RedCadet), Clothes(Idol.IvoryCavalier)
        };

        internal static int Level(Idol look)
        {
            return Math.Max(Math.Max(Idol.OutfitLevel(look.Outfit), Idol.HatLevel(look.Hat)),
                Math.Max(Idol.ShoeLevel(look.Shoes), Idol.AccessoryLevel(look.Accessory)));
        }

        internal static void ApplyHair(Idol source, Idol target)
        {
            target.Style = source.Style;
            target.Fringe = source.Fringe;
            target.Hair = source.Hair;
            target.Highlight = source.Highlight;
        }
    }

    internal sealed partial class LineupEditor
    {
        private readonly List<Control> bookControls = new List<Control>();
        private readonly StudioButton[] looks = new StudioButton[Lookbook.Looks.Length];
        private StudioButton openBook, useHair, useClothes, useBoth;
        private bool inBook;
        private int selectedLook;

        private void BuildBook()
        {
            openBook = ButtonAt(details, "lookbook", "Lookbook", 27, 473, 89, 37, () => ShowBook(true));
            openBook.Selected = () => true;
            hints.SetToolTip(openBook, "Try a coordinated look. Borrow just the hair or just the clothes.");
            ButtonAt(bookControls, "bookBack", "‹  Edit idol", 20, 14, 124, 39, () => ShowBook(false));
            var first = ButtonAt(bookControls, "firstLooks", "Originals", 325, 14, 78, 39, () => SelectLook(0));
            var second = ButtonAt(bookControls, "nextLooks", "Encore", 407, 14, 62, 39, () => SelectLook(12));
            var third = ButtonAt(bookControls, "remixLooks", "Remix", 473, 14, 56, 39, () => SelectLook(18));
            var fourth = ButtonAt(bookControls, "noirLooks", "Noir", 533, 14, 47, 39, () => SelectLook(24));
            var fifth = ButtonAt(bookControls, "prismLooks", "Prism", 584, 14, 54, 39, () => SelectLook(30));
            var kao = ButtonAt(bookControls, "kaoLooks", "Kao", 642, 14, 43, 39, () => SelectLook(Idol.RubyTails));
            first.Selected = () => selectedLook < 12;
            second.Selected = () => selectedLook >= 12 && selectedLook < 18;
            third.Selected = () => selectedLook >= 18 && selectedLook < 24;
            fourth.Selected = () => selectedLook >= 24 && selectedLook < 30;
            fifth.Selected = () => selectedLook >= 30 && selectedLook < Idol.RubyTails;
            kao.Selected = () => Idol.IsKao(selectedLook);
            for (int i = 0; i < looks.Length; i++)
            {
                int index = i;
                var look = Lookbook.Looks[i];
                bool wide = i >= 12;
                bool clothesOnly = Idol.IsKao(index);
                var card = clothesOnly ? ButtonAt(bookControls, "look" + index, "",
                    20 + (index - Idol.RubyTails) * 198, 78, 192, 446, () => SelectLook(index)) :
                    ButtonAt(bookControls, "look" + index, "",
                    20 + (wide ? i % 3 * 331 : i % 6 * 165), 78 + (wide ? i % 6 / 3 : i / 6) * 227,
                    wide ? 322 : 159, 219, () => SelectLook(index));
                looks[i] = card;
                card.Art = (g, b, hot) => DrawLook(g, b, index, hot);
                string info = Idol.Outfits[index] + "  ·  " + (clothesOnly ?
                    Idol.Tops[index] + "  ·  " + Idol.Bottoms[index] : Idol.Styles[look.Style] + "  ·  " + Idol.Fringes[look.Fringe]);
                string gate = StyleGate(Lookbook.Level(look));
                card.AccessibleName = info + (gate == null ? "" : "  ·  Clothes require " + gate);
                hints.SetToolTip(card, card.AccessibleName);
            }
            useHair = ButtonAt(bookControls, "useHair", "Use hair", 569, 545, 125, 42, () => UseLook(true, false));
            useClothes = ButtonAt(bookControls, "useClothes", "Use clothes", 705, 545, 139, 42, () => UseLook(false, true));
            useBoth = ButtonAt(bookControls, "useBoth", "Use both", 855, 545, 149, 42, () => UseLook(true, true));
            useBoth.Primary = true;
        }

        private void ShowBook(bool open)
        {
            inBook = open;
            if (open) selectedLook = Star.Outfit;
            ShowPage(slot);
            (open ? looks[selectedLook] : openBook).Focus();
        }

        private void SelectLook(int index)
        {
            selectedLook = index;
            RefreshBook();
            RepaintScene();
        }

        private void RefreshBook()
        {
            int first = selectedLook < 12 ? 0 : selectedLook / 6 * 6;
            bool clothesOnly = Idol.IsKao(selectedLook);
            int count = first == 0 ? 12 : clothesOnly ? 5 : 6;
            for (int i = 0; i < looks.Length; i++) looks[i].Visible = i >= first && i < first + count;
            useHair.Visible = useBoth.Visible = !clothesOnly;
            useClothes.Primary = clothesOnly;
            useClothes.Enabled = useBoth.Enabled = StyleGate(Lookbook.Level(Lookbook.Looks[selectedLook])) == null;
        }

        private void UseLook(bool hair, bool clothes)
        {
            var look = Lookbook.Looks[selectedLook];
            if (clothes && StyleGate(Lookbook.Level(look)) != null) return;
            if (hair) Lookbook.ApplyHair(look, Star);
            if (clothes) OutfitLibrary.Dress(look, Star);
            ShowBook(false);
        }

        private string BookHint()
        {
            var look = Lookbook.Looks[selectedLook];
            string style = StyleGate(Lookbook.Level(look));
            if (Idol.IsKao(selectedLook))
                return style == null ? "Keep your hair and face. Edit each piece after fitting." :
                    "Kao outfits unlock at " + style + ".";
            if (selectedLook >= 30 && style == null)
                return "Try a row as a trio. Pair with the Prism or Cascade dance.";
            return Idol.Styles[look.Style] + "  /  " + Idol.Fringes[look.Fringe] + "     ·     " +
                (style == null ? "Every piece stays editable." : "Hair is free. Clothes need " + style + ".");
        }

        private void DrawLook(Graphics g, Rectangle b, int index, bool hot)
        {
            var look = Lookbook.Looks[index];
            var model = Star.Copy();
            if (!Idol.IsKao(index)) Lookbook.ApplyHair(look, model);
            OutfitLibrary.Dress(look, model);
            bool chosen = index == selectedLook;
            string gate = StyleGate(Lookbook.Level(look));
            int fabric = Idol.Fabrics[model.Fabric], hair = Idol.HairColors[model.Hair];
            Color edge = hot ? Paper : chosen ? Cyan : Edge;
            Plate(g, b, 10, chosen ? Rgb(0x153248) : hot ? Rgb(0x25294a) : NamePlate, edge);
            if (chosen) Fill(g, Cyan, 0, 0, b.Width - 10, 3);
            TextAt(g, gate == null ? (index + 1).ToString("00") : gate.ToUpperInvariant(),
                micro, gate == null ? Dim : Rgb(0xffce77), 9, 5, 75, 21);
            if (Idol.IsKao(index))
            {
                Fill(g, Rgb(0x302735), 123, 12, 15, 8);
                Fill(g, Rgb(fabric), 140, 12, 15, 8);
                Fill(g, Rgb(0xffead7), 157, 12, 15, 8);
                Pod(g, 96, 236, 79, Rgb(fabric), hot || chosen);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(stage.PortraitFrame(fitting, model), new Rectangle(3, 27, 186, 222),
                    new Rectangle(Stage.Center - 31, Stage.Deck - 70, 62, 74), GraphicsUnit.Pixel);
                TextAt(g, Idol.Outfits[index], display, chosen ? Cyan : Paper, 0, 259, b.Width, 39, StringAlignment.Center);
                Fill(g, Wire, 16, 302, b.Width - 32, 1);
                TextAt(g, "TOP", micro, Iris, 0, 311, b.Width, 22, StringAlignment.Center);
                TextAt(g, Idol.Tops[index], strong, Paper, 0, 332, b.Width, 24, StringAlignment.Center);
                TextAt(g, "BOTTOM", micro, Iris, 0, 373, b.Width, 22, StringAlignment.Center);
                TextAt(g, Idol.Bottoms[index], strong, Paper, 0, 394, b.Width, 24, StringAlignment.Center);
                return;
            }
            Fill(g, Rgb(hair), 95, 12, 15, 8);
            Fill(g, Rgb(Idol.HairColors[model.Highlight]), 112, 12, 15, 8);
            Fill(g, Rgb(fabric), 129, 12, 15, 8);
            Pod(g, 79, 174, 63, Rgb(fabric), hot || chosen);
            if (chosen || hot)
            {
                Glint(g, 23, 89, 4, Cyan);
                Glint(g, 132, 62, 3, Pink);
            }
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(stage.PortraitFrame(fitting, model), new Rectangle(3, 14, 152, 170),
                new Rectangle(Stage.Center - 38, Stage.Deck - 80, 76, 85), GraphicsUnit.Pixel);
            TextAt(g, Idol.Outfits[look.Outfit], strong, chosen ? Cyan : Paper, 4, 188, 151, 26, StringAlignment.Center);
            if (b.Width > 160)
            {
                Fill(g, Wire, 156, 16, 1, 187);
                string[] labels = { "HAIR", "ACCESSORY", "TOP", "BOTTOM" };
                string[] text = { Idol.Styles[look.Style], Idol.Accessories[look.Accessory],
                    Idol.Tops[look.Outfit], Idol.Bottoms[look.Outfit] };
                for (int i = 0; i < labels.Length; i++)
                {
                    TextAt(g, labels[i], micro, chosen ? Cyan : Iris, 171, 12 + 49 * i, 147, 22);
                    TextAt(g, text[i], strong, Paper, 171, 31 + 49 * i, 147, 23);
                }
            }
        }
    }
}
