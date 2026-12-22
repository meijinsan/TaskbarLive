using System;
using System.Collections.Generic;

namespace Visualizer
{
    internal static class DanceStyleTests
    {
        public static void Run()
        {
            Levels();
            Automatic();
            PocketSteps();
            Lineup();
            ArmRelay();
            Silhouettes();
            Console.WriteLine("PASS  Thirteen dances, automatic phrasing, Prism unison and Cascade arm relay");
        }

        private static void Levels()
        {
            int[] levels = { 0, 0, 0, 1, 2, 1, 2, 3, 4, 5, 6, 2, 2, 3 };
            if (levels.Length != DanceStyles.Names.Length ||
                levels.Length != Enum.GetValues(typeof(DanceRoutine)).Length + 1)
                throw new InvalidOperationException("Dance list doesn't match the selector");
            var sound = new AudioFrame { Active = true, Bpm = 120, Energy = 0.1 };
            for (int skill = 0; skill <= 6; skill++)
            {
                var dance = new Choreography(27) { Skill = skill };
                dance.Start(sound);
                for (int style = -1; style <= levels.Length; style++)
                {
                    int required = style >= 0 && style < levels.Length ? levels[style] : int.MaxValue;
                    bool active = style > 0 && required <= skill;
                    var routine = active ? (DanceRoutine)(style - 1) : dance.Routine;
                    if (DanceStyles.Level(style) != required || dance.ForStyle(style) != routine)
                        throw new InvalidOperationException("Incorrect dance unlock at Performance " + skill);
                    if (!active && !dance.Pose(2, 0, style).Vocal().Equals(dance.Pose(2).Vocal()))
                        throw new InvalidOperationException("Locked dance still shows onstage");
                }
            }
        }

        private static void Automatic()
        {
            for (int skill = 0; skill <= 6; skill++)
            {
                int unlocked = 0;
                for (int i = 1; i < DanceStyles.Names.Length; i++)
                    if (DanceStyles.Level(i) <= skill) unlocked++;
                var seen = new HashSet<DanceRoutine>();
                var dance = new Choreography(59) { Skill = skill };
                // Even a constant quiet track with an uncertain beat should
                // visit every unlocked routine before any can repeat.
                var sound = new AudioFrame { Active = true, Bpm = 120, Beats = 37, Energy = .1 };
                dance.Start(sound);
                var previous = dance.Routine;
                var crouched = new bool[6];
                var first = new DanceRoutine[unlocked];
                bool reshuffled = false;
                for (int half = 0; half < 3 * unlocked * 64; half++)
                {
                    sound.Beats = 37 + half / 2.0;
                    dance.Update(sound, 0.25, false);
                    if ((dance.Routine != previous) != (half > 0 && half % 64 == 0))
                        throw new InvalidOperationException("Automatic dance changed off phrase");
                    if (DanceStyles.Level((int)dance.Routine + 1) > skill)
                        throw new InvalidOperationException("Automatic dance bypassed an unlock");
                    if (half % 64 == 0)
                    {
                        int slot = half / 64 % unlocked;
                        if (slot == 0) seen.Clear();
                        if (!seen.Add(dance.Routine)) throw new InvalidOperationException("Repeated dance before full pass");
                        if (half / 64 < unlocked) first[slot] = dance.Routine;
                        else reshuffled |= first[slot] != dance.Routine;
                    }
                    previous = dance.Routine;
                    if (half % 2 != 0) continue;
                    for (int i = 0; i < crouched.Length; i++)
                    {
                        var motion = dance.Pose(sound.Beats, i * 2).Vocal().Motion;
                        if (half > 0 && crouched[i] != (motion == DancePose.Move.Jump))
                            throw new InvalidOperationException("Off-beat partner interrupted a jump");
                        crouched[i] = motion == DancePose.Move.Crouch;
                    }
                }
                if (seen.Count != unlocked || (unlocked > 2 && !reshuffled))
                    throw new InvalidOperationException("Auto did not reshuffle all unlocked dances");
            }
        }

        private static void PocketSteps()
        {
            // The shuffle can open directly on Pocket Step. An eight-beat
            // offset must enter its second half, even on a gapless track.
            var opening = new Choreography(1) { Skill = 3 };
            var song = new AudioFrame { Active = true, Beats = 37, Bpm = 120 };
            for (int i = 0; i < DanceStyles.Names.Length && opening.Routine != DanceRoutine.PocketStep; i++)
                opening.Start(song);
            if (opening.Routine != DanceRoutine.PocketStep || opening.Pose(37, 8).Count != 8)
                throw new InvalidOperationException("Opening Pocket Step lost the member offset");

            // Two counts per beat. Check the sequence in order, independent
            // of the conductor's shuffle and changes to the backing track.
            var steps = new DancePose.Drawing[64];
            for (int i = 0; i < steps.Length; i++)
                steps[i] = DancePose.At(i / 4.0, DanceRoutine.PocketStep).Vocal();
            if (steps[0].Left >= steps[1].Left || steps[0].Right <= steps[1].Right ||
                steps[1].LeftToe <= steps[1].RightToe || steps[2].LeftToe >= steps[2].RightToe ||
                steps[7].Left <= steps[7].Right || steps[8].RightLift == 0 || steps[10].LeftLift == 0 ||
                steps[15].Right - steps[15].Left < 20 || steps[16].Right - steps[16].Left > 8)
                throw new InvalidOperationException("Missing two-foot swivels, cross or split");
            if (steps[38].RightLift < 10 || steps[38].Right < 10 || steps[39].RightLift >= 6 ||
                steps[40].RightLift < 10 || steps[40].Right > -20 || steps[42].RightLift < 10 ||
                steps[38].Left != steps[40].Left || steps[38].Left != steps[42].Left)
                throw new InvalidOperationException("Missing heel tuck, low pass or high kick");
            for (int i = 48; i <= 54; i += 2)
                if ((i < 52 ? steps[i].RightLift : steps[i].LeftLift) < 8 ||
                    (i < 54 && steps[i + 1].Left <= steps[i + 1].Right))
                    throw new InvalidOperationException("Lost a double flick or its crossing step");
            if (steps[60].Microphone != DancePose.Mic.Open || steps[60].RightLift < 8 ||
                steps[61].HandY <= steps[60].HandY || steps[61].HandY >= steps[62].HandY ||
                steps[62].Microphone != DancePose.Mic.Clasp || steps[62].Left <= steps[62].Right ||
                !steps[0].Equals(DancePose.At(16, DanceRoutine.PocketStep).Vocal()))
                throw new InvalidOperationException("Pocket Step missed its finish or 16-beat loop");

            // Include the half-beat pickup and staggered dancers on both sides
            // of the first automatic Pocket Step passage.
            foreach (int offset in new[] { 0, 2, 4, 6, 8, 10 })
            {
                var dance = new Choreography(7) { Skill = 3 };
                var sound = new AudioFrame { Active = true, Bpm = 120, Energy = .58, BeatConfidence = 1 };
                dance.Start(sound);
                var previous = dance.Pose(0, offset);
                int entry = -1;
                for (int i = 1; i < 16 * 32 * DanceStyles.Names.Length; i++)
                {
                    sound.Beats = i / 16.0;
                    dance.Update(sound, 1.0 / 32, false);
                    if (entry < 0 && dance.Routine == DanceRoutine.PocketStep) entry = (int)sound.Beats;
                    var pose = dance.Pose(sound.Beats, offset);
                    double local = sound.Beats - ((8 - (offset & 7)) & 7) - entry;
                    if (entry >= 0 && local >= 33) break;
                    if (pose.PocketStep != (entry >= 0 && local >= 0 && local < 32))
                        throw new InvalidOperationException("Pocket Step interrupted an offset phrase");
                    if (i % 4 == 0)
                    {
                        var pinned = dance.Pose(sound.Beats, offset, (int)DanceRoutine.PocketStep + 1);
                        if (!pinned.Vocal().Equals(steps[(i / 4 + offset * 4) % 64]) ||
                            (pose.PocketStep && local < 31.75 && !pose.Vocal().Equals(steps[(int)(local * 4) % 64])))
                            throw new InvalidOperationException("Shuffled or skipped a Pocket Step count");
                    }
                    if (pose.PocketStep || previous.PocketStep)
                    {
                        var a = previous.Vocal();
                        var b = pose.Vocal();
                        if ((a.Left != b.Left && a.LeftLift == 0 && b.LeftLift == 0) ||
                            (a.Right != b.Right && a.RightLift == 0 && b.RightLift == 0))
                            throw new InvalidOperationException("Sliding Pocket Step boot at " + local);
                        // Every quarter beat has support except halfway
                        // through the final hop out of the crossed stance.
                        int hop = Math.Min(b.LeftLift, b.RightLift);
                        if (hop > 3 || (hop > 0 && (b.Motion != DancePose.Move.Hop ||
                            (i % 4 == 0 && local != 31.75))))
                            throw new InvalidOperationException("Pocket Step missed a landing at " + local);
                        if (pose.PocketStep != previous.PocketStep)
                        {
                            var mic = pose.Microphone();
                            var last = previous.Microphone();
                            if (Math.Abs(a.HandX - b.HandX) > 3 || Math.Abs(a.HandY - b.HandY) > 3 ||
                                Math.Abs(mic.X - last.X) > 3 || Math.Abs(mic.Y - last.Y) > 3 ||
                                Math.Abs(a.Hip - b.Hip) > 2)
                                throw new InvalidOperationException("Pocket Step snapped across a phrase boundary");
                        }
                    }
                    previous = pose;
                }
                if (entry <= 0) throw new InvalidOperationException("Missing automatic Pocket Step transition");
            }

            // Switching into and back out of the solo can bypass the normal
            // eight-count pickup. Both joints should retain the last drawing.
            var show = new Performance(choreographySeed: 6) { Skill = 3, Mode = PerformanceMode.Vocals,
                DanceStyle = (int)DanceRoutine.PocketStep + 1 };
            var band = new Lineup();
            var group = new Roster();
            group.Idols[0].Dance = show.DanceStyle;
            for (int i = 0; i <= 25 * 16; i++)
            {
                double beat = i / 16.0;
                show.Update(beat / 2, new AudioFrame { Active = true, Bpm = 120, Beats = beat,
                    Energy = .58, BeatConfidence = 1 }, MediaFrame.Empty);
                band.Bind(show, group);
                show.Joints.Begin(show);
                int target = show.DanceSolo ? 20 : 0;
                int x = target, y = -target;
                show.Joints.Place(Joint.MicHand, ref x, ref y);
                int knee = show.Joints.Value(Joint.LeftKnee, target);
                if (x != knee || y != -x || (beat == 16 && x != 0) || (beat == 24 && x != 20) ||
                    ((beat == 16.25 || beat == 24.25) && (x <= 0 || x >= 20)) ||
                    ((beat == 16.5 || beat == 24.5) && x != target))
                    throw new InvalidOperationException("Pocket Step solo failed to blend on beat " + beat);
            }
        }

        private static void Lineup()
        {
            var lead = new Performance(choreographySeed: 41) { Mode = PerformanceMode.Vocals, Skill = 6 };
            var band = new Lineup();
            var group = new Roster { Count = 5 };
            int[] styles = { 5, 5, 9, 10, 10 };
            for (int id = 0; id < styles.Length; id++) group.Idols[id].Dance = styles[id];
            group.Sync[3] = false;
            group.Roles[4] = PerformanceMode.Drums;
            var sound = new AudioFrame { Active = true, Bpm = 120, Energy = 0.6, BeatConfidence = 1 };
            int solos = 0;
            for (int beat = 0; beat < 96; beat++)
            {
                if (beat == 40) Array.Reverse(group.Order);
                sound.Beats = beat;
                lead.Update(beat * 0.5, sound, MediaFrame.Empty);
                band.Bind(lead, group);
                foreach (var show in band.Shows)
                {
                    int id = show.MemberId;
                    if (show.DanceStyle != styles[id]) throw new InvalidOperationException("Dance changed with formation");
                    if (id == 4)
                    {
                        if (!show.PlayingInstrument || show.Routine == DanceRoutine.Rock)
                            throw new InvalidOperationException("Dance choice overrode instrument");
                        continue;
                    }
                    if (show.Routine != (DanceRoutine)(styles[id] - 1))
                        throw new InvalidOperationException("Follower lost dance choice");
                    if (show.DanceSolo) { solos++; continue; }
                    if (show.Pose.Count % 8 != (beat + show.PhraseOffset) % 8)
                        throw new InvalidOperationException("Performer fell out of time");
                    if (id == 1 && !lead.DanceSolo && !show.Pose.Vocal().Equals(lead.Pose.Vocal()))
                        throw new InvalidOperationException("Matching dancers fell out of sync");
                }
            }
            if (solos == 0) throw new InvalidOperationException("Selected dance suppressed footwork solos");
        }

        private static void ArmRelay()
        {
            var group = new Roster { Count = 5, Order = new[] { 2, 4, 0, 3, 1 } };
            var lead = new Performance(choreographySeed: 29) { Skill = 2, Mode = PerformanceMode.Vocals };
            var band = new Lineup();
            var audio = new AudioFrame { Active = true, Bpm = 120, Energy = .5 };
            foreach (var star in group.Idols) star.Dance = (int)DanceRoutine.Prism + 1;
            for (int i = 0; i < 8; i++)
            {
                audio.Beats = i + .3;
                lead.Update(audio.Beats / 2, audio, MediaFrame.Empty);
                band.Bind(lead, group);
                foreach (var show in band.Shows)
                    if (!show.DanceHeadset || !show.Pose.Vocal().Equals(lead.Pose.Vocal()) ||
                        !show.Pose.OpenHand().Equals(lead.Pose.OpenHand()))
                        throw new InvalidOperationException("Prism hand shapes fell out of sync");
            }
            foreach (var star in group.Idols) star.Dance = (int)DanceRoutine.Cascade + 1;
            var sequence = new DancePose[8];
            bool changed = false;
            for (int count = 0; count < 8; count++)
            {
                audio.Beats = 8.3 + count;
                lead.Update(audio.Beats / 2, audio, MediaFrame.Empty);
                band.Bind(lead, group);
                sequence[count] = band.Shows[0].Pose;
                var now = sequence[count].Vocal();
                for (int slot = 1; slot < 5; slot++)
                {
                    var pose = band.Shows[slot].Pose;
                    var expected = sequence[count == 7 ? 7 : Math.Max(0, count - slot)];
                    var d = pose.Vocal();
                    if (d.Hip != now.Hip || d.Left != now.Left || d.Right != now.Right ||
                        d.LeftLift != now.LeftLift || d.RightLift != now.RightLift ||
                        d.HandX != expected.Vocal().HandX || d.HandY != expected.Vocal().HandY ||
                        !pose.OpenHand().Equals(expected.OpenHand()))
                        throw new InvalidOperationException("Cascade lost unison feet or staggered arms");
                    changed |= d.HandX != now.HandX || d.HandY != now.HandY;
                }
            }
            if (!changed) throw new InvalidOperationException("No visible arm relay");
            group.Sync[4] = false;
            group.Roles[2] = PerformanceMode.Bass;
            group.Idols[3].Dance = (int)DanceRoutine.Pop + 1;
            band.Bind(lead, group);
            if (lead.RelayOrder != 0 || band.Shows[4].RelayOrder != 1 || band.Shows[0].DanceHeadset ||
                band.Shows[1].RelayOrder != 0 || band.Shows[1].PhraseOffset == 0)
                throw new InvalidOperationException("Independent or instrumental part counted in arm relay");
            Array.Reverse(group.Order);
            band.Bind(lead, group);
            if (lead.RelayOrder != 1 || band.Shows[0].RelayOrder != 0)
                throw new InvalidOperationException("Cascade ignored the new formation");
        }

        private static void Silhouettes()
        {
            var star = new Idol();
            var dances = new HashSet<int>();
            var phases = new[] { 0, 0.3, 0.6, 0.9 };
            using (var stage = new Stage())
            for (int style = 1; style < DanceStyles.Names.Length; style++)
            {
                var show = new Performance(choreographySeed: 25) {
                    Skill = 6, Mode = PerformanceMode.Vocals, DanceStyle = style };
                var sound = new AudioFrame { Active = true, Bpm = 120, Energy = 0.4 };
                show.Update(0, sound, MediaFrame.Empty);
                show.Update(show.ArrivalLength, sound, MediaFrame.Empty);
                var poses = new HashSet<int>();
                int signature = 0;
                for (int i = 0; i < 128; i++)
                {
                    sound.Beats = i / 4 + phases[i % 4];
                    show.Update(show.ArrivalLength + sound.Beats / 2, sound, MediaFrame.Empty);
                    int hash = stage.DancerHash(show, star);
                    poses.Add(hash);
                    signature = unchecked(signature * 31 + hash);
                }
                if (!show.Singing || poses.Count < 32 || !dances.Add(signature))
                    throw new InvalidOperationException("Missing dance silhouette in " + DanceStyles.Names[style]);
            }
        }
    }
}
