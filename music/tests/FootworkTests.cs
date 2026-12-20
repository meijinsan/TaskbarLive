using System;
using System.Collections.Generic;

namespace Visualizer
{
    internal static class FootworkTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Dance solo: " + message);
        }

        private static AudioFrame Music(double beat, int bpm)
        {
            return new AudioFrame { Active = true, Beats = beat, Energy = 0.55, Bpm = bpm,
                Vocals = 1, BeatConfidence = 1, Mid = 0.7 };
        }

        public static void Run()
        {
            foreach (int bpm in new[] { 72, 120, 192 }) Turns(bpm);
            Transitions();
            Footfalls(true);
            Footfalls(false);
            Console.WriteLine("PASS  Three dance solos, half-beat landings, member rotation, pauses and track changes");
        }

        private static void Turns(int bpm)
        {
            var lead = new Performance { Mode = PerformanceMode.Guitar, Skill = 6 };
            var group = new Roster { Count = 5 };
            group.Roles[0] = lead.Mode;
            group.Roles[3] = PerformanceMode.Drums;
            group.Sync[2] = false;
            var band = new Lineup();
            int[] dancers = { 1, 2, 4 };
            int[] hits = new int[4];
            for (int frame = 0; ; frame++)
            {
                double seconds = frame / 30.0, beat = seconds * bpm / 60;
                if (beat >= 121) break;
                if (frame == 19 * 1800 / bpm) Array.Reverse(group.Order);
                lead.Update(seconds, Music(37 + beat, bpm), MediaFrame.Empty);
                band.Bind(lead, group);
                int pass = (int)beat / 32;
                bool active = beat % 32 >= 16 && beat % 32 < 24;
                int solos = 0;
                foreach (var member in band.Shows)
                {
                    if (member.DanceSolo || member.Soloing) solos++;
                    Check(member.DanceSolo == (active && member.MemberId == dancers[pass % 3]), "wrong dancer");
                    if (!member.DanceSolo) continue;
                    Check(member.Singing && member.StrokeRate == 1, "singing or tempo changed");
                    Check(member.Solos.DancePattern == (pass == 3 ? 1 : pass), "same move every round");
                    var pose = member.Pose;
                    if (pose.FootHit(true) || pose.FootHit(false)) hits[pass] |= 1 << pose.Count;
                }
                Check(solos <= 1, "two solos at once");
            }
            for (int pass = 0; pass < hits.Length; pass++)
            {
                int expected = 0;
                for (int i = 0; i < 16; i++)
                {
                    var pose = DancePose.Footwork(pass == 3 ? 1 : pass, i / 2.0);
                    if (pose.FootHit(true) || pose.FootHit(false)) expected |= 1 << i;
                }
                Check(expected == hits[pass] && (expected & 0x8001) != 0, "lost contacts at " + bpm);
            }
        }

        private static void Footfalls(bool sync)
        {
            var group = new Roster { Count = sync ? 1 : 2 };
            group.Sync[0] = sync;
            group.Roles[0] = PerformanceMode.Vocals;
            group.Roles[1] = PerformanceMode.Bass;
            var show = new Performance { Mode = group.Roles[0], Skill = sync ? 0 : 6 };
            var band = new Lineup();
            var signatures = new HashSet<int>();
            double[] phases = { 0, 0.4, 0.65, 0.89 };
            show.Update(0, Music(0, 120), MediaFrame.Empty);
            using (var stage = new Stage())
            for (int run = 0; run < 3; run++)
            {
                int signature = 0;
                DancePose.Drawing previous = new DancePose.Drawing();
                for (int i = -1; i <= 64; i++)
                {
                    double beat = 16 + run * 32 + (i < 0 ? -0.07 : (i / 4 + phases[i % 4]) / 2.0);
                    show.Update(beat / 2, Music(beat, 120), MediaFrame.Empty);
                    band.Bind(show, group);
                    var pose = show.Pose;
                    var d = pose.Vocal();
                    if (i >= 0)
                    {
                        Check(previous.Left == d.Left || previous.LeftLift > 0 || d.LeftLift > 0, "left boot slid");
                        Check(previous.Right == d.Right || previous.RightLift > 0 || d.RightLift > 0, "right boot slid");
                    }
                    previous = d;
                    if (i == -1 || i == 64) { Check(!show.DanceSolo, "late or early solo"); continue; }
                    Check(show.DanceSolo && pose.Count == i / 4 && pose.Frame == i % 4, "solo timing");
                    Check(!(pose.FootHit(true) && d.LeftLift > 0 || pose.FootHit(false) && d.RightLift > 0),
                        "light on a lifted foot");
                    if (run == 0 && i == 8) Check(d.Left > d.Right, "missing crossover");
                    if (run == 1 && i == 8) Check(pose.HeelDig, "missing heel dig");
                    if (run == 2 && i == 52) Check(d.Dip < 0 && d.LeftLift > 0 && d.RightLift > 0, "missing tuck");
                    signature = unchecked(signature * 31 + stage.DancerHash(show, group.Idols[0]));
                }
                Check(signatures.Add(signature), "duplicate solo");
            }
        }

        private static void Transitions()
        {
            var group = new Roster();
            var show = new Performance { Mode = PerformanceMode.Vocals };
            var band = new Lineup();
            var media = new MediaFrame { Available = true, Playing = true, Title = "One" };
            show.Update(0, Music(0, 120), media);
            show.Update(8, Music(16, 120), media);
            band.Bind(show, group);
            Check(show.DanceSolo, "no debut solo");
            media.Playing = false;
            media.Paused = true;
            show.Update(9, new AudioFrame { Beats = 16 }, media);
            Check(!show.DanceSolo, "danced during pause");
            media.Playing = true;
            media.Paused = false;
            show.Update(10, Music(17, 120), media);
            Check(show.DanceSolo, "missed resume");
            media.Title = "Two";
            show.Update(11, Music(19, 120), media);
            band.Bind(show, group);
            Check(!show.DanceSolo, "solo survived a track change");
            show.Update(19, Music(35, 120), media);
            band.Bind(show, group);
            Check(show.DanceSolo && show.Solos.DancePattern == 0, "new song didn't restart the sequence");
        }
    }
}
