using System;
using System.Drawing;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Isolate the cast so the footlights and departing fans cannot be
        // mistaken for a performer's boots on the lower steps.
        internal Rectangle CastBounds(Performance show, Roster group)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Band.Bind(show, group);
            Ensemble(show, group.Idols[0]);
            int x0 = W, x1 = -1, y0 = H, y1 = -1;
            for (int i = 0; i < pixels.Length; i++)
            {
                if ((uint)pixels[i] >> 24 < 32) continue;
                int x = i % W, y = i / W;
                x0 = Math.Min(x0, x);
                x1 = Math.Max(x1, x);
                y0 = Math.Min(y0, y);
                y1 = Math.Max(y1, y);
            }
            return x1 < 0 ? Rectangle.Empty : Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1);
        }
    }

    internal static class PositionTests
    {
        private static readonly Rectangle Area = new Rectangle(-1920, 0, 1920, 1080);

        private static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException("Position: " + why);
        }

        public static void Run()
        {
            using (var stage = new Stage { Band = new Lineup() })
            {
                Views(stage);
                foreach (int side in new[] { -1, 1 })
                for (int count = 1; count <= Roster.Capacity; count++)
                    StairWalk(stage, count, side);
                PodcastPlacement(stage);
            }
            Console.WriteLine("PASS  Mirrored and centered scenes, split audiences and both stair exits for 1–5 idols");
        }

        private static void PodcastPlacement(Stage stage)
        {
            var group = new Roster { Count = 2 };
            var show = new Performance();
            // Check both boom directions as well as the two-seat view.
            for (int i = 0; i <= 65; i++)
            {
                show.Rehearse(i / 10.0);
                if (i == 20 || i == 30 || i == 65) CheckPodcastCamera(stage, group, show);
            }
        }

        private static void CheckPodcastCamera(Stage stage, Roster group, Performance show)
        {
            stage.Band.Bind(show, group);
            stage.Venue = SpecialStages.Podcast;
            using (var original = (Bitmap)stage.Draw(show, group.Idols[0]).Clone())
            for (int side = 0; side <= 1; side++)
            {
                var placed = stage.Draw(show, group.Idols[0], new Layout(Area, 1, side));
                int edge = RequestState.RoomCenter(side);
                for (int y = 0; y < Stage.H; y++)
                    Check(placed.GetPixel(edge - 127, y).A == 0 && placed.GetPixel(edge + 127, y).A == 0,
                        "podcast crop spilled outside the monitor");
                for (int y = 0; y < 102; y += 2)
                for (int x = -126; x <= 126; x += 2)
                    Check(placed.GetPixel(RequestState.RoomCenter(side) + x, y) ==
                        original.GetPixel(RequestState.RoomCenter(2) + x, y), "podcast viewfinder or sign flipped");
                for (int y = 103; y < Stage.H; y++)
                for (int x = -39; x <= 39; x++)
                    Check(placed.GetPixel(RequestState.MixerAnchor(side) + x, y) ==
                        original.GetPixel(RequestState.MixerAnchor(2) + x, y), "podcast mixer out of place");
            }
        }

        private static void Views(Stage stage)
        {
            var show = new Performance();
            var group = new Roster { Count = 5, Formation = 1 };
            var star = group.Idols[0];
            show.Rehearse(0);
            show.Rehearse(4);
            stage.Band.Bind(show, group);
            // Reuse one renderer as when switching Position in the tray.
            stage.Fans = 0;
            var left = new Layout(Area, 1, 0);
            var middle = new Layout(Area, 1, 1);
            for (int venue = 0; venue <= SpecialStages.Orbit; venue++)
            {
                stage.Venue = venue;
                if (SpecialStages.Members(venue) > 0)
                {
                    group.Count = SpecialStages.Members(venue);
                    stage.Band.Bind(show, group);
                }
                using (var original = (Bitmap)stage.Draw(show, star).Clone())
                {
                    var mirror = stage.Draw(show, star, left);
                    var display = Stage.StudioDisplay(2);
                    int screenShift = Stage.StudioDisplay(0).Left - display.Left;
                    display.Inflate(-2, -2); // The cut corners reveal the reflected booth.
                    var mixer = new Rectangle(RequestState.MixerAnchor(2) - 39, 103, 79, 25);
                    int keyShift = RequestState.MixerAnchor(0) - RequestState.MixerAnchor(2);
                    for (int y = 0; y < Stage.H; y += 3)
                    for (int x = 0; x < Stage.W; x += 3)
                    {
                        int reflected = Stage.W - 1 - x;
                        if (venue == SpecialStages.Studio)
                        {
                            // The chat text and transport keys move across the room without flipping.
                            if (display.Contains(x, y)) reflected = x + screenShift;
                            if (mixer.Contains(x, y)) reflected = x + keyShift;
                        }
                        Check(mirror.GetPixel(reflected, y) == original.GetPixel(x, y), "Left reflection");
                    }
                    var center = stage.Draw(show, star, middle);
                    for (int y = 0; y < Stage.H; y += 3)
                    for (int x = 0; x < Stage.W; x += 3)
                        Check(center.GetPixel(x, y) == original.GetPixel((x + Stage.CenterShift) % Stage.W, y),
                            "Center placement");
                }
            }

            foreach (bool quiet in new[] { false, true })
            {
                if (quiet)
                {
                    show.Rehearse(12);
                    show.Rehearse(24);
                    Check(show.Lingering, "missing regulars");
                }
                foreach (int attendance in Progress.Attendance)
                foreach (int size in new[] { 1, Layout.Compact })
                {
                    stage.Fans = attendance;
                    var frame = stage.Draw(show, star, new Layout(Area, size, 1));
                    int leftFans = 0, rightFans = 0;
                    for (int y = frame.Height * 2 / 3; y < frame.Height; y += 2)
                    for (int x = 0; x < frame.Width / 4; x += 2)
                    {
                        if (frame.GetPixel(x, y).A >= 200) leftFans++;
                        if (frame.GetPixel(frame.Width - 1 - x, y).A >= 200) rightFans++;
                    }
                    Check(leftFans > 30 && rightFans > 30, "empty side at attendance " + attendance);
                }
            }
        }

        private static void StairWalk(Stage stage, int count, int side)
        {
            var group = new Roster { Count = count, Formation = count % 3 };
            group.Roles[1] = PerformanceMode.Piano;
            group.Roles[2] = PerformanceMode.Drums;
            group.Roles[3] = PerformanceMode.Bass;
            group.Roles[4] = PerformanceMode.Guitar;
            var show = new Performance(StageRoute.Lift, firstExitSide: side) { Skill = 6 };
            show.Rehearse(0);
            show.Rehearse(4);
            show.Rehearse(12);
            bool down = false;
            for (int frame = 0; frame < show.ExitLength * 30; frame++)
            {
                show.Rehearse(20 + frame / 30.0);
                Rectangle cast = stage.CastBounds(show, group);
                if (frame == 0) Check(!cast.IsEmpty && cast.Bottom <= Stage.Deck + 6, "did not start on deck");
                if (cast.IsEmpty) continue;
                if (cast.Bottom > Stage.Deck + 12 &&
                    (side < 0 ? cast.Right < Stage.Center - 35 : cast.Left > Stage.Center + 35))
                    down = true;
            }
            Check(down, "no visible descent on side " + side + " with " + count + " performers");
            show.Rehearse(20 + show.ExitLength);
            Check(stage.CastBounds(show, group).IsEmpty, "cast still visible at exit");
        }
    }
}
