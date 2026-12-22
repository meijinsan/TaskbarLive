using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private const int Satin = 0x393443, Fold = 0x625767, Lace = 0xfff2dd, AntiqueGold = 0xf4be72;

        // Dye the velvet and lining. Keep the lace, seams and brass readable
        // even on a member whose band color is close to black.
        private void KaoSleeve(int style, int x, int y, int ex, int ey, int tx, int ty, int c)
        {
            int u = (x + ex) / 2, v = (y + ey) / 2;
            int cuffX = (ex + tx * 2) / 3, cuffY = (ey + ty * 2) / 3;
            int skin = Idol.SkinColors[instrumentOwner.Skin];
            bool sheer = style == Idol.RubyTails, velvet = style == Idol.NightBloom;
            bool cape = style == Idol.IvoryCavalier;
            int cloth = sheer ? Mix(Lace, skin, .4) : velvet || style == Idol.RedCadet ? Satin : c;
            int shadow = Mix(cloth, Ink, sheer ? .28 : .46);
            int shine = Mix(cloth, White, sheer ? .7 : .29);
            int r = sheer || style == Idol.RedCadet ? 2 : 3;
            if (velvet)
            {
                Limb(x, y, u, v, skin, 2);
                x = u; y = v; u = ex; v = ey;
            }
            Limb(x, y, u, v, Ink, r + 1);
            Limb(x, y, u, v, shadow, r);
            Limb(x - 1, y - 1, u, v - 1, cloth, r - 1);
            Bar(x - 1, y - r + 1, u - 1, v - r + 1, shine);
            if (cape)
            {
                // A flared edge and a gold braid follow the elbow as the
                // capelet opens. The ivory undersleeve shows below it.
                int width = 5;
                for (int i = -width; i <= width; i++)
                {
                    int edge = v + 2 - i * i / 12;
                    Bar(x + i / 2, y, u + i, edge, Math.Abs(i) == 4 ? shadow : cloth);
                    Dot(u + i, edge, AntiqueGold);
                }
                Bar(ex, ey, cuffX, cuffY, Lace, 1);
            }
            else if (sheer || velvet)
            {
                Limb(u, v, ex, ey, shadow, 2);
                Limb(ex, ey, cuffX, cuffY, shadow, 2);
                Bar(u, v, ex, ey, cloth, 1);
                Bar(ex, ey - 1, cuffX, cuffY, cloth, 1);
                Dot(ex - 1, ey - 1, shine);
            }
            else
            {
                Bar(ex, ey, cuffX, cuffY, style == Idol.RedCadet ? Lace : skin, 1);
                Bar(u - r + 1, v + r - 1, u + r - 1, v + r - 2, style == Idol.RedCadet ? c : Ink);
            }
            Limb(cuffX, cuffY, tx, ty, style == Idol.RedCadet ? Lace : Ink, 1);
            Dot(cuffX, cuffY - 1, AntiqueGold);
        }

        private void KaoTop(int style, int x, int y, int hip, int waist, int c)
        {
            int length = Math.Max(1, waist - y), wine = Mix(c, Ink, .42);
            int skin = Idol.SkinColors[instrumentOwner.Skin];
            for (int row = 0; row < length; row++)
            {
                int u = x + (hip - x) * row / length, v = y + row;
                int n = row * 12 / length, w = n < 5 ? 5 : 4;
                Box(u - w - 1, v, 2 * w + 3, 1, Ink);
                Box(u - w, v, 2 * w + 1, 1, Satin);
                Dot(u - w + 1, v, Fold);
                Dot(u + w - 1, v, Ink);
                if (style == Idol.RubyTails)
                {
                    // A pleated black halter opens onto a red brocade panel.
                    int a = Math.Min(3, n / 2);
                    Box(u - a, v, 2 * a + 1, 1, wine);
                    Dot(u - a, v, n < 6 ? Lace : c);
                    Dot(u + a, v, n < 6 ? AntiqueGold : Ink);
                    if (n > 4) Dot(u + (n % 3) - 1, v, c);
                }
                else if (style == Idol.LaceWaltz)
                {
                    if (n < 6)
                    {
                        Box(u - w, v, w * 2 + 1, 1, n == 5 ? wine : c);
                        Dot(u - 3, v, Mix(c, Lace, .32));
                        Box(u - 1, v, 3, 1, Ink);
                    }
                    else
                    {
                        Dot(u - 3, v, AntiqueGold);
                        Dot(u + 3, v, 0xb87745);
                        Dot(u + (n % 2), v, Fold);
                    }
                }
                else if (style == Idol.NightBloom)
                {
                    if (n < 3) Box(u - w, v, 2 * w + 1, 1, skin);
                    if (n == 3) Box(u - w, v, 2 * w + 1, 1, Lace);
                    if (n >= 4)
                    {
                        int arch = n < 6 ? 3 : 2;
                        Dot(u - arch, v, Fold);
                        Dot(u + arch, v, Ink);
                        Dot(u, v, n % 3 == 0 ? AntiqueGold : wine);
                    }
                }
                else if (style == Idol.RedCadet)
                {
                    int a = Math.Max(1, 5 - n / 2);
                    Dot(u - a, v, c); Dot(u + a, v, c);
                    if (n < 10)
                    {
                        int r = n < 5 ? 2 : 1;
                        Box(u - r, v, 2 * r + 1, 1, n % 3 == 2 ? 0xcbbdbe : Lace);
                        Dot(u - r, v, White);
                    }
                }
                else
                {
                    // Gold-edged capelet over a diagonal ivory button placket.
                    if (n < 6)
                    {
                        Box(u - w, v, 2 * w + 1, 1, n == 5 ? wine : c);
                        Box(u - n / 2 - 1, v, n + 2, 1, Satin);
                    }
                    if (n < 10)
                    {
                        int sash = 3 - n * 3 / 4;
                        Box(u + sash - 1, v, 3, 1, Lace);
                        if (n % 2 == 1) Dot(u + sash, v, Ink);
                    }
                    if (n >= 6 && n % 2 == 0) Dot(u + 2, v, AntiqueGold);
                }
            }
            Box(x - 2, y, 5, 2, Ink);
            Dot(x, y + 1, AntiqueGold);
            Dot(x, y + 2, c);
        }

        // The tails hang behind both legs. Their tips lag the hips, while the
        // front of the breeches stays pinned to each moving thigh.
        private void KaoTails(int style, int x, int y, int c, int drift, double seated = 0)
        {
            if (style == Idol.IvoryCavalier) return;
            bool pointed = style == Idol.RubyTails, bustle = style == Idol.LaceWaltz;
            int length = (pointed ? 16 : bustle ? 18 : 13) - Round(6 * seated);
            int lining = Mix(c, Ink, .36);
            for (int row = 0; row <= length; row++)
            {
                double t = row / (double)length;
                int u = x - Round(t * drift);
                int reach = pointed ? 7 + Round(t * 8) : 7 + Round(7 * Math.Sin(t * 2.3));
                if (style == Idol.RedCadet) reach = 6 + Round(6 * t);
                if (style == Idol.NightBloom) reach += row % 6 >= 4 ? 2 : 0;
                int gap = pointed ? Round(14 * t * t) : bustle ? 0 : Round(9 * t);
                if (bustle) reach += (row % 5) / 2 - Round(4 * t * t);
                for (int side = -1; side <= 1; side += 2)
                {
                    int left = u + (side < 0 ? -reach : gap);
                    int width = reach - gap + 1;
                    Box(left - 1, y + row, width + 2, 1, Ink);
                    if (row == length) continue;
                    Box(left, y + row, width, 1, Satin);
                    if (style == Idol.NightBloom)
                        Box(left + (side > 0 ? 0 : width / 2), y + row, width / 2, 1, row % 6 == 0 ? Ink : lining);
                    if (bustle && row % 5 == 0) Box(left, y + row, width, 1, Ink);
                    Dot(u + side * (reach - 1), y + row, row % 5 == 4 && bustle ? Ink : Fold);
                    if (width > 5) Dot(u + side * (reach - 4), y + row, Ink);
                }
            }
        }

        private void KaoLeg(int style, int x, int y, int kx, int ky, int side, int c)
        {
            bool puff = style == Idol.NightBloom, ivory = style == Idol.IvoryCavalier;
            int end = puff ? 7 : ivory ? 8 : style == Idol.RubyTails ? 4 : 5;
            int tx = x + (kx - x) * end / 10, ty = y + (ky - y) * end / 10;
            int stocking = style == Idol.RubyTails ? Mix(c, Satin, .52) : style == Idol.RedCadet ? Fold :
                ivory ? Satin : Idol.SkinColors[instrumentOwner.Skin];
            Bar(tx, ty, kx, ky, stocking, 1);
            if (style == Idol.RubyTails)
            {
                int gx = (tx + kx * 2) / 3, gy = (ty + ky * 2) / 3;
                Bar(tx, ty, gx, gy, Idol.SkinColors[instrumentOwner.Skin], 1);
                Bar(tx + side, ty, gx + side, gy, Ink);
                Box(gx - 2, gy, 5, 1, Mix(c, Ink, .43));
                Dot(gx + side, gy, AntiqueGold);
            }
            int cloth = puff ? Satin : ivory ? Mix(Lace, c, .06) : c;
            int r = puff ? 3 : 2;
            Limb(x, y, tx, ty - 1, Ink, r + 1);
            Limb(x, y, tx, ty - 1, Mix(cloth, Ink, ivory ? .22 : .47), r);
            Bar(x, y, tx, ty - 1, cloth, 1);
            Bar(x - 1, y, tx - 1, ty - 2, Mix(cloth, White, .26));
            if (puff) Bar(x + 1, y + 1, tx + 1, ty - 1, Ink);
            if (style == Idol.RedCadet) Box(tx - 2, ty, 5, 1, Lace);
            if (ivory && side > 0) Box(tx - 2, ty - 2, 5, 2, Ink);
        }

        private void KaoBoot(int style, int kx, int ky, int x, int y, int toe, int toeY, int c, int dye)
        {
            bool red = style == Idol.RubyTails || style == Idol.RedCadet;
            int leg = style == Idol.RubyTails ? Mix(c, Satin, .52) : style == Idol.NightBloom ?
                0xb5abb2 : style == Idol.IvoryCavalier ? Satin : Fold;
            int shoe = dye >= 0 ? dye : red ? c : Satin;
            Bar(kx, ky, x, y, leg, 1);
            Bar(kx - 1, ky, x - 1, y, Mix(leg, White, .25));
            if (style == Idol.NightBloom || style == Idol.IvoryCavalier)
            {
                Box(kx - 2, ky, 5, 2, Ink);
                if (style == Idol.NightBloom) Box(kx - 1, ky + 1, 3, 1, Lace);
                else Dot(kx + toe, ky, AntiqueGold);
            }
            if (style == Idol.LaceWaltz)
            {
                int ax = (x + kx) / 2, ay = (y + ky) / 2;
                Bar(ax, ay, x, y, Ink, 2);
                Bar(ax, ay, x, y, shoe, 1);
                for (int i = 0; i < 3; i++) Dot(ax + (x - ax) * i / 3 + i % 2, ay + (y - ay) * i / 3, 0xb59884);
            }
            Box(x - 2, y - 3, 5, 1, red ? Ink : shoe);
            Dot(x + toe, y - 3, red ? AntiqueGold : Fold);
            Box(x - 2 + toe, toeY - 1, 5, 4, Ink);
            Box(x - 1, y - 1, 3, 2, shoe);
            Box(x - 1 + toe * 2, toeY, 3, 2, shoe);
            Dot(x + toe * 2, toeY, Mix(shoe, White, .49));
        }

        private void LaceBustle(int hip, int waist, int c, HemMotion motion)
        {
            int radius = 12 + motion.Flare, shift = Round(-3 * motion.Swing + 4 * motion.Seat);
            for (int pass = 0; pass < 2; pass++)
            for (int k = -radius; k <= radius; k++)
            {
                double t = (double)k / radius;
                int x = hip + k + shift, scallop = Math.Abs(k + 22) % 5;
                int start = Math.Max(0, Math.Abs(k + shift) - 5);
                int drop = 13 - Round(3 * t * t + motion.Tilt * t + 2 * Math.Abs(motion.Seat)) - Math.Abs(2 - scallop);
                if (start > drop) continue;
                if (pass == 0) Box(x - 1, waist + start - 1, 3, drop - start + 3, Ink);
                else
                {
                    Box(x, waist + start, 1, drop - start + 1, scallop == 1 ? Fold : Satin);
                    int edge = Math.Max(start, drop - 5 - Math.Abs(k) / 4);
                    if (Math.Abs(k) < radius - 2)
                    {
                        Box(x, waist + edge, 1, drop - edge, scallop <= 1 ? 0xcbbdbe : Lace);
                        Dot(x, waist + drop - 1, White);
                        Dot(x, waist + edge, White);
                    }
                    Dot(x, waist + edge - 1, Math.Abs(k) > 6 ? Mix(c, Ink, .5) : Ink);
                }
            }
        }

        private void KaoBottom(int style, int x, int y, int c, HemMotion motion)
        {
            if (style == Idol.LaceWaltz) Skirt(style, x, y, c, motion);
            Box(x - 5, y - 2, 11, 3, Ink);
            Box(x - 4, y - 1, 9, 1, style == Idol.NightBloom ? AntiqueGold : Mix(c, Ink, .4));
            Dot(x, y - 1, AntiqueGold);
            for (int side = -1; side <= 1; side += 2)
            {
                if (style == Idol.RedCadet || style == Idol.IvoryCavalier)
                {
                    Dot(x + 3 * side, y + 1, AntiqueGold);
                    Dot(x + 3 * side, y + 3, style == Idol.RedCadet ? AntiqueGold : Ink);
                }
                else if (style != Idol.RubyTails)
                {
                    Bar(x + 4 * side, y, x + 8 * side, y + 3, Satin, 1);
                    Dot(x + 5 * side, y, AntiqueGold);
                    Dot(x + 7 * side, y + 2, Fold);
                }
            }
            if (style == Idol.NightBloom)
            {
                Box(x - 1, y, 3, 4, Lace);
                Box(x - 2, y + 3, 5, 1, White);
                Dot(x, y, c);
            }
        }
    }
}
