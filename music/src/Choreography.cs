using System;

namespace Visualizer
{
    internal enum DanceRoutine { Sway, Pop, Twirl, Rally, Sweet, Waltz, Locking, House, Cheer, Rock, Prism, Cascade }

    // The saved selection reserves zero for the automatic music response.
    // Routine numbers are indexes into the choreography, not energy levels.
    internal static class DanceStyles
    {
        public static readonly string[] Names = { "Auto", "Sway", "Pop", "Twirl", "Rally",
            "Sweet", "Waltz", "Locking", "House", "Cheer", "Rock", "Prism", "Cascade" };
        private static readonly int[] Levels = { 0, 0, 0, 1, 2, 1, 2, 3, 4, 5, 6, 2, 2 };
        public static int Level(int index)
        {
            return (uint)index < Levels.Length ? Levels[index] : int.MaxValue;
        }
    }

    internal sealed class Choreography
    {
        public DanceRoutine Routine { get; private set; }
        public int Skill = 2;
        private DanceRoutine previous, next;
        private int origin, start, boundary;
        private double drive;
        private bool prepared;
        // Prepare an extra block for pickup drawings and offset members.
        // Reading a pose (including a repaint) never consumes randomness.
        private readonly int[] phrases = new int[8];
        private readonly Random random;
        private int block;

        public Choreography(int? seed = null)
        {
            random = new Random(seed ?? Guid.NewGuid().GetHashCode());
        }

        private void Shuffle(int at)
        {
            // Give each of the four phrases one turn. Avoid repeating a
            // phrase at the seam or in its previous spot in the next pass.
            bool repeat;
            do
            {
                for (int i = 0; i < 4; i++)
                {
                    int j = at + random.Next(i + 1);
                    phrases[at + i] = phrases[j];
                    phrases[j] = i;
                }
                repeat = at > 0 && phrases[at] == phrases[at - 1] % 4;
                for (int i = 0; at > 0 && i < 4; i++)
                    repeat |= phrases[at + i] == phrases[i] % 4;
            } while (repeat);
            // Each phrase has a second arrangement with a different set
            // of gestures. Keep turns and takeoffs inside their own eight.
            for (int i = at; i < at + 4; i++) phrases[i] += 4 * random.Next(2);
        }

        public void Start(AudioFrame sound)
        {
            origin = start = (int)Math.Floor(sound.Beats);
            block = start;
            Shuffle(0);
            Shuffle(4);
            boundary = start + 8;
            prepared = false;
            drive = Intensity(sound);
            previous = Routine = next = Range(false);
        }

        private static double Intensity(AudioFrame sound)
        {
            // A quicker beat brings in livelier steps a little earlier. An
            // unconfirmed 120 BPM clock adds nothing to a quiet arrangement.
            return sound.Energy + Math.Max(-0.10, Math.Min(0.12, (sound.Bpm - 120) * 0.003));
        }

        private static DanceRoutine Family(DanceRoutine routine)
        {
            switch (routine)
            {
                case DanceRoutine.Waltz: return DanceRoutine.Sway;
                case DanceRoutine.Sweet:
                case DanceRoutine.Prism:
                case DanceRoutine.Locking: return DanceRoutine.Pop;
                case DanceRoutine.Cascade:
                case DanceRoutine.House: return DanceRoutine.Twirl;
                case DanceRoutine.Cheer:
                case DanceRoutine.Rock: return DanceRoutine.Rally;
                default: return routine;
            }
        }

        private DanceRoutine Range(bool performing)
        {
            // Enter and leave each range at different levels so a passage
            // near a cutoff doesn't alternate routines every eight beats.
            double margin = performing ? 0.035 : 0;
            var band = Family(Routine);
            if (drive < 0.25 + (band == DanceRoutine.Sway ? margin : -margin)) return DanceRoutine.Sway;
            if (Skill == 0 || drive < 0.48 + (band <= DanceRoutine.Pop ? margin : -margin))
                return DanceRoutine.Pop;
            if (Skill == 1 || drive < 0.70 + (band <= DanceRoutine.Twirl ? margin : -margin))
                return DanceRoutine.Twirl;
            return DanceRoutine.Rally;
        }

        public DanceRoutine ForStyle(int style)
        {
            return style > 0 && DanceStyles.Level(style) <= Skill ? (DanceRoutine)(style - 1) : Routine;
        }

        private DanceRoutine Choose(AudioFrame sound)
        {
            // Establish the original 32-beat motif. In steady passages,
            // answer it with two eights of a related style every 32 beats.
            // A change in intensity always takes precedence over the answer.
            var band = Range(true);
            int beat = boundary - origin;
            if (beat < 32 || beat % 32 >= 16 || Family(Routine) != band ||
                sound.BeatConfidence < AudioAnalyzer.ReliableBeat) return band;
            if (Routine != band && DanceStyles.Level((int)Routine + 1) <= Skill) return Routine;
            // Save the two-hand sequences for settled grooves. Alternate
            // them with the earlier answers without changing the basic motif.
            if (Skill >= 2 && beat / 32 % 3 == 0)
            {
                if (band == DanceRoutine.Pop) return DanceRoutine.Prism;
                if (band == DanceRoutine.Twirl) return DanceRoutine.Cascade;
            }
            bool punch = (beat / 32 % 2 == 0) != (sound.Bass > sound.High + 0.18);
            var variation = band == DanceRoutine.Sway ? DanceRoutine.Waltz :
                band == DanceRoutine.Pop ? (punch && Skill >= 3 ? DanceRoutine.Locking : DanceRoutine.Sweet) :
                band == DanceRoutine.Twirl ? DanceRoutine.House :
                punch && Skill >= 6 ? DanceRoutine.Rock : DanceRoutine.Cheer;
            return DanceStyles.Level((int)variation + 1) <= Skill ? variation : band;
        }

        public void Update(AudioFrame sound, double dt, bool entrance)
        {
            if (sound.Active && sound.Beats < block) Start(sound);
            if (sound.Beats >= block + 32)
            {
                block += 32 * (int)((sound.Beats - block) / 32);
                Array.Copy(phrases, 4, phrases, 0, 4);
                Shuffle(4);
            }
            if (sound.Active)
                drive += (Intensity(sound) - drive) * (1 - Math.Exp(-dt / 0.55));
            if (entrance) previous = Routine = next = Range(false);
            // Commit the pickup before the last two drawings of count eight.
            // That gives the moving arm a real target even across a change.
            if (!prepared && sound.Beats >= boundary - 0.5)
            {
                next = sound.Active ? Choose(sound) : Routine;
                prepared = true;
            }
            if (sound.Beats < boundary) return;
            if (Routine != next)
            {
                previous = Routine;
                start = boundary;
            }
            Routine = next;
            boundary += 8 * (1 + (int)(sound.Beats - boundary) / 8);
            prepared = false;
        }

        public DancePose Pose(double songBeat, int offset = 0, int style = 0, int relay = 0)
        {
            double beats = songBeat + offset;
            int phrase = ((int)Math.Floor(beats) - block) / 8 & 7;
            if (style > 0 && DanceStyles.Level(style) <= Skill)
            {
                // A pinned dancer shares phrase order and timing without
                // inheriting the conductor's choice of dance or instrument.
                var pinned = (DanceRoutine)(style - 1);
                return DancePose.At(beats - start, pinned, pinned, phrases[phrase], phrases[(phrase + 1) & 7], relay);
            }
            // An independent member may be partway through a turn or jump
            // when the lead changes styles. Let her finish her own eight.
            int delay = (8 - (offset & 7)) & 7;
            bool finishing = songBeat < start + delay;
            return DancePose.At(beats - start, finishing ? previous : Routine, finishing ? Routine : next,
                phrases[phrase], phrases[(phrase + 1) & 7], relay);
        }
    }
}
