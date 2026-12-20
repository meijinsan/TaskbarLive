using System;

namespace Visualizer
{
    // Animation only. A sustained note can be louder than a whole drum kit.
    // Count rises in the normalized bands, then combine them with brightness
    // and the existing percussion estimate. No second spectrum or PCM buffer.
    internal sealed class DanceEnergy
    {
        private double bass, treble, rises, brightness, percussion;
        private bool started;

        public void Reset()
        {
            started = false;
            rises = brightness = percussion = 0;
        }

        public double Observe(AudioFrame sound, double drums)
        {
            // One sample per 30 ms, with about 1.2 s of smoothing. Skip the
            // artificial attack from zero at the beginning of each track.
            const double alpha = 0.025;
            double rise = started ? Math.Max(0, sound.Bass - bass) + Math.Max(0, sound.High - treble) : 0;
            started = true;
            bass = sound.Bass;
            treble = sound.High;
            rises += alpha * (rise / 0.03 - rises);
            brightness += alpha * (treble - brightness);
            percussion += alpha * (drums - percussion);
            return 0.48 * Math.Min(1, Math.Max(0, rises - 0.45) / 3.4)
                + 0.26 * Math.Min(1, brightness / 0.34) + 0.26 * percussion;
        }
    }
}
