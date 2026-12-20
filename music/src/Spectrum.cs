using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Visualizer
{
    // A hue strip and an SV plane share the same input and keyboard handling.
    internal sealed class Spectrum : Control
    {
        private readonly bool strip;
        public Action Changed;
        public double Hue, Saturation, Value;
        public Spectrum(bool hueStrip)
        {
            strip = hueStrip;
            DoubleBuffered = true;
            TabStop = true;
            Cursor = Cursors.Cross;
            SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        }

        public static int Rgb(double degrees, double s, double v)
        {
            double h = degrees / 60, c = v * s, m = v - c, x = c * (1 - Math.Abs(h % 2 - 1));
            double r = h < 1 || h >= 5 ? c : h < 2 || h >= 4 ? x : 0;
            double g = h >= 1 && h < 3 ? c : h < 4 ? x : 0;
            double b = h >= 3 && h < 5 ? c : h >= 2 ? x : 0;
            return (int)Math.Round((r + m) * 255) << 16 | (int)Math.Round((g + m) * 255) << 8 |
                (int)Math.Round((b + m) * 255);
        }

        private void Sample(double x, double y)
        {
            y = Math.Max(0, Math.Min(y, 1));
            if (strip) Hue = y * 360;
            else { Saturation = Math.Max(0, Math.Min(x, 1)); Value = 1 - y; }
            Changed();
        }

        private void Drag(Point p)
        {
            Sample(p.X / (double)Math.Max(1, Width - 1), p.Y / (double)Math.Max(1, Height - 1));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { Focus(); Capture = true; Drag(e.Location); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Capture && e.Button == MouseButtons.Left) Drag(e.Location);
        }

        protected override bool IsInputKey(Keys keys)
        {
            Keys key = keys & Keys.KeyCode;
            return key >= Keys.Left && key <= Keys.Down || base.IsInputKey(keys);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int dx = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
            int dy = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
            if (dx == 0 && dy == 0) return;
            double step = e.Shift ? 10 : 1;
            if (strip) Sample(0, (Hue + (dx + dy) * step) / 360);
            else Sample(Saturation + dx * step / 255, 1 - Value + dy * step / 255);
            e.Handled = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var r = ClientRectangle;
            if (strip)
            {
                using (var brush = new LinearGradientBrush(r, Color.Red, Color.Red, 90f))
                {
                    brush.InterpolationColors = new ColorBlend(7) {
                        Colors = new[] { Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta, Color.Red },
                        Positions = new[] { 0f, 1f/6, 2f/6, .5f, 4f/6, 5f/6, 1f }
                    };
                    g.FillRectangle(brush, r);
                }
                int y = (int)Math.Round(Hue / 360 * (Height - 1));
                g.FillRectangle(Brushes.Black, 0, y - 3, Width, 7);
                g.FillRectangle(Brushes.White, 1, y - 2, Width - 2, 5);
            }
            else
            {
                Color pure = Color.FromArgb(unchecked((int)0xff000000) | Rgb(Hue, 1, 1));
                using (var color = new LinearGradientBrush(r, Color.White, pure, 0f))
                using (var shade = new LinearGradientBrush(r, Color.FromArgb(0, Color.Black), Color.Black, 90f))
                {
                    g.FillRectangle(color, r);
                    g.FillRectangle(shade, r);
                }
                int x = (int)Math.Round(Saturation * (Width - 1)), y = (int)Math.Round((1 - Value) * (Height - 1));
                // Square brackets leave the exact sampled pixel visible.
                int u = Math.Max(1, Width / 150);
                for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    int left = x + (a < 0 ? -4 : 3) * u;
                    int top = y + (b < 0 ? -4 : 3) * u;
                    int dx = left - (a > 0 ? 2 * u : 0), dy = top - (b > 0 ? 2 * u : 0);
                    g.FillRectangle(Brushes.Black, left - 1, dy - 1, u + 2, 3 * u + 2);
                    g.FillRectangle(Brushes.Black, dx - 1, top - 1, 3 * u + 2, u + 2);
                    g.FillRectangle(Brushes.White, left, dy, u, 3 * u);
                    g.FillRectangle(Brushes.White, dx, top, 3 * u, u);
                }
            }
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, r);
        }
    }
}
