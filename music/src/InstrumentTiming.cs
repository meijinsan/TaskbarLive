using System;

namespace Visualizer
{
    // The whole band follows one song-relative schedule. Movement offsets
    // affect the notes a member plays, never whose turn it is to solo.
    internal sealed class SoloSchedule
    {
        private int first, turn, end;
        private Performance player, dancer;
        private bool open, danceWindow, lightstickWindow;
        public double LightstickBeat { get; private set; }
        public double DanceBeat { get; private set; }
        public int DancePattern { get; private set; }

        public void Start(double beats)
        {
            first = (int)Math.Floor(beats) + 8;
            turn = -1;
            open = danceWindow = lightstickWindow = false;
            LightstickBeat = 0;
            player = dancer = null;
        }

        public void Update(AudioFrame sound)
        {
            if (sound.Beats < first) { open = danceWindow = lightstickWindow = false; return; }
            int next = (int)((sound.Beats - first) / 16);
            if (next != turn)
            {
                turn = next;
                player = dancer = null;
                // About three seconds, rounded to a pair of beats. Latch the
                // length so a new BPM estimate can't restart a finished solo.
                double bpm = sound.Bpm > 0 ? sound.Bpm : 120;
                int pairs = Math.Max(2, Math.Min(5, (int)Math.Round(bpm / 40)));
                end = first + 16 * turn + 2 * pairs;
            }
            open = sound.Beats < end;
            // A call to the crowd lasts eight counts at any tempo. Only
            // the guitar and drum fills use the BPM-dependent time limit.
            LightstickBeat = sound.Beats - (first + 16 * turn);
            lightstickWindow = LightstickBeat < 8;
            // Give the last eight counts of every other turn to a dancer.
            // Use song time, even if this member's usual dance is offset.
            DanceBeat = LightstickBeat - 8;
            danceWindow = (turn & 1) == 0 && DanceBeat >= 0 && DanceBeat < 8;
        }

        public void Assign(Performance[] byId, int count)
        {
            if ((open || lightstickWindow) && player == null) player = Select(byId, count, turn, false);
            if (danceWindow && dancer == null)
            {
                int pass = turn / 2;
                dancer = Select(byId, count, pass, true);
                // Vary the next round even when there are three vocalists.
                DancePattern = (pass + pass / 3) % 3;
            }
        }

        private static bool Eligible(Performance member, bool dance)
        {
            return dance ? !member.PlayingInstrument : member.FastPart || member.Part == PerformanceMode.Lightstick;
        }

        private static Performance Select(Performance[] byId, int count, int pass, bool dance)
        {
            int eligible = 0;
            for (int i = 0; i < count; i++)
                if (Eligible(byId[i], dance)) eligible++;
            if (eligible == 0) return null;
            int pick = pass % eligible;
            for (int i = 0; i < count; i++)
                if (Eligible(byId[i], dance) && pick-- == 0)
                    return byId[i];
            return null;
        }

        public bool IsDanceTurn(Performance member) { return danceWindow && dancer == member; }

        public bool IsTurn(Performance member)
        {
            // A very fast track can stretch the instrumental fill to ten
            // beats. Yield its tail when a singer takes the floor.
            if (danceWindow && dancer != null && !dancer.PlayingInstrument) return false;
            bool active = member.Part == PerformanceMode.Lightstick ? lightstickWindow : open;
            return active && (player == null || player == member);
        }
    }

    // A separate drawing clock keeps the hands fast while the performer
    // still nods, steps, sings and moves the guitar neck at the song tempo.
    internal struct StrokePose
    {
        public readonly int Count, Frame;

        public StrokePose(double beats, int rate)
        {
            double strokes = beats * rate;
            double whole = Math.Floor(strokes);
            Count = (int)whole & 15;
            double phase = strokes - whole;
            // Keep contact visible through a 30 ms render tick during rolls.
            double contact = rate == 4 ? 0.46 : 0.32;
            Frame = phase < contact ? 0 : phase < 0.61 ? 1 : phase < 0.78 ? 2 : 3;
        }
    }
}
