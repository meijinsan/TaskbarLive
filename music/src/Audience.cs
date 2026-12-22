using System;
using System.Drawing;
using System.Drawing.Text;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private static readonly int[] Sticks = { Aqua, Rose, Gold, 0x88ff93, 0xce90ff, 0xff83dc };
        private string signName;
        private bool[,] letters;
        private struct Fan
        {
            public int X, Y, Radius, Shade, Rim, Seed, Shoulder, Index, Facing;
        }
        private readonly Fan[] foreground = new Fan[Crowd.FrontCapacity];

        // A reported ending can arrive mid-pause. Crossfade the two rhythms
        // without adding their intensities or resetting either clock.
        private struct CrowdReaction
        {
            public readonly double Strength, Clap, Fist;
            private readonly double slow;

            public CrowdReaction(Performance show)
            {
                double cheer = show.Applause, lull = show.LullCheer;
                Strength = Math.Max(cheer, lull);
                slow = Strength > 0 ? (Strength - cheer) / Strength : 0;
                // Bare hands meet beside the face, then lower before going
                // overhead for a full cheer. Lulls peak at half strength.
                Clap = 2 * (Strength - cheer);
                Fist = (Strength - lull) / (1 - lull);
            }

            public double Sweep(double phase)
            {
                double fast = Math.Sin(phase);
                return slow > 0 ? fast + (Math.Sin(phase * .5) - fast) * slow : fast;
            }
        }

        // Rasterize labels once when they change, including custom stage names.
        private static bool[,] Lettering(string name, int width = 116, int size = 11)
        {
            using (var sheet = new Bitmap(width, 16))
            using (var g = Graphics.FromImage(sheet))
            using (var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var format = new StringFormat { FormatFlags = StringFormatFlags.NoWrap,
                Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center })
            {
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                g.DrawString(name, font, Brushes.White, new RectangleF(0, 0, width, 16), format);
                int minX = width - 1, maxX = 0, minY = 15, maxY = 0;
                for (int y = 0; y < 16; y++)
                for (int x = 0; x < width; x++)
                {
                    if (sheet.GetPixel(x, y).A < 100) continue;
                    minX = Math.Min(x, minX); maxX = Math.Max(x, maxX);
                    minY = Math.Min(y, minY); maxY = Math.Max(y, maxY);
                }
                var result = new bool[Math.Max(0, maxX - minX + 1), Math.Max(0, maxY - minY + 1)];
                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    result[x - minX, y - minY] = sheet.GetPixel(x, y).A >= 100;
                return result;
            }
        }

        private void FanSign(Performance s, string name, int color)
        {
            double beat = s.SceneBeat;
            double rise = Math.Max(s.Motion, s.Applause);
            if (rise <= 0) return;
            if (name != signName)
            {
                letters = Lettering(name);
                signName = name;
            }
            int width = letters.GetLength(0), height = letters.GetLength(1);
            int x = RequestState.Anchor(Fans, alignment) + Round(2 * Math.Sin(beat * Math.PI)), half = width / 2 + 16;
            int y = 106 + Round((1 - rise) * 34) - Round(s.ScenePulse * 2);
            y -= Round(s.Applause * (2 + 2 * Math.Sin(s.Now * 15)));
            int h = Math.Max(8, height / 2 + 3);
            Box(x - half - 1, y - h - 1, half * 2 + 3, 2 * h + 3, Ink);
            Box(x - half, y - h, half * 2 + 1, 2 * h + 1, color);
            Box(x - half + 1, y - h + 1, half * 2 - 1, 2 * h - 1, Rim);
            for (int i = 0; i < width; i++)
            for (int j = 0; j < height; j++)
                if (letters[i, j]) Dot(x - width / 2 + i, y - height / 2 + j, White);
            for (int side = -1; side <= 1; side += 2)
            {
                int at = x + side * (half - 7);
                Box(at - 2, y - 3, 2, 1, color);
                Box(at + 1, y - 3, 2, 1, color);
                Box(at - 3, y - 2, 7, 3, color);
                Box(at - 2, y + 1, 5, 1, color);
                Box(at - 1, y + 2, 3, 1, color);
                Dot(at, y + 3, color);
                Dot(at - 2, y - 2, White);
                Box(at - 2, y + h, 5, 15, Ink);
                Box(at - 1, y + h - 1, 3, 3, Edge);
            }
        }


        // The short rail below the stage is farther from the camera than
        // the sign holders. Keep the tips of its sticks below the performers.
        private void Audience(Performance show, int primary, RequestState signs = null)
        {
            if (show.State == Act.Empty && !show.Lingering) return;
            // Keep the same phase through the pause. The lightsticks drift
            // a little even after the crowd has settled back into its seats.
            double beat = show.SceneBeat, pulse = show.ScenePulse;
            var reaction = new CrowdReaction(show);
            double motion = show.Motion, cheer = reaction.Strength;
            double sway = 0.32 + 0.68 * motion;
            // Use one path in either direction, including a restart partway
            // through the exit. Only the first entrance starts with empty seats.
            double away = 1 - show.CrowdPosition;
            bool staying = show.State == Act.Exit || show.Lingering || show.ReturningCrowd;
            double rest = staying ? Performance.Ease((away - 0.10) / 0.82) : 0;
            int sticks = Crowd.Lightsticks(Fans), visible = 0;
            bool requests = show.State != Act.Empty && signs != null && signs.Lift > 0;
            bool share = requests && SelectCarriers(signs);
            foreach (var seat in alignment == 1 ? Crowd.Centered : Crowd.Seats)
            {
                if (seat.Arrival > Fans) continue;
                if (Venue == SpecialStages.Islands && InsideIslands(seat)) continue;
                int row = seat.Row, i = seat.Index, seed = seat.Seed;
                bool rail = row >= 3, lit = seat.Arrival <= sticks;
                bool excited = lit || seat.Arrival == 1 || seat.Arrival == 7;
                int depth = rail ? row - 3 : row;
                // Work toward the stage in each flank's own coordinates,
                // then place the fan in screen space before handing out signs.
                bool right = alignment == 1 && seat.X >= W / 2;
                int facing = alignment == 0 || right ? -1 : 1;
                int home = (right ? Crowd.Mirror(seat.X) : seat.X) + seed % 5 - 2;
                double delay = seed * 0.0025;
                bool regular = staying && row == 2 && IsRegular(i);
                double travel = regular ? 0 : Math.Max(0, (away - delay) / 0.74);
                if (travel >= 1) continue;
                double wave = sway * Math.Sin(beat * Math.PI - home * 0.008 + seed * 0.009);
                double jump = pulse * (depth + 1);
                double reach = 2 + motion * (3 + depth * 2 + seed % 6);
                double swing = 0;
                int length = 6 + 4 * depth + seed % 4;
                double dx = (3 + depth * 2) * wave + depth + 2, dy = length;
                // Seats stay in their original coordinates on Left. On
                // Center the far wing's local X axis points the other way.
                int distance = Math.Abs(seat.X - (W / 2 - 1 + (alignment == 1 ? 0 : CenterShift)));
                double crest, answer = call.Response(distance, alignment == 1, out crest);
                double direction = right ? -call.Sweep : call.Sweep;
                if (lit && call.Power > 0)
                {
                    double follow = call.Follow;
                    dx += (direction * length * (.72 + .25 * call.Blend) - dx) * follow;
                    dy += (length * (1 - (.27 + .34 * call.Blend) * direction * direction) - dy) * follow;
                    reach += 4 * answer + 6 * crest;
                    swing += 3 * direction * follow;
                    jump += 3 * crest;
                }
                if (!excited)
                {
                    // A quiet listener leans toward the stage on the downbeat.
                    double nod = motion * (0.5 + 0.5 * Math.Cos(beat * Math.PI * 2 - delay * 4));
                    jump = -nod * (1.6 + depth * 0.45) + 2 * crest;
                    wave = wave * 0.2 + nod * 0.45;
                }
                else if (!lit)
                {
                    jump *= 1.65;
                    reach += 4 * motion + 3 * pulse;
                }
                if (cheer > 0)
                {
                    // Cheer between tracks even when the next beat is underway.
                    double phase = show.Now * (13 + seed % 7) + i * 2.4 + row * 0.7;
                    double sweep = reaction.Sweep(phase);
                    double bounce = 0.5 + 0.5 * reaction.Sweep(phase * 0.86 + seed);
                    wave += cheer * (sweep - wave);
                    jump += cheer * (bounce * (6 + depth) - jump);
                    reach += cheer * (15 + 3 * depth + seed % 4 - 3 * sweep * sweep - reach);
                    swing = cheer * sweep * (4 + depth * 2);
                    dx += cheer * (length * Math.Sin(sweep) - dx);
                    dy += cheer * (length * Math.Cos(sweep) - dy);
                }
                if (rail)
                {
                    jump = Math.Min(3, jump * 0.55);
                    reach = Math.Min(5, reach * 0.48);
                    dy = Math.Min(dy, 8 + 2 * depth);
                }
                int drift = rail ? 8 : 35 + seed % 48;
                // Even the first five fans can join the call with bare hands.
                if (call.Strength > 0)
                {
                    wave += (direction * 2 - wave) * call.Strength;
                    swing += (5 + depth) * direction * call.Strength;
                    reach += call.Strength * (6 - 2 * Math.Abs(direction));
                }
                int x = home + Round(wave * (depth + 1) - travel * drift);
                int baseline = rail ? 118 + depth * 7 + seed % 3 : row == 0 ? 99 + seed % 7 :
                    row == 1 ? 107 + seed % 5 : 111 + seed % 4 + Math.Min(7, Fans / 5);
                int y = baseline + Round(44 * travel) - Round(jump);
                int r = (rail ? 5 + depth * 2 : 4 + row * 3) + seed % 2;
                if (travel > 0) y += Round(Math.Sin(show.Now * 17 + i) * Math.Min(2, travel * 16));
                int shade = rail ? (depth == 0 ? 0x28264b : 0x16152f) :
                    row == 0 ? 0x393861 : row == 1 ? 0x292950 : 0x191836;
                int stick = ConcertColor != 0 ? ConcertColor : seed % 3 == 0 ? primary : Sticks[(seed + i) % Sticks.Length];
                if (lit && answer > 0) stick = Mix(stick, call.Color, answer);
                int rim = Mix(shade, lit ? stick : Edge, lit ? 0.36 + 0.15 * ConcertPulse : 0.40);
                if (regular && rest > 0) SettleFan(i, show.Now, rest, ref x, ref y, ref rim);
                if (facing < 0) x = Crowd.Mirror(x);
                dx *= facing;
                int hand = facing * (seed % 5 == 1 ? -1 : 1);
                int u = x + hand * (r + 2) + facing * Round(swing), v = y - Round(reach) + seed % 4;
                int tx = u + Round(dx), ty = v - Round(dy);
                if (rail) ty = Math.Max(106, ty);
                int ticket = requests && row == 2 ? Array.IndexOf(carriers, i) : -1;
                // Unlit fans fold their fists behind their shoulders when
                // the music fades. They can still raise them for applause.
                double tuck = lit ? 0 : excited ? (1 - cheer) * (1 - motion) : 1 - reaction.Fist;
                tuck *= 1 - call.Strength;
                if (regular) tuck = Math.Max(tuck, Math.Min(1, rest * 3));
                if (ticket >= 0)
                {
                    // Set down the stick and lean within the same seat.
                    tuck = Math.Max(tuck, signs.Tuck(ticket));
                    if (share)
                        x += Round((1 - ticket) * 9 * signs.BoardLift(1));
                    else
                        x += Round(Math.Max(-5, Math.Min(5, signs.X(ticket) - x)) * signs.BoardLift(ticket));
                    y += Round(Math.Max(0, 117 - y) * signs.BoardLift(ticket));
                    holders[ticket] = new Point(x, y);
                }
                if (tuck > 0 && tuck < 1)
                {
                    u += Round((x + hand * (lit ? 7 : r - 4) - u) * tuck);
                    v += Round(((lit ? H + 4 : y + r + 1) - v) * tuck);
                    tx = u + Round(dx + (hand * length - dx) * tuck);
                    ty = v - Round(dy * (1 - tuck));
                }
                if (tuck < 1)
                {
                    Bar(x + hand * 3, y + 6, u, v, Ink, depth + 1);
                    Bar(x + hand * 3, y + 6, u, v, shade, depth);
                    if (lit) Lightstick(u, v, tx, ty, stick, depth, tuck, cheer, facing, answer, crest);
                    else
                    {
                        // A raised fist and a wristband before fans have lights.
                        Box(u - 2, v - 3, 5, 5, Ink);
                        Box(u - 1, v - 2, 3, 3, Mix(shade, Edge, 0.35));
                    }
                    Box(u - 1, v + 2, 3, 2, rim);
                }
                int shoulder = y + r - 1 + (!excited ? Round(jump * (1 - cheer)) : 0);
                var fan = new Fan { X = x, Y = y, Radius = r, Shade = shade, Rim = rim, Seed = seed,
                    Shoulder = shoulder, Index = i, Facing = facing };
                if (!excited && reaction.Clap > 0)
                    QuietClap(fan, show.Now, reaction.Clap * (ticket < 0 ? 1 : 1 - signs.Tuck(ticket)));
                if (row == 2) foreground[visible++] = fan;
                else DrawFan(fan, row);
            }
            // The boards emerge from behind the nearest heads. Keeping
            // this order at rest also prevents a layer jump on hover.
            if (requests) RequestSigns(signs, beat, sway, share);
            for (int i = 0; i < visible; i++)
            {
                Fan fan = foreground[i];
                DrawFan(fan, 2);
                if (rest > 0 && IsRegular(fan.Index)) DrawRegular(fan, show.Now, rest);
            }
        }

        private void QuietClap(Fan fan, double now, double lift)
        {
            // Three claps, then a breath. Local timing keeps the room moving
            // even with a frozen beat, with neighbors taking different rests.
            double count = (now * (1.65 + .12 * (fan.Seed % 5)) + fan.Seed * .37) % 5;
            lift *= Performance.Ease(count / .65) * Performance.Ease((4 - count) / .65);
            if (lift <= 0) return;
            int r = fan.Radius, d = fan.Facing, size = r >= 7 ? 1 : 0;
            double open = .5 + .5 * Math.Cos(2 * Math.PI * count);
            int x = fan.X + d * (r - 3 + Round(lift * (6 + 2 * size)));
            int y = fan.Y + r - Round(lift * (r * 1.45 - open * 2));
            int gap = Round(lift * (1 + size + open * (2 + size)));
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + side * gap;
                int elbow = fan.X + d * (r - 2) + side * (2 + size);
                Bar(elbow, fan.Y + r, u, y, Ink, size + 1);
                Bar(elbow, fan.Y + r, u, y, fan.Shade, size);
                Box(u - size, y - size - 1, 1 + 2 * size, 2 + size, fan.Rim);
                if (size > 0 && lift > .8 && open < .10)
                    Bar(x + side * 2, y - 5, x + side * 3, y - 7, fan.Rim);
            }
        }

        private void Lightstick(int u, int v, int tx, int ty, int color, int depth, double tuck, double cheer,
            int facing, double answer, double crest)
        {
            int radius = 5 + depth * 2 + Round(ConcertPulse * 3 + 2 * answer + 3 * crest);
            double power = 0.29 + ConcertPulse * 0.42 + cheer * 0.25 + .26 * answer;
            Glow((u + tx) / 2, (v + ty) / 2, radius, color, (1 - tuck) * power);
            int core = Mix(color, White, 0.44 * ConcertPulse * (1 - answer));
            if (depth > 0) Bar(u, v, tx, ty, Mix(color, Ink, 0.28 - 0.2 * ConcertPulse), 1);
            Bar(u, v, tx, ty, core);
            if (depth > 0) Bar(u + facing, v, tx + facing, ty, Mix(core, White, 0.70));
            Dot(tx, ty, White);
            if (crest * (1 - tuck) > .7) Spark(tx, ty, 1, Ice);
        }

        private void DrawFan(Fan fan, int row, int bottom = H)
        {
            int x = fan.X, y = fan.Y, r = fan.Radius, shade = fan.Shade, rim = fan.Rim, d = fan.Facing;
            // Continue the shoulders to the taskbar in sparse rows. The
            // collars stay anchored as the heads nod toward the stage.
            int shoulder = fan.Shoulder;
            int jacket = Mix(shade, Ink, 0.32);
            for (int line = shoulder; line < bottom; line++)
            {
                int w = Math.Min(r + 3, r - 1 + (line - shoulder) * 2);
                if (line > shoulder + r + 2) w--;
                Box(x - w - 1, line, 2 * w + 3, 1, Ink);
                Box(x - w, line, 2 * w + 1, 1, jacket);
                Dot(x + d * w, line, Mix(jacket, rim, 0.48));
            }
            Bar(x + d, shoulder + 1, x + d * r, shoulder, rim);
            Bar(x - d * (r - 1), shoulder, x, shoulder + 1, Mix(shade, rim, 0.6));
            Oval(x, y, r + 1, r + 1, Ink);
            Oval(x, y, r, r, shade);
            // The stage lights catch the edges facing the performers.
            int glint = Mix(rim, Lilac, 0.32);
            for (int j = -r + 1; j <= 2; j++)
            {
                int edge = Round(Math.Sqrt(r * r - j * j));
                Light(x + d * (edge - 1), y + j, glint, 0.6);
                Light(x + d * (edge - 2), y + j, glint, 0.25);
            }
            Bar(x + d, y - r, x + d * (r / 2), y - r + 1, glint);
            Bar(x + d * (r / 2 + 1), y - r + 1, x + d * r, y - 2, glint);
            Box(x + d * r, y - 1, 1, 3, rim);
            if (row == 0) return;
            switch (fan.Seed % 5)
            {
                case 0: // high bun
                    Oval(x - d * 4, y - r, r / 2, r / 2, shade);
                    Box(x - d * 4 - (d > 0 ? 2 : 1), y - r - 3, 4, 1, rim);
                    break;
                case 1: // fan headband
                    Box(x - r, y - 2, 2 * r + 1, 2, rim);
                    Bar(x - d * r, y - 1, x - d * (r + 3), y - 4, rim, 1);
                    break;
                case 2:
                    Bar(x - d * 2, y - r + 1, x - d * 6, y - r - 2, shade, 1);
                    Bar(x - d, y - r + 1, x + d * 2, y - r - 2, shade, 1);
                    break;
                case 3:
                    Oval(x - d * r, y + 5, r / 2, r - 1, shade);
                    Box(x - d * r - (d > 0 ? 2 : 1), y, 4, 2, rim);
                    break;
            }
        }
    }
}
