using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // One silhouette and an independently selectable cut across the forehead.
        // The 15 columns of each profile end relative to the eye line.
        private static readonly int[] AutoFringe = { 1, 1, 1, 1, 4, 6, 3, 4, 5, 6, 7, 2, 5, 3, 4, 2, 3 };
        private static readonly int[][] Bangs = {
            new[] { 0,-2,-1,-1,-1,-1,-1,-2,-1,-1,-1,-1,-1,-2,3 },
            new[] {-4,-3,-3,-3,-2,-2,-1, 0, 1, 3, 2, 1, 0, 2,4 },
            new[] { 1, 0,-1,-2,-2,-3,-4,-5,-4,-3,-2,-2,-1, 0,3 },
            new[] {-2,-3,-2,-1,-2,-4,-3,-1,-2,-4,-3,-1, 0,-1,2 },
            new[] {-1,-2,-2,-3,-3,-2,-1, 0,-1,-2,-3,-3,-2, 0,3 },
            new[] {-3,-3,-2,-3,-2,-3,-2,-1, 0, 3, 4, 3, 2, 0,3 }
        };
        // Outer locks on each side, measured outwards from the crown. The
        // shorter points on the pixie cut sweep up, the longer ones fall.
        private static readonly int[] PixieEdge = { 7, 10, 12, 11, 10, 10, 13, 12, 11, 10, 9, 8 };
        private static readonly int[] WolfEdge = { 7, 8, 9, 10, 10, 11, 13, 12, 11, 10, 11, 12, 14,
            13, 11, 10, 11, 12, 13, 14, 12, 10, 9, 7 };
        // Half widths from the crown to the nape, waist or curled ends.
        private static readonly int[] BobEdge = { 4, 6, 8, 9, 10, 10, 11, 11, 11, 11, 11, 11,
            11, 11, 10, 10, 9, 8, 6 };
        private static readonly int[] GlassEdge = { 3, 6, 7, 8, 9, 9, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 11, 11, 11, 11, 11, 11, 11, 12, 12, 12, 12, 12, 12, 12, 12, 12, 12, 10, 6 };
        private static readonly int[] PermEdge = { 4, 6, 8, 9, 10, 11, 11, 11, 11, 11, 11, 11,
            12, 13, 13, 13, 12, 12, 13, 14, 14, 13, 12, 11, 9, 7 };
        private static readonly int[] PermSweep = { -3, -4, -4, -5, -5, -4, -4, -3, -3, -2, -2, -1, -1, 0, 3 };

        internal static int AutomaticShine(Idol star) { return Mix(Idol.HairColors[star.Hair], Ice, 0.42); }

        private static int HairShine(Idol star, int hair, double amount)
        {
            return star.Highlight < 0 ? Mix(hair, Ice, amount) : Idol.HairColors[star.Highlight];
        }

        // Foreground locks hang over the face, under glasses and headwear.
        private void TempleLocks(int style, int x, int y, int hair, int shade, int shine, int direction)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                if (style == 15)
                {
                    int u = x + 8 * side;
                    Box(u - 1, y - 3, 3, 11, hair);
                    Box(u - side, y - 2, 1, 11, shade);
                    Box(u, y - 2, 1, 3, shine);
                    Dot(u, y + 6, shine);
                    continue;
                }
                // Pointed locks at the jaw or a softer bend into the first curl.
                bool bob = style == 14;
                int end = !bob ? 6 : side == direction ? 8 : 10;
                for (int i = -4; i <= end; i++)
                {
                    int bend = bob ? -Math.Max(0, i - 5) / 2 : Math.Max(0, i - 2) / 2;
                    int u = x + side * (Math.Min(9, i + 11) + bend);
                    Dot(u - side, y + i, bob && i >= 7 ? Ink : shade);
                    Dot(u + side, y + i, i < -1 || i > 3 ? shade : hair);
                    Dot(u, y + i, i == -2 || i == -1 || (!bob && i == 5) ? shine : hair);
                }
            }
        }

        // A few broad locks stay visible under hats and against very dark hair.
        private void FaceLocks(Idol star, int fringe, int x, int y, int tilt,
            int hair, int shade, int shine, int direction)
        {
            if (star.Style >= 14)
                TempleLocks(star.Style, x, y, hair, shade, shine, direction);
            else if (star.Style == 11 || fringe == 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int u = x + side * 8;
                    Box(u - 1, y - 3, 3, 12, Ink);
                    Box(u - 1, y - 3, 2, 11, shade);
                    Box(u - 1, y - 3, 1, 10, hair);
                    Box(u - 1, y - 2, 1, 4, shine);
                    Dot(u, y + 6, shine);
                }
            }
            if (fringe == 4 || fringe == 6)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(x + side, y - 7, x + 3 * side, y - 5, shade);
                    Bar(x + 3 * side, y - 5, x + 5 * side, y - 5, shine);
                }
                if (fringe == 6)
                {
                    Bar(x - 1, y - 5, x + 1, y - 3, hair);
                    Dot(x, y - 3, shine);
                    Dot(x, y - 2, shine);
                }
            }
            if (star.Style == 15 && fringe == 2)
            {
                // Reflections run across the whole blunt fringe in one band.
                Box(x - 6, y - 4 + tilt / 2, 5, 1, shine);
                Box(x, y - 4 + tilt / 2, 6, 1, shine);
                Dot(x + 4, y - 5 + tilt / 2, Ice);
            }
            else if (fringe == 7 || fringe == 3 || (star.Highlight >= 0 && star.Style != 14))
            {
                int d = -direction;
                Bar(x - d, y - 7, x + d * 4, y - 3 + tilt / 2, shine);
                Bar(x, y - 7, x + d * 4, y - 4 + tilt / 2, shine);
                if (fringe == 7 || fringe == 3)
                    Bar(x + 4 * d, y - 3, x + 3 * d, y + tilt - (star.Style == 16 ? 2 : 0), shine);
                Dot(x + 5 * d, y - 2, shade);
            }
        }

        // The ears and tail use the same hair dye but have their own switches.
        private void HorseEars(int x, int y, int shift, int hair, int shine)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + side * 8, v = y - 6;
                int tip = u + side * 2 + Math.Sign(shift);
                for (int i = 0; i <= 10; i++)
                {
                    int center = u + Round(i * (tip - u) / 10.0);
                    int half = i == 10 ? 0 : i > 7 ? 1 : 2;
                    Box(center - half, v - i, 2 * half + 1, 1, Ink);
                    if (half == 0) continue;
                    Box(center - half + 1, v - i, 2 * half - 1, 1, hair);
                    if (i > 0 && i < 7) Dot(center, v - i, Mix(Rose, Warm, 0.64));
                    if (i > 3 && i < 8) Dot(center - side, v - i, shine);
                }
            }
        }

        private void HorseTail(int x, int y, int swing, int side, int hair, int shine)
        {
            int shade = Mix(hair, Ink, 0.44);
            for (int i = 0; i < 19; i++)
            {
                double t = i / 18.0;
                int arc = Round(4 + 17 * (1 - (1 - t) * (1 - t)) + 3 * Math.Sin(6 * t));
                int xx = x + side * arc + Round(t * swing);
                int half = Round(1 + 3 * Math.Sin(t * Math.PI));
                HairBand(xx, y + i - 2, half, hair, shade, shine, side);
            }
        }

        // Layer strips in the direction of growth. The outline extends one
        // row beneath the section, leaving a dark edge at the tips.
        private void HairBand(int x, int y, int half, int hair, int shade, int shine, int side)
        {
            Box(x - half - 1, y, 2 * half + 3, 2, Ink);
            Box(x - half, y, 2 * half + 1, 1, shade);
            Box(x - half + 1, y, 2 * half - 1, 1, hair);
            if (half > 1) Dot(x + side * (half - 1), y, shine);
        }

        private void Coil(int x, int y, int r, int hair, int shade, int shine)
        {
            Oval(x, y, r + 1, r + 1, Ink);
            Oval(x, y, r, r, shade);
            Oval(x - 1, y - 1, r - 1, r - 1, hair);
            Box(x - r + 1, y - r + 2, r, 1, shine);
            Dot(x + 1, y - r + 1, shine);
            Bar(x - 1, y + 1, x + 2, y - 1, shade);
            Dot(x + r - 1, y + 2, shine);
        }

        private void FeatheredCut(int x, int y, int side, bool pixie, int drift, int hair, int shade, int shine)
        {
            var edge = pixie ? PixieEdge : WolfEdge;
            for (int row = 0; row < edge.Length; row++)
            {
                int dx = pixie ? 0 : row * drift / edge.Length;
                int tip = edge[row];
                int inner = pixie ? 4 : 4 + row / 14;
                int v = y - 6 + row;
                for (int i = inner; i <= tip; i++)
                {
                    int color = i == tip || row == edge.Length - 1 ? Ink :
                        i == tip - 1 || i + row % 3 == 9 ? shade :
                        (row == 6 || row == 12 || row == 19) && i >= 8 ? shine : hair;
                    Dot(x + side * i + dx, v, color);
                }
            }
        }

        private void StyledHair(int style, int x, int y, int swing, int bow, int hair, int shade, int shine, int tie)
        {
            int drift = Math.Max(-5, Math.Min(5, swing));
            if (style >= 14)
            {
                SmoothCut(style, x, y, drift, bow, hair, shade, shine);
                return;
            }
            if (style == 4 || style == 13)
            {
                int length = (style == 13 ? 33 : 29) - bow;
                // A single high tail or a series of round tied sections.
                for (int j = 0; j < length; j++)
                {
                    double t = j / (double)length;
                    int u = x + 7 + Round(7 * Math.Sin(3.6 * t) + 11 * t * t + drift * t);
                    int half = 1 + Round(4 * (1 - t * t));
                    if (style == 13) half = 1 + Round((4 - j / 13) * Math.Abs(Math.Sin(Math.PI * j / 8)));
                    int v = y - 11 + j;
                    HairBand(u, v, half, hair, shade, shine, 1);
                    if (j == 0) Box(u - half, v - 1, 2 * half, 1, Ink);
                    if (style == 13 && j % 8 == 0 && j < length - 1)
                    {
                        Box(u - half, v, 2 * half + 1, 1, tie);
                        Dot(u - 1, v, Gold);
                    }
                    if (j == 5 || (style == 13 && j % 8 == 3)) Box(u - 1, v, 3, 1, shine);
                }
                Bar(x + 3, y - 8, x + 6, y - 11, Ink, 1);
                Bar(x + 3, y - 8, x + 6, y - 11, tie);
                return;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (style == 5)
                {
                    Coil(x + side * 9, y - 7, 4, hair, shade, shine);
                    Bar(x + side * 8, y - 3, x + side * 12, y - 5, tie);
                    Dot(x + 11 * side, y - 4, Gold);
                }
                else if (style == 6)
                {
                    int u = x, v = y;
                    for (int i = 0; i < 6; i++)
                    {
                        int weave = (i & 1) == 0 ? 1 : -1;
                        u = x + (9 + weave + Math.Min(4, i * 2)) * side + i * drift / 5;
                        v = y + 3 + i * 3 - i * bow / 5;
                        Oval(u, v, 3, 3, Ink);
                        Oval(u, v, 2, 2, shade);
                        Bar(u + weave * side, v - 1, u, v, hair, 1);
                        Bar(u - weave * side, v + 1, u + weave * side, v - 1, shine);
                    }
                    Bar(u, v + 2, u + side, v + 6, Ink, 1);
                    Bar(u, v + 2, u + side, v + 6, hair);
                    Box(u - 3, v, 7, 3, Ink);
                    Box(u - 2, v, 5, 2, tie);
                    Dot(u, v, Gold);
                }
                else if (style == 7)
                {
                    for (int j = 0; j < 23 - bow; j++)
                    {
                        int u = x + side * (11 + Round(1.6 * Math.Sin(j * 0.84))) + j * drift / 23;
                        int v = y - 3 + j;
                        int half = 4 - j / 8;
                        HairBand(u, v, half, hair, shade, shine, side);
                        for (int i = -half + 1; i < half; i++)
                        {
                            int line = (j + side * i / 2 + 7) % 7;
                            if (line == 2) Dot(u + i, v, shine);
                            if (line >= 5) Dot(u + i, v, shade);
                        }
                    }
                }
                else if (style == 8 || style == 10)
                    FeatheredCut(x, y, side, style == 8, drift, hair, shade, shine);
                else if (style == 12)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        int u = x + side * (12 + Round(Math.Sin(j * 1.8) * 3)) + drift * j / 5;
                        int v = y + j * 3 - 2;
                        Coil(u, v, 4 - j / 4, hair, shade, shine);
                    }
                    Oval(x + side * 8, y - 4, 2, 2, tie);
                }
                else
                {
                    bool wave = style == 9;
                    int length = (wave ? 30 : 25) - bow;
                    for (int j = 0; j < length; j++)
                    {
                        double t = j / (double)length;
                        int u = x + side * (5 + Round((wave ? 10 : 5) * t + (wave ? 2.5 * Math.Sin(j * 0.52) : 0)))
                            + Round(t * drift);
                        int half = wave ? 5 - Round(4 * t * t * t * t) : t > 0.72 ? 3 : 4;
                        int v = y - 2 + j;
                        HairBand(u, v, half, hair, shade, shine, side);
                        if (j % 13 == 4 && wave) Box(u - 2, v, 5, 1, shine);
                        if (half >= 3) Dot(u, v, shade);
                        if (!wave && j == length - 3) Box(u - 4, v, 9, 1, shine);
                    }
                }
            }
        }

        // Keep the upper silhouette still. The lower sections follow the
        // dancer's movement and shorten as she bows toward the audience.
        private void SmoothCut(int style, int x, int y, int drift, int bow, int hair, int shade, int shine, bool back = false)
        {
            bool waves = style == 16, bob = style == 14;
            var edge = bob ? BobEdge : waves ? PermEdge : GlassEdge;
            int end = edge.Length - 1 - (bob ? 0 : bow);
            int glint = Mix(hair, shine, .48);
            for (int row = 0; row <= end; row++)
            {
                int r = row * (edge.Length - 1) / end;
                int w = edge[r], v = y - 9 + row;
                int u = x + Round(Math.Max(0, row - 8) * drift / 25.0);
                Box(u - w, v, 2 * w + 1, 2, Ink);
                Box(u - w + 1, v, 2 * w - 1, 1, shade);
                Box(u - w + 2, v, 2 * w - 4, 1, hair);
                if (back)
                {
                    if (r == 4) Box(u - 5, v, 3, 1, Ice);
                    if (r == 5) Box(u - 6, v, 9, 1, shine);
                    if (r == 6) Box(u + 4, v, 3, 1, shine);
                    if (r > 9)
                    {
                        Dot(u - 4, v, glint);
                        Dot(u + 2, v, shade);
                    }
                    if (r == 23 && !waves) Box(u - 5, v, 8, 1, glint);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    int tip = u + w * side;
                    if (waves)
                    {
                        // Broad S bends with a darker undercurl at each roll.
                        int turn = (r + 2) % 7;
                        int lockX = tip - side * (3 + Math.Abs(turn - 3));
                        Dot(lockX, v, shade);
                        Dot(tip - 2 * side, v, turn <= 2 ? glint : shade);
                        if (turn == 2) Box(u + side * (w - 3) - 1, v, 3, 1, shine);
                        if (turn == 5) Dot(lockX - side, v, glint);
                    }
                    else
                    {
                        Dot(tip - 2 * side, v, r < 7 || r == 27 ? shine : glint);
                        if (r > 12) Dot(tip - 4 * side, v, shade);
                        if (r == 8 || r == 23 || r == 29)
                            Box(u + side * (w - 3) - 1, v, 3, 1, shine);
                    }
                }
            }
        }
    }
}
