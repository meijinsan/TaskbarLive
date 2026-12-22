using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Keep the audio clock frozen and compare actual drawings of the
        // greeting hand, clear of any blinks, instruments and stage lights.
        internal void CheckLullArt()
        {
            var singer = new Idol();
            var song = new MediaFrame { Available = true, Playing = true, Title = "Test" };
            var paused = song;
            paused.Playing = false;
            paused.Paused = true;
            for (var role = PerformanceMode.Vocals; (int)role <= InstrumentModels.PartCount; role++)
            {
                var show = new Performance(choreographySeed: 21) { Skill = 6, Mode = role };
                var audio = new AudioFrame { Active = true, Bpm = 120, Beats = 8 };
                show.Update(0, audio, song);
                show.Update(2.5, audio, song);
                audio.Active = false;
                show.Update(3, audio, paused);
                show.Update(4.12, audio, paused);
                CapturePerformer(show, singer, 0);
                var raised = (int[])performerCel.Clone();
                var reaction = new CrowdReaction(show);
                if (reaction.Strength != .5 || reaction.Clap != 1 || reaction.Fist != 0 ||
                    Math.Abs(reaction.Sweep(Math.PI) - 1) > .001)
                    throw new InvalidOperationException("Expected half-strength, half-speed cheering");
                show.Update(4.6, audio, paused);
                CapturePerformer(show, singer, 0);
                int side = role == PerformanceMode.Vocals || role == PerformanceMode.Keytar ||
                    Performance.UsesHandedness(role) ? -1 : 1, changed = 0;
                for (int y = Above - 54; y < Above - 38; y++)
                for (int x = 12; x < 30; x++)
                {
                    int at = y * CelWidth + HalfWidth + side * x;
                    if (raised[at] != performerCel[at]) changed++;
                }
                if (changed < 12 || show.Part != role || show.Dancing || show.Singing)
                    throw new InvalidOperationException("Missing relaxed wave or changed part for " + role);
            }
            Console.WriteLine("PASS  Pause waves for all parts, half-strength cheers, claps and frozen audio");
        }
    }
}
