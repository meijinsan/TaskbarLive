using System;
using System.Drawing;

namespace Visualizer
{
    internal static class HeadphoneTests
    {
        private static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException("Studio headphones: " + why);
        }

        private static int Region(Bitmap frame, int x, int y, int width, int height)
        {
            int hash = 0;
            for (int row = y; row < y + height; row++)
            for (int col = x; col < x + width; col++)
                hash = unchecked(31 * hash + frame.GetPixel(col, row).ToArgb());
            return hash;
        }

        // Sample the actual earcups, clear of the singer walking behind them.
        private static int Cups(Bitmap frame)
        {
            return unchecked(31 * Region(frame, Stage.Center - 26, 74, 5, 7) +
                Region(frame, Stage.Center - 6, 74, 5, 7));
        }

        private static Performance Stop(int side)
        {
            var show = new Performance(firstExitSide: side, choreographySeed: 32);
            show.Rehearse(0);
            show.Rehearse(4);
            show.Rehearse(12);
            return show;
        }

        public static void Run()
        {
            using (var room = new Stage { Venue = SpecialStages.Studio })
            {
                var idol = new Idol { Accessory = 1 };
                int idle = Cups(room.Draw(new Performance(), idol));
                foreach (int side in new[] { -1, 1 })
                {
                    var show = Stop(side);
                    show.Rehearse(12.7);
                    Check(show.Bow > .99 && Cups(room.Draw(show, idol)) != idle, "hung before bow");
                    show.Rehearse(19.99);
                    var frame = room.Draw(show, idol);
                    Check(show.StagePosition == 1 && Cups(frame) != idle, "early removal");
                    int above = Region(frame, Stage.Center + 4, 22, 13, 7);
                    int feet = Region(frame, Stage.Center, 84, 22, 10);
                    show.Rehearse(20.85);
                    frame = room.Draw(show, idol);
                    Check(Region(frame, Stage.Center + 4, 22, 13, 7) != above && Cups(frame) != idle,
                        "headband never lifted above hair");
                    show.Rehearse(21.95);
                    frame = room.Draw(show, idol);
                    Check(Cups(frame) == idle && Region(frame, Stage.Center, 84, 22, 10) == feet,
                        "feet moved before headphones reached the stand");
                    foreach (double t in new[] { 22.3, 22.5, 23.0, 23.7 })
                    {
                        show.Rehearse(t);
                        Check(Cups(room.Draw(show, idol)) == idle, "headphones moved during walk");
                    }
                    Check(show.State == Act.Empty && idol.Accessory == 1, "exit length or saved accessory changed");

                    foreach (double time in new[] { 20.8, 21.5, 22.4 })
                    {
                        show = Stop(side);
                        show.Rehearse(time);
                        int before = Region(room.Draw(show, idol), 475, 20, 112, 74);
                        show.Rehearse(0, time);
                        Check(show.State == Act.Entrance && before == Region(room.Draw(show, idol), 475, 20, 112, 74),
                            "restarting playback jumped at " + time);
                        show.Rehearse(4, time + 4);
                        Check(show.State == Act.Live && Cups(room.Draw(show, idol)) != idle, "missed pickup");
                    }
                }
            }
            Console.WriteLine("PASS  Studio bow, headphone lift and handoff, both exits and playback restarts");
        }
    }
}
