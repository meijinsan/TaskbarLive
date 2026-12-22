using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Visualizer
{
    internal sealed partial class Backstage
    {
        private static Rectangle Box(float scale, int x, int y, int w, int h)
        {
            return Rectangle.Round(new RectangleF(x * scale, y * scale, w * scale, h * scale));
        }

        private static void Write(Graphics g, string text, Font font, Rectangle bounds, Color ink,
            TextFormatFlags align = TextFormatFlags.Left)
        {
            PixelUI.Text(g, text, font, ink, bounds,
                align == TextFormatFlags.Right ? StringAlignment.Far :
                align == TextFormatFlags.HorizontalCenter ? StringAlignment.Center : StringAlignment.Near);
        }

        private static void Sprite(Graphics g, Bitmap image, Rectangle dest)
        {
            var state = g.Save();
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(image, dest, new Rectangle(Point.Empty, image.Size), GraphicsUnit.Pixel);
            g.Restore(state);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            if (preview == null || models == null || message == null) return;
            Graphics g = e.Graphics;
            int d = Math.Max(1, preview.Width / 400);
            int x = preview.Left, y = message.Top - 3 * d;
            using (var scan = new SolidBrush(Color.FromArgb(17, 19, 43)))
                for (int row = 0; row < ClientSize.Height; row += d * 2)
                    g.FillRectangle(scan, 0, row, ClientSize.Width, 1);
            // The Models shortcut covers this connector on the instruments page.
            PixelUI.Fill(g, Edge, models.Left, models.Top + models.Height / 2, models.Width, d);
            PixelUI.Fill(g, Edge, x, y, preview.Width, d);
            PixelUI.Fill(g, Pink, x, y, d * 36, d);
            for (int i = 0; i < 3; i++) PixelUI.Fill(g, Pink, x + (38 + 5 * i) * d, y, 3 * d, d);
        }

        private void DrawPreview(object sender, PaintEventArgs e)
        {
            if (dance == null) return;
            double t = clock.Elapsed.TotalSeconds, beats = t * 2, pulse = Math.Exp(-5 * (beats % 1));
            dance.Update(dance.ArrivalLength + t, new AudioFrame { Active = true, Bpm = 120, Beats = beats, Pulse = pulse,
                Vocals = t % 16 < 8 ? 0.95 : 0, BeatConfidence = 1, Energy = 0.4,
                Bass = 0.3 + pulse * 0.6, Mid = 0.4 + 0.28 * Math.Sin(t * 15), High = pulse * 0.4 },
                new MediaFrame { Available = true, Playing = true });
            SetScene(selected, dance, previewGroup);
            var g = e.Graphics;
            var box = preview.ClientRectangle;
            float s = box.Width / 800f;
            // Discrete dusk bands echo the skyline, behind the actual 640 x 128 scene.
            for (int i = 0; i < 8; i++)
            {
                int y = i * box.Height / 8;
                PixelUI.Fill(g, Color.FromArgb(17 + 5 * i, 20 + 2 * i, 48 + 6 * i),
                    0, y, box.Width, (i + 1) * box.Height / 8 - y);
            }
            Sprite(g, stage.Draw(dance, idol()), box);
            int level = progress.Rank;
            bool max = level == Progress.Ranks.Length - 1;
            long fans = progress.Fans;
            double part = max ? 1 : (fans - Progress.Thresholds[level]) /
                (double)(Progress.Thresholds[level + 1] - Progress.Thresholds[level]);
            string rank = "Rank " + Progress.Ranks[level];
            string total = String.Format("{0:N0} fans", fans);
            string balance = String.Format("{0:N0} FP", progress.FanPoints);
            string next = max ? "Top rank" : String.Format("{0:N0} fans to rank {1}",
                Progress.Thresholds[level + 1] - fans, Progress.Ranks[level + 1]);
            string listening = String.Format("{0:N0}m {1:00}s  ·  {2}  ·  {3}",
                progress.Minutes, progress.RemainderSeconds, stage.Venue == SpecialStages.Podcast ? "Podcast" :
                stage.Venue == SpecialStages.Studio ? "Simulated chat" :
                stage.Venue == SpecialStages.Jazz ? "3 at the tables" : stage.Fans + " in the crowd", fanStatus());
            string focus = SpecialTab ? "Preview    /    " + TitleFor(selected) + "    ·    " + SpecialStages.Size(previewGroup.Count) :
                StatsTab && previewGroup != null && previewGroup.Count > 1 ? "On stage    /    " + previewGroup.Count + " idols" :
                StatsTab || selected < 0 ? "On stage    /    " + idol().Name :
                "Preview    /    " + TitleFor(selected) + (Available(selected) ? "" : "    ·    Locked");
            PixelUI.Panel(g, Box(s, 14, 9, 91, 29), Color.FromArgb(17, 52, 74), Aqua, (int)(5 * s));
            Write(g, rank, large, Box(s, 19, 9, 81, 29), Aqua, TextFormatFlags.HorizontalCenter);
            Symbol(g, Heart, Pink, (int)(126 * s), (int)(23 * s), s);
            Write(g, total, large, Box(s, 142, 8, 166, 30), Paper);
            Write(g, balance, large, Box(s, 313, 8, 154, 30), Peach, TextFormatFlags.Right);
            int done = (int)Math.Round(240 * part);
            using (var filled = new SolidBrush(Aqua))
            using (var empty = new SolidBrush(Edge))
                for (int i = 0; i < 240; i += 12)
                {
                    g.FillRectangle(empty, Box(s, 15 + i, 47, 10, 6));
                    int width = Math.Min(10, done - i);
                    if (width > 0) g.FillRectangle(filled, Box(s, 15 + i, 47, width, 6));
                }
            Write(g, next, normal, Box(s, 263, 40, 204, 20), Muted, TextFormatFlags.Right);
            Write(g, listening, normal, Box(s, 15, 61, 452, 20), Muted);
            Symbol(g, Play, Aqua, (int)(23 * s), (int)(93 * s), s);
            Write(g, focus, bold, Box(s, 38, 82, 429, 22), Paper);
            preview.AccessibleName = String.Join(", ", rank, total, balance, next, listening, focus);
        }

        private void DrawRewards(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            float s = rewards.Width / 568f;
            int level = progress.Level(stat), max = Progress.MaxLevel(stat);
            Color accent = Accents[(int)stat];
            g.Clear(Night);
            PixelUI.Panel(g, rewards.ClientRectangle, PanelColor, Edge, (int)(7 * s));
            Write(g, stat + " rewards", bold, Box(s, 14, 0, 271, 36), accent);
            Write(g, "Shared by all idols", normal, Box(s, 315, 0, 238, 36), Muted, TextFormatFlags.Right);
            using (var row = new SolidBrush(Color.FromArgb(24, 26, 51)))
            using (var highlight = new SolidBrush(Color.FromArgb(35, accent)))
            using (var marker = new SolidBrush(accent))
            {
                for (int i = 0; i <= max; i++)
                {
                    int y = 36 + 187 * i / (max + 1);
                    int h = 36 + 187 * (i + 1) / (max + 1) - y;
                    bool next = i == level + 1;
                    if (next)
                    {
                        g.FillRectangle(highlight, Box(s, 5, y, 558, h));
                        g.FillRectangle(marker, Box(s, 5, y, 3, h));
                    }
                    else if (i % 2 == 0) g.FillRectangle(row, Box(s, 5, y, 558, h));
                    Write(g, "Lv. " + i, normal, Box(s, 14, y, 43, h), i <= level + 1 ? accent : Muted);
                    Write(g, Reward(i), next ? bold : normal, Box(s, 62, y, 391, h), i <= level + 1 ? Paper : Muted);
                    string state = i <= level ? "Unlocked" : String.Format("{0:N0} FP", Progress.Cost(stat, i));
                    Write(g, state, next ? bold : normal, Box(s, 458, y, 95, h),
                        i <= level ? accent : next ? Peach : Muted, TextFormatFlags.Right);
                }
            }
        }

        private sealed class Canvas : Panel
        {
            public Canvas() { DoubleBuffered = true; }
        }

        // Nine columns per symbol. The tab and the preview use the same
        // pixel grid so their marks stay sharp at fractional Windows scales.
        private static readonly int[] Heart = { 198, 495, 511, 511, 254, 124, 56, 16 };
        private static readonly int[] Play = { 64, 96, 120, 126, 120, 96, 64 };
        private static readonly int[] CheckMark = { 0, 1, 3, 6, 268, 408, 240, 96, 0 };
        private static readonly int[] Levels = { 3, 3, 27, 27, 219, 219, 219, 219, 0 };
        private static readonly int[] Theater = { 511, 511, 455, 387, 257, 387, 387, 471, 511 };
        private static readonly int[] Dress = { 68, 238, 511, 379, 56, 124, 124, 254, 511 };
        private static readonly int[] Music = { 7, 63, 63, 33, 33, 39, 231, 224, 224 };
        private static readonly int[] Gem = { 0, 254, 297, 511, 130, 68, 40, 16, 0 };
        private static readonly int[] Group = { 16, 56, 314, 403, 214, 56, 381, 511, 443 };
        private static readonly int[] Lock = { 56, 68, 68, 254, 254, 238, 238, 254, 254 };

        private static void Symbol(Graphics g, int[] mask, Color ink, int x, int y, float scale)
        {
            int d = Math.Max(1, (int)Math.Round(2 * scale));
            x -= 9 * d / 2;
            y -= mask.Length * d / 2;
            using (var brush = new SolidBrush(ink))
            for (int j = 0; j < mask.Length; j++)
            for (int i = 0; i < 9; i++)
                if ((mask[j] & (256 >> i)) != 0)
                    g.FillRectangle(brush, x + i * d, y + j * d, d, d);
        }

        private sealed class PixelCaption : Label
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                if (TextAlign == ContentAlignment.MiddleCenter)
                {
                    float s = Height / 46f;
                    g.Clear(Night);
                    PixelUI.Panel(g, ClientRectangle, Color.FromArgb(16, 42, 60), Edge, (int)(7 * s));
                    if (Text == "Equipped")
                        Symbol(g, CheckMark, Aqua, (int)(29 * s), Height / 2, s);
                    Write(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter);
                }
                else Write(g, Text, Font, ClientRectangle, ForeColor, TextAlign == ContentAlignment.MiddleRight ?
                    TextFormatFlags.Right : TextFormatFlags.Left);
            }
        }

        // Preserve the normal keyboard, click and accessibility behavior of
        // Button. The custom paint responds to focus, hover and held input.
        private abstract class PixelButton : Button
        {
            private bool over, space;
            protected bool Hot { get { return Enabled && (over || (Focused && ShowFocusCues)); } }
            protected bool Held { get { return Enabled && (space || (over && Capture)); } }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); over = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over = false; Invalidate(); }
            protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); space = false; Invalidate(); }
            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Space) { space = true; Invalidate(); }
                base.OnKeyDown(e);
            }
            protected override void OnKeyUp(KeyEventArgs e)
            {
                space = false;
                Invalidate();
                base.OnKeyUp(e);
            }

            protected void Frame(Graphics g, Color fill, Color edge, float scale)
            {
                g.Clear(Night);
                PixelUI.Panel(g, ClientRectangle, fill, Hot ? Paper : edge, (int)(6 * scale));
                if (Focused && ShowFocusCues)
                {
                    int d = Math.Max(1, (int)(2 * scale));
                    PixelUI.Fill(g, Paper, Width - 13 * d, Height - 3 * d, 9 * d, d);
                }
            }
        }

        private sealed class ActionButton : PixelButton
        {
            public int RowHeight;

            private int[] Mark()
            {
                switch (Name)
                {
                    case "stats": return Levels;
                    case "stages": return Theater;
                    case "costumes": return Dress;
                    case "instruments": return Music;
                    case "models": return Gem;
                    case "lineup": return Group;
                    default: return null;
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                float s = Height / (float)RowHeight;
                int d = Math.Max(1, (int)Math.Round(2 * s));
                bool active = Enabled && BackColor != PanelColor;
                bool sub = RowHeight == 32;
                Color fill = Held ? Paper : active ? (sub ? Color.FromArgb(16, 53, 75) : BackColor) :
                    Hot ? Color.FromArgb(49, 52, 92) : PanelColor;
                Color text = Held ? Night : !Enabled ? Muted : active ? (sub ? Aqua : Night) :
                    sub && !Hot ? Muted : Paper;
                Frame(g, fill, active ? BackColor : Edge, s);
                int pad = (int)(6 * s), left = pad, width = Width - pad * 2;
                var mark = Mark();
                if (mark != null)
                {
                    int symbol = 9 * d, gap = (int)(8 * s);
                    width = Math.Min(width - symbol - gap, PixelUI.Measure(Text, Font, g.DpiY));
                    int start = (Width - width - symbol - gap) / 2;
                    Color tint = active || Held || !Enabled ? text : Name == "lineup" ? Pink : Iris;
                    Symbol(g, mark, tint, start + symbol / 2, Height / 2 + (Held ? d : 0), s);
                    left = start + symbol + gap;
                }
                if (active && !sub)
                    PixelUI.Fill(g, Color.FromArgb(95, Night), 5 * d, Height - 2 * d, Width - 6 * d, d);
                var area = new Rectangle(left, Held ? d : 0, width, Height);
                Write(g, Text, Font, area, text, TextFormatFlags.HorizontalCenter);
            }
        }

        private sealed class StatCard : PixelButton
        {
            // Note, dress, crown. Masks are read left to right, at integer pixel scale.
            private static readonly int[][] Icons = {
                new[] { 0x00f, 0x0ff, 0x0ff, 0x0c3, 0x0c3, 0x0c3, 0x0cf, 0x0df, 0x3de, 0x7c0, 0x780, 0x300 },
                new[] { 0x198, 0x39c, 0x7fe, 0xfff, 0xdbb, 0x0f0, 0x1f8, 0x1f8, 0x3fc, 0x7fe, 0xfff, 0x396 },
                new[] { 0x060, 0x0f0, 0x060, 0xc63, 0xe67, 0xfff, 0x7fe, 0x7fe, 0x3fc, 0x000, 0x3fc, 0x000 }
            };
            public Stat Skill;
            private int level;
            private bool selected;

            public void Describe(int value, bool current)
            {
                level = value;
                selected = current;
                AccessibleName = Skill + ", level " + value + " of " + Progress.MaxLevel(Skill);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                float s = Width / 222f;
                Color accent = Accents[(int)Skill];
                Frame(g, Held ? Edge : selected || Hot ? Color.FromArgb(41, 45, 80) : PanelColor,
                    selected ? accent : Edge, s);
                using (var ink = new SolidBrush(accent))
                using (var empty = new SolidBrush(Color.FromArgb(76, 82, 122)))
                {
                    int d = (int)Math.Round(2 * s);
                    var mask = Icons[(int)Skill];
                    for (int y = 0; y < mask.Length; y++)
                        for (int x = 0; x < 12; x++)
                            if ((mask[y] & (1 << (11 - x))) != 0)
                                g.FillRectangle(ink, Width / 8 - 6 * d + x * d, Height / 2 - 6 * d + y * d, d, d);
                    Write(g, Skill.ToString(), Font, Box(s, 54, 13, 108, 23), selected ? accent : Paper);
                    Write(g, "Lv. " + level, Parent.Font, Box(s, 164, 13, 42, 23), accent, TextFormatFlags.Right);
                    int count = Progress.MaxLevel(Skill);
                    for (int i = 0; i < count; i++)
                        g.FillRectangle(i < level ? ink : empty, Box(s, 54 + i * 156 / count, 45, 156 / count - 4, 6));
                }
                if (selected) PixelUI.Fill(g, accent, 0, 0, (int)(128 * s), (int)(3 * s));
            }
        }

        private sealed class Tile : PixelButton
        {
            private string title, status;
            private bool selected;
            private Color statusInk;
            private int[] statusMark;
            private Bitmap image;

            public void SetArt(Bitmap frame, Rectangle crop)
            {
                if (image != null) image.Dispose();
                image = frame.Clone(crop, frame.PixelFormat);
                Invalidate();
            }

            public void Describe(string name, string state, bool focus, bool open, bool locked, bool equipped)
            {
                title = name;
                status = state;
                selected = focus;
                statusInk = open ? Aqua : locked ? Peach : Iris;
                statusMark = equipped ? CheckMark : locked ? Lock : !open ? Group : null;
                AccessibleName = name + ", " + state;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                float s = Height / 186f;
                Frame(g, Held ? Edge : selected ? Color.FromArgb(18, 48, 71) :
                    Hot ? Color.FromArgb(42, 45, 81) : PanelColor, selected ? Aqua : Edge, s);
                int d = Math.Max(1, (int)Math.Round(2 * s));
                int margin = 2 * d;
                var top = new Rectangle(margin, 4 * d, Width - 2 * margin, (int)(107 * s));
                using (var bg = new SolidBrush(Color.FromArgb(15, 16, 40))) g.FillRectangle(bg, top);
                if (image != null)
                {
                    int w = Math.Min(top.Width, top.Height * image.Width / image.Height);
                    int h = w * image.Height / image.Width;
                    Sprite(g, image, new Rectangle((Width - w) / 2, top.Y + (top.Height - h) / 2, w, h));
                }
                int pad = (int)((Width < 160 * s ? 7 : 11) * s);
                PixelUI.Fill(g, selected ? Aqua : Edge, top.X, top.Bottom, top.Width, d);
                if (selected) PixelUI.Fill(g, Aqua, 0, 0, Width - 5 * d, 2 * d);
                Write(g, title, Font, new Rectangle(pad, top.Bottom + (int)(7 * s), Width - 2 * pad, (int)(24 * s)),
                    selected ? Aqua : Paper);
                int inset = statusMark == null || Width < 140 * s ? 0 : (int)(17 * s);
                if (inset > 0)
                    Symbol(g, statusMark, statusInk, pad + inset / 3, top.Bottom + (int)(43 * s), s * .65f);
                Write(g, status, Parent.Font, new Rectangle(pad + inset, top.Bottom + (int)(32 * s),
                    Width - 2 * pad - inset, (int)(22 * s)), statusInk);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && image != null) image.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
