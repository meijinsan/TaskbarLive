using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private Greeting greeting;
        private bool Waving { get { return islandWave > 0 || greeting.Lift > 0; } }

        // Two easy wrist turns and a breath between them. Use the wall
        // clock so every member can answer even with a frozen audio clock.
        private struct Greeting
        {
            internal readonly double Lift, Sweep;
            internal readonly int Nod;

            internal Greeting(Performance show, int member) : this()
            {
                if (show.Lull <= 0) return;
                double phase = show.Now * (1.03 + (member * 3 % 5) * .055) + member * .47;
                double turn = phase % 3;
                double rest = Performance.Ease((turn - 2) / .45) * Performance.Ease((3 - turn) / .45);
                double delay = (member * 3 % 5) * .08;
                Lift = Performance.Ease((show.Lull - delay) / (1 - delay)) * (1 - .34 * rest);
                Sweep = Math.Sin(2 * Math.PI * Math.Min(turn, 2));
                Nod = Round(rest * Lift);
            }
        }

        // String players keep the fretting hand on the neck. Other players
        // keep their supporting hand in place. Skip the usual fingertips,
        // stick or bow while the other hand is greeting the crowd.
        private bool PlayingArm(int x, int y, int ex, int ey, int tx, int ty, int cloth, int skin, int side = 1)
        {
            if (side > 0 && Waving)
            {
                WaveArm(x, y, ex, ey, tx, ty, cloth, skin, side);
                return false;
            }
            Arm(x + 4 * side, y, ex, ey, tx, ty, cloth, skin);
            return true;
        }

        private void WaveArm(int x, int y, int ex, int ey, int tx, int ty, int cloth, int skin, int side)
        {
            // Lead with the elbow, then turn the open palm at the wrist.
            double soft = greeting.Lift;
            double lift = islandWave + (1 - islandWave) * soft;
            // Blend a frozen crossing with a live wrist when paused mid-transfer.
            double travel = islandWave * (1 - .5 * soft) / lift;
            double sweep = (greeting.Sweep + (islandSweep - greeting.Sweep) * travel) * side;
            double arc = 4 * lift * (1 - lift);
            ex += Round((x + 12 * side - ex) * lift + side * 3 * arc);
            // Relax the elbow to the shoulder and turn the palm beside
            // the cheek instead of reaching overhead as on a crossing.
            ey += Round((y - 9 - ey) * lift + 10 * soft);
            tx += Round((x + 18 * side + 4 * sweep - tx) * lift + side * 8 * arc);
            ty += Round((y - 21 + 2 * sweep * side - ty) * lift + 12 * soft);
            Arm(x + 4 * side, y, ex, ey, tx, ty, cloth, skin);
            if (lift < .25) return;
            int lean = Round(2 * sweep * lift);
            int tip = ty - Round(5 * lift);
            if (soft > 0 && islandWave < .5)
            {
                // An open hand with the thumb just clear of the palm.
                Bar(tx, ty, tx + lean, tip + 1, Ink, 2);
                Bar(tx, ty, tx - side * 3, ty - 2, Ink, 1);
                Bar(tx, ty, tx + lean, tip + 1, skin, 1);
                Bar(tx, ty, tx - side * 3, ty - 2, skin);
                Dot(tx + lean, tip, Mix(skin, White, .55));
                Dot(tx + lean - side, tip + 1, Mix(skin, Rose, .36));
                Box(tx - 1, ty + 1, 3, 1, Ice);
                return;
            }
            Bar(tx, ty, tx + lean, tip + 1, Ink, 3);
            Bar(tx - side, ty, tx - 4 * side, ty - 3, Ink, 1);
            Bar(tx, ty, tx + lean, tip + 1, skin, 2);
            Bar(tx - side, ty, tx - 4 * side, ty - 3, skin);
            Box(tx + lean - 1, tip - 1, 3, 1, Mix(skin, White, .5));
            Dot(tx + lean + side, tip - 1, Ink);
            Box(tx - 2, ty + 2, 5, 1, Ice);
            if (islandWave > .9 && soft < .1 && Math.Abs(sweep) > .82)
                Spark(tx + 6 * side, tip - 1, 1, Ice);
        }
    }
}
