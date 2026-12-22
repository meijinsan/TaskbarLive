using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Visualizer
{
    internal sealed partial class LineupEditor
    {
        // A lower resolution backdrop keeps the skyline and lights on a pixel grid.
        private static void Landscape(Graphics g, Rectangle area)
        {
            int w = area.Width / 2, h = area.Height / 2, horizon = h * 57 / 100;
            using (var sky = new Bitmap(w, h))
            using (var s = Graphics.FromImage(sky))
            {
                var random = new Random(117);
                using (var twilight = new LinearGradientBrush(new Rectangle(0, 0, w, horizon),
                    Rgb(0x0c0d26), Rgb(0x452365), 90f))
                    s.FillRectangle(twilight, 0, 0, w, horizon);
                for (int i = 0; i < w / 2; i++)
                {
                    int x = random.Next(w), y = random.Next(horizon - 8);
                    Color ink = i % 3 == 0 ? Rgb(0x616793) : Rgb(0x9471c5);
                    Fill(s, ink, x, y, 1, 1);
                    if (i % 13 == 0)
                    {
                        Fill(s, ink, x - 1, y, 3, 1);
                        Fill(s, ink, x, y - 2, 1, 5);
                        Fill(s, Paper, x, y, 1, 1);
                    }
                }
                for (int layer = 0; layer < 2; layer++)
                for (int x = 0; x < w;)
                {
                    int width = random.Next(5, 14), height = random.Next(4, 34) / (1 + layer);
                    int y = horizon - height;
                    Color block = layer == 0 ? Rgb(0x281b50) : Rgb(0x171432);
                    Fill(s, block, x, y, width, height);
                    if (width > 10) Fill(s, block, x + 2, y - 3, width - 6, 3);
                    for (int u = x + 1; u < x + width - 1; u += 3)
                    for (int v = y + 2; v < horizon; v += 3)
                        if (random.Next(4) == 0) Fill(s, random.Next(5) == 0 ? Rgb(0xcb579c) : Rgb(0x644d9b), u, v, 2, 1);
                    x += width;
                }
                using (var floor = new LinearGradientBrush(new Rectangle(0, horizon, w, h - horizon),
                    Rgb(0x241845), Rgb(0x0b0b22), 90f)) s.FillRectangle(floor, 0, horizon, w, h - horizon);
                using (var grid = new Pen(Rgb(0x41336c)))
                {
                    for (int x = -w; x <= w; x += 44)
                        s.DrawLine(grid, w / 2 + x / 3, horizon, w / 2 + x, h);
                    for (int y = horizon; y < h; y += 4 + (y - horizon) / 3) s.DrawLine(grid, 0, y, w, y);
                }
                Fill(s, Rgb(0x9164d2), 0, horizon, w, 1);
                for (int v = 1; v < h; v += 2) Fill(s, Color.FromArgb(30, Night), 0, v, w, 1);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(sky, area, 0, 0, w, h, GraphicsUnit.Pixel);
            }
            for (int i = 0; i < 3; i++)
            {
                Fill(g, Iris, area.X + 6 + i * 7, area.Y + 6, 4, 3);
                Fill(g, Iris, area.Right - 10 - i * 7, area.Bottom - 9, 4, 3);
            }
        }

        private static void Pod(Graphics g, int center, int y, int radius, Color tint, bool hot)
        {
            int height = radius > 90 ? 18 : 12;
            using (var light = new LinearGradientBrush(new Rectangle(0, 38, 1, y - 37),
                Color.FromArgb(0, tint), Color.FromArgb(hot ? 95 : 51, tint), 90f))
                for (int v = 38; v < y; v += 4)
                {
                    int half = (radius / 2 + radius * (v - 38) / (2 * (y - 38))) / 2 * 2;
                    g.FillRectangle(light, center - half, v, 2 * half, 4);
                }
            // Build the platform in horizontal pixel strips. Shade the
            // vertical lip separately so the light falls across the deck.
            using (var edge = new SolidBrush(tint))
            using (var inner = new SolidBrush(Color.FromArgb(145, tint)))
            using (var baseInk = new SolidBrush(Rgb(0x0b0c24)))
            using (var wash = new SolidBrush(Color.FromArgb(hot ? 145 : 80, tint)))
            {
                for (int v = 0; v < height; v += 2)
                {
                    int half = ArcWidth(radius, height, v);
                    g.FillRectangle(baseInk, center - half, y + v + 6, half * 2, 2);
                    g.FillRectangle(inner, center - half, y + v + 6, half * 2, 2);
                    int next = ArcWidth(radius, height, v + 2);
                    g.FillRectangle(baseInk, center - next, y + v + 6, next * 2, 2);
                }
                for (int v = -height; v < height; v += 2)
                {
                    int level = Math.Abs(v + 1) - 1;
                    int half = ArcWidth(radius, height, level);
                    int next = Math.Min(half - 2, ArcWidth(radius, height, level + 2));
                    g.FillRectangle(edge, center - half, y + v, 2 * half, 2);
                    g.FillRectangle(baseInk, center - next, y + v, 2 * next, 2);
                    g.FillRectangle(wash, center - next, y + v, 2 * next, 2);
                    int rim = ArcWidth(radius - 10, height - 4, level);
                    if (rim <= 0) continue;
                    int inset = Math.Min(rim - 2, ArcWidth(radius - 10, height - 4, level + 2));
                    g.FillRectangle(inner, center - rim, y + v, rim - inset, 2);
                    g.FillRectangle(inner, center + inset, y + v, rim - inset, 2);
                }
            }
            for (int i = -1; i <= 1; i++)
                Fill(g, hot ? Paper : tint, center - 4 + i * 14, y + height + 2, 9, 3);
        }

        private static int ArcWidth(int radius, int height, int row)
        {
            if (row >= height) return 0;
            double t = (row + .5) / height;
            return 2 * (int)Math.Round(radius * Math.Sqrt(1 - t * t) / 2);
        }

        private void PaintPerformer(Graphics g, Rectangle b, int pos, bool hot, bool detail)
        {
            if (pos < 0 || pos >= Draft.Count || band.Shows[pos] == null) return;
            int id = members[pos], row = Stage.FormationRow(Draft.Formation, Draft.Count, pos);
            var idol = detail ? Star : Draft.Idols[id];
            var show = band.Shows[pos];
            Color tint = Rgb(Idol.Fabrics[idol.Fabric]);
            int cx = b.Width / 2, floor = b.Height - (detail ? 31 : 19);
            int radius = detail ? 113 : Math.Min(86, cx - 13);
            if (!detail)
            {
                TextAt(g, idol.Name, display, Night, 4, 4, b.Width - 8, 32, StringAlignment.Center);
                TextAt(g, idol.Name, display, hot ? Cyan : Paper, 4, 2, b.Width - 8, 32, StringAlignment.Center);
                Fill(g, tint, cx - 38, 36, 76, 2);
                Fill(g, tint, cx - 46, 36, 4, 2);
                Fill(g, tint, cx + 42, 36, 4, 2);
                TextAt(g, RoleName(Draft.Roles[id]), strong, hot ? Cyan : Rgb(0xd6dafa),
                    2, 39, b.Width - 4, 23, StringAlignment.Center);
            }
            Pod(g, cx, floor, radius, tint, hot);
            if (hot || detail)
            {
                int frameTop = detail ? 8 : 64;
                foreach (int side in new[] { -1, 1 })
                {
                    int x = cx + (cx - 11) * side;
                    Fill(g, Cyan, x, frameTop, 3, 19);
                    Fill(g, Cyan, side < 0 ? x : x - 14, frameTop, 17, 3);
                    Glint(g, cx + side * (radius - 2), floor - 36, 5, tint);
                    Glint(g, cx + side * (radius - 14), floor - 124, 3, Paper);
                }
            }

            // Leave extra room on the neck side of the sprite.
            bool strings = Performance.UsesHandedness(show.Part);
            bool longNeck = strings || show.Part == PerformanceMode.Trumpet ||
                show.Part == PerformanceMode.Trombone || show.Part == PerformanceMode.Flute;
            int shift = strings ? (idol.LeftHanded ? 4 : -4) : longNeck ? 7 : 0;
            // Allow for raised hands, airborne steps and tall headwear.
            double zoom = detail ? (floor - 4) / 78.0 : Math.Min(3.55, (floor - 62) / 78.0) - row * 0.11;
            if (show.Part == PerformanceMode.Drums || show.Part == PerformanceMode.Piano ||
                show.Part == PerformanceMode.DJ || show.Part == PerformanceMode.Harp)
                zoom = Math.Min(zoom, (cx - 3) / 38.0);
            else if (show.Part == PerformanceMode.Bass || Performance.UsesLightsticks(show.Part))
                zoom = Math.Min(zoom, (cx - 3) / 55.0);
            else if (longNeck) zoom = Math.Min(zoom, (cx - 3) / 44.0);
            else zoom = Math.Min(zoom, (cx - 3) / 43.0);
            int width = (int)Math.Round(zoom * 112);
            int above = (int)Math.Round(zoom * 80);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(stage.PortraitFrame(show, idol), new Rectangle(cx - width / 2 + (int)(shift * zoom),
                floor - above, width, above + (int)Math.Round(zoom * 5)),
                new Rectangle(Stage.Center - 56, Stage.Deck - 80, 112, 85), GraphicsUnit.Pixel);
        }

        private sealed class StudioButton : Button
        {
            private readonly LineupEditor owner;
            public Action<Graphics, Rectangle, bool> Art;
            public Action Populate;
            public Func<bool> Selected;
            public Color? Swatch { get; set; }
            public int Formation = -1;
            public bool Primary, Drop;
            private bool over;

            public StudioButton(LineupEditor editor)
            {
                owner = editor;
                SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer, true);
                FlatStyle = FlatStyle.Flat;
            }

            protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (owner.scene == null || !owner.bounds.ContainsKey(this)) return;
                var source = owner.bounds[this];
                var rect = new Rectangle(Point.Empty, source.Size);
                var g = e.Graphics;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(owner.scene, ClientRectangle, source, GraphicsUnit.Pixel);
                g.ScaleTransform(Width / (float)source.Width, Height / (float)source.Height);
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                bool hot = Enabled && (over || Focused && ShowFocusCues);
                if (Art != null) { Art(g, rect, hot); return; }
                bool chosen = Selected != null && Selected();
                if (Swatch.HasValue)
                {
                    PaintSwatch(g, rect, chosen, hot);
                    if (!Enabled) Fill(g, Color.FromArgb(172, Night), 0, 0, rect.Width, rect.Height);
                    return;
                }

                Color line = !Enabled ? Wire : hot ? Paper : chosen || Primary ? Cyan : Edge;
                Color ink = !Enabled ? Rgb(0x737c9b) : Primary ? Night : chosen ? Cyan : Paper;
                Color fill = !Enabled ? Rgb(0x13152a) : Primary ? (hot ? Paper : Cyan) :
                    chosen ? Rgb(0x12334a) : hot ? Rgb(0x373968) : NamePlate;
                Plate(g, rect, Drop ? 5 : 7, fill, line);
                int w = rect.Width, h = rect.Height, cx = w / 2, cy = h / 2;
                if (Enabled && !Drop && !Swatch.HasValue)
                {
                    Fill(g, Primary ? Rgb(0x2089a6) : Night, 7, h - 5, w - 10, 3);
                    if (Primary || hot || chosen) Fill(g, Primary ? Paper : line, 3, 2, w - 10, 2);
                    if (over && Capture) g.TranslateTransform(0, 2);
                }
                if (Text == "‹" || Text == "›")
                {
                    int sign = Text == "‹" ? -1 : 1;
                    for (int i = -4; i <= 4; i++)
                        Fill(g, hot ? Cyan : ink, cx + sign * (3 - Math.Abs(i)) - 2, cy + i - 1, 4, 2);
                }
                else if (Text == "+" || Text == "−")
                {
                    Fill(g, ink, cx - 7, cy - 1, 14, 3);
                    if (Text == "+") Fill(g, ink, cx - 1, cy - 7, 3, 15);
                }
                else if (Formation >= 0)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        int row = Stage.FormationRow(Formation, 5, i);
                        int v = cy - 3 + (Formation == 0 ? 0 : 6 - 6 * row);
                        Fill(g, chosen ? Paper : Dim, 19 + i * 12, v, 7, 7);
                        Fill(g, chosen ? Cyan : Edge, 19 + i * 12, v + 5, 7, 2);
                    }
                    TextAt(g, Text, owner.strong, ink, 81, 0, w - 90, h, StringAlignment.Center);
                    if (chosen) Fill(g, Cyan, 12, h - 4, w - 24, 3);
                }
                else if (Drop)
                {
                    TextAt(g, Text, owner.strong, ink, 10, 0, w - 38, h - 1);
                    if (Enabled) for (int i = 0; i < 3; i++)
                        Fill(g, hot ? Paper : Cyan, w - 23 + 2 * i, cy - 3 + 2 * i, 10 - 4 * i, 2);
                }
                else
                {
                    bool tick = Primary || this == owner.synch && chosen;
                    int inset = tick ? (w < 120 ? 31 : 38) : 5;
                    if (tick) Tick(g, w < 120 ? 9 : 15, cy - 2, ink);
                    TextAt(g, Text, owner.strong, ink, inset, 0, w - inset - (tick ? 9 : 5), h - 1, StringAlignment.Center);
                }
            }

            private static void Tick(Graphics g, int x, int y, Color ink)
            {
                for (int j = 0; j < 4; j++) Fill(g, ink, x + j * 2, y + j * 2 - 1, 3, 3);
                for (int j = 0; j < 6; j++) Fill(g, ink, x + 6 + j * 2, y + 5 - j * 2, 3, 3);
            }

            private void PaintSwatch(Graphics g, Rectangle r, bool chosen, bool hot)
            {
                bool inherit = Swatch.Value.IsEmpty;
                Color fill = inherit ? NamePlate : Swatch.Value;
                if (chosen || hot) Plate(g, r, 5, hot ? Cyan : Paper, hot ? Cyan : Paper);
                r.Inflate(-2, -2);
                Plate(g, r, 4, fill, chosen ? Night : inherit ? Edge : fill);
                if (inherit) TextAt(g, "↺", owner.strong, chosen ? Cyan : Dim, 0, 0, r.Width + 4, 26, StringAlignment.Center);
                else if (chosen) Tick(g, r.Width / 2 - 7, 13,
                    fill.R + fill.G * 2 + fill.B > 550 ? Night : Paper);
            }
        }
    }
}
