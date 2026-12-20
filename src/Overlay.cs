using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Visualizer
{
    // A top-level layered popup has per-pixel alpha. WS_EX_TRANSPARENT lets clicks
    // through even at opaque pixels, and NOACTIVATE prevents foreground changes.
    internal sealed class Overlay : NativeWindow, IDisposable
    {
        internal const int Styles = 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x08;
        private static readonly IntPtr Topmost = new IntPtr(-1);
        private readonly Layout layout;
        private IntPtr dc, dib, previous, pixels;
        private readonly PixelScaler scaler;

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public int HeaderSize, Width, Height;
            public short Planes, BitCount;
            public int Compression, ImageSize, XResolution, YResolution, Used, Important;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend
        {
            public byte Operation, Flags, Alpha, AlphaFormat;
        }

        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateCompatibleDC(IntPtr source);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info,
            uint colors, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll", SetLastError = true)]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr item);
        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dest, ref Point destPoint,
            ref Size size, IntPtr source, ref Point srcPoint, uint key, ref Blend blend, uint flags);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

        public Overlay(Layout plan, string caption)
        {
            layout = plan;
            try
            {
                Size size = layout.Size;
                CreateHandle(new CreateParams {
                    Caption = caption, Style = unchecked((int)0x80000000), ExStyle = Styles,
                    X = layout.Location.X, Y = layout.Location.Y, Width = size.Width, Height = size.Height
                });
                dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) throw new Win32Exception();
                var info = new BitmapInfo {
                    HeaderSize = Marshal.SizeOf(typeof(BitmapInfo)), Width = size.Width,
                    Height = -size.Height, Planes = 1, BitCount = 32
                };
                dib = CreateDIBSection(dc, ref info, 0, out pixels, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || pixels == IntPtr.Zero) throw new Win32Exception();
                previous = SelectObject(dc, dib);
                if (previous == IntPtr.Zero) throw new Win32Exception();
                scaler = new PixelScaler(layout);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Present(Bitmap frame)
        {
            bool visible = IsWindowVisible(Handle);
            if (!scaler.Update(frame, pixels) && visible) return;
            Size size = layout.Size;
            Point location = layout.Location;
            Point origin = Point.Empty;
            Blend blend = new Blend { Alpha = 255, AlphaFormat = 1 };
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref location, ref size, dc,
                ref origin, 0, ref blend, 2)) throw new Win32Exception();
            if (!visible)
            {
                const uint showWithoutActivation = 0x0040 | 0x0010;
                if (!SetWindowPos(Handle, Topmost, location.X, location.Y, size.Width,
                    size.Height, showWithoutActivation)) throw new Win32Exception();
            }
        }

        public void Hide()
        {
            if (IsWindowVisible(Handle)) ShowWindow(Handle, 0);
        }

        // Windows can leave WS_EX_TOPMOST set while an ordinary window is
        // above us. Check the actual order, even when the frame hasn't changed.
        // Run on the display poll, never on the animation timer's fast path.
        internal void EnsureTopmost()
        {
            if (!IsWindowVisible(Handle) || Desktop.IsIconic(Handle)) return;
            const int exStyle = -20, topmost = 0x08;
            if ((GetWindowLong(Handle, exStyle) & topmost) != 0 && !Covered()) return;
            // NOSIZE | NOMOVE | NOACTIVATE | NOOWNERZORDER. No SHOWWINDOW:
            // only Present may bring a deliberately hidden overlay back.
            const uint reorderOnly = 0x0001 | 0x0002 | 0x0010 | 0x0200;
            SetWindowPos(Handle, Topmost, 0, 0, 0, 0, reorderOnly);
            if (Covered())
            {
                // A stale topmost flag can make the first request a no-op.
                SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, reorderOnly);
                SetWindowPos(Handle, Topmost, 0, 0, 0, 0, reorderOnly);
            }
        }

        private bool Covered()
        {
            const uint previousWindow = 3;
            const int exStyle = -20, cloaked = 14;
            // Ignore click-through artwork, tool windows and nonactivating
            // popups, including the other visualizer and Live's sign targets.
            const int skip = 0x20 | 0x80 | 0x08000000;
            var bounds = new Rectangle(layout.Location, layout.Size);
            IntPtr above = Handle;
            // Bound the walk in case windows are reordered during the scan.
            for (int i = 0; i < 256; i++)
            {
                above = GetWindow(above, previousWindow);
                if (above == IntPtr.Zero || above == Handle) break;
                Desktop.Rect rect;
                if (!IsWindowVisible(above) || Desktop.IsIconic(above) ||
                    !Desktop.GetWindowRect(above, out rect) || !rect.Bounds.IntersectsWith(bounds) ||
                    (GetWindowLong(above, exStyle) & skip) != 0 || !Desktop.IsApplication(above)) continue;
                int hidden;
                if (DwmGetWindowAttribute(above, cloaked, out hidden, sizeof(int)) != 0 || hidden == 0)
                    return true;
            }
            return false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; } // HTTRANSPARENT
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; } // MA_NOACTIVATE
            if (m.Msg == 0x112 && (m.WParam.ToInt64() & 0xfff0) == 0xf020) return;
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (previous != IntPtr.Zero) { SelectObject(dc, previous); previous = IntPtr.Zero; }
            if (dib != IntPtr.Zero) { DeleteObject(dib); dib = pixels = IntPtr.Zero; }
            if (dc != IntPtr.Zero) { DeleteDC(dc); dc = IntPtr.Zero; }
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    internal static class Desktop
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            public int Left, Top, Right, Bottom;
            public Rectangle Bounds { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        internal static extern bool GetWindowRect(IntPtr hwnd, out Rect bounds);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int capacity);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")]
        internal static extern bool IsIconic(IntPtr hwnd);

        internal static Screen Find(string display)
        {
            if (!String.IsNullOrEmpty(display))
                foreach (Screen screen in Screen.AllScreens)
                    if (screen.DeviceName == display) return screen;
            return Screen.PrimaryScreen;
        }

        public static Rectangle Area(Screen screen)
        {
            Rectangle area = screen.WorkingArea;
            Rectangle bounds = screen.Bounds;
            // The visible edge of an auto-hidden taskbar can differ from WorkingArea.
            IntPtr bar = IntPtr.Zero;
            string shellClass = screen.Primary ? "Shell_TrayWnd" : "Shell_SecondaryTrayWnd";
            while ((bar = FindWindowEx(IntPtr.Zero, bar, shellClass, null)) != IntPtr.Zero)
            {
                Rect rect;
                if (!IsWindowVisible(bar) || !GetWindowRect(bar, out rect)) continue;
                Rectangle strip = rect.Bounds;
                if (strip.Width < bounds.Width / 2 || strip.Height > bounds.Height / 3 ||
                    strip.Bottom < bounds.Bottom || strip.Top >= bounds.Bottom ||
                    strip.Left >= bounds.Right || strip.Right <= bounds.Left) continue;
                if (strip.Left + strip.Width / 2 < bounds.Left ||
                    strip.Left + strip.Width / 2 >= bounds.Right) continue;
                area.Height = Math.Min(area.Bottom, strip.Top) - area.Top;
                break;
            }
            return area;
        }

        public static bool FullScreen(Screen screen)
        {
            IntPtr hwnd = GetForegroundWindow();
            Rect rect;
            if (hwnd == IntPtr.Zero || IsIconic(hwnd) || !GetWindowRect(hwnd, out rect) ||
                !rect.Bounds.Contains(screen.Bounds)) return false;
            return IsApplication(hwnd);
        }

        internal static bool IsApplication(IntPtr hwnd)
        {
            StringBuilder name = new StringBuilder(128);
            GetClassName(hwnd, name, name.Capacity);
            switch (name.ToString())
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd":
                case "Shell_SecondaryTrayWnd": case "MultitaskingViewFrame":
                case "#32768": case "tooltips_class32": return false;
            }
            return true;
        }
    }
}
