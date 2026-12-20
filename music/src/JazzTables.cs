using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void JazzTables(Performance show)
        {
            int center = RequestState.RoomCenter(2);
            JazzTable(center - 53, 123, 25, 6, 7, show.Now);
            JazzTable(center + 52, 122, 24, -6, 17, show.Now);
            JazzTable(center + 3, 128, 27, 12, 23, show.Now);
            // Three quiet regulars stay for the next number. An interrupted
            // exit keeps them seated while the duo walks back to the piano.
            double arrival = show.Lingering || show.State == Act.Exit || show.ReturningCrowd ?
                1 : Performance.Ease(show.CrowdPosition / .55);
            if (arrival <= 0) return;
            var reaction = new CrowdReaction(show);
            for (int i = 0; i < 3; i++)
            {
                int seat = center + (i - 1) * RequestState.TableSpacing;
                int toward = i == 2 ? -1 : 1;
                double nod = Math.Sin(show.SceneBeat * Math.PI + i * 1.9);
                int x = seat + Round(Math.Sin(show.Now * .71 + i * 3) * .85);
                int y = (i == 1 ? 115 : 112) + Round(nod * show.Motion + 24 * (1 - arrival));
                int r = i == 1 ? 8 : 7;
                int dark = i == 0 ? 0x160f1d : i == 1 ? 0x100e1b : 0x1b111e;
                int rim = Mix(0x5a2b34, 0xe28a4f, CandleLight(show.Now, i == 0 ? 7 : i == 1 ? 23 : 17) * .43);
                // Use the side away from each table candle.
                if (reaction.Clap > 0)
                    QuietClap(new Fan { X = x, Y = y, Radius = r, Facing = -toward,
                        Seed = 7 + i * 17, Shade = dark, Rim = rim }, show.Now, reaction.Clap);
                // Seen from behind, with a rim of candlelight on one cheek.
                Oval(seat, y + 17, r + 7, 8, dark);
                Box(x - 3, y + 4, 7, 9, dark);
                if (i == 0)
                {
                    Oval(x - 7, y - 5, 4, 4, dark);
                    Bar(x - 9, y - 8, x - 6, y - 9, 0x994843);
                    Box(x - 7, y - 3, 3, 1, 0xdc7146);
                }
                if (i == 2)
                {
                    Oval(x + 4, y + 4, 5, 10, dark);
                    Bar(x + 6, y, x + 11, y + 9, dark, 1);
                }
                Oval(x, y, r, r + 1, dark);
                Oval(x - toward, y - 1, r - 1, r - 1, 0x231723);
                Box(x + toward * r - 1, y, 3, 3, dark);
                Bar(x - 2 * toward, y - r - 1, x + 3 * toward, y - r, rim);
                Bar(x + 3 * toward, y - r, x + (r - 1) * toward, y - 4, rim);
                Box(x + r * toward, y - 3, 1, 4, rim);
                Dot(x + (r + 1) * toward, y + 1, 0xe49358);
                Bar(seat + 6 * toward, y + 10, seat + 12 * toward, y + 12, rim);
                if (i == 0) Box(x - 7, y - 4, 4, 1, 0x6a3743);
                if (i == 1)
                {
                    Bar(x - 6, y - 5, x - 2, y - 8, 0x65404b);
                    Bar(x - 4, y - 6, x - 7, y - 9, 0x271822);
                    Bar(x - 4, y - 7, x - 2, y - 11, 0x281724);
                }
            }
        }

        private void JazzThoughts(RequestState controls)
        {
            for (int i = 0; i < 3; i++)
            {
                double lift = controls.BoardLift(i);
                if (lift <= 0) continue;
                int x = controls.X(i), side = i == 0 ? 1 : -1;
                bool enabled = controls.Player.Can((Transport)i);
                bool down = controls.Pressed == i && controls.Hot == i && enabled;
                double focus = enabled ? controls.Highlight(i) : 0;
                int outline = 0x2c1529;
                int paper = !enabled ? 0x977e82 : down ? 0xffab47 : Mix(0xfff0cf, 0xffcd56, focus);
                int shade = !enabled ? 0x68566c : Mix(0xe8a273, 0xf48839, focus);
                int ink = enabled ? 0x341d30 : 0x61485b;
                // A pair of rising dots leads into each cloud. The button
                // settles in place by the time its hit area becomes active.
                int y = RequestState.BubbleY + Round(11 * (1 - lift)) + (down ? 1 : 0);
                int dot = x + side * (i == 1 ? 7 : 5);
                Oval(dot, 106, 2, 2, outline);
                Oval(dot, 106, 1, 1, paper);
                if (lift < .07) continue;
                int second = dot + side * (i == 1 ? 3 : -3);
                Oval(second, 102, 3, 3, outline);
                Oval(second, 102, 2, 2, paper);
                double size = Performance.Ease((lift - .07) / .78);
                if (size <= 0) continue;
                if (enabled) Glow(x, y, 25, Gold, (.14 + .28 * focus) * size);
                ThoughtCloud(x, y, size, 2, outline);
                ThoughtCloud(x, y + 1, size, 1, shade);
                ThoughtCloud(x, y, size, 0, paper);
                if (size > .82)
                {
                    RequestIcon(x, y, i, controls.Player.Playing, ink);
                    if (focus > .7 && !down) Spark(x + 11, y - 9, 1, White);
                }
            }
        }

        private void ThoughtCloud(int x, int y, double size, int pad, int color)
        {
            int r = Round(5 * size) + pad;
            for (int side = -1; side <= 1; side += 2)
            {
                Oval(x + side * Round(10 * size), y, r, r, color);
                Oval(x + side * Round(6 * size), y - Round(4 * size), r, r, color);
                Oval(x + side * Round(5 * size), y + Round(4 * size), r, r, color);
            }
            Oval(x, y, Round(9 * size) + pad, Round(8 * size) + pad, color);
        }
    }
}
