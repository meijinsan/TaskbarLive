using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // These are the first three front-row seats, present even on the
        // street corner. Keep their hair, silhouettes and drawing order.
        private static bool IsRegular(int index) { return index == 0 || index == 2 || index == 4; }

        private void SettleFan(int index, double now, double rest,
            ref int x, ref int y, ref int rim)
        {
            bool phone = index == 0, left = index == 4;
            double turn = (now + (left ? 0 : 4)) % 8;
            int nod = turn > 5 && turn < 6 ? Round(2 * Math.Sin((turn - 5) * Math.PI)) : 0;
            int home = alignment == 1 ? (left ? 100 : 142) : phone ? 334 : left ? 232 : 274;
            int height = phone ? 106 : (left ? 104 : 102) + nod;
            x += Round((home - x) * rest);
            y += Round((height + Math.Sin(now * 1.9 + index) - y) * rest);
            rim = Mix(rim, phone ? 0x41557a : 0x474874, rest);
        }

        private void DrawRegular(Fan fan, double now, double rest)
        {
            double lift = Performance.Ease((rest - 0.45) / 0.55);
            if (lift <= 0) return;
            bool left = fan.Index == 4;
            if (fan.Index == 0) CheckPhone(fan, now, lift);
            else Chat(fan, left ? fan.Facing : -fan.Facing, (now + (left ? 0 : 4)) % 8, lift);
        }

        private void Chat(Fan fan, int side, double turn, double lift)
        {
            int x = fan.X, y = fan.Y;
            double gesture = Performance.Ease(turn / 0.44) * Performance.Ease((2.9 - turn) / 0.62);
            int hand = x + side * (fan.Radius + 5);
            int top = Round(H + 6 + (y - H + 8 - gesture * (11 + 2 * Math.Sin(turn * 8))) * lift);
            Bar(x + side * 9, H + 3, hand, top, Ink, 3);
            Bar(x + side * 9, H + 3, hand, top, fan.Shade, 2);
            Box(hand - 2, top - 2, 5, 6, Ink);
            Box(hand - 1, top - 1, 3, 4, fan.Shade);
            Box(hand - 1, top - 1, 3, 1, fan.Rim);
            Dot(hand - side * 2, top + 1, fan.Rim);
            Box(hand - 2, top + 4, 5, 1, fan.Rim);

            // A short exchange, then a pause before the other friend answers.
            int half = Round(10 * lift * gesture);
            if (half < 2) return;
            int u = x + side * 13, v = y - 22;
            int h = Math.Min(5, half);
            Box(u - half - 1, v - h + 1, half * 2 + 3, 2 * h - 1, Ink);
            Box(u - half + 1, v - h - 1, half * 2 - 1, 2 * h + 3, Ink);
            Box(u - half, v - h + 2, half * 2 + 1, 2 * h - 3, fan.Rim);
            Box(u - half + 2, v - h, half * 2 - 3, 2 * h + 1, fan.Rim);
            Box(u - half + 1, v - h + 2, half * 2 - 1, 2 * h - 3, fan.Shade);
            Box(u - half + 2, v - h + 1, half * 2 - 3, 2 * h - 1, fan.Shade);
            if (half < 6) return;
            Bar(u - side * 3, v + h, u - side * 6, v + h + 3, Ink, 1);
            Bar(u - side * 3, v + h, u - side * 6, v + h + 3, fan.Rim);
            for (int j = -1; j <= 1; j++)
                Box(u - 1 + j * 5, v - 1 - Round(Math.Sin(turn * 7 - j)), 2, 2, Edge);
        }

        private void CheckPhone(Fan fan, double now, double lift)
        {
            double swipe = Performance.Ease((now % 3.4 - 1.2) / 0.48) * Performance.Ease((2.35 - now % 3.4) / 0.7);
            int d = fan.Facing, x = fan.X - d * 20;
            int y = Round(H + 9 + (fan.Y - H - 6 + 1.1 * Math.Sin(now * 2.2)) * lift);
            Bar(fan.X - d * 8, H + 4, x + d * 4, y + 6, Ink, 4);
            Bar(fan.X - d * 8, H + 4, x + d * 4, y + 6, fan.Shade, 3);
            Glow(x + d * 3, y, 16, Aqua, (0.11 + swipe * 0.06) * lift);
            Box(x - 5, y - 8, 11, 17, Ink);
            Box(x - 4, y - 7, 9, 15, fan.Rim);
            Box(x - (d > 0 ? 4 : 3), y - 6, 8, 13, Ink);
            Box(x - 3, y - 5, 7, 10, 0x376b9d);
            Box(x - 3, y - 5, 7, 2, 0x73b4d4);
            Box(x - 2, y - 1 - Round(swipe), 5, 1, 0x99d6f4);
            Box(x - d - 1, y + 1 - Round(swipe), 3, 1, 0x73b4d4);
            Dot(x, y + 6, Edge);
            int thumb = y + 2 - Round(swipe * 4);
            Box(x + d * 5 - 1, y + 1, 3, 6, fan.Shade);
            Bar(x + d * 5, y + 3, x + d * 3, thumb, fan.Shade, 1);
            Box(x + d * 3 - 1, thumb - 1, 3, 1, 0x5c91b4);
        }
    }
}
