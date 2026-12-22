using System;

namespace Visualizer
{
    internal static class IslandWaveTests
    {
        public static void Run()
        {
            using (var stage = new Stage { Venue = SpecialStages.Islands, Band = new Lineup() })
                stage.CheckIslandWaves();
            Console.WriteLine("PASS  Three Islands planted steps, paused crossings and wave gestures for every part");
        }
    }

    internal sealed partial class Stage
    {
        internal void CheckIslandWaves()
        {
            // Test both feet at two depths. The planted shoe should stay
            // over the same runway pixel while the other clears the floor.
            for (int dock = 0; dock < 3; dock++)
            for (int index = 0; index < 2; index++)
            {
                int steps = dock == 2 ? 10 : 8, dx = dock == 2 ? -2 * SplitSpace : SplitSpace;
                int dy = dock == 2 ? 0 : (dock == 0 ? -1 : 1) * (SplitFloor - SplitRear);
                bool leftPlanted = (index == 0) == (dx < 0);
                foreach (double fraction in new[] { .25, .75 })
                {
                    double t = (index + fraction) / steps;
                    double size = .58 + .28 * (dock == 2 ? 1 : dock == 0 ? 1 - t : t);
                    var stride = IslandStride(dock, t, size);
                    var support = leftPlanted ? stride.Left : stride.Right;
                    var swing = leftPlanted ? stride.Right : stride.Left;
                    double position = Round(t * dx) + support.X * size;
                    double runway = support.Y + (swing.X - support.X) * (double)dy / dx;
                    if (stride.Crossing != Math.Sign(dx) || support.Y != stride.Floor ||
                        Math.Abs(position - (index + .5) * dx / steps) > .5 || runway - swing.Y < 3)
                        throw new InvalidOperationException("Sliding or missing step from island " + dock);
                }
            }

            for (int tick = 0; tick <= 96 * 4; tick++)
            {
                double beat = tick / 4.0;
                double travel = CrossingBeat(beat);
                bool expected = (beat > 16 && beat < 20) || (beat > 48 && beat < 52) || (beat > 80 && beat < 84);
                if (expected != (travel > 0 && travel < SplitDuration))
                    throw new InvalidOperationException("Unexpected transfer on beat " + beat);
            }

            var show = new Performance { Mode = PerformanceMode.Vocals, Skill = 6 };
            var group = new Roster { Count = 3 };
            for (int i = 0; i <= 216; i++) show.Rehearse(i / 24.0);
            Band.Bind(show, group);
            Draw(show, group.Idols[0]);
            double middle = SplitClock(show);
            if (Math.Abs(middle - 18) > .001 || islandWave != 0)
                throw new InvalidOperationException("Misplaced crossing or leaked wave");
            show.Update(9.1, new AudioFrame(), new MediaFrame { Available = true, Paused = true });
            show.Update(10.1, new AudioFrame(), new MediaFrame { Available = true, Paused = true });
            if (show.State != Act.Pause || SplitClock(show) != middle)
                throw new InvalidOperationException("Paused crossing advanced");

            // Compare the same cel at opposite ends of a wave. Changes must
            // reach above the shoulder and leave the other hand in place.
            var actor = Band.Shows[1];
            for (var role = PerformanceMode.Vocals; (int)role <= InstrumentModels.PartCount; role++)
            {
                actor.Follow(show, role, 0);
                islandWave = 1;
                islandSweep = -1;
                CapturePerformer(actor, group.Idols[1], 0);
                int[] before = (int[])performerCel.Clone();
                islandSweep = 1;
                CapturePerformer(actor, group.Idols[1], 0);
                islandWave = 0;
                int side = role == PerformanceMode.Vocals || role == PerformanceMode.Keytar ||
                    Performance.UsesHandedness(role) ? -1 : 1;
                int changed = 0;
                for (int y = 0; y < Above - 45; y++)
                for (int x = 10; x < 36; x++)
                {
                    int at = y * CelWidth + HalfWidth;
                    if (before[at + x * side] != performerCel[at + x * side]) changed++;
                    if (before[at - x * side] != performerCel[at - x * side])
                        throw new InvalidOperationException("Supporting arm moved for " + role);
                }
                if (changed < 20 || actor.Part != role)
                    throw new InvalidOperationException("Missing wave or assignment changed for " + role);
            }
        }
    }
}
