using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace Visualizer
{
    internal static class PaletteTests
    {
        private static void Check(bool condition, string error)
        {
            if (!condition) throw new InvalidOperationException("Color studio: " + error);
        }

        public static void Run()
        {
            int[] wheel = { 0xff0000, 0xffff00, 0x00ff00, 0x00ffff, 0x0000ff, 0xff00ff, 0xff0000 };
            for (int i = 0; i < wheel.Length; i++)
                Check(Spectrum.Rgb(i * 60, 1, 1) == wheel[i] && Spectrum.Rgb(i * 60, 0, 1) == 0xffffff &&
                    Spectrum.Rgb(i * 60, .7, 0) == 0, "HSV boundaries");
            foreach (var palette in new[] { Idol.Eyes, Idol.Fabrics, Idol.HairColors, Idol.SkinColors })
            {
                for (int i = 0; i < palette.Length; i++)
                    Check(palette.FromRgb(palette[i]) == i, "changed existing preset");
                foreach (int color in new[] { 0, 1, 7, 8, 0x010101, 0x3366cc, 0xffffff })
                {
                    int value = palette.FromRgb(color);
                    Check(value >= 8 && palette[palette.Read(new[] { value.ToString() }, 0)] == color, "lost exact RGB");
                }
                foreach (string corrupt in new[] { "8", "99", "16777215", "33554432", "-3", "", "x" })
                    Check(palette.Read(new[] { corrupt }, 0, -1) == -1, "invalid index accepted");
            }

            int[] originalSkin = { 0xffd4b0, 0xffe5ce, 0xefb789, 0xdc9467, 0xb97251, 0x945137, 0x743f35, 0x5c332d };
            for (int i = 0; i < originalSkin.Length; i++)
            {
                var legacy = new Settings();
                legacy.Read(new[] { "1", "Mira", "0", "0", "0", "0", "0", i.ToString(), "0" });
                Check(legacy.Star.Skin == i && Idol.SkinColors[legacy.Star.Skin] == originalSkin[i] &&
                    legacy.Lines()[7] == i.ToString(), "legacy skin " + i);
            }

            var settings = new Settings();
            Check(Lookbook.Looks.Length == Idol.Outfits.Length, "missing editable examples");
            for (int i = 0; i < Lookbook.Looks.Length; i++)
            {
                var example = Lookbook.Looks[i];
                Check(example.Outfit == i && Lookbook.Level(example) == Idol.OutfitLevel(i),
                    "mismatched lookbook unlock for " + i);
            }
            var group = settings.Group;
            group.Count = Roster.Capacity;
            for (int i = 0; i < group.Count; i++)
            {
                var star = group.Idols[i];
                group.Roles[i] = PerformanceMode.Acoustic + i;
                star.Style = 13 - i;
                star.Fringe = 7 - i;
                star.Traits = 3;
                star.Dance = (int)DanceRoutine.PocketStep + 1 - i;
                star.Hair = Idol.HairColors.FromRgb(i);
                star.Highlight = Idol.HairColors.FromRgb(0xfffedc - i);
                star.Eye = Idol.Eyes.FromRgb(0x1baaff + i);
                star.Skin = Idol.SkinColors.FromRgb(0xab733f + i);
                star.Fabric = Idol.Fabrics.FromRgb(0xeb0077 + i);
                star.Top = 10; star.Bottom = 11; star.Hat = 7; star.Shoes = 5; star.Accessory = 12;
                star.InstrumentFinish = 5;
                star.AccessoryColor = Idol.Fabrics.FromRgb(0xfbacdf + i);
                star.InstrumentColor = Idol.Fabrics.FromRgb(0x4affde + i);
                star.SecondLightColor = Idol.Fabrics.FromRgb(0xfe3281 + i);
                star.HatColor = Idol.Fabrics.FromRgb(0x200027 + i);
                star.TopColor = Idol.Fabrics.FromRgb(0xffffff - i);
                star.BottomColor = Idol.Fabrics.FromRgb(0x26409a + i);
                star.ShoeColor = Idol.Fabrics.FromRgb(i);
                if (i < OutfitLibrary.Capacity) group.Outfits.Store(i, star);
            }
            var loaded = new Settings();
            loaded.Read(settings.Lines());
            Check(String.Join("\n", settings.Lines()) == String.Join("\n", loaded.Lines()), "five members and four shared looks");
            var copied = loaded.Group.Idols[4];
            loaded.Group.Outfits.Wear(0, copied);
            Check(copied.Hair == group.Idols[4].Hair && copied.Dance == group.Idols[4].Dance &&
                copied.Highlight == group.Idols[4].Highlight && copied.InstrumentColor == group.Idols[4].InstrumentColor &&
                copied.SecondLightColor == group.Idols[4].SecondLightColor &&
                copied.Fabric == group.Idols[0].Fabric && copied.ShoeColor == group.Idols[0].ShoeColor,
                "transferring a custom look changed identity");
            loaded.Group.LimitTo(new Progress());
            Check(copied.Style == 9 && copied.Traits == 3 && copied.Fringe == 3 && copied.Dance == 0 &&
                copied.Top == -1 && copied.Bottom == -1 && copied.Shoes == 0 && copied.Hat == 0 &&
                copied.Accessory == 0 && loaded.Group.Outfits.Slots[0].Top == -1, "starter gates");
            var old = new Idol();
            old.ReadWardrobe("2,0,1,3,4,2,0,1,4,1,6,1");
            Check(old.PersonalOutfit && old.Fringe == 0 && old.Highlight == -1 && old.Traits == 0 &&
                old.Dance == 0 && old.ShoeColor == 6 && old.SecondLightColor == -1, "legacy wardrobe");
            Console.WriteLine("PASS  HSV, 24-bit colors, legacy swatches, shared dyes and five member saves");
        }

        private static void Click(LineupEditor room, string key)
        {
            var button = (Button)room.Controls[key];
            Check(button.Visible && button.Enabled, "missing control " + key);
            button.PerformClick();
        }

        public static void Choose(LineupEditor room, string key, int index)
        {
            Click(room, key + "Color");
            Click(room, index < 0 ? "defaultColor" : "preset" + index);
            Click(room, "applyColor");
        }

        private static void Drag(Control field, int x, int y)
        {
            var down = typeof(Spectrum).GetMethod("OnMouseDown", BindingFlags.NonPublic | BindingFlags.Instance);
            down.Invoke(field, new object[] { new MouseEventArgs(MouseButtons.Left, 1, x, y, 0) });
            field.Capture = false;
        }

        public static void Desktop(Progress profile)
        {
            var group = new Roster { Count = 5 };
            group.Idols[0] = new Idol { Name = "Mira", Style = 7, Fringe = 4, Accessory = 5, Hat = 1,
                Outfit = 5, TopColor = 3, BottomColor = 2, ShoeColor = 5, PersonalOutfit = true };
            group.Idols[1].Skin = 7;
            using (var room = new LineupEditor(group, profile))
            {
                room.Show();
                Action<string> click = key => Click(room, key);
                var c = room.Controls;
                click("member0");
                var star = room.Draft.Idols[0];
                click("lookbook");
                click("look11");
                Check(!c["useClothes"].Enabled && !c["useBoth"].Enabled && c["useHair"].Enabled &&
                    !c["saveLineup"].Visible, "locked clothing or unavailable hair");
                click("bookBack");
                Check(star.Style == 7 && star.Outfit == 5, "browsing changed a look");
                click("hair");
                var hair = c["hair"].ContextMenuStrip;
                hair.Items[13].Select();
                var tick = typeof(LineupEditor).GetMethod("Animate", BindingFlags.Instance | BindingFlags.NonPublic);
                var display = typeof(LineupEditor).GetProperty("DisplayGroup", BindingFlags.Instance | BindingFlags.NonPublic);
                tick.Invoke(room, null);
                Check(((Roster)display.GetValue(room)).Idols[0].Style == 13 && star.Style == 7, "hairstyle audition");
                hair.Close();
                Check(display.GetValue(room) == room.Draft && star.Style == 7, "closing menu left audition active");
                click("skinColor");
                for (int i = 0; i < 8; i++)
                {
                    var swatch = c["preset" + i];
                    Check(swatch.Visible == (i < 4), "skin preset visibility " + i);
                    if (i < 4)
                    {
                        click(swatch.Name);
                        Check(c["hex"].Text == "#" + Idol.SkinColors[i].ToString("X6"), "skin swatch color " + i);
                    }
                }
                Check(c["preset0"].Left == c["bandColor0"].Left &&
                    c["preset3"].Right == c["bandColor7"].Right, "skin preset row width");
                Application.DoEvents();
                using (var shot = new Bitmap(room.Width, room.Height))
                {
                    room.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                    shot.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Skin.png"), ImageFormat.Png);
                }
                click("cancelColor");
                Check(star.Skin == 0, "skin change survived Cancel");
                click("nextMember");
                click("skinColor");
                Check(c["hex"].Text == "#5C332D", "legacy skin did not open");
                click("preset0");
                click("previousColor");
                click("applyColor");
                Check(room.Draft.Idols[1].Skin == 7, "legacy skin not restored");
                click("skinColor");
                c["hex"].Text = "#352B26";
                click("applyColor");
                Check(Idol.SkinColors[room.Draft.Idols[1].Skin] == 0x352b26, "custom skin RGB");
                click("previousMember");
                string before = star.WardrobeLine();
                click("outfitColor");
                for (int i = 0; i < 8; i++)
                    Check(c["preset" + i].Visible && c["preset" + i].Bounds.Width == c["bandColor" + i].Bounds.Width,
                        "outfit preset not restored " + i);
                click("bandColor0");
                Check(c["hex"].Text == "#352B26", "skin missing from recent colors");
                Check(!c["saveLineup"].Visible && c["applyColor"].Visible && c["portrait"].Visible, "picker navigation");
                var hex = c["hex"];
                hex.Text = "#fed";
                Check(!c["applyColor"].Enabled, "partial hex accepted");
                hex.Text = "#8822DE";
                Check(c["red"].Text == "136" && c["green"].Text == "34" && c["blue"].Text == "222", "hex input");
                click("cancelColor");
                Check(star.WardrobeLine() == before && star.Fabric == 0, "cancel dropped piece colors");
                click("outfitColor");
                click("preset2");
                click("previousColor");
                click("applyColor");
                Check(star.WardrobeLine() == before && star.Fabric == 0, "restore dropped piece colors");
                click("topColor");
                click("defaultColor");
                Check(hex.Text == "#" + Idol.Fabrics[star.Fabric].ToString("X6"), "inherited dye retained old value");
                click("cancelColor");
                click("hairColor");
                var plane = c["spectrum"];
                Drag(c["hue"], 0, 0);
                Drag(plane, plane.Width - 1, 0);
                Check(hex.Text == "#FF0000", "upper right");
                Drag(plane, 0, 0);
                Check(hex.Text == "#FFFFFF", "upper left");
                Drag(plane, 0, plane.Height - 1);
                Check(hex.Text == "#000000", "bottom");
                c["green"].Text = "256";
                Check(!c["applyColor"].Enabled, "channel overflow");
                c["green"].Text = "200";
                Check(hex.Text == "#00C800", "RGB input");
                hex.Text = "8541d6";
                click("applyColor");
                Check(Idol.HairColors[star.Hair] == 0x8541d6, "manual dye lost");
                click("highlightColor");
                click("bandColor0");
                Check(hex.Text == "#8541D6", "reuse a dye");
                hex.Text = "#F5A4E7";
                click("applyColor");
                click("topColor");
                hex.Text = "#B32865";
                Application.DoEvents();
                using (var shot = new Bitmap(room.Width, room.Height))
                {
                    room.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                    shot.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ColorStudio.png"), ImageFormat.Png);
                }
                click("applyColor");
                Check(Idol.Fabrics[star.TopColor] == 0xb32865, "custom top dropped");
                click("nextMember");
                click("eyeColor");
                click("bandColor0");
                click("applyColor");
                Check(Idol.Eyes[room.Draft.Idols[1].Eye] == 0xb32865, "cross-member dye lost");
                click("previousMember");
                Choose(room, "highlight", -1);
                Check(star.Highlight == -1, "automatic highlights");
                click("dance");
                var menu = c["dance"].ContextMenuStrip;
                Check(!menu.Items[10].Enabled && menu.Items[8].Enabled, "dance progression");
                Check(menu.Items[11].Enabled && menu.Items[12].Enabled && menu.Items[12].Text.Contains("Cascade"),
                    "new dances missing from the microphone selector");
                menu.Items[12].PerformClick();
                menu.Close();
                Check(star.Dance == 12, "Cascade selection was lost");
                click("dance");
                menu.Items[8].PerformClick();
                menu.Close();
                click("role");
                menu = c["role"].ContextMenuStrip;
                Check(!menu.Items[(int)PerformanceMode.Harp].Enabled && menu.Items[(int)PerformanceMode.DJ].Enabled,
                    "dedicated part progression");
                menu.Items[(int)PerformanceMode.DJ].PerformClick();
                menu.Close();
                Check(!c["dance"].Enabled && c["stance"].Enabled && star.Dance == 8, "style retained while playing a part");
                click("lookbook");
                click("look11");
                click("useHair");
                Check(star.Style == 9 && star.Outfit == 5 && star.TopColor >= 0, "hair-only edit");
                click("lookbook");
                click("look4");
                click("useClothes");
                Check(star.Style == 9 && star.Outfit == 4 && star.PersonalOutfit && star.Shoes == 4, "clothing-only edit");
                click("lookbook");
                click("nextMember");
                click("previousMember");
                click("look6");
                Application.DoEvents();
                using (var shot = new Bitmap(room.Width, room.Height))
                {
                    room.DrawToBitmap(shot, new Rectangle(Point.Empty, shot.Size));
                    shot.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Lookbook.png"), ImageFormat.Png);
                }
                click("useBoth");
                Check(star.Outfit == 6 && star.Style == 4 && star.Name == "Mira" && star.Dance == 8 &&
                    room.Draft.Outfits.Count == 0, "identity, saved slots or role changed");
                click("saveLineup");
                Check(room.DialogResult == DialogResult.OK && group.Idols[0].TopColor == 3 &&
                    room.Draft.Roles[0] == PerformanceMode.DJ, "lineup draft");
            }
            Console.WriteLine("PASS  Four skin presets, legacy skin, custom RGB, color preview, cancel, dragging, reuse and dance selector");
        }
    }
}
