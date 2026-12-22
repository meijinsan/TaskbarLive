using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The final stretch belongs to the floor equipment. Slow the walk
        // to a stop on its mark before the keyboard or drum kit rises.
        private const double RigMark = 0.86;

        private static bool HasStand(Performance s)
        {
            return s.UsesAmp ||
                s.Part == PerformanceMode.Piano || s.Part == PerformanceMode.Drums ||
                s.Part == PerformanceMode.DJ || s.Part == PerformanceMode.Harp;
        }

        private double RigRise(Performance s)
        {
            return islandRig * s.InstrumentMix * Performance.Ease((s.StagePosition - RigMark) / (1 - RigMark));
        }

        private static double ApproachMark(double position)
        {
            const double brake = 0.16, span = RigMark - brake / 2;
            double remaining = RigMark - position;
            if (remaining <= 0) return 1;
            if (remaining >= brake) return position / span;
            return 1 - remaining * remaining / (2 * brake * span);
        }

        private void Dancer(Performance s, Idol star)
        {
            double front = s.StagePosition;
            if (front <= 0) return;
            if (HasStand(s)) front = ApproachMark(front);
            if (front >= 1) Performer(s, star, 0);
            else if (s.SideStairs) WalkStairs(s, star, front, Center, Deck, 1, Center);
            else if (s.Route == StageRoute.Wing)
            {
                int distance = s.Part == PerformanceMode.Bass ? 188 : s.PlayingInstrument ? 176 : 156;
                double remaining = distance * (1 - front);
                WingArrival(s, star, Center + Round(remaining), Deck, 1, remaining);
            }
            else if (s.Route == StageRoute.Lift) StageLift(s, star, front);
            else RearStairs(s, star, front, BackDoors(front, 27));
        }

        // The edge of the deck is visible against the crowd in Center.
        // Step into the wing light before the whole sprite is on the deck.
        private void WingArrival(Performance s, Idol star, int x, int y, double scale, double remaining)
        {
            double opacity = Performance.Ease((W - 12 - x) / 26.0);
            if (opacity <= 0) return;
            CapturePerformer(s, star, remaining);
            ProjectCel(x, y, scale, opacity: opacity);
        }

        // Reuse a single transparent cel for all members. Leave room for
        // jumps, the bass headstock and the glow of instrument changes.
        private const int HalfWidth = 64, Above = 80, Below = 14, CelWidth = 2 * HalfWidth + 1;
        private int[] performerCel;

        private void CapturePerformer(Performance s, Idol star, double remaining, StairStep step = default(StairStep))
        {
            if (performerCel == null) performerCel = new int[CelWidth * (Above + Below + 1)];
            for (int row = 0; row <= Above + Below; row++)
            {
                int at = (Deck - Above + row) * W + Center - HalfWidth;
                Array.Copy(pixels, at, performerCel, row * CelWidth, CelWidth);
                Array.Clear(pixels, at, CelWidth);
            }
            Performer(s, star, remaining, step);
            for (int row = 0; row <= Above + Below; row++)
            {
                int at = (Deck - Above + row) * W + Center - HalfWidth;
                for (int i = 0; i < CelWidth; i++)
                {
                    int color = pixels[at + i];
                    pixels[at + i] = performerCel[row * CelWidth + i];
                    performerCel[row * CelWidth + i] = color;
                }
            }
        }

        private void ProjectCel(int x, int y, double scale, double shade = 0,
            int left = 0, int right = W - 1, int bottom = H - 1, double opacity = 1, bool mirror = false)
        {
            int extent = (int)(scale * HalfWidth);
            double horizontal = mirror ? -scale : scale;
            int first = Math.Max(-extent, left - x), last = Math.Min(extent, right - x);
            int end = Math.Min((int)(Below * scale), bottom - y);
            for (int v = -(int)(Above * scale); v <= end; v++)
            {
                int row = (Above + Round(v / scale)) * CelWidth + HalfWidth;
                int start = (y + v) * W + x;
                for (int u = first; u <= last; u++)
                {
                    int color = performerCel[row + Round(u / horizontal)];
                    if (color == 0) continue;
                    int alpha = (int)((uint)color >> 24);
                    if (opacity < 1)
                    {
                        alpha = alpha * (int)(256 * opacity) >> 8;
                        color = Mix(0, color, opacity);
                    }
                    if (alpha == 255)
                        pixels[start + u] = shade == 0 ? color : Mix(color, Night, shade) | unchecked((int)0xff000000);
                    else
                    {
                        // Instrument glows are premultiplied, unlike the solid inks.
                        int bg = pixels[start + u];
                        int a = alpha + (int)((uint)bg >> 24) * (255 - alpha) / 255;
                        pixels[start + u] = (a << 24) | ((color & 0xffffff) + Mix(bg, 0, alpha / 255.0));
                    }
                }
            }
        }

        private void StageLift(Performance s, Idol star, double front, int x = Center, int y = Deck,
            double scale = 1, int maxRadius = 48)
        {
            // Open the hatch first. The near edge hides everything below
            // deck level, even the neck of the bass as it crosses the lip.
            int radius = Math.Min(maxRadius, Round((s.PlayingInstrument ? 48 : 30) * scale));
            int width = Round(radius * Math.Min(Performance.Ease(front / 0.16),
                Performance.Ease((1 - front) / 0.21)));
            if (width > 2)
            {
                int height = Round(5 * scale);
                Oval(x, y - 1, width + 2, height, Ink);
                Oval(x, y - 1, width + 1, height - 1, Lilac);
                Oval(x, y - 1, width, height - 2, Night);
                Oval(x, y, width, height - 3, Ink);
                for (int side = -1; side <= 1; side += 2)
                {
                    int edge = x + side * width;
                    Box(edge - 2, y - 2, 5, 1, Ice);
                    Dot(edge, y + 1, Gold);
                    Glow(edge, y - 2, 7, Aqua, 0.45);
                }
            }
            // Start with even the tallest hat below the lip. Ease the
            // platform into its stop, then let the rider settle gently.
            double offset = Above * (1 - ApproachMark(front))
                - 2 * Performance.Ease((front - 0.67) / 0.17) * Performance.Ease((1 - front) / 0.16);
            if (offset >= Above) return;
            if (offset <= 0) FootShadow(x, -Round(offset), y, scale);
            CapturePerformer(s, star, Above * (1 - front));
            ProjectCel(x, y + Round(offset * scale), scale, bottom: y);
        }

        private const double DoorsOpen = 0.15;
        private int BackDoors(double front, int span)
        {
            // The illuminated seam in the backdrop splits at the top step
            // and closes behind her while she walks toward the footlights.
            int width = Round(span * Math.Min(Performance.Ease(front / DoorsOpen),
                Performance.Ease((0.64 - front) / 0.35)));
            if (width > 1)
            {
                int corner = Math.Min(width, 5);
                Box(Rear - width, 43, width * 2 + 1, 35, Ink);
                Box(Rear - width + corner, 38, (width - corner) * 2 + 1, 5, Ink);
                Glow(Rear, 62, Math.Min(width, 22), Lilac, 0.65);
                for (int side = -1; side <= 1; side += 2)
                {
                    int edge = Rear + side * width;
                    Box(edge - 1, 43, 3, 35, Steel);
                    Box(edge, 43, 1, 35, Ice);
                    Bar(edge, 43, edge - side * corner, 38, Ink, 1);
                    Bar(edge, 43, edge - side * corner, 38, Gold);
                    for (int k = 0; k < 3; k++) Dot(edge, 68 + k * 2, Lilac);
                    Spark(edge, 76, 1, Warm);
                }
            }
            return width;
        }

        private void RearStairs(Performance s, Idol star, double front, int width,
            int x = Center, int y = Deck, double scale = 1, int offset = 0)
        {
            if (front <= DoorsOpen && width < 2) return;
            double depth = Math.Min(1, (1 - front) / (1 - DoorsOpen));
            int cross = Rear + offset - x;
            double distance = Math.Sqrt(84 * 84 + cross * cross);
            x += Round(cross * depth);
            y += Round((Deck - 24 - y) * depth);
            scale *= 1 - 0.45 * depth;
            CapturePerformer(s, star, depth * distance);
            if (front < DoorsOpen) ProjectCel(x, y, scale, 0.25 * depth, Rear - width + 2, Rear + width - 2);
            else ProjectCel(x, y, scale, 0.25 * depth);
        }
    }
}
