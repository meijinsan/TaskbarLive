using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The waistband stays attached to the hips. A knee lifts the cloth
        // on its own side, while a pivot or two-foot takeoff fans it out.
        // Use the same held pose and follow-through as the legs and hair.
        private struct HemMotion
        {
            public readonly double Swing, Tilt, Seat;
            public readonly int Flare;

            public HemMotion(double swing, int highKnee, int jump, int drift, double seat = 0)
            {
                Seat = seat;
                Swing = Math.Max(-1, Math.Min(swing, 1));
                Tilt = Math.Max(-2.5, Math.Min(2.5, Swing * 1.6 + highKnee * 0.22));
                Flare = Math.Min(3, Math.Max(0, jump) / 3 + Math.Abs(drift) / 3);
            }
        }

        // Styles 0 and up are personal items. Negative styles are the three
        // group outfits. Both use the same draping, including on the stairs.
        private void Skirt(int style, int hip, int waist, int c, HemMotion motion)
        {
            if (style == Idol.LaceWaltz)
            {
                LaceBustle(hip, waist, c, motion);
                return;
            }
            if (style >= 30)
            {
                PrismSkirt(style, hip, waist, c, motion);
                return;
            }
            if (style == 24 || style == 25)
            {
                EveningSkirt(style, hip, waist, c, motion);
                return;
            }
            int length = 10, width = 13;
            switch (style)
            {
                case -3: width = 16; break;
                case 0: case 2: length = 9; width = 12; break;
                case 1: length = 9; width = 9; break;
                case 7: length = 7; width = 17; break;
                case 8: length = 9; break;
                case 11: length = 14; width = 17; break;
                case 12: length = 11; width = 15; break;
                case 13: length = 10; width = 14; break;
                case 14: length = 9; width = 11; break;
                case 15: length = 9; width = 14; break;
                case 16: length = 13; width = 15; break;
                case 17: length = 15; width = 17; break;
                case 18: length = 11; width = 12; break;
                case 21: length = 14; width = 13; break;
                case 23: length = 12; width = 16; break;
            }
            int radius = width + motion.Flare;
            int shift = -Round(motion.Swing * 3);
            int shade = Mix(c, Ink, .50), shine = Mix(c, White, .54);
            int velvet = Mix(c, Ink, .77);
            // A column ends on the curved hem. Lay the one-pixel outline
            // first, then follow that edge with piping, lace and pleat lines.
            for (int pass = 0; pass < 2; pass++)
            for (int k = -radius; k <= radius; k++)
            {
                int dx = k + shift;
                double across = k / (double)radius;
                double t = Math.Max(0, (Math.Abs(dx) - 5.0) / (radius - 5 + Math.Sign(dx) * shift));
                double lift = across * across * (style == 7 ? 2 : 3) + Math.Abs(across) + motion.Tilt * across;
                int scallop = Math.Abs((k + 21) % 6 - 3);
                if (style == 7 || style == 11 || style == 12 || style == -2) lift += scallop / 2;
                if (style == 5 || style == 16) lift += 1.5 * across + (scallop == 3 ? 1 : 0);
                if (style == 10 || style == 17) lift += scallop;
                if (style == 13) lift += 3 - 7 * Math.Abs(across) + (scallop == 3 ? 1 : 0);
                if (style == 15) lift += scallop - across * 3;
                if (style == 18) lift += 2.3 * across + (k % 3 == 1 ? 1 : 0);
                if (style == 21) lift += 6 - 11 * Math.Abs(across) + 2 * across;
                if (style == 23) lift += 2 * scallop - 2.5 * across;
                int drop = Math.Max(3, length - Round(lift));
                int start = Round((length - 4) * (style == 11 || style == 12 || style == 7 ? t * t : t));
                // Where a lifted hem crosses the side seam the panel ends.
                // This prevents a shelf of pixels sticking out over a kick.
                if (start > drop) continue;
                int x = hip + dx;
                if (pass == 0)
                {
                    Box(x - 1, waist + start - 1, 3, drop - start + 3, Ink);
                    continue;
                }

                for (int row = start; row <= drop; row++)
                {
                    int hem = drop - row;
                    int center = dx - shift * row / length;
                    int fold = Math.Abs(center) * 9 / (6 + (radius - 5) * row / length);
                    int fabric = fold % 3 == 0 ? shade : fold % 3 == 1 ? c : shine;
                    switch (style)
                    {
                        case -1:
                            fabric = hem == 0 ? White : hem == 1 ? Gold : Mix(0x1d255b, c, 1 - fold % 3 * .4);
                            break;
                        case -2:
                            fabric = hem == 0 || hem == 4 ? White : hem == 2 ? Gold : fold % 2 == 0 ? c : 0x9a133b;
                            break;
                        case -3:
                            fabric = hem == 0 ? Ice : Mix(c, 0xa66dff, (row + fold) / 14.0);
                            break;
                        case 0: case 1: case 2:
                            if (hem == 0) fabric = style == 2 ? Rim : White;
                            else if (hem == 1) fabric = style == 2 ? White : Gold;
                            else if (hem == 2 && style == 2) fabric = Rim;
                            break;
                        case 4:
                            fabric = (center + 24) % 6 < 2 || hem % 5 < 2 ? shade : c;
                            if ((center + 24) % 6 == 2 || hem == 2) fabric = shine;
                            if (hem == 0) fabric = White;
                            break;
                        case 5:
                            fabric = center < -row + 3 || hem == 0 ? shade : c;
                            if (center == -row + 3 || hem == 1) fabric = White;
                            break;
                        case 7:
                            fabric = hem % 3 == 0 ? White : fold % 2 == 0 ? c : shine;
                            break;
                        case 8:
                            if (hem == 0 || hem == 2) fabric = Gold;
                            if (hem == 1) fabric = Ink;
                            break;
                        case 10:
                            fabric = hem == 0 ? Ice : Mix(fabric, Ice, row * .053);
                            if (hem <= 3 && scallop == 0) fabric = White;
                            break;
                        case 11:
                            if (fold < 3) fabric = row % 3 == 2 ? shine : White;
                            if (hem == 2 || fold == 3) fabric = Gold;
                            if (hem == 0) fabric = shine;
                            break;
                        case 12:
                            // Alternating tiers of sugar stripes and whipped lace.
                            if (hem % 4 == 0) fabric = White;
                            else if (hem % 4 == 1) fabric = scallop == 3 ? White : shine;
                            else if (fold % 3 == 0) fabric = c;
                            break;
                        case 13:
                            // Dark velvet tails open onto a bright center panel.
                            if (Math.Abs(center) * 2 > row) fabric = fold % 3 == 0 ? shade : velvet;
                            if (hem == 0) fabric = k % 4 == 0 ? Gold : c;
                            if (hem == 2 && Math.Abs(k) > 4) fabric = shine;
                            break;
                        case 14:
                            if (hem == 0 || hem == 2) fabric = White;
                            if (hem == 1) fabric = shade;
                            if (fold == 5 && hem > 2) fabric = Gold;
                            break;
                        case 15:
                            // Offset equalizer stitches sit above an LED edge.
                            fabric = center < 0 ? shade : velvet;
                            if (hem == 0) fabric = Aqua;
                            if (hem > 1 && k % 3 == 0 && hem <= 2 + fold % 5)
                                fabric = fold % 2 == 0 ? c : shine;
                            break;
                        case 16:
                            fabric = hem < 4 ? shade : c;
                            if (hem == 4 || hem == 0) fabric = shine;
                            if (hem == 5 || (scallop == 3 && hem == 2)) fabric = Gold;
                            if (center < -row + 4 && hem > 5) fabric = shade;
                            break;
                        case 17:
                            // A short cutaway in front, with frosted facets either side.
                            if (fold < 3) fabric = White;
                            if (hem < 4) fabric = Mix(fabric, Ice, .6);
                            if (hem == 0 || (scallop == 0 && hem <= 5)) fabric = White;
                            if (fold == 3) fabric = Ice;
                            break;
                        case 18:
                            // Bias-cut tartan, with a torn edge and dark underskirt.
                            int stripe = (center + row / 4 + 36) % 6;
                            fabric = stripe < 2 ? shade : c;
                            if (row % 5 < 2) fabric = stripe < 2 ? velvet : shade;
                            if (stripe == 3 || row % 5 == 3) fabric = Mix(fabric, shine, .55);
                            if (hem == 0) fabric = Ink;
                            if (hem == 1 && k % 3 != 0) fabric = velvet;
                            break;
                        case 21:
                            // The two long jacket tails frame a narrow satin center.
                            fabric = Math.Abs(center) * 2 < row + 2 ? shade : velvet;
                            if (Math.Abs(center) == row / 2 + 1 || hem == 1) fabric = c;
                            if (hem == 0 || (fold == 3 && hem == 2)) fabric = Ice;
                            break;
                        case 23:
                            // Overlapping folds pick up a line of gold where they meet.
                            fabric = hem < 4 ? shade : fold % 3 == 0 ? shine : c;
                            if (hem == 4 || hem == 0) fabric = Gold;
                            if (hem == 1 && scallop < 2) fabric = White;
                            break;
                    }
                    Dot(x, waist + row, fabric);
                }
            }
            if (style == 5 || style == 10 || style == 16 || style == 17)
            {
                for (int side = -1; side <= 1; side += 2)
                    Spark(hip + 6 * side + shift / 2, waist + 4 + side, 1, style == 5 || style == 16 ? Warm : Ice);
            }
        }
    }
}
