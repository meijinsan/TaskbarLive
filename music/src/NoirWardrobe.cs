using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void NoirSleeve(int style, int x, int y, int ex, int ey, int tx, int ty,
            int c, int shade, int light)
        {
            int dark = Mix(c, Ink, .83);
            int skin = Idol.SkinColors[instrumentOwner.Skin];
            if (style == 24 || style == 25 || style == 29)
            {
                // Bare arms with a pearl bracelet, long satin gloves, or a leather cuff.
                Bar(ex, ey, tx, ty, skin, 1);
                Bar(x, y, ex, ey, skin, 1);
                if (style == 25)
                {
                    Bar(ex, ey, tx, ty, dark, 1);
                    Bar(ex, ey, tx, ty, shade);
                    Box(ex - 1, ey, 3, 1, light);
                }
                else
                {
                    Bar(x, y, (x + ex) / 2, (y + ey) / 2, style == 24 ? c : dark, 2);
                    Box(x - 2, y - 1, 4, 1, light);
                    if (style == 29)
                    {
                        Bar(ex, ey, (ex + tx) / 2, (ey + ty) / 2, Ink, 2);
                        Box(ex - 1, ey, 3, 1, c);
                        Dot(ex, ey, Ice);
                    }
                    else Dot((ex + tx) / 2, (ey + ty) / 2, White);
                }
                return;
            }
            int w = style == 28 ? 3 : 2;
            int coat = style == 26 ? c : dark;
            Limb(x, y, ex, ey, Ink, w + 1);
            Limb(ex, ey, tx, ty, Ink, w);
            Limb(x, y, ex, ey, coat, w);
            Bar(ex, ey, tx, ty, coat, w - 1);
            Bar(x - 1, y, ex - 1, ey, style == 26 ? light : c);
            if (style == 26)
            {
                bool across = Math.Abs(tx - ex) > Math.Abs(ty - ey);
                int dx = across ? 0 : 1, dy = across ? 1 : 0;
                Bar(ex + dx, ey + dy, tx + dx, ty + dy, Mix(c, Ink, .3));
                Bar(ex - dx, ey - dy, tx - dx, ty - dy, light);
            }
            else
            {
                if (style == 28) Bar(ex - 1, ey, tx - 1, ty, shade);
                Box(ex - 2, ey - 1, 5, 3, Ink);
                Box(ex - 1, ey, 3, 1, style == 28 ? c : Steel);
                Dot(ex - 1, ey, Ice);
                Box(x - 2, y - w, 5, 1, style == 27 ? c : light);
            }
        }

        private void NoirTop(int style, int x, int y, int hip, int waist, int c, int light, int shade, int velvet)
        {
            int length = Math.Max(1, waist - y);
            int skin = Idol.SkinColors[instrumentOwner.Skin];
            for (int j = 0; j < length; j++)
            {
                int u = x + (hip - x) * j / length, v = y + j;
                int w = style == 28 ? 7 : j < length / 2 ? 5 : 4;
                Box(u - w - 1, v, 2 * w + 3, 1, Ink);
                Box(u - w, v, 2 * w + 1, 1, style <= 26 ? c : velvet);
                Dot(u + w, v, shade);
                if (style == 24 || style == 25)
                {
                    // Asymmetric shawl collar over a narrow, darted waist.
                    int edge = style == 24 ? 4 - 9 * j / length : -4 + 9 * j / length;
                    Box(u - w, v, Math.Max(0, w + edge), 1, j < 3 && style == 25 ? skin : shade);
                    Dot(u + edge, v, light);
                    if (j < 4 && style == 24)
                    {
                        Dot(u + j - 4, v, light);
                        Dot(u + j - 3, v, c);
                    }
                }
                else if (style == 26)
                {
                    // Cream dinner jacket, satin revers and a black bow tie.
                    int lapel = 4 - 5 * j / length;
                    Box(u - lapel, v, 2 * lapel + 1, 1, Ink);
                    if (lapel > 1) Box(u - lapel + 2, v, 2 * lapel - 3, 1, White);
                    if (j == 5) Box(u + 3, v, 3, 1, shade);
                    if (j == length - 3) Dot(u + 1, v, Gold);
                }
                else if (style == 27)
                {
                    // Leather jacket with a slanted silver zip and turned lapel.
                    int zip = -4 + 7 * j / length;
                    Box(u + zip, v, 2, 1, c);
                    Dot(u + zip, v, j % 2 == 0 ? Ice : Steel);
                    if (j < 5) Box(u + 3 - j, v, 2, 1, light);
                    if (j == 6) Box(u - 4, v, 3, 1, Ice);
                }
                else if (style == 28)
                {
                    int trim = j < 4 ? 5 - j : 2;
                    Box(u - 6, v, 3, 1, shade);
                    Dot(u - trim, v, c);
                    Dot(u + trim, v, light);
                    if (j >= 5) Box(u + 4, v, 3, 1, j == 5 ? c : shade);
                }
                else
                {
                    // Narrow striped shirt under a sleeveless vest.
                    Box(u - 2, v, 5, 1, j % 3 == 0 ? Ice : Steel);
                    Dot(u - 3, v, c);
                    if (j % 3 == 1) Dot(u + 4, v, White);
                }
            }
            if (style == 24)
            {
                for (int i = -3; i <= 3; i += 2) Dot(x + i, y + 3 - Math.Abs(i) / 2, White);
            }
            else if (style == 25) Spark(x + 3, y + 2, 1, Warm);
            else if (style == 26)
            {
                for (int side = -1; side <= 1; side += 2) Box(x + 2 * side - 1, y + 1, 3, 3, Ink);
                Dot(x, y + 2, Ink);
                Dot(x - 2, y + 1, Steel);
            }
            else if (style == 29)
            {
                Bar(x - 5, y, x + 4, y + 2, c, 1);
                Bar(x + 4, y + 2, hip + 6, waist - 1, c, 1);
                Bar(x + 3, y + 2, hip + 5, waist - 2, light);
            }
        }

        private void EveningSkirt(int style, int hip, int waist, int c, HemMotion motion)
        {
            bool gown = style == 25;
            double seat = Math.Abs(motion.Seat);
            int length = gown ? 20 - Round(seat * 6) : 13 - Round(seat * 3);
            int radius = (gown ? 13 : 10) + motion.Flare - Round(seat * 2);
            // In the lounge, gather the cloth over the seated knees. The
            // pianist's legs angle towards the keys and the singer's swing.
            int shift = Round(-3 * motion.Swing + motion.Seat * (motion.Seat < 0 ? 9 : 3));
            int dark = Mix(c, Ink, .52), shadow = Mix(c, Ink, .28), silk = Mix(c, White, .31);
            for (int pass = 0; pass < 2; pass++)
            for (int row = 0; row <= length + 2; row++)
            {
                double t = row / (double)length;
                int x = hip + Round(shift * t);
                int w = 5 + Round((radius - 5) * (gown ? t * t : t));
                for (int j = -w; j <= w; j++)
                {
                    double u = j / (double)radius;
                    int hem = length - row - Round(3 * u * u + Math.Abs(u) +
                        u * (motion.Tilt + (gown ? -.8 : 1.4)));
                    if (hem < 0) continue;
                    if (pass == 0)
                    {
                        Box(x + j - 1, waist + row - 1, 3, 3, Ink);
                        continue;
                    }
                    int fold = j + Round((gown ? -3 : 6) * t);
                    int ink = j > w / 2 || j <= -w + 1 ? dark : j < -1 ? shadow : c;
                    if (gown)
                    {
                        if (fold == 0 || j == -w + 2) ink = silk;
                        if (fold == -1 || fold == 2 || hem == 0) ink = shadow;
                    }
                    else
                    {
                        if (fold > 4) ink = shadow;
                        if (fold == 4 || hem == 0) ink = silk;
                    }
                    Dot(x + j, waist + row, ink);
                }
            }
        }

        private void NoirLeg(int style, int x, int y, int kx, int ky, int fx, int fy, int side, int c)
        {
            int field = Mix(c, Ink, .83), shade = Mix(c, Ink, .59);
            int w = style == 28 ? 3 : 2;
            // Keep the wide trouser outline clear of the toe, even during a kick.
            int length = Math.Max(1, Math.Max(Math.Abs(fx - kx), Math.Abs(fy - ky)));
            double gap = Math.Min(1, (w + 2.0) / length);
            int ax = fx + Round((kx - fx) * gap), ay = fy + Round((ky - fy) * gap);
            Bar(x, y, kx, ky, Ink, w + 1);
            Bar(kx, ky, ax, ay, Ink, w + 1);
            Bar(x, y, kx, ky, field, w);
            Bar(kx, ky, ax, ay, field, w);
            int line = style == 27 ? c : shade;
            Bar(x + side * w, y, kx + side * w, ky, line);
            Bar(kx + side * w, ky, ax + side * w, ay, line);
            if (style == 26)
            {
                Bar(x - side, y, kx - side, ky, shade);
                Bar(kx - side, ky, ax - side, ay, shade);
            }
            else if (style == 27)
            {
                Box(kx - 2, ky - 2, 5, 5, Ink);
                Box(kx - 1, ky - 1, 3, 3, Steel);
                Box(kx - 1, ky - 1, 3, 1, Ice);
            }
            else if (style == 28)
            {
                Bar(kx - side, ky, ax - side, ay, c);
                Box(kx - 3, ky - 1, 7, 3, Ink);
                Box(kx - 2, ky, 5, 1, c);
                Box(ax - 3, ay - 1, 7, 2, Ink);
            }
            else
            {
                Bar(x - side, y, kx - side, ky, shade);
                Box(kx - 2, ky - 1, 5, 2, Ink);
                Box(kx - 1, ky - 1, 3, 1, White);
                Dot(kx + 2 * side, ky + 1, c);
                Box(kx - 1, ky + 2, 3, 1, Steel);
            }
        }

        private void NoirBottom(int style, int x, int y, int c, HemMotion motion)
        {
            if (!FittedLegs(style))
            {
                Skirt(style, x, y, c, motion);
                Box(x - 4, y - 1, 9, 1, Mix(c, Ink, .62));
                if (style == 24) Box(x - 3, y - 1, 2, 1, Warm);
                return;
            }
            Box(x - 4, y, 9, 3, Mix(c, Ink, .83));
            Box(x - 5, y - 2, 11, 3, Ink);
            Box(x - 1, y - 1, 3, 1, style == 26 ? Gold : Ice);
            if (style == 28)
            {
                // Offset technical panels hang from the waist behind the straps.
                for (int side = -1; side <= 1; side += 2)
                for (int j = 0; j < (side < 0 ? 8 : 12); j++)
                {
                    int u = x + side * (5 + j / 2) - Round(motion.Swing * j * .32);
                    Box(u - 2, y - 1 + j, 5, 2, Ink);
                    Box(u - 1, y - 1 + j, 3, 1, Mix(c, Ink, .68));
                    Dot(u + side, y - 1 + j, j % 5 == 0 ? White : c);
                }
            }
            else if (style == 29)
            {
                for (int j = 0; j <= 8; j++)
                {
                    int u = x - j - Round(motion.Swing * j * .24);
                    Dot(u, y + j * (9 - j) / 4, j % 2 == 0 ? Ice : Steel);
                }
                Bar(x + 4, y, x + 7 - Round(4 * motion.Swing), y + 10, c, 1);
            }
        }
    }
}
