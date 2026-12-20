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
            Lineup();
            ArmRelay();
            Silhouettes();
            Console.WriteLine("PASS  Twelve dances, automatic phrasing, Prism unison and Cascade arm relay");
        }

        private static void Levels()
        {
            int[] levels = { 0, 0, 0, 1, 2, 1, 2, 3, 4, 5, 6, 2, 2 };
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
                    var routine = active ? (DanceRoutine)(style - 1) : DanceRoutine.Sway;
                    if (DanceStyles.Level(style) != required || dance.ForStyle(style) != routine)
                        throw new InvalidOperationException("Incorrect dance unlock at Performance " + skill);
                    if (!active && !dance.Pose(2, 0, style).Vocal().Equals(dance.Pose(2).Vocal()))
                        throw new InvalidOperationException("Locked dance still shows onstage");
                }
            }
        }

        private static void Automatic()
        {
            var seen = new HashSet<DanceRoutine>();
            double[] energies = { 0.1, 0.4, 0.6, 0.9 };
            for (int skill = 0; skill <= 6; skill++)
            for (int band = 0; band < energies.Length; band++)
            {
                var dance = new Choreography(59) { Skill = skill };
                var sound = new AudioFrame { Active = true, Bpm = 120, BeatConfidence = 1,
                    Beats = 37, Energy = energies[band] };
                dance.Start(sound);
                var previous = (DanceRoutine)Math.Min(skill + 1, band);
                var crouched = new bool[6];
                for (int half = 0; half < 256; half++)
                {
                    sound.Beats = 37 + half / 2.0;
                    dance.Update(sound, 0.25, false);
                    if (dance.Routine != previous && (half < 64 || half % 16 != 0))
                        throw new InvalidOperationException("Automatic dance changed off phrase");
                    if (DanceStyles.Level((int)dance.Routine + 1) > skill)
                        throw new InvalidOperationException("Automatic dance bypassed an unlock");
                    previous = dance.Routine;
                    if (skill == 6) seen.Add(dance.Routine);
                    if (half % 2 != 0) continue;
                    for (int i = 0; i < crouched.Length; i++)
                    {
                        var motion = dance.Pose(sound.Beats, i * 2).Vocal().Motion;
                        if (half > 0 && crouched[i] != (motion == DancePose.Move.Jump))
                            throw new InvalidOperationException("Off-beat partner interrupted a jump");
                        crouched[i] = motion == DancePose.Move.Crouch;
                    }
                }
            }
            if (seen.Count != DanceStyles.Names.Length - 1)
                throw new InvalidOperationException("Some unlocked dances never played on Auto");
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
