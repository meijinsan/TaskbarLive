using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // A round for each of the two stools flanking the bartender. The room
        // keeps its own rhythm even when the performers are between songs.
        private void BarService(double now)
        {
            const int x = BarLeft + 124;
            double t = now % 8;
            int side = now % 16 < 8 ? 1 : -1;
            Glow(x, 27, 13, 0xff984a, .5);
            Glow(x - 18, 33, 11, 0xf8873b, .34);
            Glow(x + 18, 33, 11, 0xf8873b, .34);
            double slide = Performance.Ease((t - 5) / .7);
            double sip = Performance.Ease((t - 5.9) / .6) - Performance.Ease((t - 7) / .55);
            int glass = x + side * (8 + Round(5 * slide + sip));
            int rim = 35 - Round(3 * sip);
            int juice = side == 1 ? 0xff9561 : 0xf56879;
            double returned = Performance.Ease((t - .7) / .9);
            int push = Round(4 * (returned - Performance.Ease((t - 1.6) / .55)));

            Bartender(x, side, t, slide);
            BarGuest(x - side * 18, side, 0, push);
            BarGuest(x + side * 18, -side, sip, 0);

            // Two coupes alternate. The other guest returns their empty
            // glass along the counter while the bartender is mixing.
            BarCoupe(x - side * (13 - Round(5 * returned)), 35, 0x653335);
            BarCoupe(glass, rim, t < 3.3 || t > 7 ? 0x653335 : t < 3.9 ? Copper : juice);
            if (t > 4 && t < 7) Dot(glass + side * 2, rim - 1, 0xff495a);
        }

        private void BarCoupe(int x, int rim, int fill)
        {
            Box(x - 1, rim + 4, 3, 1, 0xe89967);
            Box(x, rim + 2, 1, 2, 0xd58d63);
            Box(x - 1, rim + 1, 3, 1, fill);
            Box(x - 2, rim, 5, 1, 0xffcf8b);
        }

        private void Bartender(int x, int side, double t, double slide)
        {
            const int coat = 0x160f1c, edge = 0x904332;
            double lift = Performance.Ease(t / .6) - Performance.Ease((t - 4.3) / .6);
            double shake = Math.Sin(5 * Math.PI * t) * lift * (1 - Performance.Ease((t - 2.4) / .4));
            double tip = Performance.Ease((t - 2.6) / .5) - Performance.Ease((t - 4.2) / .35);
            double reach = slide - Performance.Ease((t - 5.7) / .5);
            int lean = Round(shake + tip + 2 * reach);
            int head = x + side * lean, shoulder = x + side * (lean / 2);
            int hand = x + side * Round(6 + shake + 4 * tip);
            int h = 37 - Round(lift * 11 + 3 * shake);

            // Swept hair, shirt and a tiny bow tie picked out by the lamps.
            Box(shoulder - 4, 31, 9, 8, coat);
            Box(head - 1, 27, 3, 5, coat);
            Oval(head, 25, 3, 4, coat);
            Box(head - 3, 22, 7, 2, coat);
            Dot(head + side * 3, 21, coat);
            Box(head - 2, 21, 4, 1, edge);
            Dot(head + side * 3, 26, Copper);
            Box(shoulder - 2, 30, 5, 1, 0xc28057);
            Box(shoulder - 1, 32, 3, 2, 0xe4a678);
            Dot(shoulder, 34, 0xc28057);
            Box(shoulder - 1, 31, 3, 1, 0x9c3629);
            Dot(shoulder, 36, 0x964d32);
            Bar(shoulder - side * 4, 32, shoulder - side * 6, 37, coat, 1);
            Bar(shoulder - side * 4, 30, shoulder - side * 7, 36, edge);

            // Raise the shaker, shake, tip it and push the finished drink.
            if (t >= 4.9)
            {
                hand = x + side * Round(5 + 5 * reach);
                h = 37;
            }
            Bar(shoulder + side * 3, 32, hand - side, 33, coat, 1);
            Bar(hand - side, 33, hand, h, coat, 1);
            if (lift <= 0) return;

            int spout = hand - side * Round(2 * tip);
            int end = h - 3 + Round(6 * tip);
            int baseY = h + 2 - Round(4 * tip);
            Bar(hand + side, baseY, spout, end, 0x433345, 1);
            Bar(hand + side, baseY, spout, end, 0xf5c898);
            Box(hand + side - 1, baseY, 3, 1, 0xb6a0a2);
            Dot(hand + side, baseY, 0xffedd5);
            Box(spout - 1, end, 3, 1, 0xffedbe);
            Box(hand - 1, h, 2, 2, coat);
            if (t >= 3.1 && t < 4.2)
            {
                Box(spout, end + 1, 1, 34 - end, 0xffb24e);
                Dot(spout, 30 + (int)(t * 12) % 5, 0xffeb9e);
            }
        }

        private void BarGuest(int x, int face, double sip, int push)
        {
            const int ink = 0x140e1b, rim = 0x783029;
            int head = x + face * Round(sip);
            Bar(x, 46, x + face * 5, 46, ink, 1);
            Bar(x + face * 5, 46, x + face * 4, 53, ink, 1);
            Box(x + face * 5 - 1, 53, 4, 1, ink);
            Box(x - 3, 39, 7, 8, ink);
            Oval(x, 39, 4, 3, ink);
            Box(x - 2, 34, 5, 4, ink);
            Oval(head, 31, 3, 4, ink);
            if (face == 1)
                Oval(head - 3, 28, 2, 2, ink);
            else
                Box(head - 3, 27, 6, 2, ink);
            Box(head - 2, 27, 4, 1, rim);
            Dot(head + face * 3, 32, ink);
            Dot(head + face * 3, 31, 0x5c2921);
            Bar(x - face * 2, 36, x - face * 5, 39, rim);
            Bar(x - face * 5, 39, x - face * 5, 44, rim);
            Bar(x + face * 2, 38, x + face * 6, 40, ink, 1);
            Bar(x + face * 6, 40, x + face * (5 + push), 38 - Round(3 * sip), ink, 1);
        }
    }
}
