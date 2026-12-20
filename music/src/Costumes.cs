using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Resolve clothes for each performer. A shop card always previews
        // its own costume even when this idol currently wears her own look.
        public bool PreviewGroupCostume;
        private int wornCostume;
        private static readonly int[] CostumeColors = { 0, 0x576cff, 0xde294d, 0x42e3c4 };

        // A flying cape, a pair of ribbon tails or a translucent train. These
        // layers go behind the legs so they don't obscure steps or jumps.
        private void Train(int x, int y, int swing, double beat, bool dancing)
        {
            int baseColor = CostumeColors[wornCostume];
            int length = wornCostume == 2 ? 12 : 17;
            for (int i = 0; i < length; i++)
            {
                double t = (double)i / length;
                int u = x + Round(5 + t * (9 - swing));
                int w = Round(Math.Sin(t * Math.PI) * 5 + 2);
                int color = Mix(baseColor, wornCostume == 3 ? Lilac : Ink, t * 0.8);
                if (wornCostume == 2)
                {
                    Box(u + 3, y + i, 4, 1, Ink);
                    Box(u + 4, y + i, 2, 1, baseColor);
                    Box(u - 3, y + i, 2, 1, Gold);
                }
                else
                {
                    Box(u - w, y + i, 2 * w + 1, 1, color);
                    Dot(u + w, y + i, wornCostume == 1 ? Gold : Ice);
                    if (i % 5 == 2) Dot(u, y + i, White);
                }
            }
            if (dancing && beat % 2 < 0.72)
                Spark(x + 15 - swing, y - 3 + Round(beat % 2 * 13), 1, wornCostume == 2 ? Gold : Ice);
        }

        private void Couture(int x, int y, int hip, int bottom, int color, int skin, HemMotion motion)
        {
            int trim = wornCostume == 3 ? Ice : Gold;
            for (int j = y - 2; j < bottom; j++)
            {
                int u = x + Round((hip - x) * (j - y + 2.0) / (bottom - y + 2));
                int r = j < y + 4 ? 5 : 4;
                Box(u - r, j, 2 * r + 1, 1, Ink);
                Box(u - r + 1, j, 2 * r - 1, 1, wornCostume == 1 ? 0x272450 : color);
                Box(u - 2, j, 2, 1, wornCostume == 2 ? 0x93183c : White);
                if (j % 3 == 0) Dot(u + 2, j, trim);
            }
            Box(x - 2, y - 3, 3, 4, skin);
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + side * 5;
                Bar(u, y, x - 1, y + 5, trim);
                if (wornCostume == 2)
                {
                    Box(u - 2, y - 2, 5, 2, Gold);
                    Box(u - 1, y, 3, 2, White);
                }
                if (wornCostume == 3)
                    for (int i = 0; i < 3; i++)
                        Bar(u, y + i, u + side * (5 - i), y - 4 + i * 2, i == 1 ? Lilac : Ice);
            }
            Skirt(-wornCostume, hip, bottom, color, motion);
            if (wornCostume == 1) { Spark(hip - 5, bottom + 4, 1, Ice); Dot(hip + 6, bottom + 5, White); }
            if (wornCostume == 3) Bar(hip + 5, bottom, hip - 9, bottom + 7, White);
            Box(hip - 5, bottom - 2, 11, 2, trim);
            Oval(hip - 2, bottom - 1, 2, 2, wornCostume == 2 ? Rose : color);
            Dot(hip - 2, bottom - 2, White);
        }
    }
}
