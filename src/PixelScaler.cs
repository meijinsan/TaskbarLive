using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Visualizer
{
    // The layered window owns a persistent top-down 32-bit DIB. Each block in
    // that surface is a copy of a single premultiplied source pixel. Looking
    // at its first pixel saves a second full-size copy of the previous frame.
    internal sealed class PixelScaler
    {
        private readonly BitmapData data = new BitmapData();
        private readonly Rectangle bounds;
        private readonly int scale, pitch;
        private readonly bool[] occupied;
        private bool initialized;

        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int memcmp(IntPtr left, IntPtr right, UIntPtr length);

        public PixelScaler(Layout layout)
        {
            scale = layout.Scale;
            bounds = new Rectangle(0, 0, layout.Size.Width / scale, layout.Size.Height / scale);
            pitch = checked(bounds.Width * scale);
            if (scale > 1) occupied = new bool[bounds.Width / 16 * bounds.Height];
        }

        // destination is the DIB allocated for this layout in Overlay.
        // Lock only while copying. No pointers survive a resize or a redraw.
        public unsafe bool Update(Bitmap frame, IntPtr destination)
        {
            if (destination == IntPtr.Zero || frame.Size != bounds.Size ||
                frame.PixelFormat != PixelFormat.Format32bppPArgb)
                throw new ArgumentException("The frame does not match the overlay surface.");
            frame.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb, data);
            try
            {
                // At 1x both buffers already have the same layout. Keep this
                // path a single bulk copy, including on very wide displays.
                if (scale == 1 && data.Stride == pitch * 4)
                {
                    int bytes = checked(data.Stride * bounds.Height);
                    if (initialized && memcmp(data.Scan0, destination, (UIntPtr)bytes) == 0) return false;
                    Buffer.MemoryCopy((void*)data.Scan0, (void*)destination, bytes, bytes);
                    initialized = true;
                    return true;
                }
                bool changed = false;
                int group = 0;
                for (int y = 0; y < bounds.Height; y++)
                {
                    int* input = (int*)((byte*)data.Scan0 + y * data.Stride);
                    int* row = (int*)destination + y * scale * pitch;
                    int x = 0;
                    while (x < bounds.Width)
                    {
                        int end = Math.Min(x + 16, bounds.Width);
                        // Most of the strip is transparent. Skip groups that
                        // were empty last time AND are still empty, without
                        // touching the much larger Windows surface.
                        if (scale > 1 && end - x == 16)
                        {
                            ulong* p = (ulong*)(input + x);
                            bool ink = (p[0] | p[1] | p[2] | p[3] | p[4] | p[5] | p[6] | p[7]) != 0;
                            bool skip = initialized && !ink && !occupied[group];
                            occupied[group++] = ink;
                            if (skip) { x = end; continue; }
                        }
                        if (scale == 2)
                        {
                            for (; x < end; x++)
                            {
                                int value = input[x];
                                int* block = row + x * 2;
                                if (initialized && *block == value) continue;
                                changed = true;
                                block[0] = block[1] = block[pitch] = block[pitch + 1] = value;
                            }
                            continue;
                        }
                        for (; x < end; x++)
                        {
                            int value = input[x];
                            int* block = row + x * scale;
                            if (initialized && *block == value) continue;
                            changed = true;
                            for (int dy = 0; dy < scale; dy++)
                            {
                                for (int dx = 0; dx < scale; dx++) block[dx] = value;
                                block += pitch;
                            }
                        }
                    }
                }
                initialized = true;
                return changed;
            }
            finally { frame.UnlockBits(data); }
        }
    }
}
