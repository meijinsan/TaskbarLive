using System;
using System.Drawing;

namespace Visualizer
{
    internal static class ConcertLightTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Concert light: " + message);
        }

        private static int Overhead(Bitmap frame)
        {
            int hash = 0;
            for (int y = 8; y < 26; y++)
            for (int x = Stage.Center - 86; x < Stage.Center + 86; x++)
                hash = unchecked(hash * 31 + frame.GetPixel(x, y).ToArgb());
            return hash;
        }

        private static int StickBrightness(Bitmap frame)
        {
            int total = 0;
            for (int y = 68; y < Stage.H; y++)
            for (int x = 0; x < 350; x++)
            {
                var pixel = frame.GetPixel(x, y);
                total += (pixel.R + pixel.G + pixel.B) * pixel.A / 255;
            }
            return total;
        }

        private static void Seating()
        {
            int[] lights = { 0, 1, 5, 15, 34, 60, 75 };
            for (int rank = 0; rank < lights.Length; rank++)
                Check(Crowd.Lightsticks(Progress.Attendance[rank]) == lights[rank], "lightsticks at rank " + rank);
            var occupied = new bool[5, Stage.W];
            var arrivals = new bool[Crowd.Capacity + 1];
            int rail = 0;
            foreach (var seat in Crowd.Seats)
            {
                Check(seat.Arrival > 0 && !arrivals[seat.Arrival] && !occupied[seat.Row, seat.X], "duplicate seat");
                arrivals[seat.Arrival] = occupied[seat.Row, seat.X] = true;
                if (seat.Row >= 3 && seat.X >= 390) rail++;
            }
            Check(rail >= 16 && Crowd.FrontSeats(5) == 3 && Crowd.FrontSeats(75) == 14, "rail or sign holders missing");
            for (int n = 5; n <= Crowd.Capacity; n++)
                Check(Crowd.Lightsticks(n) >= Crowd.Lightsticks(n - 1) && Crowd.Lightsticks(n) <= n, "light count");
        }

        public static void Run()
        {
            Seating();
            var show = new Performance();
            var idol = new Idol();
            var track = new MediaFrame { Available = true, Playing = true };
            var sound = new AudioFrame { Active = true, High = 1, Beats = 4, Energy = 0.5, Bpm = 120 };
            using (var stage = new Stage { Venue = 10, Fans = 74 })
            {
                show.Update(0, sound, track);
                show.Update(show.ArrivalLength, sound, track);
                stage.Draw(show, idol);
                Check(stage.ConcertColor == 0, "crowd synchronized before S");
                stage.Fans = 75;
                var frame = stage.Draw(show, idol);
                int dim = Overhead(frame), sticks = StickBrightness(frame);
                int cool = stage.ConcertColor;
                Check((cool & 255) > (cool >> 16) && stage.ConcertPulse == 0, "treble cue");
                sound.Pulse = 1;
                show.Update(show.ArrivalLength + 0.03, sound, track);
                int bright = Overhead(stage.Draw(show, idol));
                Check(StickBrightness(frame) > sticks, "crowd missed the stage lighting pulse");
                Check(dim != bright && stage.ConcertPulse == 1 && stage.ConcertColor == cool,
                    "overhead fixtures missed the pulse or changed hue on the attack");
                sound.High = 0;
                sound.Bass = 1;
                show.Update(show.ArrivalLength + 0.06, sound, track);
                int blending = Overhead(stage.Draw(show, idol));
                int transition = stage.ConcertColor;
                Check(Overhead(stage.Draw(show, idol)) == blending, "repainting advanced the color");
                show.Update(4, sound, track);
                stage.Draw(show, idol);
                int warm = stage.ConcertColor;
                Check((warm >> 16) > (warm & 255) && transition != cool && transition != warm,
                    "abrupt or absent transition to bass cue");
                var paused = new MediaFrame { Available = true, Paused = true };
                show.Update(4.03, new AudioFrame(), paused);
                stage.Draw(show, idol);
                Check(stage.ConcertPulse == 1, "pulse cut off in one frame");
                show.Update(4.15, new AudioFrame(), paused);
                stage.Draw(show, idol);
                Check(stage.ConcertPulse > 0 && stage.ConcertPulse < 1, "pulse did not decay");
                show.Update(4.3, new AudioFrame(), paused);
                stage.Draw(show, idol);
                Check(show.State == Act.Pause && stage.ConcertPulse == 0 && stage.ConcertColor == warm,
                    "pause should hold the last color without a beat");
                stage.Draw(new Performance(), idol);
                Check(stage.ConcertColor == 0 && stage.ConcertPulse == 0, "empty stage held the previous song");
            }
            Console.WriteLine("PASS  Rank S stage lighting, beat pulse, color transitions and pause");
        }
    }
}
