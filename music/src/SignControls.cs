using System;
using System.Drawing;
using System.Windows.Forms;

namespace Visualizer
{
    // The art belongs to the concert. This input window covers only the
    // three controls, leaving the spaces between them and the rest of the
    // layered overlay click-through. Zero alpha would also pass clicks through.
    internal sealed class SignControls : Form
    {
        public readonly RequestState Signs;
        private readonly ToolTip tip = new PixelTip { InitialDelay = 320, ReshowDelay = 120 };
        private Layout layout;
        private string hint;
        private int targetMask;

        public SignControls(Action<Transport, MediaFrame> send)
        {
            Signs = new RequestState(send);
            Text = Program.Title + " · Playback controls";
            AccessibleName = "Audience playback signs";
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            TopMost = true;
            BackColor = Color.Black;
            Opacity = 1.0 / 255;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x21) { message.Result = new IntPtr(3); return; } // MA_NOACTIVATE
            base.WndProc(ref message);
        }

        private static string Hint(int index, MediaFrame frame, string feedback)
        {
            if (index < 0) return "";
            if (!String.IsNullOrEmpty(feedback)) return feedback;
            if (!frame.Available) return "No player connected";
            if (!frame.Can((Transport)index)) return "Unavailable in this player";
            return index == 0 ? "Previous track" : index == 2 ? "Next track" : frame.Playing ? "Pause" : "Play";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }

        internal static Point Logical(Layout plan, Point screen)
        {
            return new Point((int)Math.Floor((screen.X - plan.Location.X) * (double)Stage.W / plan.Size.Width),
                (int)Math.Floor((screen.Y - plan.Location.Y) * (double)Stage.H / plan.Size.Height));
        }

        internal static Rectangle Project(Layout plan, Rectangle board)
        {
            // Round both edges up to be the exact inverse of Logical at
            // fractional scales, including Compact and narrow work areas.
            int w = plan.Size.Width, h = plan.Size.Height;
            return Rectangle.FromLTRB(plan.Location.X + (board.Left * w + Stage.W - 1) / Stage.W,
                plan.Location.Y + (board.Top * h + Stage.H - 1) / Stage.H,
                plan.Location.X + (board.Right * w + Stage.W - 1) / Stage.W,
                plan.Location.Y + (board.Bottom * h + Stage.H - 1) / Stage.H);
        }

        private void RaiseTargets()
        {
            Rectangle first = Project(layout, Signs.Target(0));
            Bounds = Rectangle.Union(first, Project(layout, Signs.Target(2)));
            var region = new Region();
            region.MakeEmpty();
            targetMask = Signs.TargetMask;
            for (int i = 0; i < 3; i++)
            for (int band = 0; band < Signs.TargetBands; band++)
            {
                if ((targetMask & (1 << i)) == 0) continue;
                var cell = Project(layout, Signs.TargetBand(i, band));
                cell.Offset(-Left, -Top);
                region.Union(cell);
            }
            Region = region;
            Show();
        }

        private void HideTargets()
        {
            if (!Visible) return;
            Capture = false;
            Signs.CancelPress();
            hint = null;
            tip.Hide(this);
            Hide();
        }

        public void Dismiss()
        {
            HideTargets();
            Signs.Dismiss();
        }

        public void Track(Layout plan, Point pointer, long now, Act act, int fans, MediaFrame player, string feedback,
            ControlStyle style = ControlStyle.Signs)
        {
            if (layout != plan || style != Signs.Style)
            {
                Dismiss();
                layout = plan;
                AccessibleName = style == ControlStyle.Mixer ? "Studio soundboard controls" :
                    style == ControlStyle.Bubbles ? "Jazz table playback bubbles" : "Audience playback signs";
            }
            Signs.Update(now, fans, act, Logical(plan, pointer), player, MouseButtons != MouseButtons.None,
                plan.Alignment, style);
            if (!Signs.Interactive) { HideTargets(); return; }
            if (!Visible || targetMask != Signs.TargetMask) RaiseTargets();
            Cursor = Signs.Hot >= 0 && player.Can((Transport)Signs.Hot) ? Cursors.Hand : Cursors.Default;
            string text = Hint(Signs.Hot, player, feedback);
            if (hint == text) return;
            hint = text;
            tip.SetToolTip(this, hint);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Signs.Press(Logical(layout, PointToScreen(e.Location))))
                Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Signs.Release(Logical(layout, PointToScreen(e.Location)));
            Capture = false;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) Signs.CancelPress();
            base.OnMouseCaptureChanged(e);
        }
    }
}
