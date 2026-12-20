namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void StageHat(int style, int x, int y, int c, int shade, int shine, int side)
        {
            if (style == 4)
            {
                // Knitted cap with a ribbed cuff and a bobble.
                Oval(x, y - 8, 9, 6, Ink);
                Oval(x, y - 8, 8, 5, shade);
                Oval(x - 1, y - 9, 7, 4, c);
                Box(x - 4, y - 11, 5, 1, shine);
                Box(x - 9, y - 8, 19, 4, Ink);
                Box(x - 8, y - 7, 17, 2, c);
                for (int i = -8; i < 9; i += 2) Box(x + i, y - 7, 1, 2, shine);
                Oval(x, y - 14, 3, 3, Ink);
                Oval(x, y - 14, 2, 2, White);
                Box(x - 6, y - 7, 3, 2, White);
            }
            else if (style == 5)
            {
                // White crown, dyed visor and double gold braid.
                x -= side;
                Oval(x, y - 10, 10, 4, Ink);
                Oval(x, y - 10, 9, 3, White);
                Box(x - 8, y - 10, 17, 5, Ink);
                Box(x - 7, y - 9, 15, 3, c);
                Box(x - 7, y - 7, 15, 1, Gold);
                Box(x - 7, y - 8, 15, 1, shade);
                if (side > 0) return;
                Box(x - 11, y - 6, 16, 2, Ink);
                Box(x - 10, y - 6, 14, 1, c);
                Oval(x - 2, y - 10, 2, 2, Ink);
                Spark(x - 2, y - 10, 1, Gold);
            }
            else if (style == 6)
            {
                // A scalloped lace band follows the arc of the hairline.
                x -= 2 * side;
                for (int i = -3; i <= 3; i++)
                {
                    int u = x + 3 * i, v = y - 11 + i * i / 2;
                    Oval(u, v, 3, 3, Ink);
                    Oval(u, v, 2, 2, White);
                    Box(u - 1, v + 1, 3, 2, shine);
                }
                for (int i = -3; i < 3; i++)
                    Bar(x + 3 * i, y - 9 + i * i / 2,
                        x + 3 * i + 3, y - 9 + (i + 1) * (i + 1) / 2, c, 1);
                for (int s = -1; s <= 1; s += 2)
                {
                    int u = x + s * 10;
                    Box(u - 1, y - 7, 3, 9, shade);
                    Box(u, y - 7, 1, 8, c);
                    Dot(u, y - 2, shine);
                }
            }
            else
            {
                // Marching band shako with a feather and a badge.
                x += 2 * side;
                Box(x - 6, y - 15, 13, 9, Ink);
                Box(x - 5, y - 14, 11, 7, shade);
                Box(x - 4, y - 14, 8, 7, c);
                Box(x - 5, y - 14, 11, 1, Gold);
                Box(x - 5, y - 9, 11, 1, Gold);
                if (side < 0)
                {
                    Box(x - 8, y - 7, 13, 2, Ink);
                    Box(x - 6, y - 7, 10, 1, shine);
                    Spark(x - 1, y - 11, 1, Gold);
                }
                Bar(x + 4 * side, y - 11, x + 9 * side, y - 16, Ink, 1);
                Bar(x + 4 * side, y - 11, x + 9 * side, y - 16, White);
                Bar(x + 5 * side, y - 10, x + 9 * side, y - 14, Ice);
            }
        }

        private void Glasses(Idol star, int x, int y, bool hearts)
        {
            int frameColor = star.AccessoryColor >= 0 ? Idol.Fabrics[star.AccessoryColor] :
                hearts ? Rose : star.Accessory == 23 ? Gold : 0x39264b;
            int edge = Mix(frameColor, Ink, 0.37);
            Box(x - 2, y + 1, 5, 1, edge);
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + 3 * side;
                if (star.Accessory == 23)
                {
                    // Black teardrop lenses with a fine double bridge.
                    Box(x - 2, y - 1, 5, 1, frameColor);
                    Box(u - 2, y - 1, 5, 5, Ink);
                    Box(u - 1, y + 3, 3, 2, Ink);
                    Box(u - 2, y - 1, 5, 1, frameColor);
                    Box(u - 1, y + 2, 3, 2, edge);
                    Bar(u - 1, y + 2, u + 1, y, Mix(frameColor, Ice, .48));
                    Dot(u + 1, y, White);
                }
                else if (hearts)
                {
                    Box(u - 2, y - 1, 5, 4, Ink);
                    Box(u - 2, y, 5, 2, frameColor);
                    Box(u - 1, y + 2, 3, 2, edge);
                    Box(u - 1, y + 2, 3, 1, frameColor);
                    Dot(u, y + 3, frameColor);
                    Dot(u - 1, y - 1, frameColor);
                    Dot(u + 1, y - 1, frameColor);
                    Dot(u, y, Ink);
                    Dot(u - 1, y, White);
                    Dot(u + 1, y + 1, Mix(frameColor, White, 0.45));
                }
                else
                {
                    Box(u - 2, y - 1, 5, 1, frameColor);
                    Box(u - 2, y, 1, 4, edge);
                    Box(u + 2, y, 1, 4, edge);
                    Box(u - 1, y + 4, 3, 1, frameColor);
                    Dot(u - 1, y - 1, White);
                }
                Box(u + side * 3 - 1, y, 3, 1, frameColor);
            }
        }

        private void Headband(int style, int x, int y, int front, int drift, int dye, bool dyed, bool hat)
        {
            int color = dyed ? dye : style == 13 ? Rose : style == 14 ? 0x70479b : Ice;
            int shade = Mix(color, Ink, .55), shine = Mix(color, White, .58);
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + side * (hat ? 8 : 6), v = y - (hat ? style == 18 ? 9 : 10 : 7);
                if (style == 13)
                {
                    // A soft folded tip on the leading ear. Only the free
                    // end bends during a turn, keeping the base on the band.
                    bool floppy = side == front;
                    int height = (floppy ? 11 : 13) - (hat ? 2 : 0);
                    int tip = u + side * 2 + drift / 3;
                    int edge = front < 0 ? shine : White;
                    Bar(u, v, tip, v - height + 4, Ink, 3);
                    Oval(tip, v - height + 3, 3, 4, Ink);
                    Bar(u, v, tip, v - height + 4, edge, 2);
                    Oval(tip, v - height + 3, 2, 3, edge);
                    Bar(u, v, tip, v - height + 3, color, 1);
                    Bar(u - side, v - 1, tip - side, v - height + 3, shine);
                    if (floppy)
                    {
                        Bar(tip + 2 * side, v - height + 2, tip + side * 4, v - height + 5, Ink, 2);
                        Bar(tip, v - height + 1, tip + side * 4, v - height + 5, edge, 1);
                        Bar(tip + side, v - height + 1, tip + side * 4, v - height + 5, shine);
                    }
                    Oval(u, v + 1, 3, 2, Ink);
                    Oval(u, v, 2, 2, color);
                    Dot(u - 1, v - 1, White);
                    Dot(u, v + 1, shade);
                }
                else if (style == 14)
                {
                    for (int j = 0; j <= 8; j++)
                    {
                        int w = j + j / 4, cy = v - 8 + j;
                        int outer = u + 4 * side;
                        int left = side < 0 ? outer : outer - w;
                        Box(left - 1, cy, w + 3, 1, Ink);
                        Box(left, cy, w + 1, 1, j == 8 ? shade : color);
                        if (j < 4) Dot(outer, cy, shine);
                        if (j >= 3 && front > 0 && j < 8)
                            Box(left + 2, cy, w - 3, 1, Mix(color, 0xff9cab, .75));
                        if (j == 6) Dot(outer - side * 3, cy, White);
                    }
                    if (side == front)
                    {
                        Box(u - 2, v, 5, 2, Gold);
                        Dot(u - 1, v, White);
                    }
                }
                else
                {
                    // A small gold ferrule ties each fork to the circlet.
                    for (int pass = 0; pass < 2; pass++)
                    {
                        int a = pass == 0 ? Ink : color, b = pass == 0 ? Ink : shine;
                        int r = 1 - pass;
                        Bar(u, v, u + 6 * side, v - 6, a, r);
                        Bar(u + 6 * side, v - 6, u + 7 * side, v - 11, b, r);
                        Bar(u + 3 * side, v - 3, u + 2 * side, v - 9, b, r);
                        Bar(u + 5 * side, v - 5, u + 10 * side, v - 6, a, r);
                        Bar(u + 10 * side, v - 6, u + 12 * side, v - 9, b, r);
                    }
                    Spark(u + 7 * side, v - 11, 1, White);
                    Bar(u - side, v, u + 2 * side, v + 1, Gold, 1);
                    Spark(u, v, 1, color);
                }
            }
        }

        private void Visor(Idol star, int x, int y)
        {
            int c = star.AccessoryColor >= 0 ? Idol.Fabrics[star.AccessoryColor] : Aqua;
            Box(x - 8, y - 1, 17, 5, Ink);
            Box(x - 6, y - 2, 13, 7, Ink);
            Box(x - 7, y, 15, 3, Mix(c, Ink, .78));
            Box(x - 6, y - 1, 13, 1, c);
            Box(x - 5, y + 3, 11, 1, Mix(c, Ink, .45));
            for (int i = -5; i <= 5; i += 2)
                Box(x + i, y + (i % 3 == 0 ? 0 : 1), 1, 2, c);
            Bar(x - 6, y + 1, x - 4, y - 1, White);
            Dot(x + 5, y + 1, White);
        }

        private void ExtraClip(int style, int u, int v, int side, int c, bool dyed)
        {
            int shine = dyed ? Mix(c, White, 0.6) : Ice;
            if (style == 22)
            {
                // A curved row of three pearls pinned along the temple.
                for (int i = -1; i <= 1; i++)
                {
                    int x = u + side * (i - i * i), y = v + i * 3;
                    Oval(x, y, 2, 2, Ink);
                    Oval(x, y, 1, 1, c);
                    Dot(x, y - 1, White);
                    Dot(x, y, shine);
                }
                return;
            }
            if (style == 23) return;
            if (style >= 19)
            {
                RemixClip(style, u, v, side, dyed ? c : Ice);
                return;
            }
            if (style == 8)
            {
                for (int i = 0; i < 3; i++)
                {
                    int x = u + (9 - i * 2) * side, y = v - 6 + i * 4;
                    Bar(u + side, v + i, x, y, Ink, 1);
                    Bar(u + side, v + i, x, y, dyed ? c : White);
                    Bar(u + side, v + i + 1, x - 2 * side, y + 1, shine);
                }
                Spark(u, v, 2, Gold);
            }
            else if (style == 9)
            {
                int mark = dyed ? c : 0xed3643;
                u += 2 * side;
                Oval(u, v, 5, 5, Ink);
                Oval(u, v, 4, 4, White);
                for (int s = -1; s <= 1; s += 2)
                {
                    int x = u + 3 * s;
                    Box(x - 1, v - 6, 3, 4, Ink);
                    Box(x, v - 5, 1, 3, mark);
                    Dot(x - s, v - 1, Ink);
                    Dot(x, v - 2, Ink);
                    Box(x - 1, v + 1, 2, 1, mark);
                }
                Spark(u, v - 3, 1, mark);
                Dot(u, v + 2, Ink);
                Bar(u + 4 * side, v + 1, u + 4 * side, v + 7, mark);
                Dot(u + 4 * side, v + 6, Gold);
            }
            else if (style == 11)
            {
                // A pair of offset wedges keeps the bolt legible at 1x.
                for (int i = -5; i <= 5; i++)
                {
                    int left = i <= 0 ? -3 - i / 2 : -i / 2;
                    int right = i >= 0 ? 3 - i : 1 - i / 2;
                    int start = u + (side < 0 ? -right : left);
                    int w = right - left + 1;
                    Box(start - 1, v + i, w + 2, 2, Ink);
                    Box(start, v + i, w, 1, c);
                }
                Box(u - 2, v, 5, 1, shine);
                Dot(u + side, v - 4, White);
            }
            else if (style == 12)
            {
                Oval(u, v, 5, 5, Ink);
                Oval(u, v, 4, 4, c);
                Oval(u + 2 * side, v - 1, 3, 3, Ink);
                Spark(u + 3 * side, v - 3, 1, shine);
                Bar(u, v + 4, u, v + 10, c);
                Spark(u, v + 10, 1, White);
            }
            else if (style == 15)
            {
                if (!dyed) { c = 0xeb3346; shine = 0xff9d9b; }
                for (int s = -1; s <= 1; s += 2)
                {
                    int end = u + (4 + 2 * s) * side;
                    Bar(u, v, end, v + 9 - s, Ink, 1);
                    Bar(u, v, end, v + 9 - s, s < 0 ? c : White);
                    Dot(end, v + 8 - s, Gold);
                }
                Oval(u, v, 5, 5, Ink);
                Oval(u, v, 4, 4, c);
                for (int i = -3; i <= 3; i += 3)
                {
                    Box(u + i - 1, v - 4 + i * i / 6, 2, 2, shine);
                    Box(u + i, v + 3 - i * i / 6, 2, 1, Mix(c, Ink, .38));
                }
                Oval(u, v, 2, 2, Gold);
                Spark(u, v, 1, Warm);
            }
            else if (style == 17)
            {
                if (!dyed) { c = 0xf462d0; shine = 0xa097ff; }
                u += 2 * side;
                for (int s = -1; s <= 1; s += 2)
                {
                    int w = u + s * 4;
                    Bar(u, v, w, v - 4, Ink, 2);
                    Bar(u, v, w, v - 4, c, 1);
                    Bar(u + 2 * s, v - 1, w + s, v - 3, shine);
                    Dot(w, v - 4, White);
                    Oval(u + s * 3, v + 2, 3, 3, Ink);
                    Oval(u + s * 3, v + 2, 2, 2, shine);
                    Box(u + s * 3, v + 2, 1, 2, c);
                }
                Box(u - 1, v - 2, 3, 6, Ink);
                Box(u, v - 1, 1, 4, Gold);
                Dot(u, v - 1, White);
            }
        }
    }
}
