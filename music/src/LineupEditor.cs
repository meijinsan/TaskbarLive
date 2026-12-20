using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Visualizer
{
    // All pages edit a single detached roster. Slot changes only touch Order.
    internal sealed partial class LineupEditor : PixelWindow
    {
        private const int WidthPx = 1024, HeightPx = 608;
        public readonly Roster Draft;
        private readonly Progress profile;
        private readonly Stage stage = new Stage();
        private readonly Lineup band = new Lineup();
        private readonly Performance lead = new Performance();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer { Interval = 50 };
        private readonly ToolTip hints = new PixelTip { InitialDelay = 450, ReshowDelay = 150 };
        private readonly Random random = new Random();
        private readonly int[] members = new int[Roster.Capacity];
        private readonly StudioButton[] spots = new StudioButton[Roster.Capacity],
            left = new StudioButton[Roster.Capacity], right = new StudioButton[Roster.Capacity];
        private readonly List<Control> overview = new List<Control>(), details = new List<Control>();
        private readonly Dictionary<Control, Rectangle> bounds = new Dictionary<Control, Rectangle>();
        private readonly List<Action> updateFields = new List<Action>();
        private StudioButton add, remove, back, previous, next, save, portrait, synch;
        private TextBox name;
        private int slot = -1;
        private int Id { get { return members[slot]; } }
        private Idol Star { get { return colorPreview ?? DisplayGroup.Idols[Id]; } }
        private bool Editing { get { return slot >= 0; } }
        private float scale = 1;
        private Bitmap scene;

        public LineupEditor(Roster initial, Progress progress)
        {
            profile = progress;
            Draft = initial.Copy();
            Draft.LimitTo(progress);
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            Text = Program.Title + "  ·  Lineup";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            ClientSize = new Size(WidthPx, HeightPx + TitlePixels);
            BackColor = Night;
            ForeColor = Paper;
            Font = body;
            lead.Skill = profile.Level(Stat.Performance);
            lead.Mode = Draft.Roles[0];
            lead.Rehearse(0);
            lead.Rehearse(lead.ArrivalLength);
            BuildOverview();
            BuildDetails();
            var cancel = ButtonAt(null, "cancel", "Cancel", 706, 545, 112, 42,
                delegate { DialogResult = DialogResult.Cancel; Close(); });
            save = ButtonAt(null, "saveLineup", "Save lineup", 830, 545, 174, 42,
                delegate { DialogResult = DialogResult.OK; Close(); });
            save.Primary = true;
            CancelButton = cancel;
            AddTitleStrip();
            ShowPage(-1);
            timer.Tick += delegate { if (WindowState != FormWindowState.Minimized) Animate(); };
            Shown += delegate { Animate(); timer.Start(); };
            ResumeLayout(false);
        }

        private void Animate()
        {
            double t = clock.Elapsed.TotalSeconds;
            if (inModels) { AnimateModel(t); return; }
            if (options.Visible) Audition();
            lead.Mode = DisplayGroup.Roles[0];
            // Give the editor its own short instrumental breaks so the
            // saxophonist can lift the reed between headset vocals.
            double beats = t * 2;
            lead.Update(lead.ArrivalLength + t, new AudioFrame { Active = true, Beats = beats, Bpm = 120,
                BeatConfidence = 1, Pulse = Math.Exp(-5 * (beats % 1)),
                Energy = 0.49 + 0.32 * Math.Sin(beats * Math.PI / 40),
                Vocals = beats % 16 < 12 ? 0.9 : 0, Mid = 0.45 }, MediaFrame.Empty);
            band.Bind(lead, DisplayGroup);
            if (Editing) portrait.Invalidate();
            else for (int i = 0; i < Draft.Count; i++) spots[i].Invalidate();
        }

        private void BuildOverview()
        {
            remove = ButtonAt(overview, "removeMember", "−", 769, 15, 36, 36, () => ResizeGroup(-1));
            add = ButtonAt(overview, "addMember", "+", 968, 15, 36, 36, () => ResizeGroup(1));
            remove.AccessibleName = "One fewer performer";
            add.AccessibleName = "Add a performer";
            for (int i = 0; i < Roster.Capacity; i++)
            {
                int pos = i;
                spots[i] = ButtonAt(overview, "member" + i, "", 0, 0, 1, 1, () => ShowPage(pos));
                spots[i].Art = (g, b, hot) => PaintPerformer(g, b, pos, hot, false);
                left[i] = ButtonAt(overview, "left" + i, "‹", 0, 0, 1, 1, () => MoveSlot(pos, -1));
                right[i] = ButtonAt(overview, "right" + i, "›", 0, 0, 1, 1, () => MoveSlot(pos, 1));
            }
            string[] forms = { "Line", "Chevron", "Staggered" };
            for (int i = 0; i < forms.Length; i++)
            {
                int f = i;
                var choice = ButtonAt(overview, "formation" + i, forms[i], 192 + i * 228, 466, 216, 48,
                    delegate { Draft.Formation = f; Arrange(); });
                choice.Formation = f;
                choice.Selected = () => Draft.Formation == f;
            }
        }

        private void ResizeGroup(int delta)
        {
            int count = Draft.Count + delta;
            if (count < 1 || count > profile.MaxMembers) return;
            Draft.Count = count;
            Arrange();
        }

        private void MoveSlot(int from, int delta)
        {
            int to = from + delta;
            if (to < 0 || to >= Draft.Count) return;
            int a = Array.IndexOf(Draft.Order, members[from]);
            int b = Array.IndexOf(Draft.Order, members[to]);
            Draft.Order[a] = members[to];
            Draft.Order[b] = members[from];
            Arrange();
            spots[to].Focus();
        }

        private void Arrange()
        {
            int n = 0;
            foreach (int id in Draft.Order) if (id < Draft.Count) members[n++] = id;
            add.Enabled = n < profile.MaxMembers;
            remove.Enabled = n > 1;
            int gap = Math.Min(320, 960 / n);
            for (int i = 0; i < Roster.Capacity; i++)
            {
                spots[i].Visible = i < n;
                left[i].Visible = i > 0 && i < n;
                right[i].Visible = i < n - 1;
                if (i >= n) continue;
                string who = Draft.Idols[members[i]].Name;
                int center = WidthPx / 2 + (2 * i + 1 - n) * gap / 2;
                int row = Stage.FormationRow(Draft.Formation, n, i);
                int baseY = 395 - row * 29 - (Draft.Formation == 0 || n == 1 ? 24 : 0);
                int width = gap - 2;
                int top = Math.Max(80, baseY - (n <= 3 ? 321 : 280));
                Place(spots[i], center - width / 2, top, width, baseY + 16 - top);
                Place(left[i], center - 69, baseY + 18, 30, 25);
                Place(right[i], center + 39, baseY + 18, 30, 25);
                spots[i].AccessibleName = "Edit " + who + ", " + RoleName(Draft.Roles[members[i]]);
                left[i].AccessibleName = "Move " + who + " left";
                right[i].AccessibleName = "Move " + who + " right";
                hints.SetToolTip(left[i], left[i].AccessibleName);
                hints.SetToolTip(right[i], right[i].AccessibleName);
            }
            Animate();
            RepaintScene();
        }

        private void ShowPage(int position)
        {
            SuspendLayout();
            slot = position;
            foreach (Control c in overview) c.Visible = !Editing;
            foreach (Control c in details) c.Visible = Editing && !inOutfits && !inBook && !inModels;
            foreach (Control c in outfitControls) c.Visible = inOutfits;
            foreach (Control c in bookControls) c.Visible = inBook;
            foreach (Control c in modelControls) c.Visible = inModels;
            save.Visible = Controls["cancel"].Visible = !inBook && !inModels;
            if (inBook) RefreshBook();
            stage.Costume = profile.CostumeStyle;
            if (!Editing) Arrange();
            else
            {
                name.Text = Star.Name;
                previous.Visible = next.Visible = !inModels && Draft.Count > 1;
                RefreshMember();
            }
            ResumeLayout(true);
        }

        private void ReturnToGroup()
        {
            int current = slot;
            ShowPage(-1);
            spots[current].Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            if (Editing && !options.Visible && keys == Keys.Escape)
            {
                if (inModels) { CloseModels(); return true; }
                if (Picking) { ClosePicker(false); return true; }
                if (inBook) { ShowBook(false); return true; }
                if (inOutfits) { ShowOutfits(false); return true; }
                if (!back.Enabled) name.Text = Star.Name;
                ReturnToGroup();
                return true;
            }
            if (!Editing && ActiveControl is StudioButton && (keys == Keys.Left || keys == Keys.Right))
            {
                int pos = Array.IndexOf(spots, ActiveControl);
                if (pos >= 0)
                {
                    spots[(pos + (keys == Keys.Left ? -1 : 1) + Draft.Count) % Draft.Count].Focus();
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keys);
        }

        private void Place(Control c, int x, int y, int w, int h)
        {
            var rect = new Rectangle(x, y, w, h);
            bounds[c] = rect;
            c.Bounds = Scaled(rect);
        }

        private int TitleHeight { get { return (int)Math.Round(TitlePixels * scale); } }

        private Rectangle Scaled(Rectangle r)
        {
            return Rectangle.FromLTRB((int)Math.Round(r.Left * scale), TitleHeight + (int)Math.Round(r.Top * scale),
                (int)Math.Round(r.Right * scale), TitleHeight + (int)Math.Round(r.Bottom * scale));
        }

        protected override void OnLoad(EventArgs e)
        {
            using (var g = CreateGraphics()) Fit(Screen.FromControl(this).WorkingArea, g.DpiX);
            CenterToScreen();
            base.OnLoad(e);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            Fit(Screen.FromRectangle(e.SuggestedRectangle).WorkingArea, e.DeviceDpiNew);
        }

        private void Fit(Rectangle area, float dpi)
        {
            float fit = Math.Min((area.Width - 24f - (Width - ClientSize.Width)) / WidthPx,
                (area.Height - 18f - (Height - ClientSize.Height)) / (HeightPx + TitlePixels));
            scale = Math.Max(0.5f, Math.Min(fit, dpi / 96f));
            SuspendLayout();
            var content = Scaled(new Rectangle(0, 0, WidthPx, HeightPx));
            ClientSize = new Size(content.Width, content.Bottom);
            ResizeTitleStrip(TitleHeight);
            foreach (var item in bounds) item.Key.Bounds = Scaled(item.Value);
            var old = name.Font;
            name.Font = new Font("Consolas", 18 * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            foreach (var channel in channels) channel.Font = name.Font;
            if (old != body) old.Dispose();
            ResumeLayout(false);
            RepaintScene();
        }

        private StudioButton ButtonAt(List<Control> page, string key, string text, int x, int y, int w, int h, Action action)
        {
            var button = new StudioButton(this) { Text = text, Name = key, AccessibleName = text,
                TabIndex = Controls.Count, Cursor = Cursors.Hand, UseMnemonic = false };
            Place(button, x, y, w, h);
            button.Click += delegate { action(); };
            if (page != null) page.Add(button);
            Controls.Add(button);
            return button;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                hints.Dispose();
                options.Dispose();
                partList.Dispose();
                stage.Dispose();
                if (scene != null) scene.Dispose();
                if (name.Font != body) name.Font.Dispose();
                body.Dispose(); strong.Dispose(); small.Dispose(); display.Dispose(); micro.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
