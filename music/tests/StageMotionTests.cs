using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private static Performance MotionAt(PerformanceMode part, double beat)
        {
            var show = new Performance(choreographySeed: 17) { Mode = part, Skill = 6, Style = PlayingStyle.Wide };
            show.Rehearse(0);
            show.Rehearse(2.2);
            show.Update(2.2 + beat / 2, new AudioFrame { Active = true, Bpm = 120, Beats = beat, Energy = .8 },
                MediaFrame.Empty);
            return show;
        }

        internal void CheckStageMotion()
        {
            var member = new Idol();
            if (member.LeftHanded) throw new InvalidOperationException("New idol is left-handed");
            member.LeftHanded = true;
            member.SetModel(PerformanceMode.Guitar, 3);
            string saved = member.Copy().WardrobeLine();
            var restored = new Idol();
            restored.ReadWardrobe(saved);
            if (!restored.LeftHanded) throw new InvalidOperationException("Lost picking hand");
            restored.ReadWardrobe(saved.Substring(0, saved.LastIndexOf(',')));
            if (restored.LeftHanded || restored.Model(PerformanceMode.Guitar) != 3)
                throw new InvalidOperationException("Older wardrobe changed models or picking hand");

            foreach (var part in new[] { PerformanceMode.Guitar, PerformanceMode.Bass,
                PerformanceMode.Acoustic, PerformanceMode.Banjo })
            for (int dock = 0; dock < 3; dock++)
            foreach (int side in new[] { -1, 1 })
            {
                alignment = dock;
                int center = dock == 0 ? W - 1 - Center : dock == 1 ? Center - CenterShift : Center;
                instrumentOwner = new Idol { LeftHanded = side < 0 };
                var show = MotionAt(part, 8);
                show.Joints.Begin(show);
                Array.Clear(pixels, 0, pixels.Length);
                Guitar(show, Center, Deck - 36, Center, Deck - 24, Lilac, Warm, 35, default(GuitarMove));
                PositionStage();
                // Count the headstock beyond either arm, after docking and mirroring.
                int neck = 0, opposite = 0;
                for (int x = 25; x < 50; x++)
                for (int y = Deck - 60; y < Deck; y++)
                {
                    if (pixels[y * W + center + x * side] != 0) neck++;
                    if (pixels[y * W + center - x * side] != 0) opposite++;
                }
                if (neck < 6 || opposite != 0)
                    throw new InvalidOperationException("Reversed neck on " + part + " at dock " + dock);

                show = MotionAt(part, 11.5);
                var pose = PlayingPose.At(show);
                var move = GuitarMove.At(show, NeckSide, ref pose);
                var body = pose.Body;
                bool amplified = part == PerformanceMode.Guitar || part == PerformanceMode.Bass;
                if (!move.Braced || move.Raise != 1 || (amplified && (NeckSide == 1 ?
                    body.Left != -AmpOffset || body.LeftLift != AmpHeight :
                    body.Right != AmpOffset || body.RightLift != AmpHeight)) ||
                    (!amplified && (body.LeftLift != 0 || body.RightLift != 0)))
                    throw new InvalidOperationException("Foot missed the amp during " + part + " lift");
                Array.Clear(pixels, 0, pixels.Length);
                Performer(show, instrumentOwner, 0);
                PositionStage();
                int grille = pixels[(Deck - 5) * W + center - side * (AmpOffset + 5)] & 0xffffff;
                if (amplified != (grille == 0x75605d || grille == 0x372c3b))
                    throw new InvalidOperationException("Wrong amp placement on " + part + " at dock " + dock);
            }

            var right = new PlayingPose();
            var left = new PlayingPose();
            GuitarMove.At(MotionAt(PerformanceMode.Guitar, 4.5), 1, ref right);
            GuitarMove.At(MotionAt(PerformanceMode.Guitar, 5.5), 1, ref left);
            if (right.Body.Hip < 6 || right.Body.Lean >= 0 || left.Body.Hip > -6 || left.Body.Lean <= 0)
                throw new InvalidOperationException("Missing hip and shoulder counterbalance");
            if (!GuitarMove.At(MotionAt(PerformanceMode.Guitar, 21), 1, ref right).Away ||
                GuitarMove.At(MotionAt(PerformanceMode.Guitar, 22), 1, ref right).Spin != 0 ||
                !GuitarMove.At(MotionAt(PerformanceMode.Guitar, 29), 1, ref right).Behind ||
                GuitarMove.At(MotionAt(PerformanceMode.Guitar, 30), 1, ref right).Flip != 0)
                throw new InvalidOperationException("Turn and guitar throw should each take two beats");
            if (new DrumAccent(MotionAt(PerformanceMode.Drums, 5.5)).SpinSide != -1 ||
                new DrumAccent(MotionAt(PerformanceMode.Drums, 13.5)).SpinSide != 1 ||
                new DrumAccent(MotionAt(PerformanceMode.Drums, 7.75)).Lift < .9 ||
                new DrumAccent(MotionAt(PerformanceMode.Drums, 8)).Impact != 1)
                throw new InvalidOperationException("Missing drumstick twirl or crash");
            CheckBatonTransition();
            CheckDualLights();
            CheckViolinHands();
            Console.WriteLine("PASS  Picking and bow hands at every dock, amp footwork, guitar, drum and lightstick accents");
        }

        private void CheckDualLights()
        {
            const PerformanceMode part = PerformanceMode.DualLightsticks;
            var member = new Idol { InstrumentColor = 1 };
            var solo = MotionAt(part, 9);
            if (!solo.LightstickSolo) throw new InvalidOperationException("Missing dual lightstick solo");
            int baseline = DancerHash(solo, member);
            member.SecondLightColor = member.Fabric;
            if (DancerHash(solo, member) != baseline)
                throw new InvalidOperationException("Legacy second light no longer follows the outfit");
            member.SecondLightColor = Idol.Fabrics.FromRgb(0xfaea23);
            if (DancerHash(solo, member) == baseline || LightstickColor(member) != Idol.Fabrics[1])
                throw new InvalidOperationException("Second light did not change independently");
            member.SecondLightColor = -1;
            member.SetModel(PerformanceMode.Lightstick, 2);
            if (baseline != DancerHash(solo, member))
                throw new InvalidOperationException("Solo fell back to a single lightstick");
            for (int i = 1; i < InstrumentModels.Count; i++)
            {
                member.SetModel(part, i);
                if (baseline == DancerHash(solo, member))
                    throw new InvalidOperationException("Missing dual lightstick model " + i);
            }
            for (int i = 0; i < 32 * 8; i++)
            {
                member.SetModel(part, i % InstrumentModels.Count);
                member.SetOutfit(Idol.RubyTails + i % 5);
                DancerHash(MotionAt(part, i / 8.0), member);
            }
        }

        private static void CheckBatonTransition()
        {
            int sign = -1;
            foreach (double beat in new[] { 9, 10.6, 12, 13.6, 15 })
            {
                var mark = BatonMark.At(MotionAt(PerformanceMode.Lightstick, beat));
                if (mark.Sweep * sign < .95) throw new InvalidOperationException("Missed lightstick cue on beat " + beat);
                sign = -sign;
            }
            foreach (int offset in new[] { 0, 2, 4, 6 })
            {
                var first = new BatonMark(offset, 0);
                var last = new BatonMark(offset + 8, 8);
                if (first.Blend != 0 || last.Blend != 0 || first.X != last.X || first.Y != last.Y ||
                    Math.Abs(first.Angle - last.Angle) > .001)
                    throw new InvalidOperationException("Lightstick did not return to the member's usual rhythm");
                for (int i = 1; i <= 3; i++)
                {
                    var pickup = new BatonMark(offset + i / 4.0, i / 4.0);
                    var release = new BatonMark(offset + 8 - i / 4.0, 8 - i / 4.0);
                    if (pickup.Blend <= 0 || pickup.Blend >= 1 || pickup.Blend != release.Blend)
                        throw new InvalidOperationException("Missing lightstick pickup or release");
                }
            }
        }

        private void CheckViolinHands()
        {
            for (int dock = 0; dock < 3; dock++)
            foreach (int side in new[] { 1, -1 })
            for (int model = 0; model < 5; model++)
            {
                alignment = dock;
                int center = dock == 0 ? W - 1 - Center : dock == 1 ? Center - CenterShift : Center;
                var show = MotionAt(PerformanceMode.Violin, 9);
                instrumentOwner = new Idol { LeftHanded = side < 0 };
                instrumentOwner.SetModel(PerformanceMode.Violin, model);
                show.Joints.Begin(show);
                Array.Clear(pixels, 0, pixels.Length);
                Violin(show, Center, Deck - 36, Lilac, Warm);
                PositionStage();
                // On this downstroke the gold scroll detail and the end of
                // the bow grip should be on opposite sides of the chest.
                if ((pixels[(Deck - 25) * W + center + side * 31] & 0xffffff) != Gold ||
                    (pixels[(Deck - 11) * W + center - side * 8] & 0xffffff) != Gold)
                    throw new InvalidOperationException("Wrong bow or violin hand at dock " + dock + ", model " + model);
            }
        }
    }
}
