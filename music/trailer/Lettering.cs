using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Visualizer
{
    internal sealed partial class LiveTrailer
    {
        const int Ink = 0x0c092a, Paper = 0xfffcff, Pink = 0xff548d, Mint = 0x4bf5ff, Gold = 0xffdb75;
        static int R(double x) { return (int)Math.Round(x); }
        static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
        static double Ease(double x) { return Performance.Ease(x); }
        static double Pop(double x) { return 1 - Math.Pow(1 - Clamp(x), 4); }
        static Color C(int rgb, int a = 255)
        {
            return Color.FromArgb(a, rgb >> 16, (rgb >> 8) & 255, rgb & 255);
        }
        static void Box(Graphics g, int c, int x, int y, int w, int h, int a = 255)
        {
            if (a <= 0 || w <= 0 || h <= 0) return;
            using (var fill = new SolidBrush(C(c, a))) g.FillRectangle(fill, x, y, w, h);
        }
        static void Image(Graphics g, Image source, int x, int y, int w, int h)
        {
            g.DrawImage(source, new Rectangle(x, y, w, h), 0, 0, source.Width, source.Height, GraphicsUnit.Pixel);
        }
        static void Poly(Graphics g, int c, params Point[] corners)
        {
            using (var brush = new SolidBrush(C(c))) g.FillPolygon(brush, corners);
        }
        static void Star(Graphics g, int x, int y, int r, int c)
        {
            if (r < 3) return;
            int n = Math.Max(1, r / 9);
            for (int i = -8; i <= 8; i++)
            {
                int h = (Math.Abs(i) < 1 ? 10 : Math.Abs(i) == 1 ? 6 : Math.Abs(i) == 2 ? 3 :
                    Math.Abs(i) == 3 ? 2 : 1) * n;
                Box(g, c, x + i * n, y - h, n, h * 2);
            }
            Box(g, Paper, x - n, y - 2 * n, 3 * n, 4 * n);
        }
        // Letter masks for the angled, extruded marquee, drawn at 3x on screen.
        static readonly string[] Glyphs = {
            "ff ff 18 18 18 18 18 18 18", // T
            "3c 7e e7 c3 c3 ff ff c3 c3", // A
            "7e ff c0 f8 7e 1f 03 ff 7e", // S
            "c3 c7 ce dc f8 dc ce c7 c3", // K
            "fe ff c3 c6 fc c6 c3 ff fe", // B
            "fe ff c3 c3 ff fc dc ce c7", // R
            "c0 c0 c0 c0 c0 c0 c0 ff ff", // L
            "ff ff 18 18 18 18 18 ff ff", // I
            "c3 c3 c3 c3 c3 66 66 3c 18", // V
            "ff ff c0 c0 fc fc c0 ff ff"  // E
        };

        static Bitmap TitleMark()
        {
            const int unit = 4;
            var art = new Bitmap(448, 66, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(art))
            for (int layer = 0; layer < 5; layer++)
            {
                int at = 0;
                foreach (char ch in "TASKBAR LIVE")
                {
                    if (ch == ' ') { at += 14; continue; }
                    bool accent = at > 235;
                    string[] rows = Glyphs["TASKBRLIVE".IndexOf(ch)].Split(' ');
                    for (int y = 0; y < rows.Length * unit; y++)
                    {
                        int row = Convert.ToInt32(rows[y / unit], 16);
                        int face = accent ? (y < 2 ? 0xffe4ff : y < 17 ? 0xffa2c3 : y < 33 ? Pink : 0xff79a7)
                            : y < 18 ? Paper : y < 33 ? 0xbffaff : Mint;
                        int color = layer == 0 ? Ink : layer == 1 ? (accent ? 0xfd498f : 0x4bcfff) :
                            layer == 2 ? Ink : layer == 3 ? (accent ? 0x96205f : 0x5c54c6) : face;
                        int d = new[] { 7, 5, 4, 0, 0 }[layer];
                        int shift = new[] { 6, 5, 4, 4, 0 }[layer];
                        for (int k = 0; k < 8; k++)
                            if ((row & (128 >> k)) != 0)
                                Box(g, color, at + 9 + (36 - y) / 3 + k * unit - d,
                                    10 + y + shift - d, unit + 2 * d, 1 + 2 * d);
                    }
                    at += 37;
                }
            }
            return art;
        }

        // Use the same type throughout. The dark keyline preserves legibility
        // over the window lights, including in the small sharing copy.
        static void Type(Graphics g, string words, int x, int y, int size, int color,
            bool centerText = true, bool small = false)
        {
            using (var path = new GraphicsPath())
            using (var family = new FontFamily(small ? "Segoe UI" : "Segoe UI Black"))
            using (var format = StringFormat.GenericTypographic)
            using (var outline = new Pen(C(Ink, 235), small ? size * 0.11f : size * 0.105f))
            using (var fill = new SolidBrush(C(color)))
            {
                path.AddString(words, family, (int)(small ? FontStyle.Bold : FontStyle.Italic),
                    size, new Point(0, 0), format);
                var area = path.GetBounds();
                var state = g.Save();
                g.TranslateTransform(x - (centerText ? area.Width / 2 : 0) - area.Left, y - area.Top);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                outline.LineJoin = LineJoin.Round;
                if (!small)
                {
                    g.TranslateTransform(0, size * 0.055f);
                    g.DrawPath(outline, path);
                    g.TranslateTransform(0, -size * 0.055f);
                }
                g.DrawPath(outline, path);
                g.FillPath(fill, path);
                g.Restore(state);
            }
        }

        static Bitmap Taskbar()
        {
            var art = new Bitmap(W, 78, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(art))
            {
                g.Clear(C(0x141427));
                Box(g, 0x525271, 0, 0, W, 2);
                for (int i = 0; i < 4; i++) Box(g, 0x4ab6ff, 715 + i % 2 * 21, 20 + i / 2 * 21, 18, 18);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(C(Paper), 4))
                {
                    g.DrawEllipse(pen, 797, 20, 27, 27);
                    g.DrawLine(pen, 820, 44, 833, 57);
                    g.DrawLine(pen, 1553, 42, 1562, 33);
                    g.DrawLine(pen, 1562, 33, 1571, 42);
                    for (int j = 0; j < 3; j++)
                        g.DrawArc(pen, 1621 + 6 * j, 28 + j * 6, 34 - j * 12, 34 - j * 12, 226, 88);
                    g.DrawArc(pen, 1697, 25, 22, 25, -62, 124);
                    g.DrawArc(pen, 1693, 19, 34, 38, -62, 124);
                    g.FillPolygon(Brushes.White, new[]{new Point(1688,33), new Point(1696,33),
                        new Point(1704,26),new Point(1704,51),new Point(1696,44),new Point(1688,44)});
                }
                Box(g, 0xffb33c, 879, 27, 45, 31);
                Box(g, 0xffb33c, 879, 22, 21, 6);
                Box(g, Paper, 883, 30, 37, 7);
                Box(g, 0xffde65, 878, 35, 47, 23);
                using (var brush = new SolidBrush(C(0x4ba4f9))) g.FillEllipse(brush, 963, 18, 42, 42);
                using (var pen = new Pen(C(0xb2ffff), 3))
                {
                    g.DrawEllipse(pen, 975, 20, 18, 38);
                    g.DrawLine(pen, 964, 38, 1004, 38);
                }
                Box(g, 0x8086b3, 1045, 22, 46, 34);
                Box(g, Ink, 1047, 25, 42, 29);
                Box(g, 0xb49afc, 1129, 20, 39, 38);
                Box(g, 0x7561d7, 1133, 24, 31, 30);
                Poly(g, Paper, new Point(1134,52), new Point(1143,39), new Point(1150,46),
                    new Point(1156,41), new Point(1163,52));
                using (var pen = new Pen(C(Paper), 3))
                {
                    g.DrawLine(pen, 1053, 31, 1062, 39);
                    g.DrawLine(pen, 1062, 39, 1053, 46);
                    g.DrawLine(pen, 1066, 46, 1078, 46);
                }
                // Pixel headphones and a star echo the real tray icon.
                g.SmoothingMode = SmoothingMode.None;
                using (var pen = new Pen(C(Mint), 5)) g.DrawArc(pen, 1208, 18, 37, 41, 180, 180);
                Box(g, Mint, 1206, 37, 9, 16);
                Box(g, Mint, 1239, 37, 9, 16);
                Star(g, 1226, 43, 12, Gold);
                foreach (int x in new[] { 902, 1068, 1227 }) Box(g, 0x9ed5ff, x - 8, 68, 16, 4);
                Type(g, "8:08 PM", 1818, 29, 26, Paper, true, true);
            }
            return art;
        }
    }
}
