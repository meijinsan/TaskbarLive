using System;
using System.Drawing;
using System.Windows.Forms;

namespace Visualizer
{
    internal sealed partial class LineupEditor
    {
        private Roster tryOn;
        private Action<int> previewChoice;
        private int highlighted = -1;
        private Roster DisplayGroup { get { return tryOn ?? Draft; } }

        // Hovering or arrowing through a long list auditions one change on
        // the live sprite. A click is the only way to write it to the draft.
        private void Audition()
        {
            int nextIndex = -1;
            for (int i = 0; i < options.Items.Count; i++)
                if (options.Items[i].Selected && options.Items[i].Enabled) { nextIndex = i; break; }
            if (highlighted == nextIndex) return;
            highlighted = nextIndex;
            tryOn = null;
            if (nextIndex < 0) return;
            tryOn = Draft.Copy();
            previewChoice(nextIndex);
        }

        private void EndAudition()
        {
            highlighted = -1;
            tryOn = null;
        }

        private readonly ContextMenuStrip options = new PixelMenu();
        private static string[] WithDefault(string[] pieces)
        {
            var names = new string[pieces.Length + 1];
            pieces.CopyTo(names, 0);
            names[pieces.Length] = "Outfit default";
            return names;
        }

        private string StyleGate(int level)
        {
            return level > profile.Level(Stat.Style) ? "Style " + level : null;
        }

        private string PerformanceGate(int level)
        {
            return level > lead.Skill ? "Performance " + level : null;
        }

        private static string RoleName(PerformanceMode mode)
        {
            return mode == PerformanceMode.Auto ? "Auto" :
                mode == PerformanceMode.Vocals ? "Microphone" : Progress.Instrument(mode).Name;
        }

        private void BuildDetails()
        {
            // A context click and the keyboard menu key must resolve the same
            // field as a regular click, even after navigating to another idol.
            options.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
                var source = options.SourceControl as StudioButton;
                e.Cancel = !Editing || source == null || source.Populate == null || !source.Enabled;
                if (!e.Cancel) source.Populate();
            };
            options.Closed += delegate { EndAudition(); Animate(); };
            back = ButtonAt(details, "back", "‹  Lineup", 20, 14, 124, 39, ReturnToGroup);
            if (profile.CostumeStyle != 0)
            {
                var costume = Progress.Find(UpgradeKind.Costume, profile.CostumeStyle);
                var personal = ButtonAt(details, "personalOutfit", "Personal", 338, 14, 101, 39,
                    delegate { Star.PersonalOutfit = true; RefreshMember(); });
                var group = ButtonAt(details, "groupOutfit", costume.Name, 445, 14, 109, 39,
                    delegate { Draft.Outfits.SetCycle(Id, false); Star.PersonalOutfit = false; RefreshMember(); });
                personal.Selected = () => Star.PersonalOutfit;
                group.Selected = () => !Star.PersonalOutfit;
                hints.SetToolTip(personal, "Wear this idol’s saved clothing onstage.");
                hints.SetToolTip(group, "Wear the group costume and stop cycling this idol’s outfits.");
            }
            synch = ButtonAt(details, "sync", "Sync", 560, 14, 105, 39,
                delegate { Draft.Sync[Id] = !Draft.Sync[Id]; RefreshMember(); });
            synch.Selected = () => Draft.Sync[Id];
            hints.SetToolTip(synch, "Sync keeps the member on the group count. Turn it off to offset her steps.");
            previous = ButtonAt(details, "previousMember", "‹", 798, 15, 36, 36,
                () => ShowPage((slot + Draft.Count - 1) % Draft.Count));
            next = ButtonAt(details, "nextMember", "›", 968, 15, 36, 36,
                () => ShowPage((slot + 1) % Draft.Count));
            previous.AccessibleName = "Previous idol";
            next.AccessibleName = "Next idol";
            name = new PixelInput { Name = "stageName", AccessibleName = "Stage name", MaxLength = 20,
                ForeColor = Paper, BackColor = NamePlate, BorderStyle = BorderStyle.None, TabIndex = Controls.Count,
                TextAlign = HorizontalAlignment.Center, AutoSize = false, Font = body };
            Place(name, 43, 104, 270, 28);
            details.Add(name);
            Controls.Add(name);
            name.TextChanged += delegate {
                if (!Editing) return;
                if (!String.IsNullOrWhiteSpace(name.Text)) Star.Name = name.Text.Trim();
                CheckName();
                RepaintScene();
            };
            portrait = ButtonAt(details, "portrait", "", 27, 146, 301, 313, delegate { });
            portrait.TabStop = false;
            portrait.AccessibleRole = AccessibleRole.Graphic;
            portrait.Cursor = Cursors.Default;
            portrait.Art = (g, b, hot) => PaintPerformer(g, b, slot, false, true);
            BuildBook();
            BuildModels();
            ButtonAt(details, "shuffle", "Shuffle", 198, 473, 68, 37, () => ReplaceLook(true));
            ButtonAt(details, "reset", "Reset", 270, 473, 58, 37, () => ReplaceLook(false));

            var roles = Array.ConvertAll((PerformanceMode[])Enum.GetValues(typeof(PerformanceMode)), RoleName);
            Choice("role", "Instrument", 460, 95, 200, roles, () => (int)Draft.Roles[Id],
                i => DisplayGroup.Roles[Id] = (PerformanceMode)i, i => i == 0 && Id != 0 ? "Lead only" :
                i < (int)PerformanceMode.Guitar ? null : PerformanceGate(Progress.Instrument((PerformanceMode)i).RequiredLevel));
            var stance = Choice("stance", "Stance", 738, 95, 113, Enum.GetNames(typeof(PlayingStyle)),
                () => (int)Draft.Styles[Id], i => DisplayGroup.Styles[Id] = (PlayingStyle)i);
            hints.SetToolTip(stance, "Auto shuffles through all five stances, changing every eight beats.");
            updateFields.Add(delegate {
                stance.Enabled = Draft.Roles[Id] != PerformanceMode.Vocals;
                if (!stance.Enabled) { stance.Text = "Vocal"; stance.AccessibleName = "Stance follows vocal dance"; }
            });
            var hand = Choice("handedness", "Handedness", 857, 95, 130, new[] { "Right hand", "Left hand" },
                () => Star.LeftHanded ? 1 : 0, i => Star.LeftHanded = i == 1);
            hints.SetToolTip(hand, "Choose the bow hand for violin or the picking hand for guitar, bass and banjo.");
            updateFields.Add(delegate {
                var role = Draft.Roles[Id];
                hand.Enabled = role == PerformanceMode.Auto || Performance.UsesHandedness(role);
            });
            Choice("finish", "Finish", 460, 130, 131, Idol.InstrumentFinishes, () => Star.InstrumentFinish,
                i => Star.InstrumentFinish = i);
            Dye("instrument", "Instrument", 597, 130, 63, Idol.Fabrics,
                () => Star.InstrumentColor, i => Star.InstrumentColor = i, "Original");
            var dance = Choice("dance", "Dance", 789, 130, 198, DanceStyles.Names, () => Star.Dance,
                i => Star.Dance = i, i => PerformanceGate(DanceStyles.Level(i)));
            hints.SetToolTip(dance, "Auto shuffles through every unlocked microphone dance, changing every 32 beats.");
            var secondLight = Dye("secondLight", "Second lightstick", 789, 130, 198, Idol.Fabrics,
                () => Star.SecondLightColor, i => Star.SecondLightColor = i, "Outfit");
            updateFields.Add(delegate {
                bool dual = Draft.Roles[Id] == PerformanceMode.DualLightsticks;
                bool editing = Editing && !inOutfits && !inBook && !inModels && !Picking;
                secondLight.Visible = editing && dual;
                dance.Visible = editing && !dual;
                dance.Enabled = Draft.Roles[Id] <= PerformanceMode.Vocals;
                if (!dance.Enabled) { dance.Text = "Mic only"; dance.AccessibleName = "Dance styles require a microphone"; }
            });

            Choice("hair", "Haircut", 460, 189, 200, Idol.Styles, () => Star.Style, i => Star.Style = i);
            Choice("fringe", "Fringe", 789, 189, 198, Idol.Fringes, () => Star.Fringe, i => Star.Fringe = i);
            Dye("hair", "Hair", 460, 224, 200, Idol.HairColors, () => Star.Hair, i => Star.Hair = i);
            Dye("highlight", "Highlights", 789, 224, 198, Idol.HairColors, () => Star.Highlight,
                i => Star.Highlight = i, "Auto");
            Dye("skin", "Skin", 460, 259, 200, Idol.SkinColors, () => Star.Skin, i => Star.Skin = i);
            Dye("eye", "Eyes", 789, 259, 198, Idol.Eyes, () => Star.Eye, i => Star.Eye = i);
            Choice("accessory", "Accessory", 460, 294, 131, Idol.Accessories, () => Star.Accessory,
                i => Star.Accessory = i, i => StyleGate(Idol.AccessoryLevel(i)));
            Dye("accessory", "Accessory", 597, 294, 63, Idol.Fabrics,
                () => Star.AccessoryColor, i => Star.AccessoryColor = i, "Original");
            Choice("traits", "Ears and tail", 789, 294, 198, Idol.TraitNames, () => Star.Traits, i => Star.Traits = i);

            Choice("outfit", "Outfit", 460, 353, 245, Idol.Outfits, () => Star.Outfit, Clothing(i => Star.SetOutfit(i)),
                i => StyleGate(Idol.OutfitLevel(i)));
            Dye("outfit", "Whole outfit", 717, 353, 270, Idol.Fabrics, () => Star.Fabric, Clothing(i => Star.SetFabric(i)));
            Choice("hat", "Hat", 460, 388, 245, Idol.Hats, () => Star.Hat, Clothing(i => Star.Hat = i),
                i => StyleGate(Idol.HatLevel(i)));
            Dye("hat", "Hat", 717, 388, 270, Idol.Fabrics, () => Star.HatColor, Clothing(i => Star.HatColor = i), "Outfit");
            int follow = Idol.Outfits.Length;
            Choice("top", "Top", 460, 423, 245, WithDefault(Idol.Tops), () => Star.Top < 0 ? follow : Star.Top,
                Clothing(i => Star.Top = i == follow ? -1 : i), i => i == follow ? null : StyleGate(Idol.OutfitLevel(i)));
            Dye("top", "Top", 717, 423, 270, Idol.Fabrics, () => Star.TopColor, Clothing(i => Star.TopColor = i), "Outfit");
            Choice("bottom", "Bottom", 460, 458, 245, WithDefault(Idol.Bottoms),
                () => Star.Bottom < 0 ? follow : Star.Bottom, Clothing(i => Star.Bottom = i == follow ? -1 : i),
                i => i == follow ? null : StyleGate(Idol.OutfitLevel(i)));
            Dye("bottom", "Bottom", 717, 458, 270, Idol.Fabrics, () => Star.BottomColor,
                Clothing(i => Star.BottomColor = i), "Outfit");
            Choice("shoes", "Shoes", 460, 493, 245, Idol.ShoeStyles, () => Star.Shoes,
                Clothing(i => Star.Shoes = i), i => StyleGate(Idol.ShoeLevel(i)));
            Dye("shoe", "Shoes", 717, 493, 270, Idol.Fabrics, () => Star.ShoeColor,
                Clothing(i => Star.ShoeColor = i), "Outfit");
            BuildOutfits();
            BuildPicker();
        }

        private Action<int> Clothing(Action<int> edit)
        {
            return value => {
                edit(value);
                Star.PersonalOutfit = profile.CostumeStyle != 0;
            };
        }

        // The same pop-up is populated for the selected member, including
        // the unlock requirements for choices that are still unavailable.
        private StudioButton Choice(string key, string label, int x, int y, int w, string[] choices,
            Func<int> read, Action<int> write, Func<int, string> requirement = null)
        {
            StudioButton button = null;
            button = ButtonAt(details, key, "", x, y, w, 30, delegate {
                options.Show(button, new Point(0, button.Height));
            });
            button.Populate = delegate {
                EndAudition();
                previewChoice = write;
                while (options.Items.Count > 0) options.Items[0].Dispose();
                for (int i = 0; i < choices.Length; i++)
                {
                    int index = i;
                    string locked = requirement == null ? null : requirement(i);
                    var item = new ToolStripMenuItem(choices[i] + (locked == null ? "" : "   ·   " + locked)) {
                        Checked = i == read(), Enabled = locked == null
                    };
                    item.Click += delegate { EndAudition(); write(index); RefreshMember(); };
                    options.Items.Add(item);
                }
                options.MinimumSize = new Size(button.Width, 0);
            };
            button.Drop = true;
            button.ContextMenuStrip = options;
            updateFields.Add(delegate {
                button.Text = choices[read()];
                button.AccessibleName = label + " " + button.Text;
            });
            return button;
        }

        private int RandomUnlocked(int count, Func<int, int> level)
        {
            int pick;
            do { pick = random.Next(count); } while (level(pick) > profile.Level(Stat.Style));
            return pick;
        }

        private void CheckName()
        {
            bool valid = !String.IsNullOrWhiteSpace(name.Text);
            openGear.Enabled = openBook.Enabled = openOutfits.Enabled = back.Enabled = save.Enabled =
                next.Enabled = previous.Enabled = valid;
        }

        private void RefreshMember()
        {
            CheckName();
            foreach (var update in updateFields) update();
            synch.Text = Draft.Sync[Id] ? "Sync on" : "Sync off";
            synch.AccessibleName = synch.Text;
            portrait.AccessibleName = Star.Name + " preview";
            Animate();
            RepaintScene();
        }

        private void ReplaceLook(bool shuffle)
        {
            var look = new Idol { Name = Star.Name, InstrumentFinish = Star.InstrumentFinish,
                LeftHanded = Star.LeftHanded, SecondLightColor = Star.SecondLightColor,
                InstrumentColor = Star.InstrumentColor, Dance = Star.Dance, PersonalOutfit = profile.CostumeStyle != 0 };
            look.CopyModelsFrom(Star);
            if (shuffle)
            {
                look.Skin = Star.Skin;
                look.Traits = Star.Traits;
                look.Style = random.Next(Idol.Styles.Length);
                look.Fringe = random.Next(Idol.Fringes.Length);
                look.Hair = random.Next(Idol.HairColors.Length);
                look.Eye = random.Next(Idol.Eyes.Length);
                look.Accessory = RandomUnlocked(Idol.Accessories.Length, Idol.AccessoryLevel);
                look.SetOutfit(RandomUnlocked(Idol.Outfits.Length, Idol.OutfitLevel));
                look.SetFabric(random.Next(Idol.Fabrics.Length));
                look.Hat = RandomUnlocked(Idol.Hats.Length, Idol.HatLevel);
                look.Shoes = RandomUnlocked(Idol.ShoeStyles.Length, Idol.ShoeLevel);
            }
            Draft.Idols[Id] = look;
            RefreshMember();
        }
    }
}
