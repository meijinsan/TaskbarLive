using System;

namespace Visualizer
{
    internal static class IslandWaveTests
    {
        public static void Run()
        {
            using (var stage = new Stage { Venue = SpecialStages.Islands, Band = new Lineup() })
                stage.CheckIslandWaves();
            Console.WriteLine("PASS  Three Islands crossing cadence, paused decks and wave gestures for every part");
        }
    }

    internal sealed partial class Stage
    {
        internal void CheckIslandWaves()
        {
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
                int side = role == PerformanceMode.Vocals || role == PerformanceMode.Keytar ? -1 : 1;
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
