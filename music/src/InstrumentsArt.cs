using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private static readonly int[] KeytarNotes = { 3, 5, 7, 5, 2, 4, 6, 7, 3, 5, 7, 8, 6, 5, 4, 2 };

        private void Keytar(Performance s, int shoulder, int top, int hip, int waist, int cloth, int skin, int angle)
        {
            var pose = s.Pose;
            int frame = pose.Frame;
            double slope = 0.31 - s.Bow * 0.25 + 0.08 * Round(4 * (1 - s.InstrumentMix));
            if (s.Dancing) slope += (angle - 48) * 0.005;
            slope = s.Joints.Slope(slope);
            int dir = KeyDirection;
            int x = hip + 2 * dir, y = waist + Round(s.Bow * 5);
            int color = Mix(0xa24cff, 0xff50ca, s.Dancing ? s.Sound.Mid : 0.3);
            var paint = new InstrumentPaint(instrumentOwner, color);
            int model = instrumentOwner.Model(PerformanceMode.Keytar);
            color = paint.Tinted && s.Dancing ? Mix(paint.Body, White, 0.2 * s.Sound.Mid) : paint.Body;
            int gripX = x - 19 * dir, gripY = y - Round(19 * slope);
            Arm(shoulder - 4 * dir, top, shoulder - 10 * dir, top + 9, gripX, gripY + 2, cloth, skin);
            Bar(shoulder - 3 * dir, top, x + 12 * dir, y, Ink, 1);
            Bar(shoulder - 3 * dir, top, x + 12 * dir, y, paint.Trim(Aqua));

            // Hold each key down, release it, then lift the wrist over the
            // next note. The lamp only comes on when the fingers land.
            int note = s.Dancing ? KeytarNotes[(pose.Count + (frame == 3 ? 1 : 0)) % 16] : 5;
            int lift = !s.Dancing || frame < 2 ? 0 : frame == 2 ? 2 : 4;
            note = s.Joints.Value(Joint.Fret, note);
            lift = s.Joints.Value(Joint.Stroke, lift);
            if (model != 0) SynthCase(x, y, dir * slope, paint, model, pose.Frame);
            for (int i = -29; i <= 17; i++)
            {
                int u = x + dir * i, v = y + Round(i * slope);
                if (i < -15)
                {
                    int r = model == 4 ? 2 : model == 3 ? 4 : i < -26 ? 4 : 3;
                    Box(u, v - r, 1, 2 * r + 1, Ink);
                    Box(u, v - r + 1, 1, 2 * r - 1, color);
                    Dot(u, v - 1, i % 3 == 0 ? paint.Trim(Gold) : Ink);
                    Dot(u, v + 2, paint.Trim(Aqua));
                    if (paint.Finish != 0) Dot(u, v - r + 1, paint.Inlay(Ice));
                    continue;
                }
                int cut = model >= 3 ? 0 : Math.Max(0, Math.Abs(i - 1) - 13);
                Box(u, v - 7 + cut, 1, 15 - 2 * cut, Ink);
                Box(u, v - 6 + cut, 1, 13 - 2 * cut, color);
                Dot(u, v - 6 + cut, paint.Trim(Ice));
                Dot(u, v + 6 - cut, paint.Trim(Aqua));
                if (paint.Neon && (i & 3) == 0) Dot(u, v + 6 - cut, paint.Inlay(Aqua));
                if (paint.Gilded && (i & 3) == 0) Dot(u, v - 5 + cut, White);
                int k = i + 13;
                if (k < 0 || k >= 27) continue;
                bool lit = s.Dancing && !Waving && lift == 0 && k / 3 == note;
                Box(u, v - 4, 1, 10, Ink);
                KeyColumn(u, v - 3, 8, k, 9, lit ? paint.Trim(Aqua) : White);
                if (lit && k % 3 != 2) Dot(u, v + 6, paint.Inlay(Gold));
            }
            FinishDetail(x - 26 * dir, y - Round(26 * slope), paint);
            int gripEdge = gripX - (dir > 0 ? 1 : 0);
            Box(gripEdge - 1, gripY + 1, 4, 2, skin);
            Box(gripEdge, gripY - 3, 2, 2, skin);
            int offset = note * 3 - 13;
            int fingerX = x + dir * offset, fingerY = y + Round(offset * slope);
            int elbowX = (shoulder + fingerX) / 2 + 8 * dir;
            if (Waving)
            {
                WaveArm(shoulder, top, elbowX, top + 7 - lift / 2, fingerX, fingerY - 3 - lift, cloth, skin, dir);
                return;
            }
            Arm(shoulder + 4 * dir, top, elbowX, top + 7 - lift / 2, fingerX, fingerY - 3 - lift, cloth, skin);
            Box(fingerX, fingerY - 3 - lift, 1, 4, skin);
            Box(fingerX + 2 * dir, fingerY - 4 - lift, 1, 3, skin);
            if (s.Dancing && s.Motion > 0.8 && frame == 0) Spark(fingerX, fingerY + 7, 1, paint.Trim(Aqua));
        }

        private void SynthCase(int x, int y, double slope, InstrumentPaint p, int model, int frame)
        {
            int body = p.Body, trim = p.Trim(Ice), shade = p.Inlay(Mix(body, Ink, 0.5));
            for (int side = -1; side <= 1; side += 2)
            {
                int end = x + side * 15, mid = y + Round(side * 15 * slope);
                if (model == 1)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        int u = end + side * i, v = mid + Round(side * i * slope), r = 3 + i / 2;
                        Box(u, v - r - 1, 1, 2 * r + 3, Ink);
                        Box(u, v - r, 1, 2 * r + 1, body);
                        Dot(u, v - r, trim);
                        Dot(u, v + r, shade);
                        Dot(u, v + i / 4, White);
                    }
                    Bar(end, mid + 5, end + side * 6, mid + 12, Ink, 1);
                    Bar(end, mid + 5, end + side * 6, mid + 12, trim);
                }
                else if (model == 2)
                    FeatherFan(end, mid, side, p);
                else if (model == 3)
                {
                    int u = end + side * 5;
                    Box(u - 5, mid - 9, 11, 18, Ink);
                    Box(u - 4, mid - 8, 9, 16, body);
                    for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 2; col++)
                        Box(u - 2 + col * 4, mid - 7 + row * 4, 3, 3, row == frame ? White : col == 1 ? trim : shade);
                    Box(end - 3, mid + 7, 7, 3, Ink);
                    Box(end - 2, mid + 8, 5, 1, trim);
                }
                else
                {
                    for (int i = 0; i < 14; i++)
                    {
                        int u = end + side * i, v = mid + Round(side * i * slope), r = 8 - i / 2;
                        Box(u, v - r, 1, 2 * r + 1, Ink);
                        Box(u, v - r + 1, 1, 2 * r - 1, shade);
                        Dot(u, v - r + 1, trim);
                        Dot(u, v + r - 1, trim);
                        Dot(u, v, White);
                    }
                }
            }
            if (model == 4)
                for (int i = -14; i <= 14; i++)
                    Box(x + i, y + 8 + Round(slope * i), 1, 2, i % 3 == 0 ? White : trim);
        }

        // Each feather has its own taper. RigBox clips at the floor as the
        // same trim is also fitted to the DJ wings and harp pillar.
        private void FeatherFan(int x, int y, int side, InstrumentPaint p)
        {
            for (int n = 2; n >= 0; n--)
            for (int k = 0; k <= 12 - n * 2; k++)
            {
                int u = x + side * k, v = y + n * 4 - 4 - k * k / 18;
                int h = Math.Min(4, 13 - n * 2 - k);
                RigBox(u, v - 1, 1, h + 2, Ink);
                RigBox(u, v, 1, h, n == 0 ? White : n == 1 ? p.Trim(Ice) : p.Body);
                if (h > 2) RigBox(u, v + h - 1, 1, 1, p.Inlay(Lilac));
            }
        }

        private void Drums(Performance s, int shoulder, int top, int cloth, int skin)
        {
            // Lift the kit through the stage floor. Leave it in place through
            // the bow, then retract it while the drummer carries off the sticks.
            var pose = s.Stroke;
            double rise = RigRise(s);
            if (s.Dancing) rise = Round(5 * rise) / 5.0;
            bool playing = s.Dancing && rise == 1;
            var hit = playing && !Waving ? new DrumAccent(s) : default(DrumAccent);
            bool crash = hit.Impact > .45;
            double pulse = s.ScenePulse;
            var paint = new InstrumentPaint(instrumentOwner, Mix(0xcf255c, 0xff744b, pulse));
            int model = instrumentOwner.Model(PerformanceMode.Drums);
            int shell = paint.Tinted ? Mix(paint.Body, White, 0.24 * pulse) : paint.Body;
            for (int side = -1; side <= 1; side += 2)
            {
                // Alternate sticks. A solo rolls across the toms between
                // cymbal accents, while the kick keeps the original pulse.
                bool turn = pose.Count % 2 == (side < 0 ? 0 : 1);
                bool twirl = side == hit.SpinSide;
                bool strike = playing && !twirl && hit.Lift == 0 && (turn || pose.Count == 0);
                bool cymbal = pose.Count == 0 || (s.Soloing ? pose.Count == 7 || pose.Count == 12 :
                    pose.Count % 8 == 3 || pose.Count % 8 == 6);
                bool contact = strike && pose.Frame == 0;
                bool rebound = strike && pose.Frame == 1;
                bool windup = playing && pose.Frame == 3 && (!turn || pose.Count == 15);
                int cymX = Center + side * 24, cymY = Deck - Round((side < 0 ? 39 : 34) * rise);
                int drumX = Center + side * 14, drumY = Deck - Round((side < 0 ? 22 : 26) * rise);
                if (rise > 0.04 && rise < 0.16)
                {
                    int span = Round(8 * rise / 0.16);
                    Oval(cymX, cymY, span, 1, Ink);
                    Box(cymX - span + 1, cymY, 2 * span - 1, 1, paint.Trim(Gold));
                    Box(drumX - span, drumY, 2 * span + 1, Deck - drumY, Ink);
                    Box(drumX - span + 1, drumY, 2 * span - 1, 1, White);
                }
                else if (rise >= 0.16)
                {
                    DrumStand(cymX, cymY);
                    DrumStand(drumX, drumY);
                    int tilt = crash ? side * Round(4 * Math.Cos(hit.Beat * Math.PI * 6) * hit.Impact) :
                        cymbal && strike ? (contact ? 2 : rebound ? -1 : 0) * side : 0;
                    for (int i = -8; i <= 8; i++)
                    {
                        int y = cymY + Round(i * tilt / 8.0) + Math.Abs(i) / 5;
                        Box(cymX + i, y - 1, 1, 5, Ink);
                        Box(cymX + i, y, 1, 2, paint.Trim(Gold));
                        Dot(cymX + i, y, i < 0 ? White : paint.Neon ? Ice : 0xffdf88);
                        Dot(cymX + i, y + 2, paint.Inlay(0xb36330));
                    }
                    Box(cymX - 1, cymY - 3, 3, 3, Ink);
                    Dot(cymX, cymY - 2, White);
                    if (model == 3)
                    {
                        Pad(drumX, drumY, 7, shell, paint, contact && !cymbal);
                        Bar(cymX, drumY + 2, drumX, drumY + 2, Edge);
                        Pad(cymX, drumY + 7, 5, shell, paint, contact && cymbal);
                    }
                    else DrumShell(drumX, drumY, shell, paint);
                    if (model == 2 || model == 4)
                    {
                        int outer = Center + side * 25, low = Deck - Round(15 * rise);
                        DrumStand(outer, low);
                        DrumShell(outer, low, shell, paint);
                    }
                }

                int targetX = cymbal ? cymX : drumX, targetY = cymbal ? cymY : drumY;
                int dx = side * 7, dy = 7;
                int handX = shoulder + side * 11, handY = top + 7;
                if (contact)
                {
                    // Build the arm back from the tip so the sticks always meet
                    // their targets, even when the player's shoulders move.
                    dx = side * (cymbal ? 10 : 6);
                    dy = cymbal ? 2 : 8;
                    handX = targetX - dx;
                    handY = targetY - dy;
                }
                else if (playing)
                {
                    dx = side * (windup ? 2 : rebound ? 10 : 6);
                    dy = windup ? -10 : rebound ? -2 : -8;
                    handX = shoulder + side * (windup ? 14 : 11);
                    handY = top + (windup ? -7 : rebound && cymbal ? -5 : rebound ? 4 : 1);
                }
                int elbowY = top + (windup ? -1 : 6);
                if (twirl)
                {
                    double t = (hit.Beat - 4.5) / 2.25;
                    double a = 4 * Math.PI * t + .55;
                    double lift = Math.Sin(t * Math.PI);
                    handX = shoulder + side * Round(11 + 6 * lift);
                    handY = top + 1 - Round(14 * lift);
                    elbowY = top + 5 - Round(9 * lift);
                    dx = side * Round(9 * Math.Sin(a));
                    dy = -Round(9 * Math.Cos(a));
                    for (int j = 1; j <= 5; j++)
                        Light(handX + side * Round(9 * Math.Sin(a - j * .26)),
                            handY - Round(9 * Math.Cos(a - j * .26)), Warm, .85 - j * .14);
                }
                else if (hit.Lift > 0)
                {
                    int raisedX = shoulder + side * 13;
                    handX = Round(raisedX + (cymX - side * 10 - raisedX) * hit.Drop);
                    handY = Round(top + 1 - 18 * hit.Lift + (cymY - 3 - top) * hit.Drop);
                    elbowY = top + 5 - Round(13 * hit.Lift);
                    double a = .65 - .85 * hit.Lift + 1.12 * hit.Drop;
                    dx = side * Round(10 * Math.Sin(a));
                    dy = -Round(10 * Math.Cos(a));
                }
                s.Joints.Place(side < 0 ? Joint.LeftWrist : Joint.RightWrist, ref handX, ref handY);
                s.Joints.Place(side < 0 ? Joint.LeftStick : Joint.RightStick, ref dx, ref dy);
                if (!PlayingArm(shoulder, top, shoulder + side * 10, elbowY,
                    handX, handY, cloth, skin, side)) continue;
                int buttX = handX - dx / (twirl ? 2 : 4), buttY = handY - dy / (twirl ? 2 : 4);
                Bar(buttX, buttY, handX + dx, handY + dy, Ink, 1);
                Bar(buttX, buttY, handX + dx, handY + dy, paint.Trim(Gold));
                Box(handX - 1, handY - 1, 3, 3, skin);
                Dot(handX + dx, handY + dy, White);
                if (crash)
                {
                    int spread = Round(16 * hit.Beat);
                    Spark(cymX, cymY - 3 - spread, spread < 2 ? 3 : 1, Warm);
                    Spark(cymX + side * (5 + spread), cymY - 6, 1, Ice);
                }
                else if (contact && s.Motion > .8) Spark(targetX, targetY - 2, cymbal ? 2 : 1, Warm);
            }
            if (rise <= 0.04) return;
            int r = Math.Max(3, Round(11 * rise)), centerY = Deck - r;
            if (model != 0)
            {
                SpecialKick(model, r, shell, paint, pulse);
                return;
            }
            Oval(Center, centerY, r + 1, r + 1, Ink);
            Oval(Center, centerY, r, r, shell);
            Oval(Center, centerY, r - 1, r - 1, Mix(paint.Trim(Edge), Ice, pulse));
            Oval(Center, centerY, r - 2, r - 2, Night);
            if (r >= 10 && paint.Gilded)
            {
                // Crown above the heart and studs around the kick hoop.
                Box(Center - 3, centerY - 6, 7, 2, Gold);
                for (int i = -3; i <= 3; i += 3) Dot(Center + i, centerY - 7, White);
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        Dot(Center + i * 7, centerY + j * 7, White);
            }
            if (r >= 10 && paint.Neon)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = Center + side * 6;
                    Box(x, centerY - 3, 1, 7, Aqua);
                    Box(x + side * 2, centerY - 1, 1, 3, paint.Inlay(Rose));
                }
            }
            if (r > 6)
            {
                // A little heart on the kick drum lights with the pedal.
                int light = Mix(shell, Warm, pulse);
                Box(Center - 4, centerY - 3, 3, 1, light);
                Box(Center + 2, centerY - 3, 3, 1, light);
                Box(Center - 4, centerY - 2, 9, 3, light);
                for (int i = 1; i <= 4; i++) Box(Center - 4 + i, centerY + i, 9 - 2 * i, 1, light);
                Dot(Center - 3, centerY - 2, White);
                if (r >= 10) FinishDetail(Center, centerY, paint);
            }
        }

        private void Pad(int x, int y, int radius, int shell, InstrumentPaint p, bool strike)
        {
            for (int j = -2; j <= 3; j++)
            {
                int w = radius - Math.Max(0, Math.Abs(j) - 1) * 2;
                RigBox(x - w, y + j, w * 2 + 1, 1, Ink);
                RigBox(x - w + 1, y + j, w * 2 - 1, 1, j == -2 ? p.Trim(Aqua) :
                    j == 2 ? shell : j == 3 ? Edge : strike ? White : Night);
            }
        }

        private void SpecialKick(int model, int r, int shell, InstrumentPaint p, double pulse)
        {
            int c = Center, y = Deck - r, edge = p.Trim(Ice), glow = Mix(shell, White, pulse);
            if (model == 4)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = Center + side * 10;
                    int radius = Math.Min(r, 9), cy = Deck - radius;
                    Oval(x, cy, radius + 1, radius + 1, Ink);
                    Oval(x, cy, radius, radius, shell);
                    Oval(x, cy, radius - 2, radius - 2, edge);
                    Oval(x, cy, radius - 3, radius - 3, Night);
                    if (r < 8) continue;
                    for (int i = 0; i < 5; i++)
                    {
                        Box(x + side * (2 - i), cy - 4 + i, 4, 1, glow);
                        Box(x + side * (2 - i), cy + i, 2, 1, glow);
                    }
                    FinishDetail(x, cy, p);
                }
                return;
            }
            if (model == 3)
            {
                for (int row = -r; row <= r; row++)
                {
                    int half = r - Math.Max(0, Math.Abs(row) - r / 2);
                    Box(c - half - 1, y + row, 2 * half + 3, 1, Ink);
                    Box(c - half, y + row, 2 * half + 1, 1, row == -r ? edge : shell);
                    if (Math.Abs(row) <= r - 2)
                        Box(c - half + 2, y + row, 2 * half - 3, 1, Night);
                }
                if (r >= 8)
                {
                    for (int k = -2; k <= 2; k++)
                    {
                        int n = 1 + Round((5 - Math.Abs(k)) * pulse);
                        Box(c + 3 * k - 1, y - n, 2, 2 * n, k == 0 ? glow : edge);
                    }
                    FinishDetail(c, y, p);
                }
                return;
            }
            if (model == 1)
            {
                for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < r; k++)
                {
                    int u = c + side * (r - 3), v = y - r - r / 3 + k;
                    Box(u - k / 2, v, k + 1, 1, Ink);
                    if (k >= 2) Box(u - k / 2 + 1, v, k - 1, 1, p.Inlay(Rose));
                }
            }
            Oval(c, y, r + 1, r + 1, Ink);
            Oval(c, y, r, r, shell);
            Oval(c, y, r - 1, r - 1, model == 1 ? edge : p.Trim(Gold));
            Oval(c, y, r - 2, r - 2, Night);
            if (r < 8) return;
            for (int side = -1; side <= 1; side += 2)
            {
                if (model == 1)
                {
                    Box(c + side * 4 - 1, y - 3, 2, 4, glow);
                    for (int j = 0; j < 2; j++)
                        Bar(c + side * 6, y + j * 2, c + side * 10, y + j * 4 - 1, White);
                    Dot(c + side, y + 2, edge);
                }
                else
                {
                    for (int j = 0; j < 3; j++)
                    {
                        int u = c + side * j * 4;
                        Bar(u, y - 4 + j, u + side * 2, y + 4, p.Trim(Gold));
                        Bar(u, y - 4 + j, u - side * 2, y + 4, p.Trim(Gold));
                    }
                    FeatherFan(c + 9 * side, y, side, p);
                }
            }
            Box(c - 1, y + 1, 3, 1, p.Inlay(Rose));
            FinishDetail(c, y + 1, p);
        }

        private void DrumStand(int x, int y)
        {
            Box(x - 1, y, 3, Deck - y, Ink);
            Box(x, y, 1, Deck - y, Edge);
            for (int side = -1; side <= 1; side += 2)
            {
                Bar(x, Deck - 5, x + side * 4, Deck, Ink, 1);
                Bar(x, Deck - 5, x + side * 4, Deck, Ice);
            }
        }

        private void DrumShell(int x, int y, int shell, InstrumentPaint paint)
        {
            int height = Math.Min(9, Deck - y);
            Box(x - 7, y, 15, height, Ink);
            Box(x - 6, y, 13, height - 1, shell);
            Box(x - 6, y + height - 2, 13, 1, paint.Trim(Edge));
            if (height > 4)
                for (int i = -5; i <= 5; i += 5)
                    Box(x + i, y + 2, 1, height - 4, paint.Trim(Ice));
            Oval(x, y, 7, 2, Ink);
            Oval(x, y, 6, 1, White);
            Box(x - 4, y, 9, 1, paint.Inlay(Edge));
        }
    }
}
