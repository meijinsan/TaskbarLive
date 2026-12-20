using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The pivot is column 11 on the middle row. All eight bodies shear
        // around it with the same strings, bridge, pick and fretting hand.
        private static readonly string[][] ElectricBodies = {
            // Candy Pop. A heart with a pearl pickguard.
            new[] {
                ".....#####.....######",
                "...##hhhhg##..#ghhhhh##",
                "..#hhwwwaahh##haaaaahhh#",
                ".#hhwwaaaaaahhaaaaaaaahh#",
                ".#hwaaawwwaaaaaaaaaaaaaa#",
                ".#aaaaawwwwwwgaaaaaaaaab#",
                ".#baaaa#w#wwwgaaaaaaaaab#",
                "..#baaa#w#wwwgaaaaaaaab#",
                "...#baa#w#wwwgaaaaaaab#",
                "....#baawwwwgaaaaaaab#",
                ".....#baaaaagaaaaabb#",
                "......##baaaaaaabb##",
                "........##baaabb##",
                "..........#bab##",
                "...........#b#",
                "............#"
            },
            // Shooting Comet. A five-pointed star and two contrails.
            new[] {
                "...............#",
                "..............#w#",
                "..............#g#",
                ".............#ggg#",
                ".....###....#gwah#",
                ".####hhh####gwhahh######",
                "..#iaaaaahiiaaaaaaahhhg##",
                "...###bawwwaaaaaiaaaaag#",
                ".....##a#w#waaaaiiaabg#",
                "......#a#w#waaaaiiibg#",
                ".....##a#w#waaaaiiabg#",
                "..###iiibwwaaaaaiaaabg#",
                ".#whhhaaabgaaabbaaaabg#",
                "..#######gwaaag##baabg#",
                "........#waag#...##babg#",
                "........#agh#......##bg#",
                ".......#gh##..........##",
                ".......###"
            },
            // Midnight Hollow. Twin sound holes and double binding.
            new[] {
                "...............######",
                "....###......##hhhhhh##",
                "..##hgh###.##ggaaaaaagg#",
                ".#haaaaahh#haaaa##aaaahh#",
                ".#aa##aaaaaaa####aaaaaag#",
                "..#aaa##aaaag#aaaaaaaabb#",
                "...#aaa##aaagaaaaaaaaaabg#",
                "....#a#ba#bagaaaaaaaaaabg#",
                "....#a#ba#bagaaaaaaaaaabg#",
                "....#a#ba#bagaaaaaaaaaabg#",
                "...#baaaaaaagaaaaaaaaaabg#",
                "..#baaaa##aag#aaaaaaaabb#",
                ".#baaa##aaaaaa####aaaggb#",
                ".#ba##aabb#baaaaa##aagb#",
                "..#gbbbb##.##baaaaagbb#",
                "...#####.....##ggggb##",
                "...............#####"
            },
            // Thunder V. A deep open fork with a lightning guard.
            new[] {
                ".......................####",
                "...................####hhh#",
                "...............####hhhaa##",
                "............###hhhaaaaw#",
                ".........###hhaaaawww##",
                ".......##hhaaaawwwbb#",
                ".....##hhaawwwwabb##",
                "....#ahaw#waaaab##",
                "...#aaa#w#agab##",
                "...#aaa#w#agb#",
                "...#baa#w#agbb##",
                "....#baaaw#aaaab##",
                ".....##baaawwwaabb##",
                ".......##baaaawwwabb#",
                ".........###baaaawwwb##",
                "............###baaaaaab#",
                "...............####baaab##",
                "...................####bbb#",
                ".......................####"
            },
            // Bubble Bass. A little round offset double cut.
            new[] {
                "...#####......######",
                "..#hwwhh##..##hhwwhh##",
                ".#hwaaaahh##hhaawaaaah#",
                ".#haaaaaaaaaaaawaaaaaah#",
                "..#haaaa#aaa#aaaaaaaaaa#",
                "...#aaa##aa##aaaaaaaagab#",
                "....#aa##aa##aaaaaaagabb#",
                "...#aaa##aa##aaaaaaaagab#",
                "..#baaaa#aaa#aaaaaaaaaab#",
                ".#baaaaaaaaaaaaaaaaaaab#",
                ".#baaaaabb##bbaaaaaaabb#",
                "..#bbabb##..##bbaaabb##",
                "...#####......#######"
            },
            // Manta Ray. Broad swept wings and a slim waist.
            new[] {
                ".....####",
                "......#wh###",
                ".......#ahhh###",
                "........#aaahhh###",
                ".......#gaaaaaaiih###",
                "....###gaaaaaaaiiiihh##",
                "...#hhaawwawwaaaaiiiiah#",
                "..#ahaaa#wa#waaaaaaiaaab#",
                ".#ahaaaa#wa#waaaaaaaaaaab#",
                "..#baaaa#wa#waaaaaaiaaab#",
                "...#bbaawwawwaaaaiiiiab#",
                "....###gaaaaaaaiiiibb##",
                ".......#gaaaaaaiib###",
                "........#aaabbb###",
                ".......#aabb###",
                "......#aab##",
                ".....#bb##",
                ".....###"
            },
            // Split Horn. Two long, narrow horns and a short spade.
            new[] {
                "#######",
                "#whhhhh######",
                ".###aaaahhhhh####",
                "....###baaaahhahh##",
                ".......##baaaiiaaah#",
                ".......#a#ba#aaaagah#",
                "......#aa#ba#aaaaaab#",
                ".....#aaa#ba#aaaagab#",
                "......#aa#ba#aaaaaab#",
                ".......#a#ba#aaaagab#",
                ".......##baaaiiaaab#",
                "....###baaaabbbab##",
                ".###aaaabbbbb####",
                "#hbbbbb######",
                "#######"
            },
            // Battle Axe. Broad steel cutting edges on the rear bout.
            new[] {
                "...........###..........##",
                "...........#wh##########w#",
                "............#iaaaaaaaaaww#",
                "............#baaaaaaaaiw#",
                ".....###...#bbaaaaaaaiw#",
                "......#h###baaaagaaaaaw#",
                ".......#hhaaaaaaaggaaiw#",
                ".......#a#ba#bggaaaaiw#",
                "......#aa#ba#baaaaaaiw#",
                ".....#aaa#ba#baaaaaaiw#",
                "......#aa#ba#baaaaaaiw#",
                ".......#a#ba#bggaaaaiw#",
                ".......#bbaaaaaaaggaaiw#",
                "......#b###baaaagaaaaaw#",
                ".....###...#bbaaaaaaaiw#",
                "............#baaaaaaaaiw#",
                "............#ibbbbbbbbbww#",
                "...........#wh##########w#",
                "...........###..........##"
            }
        };

        private void AcousticBody(int x, int y, double slope, int model, InstrumentPaint p, int rim, int dark)
        {
            int width = model == 1 ? 10 : model == 4 ? 14 : 12;
            int extra = model == 1 ? -1 : model == 4 ? 2 : 0;
            for (int k = -width; k < width; k++)
            {
                int u = x + k, v = y + Round(k * slope);
                int h = AcousticBouts[(k + width) * 12 / width] + extra;
                int lower = h;
                if (model == 2 && k < 0) lower = Math.Max(1, h - Math.Max(0, 10 + k) / 2 - 2);
                Box(u, v - h - 1, 1, h + lower + 4, Ink);
                Box(u, v - h, 1, h + lower + 2, dark);
                Box(u, v - h, 1, h + lower, p.Body);
                Dot(u, v - h, rim);
                Dot(u, v + lower - 1, p.Inlay(rim));
                if (model == 4 && h > 2)
                {
                    Dot(u, v - h + 1, dark);
                    Dot(u, v + lower - 2, dark);
                    Dot(u, v + lower - 3, White);
                }
            }
            if (model == 3)
            {
                Oval(x + 2, y, 7, 7, Ink);
                Oval(x + 2, y, 6, 6, p.Trim(Ice));
                Oval(x + 2, y, 5, 5, Steel);
                Oval(x + 2, y, 3, 3, p.Trim(White));
                for (int i = 0; i < 12; i++)
                {
                    double a = Math.PI * i / 6;
                    Dot(x + 2 + Round(4 * Math.Cos(a)), y + Round(4 * Math.Sin(a)), Ink);
                }
                return;
            }
            int hole = y - Round(3 * slope), size = model == 1 ? 3 : 4;
            Oval(x - 3, hole, size, size, rim);
            Oval(x - 3, hole, size - 1, size - 1, Ink);
            if (model == 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    int px = x + 1 + 3 * i, py = y + Round((px - x) * slope) + 3 + i / 2;
                    Oval(px, py, 2, 1, p.Inlay(Rose));
                    Oval(px, py, 1, 2, p.Inlay(Rose));
                    Dot(px, py, White);
                }
            }
            if (model == 4) Bar(x, y + 3, x + 5, y + 6 + Round(5 * slope), dark, 1);
        }

        private void BanjoPot(int x, int y, int model, InstrumentPaint p, int rim, int dark)
        {
            int size = model == 1 ? 9 : model == 3 ? 11 : 12;
            if (model <= 2)
            {
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    int r = model == 1 ? 10 : 14 + (i & 1);
                    int u = x + Round(Math.Cos(a) * r), v = y + Round(Math.Sin(a) * r);
                    if (model == 1)
                    {
                        Oval(u, v, 3, 3, Ink);
                        Oval(u, v, 2, 2, p.Trim(White));
                        Dot(u, v, p.Inlay(Rose));
                    }
                    else
                    {
                        Bar(x, y, u, v, Ink, 1);
                        Bar(x, y, u, v, rim);
                    }
                }
            }
            for (int i = -size; i <= size; i++)
            {
                int half = model == 3 ? 12 - (Math.Abs(i) + 1) / 2 :
                    Round(Math.Sqrt((size + 0.25) * (size + 0.25) - i * i));
                for (int j = -half; j <= half; j++)
                {
                    int d = model == 3 ? Math.Min(size - Math.Abs(i), half - Math.Abs(j)) :
                        size - Round(Math.Sqrt(i * i + j * j));
                    int color = d <= 0 ? Ink : d == 1 ? p.Body : d == 2 ? dark :
                        d == 3 ? rim : model == 4 && d == 4 ? dark : Mix(p.Body, White, 0.71);
                    Dot(x + i, y + j, color);
                }
            }
            if (model == 2)
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    Bar(x, y, x + Round(7 * Math.Cos(a)), y + Round(7 * Math.Sin(a)), dark);
                }
            if (model == 4)
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(x - 10, y + i * 6 - 1, 21, 3, Ink);
                    Box(x - 10, y + i * 6, 21, 1, p.Trim(Ice));
                    Box(x + 9, y + i * 6 - 1, 3, 3, p.Inlay(Gold));
                }
        }
    }
}
