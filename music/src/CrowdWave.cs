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
            public double Beat, Sweep, Power, Blend;
            public double Strength { get { return Power * Blend; } }
            public double Follow { get { return Power * (.42 + .58 * Blend); } }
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
            var rhythm = show;
            if (Band != null && Band.Count > 0)
            {
                int leader = -1;
                for (int slot = 0; slot < Band.Count; slot++)
                {
                    var member = Band.Shows[slot];
                    if (!Performance.UsesLightsticks(member.Part)) continue;
                    if (leader < 0) rhythm = member;
                    if (leader < 0 || member.LightstickSolo) leader = slot;
                }
                if (leader < 0) return;
                show = Band.Shows[leader];
                idol = Band.Members[leader];
            }
            if (!Performance.UsesLightsticks(show.Part)) return;
            // Keep the usual leader's pulse under another member's solo.
            // The fans can interpolate between the performer's drawings.
            double beat = rhythm.Sound.Beats + rhythm.PhraseOffset;
            var mark = new BatonMark(beat, show.LightstickBeat);
            call.Power = show.Motion;
            call.Blend = mark.Blend;
            double normal = rhythm.Part == PerformanceMode.DualLightsticks ? WotaPose.At(beat).Shift / 7 :
                new BatonMark(beat, 0).Sweep;
            double cue = show.Part == PerformanceMode.DualLightsticks ?
                WotaPose.At(show.Sound.Beats + show.PhraseOffset).Shift / 6 : mark.Cue;
            call.Sweep = Math.Max(-1, Math.Min(1, normal + (cue - normal) * mark.Blend));
            call.Color = LightstickColor(idol);
            call.Solo = show.LightstickSolo;
            call.Beat = show.LightstickBeat;
        }
    }
}
