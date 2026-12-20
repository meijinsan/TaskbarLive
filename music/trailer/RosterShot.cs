using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Windows.Forms;

namespace Visualizer
{
    // Compiled only for the trailer. Draw the actual editor without showing
    // a window, reading a player profile, starting its timer or sending input.
    internal sealed partial class LineupEditor
    {
        internal void PaintRosterShot(Graphics g, Performance show, int count)
        {
            if (count != Draft.Count) ResizeGroup(count - Draft.Count);
            band.Bind(show, Draft);
            g.DrawImageUnscaled(scene, 0, 0);
            PaintShotButton(g, add);
            PaintShotButton(g, remove);
            for (int i = 0; i < Draft.Count; i++)
            {
                PaintShotButton(g, spots[i]);
                if (i > 0) PaintShotButton(g, left[i]);
                if (i + 1 < Draft.Count) PaintShotButton(g, right[i]);
            }
            foreach (StudioButton b in overview)
                if (b.Formation >= 0) PaintShotButton(g, b);
            PaintShotButton(g, save);
            PaintShotButton(g, (StudioButton)Controls["cancel"]);
        }

        private void PaintShotButton(Graphics g, StudioButton button)
        {
            var state = g.Save();
            g.SetClip(button.Bounds);
            g.TranslateTransform(button.Left, button.Top);
            using (var args = new PaintEventArgs(g, button.ClientRectangle))
                InvokePaint(button, args);
            g.Restore(state);
        }
    }

    internal sealed class RosterShot : IDisposable
    {
        private readonly Bitmap frame = new Bitmap(1024, 608, PixelFormat.Format32bppPArgb);
        private readonly LineupEditor editor;
        private readonly Performance show = new Performance(choreographySeed: 8);

        public RosterShot(Roster group)
        {
            // This fixture never has a save path. Set only its unlock levels.
            var profile = new Progress();
            var field = typeof(Progress).GetField("levels", BindingFlags.NonPublic | BindingFlags.Instance);
            var levels = (int[])field.GetValue(profile);
            foreach (Stat stat in Enum.GetValues(typeof(Stat))) levels[(int)stat] = Progress.MaxLevel(stat);
            editor = new LineupEditor(group, profile);
            show.Skill = profile.Level(Stat.Performance);
            show.Mode = group.Roles[0];
            show.Update(0, Music(0), MediaFrame.Empty);
        }

        private static AudioFrame Music(double beat)
        {
            return new AudioFrame { Active = true, Beats = beat, Bpm = 128, Energy = 0.41,
                Pulse = Math.Exp(-5 * (beat % 1)), Vocals = 0.93, Mid = 0.45 };
        }

        public Bitmap Draw(double beats)
        {
            beats = Math.Max(0, beats);
            int count = Math.Min(5, 1 + (int)beats);
            show.Update(show.ArrivalLength + beats * 60 / 128, Music(beats), MediaFrame.Empty);
            using (var g = Graphics.FromImage(frame))
            {
                editor.PaintRosterShot(g, show, count);
                Pointer(g, beats);
            }
            return frame;
        }

        private static readonly string[] Arrow = {
            "##", "#w#", "#ww#", "#www#", "#wwww#", "#wwwww#", "#wwwwww#", "#wwwwwww#",
            "#wwwwwwww#", "#wwwwwwwww#", "#wwwwwwwwww#", "#wwwwwwccccc#", "#wwwwcw#####",
            "#wwc##wc#", "#wc# #wwc#", "###   #wc#", "      #wwc#", "       #cc#", "        ##"
        };

        private static void Pointer(Graphics g, double beat)
        {
            double inTime = Performance.Ease(beat / 0.78);
            double outTime = Performance.Ease((beat - 4.25) / 1.65);
            double click = beat < 0.85 ? 1 : beat < 4.65 ? beat - Math.Round(beat) : beat - 7.6;
            int press = (int)Math.Round(4 * (1 - Performance.Ease(Math.Abs(click) / 0.14)));
            int x = (int)Math.Round(988 - 226 * (1 - inTime) - 15 * outTime +
                14 * Math.Sin(Math.PI * outTime));
            int y = (int)Math.Round(37 + 195 * (1 - inTime) + 527 * outTime + press);
            using (var dark = new SolidBrush(Color.FromArgb(12, 9, 36)))
            using (var cyan = new SolidBrush(Color.FromArgb(74, 244, 255)))
            using (var pink = new SolidBrush(Color.FromArgb(255, 88, 161)))
            {
                if (click >= 0 && click < 0.46)
                {
                    double t = Performance.Ease(click / 0.46);
                    int radius = 15 + (int)(15 * t), ray = 2 + (int)(6 * (1 - t));
                    for (int i = 0; i < 8; i++)
                    {
                        int u = (int)Math.Round(radius * Math.Cos(i * Math.PI / 4));
                        int v = (int)Math.Round(radius * Math.Sin(i * Math.PI / 4));
                        Brush ink = i % 2 == 0 ? pink : cyan;
                        g.FillRectangle(ink, x + u - 1, y + v - ray, 3, 2 * ray + 1);
                        g.FillRectangle(ink, x + u - ray, y + v - 1, 2 * ray + 1, 3);
                    }
                }
                for (int j = 0; j < Arrow.Length; j++)
                for (int i = 0; i < Arrow[j].Length; i++)
                {
                    char c = Arrow[j][i];
                    if (c != ' ') g.FillRectangle(c == '#' ? dark : c == 'c' ? cyan : Brushes.White,
                        x + i * 2, y + j * 2, 2, 2);
                }
            }
        }

        public void Dispose()
        {
            editor.Dispose();
            frame.Dispose();
        }
    }
}
