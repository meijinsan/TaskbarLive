using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Visualizer
{
    // Keep native menu navigation, scrolling, hover previews and accessible
    // labels. The shell menu and the two Lineup selectors use the same art.
    internal sealed class PixelMenu : ContextMenuStrip
    {
        internal enum Mark { None, Title, Star, Lineup, Play, Toggle, Heart, Eye,
            Screen, Scale, Position, Power, Check, Locked, Status }

        private static Color Ink(int rgb) { return Color.FromArgb(rgb >> 16, rgb >> 8 & 255, rgb & 255); }
        private static readonly Color Night = Ink(0x090a1c), Panel = Ink(0x1b1e3b), Wire = Ink(0x414772),
            Paper = Ink(0xf6f6ff), Muted = Ink(0xacb3d8), Cyan = Ink(0x58f1fa), Iris = Ink(0xb699ff),
            Pink = Ink(0xff579b), Gold = Ink(0xffcf6c), HotFill = Ink(0x173951);

        internal PixelMenu()
        {
            var face = new Font("Consolas", 10.5f, FontStyle.Bold);
            Font = face;
            Disposed += delegate { face.Dispose(); };
            Renderer = new Painter();
            ShowImageMargin = false;
            ShowCheckMargin = true;
            BackColor = Night;
            ForeColor = Paper;
        }

        protected override void OnOpening(CancelEventArgs e)
        {
            // Opening handlers repopulate the rows for the current member
            // or track. Measure those new labels before Windows places us.
            base.OnOpening(e);
            if (!e.Cancel) Prepare(this, SourceControl == null ? 0 : SourceControl.Width);
        }

        private void Prepare(ToolStripDropDownMenu list, int minWidth)
        {
            list.SuspendLayout();
            if (list != this)
            {
                list.Renderer = Renderer;
                list.Font = Font;
                list.ShowImageMargin = false;
                list.ShowCheckMargin = true;
                list.BackColor = Night;
                list.ForeColor = Paper;
            }
            int dpi = DeviceDpi;
            int width = Math.Max(minWidth, 128 * dpi / 96);
            int gutter = 54 * dpi / 96;
            int padding = (list.Items.Count > 24 ? 2 : 4) * dpi / 96;
            foreach (ToolStripItem item in list.Items)
            {
                var choice = item as ToolStripMenuItem;
                if (choice == null) continue;
                item.Padding = new Padding(5, padding, 5, padding);
                width = Math.Max(width, PixelUI.Measure(item.Text, Font, dpi) + gutter);
                if (choice.HasDropDownItems)
                    Prepare((ToolStripDropDownMenu)choice.DropDown, 0);
            }
            list.MinimumSize = new Size(width, 0);
            list.ResumeLayout();
        }

        private sealed class Painter : ToolStripRenderer
        {
            // Seven-pixel masks. Reserve the same column for action icons,
            // current choices and locked parts so the labels stay aligned.
            private static readonly int[][] Icons = {
                null,
                new[] { 28, 34, 65, 65, 99, 99, 34 },      // headphones
                new[] { 8, 8, 127, 62, 28, 54, 34 },
                new[] { 8, 8, 34, 62, 107, 107, 28 },    // lineup
                new[] { 0, 127, 119, 115, 119, 127, 0 },
                new[] { 62, 65, 65, 65, 65, 65, 62 },
                new[] { 0, 54, 127, 127, 62, 28, 8 },
                new[] { 0, 28, 34, 73, 34, 28, 0 },
                new[] { 127, 65, 65, 65, 127, 8, 62 },
                new[] { 119, 119, 119, 0, 115, 115, 112 },
                new[] { 8, 28, 42, 127, 42, 28, 8 },
                new[] { 8, 42, 73, 73, 65, 34, 28 },
                new[] { 0, 1, 3, 70, 108, 56, 16 },
                new[] { 28, 34, 34, 127, 119, 119, 62 },
                new[] { 0, 0, 8, 28, 8, 0, 0 }
            };

            private static int Unit(Graphics g) { return Math.Max(1, (int)Math.Round(g.DpiX / 48f)); }

            private static void Icon(Graphics g, Mark mark, int x, int y, int d, Color tint)
            {
                int[] rows = Icons[(int)mark];
                if (rows == null) return;
                using (var brush = new SolidBrush(tint))
                    for (int j = 0; j < 7; j++)
                    for (int i = 0; i < 7; i++)
                        if ((rows[j] & (64 >> i)) != 0)
                            g.FillRectangle(brush, x + i * d, y + j * d, d, d);
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                var box = e.ToolStrip.ClientRectangle;
                PixelUI.Fill(e.Graphics, Night, 0, 0, box.Width, box.Height);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                var g = e.Graphics;
                var box = e.ToolStrip.ClientRectangle;
                int d = Unit(g);
                using (var pen = new Pen(Wire)) g.DrawRectangle(pen, 0, 0, box.Width - 1, box.Height - 1);
                PixelUI.Fill(g, Cyan, 0, 0, box.Width / 3, d);
                for (int i = 0; i < 3; i++)
                    PixelUI.Fill(g, Pink, box.Width - (4 + 4 * i) * d, box.Height - d, 2 * d, d);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int d = Unit(e.Graphics), y = e.Item.Height / 2;
                PixelUI.Fill(e.Graphics, Wire, 3 * d, y, e.Item.Width - 6 * d, 1);
                PixelUI.Fill(e.Graphics, Iris, 3 * d, y, 6 * d, 1);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                var item = e.Item;
                int d = Unit(e.Graphics);
                var r = new Rectangle(d, 0, item.Width - 2 * d, item.Height);
                if (item.Enabled && (item.Selected || item.Pressed))
                    PixelUI.Panel(e.Graphics, r, HotFill, Cyan, d * 2);
                else if (item.Tag is Mark && (Mark)item.Tag == Mark.Title)
                    PixelUI.Fill(e.Graphics, Panel, r.Left, 0, r.Width, r.Height);
                else
                    PixelUI.Fill(e.Graphics, Panel, r.Left, 0, 12 * d, r.Height);
            }

            // Checks are drawn with the glyphs so unlocked, checked and
            // disabled labels share a common baseline, including submenus.
            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }
            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                var item = e.Item as ToolStripMenuItem;
                if (item == null) { base.OnRenderItemText(e); return; }
                Mark mark = item.Tag is Mark ? (Mark)item.Tag : Mark.None;
                if (item.Checked) mark = Mark.Check;
                else if (!item.Enabled && mark == Mark.None)
                    mark = item.Owner is PixelMenu && item.Tag is Mark ? Mark.Status : Mark.Locked;
                bool hot = item.Enabled && (item.Selected || item.Pressed);
                Color color = mark == Mark.Title || hot || item.Checked ? Cyan :
                    !item.Enabled ? Muted : mark == Mark.Power ? Pink : Paper;
                Color symbol = mark == Mark.Title || mark == Mark.Heart || mark == Mark.Power ? Pink :
                    mark == Mark.Star ? Gold : mark == Mark.Toggle || mark == Mark.Status ? Wire :
                    mark == Mark.Locked ? Muted : mark == Mark.Check || hot ? Cyan : Iris;
                var g = e.Graphics;
                int d = Unit(g);
                Icon(g, mark, 4 * d, (item.Height - 7 * d) / 2, d, item.Enabled || mark == Mark.Title ? symbol : Muted);
                var box = new Rectangle(16 * d, 0, item.Width - (item.HasDropDownItems ? 27 : 21) * d, item.Height);
                PixelUI.Text(g, e.Text.Replace("&&", "&"), e.TextFont, color, box);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                int d = Unit(e.Graphics);
                var r = e.ArrowRectangle;
                int sign = e.Direction == ArrowDirection.Left ? -1 : 1;
                int x = r.Left + r.Width / 2 - d * sign, y = r.Top + (r.Height - d) / 2;
                Color ink = !e.Item.Enabled ? Muted : e.Item.Selected ? Cyan : Iris;
                for (int i = -2; i <= 2; i++)
                    PixelUI.Fill(e.Graphics, ink, x + sign * (2 - Math.Abs(i)) * d, y + i * d, d, d);
            }
        }
    }
}
