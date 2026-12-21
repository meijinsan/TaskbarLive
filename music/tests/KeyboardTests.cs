using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void ExpectKey(int x, int y, int color)
        {
            if ((pixels[y * W + x] & 0xffffff) != color)
                throw new InvalidOperationException("Keyboard facing or pitch at dock " + alignment + ", pixel " + x + "," + y +
                    ", expected " + color.ToString("x6") + ", saw " + (pixels[y * W + x] & 0xffffff).ToString("x6"));
        }

        internal void CheckKeyboardArt()
        {
            instrumentOwner = new Idol();
            instrumentOwner.SetModel(PerformanceMode.Piano, 4);
            for (int dock = 0; dock < 3; dock++)
            {
                alignment = dock;
                int center = dock == 0 ? W - 1 - Center : dock == 1 ? Center - CenterShift : Center;
                foreach (var role in new[] { PerformanceMode.Piano, PerformanceMode.Keytar })
                {
                    var show = new Performance(choreographySeed: 71) { Skill = 6, Mode = role };
                    var audio = new AudioFrame { Active = true, Bpm = 120, Energy = .55, Beats = 8 };
                    show.Update(0, audio, MediaFrame.Empty);
                    show.Update(show.ArrivalLength, audio, MediaFrame.Empty);
                    show.Update(show.ArrivalLength + 2, audio, MediaFrame.Empty);
                    Array.Clear(pixels, 0, pixels.Length);
                    show.Joints.Begin(show);
                    if (role == PerformanceMode.Piano)
                    {
                        StagePiano(show, Center, Deck - 38, Lilac, Warm);
                        PositionStage();
                        // Both manuals start with C on the viewer's right.
                        foreach (int y in new[] { Deck - 23, Deck - 13 })
                        {
                            ExpectKey(center + 21, y, White);
                            ExpectKey(center + 21, y + 4, Rim);
                            ExpectKey(center + 18, y + 4, Rim);
                        }
                        // The E-F gap shows the held low E above and an unplayed
                        // E below. The melody is on the opposite side.
                        ExpectKey(center + 15, Deck - 19, Gold);
                        ExpectKey(center + 15, Deck - 9, White);
                        ExpectKey(center - 14, Deck - 19, Aqua);
                    }
                    else
                    {
                        Keytar(show, Center, Deck - 38, Center, Deck - 26, Lilac, Warm, 48);
                        PositionStage();
                        // The low C# is next to the neck in the left hand.
                        ExpectKey(center + 10, Deck - 33, White);
                        ExpectKey(center + 10, Deck - 28, Rim);
                    }
                }
            }
            Console.WriteLine("PASS  Piano, twin synth and keytar face the musician at all three docks");
        }
    }
}
