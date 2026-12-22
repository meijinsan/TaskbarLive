using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Visualizer
{
    // Coordinates are logical pixels. All inks are 24-bit sRGB, composited onto
    // the stage before the native overlay expands them by an integer factor.
    internal sealed partial class Stage : IDisposable
    {
        public const int W = 640, H = 128, Center = 506, Deck = H - 26;
        private const int Ink = 0x100e29, White = 0xfffdfb, Ice = 0xbbfaff;
        private const int Aqua = 0x37edfe, Rose = 0xff518a, Gold = 0xffd56b;
        private int[] pixels = new int[W * H];
        private readonly Bitmap frame = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
        private Bitmap compact;
        private Graphics resize;
        private static int Round(double n) { return (int)Math.Round(n); }
        private static int Mix(int a, int b, double amount)
        {
            int t = (int)(Math.Max(0, Math.Min(amount, 1)) * 256), s = 256 - t;
            return ((((a & 0xff00ff) * s + (b & 0xff00ff) * t) >> 8) & 0xff00ff)
                | ((((a & 0x00ff00) * s + (b & 0x00ff00) * t) >> 8) & 0x00ff00);
        }

        private void Dot(int x, int y, int ink)
        {
            if ((uint)x < W && (uint)y < H) pixels[y * W + x] = ink | unchecked((int)0xff000000);
        }

        private void Box(int x, int y, int w, int h, int ink)
        {
            int end = Math.Min(W, x + w);
            x = Math.Max(0, x);
            ink |= unchecked((int)0xff000000);
            for (int j = Math.Max(0, y); j < Math.Min(H, y + h); j++)
                for (int i = j * W + x; i < j * W + end; i++) pixels[i] = ink;
        }

        // Composite light in premultiplied alpha, leaving the desktop visible
        // between the physical fixtures. No background rectangle is required.
        private void Light(int x, int y, int color, double strength)
        {
            if ((uint)x >= W || (uint)y >= H || strength <= 0) return;
            int at = y * W + x, bg = pixels[at];
            int opacity = (int)((uint)bg >> 24);
            int alpha = opacity + (int)((255 - opacity) * Math.Min(strength, 1));
            pixels[at] = alpha << 24 | Mix(bg, color, strength);
        }

        private void Glow(int x, int y, int radius, int color, double amount)
        {
            int r2 = radius * radius;
            for (int v = -radius; v <= radius; v++)
            for (int u = -radius; u <= radius; u++)
            {
                double weight = 1 - (double)(u * u + v * v) / r2;
                if (weight > 0) Light(x + u, y + v, color, amount * weight * weight);
            }
        }

        private void Limb(int x, int y, int x2, int y2, int ink, int radius)
        {
            // Trim the square brush corners at shoulders, elbows and cuffs.
            int steps = Math.Max(1, Math.Max(Math.Abs(x2 - x), Math.Abs(y2 - y)));
            for (int i = 0; i <= steps; i++)
            {
                int u = x + Round((x2 - x) * (double)i / steps);
                int v = y + Round((y2 - y) * (double)i / steps);
                int d = 2 * radius + 1;
                Box(u - radius + 1, v - radius, d - 2, d, ink);
                Box(u - radius, v - radius + 1, d, d - 2, ink);
            }
        }

        private void Bar(int x, int y, int x2, int y2, int ink, int radius = 0)
        {
            int steps = Math.Max(1, Math.Max(Math.Abs(x2 - x), Math.Abs(y2 - y)));
            for (int i = 0; i <= steps; i++)
            {
                int u = x + Round((x2 - x) * (double)i / steps);
                int v = y + Round((y2 - y) * (double)i / steps);
                if (radius == 0) Dot(u, v, ink);
                else Box(u - radius, v - radius, radius * 2 + 1, radius * 2 + 1, ink);
            }
        }

        private void Oval(int x, int y, int rx, int ry, int ink)
        {
            for (int i = -ry; i <= ry; i++)
            {
                double t = i / (ry + 0.25);
                int width = Round(rx * Math.Sqrt(1 - t * t));
                Box(x - width, y + i, width * 2 + 1, 1, ink);
            }
        }

        private void Spark(int x, int y, int r, int color)
        {
            Box(x - r, y, r * 2 + 1, 1, color);
            Box(x, y - r - 1, 1, r * 2 + 3, color);
            Dot(x, y, White);
        }

        private Bitmap Finish()
        {
            var bits = frame.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, frame.PixelFormat);
            try { Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length); }
            finally { frame.UnlockBits(bits); }
            return frame;
        }

        // The main artwork stays at its native resolution for the dressing
        // room and all integer scales. Only a compact window needs a resample.
        public Bitmap Draw(Performance show, Idol idol, Layout plan)
        {
            DrawScene(show, idol, plan.Alignment);
            if (plan.Width == W) return frame;
            if (compact == null || compact.Width != plan.Width)
            {
                ReleaseCompact();
                compact = new Bitmap(plan.Width, plan.Height, PixelFormat.Format32bppPArgb);
                resize = Graphics.FromImage(compact);
                resize.CompositingMode = CompositingMode.SourceCopy;
                resize.InterpolationMode = InterpolationMode.HighQualityBilinear;
                resize.PixelOffsetMode = PixelOffsetMode.Half;
            }
            resize.DrawImage(frame, new Rectangle(Point.Empty, compact.Size), 0, 0, W, H, GraphicsUnit.Pixel);
            return compact;
        }

        private void ReleaseCompact()
        {
            if (resize != null) resize.Dispose();
            if (compact != null) compact.Dispose();
        }

        public void Dispose()
        {
            ReleaseCompact();
            frame.Dispose();
        }
    }
}
