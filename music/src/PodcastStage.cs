using System;

namespace Visualizer
{
    // StageBeat advances only during playback. Cut on a phrase, hold through
    // rests and pauses, and use a split screen to establish the two seats.
    internal struct PodcastCue
    {
        private static readonly int[] Turns = { 0, 11, 19, 23, 31, 39, 48 };
        public readonly bool Split, Host, Emphasis;
        public readonly double Beat, Gesture, Nod;
        public readonly int Mouth;

        public PodcastCue(Performance show)
        {
            Beat = show.StageBeat;
            double t = Beat % 48;
            int turn = 0;
            while (t >= Turns[turn + 1]) turn++;
            Host = turn % 2 == 0;
            Split = t < 5 || (t >= 28 && t < 33) || t >= 46 || show.StagePosition < .98;
            double start = Turns[turn], end = Turns[turn + 1];
            double speaking = show.Motion * Performance.Ease((t - start) / .55) * Performance.Ease((end - t) / .5);
            double phrase = (t - start) % 4;
            Emphasis = ((int)((t - start) / 4) + turn / 2) % 2 == 0;
            Gesture = speaking * Performance.Ease((phrase - .4) / .8) * Performance.Ease((3.6 - phrase) / 1.2);
            Nod = show.Motion * Math.Max(0, Math.Sin(Beat * Math.PI * .83));
            double syllable = Math.Sin(Beat * 11.6) + .55 * Math.Sin(Beat * 19.1);
            Mouth = show.Dancing && show.Sound.Active && speaking > .24 ?
                Math.Max(0, Math.Min(2, (int)Math.Round(syllable + show.Sound.Mid + .4 * show.Sound.Vocals))) : 0;
        }
    }

    internal sealed partial class Stage
    {
        private int[] podcastInk;

        private void Podcast(Performance show, Idol idol, int c)
        {
            var cue = new PodcastCue(show);
            bool duo = Band != null && Band.Count == 2;
            Idol host = duo ? Band.Members[0] : null;
            Idol guest = Band != null && Band.Count > 0 ? Band.Members[duo ? 1 : 0] : idol;
            bool live = show.Dancing && show.Sound.Active;

            // A broadcast monitor with a separate transport strip underneath.
            Box(c - 122, 1, 245, 127, Ink);
            Box(c - 126, 5, 253, 123, Ink);
            Box(c - 123, 3, 247, 98, 0x545368);
            Box(c - 124, 5, 249, 96, 0x353447);
            Box(c - 122, 5, 245, 95, 0x0b0a1b);
            // Compose every shot at the same position offscreen so the
            // sprite tile and the camera crop never overlap, even on the left.
            const int lens = W / 2;
            if (podcastInk == null) podcastInk = new int[W * H];
            var scene = pixels;
            try
            {
                pixels = podcastInk;
                if (cue.Split) PodcastSplit(show, cue, lens, host, guest);
                else PodcastCloseUp(show, cue, lens, cue.Host ? host : guest);
            }
            finally { pixels = scene; }
            for (int row = 6; row <= 98; row++)
                Array.Copy(podcastInk, row * W + lens - 121, pixels, row * W + c - 121, 243);

            // Keep the viewfinder and captions readable on either taskbar edge.
            for (int side = -1; side <= 1; side += 2)
            for (int end = 0; end < 2; end++)
            {
                int x = c + side * 116, y = end == 0 ? 11 : 94;
                Bar(x, y, x - 7 * side, y, 0xffecd2);
                Bar(x, y, x, y + (end == 0 ? 6 : -6), 0xffecd2);
            }
            Box(c - 109, 13, 25, 9, Ink);
            ChatText(c - 106, 15, cue.Split ? "SPLIT" : cue.Host ? "CAM A" : "CAM B", White, c - 84, 6, 99);
            Box(c + 79, 13, 30, 9, Ink);
            Oval(c + 84, 17, 2, 2, live ? 0xff395d : 0x696475);
            ChatText(c + 90, 15, live ? "REC" : "OFF", live ? White : Edge, c + 109, 6, 99);
            string name = cue.Host ? (duo ? host.Name : "Joe Rogan") : guest.Name;
            PodcastDesk(show, c, live, name, cue.Host);
        }

        private void PodcastSplit(Performance show, PodcastCue cue, int c, Idol host, Idol guest)
        {
            const int desk = 84;
            int a = c - 67, b = c + 67;
            Timber(c - 121, c - 2);
            PodcastSign(c - 45, 19, host != null);
            Velvet(c + 2, c + 121);
            PodcastChair(a - 7);
            PodcastChair(b + 7);
            PodcastTable(c, desk);
            PodcastSeat(show, cue, host, a, 1, desk);
            PodcastSeat(show, cue, guest, b, -1, desk);
            DeskBoom(c - 42, 1);
            DeskBoom(c + 42, -1);
            PodcastCup(a - 36, 92, true);
            PodcastCup(b + 36, 92, false);
            // Two 120-pixel feeds and a gutter confined to the picture.
            Box(c - 1, 6, 3, 93, Ink);
        }

        private void PodcastTable(int c, int top)
        {
            for (int y = top; y < 99; y++)
            {
                int timber = Mix(0xab6041, 0x492432, (y - top) / (99.0 - top));
                Box(c - 121, y, 243, 1, y == top ? 0xe79959 : timber);
                for (int x = 0; x < 238; x += 15)
                    Box(c - 121 + x, y, 3 + (x + y) % 9, 1, Mix(timber, Warm, .035 * ((y * 7 + x) % 5)));
            }
        }

        private void Timber(int left, int right)
        {
            for (int y = 6; y <= 83; y++)
            {
                int row = (y - 6) / 13, line = (y - 6) % 13;
                int baseInk = Mix(0x4d2830, 0x925234, (row * 7 % 5) * .15);
                int wood = line == 0 ? 0x211527 : line == 1 ? Mix(baseInk, Warm, .21) : baseInk;
                Box(left, y, right - left + 1, 1, wood);
                for (int x = left + (y * 11) % 19; x <= right; x += 27)
                    Box(x, y, Math.Min(right - x + 1, 5 + ((x - left) * y) % 19), 1, Mix(wood, Ink, (y % 4) * .06));
                int joint = left + 24 + (row * 47) % 120;
                Box(joint, y, 2, 1, 0x301929);
                if (line == 3 || line == 10)
                {
                    Dot(joint - 3, y, Ink);
                    Dot(joint + 4, y, 0xad7759);
                }
            }
        }

        private void Velvet(int left, int right)
        {
            for (int x = left; x <= right; x++)
            {
                int p = x - left;
                double light = .48 + .34 * Math.Sin(p * .29) + .16 * Math.Sin(p * .59 + .8);
                int red = Mix(0x260f22, 0xae2c3b, light * (.72 + .25 * Math.Sin(.08 * p)));
                for (int i = 0; i < 13; i++)
                    Box(x, 6 + 6 * i, 1, 6, Mix(red, 0x211125, .22 * Math.Abs(i - 5) / 8));
            }
        }

        private void PodcastSign(int x, int y, bool duo)
        {
            // A sloping reclaimed-wood plaque with red and amber neon tubes.
            for (int i = -42; i <= 42; i++)
            {
                int h = 15 - Math.Max(0, Math.Abs(i) - 35);
                int v = y - i / 13;
                Box(x + i, v - h, 1, 2 * h + 3, 0x251420);
                Box(x + i, v - h + 1, 1, 2 * h - 2, 0x95512c);
                Box(x + i, v - h + 2, 1, 2 * h - 4, 0x492321);
            }
            for (int i = -30; i <= 30; i += 15)
                Glow(x + i, y, 14, 0xff7a17, .22);
            Neon(x, y - 12, duo ? "ON AIR" : "THE", 1, 0xff4d4d);
            Neon(x, y - 5, duo ? "TASKBAR" : "JOE ROGAN", 2, 0xffda45);
            Neon(x + 6, y + 6, duo ? "LIVE" : "EXPERIENCE", 1, 0xff5a4f);
        }

        private void Neon(int cx, int y, string text, int scale, int color)
        {
            int width = -1;
            foreach (char ch in text) width += WideGlyph(ch) == null ? 4 : 6;
            for (int pass = 0; pass < 2; pass++)
            {
                int x = -width * scale / 2;
                foreach (char ch in text)
                {
                    int[] wide = WideGlyph(ch);
                    int w = wide == null ? 3 : 5, index = ChatChars.IndexOf(ch);
                    if (index >= 0)
                    for (int j = 0; j < 5; j++)
                    {
                        int bits = wide == null ? ChatFont[index][j] - '0' : wide[j];
                        for (int i = 0; i < w; i++)
                        {
                            if ((bits & (1 << (w - i - 1))) == 0) continue;
                            int u = x + i * scale, v = y + j * scale - u / 13;
                            if (pass == 0) Glow(cx + u, v, 3, color, .23);
                            else
                            {
                                Box(cx + u, v, scale, scale, color);
                                Dot(cx + u, v, Mix(color, White, .44));
                            }
                        }
                    }
                    x += (w + 1) * scale;
                }
            }
        }

        private void PodcastChair(int x)
        {
            const int w = 18, y = 58;
            Oval(x, y, w, 8, Ink);
            Box(x - w, y, 2 * w + 1, 85 - y, Ink);
            Oval(x, y + 1, w - 2, 7, 0x544050);
            Box(x - w + 2, y + 1, 2 * w - 3, 83 - y, 0x382939);
            Box(x - w + 4, y + 1, 2, 83 - y, 0x6f4a4b);
        }

        private void PodcastCup(int x, int y, bool steel)
        {
            Oval(x, y, 10, 2, 0x442035);
            int c = steel ? 0x868b9d : 0x166978;
            if (!steel)
            {
                Oval(x + 7, y - 7, 5, 5, Ink);
                Oval(x + 7, y - 7, 3, 3, 0x633433);
            }
            Box(x - 7, y - 14, 15, 15, Ink);
            Box(x - 6, y - 13, 13, 13, c);
            Box(x - 4, y - 13, 3, 12, Mix(c, White, .55));
            Box(x + 3, y - 13, 2, 13, Mix(c, Ink, .53));
            Oval(x, y - 14, 7, 2, steel ? White : Ice);
            Oval(x, y - 14, 5, 1, 0x2e141c);
        }

        // One mirrored sprite for all three shots. The foam, metal collar and
        // barrel stay on the same coarse grid even when the camera cuts in.
        private static readonly string[] StudioMic =
        {
            ".####...",
            "#hssm#..",
            "#smdd#..",
            "#mdddd#.",
            ".#dddd#.",
            ".#ddhh#.",
            "..#hsmm#",
            "..#smdm#",
            "...#smm#",
            "...#mmd#",
            "....###."
        };

        private void PodcastMic(int x, int top, int side, int scale)
        {
            for (int row = 0; row < StudioMic.Length; row++)
            for (int col = 0; col < StudioMic[row].Length; col++)
            {
                int color;
                switch (StudioMic[row][col])
                {
                    case '#': color = Ink; break;
                    case 'd': color = 0x242135; break;
                    case 'm': color = 0x39364b; break;
                    case 's': color = 0x696479; break;
                    case 'h': color = 0xb7afbe; break;
                    default: continue;
                }
                int u = side > 0 ? col - 3 : 2 - col;
                Box(x + u * scale, top + row * scale, scale, scale, color);
            }
        }

        private void BoomRail(int x, int y, int endX, int endY, int metal, int highlight)
        {
            // Step the whole rail in two-pixel blocks, including its bevel.
            int steps = Math.Max(1, Math.Abs(endX - x) / 2);
            for (int i = 0; i <= steps; i++)
            {
                int u = x + Math.Sign(endX - x) * i * 2;
                int v = y + 2 * Round((endY - y) * i / (2.0 * steps));
                Box(u - 1, v - 4, 2, 8, Ink);
                Box(u - 1, v - 2, 2, 2, highlight);
                Box(u - 1, v, 2, 2, metal);
            }
        }

        private void BoomJoint(int x, int y)
        {
            Box(x - 5, y - 3, 10, 6, Ink);
            Box(x - 3, y - 5, 6, 10, Ink);
            Box(x - 3, y - 3, 6, 6, 0x504c63);
            Box(x - 1, y - 1, 2, 2, 0xc2afaa);
        }

        private void DeskBoom(int x, int side)
        {
            int pivot = x + 26 * side;
            Box(pivot - 3, 76, 6, 12, Ink);
            Box(pivot - 1, 76, 2, 10, 0x625763);
            Box(pivot - 8, 86, 16, 4, Ink);
            Box(pivot - 6, 86, 12, 2, 0x696479);
            BoomRail(pivot, 76, x + 8 * side, 72, 0x413d52, 0x797486);
            BoomJoint(pivot, 76);
            PodcastMic(x, 60, side, 2);
        }

        private string podcastName;
        private bool[,] podcastLabel;

        private void PodcastDesk(Performance show, int c, bool live, string name, bool host)
        {
            int side = alignment == 0 ? 1 : -1;
            int x = c + side * 42;
            Box(c - 122, 101, 245, 2, 0x877888);
            Box(x - 78, 104, 157, 22, 0x35344b);
            Box(x - 76, 105, 153, 19, 0x1b1a30);
            // Dual channel meters, followed by the active speaker's name.
            int meter = x - 70;
            for (int j = 0; j < 2; j++)
            {
                double signal = j == 0 ? show.Sound.Mid : show.Sound.High;
                int lit = live ? Round(Math.Min(1, .18 + .65 * signal + .28 * show.ScenePulse) * 14) : 0;
                for (int i = 0; i < 14; i++)
                    Box(meter + i * 3, 109 + j * 6, 2, 4, i >= lit ? 0x3c3851 : i < 9 ? 0x49e4ae : i < 12 ? Gold : Rose);
            }
            if (name != podcastName || podcastLabel == null)
            {
                podcastName = name;
                podcastLabel = Lettering(name ?? "", 94, 12);
            }
            Box(x - 23, 109, 2, 11, host ? Gold : Aqua);
            int w = podcastLabel.GetLength(0), h = podcastLabel.GetLength(1);
            for (int row = 0; row < h; row++)
            for (int i = 0; i < w; i++)
                if (podcastLabel[i, row]) Dot(x - 17 + i, 115 - h / 2 + row, live ? White : Edge);
        }
    }
}
