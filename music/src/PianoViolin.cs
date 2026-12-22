using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private static readonly int[] BassKeys = { 2, 4, 1, 3, 2, 1, 4, 3 };
        private static readonly int[] MelodyKeys = { 9, 11, 12, 10, 8, 9, 11, 13, 12, 10, 9, 8, 10, 11, 12, 9 };

        // Pitch rises to the musician's right. The left dock mirrors the entire
        // stage after drawing, so reverse just this axis before that pass.
        private int KeyDirection { get { return alignment == 0 ? 1 : -1; } }

        // Each natural spans three pixels. Leave the white ends by the hands
        // and anchor the groups of two and three sharps at the audience edge.
        private void KeyColumn(int x, int y, int height, int column, int count, int color, int floor = H)
        {
            int key = column / 3, part = column % 3;
            int visible = Math.Min(height, floor - y);
            Box(x, y, 1, visible, part == 2 ? 0x9b98bc : color);
            if (part != 0 && key + 1 < count && key % 7 != 2 && key % 7 != 6)
                Box(x, y + height / 2, 1, visible - height / 2, Rim);
        }

        private void PianoRow(int y, int bass, int melody, int highlight)
        {
            for (int i = 0; i < 45; i++)
            {
                int key = i / 3;
                bool chord = bass >= 0 && (key == bass || key == bass + 2);
                int color = chord ? Gold : key == melody ? highlight : White;
                int press = (chord || key == melody) ? 1 : 0;
                KeyColumn(Center + KeyDirection * (i - 22), y + press, 5, i, 15, color, Deck + 1);
            }
        }

        private void StagePiano(Performance s, int x, int y, int cloth, int skin)
        {
            double rise = RigRise(s);
            var pose = s.Pose;
            bool play = s.Dancing && rise >= 0.99;
            int bass = play ? BassKeys[(pose.Count + (pose.Frame == 3 ? 1 : 0)) / 2 % 8] : 3;
            int melody = play ? MelodyKeys[(pose.Count + (pose.Frame == 3 ? 1 : 0)) % 16] : 11;
            int height = Round(26 * rise);
            int top = Deck - height;
            int model = instrumentOwner.Model(PerformanceMode.Piano);
            var paint = new InstrumentPaint(instrumentOwner, Mix(cloth, Ice, 0.35));
            if (height > 0 && height < 9)
            {
                // Slide the keys through the deck before unfolding the stand.
                int width = Math.Min(26, height * 6);
                Box(Center - width, top, 2 * width + 1, height + 1, Ink);
                Box(Center - width + 1, top + 1, 2 * width - 1, 1, paint.Body);
                if (height > 3) PianoRow(top + 3, -1, -1, White);
            }
            else if (height >= 9)
            {
                if (model != 0) PianoCase(top, model, paint, pose.Frame);
                else
                {
                    // Folding X stand, rubber feet and a brass pivot.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int foot = Center + side * 18;
                        Bar(foot, Deck - 1, Center - side * 15, top + 7, Ink, 1);
                        Bar(foot, Deck - 1, Center - side * 15, top + 7, paint.Trim(Edge));
                        Box(foot - 4, Deck - 1, 9, 2, Ink);
                        Box(foot - 2, Deck - 1, 5, 1, Steel);
                    }
                    Oval(Center, (Deck + top + 6) / 2, 2, 2, Ink);
                    Oval(Center, (Deck + top + 6) / 2, 1, 1, paint.Inlay(Gold));
                }
                Box(Center - 26, top, 53, 10, Ink);
                Box(Center - 27, top + 2, 55, 6, Ink);
                Box(Center - 25, top + 1, 51, 1, paint.Body);
                if (paint.Finish != 0)
                {
                    // A segmented light strip or brass edging with pearl studs.
                    Box(Center - 25, top + 9, 51, 1, paint.Trim(Edge));
                    for (int i = -24; i <= 24; i += 6)
                    {
                        if (paint.Neon) Box(Center + i - 1, top + 9, 3, 1, paint.Inlay(Rose));
                        else Dot(Center + i, top + 9, White);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    int end = Center + side * 25;
                    Box(end - 1, top + 2, 3, 6, paint.Tinted ? paint.Body : Steel);
                    Box(end, top + 3, 1, 4, paint.Trim(Lilac));
                    Dot(end, top + 3, play ? Gold : Ice);
                    FinishDetail(end, top + 4, paint);
                }
                // Two octaves and a high C. The left hand sustains a dyad
                // while the right plays a separate line and lifts for pickups.
                bool chord = play && (pose.Count % 2 == 0 || pose.Frame < 3);
                PianoRow(top + 3, chord ? bass : -1, play && pose.Frame < 2 ? melody : -1, Aqua);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                bool bassHand = side == -KeyDirection;
                if (rise < 0.60 || s.Bow > 0.12)
                {
                    PlayingArm(x, y, x + side * 9, y + 6, x + side * 8, y + 13, cloth, skin, side);
                    continue;
                }
                int lift = !play ? 1 : bassHand ? (pose.Frame == 3 && pose.Count % 2 == 1 ? 4 : 0) :
                    pose.Frame == 3 ? 5 : pose.Frame == 2 ? 2 : 0;
                int wrist = Center + KeyDirection * ((bassHand ? bass + 1 : melody) - 7) * 3;
                int v = top + 1 - lift;
                double reach = Performance.Ease((rise - 0.60) / 0.40);
                wrist += Round((x + side * 8 - wrist) * (1 - reach));
                v += Round((y + 13 - v) * (1 - reach));
                s.Joints.Place(side < 0 ? Joint.LeftWrist : Joint.RightWrist, ref wrist, ref v);
                // Let the elbow open on distant keys and tuck in for the center ones.
                int spread = Math.Max(0, (wrist - x) * side);
                int elbowX = x + side * Math.Min(14, 8 + spread / 3);
                int elbowY = y + Math.Max(3, 8 - spread / 5 - lift / 2);
                if (!PlayingArm(x, y, elbowX, elbowY, wrist, v, cloth, skin, side)) continue;
                if (reach < 0.6) continue;
                int span = bassHand ? 3 : 1;
                Bar(wrist, v, wrist - span, v + 3, skin);
                Bar(wrist, v, wrist + span, v + 3, skin);
                if (play && s.Motion > 0.8 && !bassHand && pose.Frame == 0) Spark(wrist + KeyDirection, top + 7, 1, Ice);
            }
        }

        private void PianoCase(int top, int model, InstrumentPaint p, int frameIndex)
        {
            int edge = p.Trim(model <= 2 ? Gold : Aqua), accent = p.Inlay(model <= 2 ? Warm : Rose);
            int wood = Mix(p.Body, Ink, 0.42);
            if (model <= 2)
            {
                // A solid spinet and a curved apron with a pair of wing tips.
                RigBox(Center - 23, top + 8, 47, model == 1 ? 17 : 7, Ink);
                for (int i = -22; i <= 22; i++)
                {
                    int h = model == 1 ? 15 : 9 - Math.Abs(i) / 5;
                    RigBox(Center + i, top + 9, 1, h, model == 1 ? wood : Ink);
                    RigBox(Center + i, top + 9, 1, h - 2, p.Body);
                    RigBox(Center + i, top + 7 + h, 1, 1, edge);
                    if (model == 1 && (i + 24) % 12 == 0) RigBox(Center + i, top + 10, 1, 11, wood);
                }
                if (top + 16 <= Deck) FinishDetail(Center, top + 13, p);
                for (int i = -1; i <= 1; i++)
                    RigBox(Center + 4 * i - 1, top + 22, 3, 4, edge);
            }
            else if (model == 3)
            {
                RigBox(Center - 22, top + 10, 45, 8, Ink);
                RigBox(Center - 21, top + 11, 43, 6, wood);
                for (int i = -6; i <= 6; i++)
                {
                    RigBox(Center + i * 3 - 1, top + 12, 2, 4, Ink);
                    RigBox(Center + i * 3 - 1, top + 12 + ((i + frameIndex) & 3), 2, 1, (i & 1) == 0 ? edge : accent);
                }
            }
            else
            {
                RigBox(Center - 29, top + 11, 59, 10, Ink);
                RigBox(Center - 28, top + 12, 57, 8, p.Body);
                PianoRow(top + 13, -1, 7 + frameIndex, edge);
                RigBox(Center - 27, top + 19, 55, 1, accent);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int leg = Center + side * (model == 2 ? 20 : 24);
                RigBox(leg - 2, top + 9, 5, 18, Ink);
                RigBox(leg - 1, top + 10, 3, 15, p.Body);
                RigBox(leg - 1, top + 11, 1, 13, edge);
                RigBox(leg - 3, top + 24, 7, 3, Ink);
                RigBox(leg - 2, top + 25, 5, 1, edge);
                if (model == 1)
                {
                    // Raised cheek blocks over turned legs.
                    RigBox(leg - 3, top - 4, 7, 5, Ink);
                    RigBox(leg - 2, top - 3, 5, 3, p.Body);
                    RigBox(leg - 1, top - 3, 3, 1, White);
                }
                if (model == 2) FeatherFan(leg, top + 5, side, p);
                if (model == 3)
                {
                    int end = Center + side * 29;
                    RigBox(end - 3, top - 1, 7, 15, Ink);
                    RigBox(end - 2, top, 5, 13, p.Body);
                    for (int j = 0; j < 4; j++)
                        RigBox(end - 1, top + j * 3 + 1, 3, 2, frameIndex == j ? White : accent);
                }
            }
        }

        // Cross the strings at the bridge on every drawing. Reversing the
        // stroke changes the reach of the bow arm, not its contact point.
        private static readonly int[] BowReach = { 7, 10, 14, 18, 19, 16, 12, 8 };
        private static readonly int[] FingerPositions = { 19, 17, 18, 21, 19, 18, 16, 17 };
        private static readonly int[] ViolinProfile = { 2, 4, 5, 5, 5, 5, 4, 3, 2, 2, 2, 3, 4, 4, 4, 3, 2 };
        private static readonly int[][] ViolinCuts = {
            ViolinProfile,
            new[] { 1, 3, 5, 6, 6, 6, 6, 5, 4, 4, 4, 4, 4, 4, 4, 3, 1 },
            new[] { 3, 7, 8, 8, 7, 6, 5, 4, 2, 3, 4, 6, 7, 7, 7, 5, 2 },
            new[] { 3, 5, 6, 6, 6, 6, 5, 3, 2, 2, 3, 4, 5, 5, 5, 4, 3 },
            new[] { 8, 7, 5, 4, 5, 5, 4, 3, 2, 3, 4, 5, 5, 4, 3, 4, 6 }
        };

        private void Violin(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            bool play = s.Dancing;
            // The selected hand draws the bow. The other shoulder supports
            // the violin, even when docking reflects the entire stage.
            int neck = NeckSide, bow = -neck;
            int bridgeX = x + neck * 8, bridgeY = y + (play ? 4 : 7) + Round(3 * s.Bow);
            double slope = play ? 0.30 + (pose.Count % 4 < 2 ? 0.08 : -0.04) : 0.16;
            int stop = play ? FingerPositions[pose.Count % 8] : 18;
            s.Joints.Place(Joint.Bridge, ref bridgeX, ref bridgeY);
            slope = s.Joints.Slope(slope);
            stop = s.Joints.Value(Joint.Fret, stop);
            int fingerX = x + neck * stop, fingerY = bridgeY + Round(neck * (fingerX - bridgeX) * slope);
            Arm(x + neck * 4, y, x + neck * 11, y + 10, fingerX, fingerY + 2, cloth, skin);

            // Maple bouts, narrow waist and ebony fingerboard. The curled
            // scroll and two pairs of pegs sit beyond the player's hand.
            var paint = new InstrumentPaint(instrumentOwner, 0xf78530);
            int model = instrumentOwner.Model(PerformanceMode.Violin);
            int shadow = paint.Tinted ? Mix(paint.Body, Ink, 0.46) : 0xa43927;
            for (int i = -9; i <= 21; i++)
            {
                int u = bridgeX + neck * i, v = bridgeY + Round(i * slope);
                int r = i < 8 ? ViolinCuts[model][i + 9] : 1;
                if (model == 3 && i < 8)
                {
                    Box(u, v - 2, 1, 5, Ink);
                    Box(u, v - 1, 1, 3, paint.Body);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Box(u, v + side * r - 1, 1, 3, Ink);
                        Dot(u, v + side * r, paint.Trim(Ice));
                    }
                    Dot(u, v, paint.Inlay(White));
                    continue;
                }
                Box(u, v - r - 1, 1, 2 * r + 3, Ink);
                if (i < 8)
                {
                    Box(u, v - r, 1, r * 2 + 1, shadow);
                    Box(u, v - r, 1, r * 2 - 1, paint.Body);
                    Dot(u, v - r, paint.Trim(Gold));
                    if (paint.Finish != 0) Dot(u, v + r - 1, paint.Inlay(Gold));
                    if (i == -2 || i == 3) Dot(u, v + 2, Ink);
                    if (model == 1)
                    {
                        Dot(u, v + r - 1, paint.Trim(Warm));
                        if (i == -5 || i == 4) Spark(u, v + 2, 1, paint.Inlay(Rose));
                    }
                    if (model == 2)
                    {
                        Dot(u, v + r, White);
                        for (int j = -r + 2; j < r; j += 4)
                            Dot(u, v + j, (i & 1) == 0 ? paint.Inlay(Rose) : paint.Trim(Ice));
                    }
                    if (model == 4)
                    {
                        Dot(u, v + r - 1, paint.Inlay(Rose));
                        if (i % 3 == 0) Dot(u, v + r, Ice);
                    }
                }
                if (i > 1 || i < -3) Box(u, v - 1, 1, 3, Night);
                if (i > 17) Box(u, v + (i % 2 == 0 ? -3 : 1), 1, 3, paint.Trim(Gold));
                Dot(u, v, paint.Trim(Warm));
            }
            FinishDetail(bridgeX + bow * 5, bridgeY - Round(5 * slope) + 1, paint);
            int scrollY = bridgeY + Round(22 * slope);
            int scrollX = bridgeX + neck * 22;
            Oval(scrollX, scrollY, 2, 2, Ink);
            Oval(scrollX, scrollY, 1, 1, paint.Tinted ? paint.Body : 0xe65e24);
            Dot(scrollX + neck, scrollY - 1, Gold);
            Box(fingerX - (neck > 0 ? 1 : 2), fingerY + 1, 4, 2, skin);
            Box(fingerX + neck, fingerY - 1, 1, 3, skin);
            Dot(fingerX + bow, fingerY, skin);

            int reach = play ? BowReach[(pose.Count % 2) * 4 + pose.Frame] : 12;
            double angle = slope + 0.40;
            int gripX = play ? bridgeX + bow * Round(reach * angle) : x + bow * 11;
            int gripY = play ? bridgeY + reach : y + 11;
            int tipX = play ? bridgeX + neck * Round((28 - reach) * angle) : x + bow * 20;
            int tipY = play ? bridgeY - (28 - reach) : Deck - 1;
            s.Joints.Place(bow < 0 ? Joint.LeftWrist : Joint.RightWrist, ref gripX, ref gripY);
            s.Joints.Place(Joint.BowTip, ref tipX, ref tipY);
            if (Waving)
            {
                WaveArm(x, y, x + bow * 11, y + reach / 2, gripX, gripY, cloth, skin, bow);
                return;
            }
            Arm(x + bow * 4, y, x + bow * 11, y + reach / 2, gripX, gripY, cloth, skin);
            Bar(tipX, tipY, gripX, gripY, Ink, 1);
            Bar(tipX, tipY, gripX, gripY, White);
            Bar(tipX + bow, tipY, gripX + bow, gripY, paint.Trim(paint.Tinted ? paint.Body : 0xe18b3c));
            Box(tipX - 1, tipY, 3, 1, paint.Inlay(Gold));
            if (model == 4)
            {
                for (int k = 0; k < 6; k++)
                {
                    int tx = tipX + bow * k;
                    Box(tx, tipY - k / 2 - 1, 1, 6 - k / 2, Ink);
                    Box(tx, tipY - k / 2, 1, 4 - k / 2, paint.Body);
                }
                Dot(tipX + bow * 2, tipY + 1, White);
                Bar(tipX + bow, tipY + 1, tipX + neck * 3, tipY - 2, paint.Trim(Gold));
                Bar(tipX + neck, tipY, tipX + neck * 4, tipY + 1, paint.Inlay(Rose));
            }
            if (paint.Gilded)
            {
                Dot(tipX, tipY - 1, Gold);
                Dot(tipX, tipY, White);
                Dot(tipX, tipY + 1, Gold);
            }
            Box(gripX - (bow > 0 ? 1 : 2), gripY - 1, 4, 3, skin);
            Box(gripX + bow - 1, gripY + 2, 3, 2, Ink);
            Dot(gripX + bow, gripY + 2, Gold);
            if (play && s.Motion > 0.8 && pose.Frame == 0 && pose.Count % 4 == 0)
                Spark(bridgeX + neck, bridgeY, 1, Warm);
        }
    }
}
