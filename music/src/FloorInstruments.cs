using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Both rigs rise as complete objects. Clip every row at the lip of
        // the deck so the legs and base emerge last and disappear first.
        private void RigBox(int x, int y, int w, int h, int color)
        {
            Box(x, y, w, Math.Min(h, Deck + 1 - y), color);
        }

        private static readonly int[] Scratch = { -3, 2, 4, 0, -4, 2, -1, 3 };

        private void Decks(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            var paint = new InstrumentPaint(instrumentOwner, 0x8045e9);
            int model = instrumentOwner.Model(PerformanceMode.DJ);
            int edge = paint.Trim(Aqua), light = paint.Inlay(Rose);
            double rise = RigRise(s);
            int top = Deck + 1 - Round(31 * rise);
            if (model == 4) top += Round(5 * (1 - rise));
            bool active = s.Dancing && rise >= 0.99;
            int sideOnDeck = (pose.Count & 4) == 0 ? -1 : 1;
            int scratch = active ? Scratch[(pose.Count % 2) * 4 + pose.Frame] : 0;
            int fade = active ? Scratch[(pose.Count + (pose.Frame == 3 ? 1 : 0)) % 8] : 0;

            // Consoles have a metal edge, dark mix surface, two illuminated
            // platters and an output meter which follows the live spectrum.
            if (model == 4 && top > Deck && top <= Deck + 5)
                for (int side = -1; side <= 1; side += 2)
                    DeckCabinet(model, top, side, paint, side < 0 ? edge : light, 0);
            if (top <= Deck)
            {
                RigBox(Center - 26, top, 53, 17, Ink);
                RigBox(Center - 27, top + 2, 55, 13, Ink);
                RigBox(Center - 25, top + 1, 51, 14, paint.Body);
                RigBox(Center - 24, top + 1, 49, 1, edge);
                RigBox(Center - 24, top + 2, 49, 9, Night);
                for (int side = -1; side <= 1; side += 2)
                {
                    int pole = Center + side * 20;
                    if (model == 0 || model == 2)
                    {
                        RigBox(pole - 2, top + 17, 5, 13, Ink);
                        RigBox(pole - 1, top + 17, 3, 12, Steel);
                        RigBox(pole, top + 18, 1, 10, edge);
                        RigBox(pole - 4, top + 29, 9, 2, Ink);
                        RigBox(pole - 3, top + 29, 7, 1, paint.Body);
                    }
                    int hue = side < 0 ? edge : light;
                    if (model != 0)
                        DeckCabinet(model, top, side, paint, hue, active ? s.ScenePulse : 0);
                    int u = Center + side * 14;
                    for (int row = -4; row <= 4; row++)
                    {
                        int extent = 8 - row * row / 3;
                        int v = top + 6 + row;
                        RigBox(u - extent, v, 2 * extent + 1, 1, hue);
                        if (Math.Abs(row) == 4) continue;
                        RigBox(u - extent + 1, v, 2 * extent - 1, 1, Ink);
                        if (Math.Abs(row) <= 2)
                            RigBox(u - extent + 3, v, 2 * extent - 5, 1, Rim);
                        if (Math.Abs(row) <= 1) RigBox(u - 2, v, 5, 1, hue);
                    }
                    // The label reverses direction under the scratching hand.
                    double angle = !active ? 0 : side == sideOnDeck ? scratch * 0.57 :
                        ((pose.Count & 1) + 0.25 * pose.Frame) * Math.PI;
                    RigBox(u + Round(5 * Math.Cos(angle)), top + 6 + Round(2 * Math.Sin(angle)), 2, 1, White);
                    RigBox(u + side * 8, top + 2, 2, 3, White);
                    RigBox(u + side * 6, top + 4, 2, 1, Steel);
                    for (int k = 0; k < 3; k++)
                        RigBox(u - 5 + k * 5, top + 12, 4, 2, active && pose.Frame % 3 == k ? White : hue);
                    if (top + 14 <= Deck)
                        FinishDetail(Center + side * 23, top + 12, paint);
                }
                RigBox(Center - 4, top + 3, 9, 7, Steel);
                RigBox(Center - 4, top + 6, 9, 1, Ink);
                RigBox(Center + fade - 1, top + 5, 3, 3, White);
                for (int i = -5; i <= 5; i++)
                {
                    double level = i < -2 ? s.Sound.Bass : i < 2 ? s.Sound.Mid : s.Sound.High;
                    int n = active ? 1 + Round(4 * Math.Min(1, level * (0.78 + 0.22 * Math.Sin(i + s.SceneBeat)))) : 1;
                    RigBox(Center + 2 * i, top + 15 - n, 1, n, i % 2 == 0 ? edge : light);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                double reach = Performance.Ease((rise - 0.58) / 0.42) * (1 - s.Bow);
                bool scratchHand = side == sideOnDeck || !active;
                bool cheer = active && !scratchHand && (pose.Count & 3) == 3 && pose.Frame < 3;
                int target = cheer ? side * 17 : scratchHand ? side * 14 + scratch : fade;
                int wristX = Center + target;
                int wristY = cheer ? y - 15 : top + (scratchHand ? 4 + scratch / 2 : 6);
                wristX += Round((x + side * 8 - wristX) * (1 - reach));
                wristY += Round((y + 13 - wristY) * (1 - reach));
                s.Joints.Place(side < 0 ? Joint.LeftWrist : Joint.RightWrist, ref wristX, ref wristY);
                if (!PlayingArm(x, y, x + side * 11, y + (cheer ? -6 : 3), wristX, wristY, cloth, skin, side)) continue;
                if (cheer)
                {
                    Box(wristX - 1, wristY - 5, 2, 4, skin);
                    if (pose.Frame == 0 && s.Motion > 0.8) Spark(wristX, wristY - 8, 2, edge);
                }
                else if (reach > 0.65)
                {
                    Box(wristX - 1, wristY + 1, 1, 3, skin);
                    Box(wristX + 1, wristY + 1, 1, 2, skin);
                }
            }
        }

        private void DeckCabinet(int model, int top, int side, InstrumentPaint p, int edge, double pulse)
        {
            int active = Mix(edge, White, pulse);
            if (model == 1)
            {
                // Rounded platter shells and a translucent central plinth.
                for (int i = -7; i <= 7; i++)
                {
                    int w = 5 - i * i / 10;
                    int x = Center + side * 26;
                    RigBox(x - w, top + 8 + i, 2 * w + 1, 1, Ink);
                    RigBox(x - w + 1, top + 8 + i, 2 * w - 1, 1, p.Body);
                    RigBox(x + side * (w - 1), top + 8 + i, 1, 1, edge);
                }
                for (int i = 0; i < 14; i++)
                {
                    int w = 10 + (i - 6) * (i - 6) / 5;
                    int x = Center + side * w;
                    RigBox(Math.Min(x, Center), top + 17 + i, w + 1, 1, Night);
                    RigBox(x - 1, top + 17 + i, 3, 1, Ink);
                    RigBox(x, top + 17 + i, 1, 1, active);
                    if (i >= 2 && i <= 10)
                    {
                        int r = 4 - (i - 6) * (i - 6) / 5;
                        RigBox(Center + side * 5 - r, top + 17 + i, 2 * r + 1, 1, p.Body);
                        if (r > 1) RigBox(Center + side * 5 - r + 1, top + 17 + i, 2 * r - 1, 1, edge);
                    }
                }
            }
            else if (model == 2)
            {
                FeatherFan(Center + side * 24, top + 5, side, p);
                for (int k = 1; k <= 8; k++)
                {
                    int u = Center + side * (20 - k * 2);
                    RigBox(u - 1, top + 16, 3, 4 + k, Ink);
                    RigBox(u, top + 16, 1, 3 + k, k % 2 == 0 ? p.Body : active);
                    RigBox(u, top + 18 + k, 1, 1, White);
                }
            }
            else if (model == 3)
            {
                for (int panel = 0; panel < 2; panel++)
                {
                    int u = Center + side * 13, v = top + panel * 7 + 17;
                    RigBox(u - 13, v, 27, 7, Ink);
                    RigBox(u - 12, v + 1, 25, 5, p.Body);
                    RigBox(u - 10, v + 1, 21, 5, Rim);
                    for (int j = -2; j <= 2; j++)
                    {
                        RigBox(u + j * 4 - 1, v + 2, 3, 3, Ink);
                        RigBox(u + j * 4 - 1, v + 3, 2, 1, (j & 1) == panel ? active : p.Trim(Ice));
                    }
                }
            }
            else
            {
                // Pair of floor speakers with three-way crossover lamps.
                int x = Center + side * 29;
                RigBox(x - 7, top - 5, 15, 36, Ink);
                RigBox(x - 6, top - 4, 13, 34, p.Body);
                RigBox(x - 5, top - 3, 11, 32, Night);
                for (int i = 0; i < 3; i++) RigBox(x - 4 + i * 3, top - 2, 2, 2, pulse * 3 > i ? White : edge);
                for (int j = 0; j < 2; j++)
                for (int i = -5; i <= 5; i++)
                {
                    int r = 5 - i * i / 6, v = top + j * 14 + 7 + i;
                    RigBox(x - r, v, 2 * r + 1, 1, edge);
                    RigBox(x - r + 1, v, 2 * r - 1, 1, Rim);
                    if (Math.Abs(i) < 2) RigBox(x - 1, v, 3, 1, active);
                }
            }
        }

        private static readonly int[] HarpArch = {
            2, 1, 0, 0, 1, 2, 3, 4, 5, 5, 6, 6, 6, 6, 6, 6, 5, 5, 4, 4, 4, 5, 6, 7, 9
        };
        private static readonly int[] HarpNotes = { 0, 2, 1, 3, 0, 3, 2, 1 };
        private static readonly int[][] HarpNecks = {
            HarpArch,
            new[] { 4, 5, 7, 8, 9, 9,10,10,10,10,10,10,10,10,10,10,10,10,10, 9, 9, 8, 8, 8, 9 },
            new[] { 1, 0, 0, 0, 1, 2, 3, 4, 4, 5, 5, 6, 6, 6, 6, 6, 6, 6, 6, 6, 7, 7, 7, 8, 9 },
            new[] { 4, 3, 2, 1, 0,-1,-2,-2,-2,-2,-2,-2,-2,-1,-1, 0, 0, 1, 2, 3, 4, 5, 6, 7, 9 },
            new[] { 1, 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 8, 8, 7, 6, 5, 5, 5, 5, 5, 5, 6, 7, 8, 9 }
        };

        private void Harp(Performance s, int x, int y, int cloth, int skin)
        {
            double rise = RigRise(s);
            var pose = s.Pose;
            bool playing = s.Dancing && rise >= 0.99;
            var paint = new InstrumentPaint(instrumentOwner, 0xe5872b);
            int model = instrumentOwner.Model(PerformanceMode.Harp);
            int[] arch = HarpNecks[model];
            int rim = paint.Trim(Gold), strings = paint.Inlay(Ice);
            int top = Deck + 3 - Round(46 * rise), column = Center - 23;
            if (model != 0) top += Round(10 * (1 - rise));
            int bass = playing ? HarpNotes[(pose.Count / 2) % 8] : 2;
            int melody = playing ? 4 + HarpNotes[pose.Count % 8] : 6;
            // The frame is open behind the vibrating strings. The same
            // string indices determine the positions of the two hands.
            if (model != 0 && top - 12 <= Deck) HarpPillar(model, column, top, paint, rim);
            if (top - 2 <= Deck)
            {
                if (model == 0)
                {
                    RigBox(column - 2, top + 3, 6, 38, Ink);
                    RigBox(column - 1, top + 3, 4, 38, paint.Body);
                    RigBox(column, top + 3, 1, 38, rim);
                }
                RigBox(column - 4, top + 39, 17, 5, Ink);
                RigBox(column - 3, top + 40, 15, 2, paint.Body);
                RigBox(column - 3, top + 41, 15, 1, rim);
                for (int i = 0; i < 4; i++)
                    RigBox(column - 2 + 3 * i, top + 42, 2, 1, strings);
                for (int i = 0; i < 8; i++)
                {
                    int dx = 4 + 2 * i, u = column + dx;
                    int start = top + arch[dx] + 2;
                    int end = top + 40 - 3 * i;
                    bool pluck = playing && (i == melody || (i == bass && (pose.Count & 1) == 0));
                    for (int v = start; v < end && v <= Deck; v++)
                    {
                        int bend = pluck && v - start > 2 && end - v > 2 && pose.Frame == 1 ? 1 : 0;
                        Dot(u + bend, v, pluck && pose.Frame < 2 ? White : i % 4 == 0 ? Rose : strings);
                    }
                    if (pluck && pose.Frame == 0 && s.Motion > 0.8)
                        Spark(u, start + 2, 1, Ice);
                }
                // Diagonal soundboard, raised neck and tuning pins.
                for (int row = 9; row < 40; row++)
                {
                    int u = column + 24 - (row - 9) * 3 / 5;
                    int v = top + row, width = row > 28 ? 4 : row > 18 ? 3 : 2;
                    RigBox(u - width, v, width * 2 + 1, 1, Ink);
                    RigBox(u - width + 1, v, width * 2 - 1, 1, paint.Body);
                    RigBox(u - 1, v, 1, 1, rim);
                }
                for (int i = 0; i < arch.Length; i++)
                {
                    int v = top + arch[i];
                    RigBox(column + i, v - 2, 1, 6, Ink);
                    RigBox(column + i, v - 1, 1, 4, paint.Body);
                    RigBox(column + i, v - 1, 1, 1, rim);
                    if (i % 2 == 1) RigBox(column + i, v + 1, 1, 1, White);
                }
                RigBox(column - 3, top + 1, 7, 6, Ink);
                RigBox(column - 2, top + 2, 5, 4, rim);
                if (top + 6 <= Deck) FinishDetail(column, top + 4, paint);
            }
            for (int hand = -1; hand <= 1; hand += 2)
            {
                int note = hand < 0 ? bass : melody;
                int over = playing ? (pose.Frame == 2 ? 3 : pose.Frame == 3 ? 2 : 0) : 1;
                int u = column + 4 + note * 2 + over;
                int v = top + 29 - 2 * note - over;
                double reach = Performance.Ease((rise - 0.63) / 0.37) * (1 - s.Bow);
                u += Round((x + hand * 8 - u) * (1 - reach));
                v += Round((y + 13 - v) * (1 - reach));
                s.Joints.Place(hand < 0 ? Joint.LeftWrist : Joint.RightWrist, ref u, ref v);
                if (!PlayingArm(x, y, x + hand * 9, y + 7, u, v, cloth, skin, hand)) continue;
                if (reach > 0.65)
                {
                    Box(u - 2, v - 3, 1, 3, skin);
                    Box(u, v - 4, 1, 3, skin);
                }
            }
        }

        private void HarpPillar(int model, int x, int y, InstrumentPaint p, int rim)
        {
            // A curved outer pillar leaves the plucking plane unchanged.
            for (int i = 3; i <= 40; i++)
            {
                int arc = Math.Max(0, (i - 4) * (38 - i)) / 45;
                int u = x - (model == 1 ? arc : model == 3 ? arc + 1 :
                    model == 4 ? Round(2 * Math.Sin(i * 0.22)) : 0);
                int h = model == 3 ? 1 : 2;
                RigBox(u - h - 1, y + i, 2 * h + 3, 1, Ink);
                RigBox(u - h, y + i, 2 * h + 1, 1, p.Body);
                RigBox(u, y + i, 1, 1, model == 3 ? p.Trim(Aqua) : rim);
                if (model == 1 && i % 5 == 1) RigBox(u - 2, y + i, 5, 1, p.Inlay(Warm));
                if (model == 4 && i % 5 < 2) RigBox(u - 4, y + i, 4, 1, p.Inlay(Rose));
            }
            if (model == 1)
            {
                RigBox(x - 2, y + 1, 4, 11, Ink);
                RigBox(x - 1, y + 1, 2, 10, rim);
            }
            if (model == 2)
            {
                FeatherFan(x, y + 2, -1, p);
                FeatherFan(x, y + 14, -1, p);
            }
            if (model == 3)
            {
                RigBox(x - 3, y + 3, 5, 8, Ink);
                RigBox(x - 2, y + 4, 3, 6, p.Body);
                RigBox(x - 1, y + 5, 1, 4, p.Trim(Aqua));
                RigBox(x - 4, y + 37, 25, 5, Ink);
                RigBox(x - 3, y + 38, 23, 3, p.Body);
                RigBox(x - 3, y + 39, 23, 1, p.Trim(Aqua));
            }
            if (model == 4)
            {
                for (int i = 0; i < 9; i++)
                {
                    int h = 6 - i / 2;
                    RigBox(x + 1 - i, y - h, 1, h + 3, Ink);
                    RigBox(x + 1 - i, y - h + 1, 1, h + 1, p.Body);
                    if (i < 4) RigBox(x + i, y - 6 - i, 2, 6, rim);
                }
                RigBox(x - 9, y, 6, 3, Ink);
                RigBox(x - 8, y + 1, 5, 1, p.Inlay(Rose));
                RigBox(x - 6, y - 2, 4, 2, Ink);
                RigBox(x - 5, y - 2, 2, 1, White);
                RigBox(x - 9, y + 4, 7, 1, rim);
            }
        }
    }
}
