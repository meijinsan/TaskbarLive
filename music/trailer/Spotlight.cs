using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Keep only the actual singer for the four-look costume montage.
        internal Bitmap IsolatedSinger(Performance lead, Idol look)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Performer(lead, look, 0);
            return Finish();
        }
    }

    internal sealed partial class LiveTrailer
    {
        void Venue(Graphics g, int id, int fans, double scale, double mid, double floor, bool centered)
        {
            stage.Fans = fans;
            stage.Venue = id;
            var scene = stage.Draw(show, group.Idols[0], centered ? center : right);
            int sx = centered ? 320 : 512;
            Image(g, scene, R(mid - scale * sx), R(floor - 128 * scale), R(640 * scale), R(128 * scale));
        }

        void Headline(Graphics g, bool closing)
        {
            double enter = Pop(tick / 1.22);
            double z = closing ? 3 + 1.7 * (1 - Pop(tick / 2.4)) : 3;
            if (minute && !closing) z += 2.45 * (1 - Ease(tick / 2.35));
            Venue(g, closing ? 10 : 8, 75, z, W / 2, H - bar.Height, true);
            g.DrawImageUnscaled(bar, 0, H - bar.Height);
            int y = 159 - R(52 * (1 - enter));
            int w = R(logo.Width * (2.30 + 0.70 * enter + 0.034 * hit));
            int h = R(w * 66.0 / 448);
            int left = (W - w) / 2;
            Image(g, logo, left, y + 96 - h / 2, w, h);
            Star(g, left + 20, y + 40, R(35 + 18 * hit), Gold);
            Star(g, W - left - 22, y + 101, R(31 + 20 * hit), Mint);
            Star(g, W - left - 88, y + 19, 19, Pink);
            Star(g, left + 142, y + 155, 22, Mint);
            double subtitle = minute && !closing ? 1.39 : .33;
            int offset = R(46 * (1 - Pop((tick - subtitle) / 1.2)));
            if (tick > subtitle - .01)
            {
                Type(g, closing ? "A music visualizer for Windows" : "A tiny concert on your taskbar",
                    960, 395 + offset, 68, Paper, true, true);
                for (int j = 0; j < 2; j++)
                for (int i = 0; i < 10; i++)
                {
                    int height = 6 + R((20 + 36 * hit) * (0.5 + 0.5 * Math.Sin(i * 2.8 + b * 5)));
                    int x = 960 + (j == 0 ? 1 : -1) * (548 + 16 * i);
                    Box(g, i < 4 ? Gold : i < 7 ? Pink : Mint, x - 5, 425 + offset - height / 2, 10, height);
                }
            }
            if (closing) Confetti(g, 0.65 * (1 - Ease((tick - 3) / 4.5)), true);
        }

        void Debut(Graphics g)
        {
            // A tighter look at the starter venue. Keep the open street and
            // silhouettes visible while the camera follows the vocalist.
            int dx = R(28 * (1 - Pop(tick / 1.6)) - 12 * tick);
            Image(g, sky.Draw(t, 0), 0, -105, 2260, 1271);
            using (var dark = new LinearGradientBrush(new Rectangle(0, 0, W, H),
                C(Ink, 176), C(Ink, 6), 5f)) g.FillRectangle(dark, 0, 0, W, H);
            double zoom = 4.44 + 0.46 * Ease(tick / 8);
            Venue(g, 4, 5, zoom, 1347 + dx * 0.22, H, false);
            int start = 111 - R(310 * (1 - Pop(tick / 1.25)));
            Type(g, "One idol.", start + 28, 260, 149, Paper, false);
            if (tick > 0.95)
                Type(g, "One mic.", start, 410 + R(58 * (1 - Pop((tick - 0.95) / 0.65))), 149, Mint, false);
            if (tick > 1.95)
            {
                int y = 613 + R(57 * (1 - Pop((tick - 1.95) / 0.7)));
                Type(g, "She dances to your music.", 126, y, 54, Paper, false, true);
                Box(g, Pink, 128, y + 94, R(282 * Pop((tick - 2) / 1.35)), 9);
            }
        }

        static readonly Idol[] Looks = {
            new Idol(),
            new Idol { Style=2, Hair=0, Eye=7, Outfit=1, Accessory=1, Fabric=1, Shoes=1,
                Hat=2, HatColor=5, BottomColor=7 },
            new Idol { Style=3, Hair=4, Outfit=2, Fabric=2, Hat=3, Shoes=2, Eye=5, Accessory=4,
                HatColor=2, BottomColor=5, AccessoryColor=6 },
            new Idol { Style=1, Hair=6, Fabric=3, Outfit=0, Top=1, Shoes=1, Accessory=5, Hat=1,
                Eye=2, HatColor=3, BottomColor=0, ShoeColor=7 }
        };
        static readonly int[] Colors = { 0xff5a97, 0x33f4ff, 0xbe99ff, 0xffc05b };
        static readonly int[] FirstSet = { 0, 10, 7, 14 }, SecondSet = { 18, 21, 23, 19 };

        void Wardrobe(Graphics g)
        {
            Box(g, Ink, 0, 0, W, H, 172);
            const int lane = 432;
            for (int i = 0; i < 4; i++)
            {
                int x = 312 + i * lane;
                int color = Colors[i];
                double intro = Pop((tick - i * 0.46) / 1.15);
                if (intro <= 0) continue;
                int y = 870 + R(810 * (1 - intro));
                double accent = Math.Exp(-2.8 * ((tick - i + 8) % 4));
                var state = g.Save();
                Point[] box = { new Point(x-156,y-592), new Point(x+247,y-592),
                    new Point(x+162,y+140), new Point(x-241,y+140) };
                using (var brush = new LinearGradientBrush(new Rectangle(x-250,y-594,520,742),
                    C(color, 24), C(color, 120 + R(54 * accent)), 90f))
                {
                    g.FillPolygon(brush, box);
                    using (var pen = new Pen(C(color, 165), 3)) g.DrawPolygon(pen, box);
                }
                for (int j = 0; j < 9; j++)
                {
                    int px = x + (j * 139 + i * 45) % 297 - 150;
                    int py = y - 47 - R((j * 63 + 57 * tick) % 494);
                    Star(g, px, py, R(13 + 10 * Math.Sin(j * 27 + tick * 2)), color);
                }
                using (var baseColor = new SolidBrush(C(Ink, 185)))
                using (var line = new Pen(C(color), 5))
                {
                    g.FillEllipse(baseColor, x - 165, y - 39, 330, 78);
                    g.DrawEllipse(line, x - 165, y - 39, 330, 78);
                }
                g.Restore(state);
                double change = tick - 4 - .5 * i;
                var look = emily ? Lookbook.Looks[change < 0 ? outfitsIn[i] : outfitsOut[i]] :
                    minute ? Lookbook.Looks[change < 0 ? FirstSet[i] : SecondSet[i]] : Looks[i];
                var singer = stage.IsolatedSinger(show, look);
                g.DrawImage(singer, new Rectangle(x - 8 * 42, y - 8 * 75, 8 * 84, 8 * 80),
                    Stage.Center - 42, Stage.Deck - 75, 84, 80, GraphicsUnit.Pixel);
                if (minute && Math.Abs(change) < .44)
                {
                    double flash = 1 - Ease(Math.Abs(change) / .44);
                    using (var veil = new SolidBrush(C(Paper, R(176 * flash))))
                        g.FillPolygon(veil, box);
                    Star(g, x + 120, y - 424 - R(134 * change), R(81 * flash), color);
                    Star(g, x - 133, y - 163 + R(99 * change), R(60 * flash), Paper);
                }
                int n = 0;
                foreach (int tint in new[] { Idol.HairColors[look.Hair], Idol.Fabrics[look.Fabric],
                    minute ? Idol.Fabrics[look.AccessoryColor] : Idol.Fabrics[look.BottomColor < 0 ? 7 : look.BottomColor] })
                {
                    int pos = x - 106 + n++ * 48;
                    Box(g, Ink, pos-3, y+72, 43, 43);
                    Box(g, Paper, pos, y+75, 37, 37);
                    Box(g, tint, pos+3, y+78, 31, 31);
                }
            }
            Type(g, emily ? "Dress for the gig" : "Make her yours.", 960, 58, 128, Paper);
            Type(g, emily ? "Mix 36 looks. Pick your colors." : minute ? "Mix pieces from 24 looks. Pick your colors." :
                "Mix hairstyles, outfits and colors.", 960, 191, 53, Mint, true, true);
        }

        void Lineup(Graphics g)
        {
            Box(g, Ink, 0, 0, W, H, 112);
            int y = 191 + R(270 * (1 - Pop(tick / 0.9)));
            const int w = 1408, h = 836, x = (W - w) / 2;
            Box(g, Ink, x - 12, y - 12, w + 24, h + 39);
            Box(g, Mint, x - 5, y - 5, w + 10, h + 10);
            Box(g, Pink, x + w - 285, y + h + 6, 248, 8);
            var client = editor.Draw(tick);
            var state = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            Image(g, client, x, y, w, h);
            g.Restore(state);
            Type(g, "Build a band of up to five", 960, 53, 111, Paper);
        }

        void Career(Graphics g)
        {
            int index = Math.Min(3, (int)(tick / 2));
            int rank = new[] { 1, 2, 4, 5 }[index];
            double current = tick % 2;
            Box(g, Ink, 0, 0, W, H, 125);
            Type(g, "Earn fans as you listen", 960, 72, 113, Paper);
            Type(g, "Unlock bigger stages", 960, 193, 71, Mint);
            double z = 5.7 + Ease(current / 2) * .31;
            Venue(g, rank + 4, Progress.Attendance[rank], z, 960, H, true);
            int x = 180, y = 497 - R(36 * Pop(current / 0.42));
            int hue = Colors[index];
            // At 125k the quintet can afford both Leadership 4 (76k)
            // and Performance 4 (45.5k) for the festival and drum kit.
            string count = (rank == 4 ? 125000 : Progress.Thresholds[rank]).ToString("N0", CultureInfo.InvariantCulture);
            Type(g, "RANK " + Progress.Ranks[rank], x, y, 54, hue);
            Type(g, count, x, y+77, 64, Paper);
            Type(g, "FANS", x, y+145, 34, hue, true, true);
            Star(g, W - 145, 598, R(28 + 31 * hit), hue);
            Star(g, W - 198, 464, R(18 + 27 * hit), Paper);
        }

        void Requests(Graphics g)
        {
            Box(g, Ink, 0, 0, W, H, 120);
            Type(g, "Your fans take requests", 960, 86, 109, Paper);
            Type(g, "Hover over the crowd and click Next.", 960, 222, 58, Mint, true, true);
            double zoom = Ease((tick - 0.62) / 2.31);
            double z = 3 + 4.0 * zoom;
            // Track the original sign positions throughout the push in.
            int left = R((960 - RequestState.Anchor(60) * 7) * zoom);
            Venue(g, 9, 60, z, left + z * 512, H, false);
            int x = left + R(cursor.X * z), y = H + R((cursor.Y - 128) * z);
            if (tick > 7.35)
            {
                double burst = Pop((tick - 7.35) / 0.72);
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4;
                    int radius = R(56 + 114 * burst);
                    Star(g, x + R(radius * Math.Cos(angle)), y + R(radius * Math.Sin(angle)),
                        R(29 * (1 - burst)), i % 2 == 0 ? Gold : Paper);
                }
            }
            Pointer(g, x, y, 5);
        }

        static void Pointer(Graphics g, int x, int y, int s)
        {
            string[] rows = { "#", "##", "#w#", "#ww#", "#www#", "#wwww#", "#wwwww#", "#wwwwww#",
                "#wwwwwww#", "#wwwwwwww#", "#wwwwwwwww#", "#wwwwwwwwww#", "#wwwww#######", "#www#w#",
                "#ww##ww#", "#w# #ww#", "##   #ww#", "     #ww#", "      ###" };
            for (int i = 0; i < rows.Length; i++)
            for (int j = 0; j < rows[i].Length; j++)
                if (rows[i][j] != ' ') Box(g, rows[i][j] == '#' ? Ink : Paper, x+j*s, y+i*s, s, s);
        }

        void Finale(Graphics g)
        {
            Box(g, Ink, 0, 0, W, H, 185);
            double z, mid;
            // Cut between trios. Keep the next musician out of the crop.
            if (tick < 2) { z = 10.3 + .45 * tick; mid = 1628; }
            else if (tick < 4) { z = 11.2 - .40 * (tick - 2); mid = 292; }
            else { z = 7.87 - 2.07 * Ease((tick - 4) / 4); mid = 960; }
            Venue(g, 10, 75, z, mid, H, true);
            Confetti(g, Ease((tick - 3) / 2), false);
        }

        void Confetti(Graphics g, double power, bool low)
        {
            if (power <= 0) return;
            for (int i = 0; i < 145; i++)
            {
                double speed = 70 + i * 67 % 87;
                int y = R((i * 79 + b * speed) % (H + 30)) - 22;
                int x = R((i * 2971 % W) + 32 * Math.Sin(i * 11 + b * 2));
                if (low && y < 485 || Math.Abs(x - 960) < 540 && y > 491 && y < 915) continue;
                int c = i % 5 == 0 ? Paper : Colors[i % 4];
                Box(g, c, x, y, 3 + R(12 * Math.Abs(Math.Sin(i + 4 * b))), 7 + i % 8, R(226 * power));
            }
        }

        void Cut(Graphics g, double beat, int index)
        {
            if (beat > 0.7) return;
            int x = R((W + 680) * Ease(beat / 0.7)) - 430;
            var state = g.Save();
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(new[] { new Point(x + 306, 0), new Point(W + 600, 0),
                    new Point(W + 600, H), new Point(x, H) });
                g.SetClip(path);
                g.DrawImageUnscaled(outgoing, 0, 0);
            }
            g.Restore(state);
            foreach (int c in new[] { Ink, Colors[index-1], Paper })
            {
                Poly(g, c, new Point(x + 306, 0), new Point(x + 420, 0),
                    new Point(x + 114, H), new Point(x, H));
                x -= 117;
            }
        }
    }
}
