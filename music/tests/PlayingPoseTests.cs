using System;
using System.Collections.Generic;

namespace Visualizer
{
    internal static class PlayingPoseTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Instrument stance: " + message);
        }

        private static Performance Start(PerformanceMode mode)
        {
            var show = new Performance { Skill = 6, Mode = mode };
            Advance(show, 0, 0);
            Advance(show, show.ArrivalLength, 0);
            return show;
        }

        private static void Advance(Performance show, double seconds, double beat)
        {
            show.Update(seconds, new AudioFrame { Active = true, Beats = beat, Bpm = 120,
                Energy = 0.6, Vocals = 1, Mid = 0.7 }, MediaFrame.Empty);
        }

        public static void Run()
        {
            Shuffle();
            using (var stage = new Stage())
            {
                for (var mode = PerformanceMode.Guitar; (int)mode <= InstrumentModels.PartCount; mode++)
                    Footwork(stage, mode);
                Ensemble(stage);
            }
            Console.WriteLine("PASS  Five instrument stances, planted feet, Auto variation, unison and member order");
        }

        private static void Shuffle()
        {
            var group = new Roster { Count = 5 };
            for (int id = 0; id < group.Count; id++)
            {
                group.Roles[id] = PerformanceMode.Guitar;
                group.Sync[id] = id % 2 == 1;
            }
            var band = new Lineup();
            var show = new Performance(choreographySeed: 95) { Skill = 6, Mode = PerformanceMode.Guitar };
            int count = PlayingPose.StyleCount;
            var last = new PlayingStyle[group.Count];
            var seen = new int[group.Count];
            var orders = new HashSet<int>();
            int order = 0;
            // Start mid-song. Each member's offset should still get a full
            // pass, including the member more than eight counts ahead.
            for (int i = 0; i < 4 * count; i++)
            {
                Advance(show, 4 * i, 37 + 8 * i);
                if (i == 3) Array.Reverse(group.Order);
                band.Bind(show, group);
                foreach (var member in band.Shows)
                {
                    int id = member.MemberId;
                    var style = PlayingPose.At(member).Style;
                    Check(style == PlayingPose.At(member).Style, "repaint changed stance");
                    Check(style != last[id], "stance repeated across shuffle boundary");
                    last[id] = style;
                    if (i % count == 0) seen[id] = 0;
                    int bit = 1 << (int)style;
                    Check(style != PlayingStyle.Auto && (seen[id] & bit) == 0, "stance repeated before full pass");
                    seen[id] |= bit;
                }
                order = order * 10 + (int)last[0];
                if ((i + 1) % count == 0) { orders.Add(order); order = 0; }
            }
            Check(orders.Count > 1, "fixed stance order");
        }

        private static void Footwork(Stage stage, PerformanceMode mode)
        {
            var star = new Idol();
            var signatures = new HashSet<int>();
            bool planted = mode == PerformanceMode.Drums || mode == PerformanceMode.Piano ||
                mode == PerformanceMode.DJ || mode == PerformanceMode.Harp;
            foreach (PlayingStyle style in Enum.GetValues(typeof(PlayingStyle)))
            {
                var show = Start(mode);
                show.Style = style;
                var previous = PlayingPose.At(show).Body;
                int signature = 0, seen = 0;
                bool stepped = false;
                // Include the pickup across the shuffle boundary.
                int beats = style == PlayingStyle.Auto ? 41 : 9;
                for (int i = 0; i < beats * 4; i++)
                {
                    double beat = i / 4 + (i % 4) * 0.29;
                    Advance(show, show.ArrivalLength + beat / 2, beat);
                    var playing = PlayingPose.At(show);
                    seen |= 1 << (int)playing.Style;
                    var key = playing.Body;
                    Check(key.LeftLift == 0 || key.RightLift == 0, "both boots airborne");
                    Check(key.LeftLift != 0 || previous.LeftLift != 0 || key.Left == previous.Left, "left foot slid");
                    Check(key.RightLift != 0 || previous.RightLift != 0 || key.Right == previous.Right, "right foot slid");
                    stepped |= key.LeftLift > 0 || key.RightLift > 0;
                    if (planted) Check(!stepped && key.Left == previous.Left && key.Right == previous.Right,
                        "left the mark for " + mode);
                    previous = key;
                    signature = unchecked(signature * 31 + stage.DancerHash(show, star));
                }
                if (style == PlayingStyle.Auto) Check(seen == 0x3e, "Auto skipped a stance");
                else Check(seen == 1 << (int)style && signatures.Add(signature), "lost a distinct stance for " + mode);
                if (style == PlayingStyle.Step && !planted) Check(stepped, "missing step-touch");
            }
        }

        private static void Ensemble(Stage stage)
        {
            var group = new Roster { Count = 5 };
            var band = new Lineup();
            var lead = Start(PerformanceMode.Guitar);
            var star = new Idol();
            for (int id = 0; id < group.Count; id++) group.Roles[id] = lead.Mode;
            var starts = new HashSet<PlayingStyle>();
            var frames = new HashSet<int>();
            band.Bind(lead, group);
            foreach (var member in band.Shows)
            {
                Check(starts.Add(PlayingPose.At(member).Style), "same opening stance");
                Check(frames.Add(stage.DancerHash(member, star)), "duplicate opening pose");
            }
            for (int beat = 1; beat <= 40; beat++)
            {
                Advance(lead, lead.ArrivalLength + beat / 2.0, beat);
                band.Bind(lead, group);
                var heights = new HashSet<int>();
                foreach (var member in band.Shows)
                {
                    var pose = PlayingPose.At(member);
                    heights.Add(pose.Body.Dip + pose.Chin);
                    Check(member.PhraseOffset == 0 && member.StrokeRate == (member.Soloing ? 4 : 2),
                        "Auto shifted the notes");
                }
                Check(heights.Count > 1, "unison bob in Auto");
            }
            int original = stage.DancerHash(band.Shows[1], star);
            Array.Reverse(group.Order);
            band.Bind(lead, group);
            Check(original == stage.DancerHash(band.Shows[3], star), "Auto followed the slot");
            for (int id = 0; id < group.Count; id++) group.Styles[id] = PlayingStyle.Lunge;
            Advance(lead, 23, 46);
            band.Bind(lead, group);
            var unison = PlayingPose.At(lead);
            foreach (var member in band.Shows)
            {
                var pose = PlayingPose.At(member);
                Check(pose.Style == PlayingStyle.Lunge && pose.Body.Equals(unison.Body), "manual unison");
            }
            group.Sync[1] = false;
            band.Bind(lead, group);
            Check(!PlayingPose.At(band.Shows[3]).Body.Equals(unison.Body), "Sync off did not shift stance");
        }
    }
}
