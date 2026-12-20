using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visualizer
{
    // The one-minute cut has sixteen two-bar scenes. The stage code, editor,
    // costumes and crowd are the application's. Only the camera, sound,
    // captions and player cues live in this assembly.
    internal sealed partial class LiveTrailer
    {
        static readonly double[] TourStills = {
            0.1, 3.94, 10.8, 15.6, 17.8, 22.4, 26.9, 29.1, 31.3, 33.4,
            36.7, 39.4, 41.6, 46.3, 49.1, 51.2, 53.2, 55.4, 57.1, 60.1,
            63.6, 65.6, 69.4, 72.8, 76, 79.6, 81.4, 85.6, 88.5, 91.8,
            95.9, 96.8, 99.2, 102.5, 105.4, 107.7, 110.7, 113.4, 115.7, 116.8,
            117.7, 119.7, 120.8, 123.7, 125.8
        };
        readonly Performance booth = new Performance(StageRoute.Wing, 43, 1) {
            Mode = PerformanceMode.Vocals, Skill = 6 };
        readonly RequestState pads = new RequestState();
        readonly Roster debut = new Roster(), trio = new Roster(), quartet = new Roster();
        readonly Roster duet = new Roster();
        Idol[] headlineCast;
        Point bubble;

        static void Dress(Roster roster, params int[] looks)
        {
            for (int i = 0; i < looks.Length; i++)
            {
                Idol member = roster.Idols[i], style = Lookbook.Looks[looks[i]];
                OutfitLibrary.Dress(style, member);
                Lookbook.ApplyHair(style, member);
            }
        }

        void PrepareTour()
        {
            Dress(group, 0, 18, 20, 19, 22);
            headlineCast = group.Idols;
            group.Idols[0].SetModel(PerformanceMode.Vocals, 2);
            for (int i = 1; i < 5; i++) group.Idols[i].SetModel(group.Roles[i], i % 2 == 0 ? 2 : 4);
            Dress(debut, 0, 1, 2);
            Dress(duet, 4, 7);
            Dress(trio, 13, 12, 14);
            Dress(quartet, 22, 18, 21, 19);
            for (int i = 0; i < 4; i++) quartet.Idols[i].Dance = 9;
            trio.Idols[2].Dance = 7;
            duet.Idols[0].Hat = 0;
            duet.Idols[0].Hair = Idol.HairColors.FromRgb(0x294176);
            duet.Idols[0].Fabric = Idol.Fabrics.FromRgb(0x17ac9f);
            duet.Idols[1].Fabric = Idol.Fabrics.FromRgb(0xcb285c);
            duet.Idols[1].Accessory = 5;
            duet.Idols[1].Hat = 0;
        }

        void TourAudio(ref AudioFrame audio)
        {
            if (!audio.Active) return;
            audio.Energy = b < 8 ? .89 : b < 24 ? .32 : b < 48 ? .59 :
                b < 64 ? .79 : b < 72 ? .23 : b < 80 ? .56 : .91;
            audio.Vocals = tick % 4 < 3.5 ? .93 : .12;
        }

        void TourCast(AudioFrame audio)
        {
            int scene = (int)(b / 8);
            int count = scene == 1 || scene == 2 || scene == 14 ? 1 :
                scene == 6 ? b < 50 ? 2 : b < 52 ? 3 : 5 :
                scene >= 8 && scene <= 10 ? scene - 6 : 5;
            group.Count = count;
            // The fresh career uses starter gear. The specials are separate
            // performances, with the piano and singer in stage-slot order.
            group.Idols = scene == 8 ? duet.Idols : scene == 9 ? trio.Idols :
                scene == 10 ? quartet.Idols : count < 5 || (scene == 6 && b < 54) ? debut.Idols : headlineCast;
            bool dancers = scene == 9 || scene == 10;
            group.Roles[1] = dancers || count == 2 ? PerformanceMode.Vocals : PerformanceMode.Guitar;
            group.Roles[2] = dancers ? PerformanceMode.Vocals : PerformanceMode.Bass;
            group.Roles[3] = dancers ? PerformanceMode.Vocals : PerformanceMode.Drums;
            stage.Requests = signs;
            if (scene == 8)
            {
                int x = RequestState.RoomCenter(1);
                bubble = tick < 2.2 || tick >= 7.3 ? Point.Empty : tick < 3.1 ?
                    new Point(x, 112) : new Point(x, RequestState.BubbleY);
                pads.Update(R(t * 1000), 3, show.State, bubble, song, false, 1, ControlStyle.Bubbles);
                stage.Requests = pads;
            }

            // The studio insert cuts from her bow to the last seconds of
            // the exit. Leave the actual app's eight-second wait untouched.
            if (scene != 2 && scene != 14 && b >= 0) return;
            double clock = song.Position;
            var player = song;
            if (scene == 14)
            {
                player.Playing = false;
                player.Ended = true;
                player.CanPlay = true;
                audio = new AudioFrame();
                clock = 120 * Beat + (tick < 2.5 ? tick * .64 : 8 + (tick - 2.5) * .735);
            }
            booth.Update(clock, audio, player);
            pads.Update(R(clock * 1000), 0, booth.State, Point.Empty, player, false, 1, ControlStyle.Mixer);
            stage.Requests = pads;
        }

        void TourScene(Graphics g, int scene)
        {
            switch (scene)
            {
                case 0: Headline(g, false); break;
                case 1: Debut(g); break;
                case 2: SpecialShot(g, 1); break;
                case 3: Wardrobe(g); break;
                case 4: Lineup(g); break;
                case 5: InstrumentsShot(g); break;
                case 6: Career(g); break;
                case 7: Requests(g); break;
                case 8: case 9: case 10: case 11: SpecialShot(g, scene - 6); break;
                case 12: SpotlightCuts(g); break;
                case 13: Finale(g); break;
                case 14: StudioExit(g); break;
                case 15: Headline(g, true); break;
            }
            if (scene == 8 || scene == 12 || scene == 15)
                Box(g, scene == 8 ? Gold : Paper, 0, 0, W, H, R(157 * (1 - Ease(tick / .46))));
        }

        static readonly int[] RoomColors = { Mint, 0xffb16a, Pink, 0xc8a0ff, 0xff6583 };
        static readonly string[] Sizes = { "SOLO", "DUO", "TRIO", "QUARTET", "QUINTET" };

        void SpecialShot(Graphics g, int size)
        {
            int venue = SpecialStages.Studio + size - 1;
            int hue = RoomColors[size - 1];
            string name = Progress.Find(UpgradeKind.Stage, venue).Name;
            Box(g, Ink, 0, 0, W, H, 201);
            // Light from the stage spills onto the skyline at either wing.
            for (int side = -1; side <= 1; side += 2)
            {
                using (var brush = new LinearGradientBrush(new Rectangle(0, 0, W, H),
                    C(hue, 0), C(hue, R(66 + hit * 25)), 90f))
                    g.FillPolygon(brush, new[] { new Point(960 + side * 582, 0),
                        new Point(960 + side * 678, 0), new Point(960 + side * 1190, H),
                        new Point(960 + side * 745, H) });
                for (int i = 0; i < 11; i++)
                {
                    int h = 2 + R((2.4 + hit * 3.4) * (.5 + .5 * Math.Cos(i * .88 - b * 2.4)));
                    for (int j = -h; j <= h; j++)
                        Box(g, j == 0 ? Paper : hue, 954 + side * (690 + i * 17), 94 + j * 8, 12, 5);
                }
            }

            int x = 534 - R(166 * (1 - Pop(tick / .82)));
            Poly(g, hue, new Point(x - 156, 49), new Point(x + 184, 49),
                new Point(x + 156, 143), new Point(x - 184, 143));
            Type(g, Sizes[size - 1], x, 74, 54, Paper);
            Type(g, name, 1142 + R(94 * (1 - Pop(tick / .82))), 56, 91, Paper);
            double z = (size == 3 || size == 5 ? 6.3 : 6.47) + .35 * Ease(tick / 8);
            int floor = H - 14;
            if (size == 1) BoothFrame(g, z, floor);
            else
            {
                Venue(g, venue, size == 2 ? 3 : size == 3 ? 60 : 75, z, 960, floor, true);
                if (size == 2 && !bubble.IsEmpty)
                    Pointer(g, R(960 + z * (bubble.X - 320)), R(floor + z * (bubble.Y - 128)), 4);
            }
        }

        void BoothFrame(Graphics g, double zoom, int floor, int shift = 0)
        {
            stage.Venue = SpecialStages.Studio;
            stage.Fans = 0;
            var view = stage.Draw(booth, debut.Idols[0], center);
            Image(g, view, 960 - R((320 + shift) * zoom), floor - R(128 * zoom), R(640 * zoom), R(128 * zoom));
        }

        void StudioExit(Graphics g)
        {
            Box(g, Ink, 0, 0, W, H, 216);
            // Start tight on the bow, then widen to include the stand,
            // her walk behind the right monitor and the light going dark.
            bool close = tick < 2.5;
            double zoom = close ? 14.55 + .16 * tick : 8 - .55 * Ease((tick - 2.5) / 5);
            BoothFrame(g, zoom, H / 2 + R(zoom * (close ? 70.5 : 64)), close ? 17 : 0);
        }

        void SpotlightCuts(Graphics g)
        {
            Box(g, Ink, 0, 0, W, H, 154);
            int shot = (int)tick / 2;
            int venue = new[] { 11, 12, 13, 3 }[shot];
            double z = 6.86 + .36 * (tick % 2);
            Venue(g, venue, 75, z, 960, H, true);
            Confetti(g, .55, false);
        }
    }
}
