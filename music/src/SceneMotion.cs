using System;

namespace Visualizer
{
    // The stage and crowd keep moving while the detector is quiet. Never
    // feed this clock back into choreography, recognition or fan credit.
    internal struct SceneMotion
    {
        public double Strength, Beat, Pulse, StageBeat, Lull;
        private bool started, moving;
        private double previousBeat, speed, from, changedAt, lastPulse;

        public void Update(Performance show, double dt, bool paused)
        {
            if (show.State == Act.Empty)
            {
                this = new SceneMotion();
                return;
            }
            var sound = show.Sound;
            // A surprise resume or Stop can interrupt a wave mid-gesture.
            // Return the free hand to the ongoing pose over a third of a second.
            Lull = Math.Max(show.LullTarget, Lull - Math.Max(0, dt) * 3);
            bool playing = show.Dancing || (show.State == Act.Entrance && sound.Active);
            double rate = sound.Bpm > 0 ? sound.Bpm / 60 : 2;
            if (!started)
            {
                started = true;
                previousBeat = Beat = sound.Beats;
                speed = rate;
                moving = playing;
                from = Strength = playing ? 1 : 0;
                dt = 0;
            }
            if (playing != moving)
            {
                from = Strength;
                lastPulse = Pulse;
                changedAt = show.Now;
                moving = playing;
            }
            double elapsed = show.Now - changedAt;
            double amount = Performance.Ease(elapsed / (moving ? 0.50 : 0.68));
            Strength = from + ((moving ? 1 : 0) - from) * amount;
            Pulse = moving ? sound.Pulse * Strength :
                lastPulse * (1 - Performance.Ease(elapsed / 0.24));

            // Keep the phase through a missing or restarted analyzer clock.
            // Ease back onto the nearest beat without moving the lights backward.
            double advance = sound.Beats - previousBeat;
            previousBeat = sound.Beats;
            if (dt <= 0) return;
            if (moving && sound.Active) speed = rate;
            if (advance <= 0 || advance > dt * 4) advance = dt * speed;
            // Physical sets stop with the music. Light cues and idle motion
            // below can coast independently through the end of the song.
            if (moving && sound.Active && !paused) StageBeat += advance;
            Beat += dt * 0.32 * (1 - Strength) + advance * Strength;
            if (moving && sound.Active)
            {
                double error = sound.Beats - Beat;
                error -= Math.Round(error);
                double trim = dt * 0.36 * Strength;
                Beat += Math.Max(-trim, Math.Min(trim, error));
            }
        }
    }
}
