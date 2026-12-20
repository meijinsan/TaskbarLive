using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Shakes travel up and out in groups of four. Between the shakes the
        // player brings the rim across to her other palm for a firm backbeat.
        private static readonly int[] ShakeHeight = { 0, -3, -9, -5, 0, -4, -11, -6 };
        private static readonly int[] RimX = { 9, 8, 6, 3, 0, -3, -6, -8, -9, -8, -6, -3, 0, 3, 6, 8 };
        private static readonly int[] RimY = { 0, 3, 6, 8, 9, 8, 6, 3, 0, -3, -6, -8, -9, -8, -6, -3 };
        private static readonly int[] HeartX = { 9, 7, 5, 2, 0, -2, -5, -8, -10, -10, -8, -4, 0, 4, 7, 9 };
        private static readonly int[] HeartY = { 0, 3, 6, 9, 11, 9, 6, 3, 0, -5, -9, -9, -6, -9, -9, -5 };
        private static readonly int[] MoonX = { 9, 8, 6, 3, -1, -6, -9, -11, -11, -9, -5, 0, 2, 2, 4, 7 };
        private static readonly int[] MoonY = { 0, 3, 6, 9, 10, 8, 5, 1, -4, -8, -10, -11, -11, -6, -3, -1 };

        private void Tambourine(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            bool playing = s.Dancing;
            bool tap = playing && pose.Frame < 2;
            int beat = pose.Count & 7;
            int u = x - (playing ? tap ? 13 : 19 : 11);
            int v = y + (playing ? tap ? 7 : 5 + ShakeHeight[beat] : 13);
            s.Joints.Place(Joint.Bridge, ref u, ref v);
            int grip = u + 5, palm = tap ? u + 10 : x + 9, height = tap ? v : y + (playing ? 4 : 12);
            s.Joints.Place(Joint.RightWrist, ref palm, ref height);
            Arm(x - 4, y, x - 9, y + 6, grip, v + 7, cloth, skin);
            var paint = new InstrumentPaint(instrumentOwner, 0xf05f26);
            int model = instrumentOwner.Model(PerformanceMode.Tambourine);
            int rim = paint.Trim(Gold);
            int shift = playing ? (pose.Frame % 2 == 0 ? 1 : -1) : 0;
            // Silk ribbons on the far side follow the previous shake.
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                int a = u - 6, b = v + 7, c = a - 3 + side * 2 + shift * 2;
                Bar(a, b, c, b + 6, Ink, 1);
                Bar(c, b + 6, c - 2 - shift, b + 10 - i * 2, Ink, 1);
                Bar(a, b, c, b + 6, i == 0 ? paint.Body : rim);
                Bar(c, b + 6, c - 2 - shift, b + 10 - i * 2, i == 0 ? paint.Body : rim);
            }
            int[] rx = model == 1 ? HeartX : model > 2 ? MoonX : RimX;
            int[] ry = model == 1 ? HeartY : model > 2 ? MoonY : RimY;
            if (model == 2 || model == 4)
                for (int i = 0; i < 16; i += 2)
                {
                    if (model == 2)
                    {
                        int a = u + rx[i], b = v + ry[i];
                        Bar(a, b, a + rx[i] / 2, b + ry[i] / 2, Ink, 1);
                        Bar(a, b, a + rx[i] / 2, b + ry[i] / 2, rim);
                    }
                    else
                    {
                        for (int j = i; j <= i + 1; j++)
                        {
                            int k = (j + 1) & 15;
                            int a = u - 3 + rx[j] / 2, b = v - 4 + ry[j] / 2;
                            int c = u - 3 + rx[k] / 2, d = v - 4 + ry[k] / 2;
                            Bar(a, b, c, d, Ink, 1);
                        Bar(a, b, c, d, paint.Trim(Ice));
                            if (i == j) Dot(a, b, White);
                        }
                    }
                }
            for (int layer = 2; layer >= 0; layer--)
            for (int i = 0; i < 16; i++)
            {
                int j = (i + 1) & 15;
                Bar(u + rx[i], v + ry[i], u + rx[j], v + ry[j],
                    layer == 2 ? Ink : layer == 1 ? paint.Body : i > 8 ? rim : paint.Inlay(Warm), layer);
            }
            for (int i = 1; i < 16; i += 2)
            {
                int a = u + rx[i], b = v + ry[i];
                if (model >= 3 && i > 11) continue;
                int rattle = (i % 4 == 1 ? 1 : -1) * shift;
                Box(a - 2, b - 2, 5, 5, Ink);
                Box(a - 1, b - 1, 3, 3, paint.Inlay(Steel));
                Box(a - 1 + rattle, b - 1, 3, 1, White);
                Box(a - 1 - rattle, b + 1, 3, 1, rim);
            }
            FinishDetail(u + rx[8], v, paint);
            Box(grip - 2, v + 7, 5, 3, skin);
            Box(grip - 1, v + 5, 2, 2, skin);
            if (!PlayingArm(x, y, x + 10, y + 7, palm, height, cloth, skin)) return;
            Box(palm - 1, height - 4, 2, 4, skin);
            if (tap && pose.Frame == 0 && s.Motion > 0.8)
                Spark(u + 11, v - 5, 2, rim);
        }

        private static readonly int[] SaxLift = { 0, 2, 1, 4, 1, 0, 3, 5 };

        // The strap carries the instrument during vocal phrases. Ease the
        // reed clear of the lips when the headset is in use.
        private static int SaxDrop(Performance s)
        {
            return s.Joints.Value(Joint.Stroke, !s.Dancing ? 7 : s.Singing ? 5 : 0);
        }

        // Redraw just the reed over the chin. A bow and a resting hand
        // already have the lowered mouthpiece behind the player's head.
        private void SaxReed(Performance s, int chest, int y, int head, int top, bool front)
        {
            if (!s.Dancing || s.Singing) return;
            int lip = head - (front ? 0 : 3), height = top + 5;
            int neck = chest - 10, joint = y + SaxDrop(s);
            Bar(neck, joint, lip - 4, height, Ink, 1);
            Bar(neck, joint, lip - 4, height, new InstrumentPaint(instrumentOwner, Gold).Trim(Gold));
            Bar(lip - 4, height, lip, height, Ink);
            Dot(lip - 4, height - 1, White);
        }

        private void Saxophone(Performance s, int x, int y, int cloth, int skin)
        {
            var pose = s.Pose;
            var paint = new InstrumentPaint(instrumentOwner, 0xf8ab26);
            int model = instrumentOwner.Model(PerformanceMode.Saxophone);
            int brass = paint.Body, glint = paint.Trim(0xffee9d);
            int shade = Mix(brass, Ink, 0.46);
            int drop = SaxDrop(s);
            int neck = x - 10, top = y + drop;
            int lift = s.Dancing && !s.Singing ? SaxLift[pose.Count % 8] : 0;
            int bell = x - (model == 1 ? 13 : model >= 3 ? 20 : 17) - lift;
            int edge = top + (model == 1 ? 10 : model == 3 ? 3 : 7) - lift * 2;
            int bottom = top + (model == 1 ? 17 : model == 3 ? 24 : model == 4 ? 23 : 20) - lift / 2;
            s.Joints.Place(Joint.Bridge, ref bell, ref edge);
            // Neck sling, palm under the upper bank of keys and the bow
            // of the saxophone sweeping back toward the flared bell.
            Bar(x + 3, y, x - 5, top + 10, Ink, 1);
            Bar(x + 3, y, x - 5, top + 10, paint.Inlay(Edge));
            Arm(x - 4, y, x - 13, y + 9, neck + 2, top + 6, cloth, skin);
            if (model == 3)
            {
                // The longer baritone bore loops down next to the keys.
                for (int layer = 2; layer >= 0; layer--)
                {
                    int col = layer == 2 ? Ink : layer == 1 ? brass : glint;
                    Bar(neck, top, neck - 4, top + 4, col, layer);
                    Bar(neck - 4, top + 4, neck - 2, bottom - 5, col, layer);
                    Bar(neck - 2, bottom - 5, x - 3, bottom - 9, col, layer);
                }
            }
            for (int r = 3; r >= 1; r--)
            {
                int tube = r == 3 ? Ink : r == 2 ? shade : brass;
                Bar(neck, top, x - 2, bottom - 3, tube, r - 1);
                Bar(x - 2, bottom - 4, x - 4, bottom, tube, r);
                Bar(x - 4, bottom, x - 9, bottom, tube, r);
                Bar(x - 9, bottom, bell + 3, edge + 5, tube, r);
            }
            Bar(neck + 1, top, x - 1, bottom - 4, glint);
            Bar(x - 2, bottom - 2, x - 4, bottom + 1, glint);
            Bar(x - 4, bottom + 1, x - 9, bottom + 1, glint);
            Bar(x - 9, bottom + 1, bell + 2, edge + 5, glint);
            int flare = model == 1 ? 5 : model == 4 ? 12 : 8;
            for (int i = 0; i < 8; i++)
            {
                int a = bell + i / 2, radius = Math.Max(2, flare - 2 - i / 2 - (model == 4 ? i / 2 : 0));
                Box(a - radius, edge + i, 2 * radius + 1, 1, Ink);
                Box(a - radius + 1, edge + i, 2 * radius - 1, 1, brass);
                Box(a + radius - 2, edge + i, 2, 1, shade);
                Dot(a - radius + 1, edge + i, glint);
                if (model == 4 && i == 4) Box(a - radius, edge + i, 2 * radius + 1, 1, paint.Inlay(Rose));
            }
            if (model == 2)
            {
                for (int k = 0; k < 10; k++)
                {
                    double theta = k * Math.PI / 5;
                    int a = bell + Round(8 * Math.Cos(theta)), b = edge + Round(4 * Math.Sin(theta));
                    Oval(a, b, 3, 3, Ink);
                    Oval(a, b, 2, 2, paint.Inlay(Rose));
                    Dot(a, b - 1, White);
                }
            }
            Oval(bell, edge, flare, 3, Ink);
            Oval(bell, edge, flare - 1, 2, glint);
            Oval(bell, edge, flare - 3, 1, shade);
            Box(bell - flare + 4, edge, (flare - 4) * 2, 1, Ink);
            Dot(bell - flare + 4, edge - 1, White);
            FinishDetail(bell + 2, edge + 5, paint);
            for (int key = 0; key < 5; key++)
            {
                int a = neck + key + 1, b = top + 4 + key * 3;
                bool closed = !s.Dancing || ((key + pose.Frame + pose.Count) % 4) < 2;
                Box(a - 1, b - 1, 3, 3, shade);
                Box(a - (closed ? 0 : 1), b, 2, 1, closed ? glint : White);
            }
            int finger = s.Dancing && pose.Frame >= 2 ? -1 : 1;
            Box(neck, top + 4 + finger, 4, 2, skin);
            Box(neck, top + 7, 3, 1, skin);
            int handX = x - 3, handY = top + 13 + finger;
            s.Joints.Place(Joint.RightWrist, ref handX, ref handY);
            if (PlayingArm(x, y, x + 8, y + 9, handX, handY, cloth, skin))
            {
                Box(handX - 3, handY - 1, 3, 2, skin);
                Dot(handX - 2, handY + 2, skin);
            }
            if (drop > 0)
            {
                Bar(neck, top, neck + 5, top - 4, Ink, 1);
                Bar(neck, top, neck + 5, top - 4, glint);
                Box(neck + 5, top - 4, 4, 2, Ink);
            }
            if (lift >= 3 && pose.Frame == 0 && s.Motion > 0.8)
                Spark(bell - 6, edge - 3, 2, Warm);
        }
    }
}
