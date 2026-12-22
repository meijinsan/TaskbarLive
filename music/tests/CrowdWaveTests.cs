using System;

namespace Visualizer
{
    internal static class CrowdWaveTests
    {
        internal static void Run()
        {
            using (var stage = new Stage { Venue = 10, Fans = Crowd.Capacity })
                stage.VerifyCrowdWave();
            Console.WriteLine("PASS  Lightstick calls, color travel, mirrored seating, islands, pauses and solo rotation");
        }
    }

    internal sealed partial class Stage
    {
        private static void CheckCall(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Lightstick: " + message);
        }

        private int CountHueChanges(int[] before, int left, int right, int top = 57, int bottom = H)
        {
            int changed = 0;
            for (int y = top; y < bottom; y++)
            for (int x = left; x < right; x++)
                if (pixels[y * W + x] != before[y * W + x]) changed++;
            return changed;
        }

        internal void VerifyCrowdWave()
        {
            const int custom = 0x14fb67;
            var lead = new Performance(choreographySeed: 28) { Skill = 6, Mode = PerformanceMode.Vocals };
            var group = new Roster { Count = 3, Order = new[] { 2, 0, 1, 3, 4 } };
            group.Roles[1] = PerformanceMode.Lightstick;
            group.Roles[2] = PerformanceMode.DualLightsticks;
            var caller = group.Idols[1];
            caller.InstrumentColor = Idol.Fabrics.FromRgb(custom);
            group.Idols[2].InstrumentColor = Idol.Fabrics.FromRgb(0xff7031);
            group.Sync[1] = false;
            Band = new Lineup();
            var player = new MediaFrame { Available = true, Playing = true, Title = "A" };
            Action<double> play = beat => {
                lead.Update(beat / 2, new AudioFrame { Active = true, Beats = beat, Bpm = 120,
                    Energy = .8, Pulse = .1 }, player);
                Band.Bind(lead, group);
            };
            // Change only the caller's dye, then compare the actual stage
            // pixels at a fixed time. Unreached banks must be identical.
            Func<int, int[]> compare = placement => {
                caller.InstrumentColor = Idol.Fabrics.FromRgb(0xbe2dff);
                DrawScene(lead, group.Idols[0], placement);
                var before = (int[])pixels.Clone();
                int rig = ConcertColor;
                caller.InstrumentColor = Idol.Fabrics.FromRgb(custom);
                DrawScene(lead, group.Idols[0], placement);
                CheckCall(rig == ConcertColor && (rig != 0) == (Fans == Crowd.Capacity), "the solo replaced the venue lighting");
                return before;
            };
            play(0);
            play(6);
            CheckCall(!lead.Soloing && !Band.Shows[2].Soloing, "premature solo");
            play(8);
            Draw(lead, group.Idols[0]);
            CheckCall(call.Solo && call.Strength == 0, "crowd snapped to full reach on entry");
            play(8.5);
            Draw(lead, group.Idols[0]);
            CheckCall(Math.Abs(call.Strength - .5) < .001, "missing crowd pickup");
            play(10.7);
            CheckCall(Band.Shows[2].LightstickSolo && !Band.Shows[0].Soloing &&
                Math.Abs(Band.Shows[2].LightstickBeat - 2.7) < .001, "member or beat offset");
            foreach (int placement in new[] { 0, 1, 2 })
            {
                var before = compare(placement);
                CheckCall(call.Color == custom && call.Solo, "wrong conductor");
                if (placement == 1)
                {
                    CheckCall(CountHueChanges(before, 0, 75) + CountHueChanges(before, W - 75, W) == 0 &&
                        CountHueChanges(before, 200, 440, 108) > 10, "center rail or early outer wings");
                }
                else
                {
                    int near = placement == 0 ? W - 353 : 288;
                    int far = placement == 0 ? W - 115 : 0;
                    CheckCall(CountHueChanges(before, near, near + 65) > 10 &&
                        CountHueChanges(before, far, far + 115) == 0, "wave direction " + placement);
                }
            }
            play(13.6);
            var full = compare(1);
            CheckCall(CountHueChanges(full, 0, 75) > 20 && CountHueChanges(full, W - 75, W) > 20,
                "wave missed an outer wing");
            Venue = SpecialStages.Islands;
            full = compare(1);
            CheckCall(CountHueChanges(full, 280, 360, 52, 92) > 10, "wave missed the island pit");
            Venue = 10;
            Fans = 5;
            full = compare(2);
            CheckCall(CountHueChanges(full, 0, 355) == 0, "gave lightsticks to debut fans");
            Fans = Crowd.Capacity;
            play(15.5);
            Draw(lead, group.Idols[0]);
            CheckCall(Math.Abs(call.Strength - .5) < .001, "missing crowd release");
            play(16);
            full = compare(2);
            CheckCall(!call.Solo && CountHueChanges(full, 0, 355) == 0 && lead.DanceSolo, "dance handoff");

            play(24.5);
            Draw(lead, group.Idols[0]);
            CheckCall(Band.Shows[0].LightstickSolo && !Band.Shows[2].Soloing && call.Color == 0xff7031,
                "second caller did not take over");
            player.Playing = false;
            player.Paused = true;
            foreach (double time in new[] { 12.3, 13.1 })
            {
                lead.Update(time, new AudioFrame(), player);
                Band.Bind(lead, group);
                Draw(lead, group.Idols[0]);
            }
            CheckCall(!Band.Shows[0].Soloing && call.Power == 0, "wave continued on pause");
            player.Playing = true;
            player.Paused = false;
            play(27.2);
            CheckCall(Band.Shows[0].LightstickSolo, "lost turn on resume");
            player.Title = "B";
            group.Roles[1] = PerformanceMode.Drums;
            play(28);
            CheckCall(!Band.Shows[0].Soloing, "new song kept old wave");
            play(36.1);
            CheckCall(Band.Shows[2].Soloing && !Band.Shows[0].Soloing, "overlapped drums");
            play(52.1);
            CheckCall(!Band.Shows[2].Soloing && Band.Shows[0].LightstickSolo, "missed turn after drums");

            // The instrument picker has no Lineup and still previews the wave.
            Band = null;
            var solo = new Performance { Mode = PerformanceMode.Lightstick, Skill = 1 };
            solo.Rehearse(0);
            solo.Rehearse(5.9);
            Draw(solo, caller);
            CheckCall(call.Solo && call.Color == custom && call.Power == 1, "single preview");
            solo = MotionAt(PerformanceMode.DualLightsticks, 9.5);
            Draw(solo, caller);
            CheckCall(call.Solo && call.Strength > .99 && Math.Abs(call.Sweep + 1.0 / 6) < .001 && call.Color == custom,
                "fans missed the pickup before the double sweep");
            solo = MotionAt(PerformanceMode.DualLightsticks, 10);
            Draw(solo, caller);
            CheckCall(call.Sweep == -1, "fans missed the left double sweep");
            Venue = SpecialStages.Studio;
            Draw(solo, caller);
            CheckCall(!call.Solo, "studio kept the lightstick role");
        }
    }
}
