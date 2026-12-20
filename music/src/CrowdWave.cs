using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // A single caller conducts both wings, including the fans drawn
        // inside Three Islands before the stage is mirrored or centered.
        private struct CrowdWave
        {
            public int Color;
            public double Beat, Sweep, Power;
            public bool Solo;

            public double Response(int distance, bool centered, out double crest)
            {
                crest = 0;
                if (!Solo) return 0;
                // The nearest section answers together. The leading edge
                // reaches the last seats on five. Hold overhead, then let
                // the normal venue colors flow back in the same direction.
                double position = Math.Min(1, Math.Max(0, distance - 40) / (centered ? 260.0 : 445.0));
                double age = Beat - position * 5;
                double rise = Performance.Ease(age / .46) * Power;
                crest = rise * Performance.Ease((1.05 - age) / .64);
                return rise * Performance.Ease((6.8 + 1.2 * position - Beat) / .84);
            }
        }

        private CrowdWave call;
        private Performance callOwner;

        private void UpdateCrowdWave(Performance show, Idol idol)
        {
            if (Venue == SpecialStages.Studio || Venue == SpecialStages.Jazz ||
                show.State == Act.Empty || show.State == Act.Entrance || show.SongEnded)
            {
                call = default(CrowdWave);
                return;
            }
            if (!show.Dancing)
            {
                // Ease the last gesture down on pause. A new stage preview
                // must never inherit the previous performer's color.
                call.Power = callOwner == show ? Math.Min(call.Power, show.Motion) : 0;
                return;
            }

            call = default(CrowdWave);
            callOwner = show;
            if (Band != null && Band.Count > 0)
            {
                int leader = -1;
                for (int slot = 0; slot < Band.Count; slot++)
                {
                    var member = Band.Shows[slot];
                    if (member.Part != PerformanceMode.Lightstick) continue;
                    if (leader < 0 || member.LightstickSolo) leader = slot;
                }
                if (leader < 0) return;
                show = Band.Shows[leader];
                idol = Band.Members[leader];
            }
            if (show.Part != PerformanceMode.Lightstick) return;
            call.Power = show.Motion;
            call.Sweep = Math.Max(-1, Math.Min(1, LightstickSweep(show)));
            call.Color = LightstickColor(idol);
            call.Solo = show.LightstickSolo;
            call.Beat = show.LightstickBeat;
        }
    }
}
