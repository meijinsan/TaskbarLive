namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void Flute(Performance s, int x, int y, int cloth, int skin)
        {
            var line = WindPosition(s, x, y);
            var pose = s.Pose;
            int u = line.X, v = line.Y;
            int model = instrumentOwner.Model(s.Part);
            var paint = new InstrumentPaint(instrumentOwner, model == 1 ? 0xe7a44e :
                model == 2 ? 0x32c891 : model == 3 ? 0x8663cc : 0x89c8f6);
            int trim = paint.Trim(White), detail = paint.Inlay(Gold);
            int length = model == 1 ? 21 : 25;
            int arm = u - 12, hand = line.At(12);
            // Support the flute on the thumbs. Fingers lift above the holes
            // in two groups, tapping out a different pattern at the far end.
            Arm(x - 4, y, x - 15, y + 6, arm, hand + 2, cloth, skin);
            bool playing = PlayingArm(x, y, u + 11, y + 7, u + 1, v + 3, cloth, skin);
            if (model == 4)
            {
                Bar(u + 1, v + 6, u - 20, line.At(20) + 6, Ink, 2);
                Bar(u + 1, v + 6, u - 20, line.At(20) + 6, paint.Body, 1);
                Bar(u + 1, v + 5, u - 20, line.At(20) + 5, trim);
                for (int k = 0; k < 6; k++)
                {
                    int a = k * 3;
                    Dot(u - a, line.At(a) + 6, Ink);
                }
            }
            Bar(u + 2, v, u - length, line.At(length), Ink, 2);
            Bar(u + 2, v, u - length, line.At(length), paint.Body, 1);
            Bar(u + 2, v - 1, u - length, line.At(length) - 1, trim);
            for (int i = 0; i < 3; i++)
            {
                int d = length - i * (model == 1 ? 7 : 2);
                Box(u - d, line.At(d) - 2, 2, model == 4 && i == 2 ? 11 : 5, i == 1 ? Ink : detail);
            }
            int end = u - length, tail = line.At(length);
            if (model == 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    int a = end + i * 2, b = tail + (i % 2 == 0 ? -5 : 4);
                    Bar(a + 2, tail, a, b, Ink, 1);
                    Bar(a + 2, tail, a, b, paint.Body);
                    Oval(a, b, 3, 2, paint.Inlay(0x67ea7a));
                }
                Oval(end, tail, 2, 5, paint.Trim(Rose));
                Oval(end, tail, 5, 2, paint.Trim(Rose));
                Spark(end, tail, 1, White);
            }
            else if (model == 3)
            {
                for (int k = 0; k < 10; k++)
                {
                    int t = k / 2;
                    Box(end - 4 + k, tail - t, 1, t + 3, Ink);
                    if (t == 0) continue;
                    Box(end - 4 + k, tail - t + 1, 1, t + 1, paint.Body);
                    Dot(end - 4 + k, tail - t + 1, trim);
                }
                Bar(end + 4, tail - 6, end + 7, tail + 6, Ink, 1);
                Bar(end + 4, tail - 6, end + 7, tail + 6, detail);
            }
            if (!s.Dancing || s.Singing)
            {
                Bar(u + 1, v, u + 10, line.At(-10), Ink, 2);
                Bar(u + 1, v, u + 10, line.At(-10), paint.Body, 1);
                Box(u + 10, line.At(-10) - 1, 1, 3, trim);
            }
            FinishDetail(end + 4, line.At(length - 4), paint);
            for (int i = 0; i < 6; i++)
            {
                int d = i * 3 + (i < 3 ? -1 : 1), a = u - d, b = line.At(d);
                bool up = s.Dancing && !s.Singing && (i + pose.Frame + pose.Count * 2) % 5 < 2;
                Box(a - 1, b, 2, 1, Ink);
                if (!up) Box(a - 1, b - 1, 2, 2, trim);
                if (i < 3 && !playing) continue;
                Box(a - 1, b + 2, 2, 2, skin);
                Box(a - 1, b - (up ? 4 : 2), 2, 3, skin);
            }
            if (s.Dancing && !s.Singing && pose.Frame == 0 && s.Motion > .8 && (pose.Count & 1) == 1)
                Spark(end, tail - 5, 1, Ice);
        }

        private static readonly int[] Bellows = { 0, 2, 4, 7, 8, 10, 8, 6, 5, 4, 2, 0, 1, 3, 2, 1 };
        private static readonly int[] Melody = { 0, 3, 2, 1, 5, 4, 3, 6 };

        private void Accordion(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            int model = instrumentOwner.Model(s.Part);
            var paint = new InstrumentPaint(instrumentOwner, model == 1 ? 0xff5088 :
                model >= 3 ? 0x686fc1 : 0xcb3245);
            int shell = paint.Body, trim = paint.Trim(Warm), accent = paint.Inlay(Gold);
            int shade = Mix(shell, Ink, .42);
            int reach = s.Joints.Value(Joint.Stroke, s.Dancing ? Bellows[pose.Count % 4 * 4 + pose.Frame] : 1);
            int a = x - 11, b = x + 7 + reach, v = y + (s.Dancing ? 6 : 11);
            s.Joints.Place(Joint.Bridge, ref a, ref v);
            int key = s.Dancing ? Melody[(pose.Count + pose.Frame / 3) & 7] : 3;
            int finger = v + key * 2 - 6, button = v + (s.Dancing ? (pose.Count % 3 - 1) * 3 : 0);
            s.Joints.Place(Joint.LeftWrist, ref a, ref finger);
            s.Joints.Place(Joint.RightWrist, ref b, ref button);
            Arm(x - 4, y, a - 7, v + 5, a - 4, finger, cloth, skin);
            bool playing = PlayingArm(x, y, b + 8 - reach / 4, v + 6, b + 5, button, cloth, skin);
            // The keyboard stays close to the chest. The bass end travels
            // with the wrist, spreading a fixed number of bellows folds.
            Box(a + 3, v - 7, b - a - 6, 15, Ink);
            for (int i = 0; i <= 6; i++)
            {
                int p = a + 4 + ((b - a - 8) * i) / 6;
                Box(p, v - 7, 1, 15, shade);
                Box(p, v - 5, 1, 9, paint.Inlay(Lilac));
                Dot(p, v - 6, trim);
                if (model == 4)
                    Box(p, v + (i % 3 == 0 ? -2 : 0), 2, 2, Aqua);
            }
            Box(a - 4, v - 9, 10, 19, Ink);
            Box(a - 3, v - 8, 8, 17, shell);
            Box(a + 2, v - 8, 1, 17, trim);
            Box(a - 2, v - 7, 4, 15, Ink);
            for (int i = 0; i < 8; i++)
            {
                int row = v - 7 + i * 2;
                Box(a - 2, row, 4, 1, key == i ? accent : White);
                if (i != 2 && i != 6 && i != 7) Box(a, row + 1, 2, 1, shade);
            }
            int h = model == 3 ? 11 : 9;
            Box(b - 5, v - h, 11, h * 2 + 1, Ink);
            Box(b - 4, v - h + 1, 9, h * 2 - 1, shell);
            Box(b - 4, v - h + 1, 1, h * 2 - 1, trim);
            if (model == 0)
            {
                for (int i = -6; i <= 6; i += 3)
                {
                    Box(b - 2, v + i, 2, 2, trim);
                    Box(b + 1, v + i, 2, 2, accent);
                }
            }
            else if (model == 1)
            {
                Oval(b - 2, v - 4, 4, 4, trim);
                Oval(b + 2, v - 4, 4, 4, trim);
                for (int i = 0; i < 6; i++)
                {
                    Box(b - 5 + i, v - 1 + i, 11 - i * 2, 1, trim);
                    if (i < 4) Box(b - 3 + i, v - 2 + i, 7 - i * 2, 1, paint.Inlay(Rose));
                }
                Oval(b - 2, v - 4, 2, 2, paint.Inlay(Rose));
                Oval(b + 2, v - 4, 2, 2, paint.Inlay(Rose));
            }
            else if (model == 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    int u = b - 3 + (i % 2) * 4, w = v - 9 + 4 * i;
                    Oval(u, w, 3, 3, Ink);
                    Oval(u, w, 2, 3, trim);
                    Oval(u, w, 3, 2, trim);
                    Oval(u, w, 1, 1, paint.Inlay(Rose));
                }
                for (int side = -1; side <= 1; side += 2)
                    Bar(a + 1, v + side * 8, a + 7, v + side * 11, trim, 1);
            }
            else if (model == 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int center = v + side * 5;
                    Oval(b, center, 4, 4, Ink);
                    Oval(b, center, 3, 3, accent);
                    Oval(b, center, 2, 2, shade);
                    Dot(b, center, White);
                }
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    int u = b - 3 + 4 * i;
                    Bar(u, v - 8, u + 5, v - 12, Ink, 2);
                    Bar(u, v - 8, u + 5, v - 12, accent, 1);
                }
                Bar(b + 2, v - 7, b - 2, v, trim, 1);
                Bar(b - 2, v, b + 2, v, trim, 1);
                Bar(b + 2, v, b - 2, v + 6, trim, 1);
                Bar(b + 2, v + 6, b + 6, v + 11, accent, 1);
            }
            FinishDetail(a + 3, v - 4, paint);
            Box(a - 5, finger - 2, 3, 5, skin);
            Box(a - 3, finger - 1, 3, 1, skin);
            Box(a - 3, finger + 1, 2, 1, skin);
            if (!playing) return;
            Box(b + 4, button - 1, 3, 5, skin);
            Box(b + 2, button - 1, 3, 2, skin);
            Dot(b + 3, button + 2, skin);
        }
    }
}
