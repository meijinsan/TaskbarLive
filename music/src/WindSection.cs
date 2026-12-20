using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // All distances run from the player's cheek towards the left edge
        // of the stage. The same projected line locates keys, hands and bell.
        private struct WindLine
        {
            public int X, Y, Rise;
            public int At(int distance) { return Y - Round(Rise * distance / 20.0); }
        }

        private static readonly int[] HornLift = { 0, 2, 1, 4, 1, -2, 2, 5 };
        private static readonly int[] SlideReach = { 0, 4, 8, 3, 5, 0, 4, 8 };
        private static readonly int[] TrumpetFingers = { 1, 6, 2, 5, 0, 3, 2, 4 };

        private static WindLine WindPosition(Performance s, int x, int y)
        {
            bool playing = s.Dancing && !s.Singing;
            var pose = s.Pose;
            int lift = playing ? HornLift[pose.Count & 7] + (pose.Frame == 3 ? 1 : 0) : -7;
            bool flute = s.Part == PerformanceMode.Flute;
            int u = x - (playing ? 10 : 4), v = y + (playing ? -3 : s.Dancing ? 4 : 10);
            s.Joints.Place(Joint.Bridge, ref u, ref v);
            return new WindLine { X = u, Y = v, Rise = s.Joints.Value(Joint.Stroke, flute ? lift / 2 : lift) };
        }

        // The near end is in front of the chin. Once singing starts, the
        // boom mic stays visible and the whole instrument drops to the chest.
        private void WindMouthpiece(Performance s, int x, int y, int hx, int hy, bool front)
        {
            if (!s.Dancing || s.Singing) return;
            var line = WindPosition(s, x, y);
            int lip = hx - (front ? 1 : 3), top = hy + 5;
            bool flute = s.Part == PerformanceMode.Flute;
            var paint = new InstrumentPaint(instrumentOwner, flute ? 0x96d8fa : 0xffb733);
            int end = flute ? lip + 6 : lip - 1;
            Bar(line.X, line.Y, end, top + 1, Ink, 1);
            Bar(line.X, line.Y, end, top + 1, flute ? paint.Body : paint.Trim(Warm));
            if (flute)
            {
                Box(end - 1, top, 2, 3, paint.Trim(White));
                Dot(lip, top + 1, Ink);
            }
            else
            {
                Box(end, top, 2, 3, Ink);
                Box(end, top, 1, 2, paint.Trim(White));
            }
        }

        private void Brass(Performance s, int x, int y, int cloth, int skin)
        {
            bool slide = s.Part == PerformanceMode.Trombone;
            var line = WindPosition(s, x, y);
            int u = line.X, v = line.Y;
            var pose = s.Pose;
            int model = instrumentOwner.Model(s.Part);
            var paint = new InstrumentPaint(instrumentOwner, model == 3 ? 0x909dcc : 0xffb733);
            int trim = paint.Trim(Warm), shade = Mix(paint.Body, Ink, 0.48);
            int reach = 0;
            if (slide && s.Dancing && !s.Singing)
            {
                int k = pose.Count & 7, a = SlideReach[k], b = SlideReach[(k + 1) & 7];
                reach = pose.Frame < 2 ? a : pose.Frame == 2 ? (2 * a + b) / 3 : (a + 2 * b) / 3;
            }
            reach = s.Joints.Value(Joint.Fret, reach);
            int far = slide ? 6 + reach : 8;
            int handY = line.At(far) + (slide ? 9 : -1);
            Arm(x - 4, y, u - far / 2, v + (slide ? 11 : 8), u - far, handY, cloth, skin);
            int bell = slide ? 14 : 20;
            // The return tube wraps around the valves or around the player's
            // cheek. Its near end also serves as the grip for the support hand.
            int bend = slide ? 3 : 14;
            int inner = slide ? -8 : -1;
            for (int r = 1; r >= 0; r--)
            {
                int wire = r == 1 ? Ink : paint.Body;
                Bar(u, v, u - bell, line.At(bell), wire, r);
                Bar(u - inner, line.At(inner) + 2, u - bend, line.At(bend) + 2, wire, r);
                Bar(u - inner, line.At(inner) + 2, u - inner + 2, line.At(inner) + 5, wire, r);
                Bar(u - inner + 2, line.At(inner) + 5, u - inner, line.At(inner) + 8, wire, r);
                Bar(u - inner, line.At(inner) + 8, u - bend, line.At(bend) + 8, wire, r);
                Bar(u - bend, line.At(bend) + 8, u - bend - 2, line.At(bend) + 5, wire, r);
                Bar(u - bend - 2, line.At(bend) + 5, u - bend, line.At(bend) + 2, wire, r);
            }
            Bar(u, v - 1, u - bell, line.At(bell) - 1, trim);
            if (slide)
                TromboneSlide(line, far, model, paint);
            else
            {
                int pattern = s.Dancing && !s.Singing ? TrumpetFingers[(pose.Count + pose.Frame / 3) & 7] : 0;
                for (int i = 0; i < 3; i++)
                {
                    int d = 4 + i * 3, h = line.At(d);
                    int a = u - d, press = (pattern >> i) & 1;
                    Box(a - 1, h - 2, 3, 12, Ink);
                    Box(a - 1, h, 2, 8, paint.Body);
                    Box(a, h, 1, 8, trim);
                    Box(a, h - 4 + press, 1, 4, shade);
                    Box(a - 1, h - 4 + press, 3, 1, White);
                    Box(a - 1, h - 5 + press, 2, 1, skin);
                }
            }
            if (model == 4 && !slide)
            {
                Bar(u - 14, line.At(14) + 2, u - 21, line.At(21) + 7, Ink, 2);
                Bar(u - 14, line.At(14) + 2, u - 21, line.At(21) + 7, paint.Body, 1);
                HornBell(u - 22, line.At(22) + 7, 5, paint);
            }
            int mouth = u - bell - 3;
            int center = line.At(bell + 3);
            int radius = model == 3 ? 9 : model == 4 && !slide ? 5 : 7;
            if (slide && (model == 1 || model == 2))
                Banner(mouth + 3, center + 5, model == 2, paint);
            else if (!slide && (model == 1 || model == 2))
                HornPetals(mouth, center, model == 2, paint);

            HornBell(mouth, center, radius, paint);
            if (slide && model == 4) DragonCrest(mouth, center, paint);
            if (model == 3)
            {
                for (int j = -1; j <= 1; j++)
                {
                    int offset = j * 5;
                    Bar(mouth + 3, center + offset, mouth + 9, center + j * 2, Ink, 1);
                    Bar(mouth + 3, center + offset, mouth + 9, center + j * 2, paint.Inlay(Aqua));
                }
            }
            FinishDetail(mouth + 5, center, paint);
            // One hand rides the slide or presses valves. The nearer hand
            // holds the stationary tubing just below the player's chin.
            Box(u - far - 1, handY, 4, 3, skin);
            Box(u - far - 1, handY, 1, 3, Mix(skin, Ink, 0.35));
            if (PlayingArm(x, y, u + 11, y + 8, u - 1, v + 6, cloth, skin))
                Box(u - 3, v + 3, 3, 3, skin);
            if (!s.Dancing || s.Singing)
            {
                Bar(u, v, u + 5, v - 2, Ink, 1);
                Bar(u, v, u + 5, v - 2, trim);
                Box(u + 5, v - 3, 2, 3, trim);
            }
            if (s.Dancing && !s.Singing && pose.Frame == 0 && line.Rise >= 4 && s.Motion > 0.8)
                Spark(mouth - 5, center - 6, 2, trim);
        }

        // The end of the U and the cross brace translate the same distance.
        // Only the narrow inner pair of rails stays fixed to the body.
        private void TromboneSlide(WindLine line, int grip, int model, InstrumentPaint paint)
        {
            int end = grip + 15, u = line.X;
            for (int r = 1; r >= 0; r--)
            {
                int color = r == 1 ? Ink : paint.Body;
                for (int i = 0; i < 2; i++)
                {
                    int offset = 7 + i * 5;
                    Bar(u, line.Y + offset, u - grip, line.At(grip) + offset, r == 1 ? Ink : paint.Trim(White), r);
                    Bar(u - grip, line.At(grip) + offset, u - end,
                        line.At(end) + offset, color, r);
                    Bar(u - end, line.At(end) + offset, u - end - 2, line.At(end) + 9, color, r);
                }
                Bar(u - grip, line.At(grip) + 7, u - grip, line.At(grip) + 12, color, r);
                if (model == 3)
                {
                    Bar(u - end + 2, line.At(end) + 7, u - end + 2, line.At(end) + 12, color, r);
                    Bar(u - grip - 2, line.At(grip) + 10, u - end + 2, line.At(end) + 10, color, r);
                }
            }
            Dot(u - end - 1, line.At(end) + 8, White);
        }

        private void HornBell(int x, int y, int radius, InstrumentPaint paint)
        {
            int dark = Mix(paint.Body, Ink, 0.58);
            for (int i = 0; i < 9; i++)
            {
                int r = 2 + (radius - 2) * (8 - i) * (8 - i) / 64;
                Box(x + i, y - r, 1, 2 * r + 1, Ink);
                Box(x + i, y - r + 1, 1, 2 * r - 1, paint.Body);
                Box(x + i, y + r / 2, 1, r - r / 2, dark);
                Dot(x + i, y - r + 1, paint.Trim(Warm));
            }
            int w = radius / 3 + 1;
            Oval(x, y, w + 1, radius + 1, Ink);
            Oval(x, y, w, radius, paint.Trim(Gold));
            Oval(x, y, w - 1, radius - 2, dark);
            Box(x, y - radius / 2, 1, radius, Ink);
            Box(x, y - radius, 2, 1, White);
        }

        private void HornPetals(int x, int y, bool winged, InstrumentPaint paint)
        {
            int tint = paint.Inlay(winged ? Lilac : Rose);
            int edge = paint.Trim(White);
            for (int d = -1; d <= 1; d += 2)
            {
                int a = x + (winged ? 7 : 0), b = y + 8 * d;
                Oval(a, b, 4, winged ? 6 : 3, Ink);
                Oval(a, b, 3, winged ? 5 : 2, tint);
                if (winged)
                {
                    Bar(x + 3, y + 5 * d, x + 8, b + 5 * d, edge);
                    Box(a, b, 2, 2, White);
                    Oval(x + 3, y + d * 8, 3, 3, Ink);
                    Oval(x + 3, y + d * 8, 2, 2, edge);
                }
                else
                {
                    Oval(x - 3, y + 5 * d, 3, 3, tint);
                    Box(x - 4, y + 5 * d, 2, 1, edge);
                    Dot(x, b + d, White);
                }
            }
        }

        private void Banner(int x, int y, bool royal, InstrumentPaint paint)
        {
            int trim = paint.Trim(Gold), field = paint.Inlay(royal ? 0x9443c1 : 0xff4870);
            for (int i = -5; i <= 5; i++)
            {
                int h = 18 - (royal ? Math.Abs(i) : i + 5);
                Box(x + i, y, 1, h + 2, Ink);
                if (Math.Abs(i) < 5)
                {
                    Box(x + i, y, 1, h, field);
                    Box(x + i, y + h - 2, 1, 2, trim);
                }
            }
            if (royal)
            {
                for (int i = -3; i <= 3; i++)
                {
                    int height = 3 + (i % 3 == 0 ? 3 : 0);
                    Box(x + i, y + 9 - height, 1, height, trim);
                }
                Box(x - 2, y + 10, 5, 1, White);
                Spark(x, y + 3, 1, White);
            }
            else Spark(x, y + 5, 2, trim);
        }

        private void DragonCrest(int x, int y, InstrumentPaint paint)
        {
            for (int i = 0; i < 3; i++)
            {
                int a = x + 3 + i * 4, b = y - 12 + 2 * i;
                Bar(a, y - 4, a + 6, b, Ink, 2);
                Bar(a, y - 4, a + 6, b, paint.Inlay(Rose), 1);
                Bar(a - 1, y - 5, a + 6, b, paint.Trim(Gold));
            }
            Box(x + 4, y - 5, 7, 4, Ink);
            Box(x + 5, y - 4, 4, 2, White);
            Box(x + 6, y - 4, 2, 2, paint.Inlay(Rose));
            for (int i = 0; i < 3; i++) Dot(x - 3 + i * 3, y + 8 - i, White);
        }
    }
}
