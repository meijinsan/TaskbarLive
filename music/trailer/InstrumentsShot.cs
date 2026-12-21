using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visualizer
{
    internal sealed partial class LiveTrailer
    {
        // Two four-count phrases on the same clock. These are separate
        // performers so the montage can't change the band's parts or poses.
        sealed class FeaturedPart
        {
            internal readonly Performance Player;
            internal readonly Idol Look;
            internal readonly PerformanceMode Part;
            internal readonly string Name;
            internal readonly int Light, Offset;

            internal FeaturedPart(PerformanceMode part, string name, int look, int model,
                int finish, int tint, int light, PlayingStyle stance, int offset = 0)
            {
                Part = part;
                Name = name;
                Light = light;
                Offset = offset;
                Player = new Performance(choreographySeed: 29) { Style = stance };
                Look = Lookbook.Looks[look].Copy();
                Look.SetModel(part, model);
                Look.InstrumentFinish = finish;
                Look.InstrumentColor = Idol.Fabrics.FromRgb(tint);
            }
        }

        readonly FeaturedPart[] featured = {
            new FeaturedPart(PerformanceMode.Guitar, "Electric guitar", 18, 4, 1, 0x3dedef, Pink, PlayingStyle.Lunge, 40),
            new FeaturedPart(PerformanceMode.Drums, "Drums", 19, 4, 5, 0xde285f, Gold, PlayingStyle.Wide),
            new FeaturedPart(PerformanceMode.Keytar, "Keytar", 22, 2, 1, 0x622bd6, Mint, PlayingStyle.Step, -16),
            new FeaturedPart(PerformanceMode.Harp, "Harp", 17, 2, 2, 0xf5912b, Mint, PlayingStyle.Sway, 24),
            new FeaturedPart(PerformanceMode.DJ, "DJ decks", 20, 4, 1, 0x9335ee, Pink, PlayingStyle.Step),
            new FeaturedPart(PerformanceMode.Violin, "Violin", 23, 4, 2, 0xf15b24, Gold, PlayingStyle.Poise, 56)
        };

        void InstrumentsShot(Graphics g)
        {
            const int floor = 914;
            int cut = tick < 4 ? 0 : 3;
            double phrase = tick % 4;
            Box(g, Ink, 0, 0, W, H, 187);
            Box(g, Ink, 0, floor, W, H - floor);
            // Light the three marks together. A moving ceiling beam picks up
            // the color of the instrument name below each performer.
            for (int lane = 0; lane < 3; lane++)
            {
                int x = 340 + lane * 620;
                var feature = featured[lane + cut];
                int hue = feature.Light;
                int source = x + R(272 * Math.Cos(lane * 2.1 + tick * .8));
                using (var beam = new LinearGradientBrush(new Rectangle(0, 0, W, floor + 1),
                    C(hue, 0), C(hue, 76 + R(hit * 30)), 90f))
                    g.FillPolygon(beam, new[] { new Point(source - 35, 0), new Point(source + 35, 0),
                        new Point(x + 274, floor), new Point(x - 274, floor) });
                for (int col = -9; col <= 9; col++)
                {
                    double wave = .5 + .5 * Math.Sin(col * .77 + tick * Math.PI + lane * 2);
                    int height = 3 + R(wave * (5 + 6 * hit) + 2 * Math.Cos(col * 1.8));
                    for (int row = 0; row < height; row++)
                        Box(g, hue, x + col * 32 - 13, floor - 24 - row * 20, 26, 13, 34 + 4 * row);
                }
                using (var light = new SolidBrush(C(hue, 74)))
                    g.FillEllipse(light, x - 270, floor - 37, 540, 81);
                Box(g, hue, x - 270, floor + 39, 540, 5);
                Type(g, feature.Name, x, floor + 71, 49, hue, true, true);
                for (int side = -1; side <= 1; side += 2)
                    Star(g, x + side * 222, 431 + side * 50 + R(34 * Math.Sin(lane + tick * 1.4)),
                        R(19 + 22 * hit), hue);
            }
            // Rise through the deck without passing over the captions.
            var state = g.Save();
            g.SetClip(new Rectangle(0, 0, W, floor + 38), CombineMode.Intersect);
            for (int lane = 0; lane < 3; lane++)
            {
                var feature = featured[lane + cut];
                feature.Player.Follow(show, feature.Part, 0);
                var sprite = stage.IsolatedSinger(feature.Player, feature.Look);
                int x = 340 + lane * 620 + feature.Offset;
                int y = floor + R(180 * (1 - Pop(phrase / .56)));
                const int scale = 9;
                g.DrawImage(sprite, new Rectangle(x - 58 * scale, y - 80 * scale, 116 * scale, 86 * scale),
                    Stage.Center - 58, Stage.Deck - 80, 116, 86, GraphicsUnit.Pixel);
            }
            g.Restore(state);
            Type(g, emily ? "Pick their instruments" : "18 instruments", W / 2, 64, 124, Paper);
            Type(g, emily ? "Unlock new models for the whole band" : "Five models each", W / 2, 201, 58, Mint, true, true);
        }
    }
}
