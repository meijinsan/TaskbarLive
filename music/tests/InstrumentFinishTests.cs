using System;
using System.Collections.Generic;

namespace Visualizer
{
    internal static class InstrumentFinishTests
    {
        public static void Run()
        {
            var colors = new List<int>();
            for (int i = -1; i < Idol.Fabrics.Length; i++) colors.Add(i);
            foreach (int rgb in new[] { 0x000000, 0x55ad93, 0xffffff })
            {
                int custom = Idol.Fabrics.FromRgb(rgb);
                if (!colors.Contains(custom)) colors.Add(custom);
            }
            var instruments = new HashSet<int>();
            using (var stage = new Stage())
            for (var mode = PerformanceMode.Vocals; (int)mode <= InstrumentModels.PartCount; mode++)
            {
                var show = new Performance(choreographySeed: 71) { Mode = mode, Skill = 6 };
                // Keep the frame fixed and the headset off. A changed boom
                // alone must never count as a custom instrument body.
                var note = new AudioFrame { Active = true, Beats = 3.6, Bpm = 120, Energy = 0.4 };
                show.Update(0, note, MediaFrame.Empty);
                show.Update(show.ArrivalLength, note, MediaFrame.Empty);
                if (!show.Dancing || show.Part != mode || show.WearingHeadset)
                    throw new InvalidOperationException("Instrument preview did not reach " + mode);

                var original = new Idol();
                int baseline = stage.DancerHash(show, original);
                if (!instruments.Add(baseline))
                    throw new InvalidOperationException("Duplicate instrument drawing for " + mode);
                var star = original.Copy();
                var frames = new HashSet<int>();
                int models = mode >= PerformanceMode.Cowbell ? InstrumentModels.Count : 1;
                for (int model = 0; model < models; model++)
                {
                    star.SetModel(mode, model);
                    for (int finish = 0; finish < Idol.InstrumentFinishes.Length; finish++)
                    foreach (int color in colors)
                    {
                        star.InstrumentFinish = finish;
                        star.InstrumentColor = color;
                        if (!frames.Add(stage.DancerHash(show, star)))
                            throw new InvalidOperationException("Duplicate " + mode + " model " + model +
                                " finish " + finish + " color " + color);
                    }
                }
                if (stage.DancerHash(show, original) != baseline)
                    throw new InvalidOperationException(mode + " borrowed another member's finish");
            }
            Console.WriteLine("PASS  {0} parts with {1} finishes, default colors, presets and custom RGB per member",
                instruments.Count, Idol.InstrumentFinishes.Length);
        }
    }
}
