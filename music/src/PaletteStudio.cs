using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Visualizer
{
    internal sealed partial class LineupEditor
    {
        private readonly List<Control> pickerControls = new List<Control>();
        private readonly List<int> recentColors = new List<int>();
        private readonly StudioButton[] presets = new StudioButton[8], bandColors = new StudioButton[8];
        private readonly TextBox[] channels = new TextBox[4];
        private Spectrum square, hue;
        private StudioButton defaultColor, applyColor, before, after, colorSource;
        private Idol colorPreview;
        private ColorPalette colors;
        private Action<int> setDye;
        private string dyeLabel, inherited;
        private int initial, picked, baseRgb, currentRgb;
        private bool updatingColor, pendingDye;
        private bool Picking { get { return colorPreview != null; } }

        private static string Hex(int rgb) { return "#" + rgb.ToString("X6"); }

        private StudioButton Dye(string key, string label, int x, int y, int w, ColorPalette palette,
            Func<int> read, Action<int> write, string inherit = null)
        {
            StudioButton button = null;
            Func<string> dyeName = () => key == "instrument" && Performance.UsesLightsticks(Draft.Roles[Id]) ?
                "Lightstick" : label;
            button = ButtonAt(details, key + "Color", "", x, y, w, 30,
                () => OpenPicker(button, dyeName(), palette, read(), write, inherit));
            updateFields.Add(delegate {
                int index = read();
                string name = dyeName();
                button.Enabled = (key != "hat" || Star.Hat != 0) && (key != "accessory" || Star.Accessory != 3);
                button.Text = index < 0 ? inherit : Hex(palette[index]);
                button.Swatch = index >= 0 ? Rgb(palette[index]) :
                    name == "Lightstick" ? Rgb(Stage.DefaultLightstick) : Color.Empty;
                button.AccessibleName = name + " color " + button.Text;
                hints.SetToolTip(button, "Pick " + name.ToLowerInvariant() + " color  ·  " + button.Text);
            });
            button.Art = delegate(Graphics g, Rectangle r, bool hot) {
                Plate(g, r, 5, hot ? Rgb(0x373968) : NamePlate, hot ? Cyan : Edge);
                Color chip = button.Swatch.GetValueOrDefault();
                int width = w > 100 ? w - 130 : 28;
                if (chip.IsEmpty)
                {
                    if (inherit == "Outfit") chip = Rgb(Idol.Fabrics[Star.Fabric]);
                    else if (key == "highlight") chip = Rgb(Idol.HairColors[Star.Hair]);
                    else chip = Night;
                    Plate(g, new Rectangle(7, 6, width, 18), 3, chip, Edge);
                    for (int u = 10; u < 7 + width - 6; u += 7)
                        g.DrawLine(Pens.White, u, 19, u + 5, 10);
                }
                else Plate(g, new Rectangle(7, 6, width, 18), 3, chip, Edge);
                if (w > 100) TextAt(g, button.Text, micro, Paper, width + 16, 0, 80, 30);
                for (int i = 0; i < 6; i++)
                    Fill(g, Rgb(Spectrum.Rgb(i * 58, .67, 1)), w - 24 + i * 3, 9, 3, 12);
                if (!button.Enabled) Fill(g, Color.FromArgb(172, Night), 0, 0, w, 30);
            };
            return button;
        }

        private void BuildPicker()
        {
            ButtonAt(pickerControls, "pickerBack", "‹  Edit idol", 20, 14, 124, 39, () => ClosePicker(false));
            square = new Spectrum(false) { Name = "spectrum", AccessibleName = "Saturation and brightness" };
            hue = new Spectrum(true) { Name = "hue", AccessibleName = "Hue" };
            Place(square, 368, 129, 319, 251);
            Place(hue, 701, 129, 32, 251);
            foreach (var field in new[] { square, hue })
            {
                field.TabIndex = Controls.Count;
                pickerControls.Add(field);
                Controls.Add(field);
                field.Changed = delegate {
                    square.Hue = hue.Hue;
                    PreviewColor(colors.FromRgb(Spectrum.Rgb(hue.Hue, square.Saturation, square.Value)), null, true);
                };
            }
            before = ButtonAt(pickerControls, "previousColor", "", 757, 150, 108, 46, RestoreColor);
            hints.SetToolTip(before, "Restore the starting color");
            after = ButtonAt(pickerControls, "newColor", "", 873, 150, 108, 46, delegate { });
            after.TabStop = false;
            after.Cursor = Cursors.Default;
            after.AccessibleRole = AccessibleRole.Graphic;
            string[] keys = { "hex", "red", "green", "blue" };
            for (int i = 0; i < channels.Length; i++)
            {
                var input = new PixelInput { Name = keys[i], AccessibleName = keys[i] + " value",
                    TabIndex = Controls.Count, TextAlign = HorizontalAlignment.Center,
                    BorderStyle = BorderStyle.None, ForeColor = Paper, BackColor = NamePlate, AutoSize = false };
                channels[i] = input;
                Place(input, i == 0 ? 810 : 760 + (i - 1) * 78, i == 0 ? 217 : 286, i == 0 ? 167 : 62, 24);
                input.TextChanged += delegate { ReadColor(input); };
                input.Enter += delegate { input.SelectAll(); };
                pickerControls.Add(input);
                Controls.Add(input);
            }
            defaultColor = ButtonAt(pickerControls, "defaultColor", "", 757, 338, 224, 42,
                delegate { if (inherited == null) RestoreColor(); else PreviewColor(-1); });
            defaultColor.Selected = () => picked < 0;
            for (int i = 0; i < presets.Length; i++)
            {
                int n = i;
                presets[i] = ButtonAt(pickerControls, "preset" + n, "", 474 + 64 * i, 410, 58, 38,
                    () => PreviewColor(n));
                presets[i].Selected = () => picked == n;
                bandColors[i] = ButtonAt(pickerControls, "bandColor" + n, "", 474 + 64 * i, 462, 58, 38,
                    () => PreviewColor(colors.FromRgb(bandColors[n].Swatch.Value.ToArgb())));
                bandColors[i].Selected = () => picked >= 0 && bandColors[n].Swatch == Rgb(currentRgb);
            }
            ButtonAt(pickerControls, "cancelColor", "Cancel", 706, 545, 112, 42, () => ClosePicker(false));
            applyColor = ButtonAt(pickerControls, "applyColor", "Apply color", 830, 545, 174, 42, () => ClosePicker(true));
            applyColor.Primary = true;
            foreach (var control in pickerControls) control.Visible = false;
        }

        private void OpenPicker(StudioButton source, string label, ColorPalette palette, int choice,
            Action<int> write, string inherit)
        {
            colorSource = source;
            dyeLabel = label;
            colors = palette;
            setDye = write;
            initial = choice;
            inherited = inherit;
            baseRgb = label == "Lightstick" ? Stage.DefaultLightstick :
                inherit == "Auto" ? Stage.AutomaticShine(Star) : Idol.Fabrics[Star.Fabric];
            SuspendLayout();
            foreach (var c in details) c.Visible = c == portrait;
            save.Visible = Controls["cancel"].Visible = false;
            foreach (var c in pickerControls) c.Visible = true;
            AcceptButton = applyColor;
            defaultColor.Text = inherit == null ? "Restore initial color" : inherit == "Outfit" ? "Use outfit color" :
                inherit == "Auto" ? "Automatic highlights" : "Use original colors";
            defaultColor.AccessibleName = defaultColor.Text;
            var shared = new List<int>(recentColors);
            for (int i = 0; i < Draft.Count; i++) AddColor(shared, Idol.Fabrics[Draft.Idols[i].Fabric]);
            for (int i = 0; i < Draft.Count; i++)
            {
                var member = Draft.Idols[i];
                AddColor(shared, Idol.HairColors[member.Hair]);
                if (member.Highlight >= 0) AddColor(shared, Idol.HairColors[member.Highlight]);
                foreach (int tint in new[] { member.TopColor, member.BottomColor, member.HatColor,
                    member.ShoeColor, member.AccessoryColor, member.InstrumentColor, member.SecondLightColor })
                    if (tint >= 0) AddColor(shared, Idol.Fabrics[tint]);
                AddColor(shared, Idol.Eyes[member.Eye]);
                AddColor(shared, Idol.SkinColors[member.Skin]);
            }
            // Only the shortcuts change. All eight original skin indices
            // still round-trip through saved lineups and the RGB picker.
            int count = palette == Idol.SkinColors ? 4 : palette.Length;
            int stride = 64 * presets.Length / count;
            for (int i = 0; i < presets.Length; i++)
            {
                presets[i].Visible = i < count;
                if (i < count)
                {
                    Place(presets[i], 474 + stride * i, 410, stride - 6, 38);
                    SetSample(presets[i], palette[i], "Preset");
                }
                bandColors[i].Visible = i < shared.Count;
                if (i < shared.Count) SetSample(bandColors[i], shared[i], "Reuse");
            }
            SetSample(before, choice < 0 ? InheritedSample : palette[choice], "Initial");
            hue.Hue = 0;
            RestoreColor();
            RepaintScene();
            ResumeLayout(true);
            square.Focus();
        }

        private static void AddColor(List<int> list, int rgb)
        {
            if (list.Count < 8 && !list.Contains(rgb)) list.Add(rgb);
        }

        private void SetSample(StudioButton button, int rgb, string label)
        {
            button.Swatch = rgb < 0 ? Color.Empty : Rgb(rgb);
            button.AccessibleName = label + "  " + (rgb < 0 ? inherited : Hex(rgb));
            hints.SetToolTip(button, button.AccessibleName);
            button.Invalidate();
        }

        private void ReadColor(TextBox field)
        {
            if (updatingColor || !Picking) return;
            int rgb = 0;
            bool valid = true;
            if (field == channels[0])
            {
                string value = field.Text.Trim();
                if (value.StartsWith("#")) value = value.Substring(1);
                valid = value.Length == 6 && Int32.TryParse(value, NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture, out rgb);
            }
            else for (int i = 1; i < channels.Length; i++)
            {
                byte part;
                if (!Byte.TryParse(channels[i].Text, NumberStyles.None, CultureInfo.InvariantCulture, out part)) valid = false;
                rgb = (rgb << 8) | part;
            }
            if (valid) PreviewColor(colors.FromRgb(rgb), field);
            else
            {
                field.ForeColor = Pink;
                applyColor.Enabled = false;
            }
        }

        private int InheritedSample { get { return inherited == "Original" && dyeLabel != "Lightstick" ? -1 : baseRgb; } }

        private void RestoreColor()
        {
            PreviewColor(initial, restore: true);
        }

        private void PreviewColor(int choice, TextBox field = null, bool dragging = false, bool restore = false)
        {
            // A whole-outfit dye resets four overrides. Always audition on a
            // fresh copy, so Cancel can discard the whole change at once.
            colorPreview = Draft.Idols[Id].Copy();
            picked = choice;
            pendingDye = !restore;
            if (pendingDye) setDye(choice);
            currentRgb = choice < 0 ? baseRgb : colors[choice];
            Color c = Rgb(currentRgb);
            if (!dragging)
            {
                double hi = Math.Max(c.R, Math.Max(c.G, c.B)), lo = Math.Min(c.R, Math.Min(c.G, c.B));
                if (hi > lo) hue.Hue = c.GetHue();
                square.Hue = hue.Hue;
                square.Saturation = hi == 0 ? 0 : 1 - lo / hi;
                square.Value = hi / 255;
            }
            updatingColor = true;
            string[] values = { Hex(currentRgb), c.R.ToString(), c.G.ToString(), c.B.ToString() };
            for (int i = 0; i < channels.Length; i++)
            {
                if (channels[i] != field) channels[i].Text = values[i];
                channels[i].ForeColor = Paper;
            }
            updatingColor = false;
            applyColor.Enabled = true;
            SetSample(after, choice < 0 ? InheritedSample : currentRgb, "Preview");
            foreach (var control in pickerControls) if (!(control is TextBox)) control.Invalidate();
            portrait.Invalidate();
        }

        private void ClosePicker(bool apply)
        {
            if (!Picking) return;
            SuspendLayout();
            colorPreview = null;
            if (apply && pendingDye)
            {
                setDye(picked);
                if (picked >= 0)
                {
                    recentColors.Remove(currentRgb);
                    recentColors.Insert(0, currentRgb);
                    if (recentColors.Count > 8) recentColors.RemoveAt(8);
                }
            }
            AcceptButton = null;
            foreach (var control in pickerControls) control.Visible = false;
            foreach (var control in details) control.Visible = true;
            previous.Visible = next.Visible = Draft.Count > 1;
            save.Visible = Controls["cancel"].Visible = true;
            RefreshMember();
            ResumeLayout(true);
            colorSource.Focus();
        }

        private void PaintPalette(Graphics g)
        {
            TextAt(g, Star.Name, strong, Paper, 33, 96, 289, 41, StringAlignment.Center);
            TextAt(g, "LIVE PREVIEW", micro, Cyan, 33, 473, 289, 37, StringAlignment.Center);
            TextAt(g, dyeLabel + " color", display, Paper, 365, 82, 300, 35);
            TextAt(g, "HUE", micro, Cyan, 678, 88, 78, 30, StringAlignment.Center);
            TextAt(g, "BEFORE", micro, Dim, 757, 122, 108, 24, StringAlignment.Center);
            TextAt(g, "PREVIEW", micro, Cyan, 873, 122, 108, 24, StringAlignment.Center);
            TextAt(g, "HEX", micro, Dim, 757, 212, 45, 31);
            string[] names = { "RED", "GREEN", "BLUE" };
            for (int i = 0; i < names.Length; i++)
                TextAt(g, names[i], micro, Dim, 757 + i * 78, 258, 68, 23, StringAlignment.Center);
            foreach (var box in channels)
            {
                Rectangle r = bounds[box];
                r.Inflate(4, 5);
                Plate(g, r, 4, NamePlate, Edge);
            }
            Fill(g, Wire, 368, 396, 613, 1);
            TextAt(g, "PRESETS", micro, Dim, 368, 410, 100, 38);
            TextAt(g, "LINEUP", micro, Cyan, 368, 462, 100, 38);
        }
    }
}
