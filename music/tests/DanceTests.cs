using System;
using System.Collections.Generic;

namespace Visualizer
{
    // Mask out everything except the performer so moving lights cannot
    // count as a pose change or invalidate a held drawing.
    internal sealed partial class Stage
    {
        internal int DancerHash(Performance show, Idol star)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Dancer(show, star);
            int hash = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i] == 0) continue;
                if (Math.Abs(i % W - Center) > 60 || i / W < 24 || i / W > Deck + 2)
                    throw new InvalidOperationException("Idol outside the live preview for " + show.Part +
                        " on beat " + show.Sound.Beats + " at " + (i % W - Center) + "," + i / W);
                hash = unchecked((hash * 31 + i) * 31 + pixels[i]);
            }
            return hash;
        }
    }

    internal static class DanceTests
    {
        public static void Run()
        {
            Selection();
            Transitions();
            Variations();
            DanceStyleTests.Run();
            Energy();
            Rehearsal();
            PlayingPoseTests.Run();
            FootworkTests.Run();
            var star = new Idol();
            var dances = new HashSet<int>();
            using (var stage = new Stage())
            for (var routine = DanceRoutine.Sway; routine <= DanceRoutine.Rally; routine++)
            for (var mode = PerformanceMode.Vocals; (int)mode <= InstrumentModels.PartCount; mode++)
            {
                var show = new Performance { Mode = mode, Skill = 6, DanceStyle = (int)routine + 1 };
                var sound = new AudioFrame { Active = true, Bpm = 120, Mid = 0.72, Vocals = 1,
                    Energy = new[] { 0.1, 0.4, 0.6, 0.9 }[(int)routine] };
                show.Update(0, sound, MediaFrame.Empty);
                show.Update(show.ArrivalLength, sound, MediaFrame.Empty);
                show.Update(show.ArrivalLength + 0.2, sound, MediaFrame.Empty);
                var poses = new HashSet<int>();
                int signature = 0, turns = 0, jumps = 0;
                var previous = DancePose.At(31.9, routine).Vocal();
                for (int count = 0; count < 32; count++)
                {
                    int last = -1, held = 0, lastStroke = -1;
                    // Freeze the blink timer and vocal envelope. Only the
                    // fraction of a musical beat changes between samples.
                    foreach (double phase in new[] { 0, 0.04, 0.20, 0.30, 0.53, 0.60, 0.76, 0.83, 0.98 })
                    {
                        sound.Beats = count + phase;
                        show.Update(show.ArrivalLength + 0.8 + count / 2.0, sound, MediaFrame.Empty);
                        var pose = show.Pose;
                        var playing = show.Stroke;
                        int stroke = show.FastPart ? playing.Count * 4 + playing.Frame : 0;
                        int hash = stage.DancerHash(show, star);
                        signature = unchecked(signature * 31 + hash);
                        if (pose.Frame == last && stroke == lastStroke && held != hash)
                            throw new InvalidOperationException("Pose drift in " + mode);
                        if (pose.Frame != last + 1 && pose.Frame != last)
                            throw new InvalidOperationException("Skipped a drawing");
                        held = hash;
                        last = pose.Frame;
                        lastStroke = stroke;
                        poses.Add(hash);
                        var key = pose.Vocal();
                        if (phase == 0 && pose.Back) turns++;
                        if (phase == 0 && key.Motion == DancePose.Move.Jump) jumps++;
                        bool airborne = key.Motion == DancePose.Move.Crouch && pose.Frame == 3 ||
                            key.Motion == DancePose.Move.Jump && pose.Frame != 3;
                        if (airborne != (key.LeftLift > 0 && key.RightLift > 0))
                            throw new InvalidOperationException(routine + " lost support on beat " + count);
                        if ((previous.LeftLift == 0 && key.LeftLift == 0 && previous.Left != key.Left) ||
                            (previous.RightLift == 0 && key.RightLift == 0 && previous.Right != key.Right))
                            throw new InvalidOperationException(routine + " slid a planted boot on beat " + count);
                        previous = key;
                    }
                }
                if (poses.Count < 12 || !show.Singing || show.Part != mode || show.Routine != routine)
                    throw new InvalidOperationException("Missing poses or vocals in " + mode);
                if (mode == PerformanceMode.Vocals && (!dances.Add(signature) ||
                    turns != (routine == DanceRoutine.Twirl ? 2 : 0) ||
                    jumps != (routine == DanceRoutine.Rally ? 2 : routine == DanceRoutine.Pop ? 1 : 0)))
                    throw new InvalidOperationException("Missing signature move in " + routine);
            }
            Console.WriteLine("PASS  Tempo and energy, eight-count changes, original four dances and instrument timing");
        }

        private static void Transitions()
        {
            foreach (DanceRoutine from in Enum.GetValues(typeof(DanceRoutine)))
            foreach (DanceRoutine to in Enum.GetValues(typeof(DanceRoutine)))
            for (int beat = 7; beat < 32; beat += 8)
            {
                if (from == to) continue;
                var first = DancePose.At(0, to).Vocal();
                // Pocket Step uses the last half beat to uncross and land.
                if (from == DanceRoutine.PocketStep)
                {
                    var last = DancePose.At(beat + .5, from).Vocal();
                    for (int i = 8; i < 16; i++)
                    {
                        var step = DancePose.At(beat + i / 16.0, from, to).Vocal();
                        if ((i == 8 && !step.Equals(last)) ||
                            (last.LeftLift == 0 && step.LeftLift == 0 && last.Left != step.Left) ||
                            (last.RightLift == 0 && step.RightLift == 0 && last.Right != step.Right) ||
                            Math.Abs(step.HandX - last.HandX) > 6 || Math.Abs(step.HandY - last.HandY) > 6)
                            throw new InvalidOperationException("Pocket Step snapped on the way to " + to);
                        last = step;
                    }
                }
                var phases = from == DanceRoutine.PocketStep ?
                    new[] { 0.9, 0.9375, 0.99 } : new[] { 0.3, 0.6, 0.9 };
                foreach (double phase in phases)
                {
                    var pickup = DancePose.At(beat + phase, from, to).Vocal();
                    if (pickup.LeftLift != 0 || pickup.RightLift != 0 ||
                        pickup.Left != first.Left || pickup.Right != first.Right)
                        throw new InvalidOperationException("Lost footing from " + from + " to " + to);
                }
            }
        }

        private static void Variations()
        {
            var band = new Lineup();
            var group = new Roster { Count = 2 };
            var lead = new Performance { Mode = PerformanceMode.Vocals, Skill = 2 };
            var sound = new AudioFrame { Active = true, Bpm = 120 };
            var phases = new[] { 0, 0.35, 0.65, 0.9 };
            foreach (DanceRoutine routine in Enum.GetValues(typeof(DanceRoutine)))
            {
                sound.Energy = new[] { 0.1, 0.4, 0.6, 0.9 }[(int)routine % 4];
                sound.Beats = 0;
                var dance = new Choreography(391 + (int)routine) { Skill = 6 };
                int style = (int)routine + 1;
                dance.Start(sound);
                var phrases = new HashSet<int>();
                bool pocket = routine == DanceRoutine.PocketStep;
                int samples = pocket ? 16 : 4;
                var previous = DancePose.At(pocket ? 31.9375 : 31.2, routine).Vocal();
                int signature = 0, last = 0;
                for (int i = 0; i < 32 * 16 * samples; i++)
                {
                    double beat = pocket ? i / 16.0 : i / 4 + phases[i % 4];
                    sound.Beats = beat;
                    dance.Update(sound, 0.5 / samples, false);
                    var key = dance.Pose(beat, 0, style).Vocal();
                    if (!key.Equals(dance.Pose(beat, 0, style).Vocal()))
                        throw new InvalidOperationException("Randomness advanced during repaint");
                    if ((previous.LeftLift == 0 && key.LeftLift == 0 && previous.Left != key.Left) ||
                        (previous.RightLift == 0 && key.RightLift == 0 && previous.Right != key.Right))
                        throw new InvalidOperationException("Shuffled phrase slid a planted foot in " + routine);
                    bool airborne = pocket && key.Motion == DancePose.Move.Hop ||
                        key.Motion == DancePose.Move.Crouch && i % 4 == 3 ||
                        key.Motion == DancePose.Move.Jump && i % 4 != 3;
                    if (airborne != (key.LeftLift > 0 && key.RightLift > 0))
                        throw new InvalidOperationException("Shuffled phrase lost its footing in " + routine);
                    previous = key;
                    if (i % samples != 0) continue;
                    signature = unchecked(signature * 31 + key.HandX * 41 + key.HandY + key.Hip * 983);
                    if (i / samples % 8 == 7)
                    {
                        if (last == signature) throw new InvalidOperationException("Repeated eight-count");
                        phrases.Add(signature);
                        last = signature;
                        signature = 0;
                    }
                }
                if (phrases.Count != (pocket ? 2 : 8))
                    throw new InvalidOperationException("Missing variations for " + routine);
            }

            for (int i = 0; i < 160; i++)
            {
                sound.Beats = i;
                lead.Update(i * 0.5, sound, MediaFrame.Empty);
                band.Bind(lead, group);
                var other = band.Shows[1];
                if (lead.DanceSolo || other.DanceSolo) continue;
                // Cascade deliberately delays the second member's arms.
                var a = lead.Pose.Vocal();
                var b = other.Pose.Vocal();
                if (lead.Routine != other.Routine || a.Left != b.Left || a.Right != b.Right ||
                    (lead.Routine != DanceRoutine.Cascade && !a.Equals(b)))
                    throw new InvalidOperationException("Synchronized members chose different moves");
            }
            // The lead's style change can fall in the middle of an offset jump.
            var energy = new[] { 0.1, 0.93, 0.4, 0.6 };
            foreach (int offset in new[] { 0, 2, 4, 6, 8, 10 })
            {
                var dance = new Choreography(2);
                sound.Energy = energy[0];
                sound.Beats = 0;
                dance.Start(sound);
                bool crouched = false;
                for (int beat = 0; beat < 96; beat++)
                {
                    sound.Beats = beat;
                    sound.Energy = energy[(beat + 6) / 8 % 4];
                    dance.Update(sound, 0.5, false);
                    var motion = dance.Pose(beat, offset).Vocal().Motion;
                    if (beat > 0 && crouched != (motion == DancePose.Move.Jump))
                        throw new InvalidOperationException("Interrupted takeoff at offset " + offset);
                    crouched = motion == DancePose.Move.Crouch;
                }
            }
            Console.WriteLine("PASS  Dance phrases, stable repaints, grounded transitions and group sync");
        }

        private static void Selection()
        {
            // Instrumental accompaniment still follows tempo and energy.
            var show = new Performance { Mode = PerformanceMode.Guitar, Skill = 2 };
            // A nonzero starting beat models another song on the same audio clock.
            var sound = new AudioFrame { Active = true, Bpm = 120, Energy = 0.40 };
            for (int i = 0; i < 40 * 15; i++)
            {
                double beat = i / 15.0;
                sound.Beats = 53 + beat;
                // A single transient and a borderline passage must not switch.
                sound.Energy = i == 110 ? 1 : beat < 8 ? 0.4 : beat < 16 ? 0.5 :
                    beat < 24 ? 0.9 : beat < 32 ? 0.08 : 0.6;
                show.Update(i / 30.0, sound, MediaFrame.Empty);
                var expected = beat < 24 ? DanceRoutine.Pop : beat < 32 ? DanceRoutine.Rally : DanceRoutine.Sway;
                if (show.Routine != expected || show.Sound.Beats != sound.Beats || show.Pose.Count % 8 != (int)sound.Beats % 8)
                    throw new InvalidOperationException("Accompaniment changed off the eight-count at " + beat);
            }
            // Identical band activity at three different tempos.
            foreach (int bpm in new[] { 80, 120, 160 })
            {
                var dance = new Choreography();
                dance.Start(new AudioFrame { Active = true, Bpm = bpm, Energy = 0.62 });
                if (dance.Accompaniment != (bpm == 160 ? DanceRoutine.Rally : DanceRoutine.Twirl))
                    throw new InvalidOperationException("Tempo ignored at " + bpm);
                dance.Start(new AudioFrame { Active = true, Bpm = bpm, Energy = 0.07 });
                if (dance.Accompaniment != DanceRoutine.Sway) throw new InvalidOperationException("New song retained the old accompaniment");
            }
        }

        private static void Energy()
        {
            // Same tempo, same master gain. Change only the arrangement.
            const int rate = 16000;
            foreach (double gain in new[] { 1.0, 0.2 })
            {
                var analyzer = new AudioAnalyzer(rate);
                var show = new Performance { Mode = PerformanceMode.Guitar, Skill = 2 };
                for (int i = 0; i < rate * 32; i++)
                {
                    double t = i / (double)rate, age = t % 0.5;
                    double note = 0.14 * Math.Sin(2 * Math.PI * 440 * t);
                    if (t >= 8 && t < 20)
                        note = 0.35 * Math.Sin(2 * Math.PI * 65 * t) * Math.Exp(-20 * age) +
                            0.13 * Math.Sin(2 * Math.PI * 5200 * t) * Math.Exp(-40 * (age % 0.125)) + 0.25 * note;
                    analyzer.Push((float)(gain * note));
                    if (i % 640 != 639) continue;
                    var sound = analyzer.Read();
                    show.Update(t, sound, MediaFrame.Empty);
                    if (t > 5 && t < 8 || t > 29)
                    {
                        if (show.Routine != DanceRoutine.Sway)
                            throw new InvalidOperationException("Loud held note read as high energy");
                    }
                    if (t > 17 && t < 20 && show.Routine < DanceRoutine.Twirl)
                        throw new InvalidOperationException("Missed percussion at gain " + gain);
                }
                analyzer.ResetTempo();
                if (analyzer.Read().Energy != 0) throw new InvalidOperationException("Energy survived track change");
            }
        }

        private static void Rehearsal()
        {
            var show = new Performance { Mode = PerformanceMode.Vocals, Skill = 2 };
            show.Rehearse(0);
            var opening = show.Routine;
            for (int i = 0; i <= 28 * 30; i++)
            {
                show.Rehearse(i / 30.0);
                if (i >= show.ArrivalLength * 30 && i < 480 && (!show.Dancing || show.Routine != opening))
                    throw new InvalidOperationException("Rehearsal cut a dance short at " + i);
            }
            if (show.State != Act.Empty) throw new InvalidOperationException("Rehearsal did not leave the stage");
        }
    }
}
