using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Visualizer
{
    // Purchases and equipment are independent. Browsing a locked item only
    // affects the isolated preview, never the live stage or the FP balance.
    internal sealed partial class Backstage : PixelWindow
    {
        private static readonly Color Night = Color.FromArgb(9, 10, 28);
        private static readonly Color PanelColor = Color.FromArgb(27, 30, 59);
        private static readonly Color Edge = Color.FromArgb(72, 79, 126);
        private static readonly Color Muted = Color.FromArgb(177, 190, 231);
        private static readonly Color Paper = Color.FromArgb(246, 246, 255);
        private static readonly Color Iris = Color.FromArgb(182, 153, 255);
        private static readonly Color Aqua = Color.FromArgb(88, 241, 250);
        private static readonly Color Peach = Color.FromArgb(255, 206, 119);
        private static readonly Color Pink = Color.FromArgb(255, 105, 166);
        private static readonly Color[] Accents = { Aqua, Pink, Peach };
        private static readonly int InstrumentCount =
            Array.FindAll(Progress.Catalog, item => item.Kind == UpgradeKind.Instrument).Length;
        private static readonly int StageCount =
            Array.FindAll(Progress.Catalog, item => item.Kind == UpgradeKind.Stage).Length;
        private readonly Font normal = new Font("Segoe UI", 9);
        private readonly Font bold = new Font("Segoe UI", 10, FontStyle.Bold);
        private readonly Font large = new Font("Segoe UI", 15, FontStyle.Bold);
        private readonly Stage stage = new Stage();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer { Interval = 30 };
        private readonly Progress progress;
        private readonly Func<Idol> idol;
        private readonly Func<string> fanStatus;
        private readonly Func<PerformanceMode> performanceMode;
        private readonly Action<PerformanceMode> choosePart;
        private readonly Settings settings;
        private bool MixedOutfits
        {
            get { return progress.CostumeStyle != 0 && settings != null && settings.Group.HasPersonalOutfits; }
        }
        private readonly Lineup band = new Lineup();
        private readonly Action changed;
        private readonly Canvas preview, rewards;
        private readonly Button stats, stages, costumes, instruments, lineupButton;
        private readonly Button local, headline, classics, auto, vocals, train, equip, unlock;
        private readonly Button themes, specials, bandParts, moreParts, extraParts, models;
        private readonly Label message, detail, available, equippedLabel, wardrobe;
        private readonly StatCard[] skills = new StatCard[3];
        private readonly Tile[] cards = new Tile[Math.Max(StageCount, InstrumentCount)];
        private Performance dance;
        private PerformanceMode lastMode;
        private Idol pictured;
        private long lastPoints = -1, noticeUntil;
        private int lastMembers, selected, page;
        private string notice;
        private bool failed;
        private Stat stat;
        private UpgradeKind? tab;
        private bool StatsTab { get { return !tab.HasValue; } }
        private bool InstrumentTab { get { return tab == UpgradeKind.Instrument; } }
        private bool SpecialTab { get { return tab == UpgradeKind.Stage && page == 4; } }
        private Roster previewGroup;

        public Backstage(Progress profile, Func<Idol> current, Action onChange, Func<string> status = null,
            Func<PerformanceMode> mode = null, Action<PerformanceMode> selectPart = null, Action lineup = null,
            Settings settings = null, Action<PerformanceMode> openModels = null)
        {
            progress = profile;
            idol = current;
            fanStatus = status ?? (() => "Waiting for music");
            performanceMode = mode ?? (() => PerformanceMode.Auto);
            choosePart = selectPart;
            this.settings = settings;
            changed = onChange;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Program.Title + "  ·  Backstage";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = Night;
            ForeColor = Paper;
            DoubleBuffered = true;
            Font = normal;
            ClientSize = new Size(832, 550 + TitlePixels);

            preview = new Canvas { Bounds = new Rectangle(16, 14, 800, 160), BackColor = PanelColor };
            preview.Paint += DrawPreview;
            Controls.Add(preview);
            stats = MakeButton("stats", "Stats", 16, 186, 108, 36, delegate { Switch(null); });
            stages = MakeButton("stages", "Stages", 130, 186, 108, 36, delegate { Switch(UpgradeKind.Stage); });
            costumes = MakeButton("costumes", "Costumes", 244, 186, 120, 36, delegate { Switch(UpgradeKind.Costume); });
            instruments = MakeButton("instruments", "Instruments", 370, 186, 130, 36, delegate { Switch(UpgradeKind.Instrument); });
            models = MakeButton("models", "Models…", 506, 186, 148, 36, delegate {
                if (openModels != null) openModels(selected < 0 ? PerformanceMode.Vocals : PerformanceMode.Guitar + selected);
                RefreshLineup();
            });
            models.Enabled = openModels != null;
            lineupButton = MakeButton("lineup", "Lineup", 660, 186, 156, 36, delegate { if (lineup != null) lineup(); });
            lineupButton.Enabled = lineup != null;

            for (int i = 0; i < skills.Length; i++)
            {
                Stat which = (Stat)i;
                var card = new StatCard { Name = "stat" + which, Skill = which, Font = bold, Cursor = Cursors.Hand,
                    Bounds = new Rectangle(16, 235 + i * 79, 222, 71), FlatStyle = FlatStyle.Flat };
                card.Click += delegate { stat = which; Switch(null); };
                skills[i] = card;
                Controls.Add(card);
            }
            rewards = new Canvas { Name = "rewards", Bounds = new Rectangle(248, 235, 568, 229),
                BackColor = PanelColor, AccessibleRole = AccessibleRole.List };
            rewards.Paint += DrawRewards;
            Controls.Add(rewards);

            local = MakeButton("local", "Local", 16, 235, 81, 32, delegate { Page(0); });
            headline = MakeButton("headline", "Big stages", 103, 235, 97, 32, delegate { Page(1); });
            classics = MakeButton("classics", "Classics", 206, 235, 90, 32, delegate { Page(2); });
            themes = MakeButton("themes", "Themes", 302, 235, 88, 32, delegate { Page(3); });
            specials = MakeButton("specials", "Specials", 396, 235, 93, 32, delegate { Page(4); });
            bandParts = MakeButton("bandParts", "Band", 230, 235, 78, 32, delegate { Page(0); });
            moreParts = MakeButton("moreParts", "Variety", 314, 235, 83, 32, delegate { Page(1); });
            extraParts = MakeButton("extraParts", "Winds + props", 403, 235, 137, 32, delegate { Page(2); });
            vocals = MakeButton("vocals", "Vocals only", 16, 235, 119, 32, delegate { SetPart(PerformanceMode.Vocals); });
            auto = MakeButton("auto", "Auto", 141, 235, 77, 32, delegate { SetPart(PerformanceMode.Auto); });
            wardrobe = Caption(16, 235, 510, 32, normal, Muted);
            wardrobe.Text = "Group costumes    ·    Edit individual looks in Lineup";
            available = Caption(546, 235, 270, 32, normal, Muted);
            available.TextAlign = ContentAlignment.MiddleRight;
            for (int i = 0; i < cards.Length; i++)
            {
                int style = i;
                var card = new Tile { Name = "item" + i, Cursor = Cursors.Hand, Font = bold,
                    Bounds = new Rectangle(16, 278, 194, 186), FlatStyle = FlatStyle.Flat };
                card.Click += delegate { selected = style; notice = null; RefreshLook(); };
                cards[i] = card;
                Controls.Add(card);
            }

            message = Caption(16, 477, 570, 26, bold, Paper);
            detail = Caption(16, 504, 570, 26, normal, Muted);
            train = MakeButton("train", "", 596, 482, 220, 46, Train);
            equip = MakeButton("equip", "Equip", 596, 482, 220, 46, Equip);
            unlock = MakeButton("unlock", "", 596, 482, 220, 46, delegate {
                if (SpecialTab && SpecialStages.Members(selected) <= progress.MaxMembers)
                {
                    lineupButton.PerformClick();
                    return;
                }
                stat = Find(selected).Stat;
                Switch(null);
                skills[(int)stat].Focus();
            });
            equippedLabel = Caption(596, 482, 220, 46, bold, Aqua);
            equippedLabel.TextAlign = ContentAlignment.MiddleCenter;
            equippedLabel.BackColor = PanelColor;
            foreach (Control control in Controls) control.Top += TitlePixels;
            AddTitleStrip();
            Switch(null);
            timer.Tick += delegate {
                if (WindowState == FormWindowState.Minimized) return;
                if (pictured != idol() || lastMode != performanceMode()) RefreshLineup();
                if (StatsTab && notice != null && !failed && clock.ElapsedMilliseconds >= noticeUntil)
                {
                    notice = null;
                    RefreshBalance();
                }
                if (lastMembers != progress.ActiveMembers) RefreshLineup();
                else if (lastPoints != progress.FanPoints) RefreshBalance();
                preview.Invalidate();
            };
            Shown += delegate { timer.Start(); };
            ResumeLayout(true);
        }

        protected override void OnLoad(EventArgs e)
        {
            // Keep the actions reachable on a low-resolution, high-DPI monitor.
            var area = Screen.FromControl(this).WorkingArea;
            if (TopLevel && (Height > area.Height || Width > area.Width))
            {
                AutoScroll = true;
                Width = Math.Min(area.Width, Width + SystemInformation.VerticalScrollBarWidth);
                Height = Math.Min(area.Height, Height);
                CenterToScreen();
            }
            base.OnLoad(e);
        }

        private Label Caption(int x, int y, int w, int h, Font font, Color color)
        {
            var label = new PixelCaption { Bounds = new Rectangle(x, y, w, h), Font = font, UseMnemonic = false,
                ForeColor = color, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            Controls.Add(label);
            return label;
        }

        private Button MakeButton(string name, string text, int x, int y, int w, int h, Action action)
        {
            var b = new ActionButton { Name = name, Text = text, Bounds = new Rectangle(x, y, w, h),
                RowHeight = h,
                FlatStyle = FlatStyle.Flat, BackColor = PanelColor, Cursor = Cursors.Hand, Font = bold,
                UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderSize = 0;
            b.Click += delegate { action(); };
            Controls.Add(b);
            return b;
        }

        private static void Highlight(Button b, bool selected)
        {
            b.BackColor = selected ? Aqua : PanelColor;
            b.ForeColor = selected ? Night : Muted;
        }

        private int Equipped
        {
            get
            {
                if (InstrumentTab) return (int)performanceMode() - (int)PerformanceMode.Guitar;
                return tab == UpgradeKind.Stage ? progress.StageStyle : progress.CostumeStyle;
            }
        }
        private Upgrade Find(int style) { return Progress.Find(tab.Value, style); }
        private string TitleFor(int style) { return Find(style) == null ? "My outfit" : Find(style).Name; }
        private bool Available(int style)
        {
            if (tab == UpgradeKind.Stage) return progress.CanEquipStage(style);
            return (tab == UpgradeKind.Costume && style == 0) || progress.Unlocked(Find(style));
        }

        private void Switch(UpgradeKind? section)
        {
            tab = section;
            notice = null;
            Highlight(stats, StatsTab);
            Highlight(stages, tab == UpgradeKind.Stage);
            Highlight(costumes, tab == UpgradeKind.Costume);
            Highlight(instruments, InstrumentTab);
            foreach (var skill in skills) skill.Visible = StatsTab;
            rewards.Visible = train.Visible = StatsTab;
            specials.Visible = themes.Visible = local.Visible = headline.Visible = classics.Visible = tab == UpgradeKind.Stage;
            models.Visible = extraParts.Visible = moreParts.Visible = bandParts.Visible = auto.Visible = vocals.Visible = InstrumentTab;
            wardrobe.Visible = tab == UpgradeKind.Costume;
            available.Visible = !StatsTab;
            foreach (var card in cards) card.Visible = false;
            if (!StatsTab)
            {
                int equipped = Equipped;
                Page(InstrumentTab ? PartPage(equipped) : tab != UpgradeKind.Stage ? 0 :
                    equipped < 4 ? 2 : equipped < 8 ? 0 : equipped < 11 ? 1 : equipped < SpecialStages.Studio ? 3 : 4);
            }
            else RefreshLook();
        }

        // Band and Variety keep six slots each. The last page includes both lightstick parts.
        private static int PartPage(int style) { return Math.Min(2, Math.Max(0, style) / 6); }

        private int First
        {
            get
            {
                if (InstrumentTab) return page * 6;
                if (tab != UpgradeKind.Stage || page == 2) return 0;
                return page == 0 ? 4 : page == 1 ? 8 : page == 3 ? 11 : SpecialStages.Studio;
            }
        }
        private int Count
        {
            get
            {
                if (InstrumentTab) return page == 2 ? InstrumentCount - First : 6;
                return SpecialTab ? StageCount - First : page == 1 || page == 3 ? 3 : 4;
            }
        }

        private void Page(int index)
        {
            page = index;
            notice = null;
            Highlight(local, page == 0);
            Highlight(headline, page == 1);
            Highlight(classics, page == 2);
            Highlight(themes, page == 3);
            Highlight(specials, SpecialTab);
            Highlight(bandParts, page == 0);
            Highlight(moreParts, page == 1);
            Highlight(extraParts, page == 2);
            selected = Equipped >= First && Equipped < First + Count ? Equipped : First;
            if (SpecialTab && Equipped < First) selected = First + progress.ActiveMembers - 1;
            if (InstrumentTab && Equipped < 0) selected = -1;
            // Use the actual strip width so changing pages also works after DPI scaling.
            int gap = preview.Width / 100, span = preview.Width + gap;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Visible = i >= First && i < First + Count;
                if (i < First || i >= First + Count) continue;
                int offset = (i - First) * span / Count;
                cards[i].Left = preview.Left + offset;
                cards[i].Width = (i - First + 1) * span / Count - offset - gap;
            }
            Thumbnails();
            RefreshLook();
        }

        private static bool ManualOnly(int style)
        {
            var mode = PerformanceMode.Guitar + style;
            return mode >= PerformanceMode.Piano;
        }

        private string Reward(int level)
        {
            string result = Progress.Reward(stat, level);
            foreach (var item in Progress.Catalog)
            {
                if (item.Stat != stat || item.RequiredLevel != level) continue;
                if (item.Kind == UpgradeKind.Stage && (item.Style < 4 || (item.Style >= 11 && item.Style < SpecialStages.Studio)))
                    result += "  +  " + item.Name;
            }
            return result;
        }

        private void RefreshBalance()
        {
            lastPoints = progress.FanPoints;
            lastMembers = progress.ActiveMembers;
            lineupButton.Text = String.Format("Lineup    {0} / {1}", lastMembers, progress.MaxMembers);
            if (!StatsTab) return;
            int level = progress.Level(stat);
            int cost = Progress.Cost(stat, level + 1);
            bool max = level == Progress.MaxLevel(stat);
            train.Enabled = !max && lastPoints >= cost;
            train.Text = max ? "Max level" : String.Format("Buy Lv. {0}   ·   {1:N0} FP", level + 1, cost);
            train.BackColor = Accents[(int)stat];
            train.ForeColor = Night;
            message.Text = max ? "All " + stat + " rewards unlocked" :
                String.Format("{0} Lv. {1}    ·    {2}", stat, level + 1, Reward(level + 1));
            string balance = max ? "Every idol can use these rewards" :
                lastPoints < cost ? String.Format("{0:N0} more FP needed", cost - lastPoints) :
                String.Format("{0:N0} FP left after purchase", lastPoints - cost);
            Detail("1 new fan = 1 FP     ·     " + balance);
        }

        private void Detail(string fallback)
        {
            detail.Text = notice ?? fallback;
            detail.ForeColor = notice == null ? Muted : failed ? Peach : Aqua;
        }

        internal void RefreshLineup()
        {
            if (SpecialTab && lastMembers != progress.ActiveMembers)
                selected = Equipped >= First ? Equipped : First + progress.ActiveMembers - 1;
            // Follow a newly assigned lead part. Appearance-only edits keep
            // the user's current stage, costume or instrument preview open.
            if (InstrumentTab && lastMode != performanceMode())
            {
                selected = Math.Max(-1, Equipped);
                if (selected >= 0 && PartPage(selected) != page) { Page(PartPage(selected)); return; }
            }
            if (!StatsTab) Thumbnails();
            RefreshLook();
        }

        private void RefreshLook()
        {
            lastMode = performanceMode();
            pictured = idol();
            RefreshBalance();
            if (StatsTab)
            {
                equip.Enabled = equip.Visible = unlock.Visible = equippedLabel.Visible = false;
                foreach (var card in skills) card.Describe(progress.Level(card.Skill), stat == card.Skill);
                rewards.AccessibleName = stat + " rewards shared by all idols";
                string[] levels = new string[Progress.MaxLevel(stat) + 1];
                for (int i = 0; i < levels.Length; i++)
                    levels[i] = String.Format("Level {0}, {1}, {2:N0} FP", i, Reward(i), Progress.Cost(stat, i));
                rewards.AccessibleDescription = String.Join(". ", levels);
                rewards.Invalidate();
            }
            else RefreshItems();
            dance = PreviewPerformer(InstrumentTab && selected >= 0 ? PerformanceMode.Guitar + selected : lastMode);
            previewGroup = PreviewGroup(selected);
            preview.Invalidate();
        }

        private void Train()
        {
            int next = progress.Level(stat) + 1;
            if (!StatsTab || next > Progress.MaxLevel(stat) || progress.FanPoints < Progress.Cost(stat, next)) return;
            failed = !progress.TrainAndSave(stat);
            noticeUntil = clock.ElapsedMilliseconds + 3000;
            notice = failed ? "Could not save this level. Your Fan Points are unchanged." :
                "Unlocked for all idols   ·   " + Reward(next);
            if (!failed) changed();
            RefreshLook();
        }

        private void RefreshItems()
        {
            Highlight(vocals, lastMode == PerformanceMode.Vocals);
            Highlight(auto, lastMode == PerformanceMode.Auto);
            auto.Enabled = vocals.Enabled = choosePart != null;
            int count = tab == UpgradeKind.Stage ? StageCount : InstrumentTab ? InstrumentCount : Count, unlocked = 0;
            for (int i = 0; i < count; i++)
            {
                bool open = Available(i);
                if (open) unlocked++;
                if (i < First || i >= First + Count) continue;
                string state = i == Equipped ? (tab == UpgradeKind.Costume && MixedOutfits ? "Group default" : "Equipped") : open ? "Available" :
                    Find(i).Stat + " Lv. " + Find(i).RequiredLevel;
                if (InstrumentTab && Count > 6 && !open) state = "Perf. Lv. " + Find(i).RequiredLevel;
                if (SpecialTab)
                {
                    int size = SpecialStages.Members(i);
                    bool saved = progress.StageFor(size) == i || (i == SpecialStages.Podcast && progress.StageFor(2) == i);
                    state = SpecialStages.LineupSize(i) + (i == Equipped ? "  ·  Equipped" : open ? "  ·  Ready" :
                        size > progress.MaxMembers ? "  ·  Lv. " + (size - 1) : saved ? "  ·  Saved" : "");
                }
                // A saved special may need a smaller or larger lineup even
                // though its Leadership requirement is already satisfied.
                bool locked = SpecialTab ? SpecialStages.Members(i) > progress.MaxMembers : !open;
                cards[i].Describe(TitleFor(i), state, i == selected, open, locked, i == Equipped);
            }
            available.Text = String.Format("{0} / {1} available    ·    Select to preview", unlocked, count);
            if (InstrumentTab && selected < 0)
            {
                equip.Enabled = equip.Visible = unlock.Visible = false;
                equippedLabel.Visible = true;
                equippedLabel.Text = "Equipped";
                message.Text = lastMode == PerformanceMode.Auto ? "Auto" : "Vocals only";
                Detail(unlocked == 0 ? "Microphone only. Raise Performance to unlock instruments." :
                    lastMode == PerformanceMode.Auto ? "Auto follows the music using supported instruments." :
                    "Keep the microphone for every song.");
                return;
            }
            var choice = Find(selected);
            bool ready = Available(selected);
            bool dressGroup = tab == UpgradeKind.Costume && MixedOutfits;
            equip.Text = InstrumentTab ? "Play this instrument" : dressGroup && selected != 0 ? "Equip for all" : "Equip";
            equip.Enabled = ready && (selected != Equipped || dressGroup) && (!InstrumentTab || choosePart != null);
            equip.Visible = equip.Enabled;
            Highlight(equip, true);
            unlock.Visible = !ready;
            unlock.Enabled = true;
            if (!ready) unlock.Text = "View " + choice.Stat + " levels";
            equippedLabel.Visible = ready && !equip.Enabled;
            equippedLabel.Text = selected == Equipped ? "Equipped" : "Preview only";
            message.Text = TitleFor(selected);
            if (SpecialTab)
            {
                int size = SpecialStages.Members(selected);
                bool canArrange = size <= progress.MaxMembers;
                available.Text = "Current lineup    ·    " + SpecialStages.Size(progress.ActiveMembers);
                string status = selected == Equipped ? "Saved for this lineup size" : ready ? "Free to equip" :
                    canArrange ? "Set this size in Lineup" : "Requires Leadership " + (size - 1);
                message.Text += "    /    " + SpecialStages.LineupSize(selected) + "    ·    " + status;
                if (!ready && canArrange)
                {
                    unlock.Text = "Edit lineup…";
                    unlock.Enabled = lineupButton.Enabled;
                }
                Detail(SpecialStages.Description(selected));
                return;
            }
            bool dedicated = InstrumentTab && ManualOnly(selected);
            Detail(!ready ? "Requires " + choice.Stat + " Lv. " + choice.RequiredLevel +
                (dedicated ? "   ·   Dedicated part only. Select it manually." : "   ·   Shared by all idols") :
                InstrumentTab && PerformanceMode.Guitar + selected == PerformanceMode.DualLightsticks ?
                    "Dance wotagei with two lights. Set their colors in Lineup beside Finish and Stick 2." :
                InstrumentTab && PerformanceMode.Guitar + selected == PerformanceMode.Lightstick ?
                    "Lead the crowd during solos. Set the wave color in Lineup beside Finish." :
                dedicated ? "Dedicated part only. Select it manually here or in Lineup." :
                InstrumentTab ? "Choose a dedicated part, or let Auto follow the music." :
                dressGroup && selected != 0 ? "Dress everyone in this costume. Personal outfits stay saved." :
                selected == Equipped ? "Currently on stage." :
                tab == UpgradeKind.Costume && selected == 0 ? "Wear each member’s outfit from Lineup." :
                "Switch whenever you like. Equipping costs no Fan Points.");
        }

        private void SetPart(PerformanceMode mode)
        {
            if (choosePart == null || !Progress.CanPerform(mode, progress.Level(Stat.Performance))) return;
            notice = null;
            choosePart(mode);
            if (mode == PerformanceMode.Vocals) selected = -1;
            RefreshLook();
        }

        private void Equip()
        {
            if (StatsTab || selected < 0 || !Available(selected)) return;
            if (InstrumentTab) { SetPart(PerformanceMode.Guitar + selected); return; }
            failed = tab == UpgradeKind.Costume && settings != null ?
                !settings.EquipCostume(progress, selected) : !progress.EquipAndSave(tab.Value, selected);
            notice = failed ? "Could not save this choice. Your previous look is still active." : null;
            if (!failed) { changed(); Thumbnails(); }
            RefreshLook();
        }

        private Performance PreviewPerformer(PerformanceMode mode)
        {
            // Use the same steps across all outfit thumbnails for comparison.
            var sample = new Performance(choreographySeed: 1) { Mode = mode, Skill = InstrumentTab && mode >= PerformanceMode.Guitar ?
                Progress.MaxLevel(Stat.Performance) : progress.Level(Stat.Performance) };
            sample.DanceStyle = idol().Dance;
            if (settings != null) sample.Style = settings.Group.Styles[0];
            sample.Rehearse(0);
            sample.Rehearse(sample.ArrivalLength);
            return sample;
        }

        private Roster PreviewGroup(int style)
        {
            if (StatsTab) return settings == null ? null : settings.Group;
            if (tab != UpgradeKind.Stage) return null;
            int required = SpecialStages.Members(style);
            if (required == 0 || (settings != null && SpecialStages.Fits(style, settings.Group.Count)))
                return settings == null ? null : settings.Group;
            // Preview missing members without ever expanding the real roster.
            var group = settings == null ? new Roster() : settings.Group.Copy();
            if (settings == null) group.Idols[0] = pictured;
            group.Count = SpecialStages.Fits(style, progress.ActiveMembers) ? progress.ActiveMembers : required;
            return group;
        }

        private void SetScene(int style, Performance performer, Roster group)
        {
            stage.Band = null;
            if (group != null)
            {
                band.Bind(performer, group);
                stage.Band = band;
            }
            // Dress and instrument previews need a normal, unobstructed solo mark.
            stage.Venue = tab == UpgradeKind.Stage ? style :
                StatsTab && group != null ? progress.StageStyle : progress.RegularStage;
            stage.Costume = tab == UpgradeKind.Costume ? style : progress.CostumeStyle;
            stage.PreviewGroupCostume = tab == UpgradeKind.Costume;
            stage.Fans = SpecialStages.Attendance(stage.Venue, progress.Audience);
        }

        private void Thumbnails()
        {
            pictured = idol();
            for (int i = First; i < First + Count; i++)
            {
                var sample = PreviewPerformer(InstrumentTab ? PerformanceMode.Guitar + i :
                    tab == UpgradeKind.Stage ? performanceMode() : PerformanceMode.Vocals);
                sample.Rehearse(4.15);
                SetScene(i, sample, PreviewGroup(i));
                var crop = tab == UpgradeKind.Stage ? new Rectangle(384, 0, 256, 128)
                    : InstrumentTab ? new Rectangle(Stage.Center - 62, 22, 124, 87)
                    : new Rectangle(Stage.Center - 53, 22, 124, 87);
                cards[i].SetArt(stage.Draw(sample, pictured), crop);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                stage.Dispose();
                normal.Dispose();
                bold.Dispose();
                large.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
