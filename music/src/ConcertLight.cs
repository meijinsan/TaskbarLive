using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // The rig and every lightstick sample this cue once per concert frame.
        // Keep the color steady through a rest and let the beat drive brightness.
        internal int ConcertColor { get; private set; }
        internal double ConcertPulse { get; private set; }
        private static readonly int[] Palette = { 0x42ffbf, Aqua, 0x8074ff, 0xec62ff, Rose, 0xffad43 };
        private Performance litShow;
        private double lastLightTime, palettePosition;

        private void UpdateLights(Performance show)
        {
            ConcertPulse = 0;
            if (Fans < Crowd.Capacity || show.State == Act.Empty)
            {
                litShow = null;
                ConcertColor = 0;
                return;
            }

            var sound = show.Sound;
            double dt = show.Now - lastLightTime;
            lastLightTime = show.Now;
            bool fresh = litShow != show || dt < 0;
            litShow = show;
            ConcertPulse = Math.Min(1, Math.Max(0, show.ScenePulse));
            if (!fresh && (!sound.Active || !show.Dancing || dt == 0)) return;

            // Bass and higher energy warm the lights. Treble pulls them toward
            // cyan. Over an eight-count, drift toward the neighboring colors.
            double balance = (sound.Bass - sound.High) / (0.25 + sound.Bass + sound.Mid + sound.High);
            double target = 2.5 + 1.8 * balance + 1.6 * (sound.Energy - 0.5)
                - 0.88 * Math.Cos(sound.Beats * Math.PI / 8);
            target = Math.Max(0, Math.Min(Palette.Length - 1, target));
            // A time-based filter softens individual attacks and track changes.
            palettePosition = fresh ? target : palettePosition + (target - palettePosition) * (1 - Math.Exp(-dt / 0.48));
            int i = Math.Min(Palette.Length - 2, (int)palettePosition);
            ConcertColor = Mix(Palette[i], Palette[i + 1], palettePosition - i);
        }
    }
}
