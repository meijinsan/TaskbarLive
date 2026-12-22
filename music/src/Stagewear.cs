using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Every coat follows the chest and hips independently. Sleeves also
        // follow the instrument arm poses, including crossed bows and sticks.
        private void Sleeve(int style, int x, int y, int ex, int ey, int tx, int ty, int c)
        {
            if (Idol.IsKao(style))
            {
                KaoSleeve(style, x, y, ex, ey, tx, ty, c);
                return;
            }
            int shade = Mix(c, Ink, 0.48), bright = Mix(c, White, 0.55);
            if (style >= 30)
            {
                PrismSleeve(style, x, y, ex, ey, tx, ty, c, shade, bright);
                return;
            }
            if (style >= 24)
            {
                NoirSleeve(style, x, y, ex, ey, tx, ty, c, shade, bright);
                return;
            }
            if (style >= 18)
            {
                RemixSleeve(style, x, y, ex, ey, tx, ty, c, shade, bright);
                return;
            }
            if (style >= 12)
            {
                ShowSleeve(style, x, y, ex, ey, tx, ty, c, shade, bright);
                return;
            }
            int radius = style == 3 || style == 5 ? 2 : 1;
            if (style == 7 || style == 11)
            {
                // Rosette sleeves and pearl gloves.
                for (int i = -1; i <= 1; i++)
                {
                    Oval(x + i * 2, y + 1 - i * i, 2, 2, White);
                    Oval(x + i * 2, y + 1 - i * i, 1, 1, bright);
                }
                Box(x - 2, y + 2, 5, 1, c);
                return;
            }
            if (style == 9)
            {
                // Black studded cuff and a short turned-back sleeve.
                Bar(x, y, (x + ex) / 2, (y + ey) / 2, shade, 2);
                Bar(ex, ey, tx, ty, Ink, 1);
                Dot(ex, ey, c);
                Dot((ex + tx) / 2, (ey + ty) / 2, Ice);
                return;
            }
            if (style == 10)
            {
                Bar(x, y, ex, ey, White, 1);
                Bar(ex, ey, tx, ty, shade, 1);
                Bar(ex, ey, tx, ty, bright);
                Spark(x, y, 2, Ice);
                return;
            }
            Bar(x, y, ex, ey, Ink, radius + 1);
            Bar(x, y, ex, ey, shade, radius);
            Bar(x, y - 1, ex, ey - 1, c, radius - 1);
            if (style == 5)
            {
                // Festival sleeves hang under the elbow even during a wave.
                for (int i = 0; i < 7; i++)
                {
                    int w = i < 5 ? 3 : 2;
                    Box(ex - w, ey + i, 2 * w + 1, 2, Ink);
                    Box(ex - w + 1, ey + i, 2 * w - 1, 1, i == 5 ? Gold : c);
                }
                Spark(ex - 1, ey + 2, 1, White);
                return;
            }
            Bar(ex, ey, tx, ty, style == 6 ? White : c, 1);
            Bar(ex + 1, ey, tx + 1, ty, shade);
            if (style == 6 || style == 3)
                Bar(x, y, ex, ey, style == 3 ? White : Ink);
            if (style == 8)
            {
                Box(x - 3, y - 2, 7, 2, Gold);
                Box(x - 2, y - 2, 5, 1, White);
                for (int k = -2; k < 3; k += 2) Box(x + k, y, 1, 2, Gold);
            }
            else Box(x - 1, y - 1, 3, 1, bright);
        }

        private void TailorTop(int style, int x, int y, int hip, int bottom, int c, int light)
        {
            int shade = Mix(c, Ink, 0.54);
            int velvet = Mix(c, Ink, 0.76);
            if (Idol.IsKao(style)) KaoTop(style, x, y, hip, bottom, c);
            else if (style >= 30) PrismTop(style, x, y, hip, bottom, c, light, shade, velvet);
            else if (style >= 24) NoirTop(style, x, y, hip, bottom, c, light, shade, velvet);
            else if (style >= 18) RemixTop(style, x, y, hip, bottom, c, light, shade, velvet);
            else if (style >= 12) ShowTop(style, x, y, hip, bottom, c, light, shade, velvet);
            else if (style == 3)
            {
                // Hoodie. Contrast drawcords and a folded kangaroo pocket.
                for (int side = -1; side <= 1; side += 2)
                {
                    Oval(x + 4 * side, y, 3, 3, shade);
                    Bar(x + 5 * side, y - 1, x + side, y + 2, light, 1);
                    Bar(x + side, y + 2, hip + 2 * side, bottom - 5, White);
                    Dot(hip + 2 * side, bottom - 5, Gold);
                }
                Box(hip - 4, bottom - 4, 9, 3, shade);
                Box(hip - 2, bottom - 4, 5, 2, c);
                Box(hip - 2, bottom - 4, 5, 1, light);
            }
            else if (style == 4)
            {
                // Twin lapels over a white shirt and tied neck ribbon.
                for (int n = 0; n <= 7; n++)
                {
                    int u = x + (hip - x) * n / 10, w = 3 - n / 2;
                    Box(u - 4, y + n, 9, 1, shade);
                    Box(u - w, y + n, 2 * w + 1, 1, White);
                    Dot(u - w - 1, y + n, c);
                    Dot(u + w + 1, y + n, c);
                }
                Bar(x - 2, y + 2, x + 2, y + 3, Rose, 1);
                Bar(x, y + 2, hip, bottom - 4, Rose);
                Dot(x, y + 2, Gold);
                Dot(hip + 1, bottom - 3, Gold);
            }
            else if (style == 5)
            {
                Bar(x - 5, y - 1, hip + 3, bottom - 4, shade, 1);
                Bar(x - 5, y - 1, hip + 3, bottom - 4, White);
                Bar(x + 5, y - 1, hip - 4, bottom - 5, shade, 1);
                Bar(x + 5, y - 1, hip - 4, bottom - 5, Gold);
                Spark(x + 3, y + 5, 1, White);
                Box(hip - 4, bottom - 5, 9, 3, Rose);
                Box(hip - 4, bottom - 4, 9, 1, Gold);
            }
            else if (style == 6)
            {
                // Asymmetric two-tone racing jacket.
                Bar(x + 3, y + 1, hip - 3, bottom - 4, White, 1);
                Bar(x + 4, y + 2, hip - 2, bottom - 3, velvet);
                for (int i = 0; i < 4; i++)
                    Box(x - 4 + i * 2, y + 2 + i % 2, 2, 2, i % 2 == 0 ? Ink : White);
                Bar(x, y + 1, hip, bottom - 2, shade);
                Dot(x, y + 1, Gold);
            }
            else if (style == 7 || style == 11)
            {
                // Lacing or a pearl chain with a central gem.
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(x + 3 * side, y, hip + side, bottom - 2, shade);
                    for (int i = 1; i <= 4; i++)
                        Dot(x + i * side, y + 4 - i / 2, White);
                    if (style == 7)
                    {
                        Bar(x + 2 * side, y + 4, hip - side, bottom - 3, White);
                        Dot(hip - side, bottom - 3, light);
                    }
                    else
                    {
                        Bar(x + 4 * side, y + 3, hip + side * 3, bottom - 3, Gold);
                        Dot(x + 3 * side, y + 5, White);
                    }
                }
                Oval(x, y + 4, 1, 1, style == 7 ? Rose : Gold);
                Dot(x, y + 4, White);
            }
            else if (style == 8)
            {
                Bar(x - 4, y, hip + 4, bottom - 3, shade, 1);
                Bar(x - 4, y, hip + 4, bottom - 3, White);
                for (int i = 1; i <= 3; i++)
                {
                    int u = x + (hip - x) * i / 4, v = y + i * 2;
                    Box(u - 3, v, 7, 1, Gold);
                    Dot(u - 2, v, Warm);
                    Dot(u + 2, v, Warm);
                }
            }
            else if (style == 9)
            {
                Bar(x - 3, y, hip - 2, bottom - 3, velvet, 1);
                Bar(x + 3, y, hip + 2, bottom - 3, velvet, 1);
                Bar(x - 4, y, hip + 2, bottom - 3, Ice);
                Bar(x + 3, y + 1, x, y + 5, shade);
                for (int i = 0; i < 3; i++) Dot(x + 3 - i, y + 2 + i, White);
                Dot(x - 3, y + 3, Gold);
            }
            else
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Bar(x + 5 * s, y, hip, bottom - 4, Ice, 1);
                    Bar(x + 4 * s, y, hip, bottom - 4, shade);
                }
                Spark(x, y + 3, 2, White);
                Dot(x, y + 4, Aqua);
            }
        }

        private void Cape(int c, int x, int y, int drift, bool shortCape)
        {
            int length = shortCape ? 21 : 16;
            int shade = Mix(c, Ink, 0.55);
            for (int side = -1; side <= 1; side += 2)
            for (int j = 0; j < length; j++)
            {
                int xx = x + side * (4 + j * 12 / length) - j * drift / length;
                int yy = y + j - (shortCape ? 10 : 0);
                int w = 2 + Round(3 * Math.Sin(Math.PI * j / length));
                Box(xx - w - 1, yy, 2 * w + 3, 2, Ink);
                Box(xx - w, yy, 2 * w + 1, 1, shade);
                Box(xx - w + 1, yy, w, 1, Mix(c, shade, j / (double)length));
                Dot(xx + side * w, yy, shortCape ? Ice : Gold);
                if (j % 6 == 4) Dot(xx + side * 2, yy, White);
            }
        }

        private void TrackLeg(int x, int y, int kneeX, int kneeY, int footX, int footY, int side, int c)
        {
            int ankleX = footX + (kneeX - footX) / 4, ankleY = footY + (kneeY - footY) / 4;
            int shade = Mix(c, Ink, 0.58);
            Bar(x, y, kneeX, kneeY, Ink, 3);
            Bar(kneeX, kneeY, ankleX, ankleY, Ink, 3);
            Bar(x, y, kneeX, kneeY, shade, 2);
            Bar(kneeX, kneeY, ankleX, ankleY, shade, 2);
            Bar(x, y, kneeX, kneeY, c, 1);
            Bar(x + 2 * side, y, kneeX + 2 * side, kneeY, White);
            Bar(kneeX + 2 * side, kneeY, ankleX + 2 * side, ankleY, White);
        }

        internal static bool FittedLegs(int style)
        {
            return style == 19 || style == 20 || style == 22 || (style >= 26 && style <= 29) ||
                style == 31 || style == 35 || (Idol.IsKao(style) && style != Idol.LaceWaltz);
        }

        private void TrouserLeg(int style, int x, int y, int kx, int ky, int fx, int fy, int side, int c)
        {
            if (Idol.IsKao(style)) KaoLeg(style, x, y, kx, ky, side, c);
            else if (style >= 30) PrismLeg(style, x, y, kx, ky, fx, fy, side, c);
            else if (style >= 26) NoirLeg(style, x, y, kx, ky, fx, fy, side, c);
            else RemixLeg(style, x, y, kx, ky, fx, fy, side, c);
        }

        private void TailorBottom(int style, int x, int y, int c, HemMotion motion)
        {
            if (Idol.IsKao(style))
            {
                KaoBottom(style, x, y, c, motion);
                return;
            }
            if (style >= 30)
            {
                PrismBottom(style, x, y, c, motion);
                return;
            }
            if (style >= 24)
            {
                NoirBottom(style, x, y, c, motion);
                return;
            }
            if (style >= 18)
            {
                RemixBottom(style, x, y, c, motion);
                return;
            }
            int shade = Mix(c, Ink, 0.49);
            int trim = style == 10 || style == 6 ? Ice : Gold;
            if (style == 3)
            {
                Box(x - 5, y, 11, 4, shade);
                Box(x - 4, y, 9, 2, c);
                Dot(x, y + 3, Ink);
            }
            else if (style == 6 || style == 9)
            {
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i <= 6; i++)
                {
                    int u = x + side * (3 + i / 4) - Round(motion.Swing * i * 0.22);
                    Box(u - 3, y + i, 7, 2, Ink);
                    Box(u - 2, y + i, 5, 1, i == 6 ? trim : style == 6 ? c : shade);
                    if (style == 6)
                    {
                        Dot(u + 2 * side, y + i, i % 2 == 0 ? Ink : White);
                        Dot(u + side, y + i, i % 2 != 0 ? Ink : White);
                    }
                    else Dot(u + side, y + i, c);
                }
                if (style == 9)
                {
                    for (int i = 0; i <= 10; i++) Dot(x + i, y + 1 + i * (10 - i) / 5, i % 2 == 0 ? Ice : Steel);
                    Bar(x - 7, y + 1, x - 10, y + 8, c, 1);
                    Dot(x - 10, y + 8, White);
                }
            }
            else Skirt(style, x, y, c, motion);
            Box(x - 5, y - 2, 11, 3, Ink);
            Box(x - 5, y - 1, 11, 1, style == 3 ? White : trim);
            if (style == 3 || style == 6 || style == 9)
            {
                Box(x - 1, y - 2, 3, 3, shade);
                Dot(x, y - 1, White);
            }
            else
            {
                Oval(x - 3, y - 1, 2, 2, shade);
                Oval(x + 1, y - 1, 2, 2, shade);
                Box(x - 4, y - 2, 7, 2, c);
                Spark(x - 1, y - 1, 1, trim);
            }
        }

        private void StageShoe(int style, int kneeX, int kneeY, int x, int y, int toe, int toeY, int c)
        {
            int tip = x + toe, shade = Mix(c, Ink, 0.47);
            if (style == 3)
            {
                // Slouched leg warmers with contrast ribbing.
                Bar(kneeX, kneeY, x, y - 2, Ink, 3);
                Bar(kneeX, kneeY, x, y - 2, White, 2);
                for (int i = 0; i < 4; i++)
                {
                    int u = kneeX + (x - kneeX) * i / 4;
                    int v = kneeY + (y - 2 - kneeY) * i / 4;
                    Box(u - 2, v, 5, 1, i == 0 ? c : Mix(c, White, 0.57));
                }
            }
            else if (style == 4)
            {
                Bar(kneeX, kneeY, x, y, White, 1);
                Box(kneeX - 1, kneeY, 3, 1, shade);
                Box(x - 2, y - 3, 5, 1, c);
                Dot(x + toe * 2, y - 3, Gold);
            }
            else
            {
                Bar(kneeX, kneeY, x, y, Ink, 2);
                Bar(kneeX, kneeY, x, y, shade, 1);
                for (int i = 0; i <= 3; i++)
                {
                    int u = kneeX + (x - kneeX) * i / 4;
                    int v = kneeY + (y - kneeY) * i / 4;
                    Box(u - 1, v, 3, 1, c);
                    Dot(u + (i % 2 == 0 ? 1 : -1), v, White);
                }
            }
            Box(tip - 3, toeY - 1, 7, 4, Ink);
            Box(tip - 2, toeY, 5, 1, c);
            Box(tip - 2, toeY + 1, 5, 1, style == 3 ? White : shade);
            Dot(tip + 2 * toe, toeY, White);
        }
    }
}
