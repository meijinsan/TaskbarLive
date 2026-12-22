using System;
using System.Drawing;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private const int SplitCenter = Center + 5, SplitSpace = 80, SplitFloor = 99, SplitRear = 50;
        private static readonly int[] SplitColors = { 0xff4283, 0xffb342, 0x16e5d5 };

        // A sixteen-beat opening, then one four-beat handoff per thirty-two
        // beats. A pause freezes the current stride. At a curtain call
        // everyone finishes walking to the nearest set of marks.
        private Performance splitShow;
        private double splitLastBeat, splitOffset, splitStart, splitEnd;
        private bool splitDocking;
        private const int SplitPeriod = 32, SplitOpening = 16, SplitDuration = 4;
        private double islandWave, islandSweep;
        private double islandRig = 1;

        private static double CrossingBeat(double phase)
        {
            return phase % SplitPeriod - SplitOpening;
        }

        private double SplitClock(Performance show)
        {
            double beat = show.StageBeat;
            if (show != splitShow || beat < splitLastBeat || show.State == Act.Empty)
            {
                splitShow = show;
                splitDocking = false;
                splitOffset = 0;
            }
            splitLastBeat = beat;
            double phase = beat + splitOffset;
            if (show.State == Act.Bow || show.State == Act.Break || show.SideStairs)
            {
                if (!splitDocking)
                {
                    splitStart = phase;
                    double travel = CrossingBeat(phase);
                    splitEnd = travel > 0 && travel < SplitDuration ?
                        phase - travel + (travel < SplitDuration / 2.0 ? 0 : SplitDuration) : phase;
                    splitDocking = true;
                }
                double settle = show.State == Act.Bow ? Performance.Ease(show.Age / 0.78) : 1;
                phase = splitStart + (splitEnd - splitStart) * settle;
                splitOffset = phase - beat;
            }
            else splitDocking = false;
            return phase;
        }

        // Half a stride ahead at touchdown, half a stride behind at lift-off.
        // Work in runway pixels first, then compensate for depth so that a
        // planted boot stays on the same light throughout the step.
        private static StairStep IslandStride(int dock, double t, double size)
        {
            if (t <= 0 || t >= 1) return default(StairStep);
            int steps = dock == 2 ? 10 : 8;
            int dx = dock == 2 ? -2 * SplitSpace : SplitSpace;
            int dy = (dock == 0 ? -1 : dock == 1 ? 1 : 0) * (SplitFloor - SplitRear);
            double progress = t * steps;
            int index = (int)progress;
            double u = progress - index, arc = Math.Sin(Math.PI * u);
            double fixedAt = (index + .5) / steps;
            double swingAt = fixedAt + (2 * Performance.Ease(u) - 1) / steps;
            var plant = new Point(Round((dx * fixedAt - Round(dx * t)) / size),
                Round((dy * fixedAt - Round(dy * t)) / size));
            var swing = new Point(Round((dx * swingAt - Round(dx * t)) / size),
                Round((dy * swingAt - Round(dy * t)) / size - 7 * arc));
            int direction = Math.Sign(dx);
            int leg = (index & 1) == 0 ? -direction : direction;
            return new StairStep {
                Crossing = direction, Floor = plant.Y, Swing = -leg * arc,
                Sway = leg * (2 * u - 1), Left = leg < 0 ? swing : plant, Right = leg > 0 ? swing : plant
            };
        }

        private void SplitStage(Performance show, Idol idol)
        {
            double phase = SplitClock(show);
            double travel = CrossingBeat(phase);
            // Briefly accelerate and brake, keeping an even cadence between.
            double u = Math.Max(0, Math.Min(1, travel / SplitDuration));
            double t = (u + Performance.Ease(u)) / 2;
            int rotation = (int)(phase / SplitPeriod) % 3;
            double on = show.StagePosition * (0.56 + 0.44 * show.Motion);
            double front = CastApproach(show);

            int primary = Idol.Fabrics[idol.Fabric];
            IslandCrowd(show, primary, false);
            IslandBanks(on);
            IslandWalkways(show, on);
            for (int dock = 0; dock < 3; dock++)
                IslandPlatform(dock, show, on);
            // The crossing performers pass in front of the pit.
            IslandCrowd(show, primary, true);
            DrawStairs(Mix(Edge, Ice, on), ConcertColor == 0 ? Aqua : ConcertColor);
            if (front <= 0 || Band == null) return;

            // Each performer walks to the clockwise neighbor along
            // the corresponding catwalk. The two diagonal runs trade depth
            // halfway through. The horizontal run is always in front.
            for (int pass = 0; pass < 3; pass++)
            {
                int dock = pass < 2 && t < .5 ? 1 - pass : pass;
                int next = (dock + 1) % 3;
                int index = (dock + 3 - rotation) % 3;
                if (index >= Band.Count) continue;
                int x = SplitCenter + Round(SplitSpace * (dock - 1 + (next - dock) * t));
                double depth = dock == 2 ? 1 : dock == 0 ? 1 - t : t;
                int y = SplitRear + Round((SplitFloor - SplitRear) * depth);
                double size = .58 + .28 * depth;
                var s = Band.Shows[index];
                var star = Band.Members[index];
                if (front < 1 && show.SideStairs)
                {
                    // The upstage member takes the diagonal leading to
                    // the chosen stairs. Both front members use the crosswalk.
                    if (depth == 0) size += .28 * Performance.Ease((1 - front) / .38);
                    WalkStairs(s, star, front, x, y, size, SplitCenter - show.ExitSide * SplitSpace);
                }
                else if (front < 1)
                    StageLift(s, star, front, x, y, size, Round(32 * size));
                else
                {
                    // Stow fixed equipment before the first step. Bring it
                    // back only after both feet reach the destination.
                    islandRig = Performance.Ease(Math.Max(-travel, travel - SplitDuration) / .75);
                    islandWave = Performance.Ease(Math.Min(travel, SplitDuration - travel) / .55);
                    islandSweep = Math.Sin(travel * Math.PI * 1.75 + index * .6);
                    try { CapturePerformer(s, star, 0, IslandStride(dock, t, size)); }
                    finally { islandWave = 0; islandRig = 1; }
                    ProjectCel(x, y, size, .06 * (1 - depth));
                }
            }
        }

        // Fill the three catwalks behind the island rims. The same slopes
        // guide the feet and the players' equipment throughout the handoff.
        private void IslandWalkways(Performance show, double on)
        {
            const int run = SplitFloor - SplitRear;
            int deck = Mix(0x696789, 0xf0eaff, on);
            int rail = Mix(0x413153, 0x9a98c6, on);
            // A low bank of seats follows the inside of the triangle.
            // The first row sits behind a shallow rail, even on quiet nights.
            for (int y = SplitRear + 8; y < SplitFloor - 6; y++)
            {
                int half = (y - SplitRear - 8) * SplitSpace / run;
                int floor = y < 80 ? 0x181730 : 0x14122a;
                int color = y == 80 ? Mix(Rim, rail, .25) : y == 81 ? Ink : floor;
                Box(SplitCenter - half, y, 2 * half + 1, 1, color);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int accent = SplitColors[side + 1];
                for (int j = 0; j <= run; j++)
                {
                    double f = j / (double)run;
                    int x = SplitCenter + side * Round(SplitSpace * f);
                    int y = SplitRear + j, w = 10 + Round(5 * f);
                    int hue = Mix(0x595079, Mix(SplitColors[1], accent, f), on);
                    int glow = ConcertColor == 0 ? hue : ConcertColor;
                    double chase = Math.Cos(2 * Math.PI * (show.SceneBeat * .5 - side * f * 2));
                    int lamp = Mix(hue, White, on * (.48 + .44 * chase));
                    Box(x - w - 3, y, 2 * w + 7, 8, Ink);
                    Box(x - w - 2, y, 2 * w + 5, 6, rail);
                    Box(x - w - 2, y, 2 * w + 5, 4, Mix(0x342957, glow, .35 + .25 * chase));
                    Box(x - w - 1, y, 2 * w + 3, 2, Ink);
                    Box(x - w, y, 2 * w + 1, 1, lamp);
                    Box(x - w + 3, y, 2 * w - 5, 1, j % 6 == 2 ? Mix(deck, hue, .18) : deck);
                    if (j % 6 == 5) Dot(x - side * (w + 3), y + 3, glow);
                }
            }
            // Downstage lane, with individual footlights under the lip.
            for (int u = -SplitSpace; u <= SplitSpace; u++)
            {
                int x = SplitCenter + u;
                int hue = Mix(SplitColors[0], SplitColors[2], .5 + u / (2.0 * SplitSpace));
                int edge = Mix(Steel, hue, on);
                Box(x, SplitFloor - 6, 1, 22, Ink);
                Box(x, SplitFloor - 5, 1, 14, edge);
                int tile = u % 11 == 0 ? Mix(deck, rail, .4) : deck;
                Box(x, SplitFloor - 4, 1, 12, tile);
                // A narrow safety rail anchors the shoulders at the pit.
                // Leave the front half clear for the performers' feet.
                if (Math.Abs(u) <= 39)
                {
                    Box(x, SplitFloor - 4, 1, 4, Mix(tile, rail, .5));
                    Dot(x, SplitFloor, Rim);
                    Dot(x, SplitFloor + 1, Mix(rail, edge, .6));
                }
                if (u % 6 == 0) continue;
                double chase = (.55 + .45 * Math.Cos(u * .16 + show.SceneBeat * Math.PI)) * on;
                Box(x, SplitFloor + 9, 1, 4, Mix(Rim, ConcertColor == 0 ? edge : ConcertColor, chase));
            }
        }

        private void IslandPlatform(int dock, Performance show, double on)
        {
            bool rear = dock == 1;
            int x = SplitCenter + (dock - 1) * SplitSpace, y = rear ? SplitRear : SplitFloor;
            int w = rear ? 28 : 42, h = rear ? 6 : 9, skirt = rear ? 6 : 10;
            int accent = SplitColors[dock];
            int edge = Mix(0x5a5078, accent, on);
            int light = ConcertColor == 0 ? edge : ConcertColor;
            int pearl = Mix(0x8e90aa, White, on);
            int line = Mix(edge, White, (.34 + .55 * show.ScenePulse) * on);
            for (int j = -w; j <= w; j++)
            {
                int lip = Round(h * Math.Sqrt(1 - (double)(j * j) / (w * w)));
                int u = x + j;
                Box(u, y + lip, 1, skirt + 2, Ink);
                Box(u, y + lip + 1, 1, skirt - 1, 0x32294f);
                if ((j + w) % 7 != 0)
                {
                    double chase = .52 + .48 * Math.Cos(j * .19 - show.SceneBeat * 2);
                    Box(u, y + lip + 2, 1, skirt - 3, Mix(Rim, light, on * (.3 + .7 * chase)));
                }
                Dot(u, y + lip + skirt, edge);
            }
            Oval(x, y, w + 1, h + 1, Ink);
            Oval(x, y, w, h, line);
            Oval(x, y, w - 2, h - 1, pearl);
            int starHeight = rear ? 4 : 7;
            for (int v = -starHeight; v <= starHeight; v++)
            {
                int index = Round((v + starHeight) * 7.0 / starHeight);
                int half = SplitStarWidths[index] * (w - 8) / 8;
                int gap = Math.Max(0, index - 11) * (w - 8) / 8;
                Box(x - half, y + v, half - gap + 1, 1, edge);
                Box(x + gap, y + v, half - gap + 1, 1, edge);
            }
            for (int i = -1; i <= 1; i++)
            {
                int u = x + i * (w - 7);
                int v = y + (i == 0 ? h : h / 2);
                Glow(u, v, 8, light, on * (.38 + .28 * show.ScenePulse));
                Spark(u, v, 1, line);
            }
        }

        private static readonly int[] SplitStarWidths = { 0, 0, 1, 1, 2, 5, 8, 7, 6, 5, 4, 4, 4, 5, 5 };

        // Two raked seating blocks behind the diagonal lanes. Composite
        // the terraces behind the fading fans and the near rail in front.
        private void IslandBanks(double on)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int hue = ConcertColor == 0 ? SplitColors[1 + side] : ConcertColor;
                int strip = Mix(Steel, hue, on * (.48 + .25 * ConcertPulse));
                int step = Mix(0x272642, strip, .18);
                for (int u = 30; u <= 124; u++)
                {
                    int x = SplitCenter + side * u;
                    int top = 25 + (u / 12) * 6;
                    int lip = 37 + u / 2;
                    int bottom = Math.Min(102, SplitRear + 7 + u * 2 / 3);
                    for (int y = top; y < lip; y++)
                    {
                        int fg = pixels[y * W + x], alpha = (int)((uint)fg >> 24);
                        if (alpha == 255) continue;
                        int bg = (y - top + 5) % 6 < 2 ? step : 0x18172f;
                        Dot(x, y, (fg & 0xffffff) + Mix(bg, 0, alpha / 255.0));
                    }
                    Box(x, lip, 1, bottom - lip, Ink);
                    Box(x, lip + 2, 1, bottom - lip - 3, 0x292648);
                    Dot(x, lip, strip);
                    if (u % 10 < 2)
                    {
                        Box(x, lip - 5, 1, 5, 0x343253);
                        Dot(x, lip - 5, strip);
                        Box(x, lip + 2, 1, bottom - lip - 3, Night);
                    }
                    Dot(x, lip - 5, Mix(Steel, strip, .56));
                    if (u % 10 >= 4 && u % 10 <= 7)
                        Dot(x, lip + 4, Mix(Steel, strip, .79));
                }
            }
        }

        // One clock keeps the whole cast on its marks until any floor
        // instruments have folded out of the way of the departing group.
        private double CastApproach(Performance show)
        {
            double front = show.StagePosition;
            if (front > 0 && front < 1 && Band != null)
                for (int i = 0; i < Band.Count; i++)
                    if (HasStand(Band.Shows[i])) return ApproachMark(front);
            return front;
        }

        // Move the rear audience and one of the two rail rows inside.
        // The ten front-rail seats and every sign carrier keep their places.
        private static bool InsideIslands(Crowd.Seat seat)
        {
            return seat.Row == 0 || seat.Row == 4 || (seat.Row == 1 && seat.Index == 0);
        }

        private struct IslandFan
        {
            public int Arrival, Seed, X, Y, Row;
            public bool Pit;
        }
        private static readonly IslandFan[] IslandSeats = IslandSeating(Crowd.Seats);
        private static readonly IslandFan[] IslandCenterSeats = IslandSeating(Crowd.Centered);

        private static IslandFan[] IslandSeating(Crowd.Seat[] source)
        {
            var seats = Array.FindAll(source, InsideIslands);
            Array.Sort(seats, (a, b) => a.Arrival.CompareTo(b.Arrival));
            var result = new IslandFan[seats.Length];
            int flank = 0, pocket = 0;
            int[] pit = { 8, 10, 4, 9, 5, 7, 1, 11, 3, 6, 0, 2 };
            for (int n = 0; n < seats.Length; n++)
            {
                var seat = new IslandFan { Arrival = seats[n].Arrival, Seed = seats[n].Seed };
                if (n == 0 || n % 3 == 1)
                {
                    // Widen each row to follow the diagonals down to the rim.
                    int slot = pit[pocket++];
                    seat.Pit = true;
                    seat.Row = slot < 7 ? 0 : 1;
                    seat.X = slot < 3 ? (slot - 1) * 15 :
                        slot < 7 ? (slot - 3) * 16 - 24 : (slot - 9) * 15;
                    seat.Y = slot < 3 ? 70 : slot < 7 ? 81 : 91;
                }
                else
                {
                    // Eleven listeners on each bank, in two staggered rows.
                    int side = flank % 2 == 0 ? -1 : 1;
                    int slot = (flank / 2 * 7 + 1) % 11;
                    flank++;
                    seat.Row = slot % 2;
                    seat.X = side * (41 + slot * 7);
                    seat.Y = 35 + slot * 7 / 2 + 10 * seat.Row;
                }
                result[n] = seat;
            }
            Array.Sort(result, (a, b) => a.Y.CompareTo(b.Y));
            return result;
        }

        private int[] pitBackdrop;
        private void IslandCrowd(Performance show, int primary, bool pit)
        {
            double arrival = Performance.Ease((show.CrowdPosition - .09) / .54);
            if (arrival <= 0) return;
            // Only the pit has scenery behind the departing audience.
            // Keep that small strip intact as the silhouettes fade away.
            const int left = SplitCenter - 64, top = 40, width = 128, rows = 72;
            if (pit && arrival < 1)
            {
                if (pitBackdrop == null) pitBackdrop = new int[width * rows];
                for (int row = 0; row < rows; row++)
                    Array.Copy(pixels, (top + row) * W + left, pitBackdrop, row * width, width);
            }
            int sticks = Crowd.Lightsticks(Fans);
            var reaction = new CrowdReaction(show);
            double motion = show.Motion, cheer = reaction.Strength, pulse = show.ScenePulse;
            foreach (var seat in alignment == 1 ? IslandCenterSeats : IslandSeats)
            {
                if (seat.Pit != pit || seat.Arrival > Fans) continue;
                bool lit = seat.Arrival <= sticks;
                int facing = seat.X < 0 ? 1 : -1, seed = seat.Seed;
                int radius = 3 + seat.Row + seed % 2;
                double phase = show.SceneBeat * Math.PI + .013 * seed;
                double swing = (.27 + motion * .73) * Math.Sin(phase);
                double hop = pulse * (1 + seat.Row);
                double crest, answer = call.Response(Math.Abs(seat.X), alignment == 1, out crest);
                if (!lit) hop = motion * Math.Cos(phase * 2) + crest;
                swing += (call.Sweep - swing) * (lit ? call.Follow : call.Strength);
                hop += 2 * crest;
                if (cheer > 0)
                {
                    double wave = reaction.Sweep(show.Now * (14 + seed % 6) + seed);
                    swing += (wave - swing) * cheer;
                    hop += (3 + 2 * reaction.Sweep(show.Now * 11 + seed) - hop) * cheer;
                }
                int x = SplitCenter + seat.X + Round(swing);
                int y = seat.Y + seed % 3 - Round(hop) + Round((1 - arrival) * (pit ? 3 : 9));
                bool near = pit && seat.Row == 1;
                if (near) y = Math.Min(SplitFloor - 6, y);
                int shade = seat.Row == 0 ? 0x37335b : 0x201c40;
                int tint = ConcertColor != 0 ? ConcertColor :
                    seed % 3 == 0 ? primary : Sticks[(seed + seat.Arrival) % Sticks.Length];
                if (lit && answer > 0) tint = Mix(tint, call.Color, answer);
                int rim = Mix(shade, lit ? tint : Edge, .38 + .19 * ConcertPulse);
                double cue = call.Strength;
                if (lit || reaction.Fist > .15 || cue > .15)
                {
                    int hand = facing * (seed % 3 == 0 ? -1 : 1);
                    int u = x + hand * (radius + 1) + Round(swing * (2 * cheer + 5 * cue));
                    int v = y - Round(1 + motion * 3 + 3 * cheer + 4 * cue);
                    int length = 6 + seat.Row + seed % 3;
                    Bar(x + hand, y + radius, u, v, Ink, 1);
                    Bar(x + hand, y + radius, u, v, rim);
                    if (lit)
                        Lightstick(u, v, u + Round((3 + 3 * cheer + 5 * cue) * swing),
                            v - length + Round(4 * cue * Math.Abs(swing)),
                            tint, 0, 0, cheer, facing, answer, crest);
                    else Box(u - 1, v - 1, 3, 3, rim);
                }
                int shoulder = near ? Math.Min(y + radius, SplitFloor - 3) : y + radius;
                var fan = new Fan { X = x, Y = y, Radius = radius, Shade = shade, Rim = rim,
                    Seed = seed, Shoulder = shoulder, Facing = facing };
                if (!lit && reaction.Clap > 0) QuietClap(fan, show.Now, reaction.Clap);
                int bottom = near ? SplitFloor + 1 : pit ? (seat.Y < 80 ? 80 : SplitFloor - 6) :
                    Math.Min(y + 22, SplitFloor);
                DrawFan(fan, seat.Row, bottom);
            }
            // Let the listeners fade with the crowd while the rail and
            // luminous walkways stay in place after the show.
            if (arrival >= 1) return;
            for (int y = pit ? top : 10; y < (pit ? top + rows : H); y++)
            for (int u = pit ? left : SplitCenter - 128; u < (pit ? left + width : W); u++)
            {
                int offset = y * W + u, pixel = pixels[offset];
                int bg = pit ? pitBackdrop[(y - top) * width + u - left] : 0;
                if (pixel == bg) continue;
                int alpha = Round(((uint)bg >> 24) * (1 - arrival) + ((uint)pixel >> 24) * arrival);
                pixels[offset] = alpha << 24 | Mix(bg, pixel, arrival);
            }
        }
    }
}
