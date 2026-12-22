using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The hand moves during a vocal phrase. Show a fixed close-up of
        // the actual grille in each card so the tiny models are comparable.
        internal Bitmap MicSample(Idol star)
        {
            Array.Clear(pixels, 0, pixels.Length);
            instrumentOwner = star;
            HandheldMic(Center + 3, 54, Center - 5, 62);
            return Finish();
        }
    }

    internal sealed partial class LineupEditor
    {
        private readonly List<Control> modelControls = new List<Control>();
        private readonly StudioButton[] modelCards = new StudioButton[InstrumentModels.Count];
        private readonly ContextMenuStrip partList = new PixelMenu();
        private StudioButton openGear, partButton, modelPortrait, modelAction;
        private bool inModels, confirming;
        private int selectedModel;
        private long shownPoints;
        private double modelStart;
        private string modelHint;
        private PerformanceMode modelPart;
        private Performance moving, still;
        private Idol modelPreview;

        private void BuildModels()
        {
            openGear = ButtonAt(details, "models", "Models", 120, 473, 74, 37,
                () => OpenModels(Draft.Roles[Id]));
            openGear.Selected = () => true;
            updateFields.Add(delegate {
                var part = Draft.Roles[Id] == PerformanceMode.Auto ? PerformanceMode.Vocals : Draft.Roles[Id];
                hints.SetToolTip(openGear, "Browse models  ·  " + InstrumentModels.Name(part, Star.Model(part)));
            });
            ButtonAt(modelControls, "modelsBack", "‹  Edit idol", 20, 14, 124, 39, CloseModels);
            ButtonAt(modelControls, "prevPart", "‹", 32, 89, 35, 37, () => StepPart(-1)).AccessibleName = "Previous instrument";
            ButtonAt(modelControls, "nextPart", "›", 288, 89, 35, 37, () => StepPart(1)).AccessibleName = "Next instrument";
            partButton = ButtonAt(modelControls, "modelPart", "", 73, 89, 209, 37, delegate {
                for (int i = 0; i < partList.Items.Count; i++)
                    ((ToolStripMenuItem)partList.Items[i]).Checked = i + 1 == (int)modelPart;
                partList.Show(partButton, new Point(0, partButton.Height));
            });
            partButton.Drop = true;
            for (int i = 1; i <= InstrumentModels.PartCount; i++)
            {
                var part = (PerformanceMode)i;
                string label = RoleName(part);
                if (!profile.OwnsModel(part, 0)) label += "   ·   Performance " + Progress.Instrument(part).RequiredLevel;
                var item = new ToolStripMenuItem(label);
                item.Click += delegate { BrowsePart(part); };
                partList.Items.Add(item);
            }
            modelPortrait = ButtonAt(modelControls, "modelPreview", "", 27, 145, 301, 310, delegate { });
            modelPortrait.TabStop = false;
            modelPortrait.AccessibleRole = AccessibleRole.Graphic;
            modelPortrait.Cursor = Cursors.Default;
            modelPortrait.Art = (g, r, hot) => DrawModelPreview(g, r);
            for (int i = 0; i < modelCards.Length; i++)
            {
                int index = i;
                var card = ButtonAt(modelControls, "model" + i, "", i == 0 ? 351 : i % 2 == 1 ? 585 : 818,
                    i == 0 ? 212 : i <= 2 ? 106 : 318, 186, 193, () => SelectModel(index));
                card.Art = (g, r, hot) => DrawModelCard(g, r, index, hot);
                modelCards[i] = card;
            }
            ButtonAt(modelControls, "modelDone", "Done", 692, 545, 96, 42, CloseModels);
            modelAction = ButtonAt(modelControls, "modelAction", "", 800, 545, 204, 42, UseModel);
        }

        // Browsing a part never changes a member's assignment. Even Auto
        // has a saved choice for each instrument it can pick up.
        internal void OpenModels(PerformanceMode part)
        {
            if (!Editing) ShowPage(Array.IndexOf(members, 0));
            inModels = true;
            BrowsePart(part == PerformanceMode.Auto ? PerformanceMode.Vocals : part);
            ShowPage(slot);
            modelCards[selectedModel].Focus();
        }

        private void CloseModels()
        {
            inModels = false;
            confirming = false;
            ShowPage(slot);
            openGear.Focus();
        }

        private void StepPart(int step)
        {
            int index = ((int)modelPart - 1 + step + InstrumentModels.PartCount) % InstrumentModels.PartCount;
            BrowsePart((PerformanceMode)(index + 1));
        }

        private void BrowsePart(PerformanceMode part)
        {
            modelPart = part;
            partButton.Text = partButton.AccessibleName = RoleName(part);
            moving = PreviewPart();
            still = PreviewPart();
            modelStart = clock.Elapsed.TotalSeconds;
            SelectModel(Star.Model(part));
        }

        private Performance PreviewPart()
        {
            var sample = new Performance(choreographySeed: 12) { Mode = modelPart,
                Skill = Progress.MaxLevel(Stat.Performance), Style = Draft.Styles[Id], DanceStyle = Star.Dance };
            sample.Rehearse(0);
            sample.Rehearse(sample.ArrivalLength);
            sample.Rehearse(sample.ArrivalLength + 0.4);
            return sample;
        }

        private void AnimateModel(double time)
        {
            double seconds = time - modelStart, beats = seconds * 2;
            moving.Update(moving.ArrivalLength + 0.4 + seconds, new AudioFrame {
                Active = true, Bpm = 120, Beats = beats, BeatConfidence = 1, Energy = 0.4,
                Pulse = Math.Exp(-5 * (beats % 1)), Vocals = modelPart == PerformanceMode.Vocals ? 0.9 : 0
            }, MediaFrame.Empty);
            modelPortrait.Invalidate();
            if (shownPoints != profile.FanPoints) RefreshModels();
        }

        private void SelectModel(int model)
        {
            confirming = false;
            selectedModel = model;
            modelPreview = Star.Copy();
            modelPreview.SetModel(modelPart, model);
            modelPortrait.AccessibleName = InstrumentModels.Name(modelPart, model) + " preview";
            RefreshModels();
        }

        private string ModelStatus(int index)
        {
            if (!profile.OwnsModel(modelPart, 0)) return index == 0 ?
                "Performance " + Progress.Instrument(modelPart).RequiredLevel : "Locked";
            if (Star.Model(modelPart) == index) return "Equipped";
            if (profile.OwnsModel(modelPart, index)) return "Owned";
            return InstrumentModels.Price(index).ToString("N0") + " FP";
        }

        private void RefreshModels(string feedback = null)
        {
            shownPoints = profile.FanPoints;
            int cost = InstrumentModels.Price(selectedModel);
            int parent = InstrumentModels.Requires(selectedModel);
            bool owned = profile.OwnsModel(modelPart, selectedModel);
            bool equipped = owned && Star.Model(modelPart) == selectedModel;
            bool ready = profile.OwnsModel(modelPart, parent);
            string part = RoleName(modelPart);
            if (!profile.OwnsModel(modelPart, 0))
                modelHint = "Unlock " + part + " at Performance " + Progress.Instrument(modelPart).RequiredLevel +
                    ". You can preview all five models here.";
            else if (!ready) modelHint = "Unlock " + InstrumentModels.Name(modelPart, parent) + " first to follow this branch.";
            else if (owned && Performance.UsesLightsticks(modelPart) && Draft.Roles[Id] == modelPart)
                modelHint = "All five models use the color beside Finish for the crowd wave during solos.";
            else if (owned)
                modelHint = Draft.Roles[Id] == modelPart ? "Each idol keeps a separate model for every instrument. Save lineup to keep edits." :
                    "This sets " + Star.Name + "’s " + part.ToLowerInvariant() + " model. Her assigned part stays " +
                    RoleName(Draft.Roles[Id]) + ".";
            else if (shownPoints < cost) modelHint = String.Format("{0:N0} more FP needed. Every member can use this model once unlocked.", cost - shownPoints);
            else modelHint = confirming ? "Unlocks for everyone immediately. Canceling lineup edits won’t refund this purchase." :
                "Unlock for the whole group. Your fan count stays the same.";
            if (feedback != null) modelHint = feedback;
            modelAction.Text = equipped ? "Equipped" : owned ? "Equip model" : !ready ? "Locked" :
                (confirming ? "Confirm " : "Unlock ") + cost.ToString("N0") + " FP";
            modelAction.AccessibleName = modelAction.Text;
            modelAction.Enabled = !equipped && ready && (owned || shownPoints >= cost);
            modelAction.Primary = modelAction.Enabled;
            for (int i = 0; i < modelCards.Length; i++)
                modelCards[i].AccessibleName = InstrumentModels.Name(modelPart, i) + ", " + ModelStatus(i);
            RepaintScene();
        }

        private void UseModel()
        {
            if (profile.OwnsModel(modelPart, selectedModel))
            {
                Star.SetModel(modelPart, selectedModel);
                RefreshModels("Equipped for " + Star.Name + ". Choose Done, then Save lineup to keep this model.");
                return;
            }
            if (!confirming) { confirming = true; RefreshModels(); return; }
            confirming = false;
            bool bought = profile.BuyModelAndSave(modelPart, selectedModel);
            RefreshModels(bought ? "Unlocked for everyone. Equip the model here or keep browsing." :
                "Couldn’t save the unlock. No Fan Points were spent.");
        }

        private void ModelPanel(Graphics g)
        {
            Frame(g, new Rectangle(20, 76, 315, 449));
            Landscape(g, new Rectangle(23, 140, 309, 320));
            TextAt(g, InstrumentModels.Name(modelPart, selectedModel), display, Paper, 30, 462, 294, 34, StringAlignment.Center);
            TextAt(g, ModelStatus(selectedModel).ToUpperInvariant(), micro, Cyan, 27, 494, 301, 23, StringAlignment.Center);
            string[] levels = { "STARTER", "TIER I", "TIER II" };
            for (int i = 0; i < 3; i++)
                TextAt(g, levels[i], micro, i == 0 ? Dim : Cyan, 350 + 234 * i, 73, 186, 26, StringAlignment.Center);
            bool root = profile.OwnsModel(modelPart, 0);
            Fill(g, root ? Cyan : Wire, 536, 307, 26, 3);
            Fill(g, root ? Cyan : Wire, 560, 201, 3, 216);
            for (int i = 1; i < modelCards.Length; i++)
            {
                int x = i % 2 == 1 ? 561 : 771, y = i <= 2 ? 201 : 413;
                int end = i % 2 == 1 ? 584 : 817;
                Color line = profile.OwnsModel(modelPart, InstrumentModels.Requires(i)) ? Cyan : Edge;
                Fill(g, line, x, y, end - x - 8, 3);
                for (int j = -5; j <= 5; j++) Fill(g, line, end - 7 - Math.Abs(j), y + 1 + j, 3, 1);
            }
        }

        private void DrawModelPreview(Graphics g, Rectangle r)
        {
            Pod(g, 150, 280, 117, Rgb(Idol.Fabrics[modelPreview.Fabric]), true);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            // Leave room for the bass headstock and the conductor's widest arc.
            bool wide = modelPart == PerformanceMode.Bass || Performance.UsesLightsticks(modelPart);
            Rectangle bounds = wide ? new Rectangle(0, 66, 301, 228) : new Rectangle(-15, 40, 336, 255);
            g.DrawImage(stage.PortraitFrame(moving, modelPreview), bounds,
                new Rectangle(Stage.Center - 56, Stage.Deck - 80, 112, 85), GraphicsUnit.Pixel);
        }

        private void DrawModelCard(Graphics g, Rectangle b, int index, bool hot)
        {
            var model = Star.Copy();
            model.SetModel(modelPart, index);
            bool selected = index == selectedModel, owned = profile.OwnsModel(modelPart, index);
            Color accent = owned ? Cyan : Rgb(0xffcb70);
            Plate(g, b, 10, selected ? Rgb(0x153248) : hot ? Rgb(0x282b51) : NamePlate, hot ? Paper : selected ? Cyan : Edge);
            if (selected) Fill(g, Cyan, 0, 0, b.Width - 10, 3);
            TextAt(g, InstrumentModels.Name(modelPart, index), strong, selected ? Cyan : Paper, 5, 5, 176, 25, StringAlignment.Center);
            var state = g.Save();
            g.SetClip(new Rectangle(4, 33, 178, 124));
            Fill(g, Rgb(0x101227), 4, 33, 178, 124);
            for (int y = 40; y < 157; y += 12) Fill(g, Rgb(0x1a1a39), 4, y, 178, 1);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (modelPart == PerformanceMode.Vocals)
                g.DrawImage(stage.MicSample(model), new Rectangle(9, 35, 168, 120),
                    new Rectangle(Stage.Center - 14, 47, 28, 20), GraphicsUnit.Pixel);
            else if (Performance.UsesLightsticks(modelPart))
                g.DrawImage(stage.PortraitFrame(still, model), new Rectangle(4, 33, 178, 124),
                    new Rectangle(Stage.Center - 56, Stage.Deck - 76, 112, 78), GraphicsUnit.Pixel);
            else
            {
                int left = modelPart == PerformanceMode.Bass || modelPart == PerformanceMode.Trombone ? 54 : 48;
                if (Performance.UsesHandedness(modelPart) && !model.LeftHanded) left = 89 - left;
                g.DrawImage(stage.PortraitFrame(still, model), new Rectangle(4, 33, 178, 124),
                    new Rectangle(Stage.Center - left, 41, 89, 62), GraphicsUnit.Pixel);
            }
            g.Restore(state);
            TextAt(g, ModelStatus(index), strong, accent, 6, 159, 174, 28, StringAlignment.Center);
        }
    }
}
