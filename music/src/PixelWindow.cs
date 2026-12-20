using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace Visualizer
{
    // Fixed-size studio windows keep the WinForms keyboard and focus model.
    // The title strip uses the same palette and pixel grid as the concert.
    internal class PixelWindow : Form
    {
        protected const int TitlePixels = 32;
        private TitleStrip strip;

        protected void AddTitleStrip()
        {
            strip = new TitleStrip(this);
            strip.SetBounds(0, 0, ClientSize.Width, TitlePixels);
            strip.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(strip);
            strip.BringToFront();
        }

        protected void ResizeTitleStrip(int height)
        {
            if (strip != null) strip.SetBounds(0, 0, ClientSize.Width, height);
        }

        private static readonly Color Bright = Color.FromArgb(88,241,250);
        private static readonly Color Coral = Color.FromArgb(255,87,155);
        private static readonly Color WhiteInk = Color.FromArgb(246,246,255);
        private static readonly Color Dark = Color.FromArgb(9,10,28);

        private sealed class TitleStrip : Control
        {
            [DllImport("user32.dll")] private static extern bool ReleaseCapture();
            [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

            private readonly Form owner;
            private readonly CaptionAction exit, minimize;
            private static readonly string[] Phones = {
                "   xxxx   ", "  x    x  ", " x      x ", "x        x",
                "x p    p x", "xpp    ppx", "xpp    ppx", " pp    pp ", "  p    p  "
            };
            public TitleStrip(Form host)
            {
                owner = host;
                Name = "titleStrip";
                AccessibleRole = AccessibleRole.TitleBar;
                AccessibleName = host.Text;
                DoubleBuffered = true;
                ResizeRedraw = true;
                TabStop = false;
                BackColor = Color.FromArgb(22,23,50);
                minimize = new CaptionAction(false);
                exit = new CaptionAction(true);
                minimize.Click += delegate { host.WindowState = FormWindowState.Minimized; };
                exit.Click += delegate { host.Close(); };
                Controls.Add(minimize);
                Controls.Add(exit);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                if (exit == null) return;
                int w = Height * 5 / 4;
                exit.SetBounds(Width - w, 0, w, Height-2);
                minimize.SetBounds(Width - 2 * w, 0, w, Height-2);
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left || !owner.TopLevel) return;
                var screen = PointToScreen(e.Location);
                ReleaseCapture();
                // Delegate dragging and monitor changes to Windows (WM_NCLBUTTONDOWN, HTCAPTION).
                SendMessage(owner.Handle, 0x00a1, new IntPtr(2),
                    new IntPtr((screen.Y << 16) | (screen.X & 0xffff)));
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                int u = Math.Max(1, (int)Math.Round(Height / 16.0)), cx = 7 * u, y = (Height - 9 * u) / 2 - 1;
                for (int i=0; i<Phones.Length; i++)
                for (int j=0; j<Phones[i].Length; j++)
                    if (Phones[i][j] != ' ') PixelUI.Fill(g, Phones[i][j]=='p' ? Coral : Bright, cx+j*u, y+i*u,u,u);
                int x = cx + 15*u;
                using (var type = new Font("Consolas", Math.Max(9f, Height * .41f), FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    int w = Math.Min(minimize.Left - x - 4, PixelUI.Measure(owner.Text, type)+4);
                    PixelUI.Text(g, owner.Text, type, WhiteInk, new Rectangle(x,0,w,Height-2));
                    x += w + 8*u;
                }
                Color tint = Color.FromArgb(51,55,99);
                int end = minimize.Left - 8*u;
                for (int i = 0; i < 3; i++)
                    PixelUI.Fill(g, tint, x, Height/2+(i-1)*2*u-1, end-x-i*2*u, u);
                for (int i=0;i<3;i++) PixelUI.Fill(g, i==0 ? Coral : Bright, end+i*2*u, Height/2-3*u, u, 6*u);
                PixelUI.Fill(g, Color.FromArgb(75,80,133),0,Height-2,Width,2);
            }
        }

        private sealed class CaptionAction : Button
        {
            private readonly bool close;
            private bool hot;
            internal CaptionAction(bool ending)
            {
                close = ending;
                Name = ending ? "closeWindow" : "minimizeWindow";
                AccessibleName = ending ? "Close" : "Minimize";
                Cursor = Cursors.Hand;
                TabStop = false;
                FlatStyle = FlatStyle.Flat;
            }
            protected override void OnMouseEnter(EventArgs e) { hot=true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { hot=false; Invalidate(); base.OnMouseLeave(e); }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g=e.Graphics;
                g.Clear(hot ? (close ? Coral : Bright) : Parent.BackColor);
                int u=Math.Max(1,(int)Math.Round(Height/15.0)), x=(Width-7*u)/2, y=(Height-7*u)/2;
                var ink=hot ? Dark : WhiteInk;
                if (!close) PixelUI.Fill(g,ink,x,y+5*u,7*u,2*u);
                else for(int i=0;i<7;i++)
                {
                    PixelUI.Fill(g,ink,x+i*u,y+i*u,u,u);
                    PixelUI.Fill(g,ink,x+(6-i)*u,y+i*u,u,u);
                }
            }
        }
    }
}
