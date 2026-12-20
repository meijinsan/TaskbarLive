using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void RemixClip(int style, int x, int y, int side, int c)
        {
            int shine = Mix(c, White, .66);
            if (style == 19)
            {
                // Parallel safety pins. A bright coil sits below each clasp.
                for (int j = 0; j < 2; j++)
                {
                    int u = x + (j * 4 - 3) * side, v = y - 3 + j;
                    Bar(u, v, u + 3 * side, v + 4, Ink, 1);
                    Bar(u - side, v, u + 2 * side, v + 4, Ink, 1);
                    Bar(u, v, u + 3 * side, v + 4, shine);
                    Bar(u - side, v, u + 2 * side, v + 4, c);
                    Box(u - 1, v, 3, 1, White);
                    Dot(u + 3 * side, v + 5, c);
                }
            }
            else if (style == 20)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Bar(x - 3, y - 3 * s, x + 3, y + 3 * s, Ink, 2);
                    Bar(x - 3, y - 3 * s, x + 3, y + 3 * s, s == 1 ? c : White, 1);
                }
                Box(x - 1, y - 2, 2, 2, shine);
                Dot(x + 2, y + 2, Ink);
            }
            else
            {
                // Cut glass suspended from a faceted stud.
                x += 2 * side;
                Bar(x, y, x + 2 * side, y + 9, Ink, 1);
                Bar(x, y, x + 2 * side, y + 9, White);
                for (int j = -4; j <= 4; j++)
                {
                    int w = 3 - Math.Abs(j) * 3 / 4;
                    Box(x - w - 1, y + j, w * 2 + 3, 1, Ink);
                    Box(x - w, y + j, w * 2 + 1, 1, c);
                    Box(x - w, y + j, w, 1, shine);
                }
                Dot(x, y - 2, White);
                int tip = x + 2 * side;
                Oval(tip, y + 10, 2, 3, Ink);
                Oval(tip, y + 10, 1, 2, c);
                Dot(tip, y + 9, White);
            }
        }

        private void RemixSleeve(int style, int x, int y, int ex, int ey, int tx, int ty, int c, int shade, int light)
        {
            if (style == 18)
            {
                // Torn tee layered over narrow striped sleeves.
                Bar(x, y, ex, ey, Ink, 2);
                Bar(x, y, ex, ey, Mix(c, Ink, .8), 1);
                Bar(ex, ey, tx, ty, Ink, 2);
                Bar(ex, ey, tx, ty, shade, 1);
                bool across = Math.Abs(tx - ex) > Math.Abs(ty - ey);
                int steps = Math.Max(Math.Abs(tx - ex), Math.Abs(ty - ey));
                for (int j = 0; j < steps; j += 3)
                {
                    int u = ex + j * (tx - ex) / steps, v = ey + j * (ty - ey) / steps;
                    Box(u - (across ? 0 : 1), v - (across ? 1 : 0), across ? 1 : 3, across ? 3 : 1, j == 0 ? c : White);
                }
                Dot(x, y - 1, White);
                return;
            }
            if (style == 20)
            {
                // Cut-off denim with a contrasting wrist wrap.
                Bar(x, y, (x + ex) / 2, (y + ey) / 2, c, 2);
                Box(x - 2, y - 2, 5, 1, light);
                Dot(x + 1, y, White);
                Bar(ex, ey, tx, ty, shade, 1);
                Dot(ex, ey, White);
                Oval((ex + tx * 2) / 3, (ey + ty * 2) / 3, 2, 2, Rose);
                return;
            }
            int radius = style == 19 ? 3 : 2;
            int cloth = style == 21 ? Mix(c, Ink, .77) : style == 22 ? White : c;
            Bar(x, y, ex, ey, Ink, radius + 1);
            Bar(ex, ey, tx, ty, Ink, radius);
            Bar(x, y, ex, ey, cloth, radius);
            Bar(ex, ey, tx, ty, cloth, radius - 1);
            if (style == 19)
            {
                Bar(x - 1, y - 2, ex - 1, ey - 2, light);
                Box(ex - 3, ey - 1, 7, 3, Ink);
                Box(ex - 2, ey - 1, 5, 1, shade);
                Dot(ex + 1, ey, White);
            }
            else if (style == 23)
            {
                // A pair of folded shoulder fins.
                int s = ex < x ? -1 : 1;
                Bar(x, y + 1, x + s * 5, y - 4, Ink, 2);
                Bar(x, y + 1, x + s * 5, y - 4, Gold, 1);
                Bar(x, y + 1, x + s * 4, y - 3, light);
                Box(ex - 2, ey, 5, 1, Gold);
            }
            else
            {
                Bar(x - 1, y, ex - 1, ey, c);
                Bar(ex - 1, ey, tx - 1, ty, c);
                Dot(ex, ey + 1, style == 21 ? Ice : shade);
                Box(x - 2, y - 2, 5, 1, style == 21 ? White : Ink);
            }
        }

        private void RemixTop(int style, int x, int y, int hip, int waist, int c, int light, int shade, int velvet)
        {
            int length = Math.Max(1, waist - y);
            // Cut each panel along the moving spine so hems and lapels still
            // meet the belt when the performer leans over a guitar or bows.
            for (int j = 0; j < length; j++)
            {
                int u = x + (hip - x) * j / length, v = y + j;
                int w = style == 19 ? 7 : j <= 5 ? 5 : 4;
                int field = style == 22 ? White : style == 23 ? c : velvet;
                Box(u - w - 1, v, 2 * w + 3, 1, Ink);
                Box(u - w, v, 2 * w + 1, 1, field);
                if (style == 18)
                {
                    // A broken printed bolt above the slash stitches.
                    int dx = j < 4 ? 1 - j : 2 - (j - 4);
                    if (j < 9) Box(u + dx - 1, v, j == 4 ? 3 : 2, 1, j == 4 ? White : c);
                    if (j == 4) Box(u - 2, v, 4, 1, c);
                    if (j == 6 || j == 8) Box(u + 1, v, 3, 1, light);
                    if (j < 3) Dot(u - 4 + j, v, White);
                }
                else if (style == 19)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int edge = u + s * (2 + Math.Max(0, 3 - j));
                        Box(Math.Min(edge, u + s * w), v, w - Math.Abs(edge - u) + 1, 1, c);
                        Dot(edge, v, light);
                        if (j == 7 || j == 8) Box(u + s * 5 - 1, v, 3, 1, j == 7 ? Ink : shade);
                    }
                    if (j % 3 == 1) Dot(u - 1, v, White);
                }
                else if (style == 20)
                {
                    Box(u - w, v, 3, 1, c);
                    Box(u + w - 2, v, 3, 1, shade);
                    Dot(u - w + 2, v, light);
                    if (j < 5) Dot(u + w - 2, v, White);
                    if (j == 4 || j == 5) Box(u - w, v, 3, 1, Rose);
                    if (j == 4 || j == 7) Box(u, v, 2, 1, White);
                }
                else if (style == 21 || style == 22)
                {
                    // The paired looks share a reversed satin lapel.
                    int dir = style == 21 ? 1 : -1;
                    int slash = dir * (4 - 8 * j / length);
                    Box(u + slash - 1, v, 3, 1, style == 21 ? White : Ink);
                    Dot(u + slash - dir, v, c);
                    if (j <= 4) Dot(u + dir * (j - 4), v, c);
                    if (j == 6 || j == 8) Dot(u + dir * 3, v, style == 21 ? Ice : shade);
                }
                else
                {
                    int span = Math.Abs(4 - j) / 2 + 1;
                    Box(u - span, v, 2 * span + 1, 1, shade);
                    Dot(u - span, v, Gold);
                    Dot(u + span, v, Gold);
                    if (j < 7) Dot(u, v, light);
                }
            }
            if (style == 19) Box(hip - 7, waist - 3, 15, 2, Ink);
            if (style >= 21) Spark(x, y + 3, 1, style == 23 ? Gold : c);
        }

        private void RemixLeg(int style, int x, int y, int kx, int ky, int fx, int fy, int side, int c)
        {
            int shade = Mix(c, Ink, .55), shine = Mix(c, White, .66);
            if (style == 20)
            {
                int u = (x + 2 * kx) / 3, v = (y + 2 * ky) / 3;
                Bar(x, y, u, v, Ink, 4);
                Bar(x, y, u, v, shade, 3);
                Bar(x, y, u, v, c, 2);
                for (int j = -2; j <= 2; j++)
                    Box(u + j, v + 1, 1, (j + 3) % 3 + 1, j == 0 ? White : shine);
                Box(u - 2, v - 2, 4, 1, Ice);
                Dot(u + 2, v - 3, White);
                return;
            }
            bool cargo = style == 19;
            int width = cargo ? 3 : 2;
            int cloth = cargo ? Mix(c, Ink, .82) : White;
            int ax = fx + (kx - fx) / 5, ay = fy + (ky - fy) / 5;
            // Keep the cuff across the shin even during a sideways kick.
            bool across = Math.Abs(ax - kx) > Math.Abs(ay - ky);
            int steps = Math.Max(1, Math.Max(Math.Abs(ax - kx), Math.Abs(ay - ky)));
            for (int pass = 0; pass < 2; pass++)
            {
                Bar(x, y, kx, ky, pass == 0 ? Ink : cloth, pass == 0 ? width + 1 : width);
                if (pass == 1) Bar(x + width * side, y, kx + width * side, ky, c);
                for (int j = 0; j <= steps; j++)
                {
                    int u = kx + (ax - kx) * j / steps, v = ky + (ay - ky) * j / steps;
                    int w = cargo ? (5 * j >= 4 * steps ? 2 : 3) : 2 + 2 * j / steps;
                    int dx = across ? 0 : w, dy = across ? w : 0;
                    if (pass == 0) Box(u - dx - 1, v - dy - 1, dx * 2 + 3, dy * 2 + 3, Ink);
                    else
                    {
                        Box(u - dx, v - dy, dx * 2 + 1, dy * 2 + 1, !cargo && j == steps ? c : cloth);
                        Dot(u + side * dx, v + side * dy, c);
                        Dot(u - side * dx, v - side * dy, cargo ? shade : shine);
                    }
                }
            }
            if (cargo)
            {
                int px = (x + kx) / 2 + 2 * side, py = (y + ky) / 2 - 1;
                Box(px - 2, py, 5, 5, Ink);
                Box(px - 1, py + 1, 3, 3, shade);
                Box(px - 2, py, 5, 1, c);
                Dot(px, py + 1, White);
            }
        }

        private void RemixBottom(int style, int x, int y, int c, HemMotion motion)
        {
            if (!FittedLegs(style)) Skirt(style, x, y, c, motion);
            else Box(x - 4, y, 9, 3, style == 22 ? White : Mix(c, Ink, .73));
            Box(x - 6, y - 2, 13, 3, Ink);
            Box(x - 5, y - 1, 11, 1, style == 23 ? Gold : c);
            if (style == 18 || style == 20)
            {
                // Grommets and a loose pocket chain.
                for (int j = -4; j <= 4; j += 2) Dot(x + j, y - 1, White);
                for (int j = 0; j <= 8; j++)
                {
                    int u = x + j - Round(motion.Swing * j * .18);
                    Dot(u, y + j * (10 - j) / 5, j % 2 == 0 ? White : Steel);
                }
            }
            else
            {
                Box(x - 2, y - 2, 5, 3, style == 22 ? Ink : White);
                Box(x - 1, y - 1, 3, 1, c);
            }
        }
    }
}
