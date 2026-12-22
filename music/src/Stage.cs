using System;
using System.Drawing;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private const int Steel = 0x464375, Edge = 0x8d91c3, Rim = 0x242344;
        private const int Lilac = 0xb187ff, Warm = 0xffe4b4, Night = 0x191638;
        // The rear centerline sits upstage and to the right of the soloist.
        private const int Rear = Center + 12;
        // Save values 0..3 belong to the original venue collection.
        private static readonly int[] VenueColors = {
            0, 0xffcc73, 0xb35dff, 0xff593e,
            0x67c7ff, 0xffbd70, 0x80ffcf, 0xff3b9d, 0xff8045, 0xffd076, 0xc76cff,
            0x40ffc4, 0xff977a, 0x769fff
        };
        public int Venue, Costume, Fans = Progress.Attendance[0];
        public string Promotion;
        public RequestState Requests;
        private int alignment = 2;
        internal const int CenterShift = 192;

        public Bitmap Draw(Performance show, Idol idol)
        {
            return DrawScene(show, idol, 2);
        }

        private Bitmap DrawScene(Performance show, Idol idol, int position)
        {
            alignment = position;
            Array.Clear(pixels, 0, pixels.Length);
            UpdateLights(show);
            UpdateCrowdWave(show, idol);
            // The cameras share screen coordinates with the mixer. Moving
            // the overlay must never reverse the set or its neon lettering.
            if (Venue == SpecialStages.Podcast)
            {
                Podcast(show, idol, RequestState.RoomCenter(position));
                MixerKeys(show);
                return Finish();
            }
            int accent = Idol.Fabrics[idol.Fabric];
            switch (Venue)
            {
                case SpecialStages.Studio: StudioSession(show, idol); break;
                case SpecialStages.Jazz: JazzClub(show, idol); break;
                case SpecialStages.Islands: SplitStage(show, idol); break;
                case SpecialStages.Terrace: TierStage(show, idol); break;
                case SpecialStages.Orbit: OrbitStage(show, idol); break;
                default: StandardStage(show, idol, accent); break;
            }
            PositionStage();
            if (Venue == SpecialStages.Studio)
            {
                StudioScreen(show, Band != null && Band.Count > 0 ? Band.Members[0] : idol);
                MixerKeys(show);
                return Finish();
            }
            if (Venue == SpecialStages.Jazz)
            {
                // The patrons move with the stage, but their thoughts always
                // read Previous, Play/Pause, Next from left to right.
                if (Requests != null && Requests.Bubbles && Requests.Lift > 0 &&
                    Requests.Center == RequestState.RoomCenter(alignment) && show.State != Act.Empty)
                    JazzThoughts(Requests);
                return Finish();
            }
            if (show.State != Act.Empty)
            {
                Audience(show, accent, Requests);
                if (Promotion != null && (Requests == null || Requests.Lift == 0) && (show.Motion > 0 || show.Applause > 0))
                    FanSign(show, Promotion, Gold);
            }
            else if (show.Lingering) Audience(show, accent);
            return Finish();
        }

        private void StandardStage(Performance show, Idol idol, int accent)
        {
            int stageColor = ConcertColor != 0 ? ConcertColor : Venue == 0 ? accent : VenueColors[Venue];
            double on = show.StagePosition * (0.64 + 0.36 * show.Motion);
            double beat = show.SceneBeat, pulse = show.ScenePulse;
            int wash = ConcertColor != 0 ? Mix(ConcertColor, White, 0.18 * ConcertPulse)
                : Mix(stageColor, Lilac, 0.36 + 0.32 * Math.Cos(beat * 0.39));

            // An open rig, separate light panels and a raised, foreshortened deck.
            // Empty space between the lights belongs to the desktop.
            if (Venue < 4)
            {
                Halo(on, wash, beat, pulse);
                for (int side = -1; side <= 1; side += 2)
                    Wings(side, on, side < 0 && ConcertColor == 0 ? Aqua : stageColor, beat, show);
            }
            VenueBackdrop(Venue, beat, on, pulse, stageColor);
            if (on > 0 && (Venue < 4 || Venue >= 7))
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = Rear + side * 78;
                    int sweep = Round(38 * Math.Sin(beat * 0.55 + side * 0.4));
                    int key = side < 0 && ConcertColor == 0 ? Aqua : wash;
                    Beam(x, Center + side * (12 + sweep), 4, key, on * (0.29 + ConcertPulse * 0.16));
                    Beam(x, Center + side * (102 - sweep / 2), 19, Warm, on * (0.18 + pulse * 0.08));
                    Beam(Rear + side * 47, Center - side * (43 + sweep), 14,
                        ConcertColor == 0 ? Lilac : wash, on * 0.21);
                }
                Glitter(beat, wash, on);
            }
            Platform(on, pulse, Venue >= 4 ? stageColor : wash, beat);
            VenueTrim(Venue, beat, on, pulse, stageColor);
            if (show.State != Act.Empty) Ensemble(show, idol);
        }

        // Move the whole stage, including the cast and lights, in native pixels.
        // The audience, text and controls draw in screen coordinates afterwards.
        private void PositionStage()
        {
            if (alignment == 2) return;
            for (int row = 0; row < pixels.Length; row += W)
            {
                if (alignment == 1)
                {
                    Array.Copy(pixels, row + CenterShift, pixels, row, W - CenterShift);
                    Array.Clear(pixels, row + W - CenterShift, CenterShift);
                }
                else
                {
                    for (int l = row, r = row + W - 1; l < r; l++, r--)
                    {
                        int ink = pixels[l];
                        pixels[l] = pixels[r];
                        pixels[r] = ink;
                    }
                }
            }
        }

        private void Beam(int from, int to, int top, int color, double strength)
        {
            for (int y = top; y < 93; y++)
            {
                double t = (y - top) / (93.0 - top);
                int x = Round(to + (from - to) * t);
                int r = 2 + Round((1 - t) * 15);
                double a = strength * Math.Min(1, t * 2.6);
                for (int i = -r; i <= r; i++)
                {
                    double falloff = 1 - (double)(i * i) / (r * r);
                    Light(x + i, y, color, a * falloff);
                }
            }
        }

        private void Glitter(double beat, int color, double on)
        {
            for (int n = 0; n < 36; n++)
            {
                double t = (n * 0.618 + beat * (0.08 + n % 3 * 0.018)) % 1;
                int x = Center + (n % 2 == 0 ? -1 : 1) * (19 + n * 37 % 92) + Round(6 * Math.Sin(t * 5 + n));
                int y = 88 - Round(t * (60 + n % 4 * 6));
                double power = on * Math.Sin(t * Math.PI);
                int light = n % 3 == 0 ? Warm : n % 3 == 1 ? Ice : color;
                Light(x, y, light, power);
                if (power > 0.94 && n % 2 == 1) Spark(x, y, 1, light);
            }
        }

        private void Halo(double on, int color, double beat, double flash)
        {
            const int y = 58;
            int edge = Mix(Steel, Warm, on);
            // Concentric illuminated arcs behind the soloist, open at the foot.
            for (int j = -39; j <= 33; j++)
            {
                int r = Round(Math.Sqrt(39 * 39 - j * j));
                for (int i = -r; i <= r; i++)
                {
                    int d = i * i + j * j;
                    int c = Mix(0x302464, color, 0.19 + 0.4 * (double)(j + 39) / 72);
                    if (d > 36 * 36) c = d > 38 * 38 ? Ink : Mix(Steel, Lilac, on);
                    Light(Rear + i, y + j, Mix(Night, c, on), 0.34 + on * 0.56);
                }
            }
            for (int i = 0; i < 80; i++)
            {
                double a = Math.PI * i / 40;
                int x = Round(Math.Sin(a) * 42), v = Round(Math.Cos(a) * 42);
                if (v > 30) continue;
                int c = i % 5 == 0 ? edge : Mix(Steel, White, on * (0.55 + 0.42 * Math.Cos(a * 4 + beat * 1.6)));
                if (i % 5 == 0) Oval(Rear + x, y + v, 1, 1, c);
                else Dot(Rear + x, y + v, c);
            }
            if (on > 0)
            {
                Glow(Rear, y + 10, 42, Warm, 0.43 * on);
                Glow(Rear, y - 17, 20, Lilac, 0.35 * on);
                for (int i = 0; i < 18; i++)
                {
                    double t = i * 2.4 + beat * 0.09;
                    int x = Round(32 * Math.Sin(t)), v = Round(32 * Math.Cos(t));
                    if (v < 25) Light(Rear + x, y + v, White, on * (0.6 + 0.35 * Math.Sin(beat + i)));
                }
            }
            if (Venue != 0) return;
            // Small, winged star at the crown. No solid roof or speaker stacks.
            for (int side = -1; side <= 1; side += 2)
            for (int n = 0; n < 3; n++)
            {
                int u = Rear + side * (6 + n), v = 15 + n * 3;
                Bar(u, v + 1, u + side * (17 - n * 4), v - 3, Ink, 1);
                Bar(u, v, u + side * (17 - n * 4), v - 4, edge);
            }
            Glow(Rear, 14, 14, Gold, on * (0.36 + flash * 0.28));
            for (int j = -10; j <= 10; j++)
            {
                int half = Math.Max(1, Round(8 * Math.Pow(1 - Math.Abs(j) / 10.0, 2)));
                Box(Rear - half - 1, 14 + j, 2 * half + 3, 1, Ink);
                Box(Rear - half, 14 + j, 2 * half + 1, 1, Mix(Edge, Gold, on));
            }
            Spark(Rear, 14, 3, Mix(Steel, White, on));
        }

        private void Wings(int side, double on, int c, double beat, Performance s)
        {
            int tint = Mix(Edge, c, on);
            for (int p = 0; p < 3; p++)
            {
                int x = Rear + side * (51 + p * 15), top = 39 + p * 10;
                int baseY = 90 - p * 2;
                // Stagger the slanted panels, leaving air around each one.
                for (int j = top; j < baseY; j++)
                {
                    int u = x + side * ((baseY - j) / 7);
                    int w = Math.Min(5, Math.Min(j - top, baseY - j));
                    Box(u - w - 1, j, 2 * w + 3, 1, Ink);
                    Box(u - w, j, 2 * w + 1, 1, Mix(Rim, c, on * (j % 3 == 1 ? 0.21 : 0.08)));
                    Dot(u + w * side, j, tint);
                    if (w >= 4 && (j - top) % 4 == 0)
                    {
                        double level = p == 0 ? s.Sound.Mid : p == 1 ? s.Sound.Bass : s.Sound.High;
                        double gain = s.Motion * (0.14 + level * 0.8 + 0.12 * Math.Sin(j * 0.18 + beat * 3));
                        Box(u - 3, j, 7, 2, Mix(Steel, Mix(c, White, 0.42), gain));
                    }
                }
                int tip = x + side * ((baseY - top) / 7);
                Glow(tip, top - 2, 9, c, on * 0.55);
                Spark(tip, top - 2, 2, tint);
            }
            if (Venue != 0) return;
            for (int n = 0; n < 2; n++)
            {
                int prevX = Rear + side * 23, prevY = 20 + 7 * n;
                for (int k = 1; k <= 24; k++)
                {
                    int x = Rear + side * (23 + k * 3);
                    int y = 20 + 7 * n + Round(0.075 * k * k);
                    Bar(prevX, prevY, x, y, Mix(Rim, c, on * 0.36));
                    if (k % 2 == 0) Dot(x, y, Mix(Edge, Warm, on));
                    prevX = x; prevY = y;
                }
            }
        }

        private void Platform(double on, double flash, int color, double beat)
        {
            bool local = Venue == 4 || Venue == 5;
            int edge = Mix(Steel, local ? color : Ice, on * (local ? 0.50 : 0.93));
            if (ConcertColor != 0) edge = Mix(Steel, ConcertColor, on * (0.66 + 0.34 * ConcertPulse));
            int strip = Mix(Steel, color, 0.24 + 0.76 * on);
            // Rear risers and runway steps taper into the crowd, below the
            // performer. The crowd has a clear, uninterrupted sightline.
            for (int i = 0; i < 4; i++)
            {
                int r = 48 + i * 13, y = 78 + 4 * i, mid = Rear - i;
                Box(mid - r, y, 2 * r, 5, Ink);
                Box(mid - r + 2, y, 2 * r - 4, 1, edge);
                Box(mid - r + 2, y + 1, 2 * r - 4, 2, Mix(Rim, color, on * 0.36));
                if (!local)
                    for (int k = -r + 4; k < r; k += 6) Dot(mid + k, y + 2, Mix(Steel, Gold, on));
            }
            for (int j = 0; j < 17; j++)
            {
                int r = 91 + j * 2;
                int x = Rear - r - j / 2;
                int y = 92 + j;
                Box(x - 1, y, r * 2 + 3, 1, Ink);
                if (Venue >= 11)
                {
                    ThemeFloorRow(x + r, j, r, on, flash, color, beat);
                    continue;
                }
                int floor = Mix(0x32325f, 0x7768be, on * (1 - j / 21.0));
                if (local) floor = Mix(Venue == 4 ? 0x444561 : 0x7e4743, color, on * (0.25 - j * 0.01));
                Box(x, y, r * 2 + 1, 1, floor);
                if (j == 5 || j == 12) Box(x, y, r * 2 + 1, 1, local ? Rim : Mix(Steel, Lilac, on));
            }
            if (Venue == 13) FloorOrbits(on, flash);
            if (Venue < 11)
            {
                for (int i = -5; i <= 5; i++)
                    Bar(Rear + i * 17, 92, Center + i * 23, 108, local ? Rim : Mix(Rim, Lilac, on * 0.82));
            }
            if (local) LocalFloor(on);
            else Footlights(on, flash, edge, color);
            for (int j = 109; j < H; j++)
            {
                int r = 125 - Math.Min(9, j - 109);
                Box(Center - r + 5, j, r * 2 + 1, 1, Ink);
                Box(Center - r + 6, j, r * 2 - 1, 1, j == 109 ? edge : j == 111 ? strip : Night);
            }
            for (int i = -14; i <= 14; i++)
            {
                int x = Center + i * 8 + 5;
                double gain = 0.5 + 0.48 * Math.Sin(beat * 1.57 - i * 0.4);
                int shade = Mix(0x494877, Mix(color, Aqua, gain), on);
                Box(x - 3, 114, 7, 9, Rim);
                Box(x - 2, 115, 5, 2, shade);
                Box(x - 2, 119, 5, 2, Mix(Rim, shade, 0.6));
                Dot(x, 125, edge);
            }
            DrawStairs(edge, strip);
        }

        private void Footlights(double on, double flash, int edge, int color)
        {
            Oval(Center, Deck - 1, 53, 6, edge);
            Oval(Center, Deck - 1, 51, 5, Mix(Steel, color, on * 0.42));
            Oval(Center, Deck - 1, 38, 4, Mix(Steel, Warm, on * (0.6 + 0.13 * flash)));
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 3; i++)
            {
                int x = Rear + side * (47 + i * 16);
                Box(x - 5, 89, 11, 6, Ink);
                Box(x - 4, 90, 9, 2, Steel);
                int c = i == 0 ? Warm : side == -1 && ConcertColor == 0 ? Aqua : color;
                Glow(x, 89, 12, c, on * (0.53 + 0.27 * flash));
                Box(x - 3, 89, 7, 2, Mix(Steel, White, on));
            }
        }
    }
}
