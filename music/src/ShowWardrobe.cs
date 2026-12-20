namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void ShowSleeve(int style, int x, int y, int ex, int ey, int tx, int ty, int c, int shade, int light)
        {
            int dir = x < ex ? 1 : -1;
            if (style == 12)
            {
                // Puffed, candy-striped cap and a folded cuff.
                Oval(x, y, 4, 4, Ink);
                Oval(x, y, 3, 3, White);
                Box(x - 1, y - 3, 2, 6, c);
                Box(x + dir * 2, y - 2, 1, 5, light);
                Box(x - 2, y + 2, 5, 2, c);
                Bar(ex, ey, tx, ty, White);
                Oval((ex + tx * 2) / 3, (ey + ty * 2) / 3, 2, 2, c);
                return;
            }
            if (style == 16)
            {
                // Split, hanging sleeves with a crescent border and flowers.
                Bar(x, y, ex, ey, Ink, 3);
                Bar(x, y, ex, ey, c, 2);
                for (int k = 0; k <= 8; k++)
                {
                    int drop = 10 - (k - 4) * (k - 4) / 4;
                    int u = ex + k - 4;
                    Box(u, ey + 1, 1, drop + 1, Ink);
                    if (k == 0 || k == 8) continue;
                    Box(u, ey + 1, 1, drop - 1, k < 4 ? shade : c);
                    Dot(u, ey + drop - 1, Gold);
                    Dot(u, ey + drop - 2, light);
                }
                Spark(ex - 1, ey + 3, 1, White);
                Dot(ex + 2, ey + 6, Rose);
                Bar(ex, ey, tx, ty, light, 1);
                return;
            }
            if (style == 17)
            {
                // Pointed facets sit on the shoulder, regardless of arm angle.
                for (int i = 0; i < 3; i++)
                {
                    int tip = x + dir * (6 - i);
                    Bar(x, y + 2, tip, y - 4 + i * 3, Ink, 1);
                    Bar(x, y + 2, tip, y - 4 + i * 3, i == 1 ? White : Ice);
                }
                Bar(ex, ey, tx, ty, White, 1);
                Spark(ex, ey, 1, Ice);
                return;
            }
            Bar(x, y, ex, ey, Ink, 3);
            Bar(x, y, ex, ey, shade, 2);
            Bar(ex, ey, tx, ty, Ink, 2);
            Bar(ex, ey, tx, ty, style == 14 ? White : shade, 1);
            if (style == 14)
            {
                Bar(x, y, ex, ey, c, 1);
                Bar(x - 1, y - 1, ex - 1, ey - 1, White);
                Dot(x + 1, y, Gold);
                Oval(ex, ey, 2, 2, c);
                Box(ex - 1, ey, 3, 1, light);
            }
            else if (style == 13)
            {
                Bar(x, y, ex, ey, c);
                Box(x - 3, y, 7, 2, Gold);
                Box(x - 2, y, 5, 1, c);
                Bar((ex + x) / 2, (ey + y) / 2, ex, ey, shade, 2);
                Dot(ex, ey, Gold);
                Dot(tx - dir * 2, ty, Ice);
            }
            else
            {
                Bar(x, y, ex, ey, Aqua);
                Bar(ex, ey, tx, ty, c);
                Box(x - 2, y - 2, 5, 4, Ink);
                Box(x - 1, y - 1, 3, 2, Ice);
                Box(ex - 2, ey - 1, 5, 3, c);
                Box(ex - 1, ey - 1, 3, 1, Aqua);
            }
        }

        private void ShowTop(int style, int x, int y, int hip, int bottom, int c, int light, int shade, int velvet)
        {
            if (style == 12)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(x + side * 3, y, hip + side * 2, bottom - 3, White, 1);
                    Bar(x + side * 3, y, hip + side * 2, bottom - 3, light);
                    Oval(x + side * 2, y + 3, 3, 2, shade);
                    Oval(x + side * 2, y + 3, 2, 1, c);
                    Dot(x + side * 3, y + 2, White);
                }
                Spark(x, y + 3, 1, Gold);
                Box(hip - 4, bottom - 4, 9, 2, White);
                Dot(hip, bottom - 4, c);
            }
            else if (style == 13)
            {
                // Short tailed bolero with two lapels and gold chains.
                for (int i = 0; i <= 8; i++)
                {
                    int u = x + (hip - x) * i / 9;
                    Box(u - 4, y + i, 9, 1, velvet);
                    int w = i < 5 ? 4 - i / 2 : 3;
                    Box(u - w + 1, y + i, 2 * w - 1, 1, i < 4 ? White : c);
                    if (i < 6) { Dot(u - w, y + i, c); Dot(u + w, y + i, c); }
                    if (i == 5 || i == 7) { Dot(u - 3, y + i, Gold); Dot(u + 3, y + i, Gold); }
                }
                Box(x - 2, y + 1, 5, 2, Rose);
                Dot(x, y + 1, Gold);
                Box(hip - 4, bottom - 4, 9, 2, velvet);
                Box(hip - 4, bottom - 3, 9, 1, Gold);
            }
            else if (style == 14)
            {
                Bar(x, y, hip, bottom - 2, White, 1);
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(x + 5 * side, y, x + side, y + 5, shade, 1);
                    Bar(x + 5 * side, y, x + side, y + 5, White);
                    Bar(x + 4 * side, y + 2, x + side, y + 6, Gold);
                }
                Bar(x, y, hip, bottom - 3, shade);
                Box(x + 2, y + 3, 2, 2, Rose);
                Box(hip - 4, bottom - 4, 9, 2, White);
                Box(hip - 3, bottom - 4, 7, 1, c);
            }
            else if (style == 15)
            {
                Bar(x, y, hip, bottom - 3, velvet, 3);
                Bar(x + 3, y, hip - 2, bottom - 3, Aqua, 1);
                Bar(x + 3, y, hip - 2, bottom - 3, c);
                Box(x - 4, y - 1, 4, 3, c);
                Box(x - 4, y - 1, 4, 1, Ice);
                Box(hip - 4, bottom - 4, 9, 2, Ink);
                for (int j = -3; j <= 3; j += 2) Dot(hip + j, bottom - 4, j < 0 ? Ice : Aqua);
            }
            else if (style == 16)
            {
                Bar(x - 4, y, hip + 3, bottom - 3, White, 1);
                Bar(x + 4, y, hip - 4, bottom - 2, shade, 2);
                Bar(x + 4, y, hip - 4, bottom - 2, White);
                Bar(x + 3, y, hip - 5, bottom - 2, Gold);
                Box(hip - 5, bottom - 5, 11, 4, shade);
                Box(hip - 5, bottom - 4, 11, 2, Rose);
                Box(hip - 5, bottom - 4, 11, 1, Gold);
                Spark(hip + 3, bottom - 3, 2, light);
            }
            else
            {
                // A fur collar and a diamond inset above the skirt.
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        int u = x + side * (5 - i * 2);
                        Oval(u, y + i, 2, 2, Ice);
                        Oval(u, y - 1 + i, 2, 1, White);
                    }
                    Bar(x + side * 3, y + 3, hip, bottom - 2, shade, 1);
                    Bar(x + side * 3, y + 3, hip, bottom - 2, Ice);
                }
                Spark(x, y + 4, 2, White);
                Dot(x, y + 4, c);
            }
        }
    }
}
