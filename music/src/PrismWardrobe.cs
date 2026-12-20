using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The same three insert colors run through the first set, even when
        // the dancer changes the base dye or borrows pieces from another set.
        private const int Citrus = 0xffd137, Punch = 0xff3c68, Pool = 0x29ebdb;

        private void PrismSleeve(int style, int x, int y, int ex, int ey, int tx, int ty,
            int c, int shade, int light)
        {
            int side = ex < x ? -1 : 1;
            int skin = Idol.SkinColors[instrumentOwner.Skin];
            if (style == 34)
            {
                // Iridescent silk from the shoulder to the wrist.
                Bar(x, y, ex, ey, Ink, 3);
                Bar(x, y, ex, ey, shade, 2);
                Bar(x - 1, y, ex - 1, ey, light, 1);
                Bar(ex, ey, tx, ty, Ink, 2);
                Bar(ex, ey, tx, ty, c, 1);
                Bar(ex - 1, ey, tx - 1, ty, White);
                Box(ex - 1, ey - 1, 3, 2, Mix(c, 0xffb5da, .56));
                return;
            }
            Bar(ex, ey, tx, ty, skin, 1);
            if (style == 30 || style == 31)
            {
                int u = (2 * ex + x) / 3, v = (2 * ey + y) / 3;
                Bar(x, y, u, v, Ink, 3);
                Bar(x, y, u, v, style == 30 ? c : Punch, 2);
                Bar(x - 1, y, u - 1, v, style == 30 ? Pool : Citrus);
                Box(u - 1, v, 3, 1, style == 30 ? Citrus : c);
                return;
            }
            // Sculpted cap. The pointed edge sits above the upper arm,
            // leaving the elbow clear for hand poses and instrument grips.
            int span = style == 33 ? 6 : 4;
            for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j <= span; j++)
            {
                int u = x + side * j, v = y - 2 - j / 3;
                int h = span - j + 1;
                if (pass == 0)
                {
                    Box(u - 1, v - 1, 3, h + 2, Ink);
                    continue;
                }
                Box(u, v, 1, h, style == 32 ? Punch : shade);
                Box(u, v, 1, (h + 1) / 2, style == 32 ? Citrus : c);
                Dot(u, v, j < 2 ? light : White);
            }
            if (style == 33) Spark(x + 4 * side, y - 3, 1, Ice);
            if (style == 35)
            {
                Bar(ex, ey, (ex + tx) / 2, (ey + ty) / 2, Ink, 2);
                Bar(ex, ey, (ex + tx) / 2, (ey + ty) / 2, c, 1);
                Dot(ex, ey - 1, White);
            }
        }

        private void PrismTop(int style, int x, int y, int hip, int waist, int c, int light, int shade, int dark)
        {
            int length = Math.Max(1, waist - y);
            for (int j = 0; j < length; j++)
            {
                int u = x + (hip - x) * j / length, v = y + j;
                int n = j * 12 / length, w = n < 5 ? 5 : 4;
                Box(u - w - 1, v, 2 * w + 3, 1, Ink);
                Box(u - w, v, 2 * w + 1, 1, c);
                Dot(u + w, v, shade);
                if (style == 30)
                {
                    // Bright diagonal lapels converge at the hip.
                    int edge = Math.Max(-w, 4 - n);
                    Box(u + edge, v, w - edge + 1, 1, n < 4 ? Citrus : Punch);
                    Dot(u + edge, v, White);
                    if (n < 6) Box(u - w, v, 6 - n, 1, Pool);
                    if (n > 6) Box(u + 11 - n, v, n - 6, 1, shade);
                }
                else if (style == 31)
                {
                    for (int i = -w; i <= w; i++)
                    {
                        int stripe = n + Math.Abs(i);
                        if (stripe < 4) Dot(u + i, v, shade);
                        else if (stripe < 11) Dot(u + i, v, stripe < 6 ? Citrus :
                            stripe < 9 ? Punch : Pool);
                    }
                }
                else if (style == 32)
                {
                    int half = n <= 4 ? n : Math.Max(0, 8 - n);
                    Box(u - half, v, half + 1, 1, Citrus);
                    Box(u, v, half + 1, 1, Punch);
                    if (half > 0) Dot(u - half, v, White);
                    if (n >= 6) Box(u - w, v, n - 5, 1, Pool);
                }
                else if (style == 33)
                {
                    // Open silver bolero over a diamond-cut satin center.
                    int gap = Math.Abs(n - 4);
                    gap = Math.Min(w, gap);
                    Box(u - gap, v, gap * 2 + 1, 1, dark);
                    Dot(u - gap, v, White);
                    Dot(u + gap, v, Ice);
                    if (gap > 1) Box(u - 1, v, 2, 1, light);
                }
                else if (style == 34)
                {
                    // The rolled collar folds over one shoulder.
                    int edge = Math.Max(-w, 4 - n);
                    Box(u - w, v, w + edge + 1, 1, shade);
                    Dot(u + edge, v, White);
                    if (n < 5) Box(u + edge - 3, v, 3, 1, light);
                    if (n > 3) Dot(u + n - 7, v, Mix(c, 0xffb5da, .56));
                }
                else
                {
                    int lapel = Math.Max(1, w - n / 2);
                    Box(u - lapel, v, 2 * lapel + 1, 1, dark);
                    Dot(u + lapel, v, White);
                    Dot(u - lapel, v, Ice);
                    if (n >= 4) Dot(u - w + 1, v, light);
                }
            }
            if (style == 33 || style == 35) Spark(x, y + 4, 1, White);
        }

        private void PrismSkirt(int style, int hip, int waist, int c, HemMotion motion)
        {
            bool shortFlutes = style == 33, bias = style == 32;
            int length = (shortFlutes ? 10 : bias ? 13 : 15) - Round((bias ? 2 : 4) * Math.Abs(motion.Seat));
            int radius = (shortFlutes ? 16 : bias ? 12 : 14) + motion.Flare - Round(2 * Math.Abs(motion.Seat));
            int shift = Round(-3 * motion.Swing + motion.Seat * (motion.Seat < 0 ? 9 : 3));
            int shade = Mix(c, Ink, .47), soft = Mix(c, Ink, .20), light = Mix(c, White, .62);
            int iridescent = Mix(c, 0xfc9fe5, .54), opal = Mix(c, Pool, .4);
            // The waist follows the hip while the panels follow the knees.
            // Shift the reflection with the fold instead of the screen.
            for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j <= length + 3; j++)
            {
                double t = Math.Min(1, j / (double)length);
                int x = hip + Round(shift * t), y = waist + j;
                int w = 5 + Round((radius - 5) * t * (shortFlutes ? 1.5 - .5 * t : 1));
                for (int k = -w; k <= w; k++)
                {
                    double u = k / (double)radius;
                    double lift = 3 * u * u + Math.Abs(u) + u * motion.Tilt;
                    if (bias) lift += 2 * Math.Abs(u - .5) - 2 * u;
                    if (shortFlutes) lift += Math.Abs((k + 24) % 6 - 3) - 1;
                    int hem = length - j - Round(lift);
                    if (hem < 0) continue;
                    if (pass == 0)
                    {
                        Box(x + k - 1, y - 1, 3, 3, Ink);
                        continue;
                    }
                    int fabric;
                    if (style == 30)
                    {
                        int seam = k + j - 7;
                        fabric = seam < -4 ? c : seam < 0 ? Punch : k > j - 4 ? Pool : Citrus;
                        if (k > 6 - j / 2) fabric = k > 9 ? Punch : c;
                        if (k < -j / 2 - 1) fabric = k < -9 ? Pool : shade;
                        if (seam == 0 || hem == 0) fabric = White;
                    }
                    else if (bias)
                    {
                        int seam = k - j + 5;
                        fabric = seam < -4 ? shade : seam < 0 ? Pool : seam == 0 ? White : c;
                        if (j + k > 10) fabric = j + k < 15 ? Punch : Citrus;
                        if (hem == 0) fabric = c;
                    }
                    else
                    {
                        int fold = (Round(k * (shortFlutes ? 15.0 : 17.0) / w) + 30) % (shortFlutes ? 6 : 5);
                        int reflection = j - k / 3 + shift;
                        fabric = fold == 0 ? shade : fold == 1 ? soft : fold == 2 ? White :
                            fold == 3 ? light : c;
                        if (reflection > 4 && reflection < 8) fabric = fold < 2 ? iridescent : White;
                        if (shortFlutes && hem < 3 && fold > 3) fabric = opal;
                        if (hem == 0) fabric = fold < 2 ? soft : Ice;
                    }
                    Dot(x + k, y, fabric);
                }
            }
        }

        private void PrismLeg(int style, int x, int y, int kx, int ky, int fx, int fy, int side, int c)
        {
            bool shorts = style == 31;
            int endX = shorts ? x + (kx - x) * 2 / 3 : kx + (fx - kx) / 3;
            int endY = shorts ? y + (ky - y) * 2 / 3 : ky + (fy - ky) / 3;
            // Across a high kick or seated thigh the cuff rotates to follow
            // the leg. The material still fans out from the hip.
            bool across = Math.Abs(endX - x) > endY - y;
            int length = Math.Max(1, Math.Max(Math.Abs(endX - x), endY - y));
            int shade = Mix(c, Ink, .46), light = Mix(c, White, .69);
            int opal = Mix(c, Ice, .68);
            int dir = across ? -Math.Sign(endX - x) * side : side;
            for (int pass = 0; pass < 2; pass++)
            for (int j = 0; j <= length; j++)
            {
                int u = x + (endX - x) * j / length, v = y + (endY - y) * j / length;
                int w = shorts ? 3 : 3 + Round(2.0 * j / length);
                for (int k = -w; k <= w; k++)
                {
                    int hem = length - j - (shorts ? 0 : k * k / 10);
                    if (hem < 0) continue;
                    int px = across ? u : u + dir * k, py = across ? v + dir * k : v;
                    if (pass == 0)
                    {
                        Box(px - 1, py - 1, 3, 3, Ink);
                        continue;
                    }
                    int fabric = k == -w ? shade : c;
                    if (shorts)
                    {
                        if (k >= 1) fabric = j * 2 > length ? Punch : Citrus;
                        if (j == length) fabric = Pool;
                    }
                    else
                    {
                        if (k == w - 1 || hem == 0) fabric = shade;
                        else if (k == w - 2 || k == -1 && j < length / 2) fabric = White;
                        else if (j - k / 2 == length / 2 || hem == 1) fabric = opal;
                        else if (k == -1) fabric = light;
                    }
                    Dot(px, py, fabric);
                }
            }
        }

        private void PrismBottom(int style, int x, int y, int c, HemMotion motion)
        {
            if (!FittedLegs(style)) Skirt(style, x, y, c, motion);
            else Box(x - 4, y, 9, 3, c);
            Box(x - 5, y - 2, 11, 2, Ink);
            Box(x - 5, y - 1, 11, 1, style < 33 ? Citrus : Mix(c, Ink, .52));
            Box(x - 2, y - 1, 4, 1, style < 33 ? Punch : White);
        }
    }
}
