namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The beater lands on the mouth of the bell on count one, rebounds,
        // then lifts above it in preparation for the next accent.
        private static readonly int[] BellLift = { 0, -1, -4, -2, 1, -2, -4, 0 };
        private static readonly int[] BeaterLift = { 0, 3, 12, 8 };

        private void Cowbell(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            int model = instrumentOwner.Model(s.Part);
            var metal = new InstrumentPaint(instrumentOwner, model == 3 ? 0x8089b0 : model == 2 ? 0xfc698e : 0xffaf25);
            int u = x - (s.Dancing ? 12 : 10);
            int v = y + (s.Dancing ? 5 + BellLift[pose.Count & 7] : 13);
            s.Joints.Place(Joint.Bridge, ref u, ref v);
            int neck = v - 5;
            Arm(x - 4, y, x - 8, y + 7, u + 3, neck + 1, cloth, skin);
            // The handle and thumb remain at the same place as the bell lifts.
            Bar(u - 1, neck + 3, u - 1, neck - 1, Ink, 1);
            Bar(u, neck, u + 4, neck, Ink, 1);
            Bar(u, neck, u + 4, neck, metal.Trim(White));
            Box(u + 2, neck - 2, 3, 4, skin);
            Box(u, neck + 1, 3, 2, skin);

            if (model == 2)
            {
                Bar(u - 6, neck + 2, u + 5, neck + 2, Ink, 1);
                Bar(u - 6, neck + 2, u + 5, neck + 2, metal.Trim(Gold));
                BellShell(u - 7, neck + 3, 5, 10, 2, metal);
                BellShell(u + 4, neck + 3, 5, 11, 2, metal);
            }
            else BellShell(u, neck + 2, model == 3 ? 9 : 7, 11, model, metal);

            int lift = s.Dancing ? BeaterLift[pose.Frame] : -3;
            int wrist = x + (s.Dancing ? 7 + lift / 3 : 11);
            int height = v + (s.Dancing ? 5 - lift / 3 : -2);
            int point = u + (s.Dancing ? (model == 2 && (pose.Count & 1) == 0 ? -2 : 6) + lift / 3 : 9);
            int tip = v + 6 - lift;
            s.Joints.Place(Joint.RightWrist, ref wrist, ref height);
            s.Joints.Place(Joint.RightStick, ref point, ref tip);
            if (!PlayingArm(x, y, x + 11, y + 5, wrist, height, cloth, skin)) return;
            Bar(wrist + 3, height + lift / 5, point, tip, Ink, 1);
            Bar(wrist + 3, height + lift / 5, point, tip, metal.Inlay(Warm));
            Oval(point, tip, 2, 2, Ink);
            Oval(point, tip, 1, 1, metal.Trim(White));
            Box(wrist - 1, height - 2, 3, 4, skin);
            if (s.Dancing && pose.Frame == 0 && s.Motion > 0.8)
                Spark(point + 1, tip - 2, 2, metal.Trim(Warm));
        }

        private void BellShell(int u, int y, int width, int h, int model, InstrumentPaint paint)
        {
            int shade = Mix(paint.Body, Ink, 0.48), trim = paint.Trim(Warm);
            int inner = paint.Inlay(model == 1 ? Rose : model == 3 ? Aqua : Gold);
            for (int j = 0; j < h; j++)
            {
                int half = model == 3 ? width - (j == 0 ? 2 : 0) : width - (h - j) * width / (h * 2);
                Box(u - half, y + j, 2 * half + 1, 1, Ink);
                if (j == 0) continue;
                Box(u - half + 1, y + j, 2 * half - 1, 1, shade);
                Box(u - half + 2, y + j, 2 * half - 3, 1, paint.Body);
                Dot(u - half + 2, y + j, j < 4 ? White : trim);
                if (j >= h - 2) Dot(u + half - 2, y + j, trim);
            }
            Oval(u, y + h, width + 1, 2, Ink);
            Oval(u, y + h, width, 1, trim);
            Box(u - width + 1, y + h, 2 * width - 1, 1, Ink);
            if (model == 1)
            {
                for (int d = -1; d <= 1; d += 2)
                {
                    Bar(u + 3 * d, y, u + 8 * d, y + 6, Ink, 1);
                    Bar(u + 3 * d, y, u + 8 * d, y + 6, inner);
                    Oval(u + 5 * d, y, 4, 3, Ink);
                    Oval(u + 5 * d, y, 3, 2, inner);
                    Box(u + 5 * d - 1, y - 1, 2, 1, trim);
                }
                Oval(u, y + 1, 2, 2, Ink);
                Oval(u, y + 1, 1, 1, trim);
            }
            else if (model == 2)
            {
                Oval(u, y + 5, 1, 2, trim);
                Oval(u, y + 5, 2, 1, trim);
                Dot(u, y + 5, inner);
            }
            else if (model == 3)
            {
                for (int i = -6; i <= 6; i += 3)
                {
                    Box(u + i, y + 2, 2, 5, Ink);
                    Box(u + i, y + 3, 1, 3, inner);
                }
                Box(u - 7, y + 8, 15, 1, trim);
            }
            else if (model == 4)
            {
                for (int d = -1; d <= 1; d += 2)
                {
                    int a = u + d * 5;
                    Bar(a, y + 4, a + d * 4, y + 1, Ink, 2);
                    Bar(a + d * 4, y + 1, a + d * 6, y - 5, Ink, 1);
                    Bar(a, y + 4, a + d * 4, y + 1, trim, 1);
                    Bar(a + d * 4, y + 1, a + d * 6, y - 5, White);
                    Dot(u + 2 * d, y + 5, Ink);
                    Dot(u + 3 * d, y + 4, Ink);
                }
            }
            FinishDetail(u, y + 5, paint);
        }

        // Offset flourishes keep the two hands alternating. Both shakers
        // come down together at the end of each four-count.
        private static readonly int[] ShakeArc = { 0, 2, 7, 12, 14, 12, 8, 3 };
        private void Maracas(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            int model = instrumentOwner.Model(s.Part);
            var paint = new InstrumentPaint(instrumentOwner, model == 2 ? 0xffaa15 : model == 3 ? 0x13cba6 : 0xf45160);
            for (int side = -1; side <= 1; side += 2)
            {
                bool opposite = side > 0 && pose.Count % 4 != 3;
                int phase = (pose.Count * 4 + pose.Frame + (opposite ? 4 : 0)) & 7;
                int lift = s.Dancing ? ShakeArc[phase] : 0;
                int wrist = x + side * (s.Dancing ? 11 + lift / 3 : 9);
                int height = y + (s.Dancing ? 6 - lift : 12);
                int u = wrist + side * (s.Dancing ? 7 - lift / 3 : 8);
                int v = height + (s.Dancing ? -7 - lift / 4 : 5);
                s.Joints.Place(side < 0 ? Joint.LeftWrist : Joint.RightWrist, ref wrist, ref height);
                s.Joints.Place(side < 0 ? Joint.LeftStick : Joint.RightStick, ref u, ref v);
                if (!PlayingArm(x, y, x + side * 11, y + 8 - lift / 2, wrist, height, cloth, skin, side)) continue;
                Bar(wrist, height, u, v, Ink, 2);
                Bar(wrist, height, u, v, paint.Trim(Warm), 1);
                Bar(wrist, height + 1, u, v + 1, paint.Inlay(0x99454d));
                Oval(wrist, height, 2, 2, Ink);
                Oval(wrist, height, 1, 1, skin);
                Box(wrist - 1, height - 2, 3, 2, skin);
                ShakerHead(u, v, side, model, paint);
                if (s.Dancing && lift >= 13 && s.Motion > 0.8) Spark(u + side * 8, v - 4, 2, paint.Trim(Ice));
            }
        }

        private void ShakerHead(int x, int y, int side, int model, InstrumentPaint paint)
        {
            int trim = paint.Trim(0xffed97), shade = Mix(paint.Body, Ink, 0.45);
            int accent = paint.Inlay(model == 3 ? Aqua : 0x20ce77);
            if (model == 3)
            {
                Box(x - 6, y - 6, 13, 13, Ink);
                Box(x - 5, y - 5, 11, 11, shade);
                Box(x - 5, y - 5, 9, 9, paint.Body);
                Box(x - 4, y - 5, 8, 1, trim);
                for (int k = -1; k <= 1; k += 2)
                {
                    Box(x + 3 * k - 1, y - 2, 2, 4, Ink);
                    Dot(x + 3 * k, y - 2, White);
                    Box(x + k * 3 - 1, y + 3, 3, 1, accent);
                }
            }
            else if (model == 4)
            {
                for (int j = -8; j <= 6; j++)
                {
                    int r = j < -4 ? 9 + j : j < 2 ? 5 : j < 5 ? j + 4 : 2;
                    Box(x - r, y + j, 2 * r + 1, 1, Ink);
                    if (r > 1) Box(x - r + 1, y + j, 2 * r - 1, 1, j < -4 || j > 4 ? trim : shade);
                    if (j >= -4 && j <= 4) Box(x - 3, y + j, 6, 1, paint.Body);
                }
                Oval(x, y - 1, 3, 3, Ink);
                Oval(x, y - 1, 2, 2, Ice);
                Dot(x - 1, y - 2, White);
            }
            else
            {
                int h = model == 2 ? 7 : 6;
                Oval(x, y, 6, h + 1, Ink);
                Oval(x, y, 5, h, shade);
                Oval(x - 1, y - 1, 4, h - 1, paint.Body);
                if (model == 0)
                {
                    for (int k = -1; k <= 1; k += 2)
                        Bar(x - 5, y - side * 2 + k, x + 5, y + side * 2 + k, k < 0 ? accent : trim, 1);
                }
                else
                {
                    int length = model == 2 ? 6 : 2;
                    for (int i = -1; i <= 1; i++)
                    {
                        int u = x + i * (model == 2 ? 4 : 6), v = y - h - length + i * i * 2;
                        Bar(x, y - 4, u, v, Ink, 2);
                        Bar(x, y - 4, u, v, accent, 1);
                    }
                    for (int j = -2; j <= 4; j += 3)
                    for (int k = -3; k <= 3; k += 3)
                    {
                        int u = x + k + (j == 1 ? 1 : 0);
                        Dot(u, y + j, trim);
                        if (model == 2) Dot(u + 1, y + j + 1, shade);
                    }
                }
                Box(x - 3, y - 3, 2, 2, White);
            }
            FinishDetail(x, y, paint);
        }
    }
}
