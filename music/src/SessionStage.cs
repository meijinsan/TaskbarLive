using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // View from the engineer's chair. The live room, its booth glass,
        // the side monitor, speaker and desk occupy separate depth planes.
        private void StudioSession(Performance show, Idol idol)
        {
            const int c = Center + 5;
            const int booth = 0x202339, slate = 0x475272;
            double live = show.StagePosition * show.Motion;
            Box(c - 119, 6, 239, 102, Ink);
            Box(c - 113, 2, 227, 104, Ink);
            Box(c - 116, 7, 233, 94, slate);
            Box(c - 112, 4, 225, 97, booth);
            Box(c - 94, 6, 189, 90, Ink);
            Box(c - 91, 8, 183, 89, 0x434f69);
            Box(c - 89, 10, 179, 85, 0x7286a1);
            Box(c - 87, 12, 175, 83, Ink);
            for (int y = 14; y <= 94; y++)
            {
                int r = 85 - Math.Max(0, 18 - y);
                int wall = y > 78 ? Mix(0xf2f7ff, 0xcbd9ee, (y - 78) / 16.0) :
                    Mix(0xcbddeb, 0xffffff, (y - 14) / 27.0);
                Box(c - r, y, 2 * r + 1, 1, wall);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int edge = c + side * 74;
                Box(edge - 8, 24, 17, 48, 0xd4e2f3);
                Box(edge - 7, 25, 15, 46, 0xe4edf9);
                for (int y = 27; y < 71; y += 4) Box(edge - 5, y, 11, 1, 0xd6e2ee);
                Box(c + side * 44 - 22, 15, 45, 5, 0xb5c6d9);
                Box(c + side * 44 - 20, 16, 41, 3, White);
                Box(c + side * 44 - 18, 19, 37, 1, 0xe6f7ff);
            }

            SessionActor(show, Band != null && Band.Count > 0 ? Band.Members[0] : idol, SessionPart.Studio);
            BoothMic(show.StagePosition);

            // Reflections lie over the three-dimensional room and its
            // contents. Leave a clear sightline to the mic and singer.
            for (int y = 14; y <= 94; y++)
            {
                int r = 85 - Math.Max(0, 18 - y);
                int streak = 49 - (y - 14) * 5 / 12;
                for (int i = -r; i <= r; i++)
                {
                    int d = i - streak;
                    if (d < -45) d += 90;
                    double a = (d >= 5 && d <= 14) || (d >= 18 && d <= 19) ? .6 :
                        d >= 22 && d <= 32 ? .23 : .09;
                    Light(c + i, y, a > .1 ? 0xffffff : 0x82b6dc, a);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int x = c + side * 103;
                // Acoustic fins and two staggered rebates around the glass.
                Box(x - 9, 9, 19, 86, 0x12152a);
                for (int i = -2; i <= 2; i++)
                {
                    Box(x + i * 4 - 1, 10, 2, 80, 0x383c56);
                    Box(x + i * 4, 10, 1, 80, 0x66536a);
                }
                Bar(c + 91 * side, 8, c + 86 * side, 13, 0xb6c9df);
                Box(c + 90 * side, 10, 1, 68, 0x8691a3);
                Box(c + 86 * side, 17, 1, 70, 0x98bdd2);
                if (side > 0) BoothMonitor(c + 91, live, show.ScenePulse);
            }
            // A small tally light in the top rail stays legible when mirrored.
            Box(c - 15, 2, 31, 9, Ink);
            Box(c - 13, 3, 27, 7, 0x433249);
            Box(c - 11, 4, 23, 5, Mix(0x642335, 0xff315c, live));
            Box(c - 9, 5, 19, 1, Mix(0xa44550, 0xffdeae, live));
            MixingDesk(show, live);
        }

        private void BoothMic(double front)
        {
            // Condenser in a spider shock mount with a separate pop shield.
            const int x = Center - 20;
            Box(x - 1, 37, 3, 54, Ink);
            Box(x, 39, 1, 51, Edge);
            Box(x - 2, 64, 5, 3, Rim);
            Bar(x - 8, 39, x + 8, 31, Ink, 1);
            Bar(x + 8, 31, x + 8, 37, Ink);
            Bar(x, 85, x - 11, 92, Ink);
            Bar(x, 85, x + 10, 92, Ink);
            Box(x - 1, 91, 3, 4, Ink);
            Box(x + 4, 36, 9, 15, Ink);
            Box(x + 5, 37, 7, 6, 0xb7cbd3);
            Box(x + 6, 38, 2, 4, White);
            Box(x + 5, 44, 7, 6, 0x6c778f);
            for (int j = 45; j < 50; j += 2) Box(x + 6, j, 5, 1, 0xabbccb);
            Bar(x + 1, 39, x + 13, 44, Steel);
            Bar(x + 4, 44, x + 15, 39, Steel);
            Bar(x, 62, x + 14, 58, Rim);
            Bar(x + 14, 58, x + 14, 50, Rim);
            Oval(x + 15, 48, 2, 7, Ink);
            Box(x + 15, 43, 1, 11, 0x71869d);
            Box(x + 17, 46, 1, 6, 0x9db3c4);
            // A short upturned hanger catches the middle of the band.
            Box(x, HookY - 10, HookX - x + 2, 3, Ink);
            Box(x + 1, HookY - 9, HookX - x, 1, Edge);
            if (front <= BoothCue.Hooked) StudioCans(HookX, HookY);
            Box(HookX - 1, HookY - 12, 3, 4, Rim);
            Box(HookX, HookY - 12, 1, 3, Ice);
        }

        private void StudioCans(int x, int y)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + side * 10;
                Bar(u, y + 1, u, y - 6, Ink, 1);
                Bar(u, y - 6, x + side * 5, y - 11, Ink, 1);
                Bar(u, y - 5, x + side * 5, y - 10, Edge);
                Oval(u, y + 1, 4, 5, Ink);
                Oval(u, y + 1, 3, 4, 0x4d566e);
                Oval(u, y + 1, 2, 3, Night);
                Box(u - 1, y, 2, 2, Ice);
            }
            Box(x - 6, y - 12, 13, 3, Ink);
            Box(x - 4, y - 12, 9, 1, Edge);
        }

        private void BoothMonitor(int x, double live, double pulse)
        {
            // The cabinet toes in towards the mixing position.
            for (int j = 0; j < 10; j++)
            {
                int y = 40 + j / 2;
                Box(x + 14 + j, y, 2, 103 - y, j == 9 ? Ink : 0x292c43);
            }
            Box(x - 15, 39, 31, 64, Ink);
            Box(x - 14, 40, 29, 59, 0x61647e);
            Box(x - 13, 42, 27, 55, 0x272943);
            Oval(x, 53, 7, 7, Ink);
            Oval(x, 53, 5, 5, 0x555b72);
            Oval(x, 53, 3, 3, Night);
            Box(x - 1, 52, 2, 2, Ice);
            Oval(x, 75, 12, 12, Ink);
            Oval(x, 75, 10, 10, 0x706685);
            Oval(x, 75, 9, 9, 0x30324d);
            Oval(x, 75, 7 + Round(pulse), 7 + Round(pulse), 0x494e71);
            Oval(x, 75, 4, 4, Ink);
            Oval(x, 74, 3, 2, 0x383a50);
            Box(x - 9, 90, 18, 3, Ink);
            Box(x - 1, 44, 3, 1, Mix(Steel, Aqua, live));
        }

        private void MixingDesk(Performance show, double live)
        {
            const int c = Center + 5;
            for (int j = 0; j < 33; j++)
            {
                int r = 111 + j / 2;
                Box(c - r - 2, 95 + j, 2 * r + 5, 1, Ink);
                Box(c - r, 95 + j, 2 * r + 1, 1, 0x745469);
                Box(c - r + 5, 95 + j, 2 * r - 9, 1, j == 0 ? Edge : 0x41475e);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                double signal = side < 0 ? show.Sound.Bass : show.Sound.High;
                double level = live * Math.Min(1, .12 + show.Sound.Mid * .54 + signal * .68 + show.ScenePulse * .25);
                // Twin amber VU meters. The needles fall back on rests.
                int u = c + 15 * side;
                Box(u - 15, 96, 31, 17, Ink);
                Box(u - 13, 98, 27, 12, Mix(0xaa7856, 0xffdb89, .38 + .62 * live));
                for (int i = -4; i <= 4; i++)
                    Box(u + i * 3, 99 + Math.Abs(i) / 2, 1, 2, i > 2 ? 0xe13c44 : Rim);
                Bar(u, 109, u - 11 + Round(level * 22), 102, Ink);
                Oval(u, 109, 2, 1, Rim);
                Box(u - 14, 114, 29, 14, Ink);
                for (int k = 0; k < 8; k++)
                {
                    int hue = k < 5 ? Aqua : k < 7 ? Gold : Rose;
                    Box(u - 11 + 3 * k, 116, 2, 3, k >= level * 8 ? Steel : hue);
                    Box(u - 11 + 3 * k, 121, 2, 4, k % 3 == 0 ? Edge : Rim);
                }
                // A slight fan-out follows the two sides of the console.
                for (int i = 0; i < 10; i++)
                {
                    int x = c + side * (34 + 8 * i), dx = side * (1 + i / 3);
                    int color = i % 3 == 0 ? Rose : i % 3 == 1 ? Aqua : Gold;
                    Box(x - 2, 98, 5, 4, Ink);
                    Box(x - 1, 99, 3, 2, Mix(color, White, .27));
                    if (side > 0) continue; // The transport occupies this bank.
                    Box(x - 2, 104, 5, 2, level * 10 > i ? color : Rim);
                    Bar(x, 108, x + dx, 125, Ink, 1);
                    int t = (i * 7 + side + 12) % 13;
                    int cap = x + Round(dx * t / 16.0);
                    Box(cap - 3, 108 + t, 7, 6, Ink);
                    Box(cap - 2, 109 + t, 5, 4, 0xc2cede);
                    Box(cap - 2, 110 + t, 5, 1, White);
                }
            }
        }

        // The desk reflects with the room, but its labels and controls always
        // read left to right. Use the exact pad rectangles from hit testing.
        private void MixerKeys(Performance show)
        {
            int center = RequestState.MixerAnchor(alignment);
            bool connected = Requests != null && Requests.Mixer && Requests.Center == center && Requests.Interactive;
            bool playing = connected ? Requests.Player.Playing : show.Dancing;
            Box(center - 39, 103, 79, 25, Ink);
            for (int i = 0; i < 3; i++)
            {
                var pad = RequestState.MixerPad(center, i);
                bool enabled = connected && Requests.Player.Can((Transport)i);
                bool down = enabled && Requests.Pressed == i;
                double hot = enabled ? Requests.Highlight(i) : 0;
                int lamp = i == 1 ? (playing ? 0xff718a : 0x68ffba) : 0x6be5ff;
                int face = !enabled ? 0x343856 : down ? Gold : Mix(i == 1 ? lamp : 0x596889, White, hot * .8);
                int glyph = !enabled ? 0x929cb7 : i == 1 || down ? Ink : Mix(Ice, Ink, hot);
                int y = pad.Y + (down ? 2 : 0);
                Box(pad.X, y, pad.Width, pad.Bottom - y, Mix(face, Ink, .55));
                Box(pad.X, y + 1, pad.Width, 17, face);
                Box(pad.X + 1, y, pad.Width - 2, 1, Mix(face, White, .43));
                Box(pad.X + 1, y + 18, pad.Width - 2, 1, Mix(face, Ink, .28));
                RequestIcon(pad.X + 11, y + 9, i, playing, glyph);
                if (enabled && !down) Box(pad.X + 7, pad.Bottom - 2, 9, 1, lamp);
            }
        }
    }
}
