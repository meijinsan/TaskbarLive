using System;
using System.Drawing;
using System.Windows.Forms;

namespace Visualizer
{
    // Keep native selection, composition, clipboard shortcuts and caret
    // placement while editing. Idle fields share the HUD lettering.
    internal sealed class PixelInput : TextBox
    {
        internal PixelInput()
        {
            SetStyle(ControlStyles.UserPaint, true);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            SetStyle(ControlStyles.UserPaint, false);
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            SetStyle(ControlStyles.UserPaint, true);
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            PixelUI.Text(e.Graphics, Text, Font, ForeColor, ClientRectangle, StringAlignment.Center);
        }
    }

    internal sealed class PixelTip : ToolTip
    {
        private readonly Font type = new Font("Consolas", 10f, FontStyle.Bold);

        internal PixelTip()
        {
            OwnerDraw = true;
            ShowAlways = true;
            Popup += delegate(object sender, PopupEventArgs e) {
                if (e.AssociatedControl == null) return;
                var target = e.AssociatedControl;
                float dpi = target.DeviceDpi;
                int w = PixelUI.Measure(GetToolTip(target), type, dpi) + (int)(30 * dpi / 96);
                e.ToolTipSize = new Size(Math.Min(w, Screen.FromControl(target).WorkingArea.Width - 16),
                    (int)Math.Round(30 * dpi / 96));
            };
            Draw += delegate(object sender, DrawToolTipEventArgs e) {
                Color dark = Color.FromArgb(16, 18, 43), accent = Color.FromArgb(88, 241, 250);
                e.Graphics.Clear(dark);
                PixelUI.Panel(e.Graphics, e.Bounds, dark, Color.FromArgb(95,105,163));
                PixelUI.Fill(e.Graphics, accent, 0, 0, 4, e.Bounds.Height);
                var r = e.Bounds;
                r.Inflate(-10, 0);
                PixelUI.Text(e.Graphics, e.ToolTipText, type, Color.White, r, StringAlignment.Center);
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) type.Dispose();
            base.Dispose(disposing);
        }
    }
}
