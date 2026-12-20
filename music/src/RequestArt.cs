using System;
using System.Drawing;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private readonly int[] carriers = new int[3];
        private readonly Point[] holders = new Point[3];

        private bool SelectCarriers(RequestState signs)
        {
            Array.Clear(holders, 0, holders.Length);
            if (alignment == 1)
            {
                for (int i = 0; i < carriers.Length; i++)
                    carriers[i] = Array.IndexOf(Crowd.CenterFront, signs.X(i));
                // Five attendees split 3 + 2. On the smaller flank, the two
                // neighbors lift the middle board together with their free hands.
                return Fans == 5 && signs.Center > W / 2;
            }
            int center = alignment == 0 ? Crowd.Mirror(signs.Center) : signs.Center;
            int middle = Round((332 - center) / 24.0);
            // The sparse opening row occupies seats 0, 2 and 4 first.
            int count = Math.Max(5, Crowd.FrontSeats(Fans));
            carriers[1] = Math.Max(1, Math.Min(count - 2, middle));
            carriers[alignment == 0 ? 2 : 0] = Math.Min(count - 1, carriers[1] + 2);
            carriers[alignment == 0 ? 0 : 2] = Math.Max(0, carriers[1] - 2);
            return false;
        }

        private void RequestSigns(RequestState signs, double beat, double sway, bool share)
        {
            for (int i = 0; i < holders.Length; i++)
            {
                double lift = signs.BoardLift(i);
                if ((!share && holders[i].IsEmpty) || lift <= 0) continue;
                bool enabled = signs.Player.Can((Transport)i);
                bool down = enabled && signs.Hot == i && signs.Pressed == i;
                double emphasis = enabled ? signs.Highlight(i) * lift : 0;
                // The panels tip slightly with the music but their icons stay
                // upright. Only a deliberate hover lifts the whole board.
                double tilt = (i == 1 ? 1 : -1) * (0.075 + 0.023 * sway * Math.Sin(beat * Math.PI + i)
                    + 0.13 * (1 - lift));
                int x = signs.X(i), y = 92 - Round(7 * emphasis) + Round(53 * (1 - lift));
                if (down) y += 3;
                if (y > H + 14) continue;
                int color = i == 0 ? 0x5bf9ff : i == 1 ? 0xff78c0 : 0xffac30;
                int edge = !enabled ? 0x66668e : Mix(color, 0xffac30, emphasis);
                if (enabled) Glow(x, y, 32, Mix(color, Gold, emphasis), lift * (0.22 + 0.30 * emphasis));
                int half = 18 + Round(emphasis);
                SignGrips(i, share, x, y, tilt, edge, false);
                RequestBoard(x, y, half, tilt, edge, enabled, emphasis, down);
                int ink = !enabled ? 0x898bab : emphasis > 0.45 ? 0x281743 : White;
                RequestIcon(x, y, i, signs.Player.Playing, ink);
                SignGrips(i, share, x, y, tilt, edge, true);
                if (!down && emphasis > 0.78)
                {
                    int side = i == 0 ? -1 : 1;
                    Spark(x - 16 * side, y - 15, 2, Gold);
                    Spark(x + 22 * side, y + 1, 1, Gold);
                    Bar(x + 13 * side, y - 18, x + 14 * side, y - 22, Gold, 1);
                    Bar(x + 19 * side, y - 16, x + 22 * side, y - 19, Gold, 1);
                    Bar(x + 23 * side, y - 11, x + 27 * side, y - 12, Gold, 1);
                }
            }
        }

        private void SignGrips(int slot, bool share, int x, int y, double tilt, int edge, bool fingers)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (share && slot != 1 && side != slot - 1) continue;
                Point head = share && slot == 1 ? holders[1 + side] : holders[slot];
                int grip = !share ? 10 : slot == 1 ? 15 : -4;
                int px = x + side * grip - Round(tilt * 10), py = y + Round(tilt * (px - x)) + 11;
                if (py >= H + 2) continue;
                if (!fingers)
                {
                    // Bend the elbow out from the shoulder. The sleeve stays
                    // in silhouette like the rest of the front row.
                    int arm = share && slot == 1 ? -side : side;
                    int sx = head.X + arm * 7, sy = head.Y + 8;
                    int ex = (sx + px) / 2 + arm * 4, ey = (sy + py) / 2 + 3;
                    Bar(sx, sy, ex, ey, Ink, 2);
                    Bar(ex, ey, px, py, Ink, 2);
                    Bar(sx, sy, ex, ey, 0x16152f, 1);
                    Bar(ex, ey, px, py, 0x201c3d, 1);
                    Bar(px + side, py + 2, px + side, py + 4, Mix(Ink, edge, 0.28));
                    continue;
                }
                // A little reflected light only where fingers curl over the edge.
                Box(px - 2, py - 1, 5, 4, Ink);
                Box(px - 1, py - 1, 3, 3, Mix(0x39294a, edge, 0.26));
                Dot(px - 1, py - 1, Mix(0x826078, edge, 0.48));
                Dot(px + 1, py - 1, Mix(0x826078, edge, 0.48));
            }
        }

        private void RequestBoard(int x, int y, int half, double tilt, int edge, bool enabled, double emphasis, bool down)
        {
            int top = down ? 0xffc64d : enabled ? Mix(0x352654, 0xfff9c3, emphasis) : 0x23223e;
            int bottom = down ? 0xffa23a : Mix(0x20163e, 0xffce53, emphasis);
            for (int u = -half - 3; u <= half + 3; u++)
            {
                int shift = Round(u * tilt);
                for (int v = -13; v <= 13; v++)
                {
                    int dx = Math.Abs(u + Round(v * tilt)), dy = Math.Abs(v);
                    int depth = Math.Min(half - dx, 11 - dy), corner = half + 11 - dx - dy;
                    if (depth < -2 || corner < 0) continue;
                    int color = Ink;
                    if (depth >= 0 && corner >= 2)
                    {
                        color = edge;
                        if (depth == 0 && v < 0) color = Mix(edge, White, 0.42);
                        if (depth == 1 && v > 0) color = Mix(edge, Ink, 0.24);
                        if (depth >= 2 && corner >= 5)
                        {
                            color = Mix(top, bottom, (v + 9) / 18.0);
                            if ((dx == half - 5 && (dy == 6 || v == -5)) || (dx == half - 6 && v == -6))
                                color = edge;
                        }
                    }
                    Dot(x + u, y + v + shift, color);
                }
            }
        }

        private void RequestIcon(int x, int y, int slot, bool playing, int ink)
        {
            if (slot == 1 && playing)
            {
                Box(x - 6, y - 6, 4, 13, ink);
                Box(x + 3, y - 6, 4, 13, ink);
                return;
            }
            int direction = slot == 0 ? -1 : 1;
            int start = slot == 1 ? -5 : -7;
            for (int i = 0; i <= 11; i++)
            {
                int r = 6 - (i + 1) / 2;
                Box(x + direction * (start + i), y - r, 1, 2 * r + 1, ink);
            }
            if (slot != 1) Box(x + direction * 7 - 1, y - 6, 3, 13, ink);
        }
    }
}
