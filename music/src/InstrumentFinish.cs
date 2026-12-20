namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Set for each sprite before drawing, including the mirrored exit.
        // A shared stage can have five different sets of instrument colors.
        private Idol instrumentOwner;

        private struct InstrumentPaint
        {
            public readonly bool Neon, Gilded, Tinted;
            public readonly int Body, Finish;

            public InstrumentPaint(Idol owner, int original)
            {
                Finish = owner.InstrumentFinish;
                Neon = Finish == 1;
                Gilded = Finish == 2;
                Tinted = owner.InstrumentColor >= 0;
                Body = Tinted ? Idol.Fabrics[owner.InstrumentColor] :
                    Finish == 3 ? 0xe83f74 : Finish == 4 ? 0x383390 : Finish == 5 ? 0x078590 : original;
            }

            public int Trim(int original)
            {
                return Neon ? Aqua : Gilded ? Gold : Finish == 3 ? 0xffc6d9 :
                    Finish == 4 ? 0xc6e5ff : Finish == 5 ? 0xc1ff44 : original;
            }

            public int Inlay(int original)
            {
                return Neon ? 0xff6bdf : Gilded ? 0xc0772c : Finish == 3 ? 0xfe8f9e :
                    Finish == 4 ? 0x6965de : Finish == 5 ? 0x053139 : original;
            }
        }

        // Small appliqués stay visible on a full lineup without replacing
        // the player's chosen body color. Dimensions are five pixels square.
        private void FinishDetail(int x, int y, InstrumentPaint paint)
        {
            int c = paint.Trim(White);
            if (paint.Finish == 3)
            {
                Oval(x, y, 2, 2, paint.Inlay(Rose));
                Box(x, y - 2, 1, 2, White);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(x + side - 1 + (side > 0 ? 1 : 0), y - 1, 2, 1, c);
                    Box(x + side, y + 1, 1, 2, c);
                }
                Dot(x, y, Gold);
            }
            else if (paint.Finish == 4)
            {
                Oval(x, y, 2, 2, paint.Inlay(Lilac));
                Spark(x, y, 1, c);
                Box(x - 2, y, 5, 1, c);
                Dot(x, y, White);
                Dot(x + 2, y - 2, White);
            }
            else if (paint.Finish == 5)
            {
                for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                    Dot(x + i, y + j, ((i + 2) / 2 + (j + 2) / 2) % 2 == 0 ? c : paint.Inlay(Ink));
            }
        }

        private void HandheldMic(int x, int y, int endX, int endY)
        {
            var paint = new InstrumentPaint(instrumentOwner, Steel);
            Bar(x, y, endX, endY, Ink, 1);
            Bar(x, y, endX, endY, paint.Tinted ? paint.Body : paint.Trim(Edge));
            int model = instrumentOwner.Model(PerformanceMode.Vocals);
            if (model != 0)
            {
                MicGrille(x, y, model, paint);
                return;
            }
            if (paint.Finish != 0)
            {
                // A bright mic ring and a dark break around the grille.
                Oval(x, y, 3, 3, Ink);
                Oval(x, y, 2, 2, paint.Trim(Steel));
                Box(x - 1, y - 1, 3, 3, paint.Body);
                Box(x - 1, y + 1, 3, 1, paint.Inlay(Edge));
                Dot(endX, endY, paint.Trim(Ice));
                if (paint.Finish >= 3)
                {
                    FinishDetail(x, y, paint);
                    Box(x - 1, y + 1, 3, 1, paint.Body);
                }
            }
            else
            {
                Oval(x, y, 2, 2, Ink);
                Oval(x, y, 1, 1, paint.Body);
            }
            Box(x - 1, y - 1, 2, 1, Ice);
        }

        private static readonly string[][] MicCaps = {
            new[] { ".###.###.", "#wwr#rrr#", "#wraaaab#", "#raaaaab#", ".#aaabb#.", "..#abb#..", "...#r#...", "....#...." },
            new[] { "#.....###.....#", "##...#wrb#...##", "#w###raaab###w#", ".#wwwraaarwww#.", "..#wrraaarrw#..", "...#wi#rr#iw#..", "....##.##.##..." },
            new[] { ".#####.", "#wwraa#", "#a###a#", "#wrara#", "#a###a#", "#rrarb#", "#a###b#", "#baabb#", ".#####." },
            new[] { ".....#.....", "....#r#....", "....#w#....", "####rar####", ".#wraaaab#.", "..#aaabb#..", "..#babbb#..", "..#br#rb#..", ".###...###." }
        };

        private void MicGrille(int x, int y, int model, InstrumentPaint paint)
        {
            int body = paint.Tinted || paint.Finish >= 3 ? paint.Body :
                model == 1 ? Rose : model == 2 ? Aqua : model == 3 ? Edge : Gold;
            int rim = paint.Trim(Mix(body, White, 0.55)), shade = paint.Inlay(Mix(body, Ink, 0.45));
            string[] cap = MicCaps[model - 1];
            int left = x - cap[0].Length / 2;
            for (int row = 0; row < cap.Length; row++)
            for (int i = 0; i < cap[row].Length; i++)
            {
                char mark = cap[row][i];
                if (mark == '.') continue;
                Dot(left + i, y + row - cap.Length / 2,
                    mark == '#' ? Ink : mark == 'w' ? White : mark == 'r' ? rim : mark == 'a' ? body : shade);
            }
        }

        private void HeadsetMic(int ear, int mic, int y, int direction, bool headphones)
        {
            var paint = new InstrumentPaint(instrumentOwner, Steel);
            if (!headphones)
            {
                Oval(ear, y + 1, 2, 3, Ink);
                Box(ear - 1, y, 2, 3, paint.Body);
                Box(ear, y, 1, 2, paint.Inlay(Aqua));
            }
            int bend = ear + 2 * direction;
            Bar(ear, y + 2, bend, y + 6, Ink);
            Bar(bend, y + 6, mic, y + 6, Ink);
            Bar(bend, y + 7, mic, y + 7, paint.Tinted ? paint.Body : paint.Trim(Ice));
            Oval(mic, y + 5, 1, 1, Ink);
            Dot(mic, y + 4, paint.Inlay(Ice));
            Dot(mic - direction, y + 5, paint.Trim(Aqua));
        }
    }
}
