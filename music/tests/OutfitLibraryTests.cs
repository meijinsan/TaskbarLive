using System;

namespace Visualizer
{
    internal static class OutfitLibraryTests
    {
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Saved outfits: " + message);
        }

        public static void Run()
        {
            var settings = new Settings();
            var group = settings.Group;
            group.Count = 5;
            var library = group.Outfits;
            for (int i = 0; i < 4; i++)
            {
                var look = new Idol { Outfit = i % 3, Fabric = i, Hat = i, HatColor = 7 - i,
                    Top = 1, Bottom = 2, TopColor = 6, BottomColor = 3, Shoes = 1, ShoeColor = 4,
                    Accessory = i, AccessoryColor = 5 };
                library.Store(i, look);
                look.TopColor = 0;
                Check(library.Slots[i].TopColor == 6 && library.Match(look) == -1, "slot retained source");
            }
            var target = group.Idols[4];
            target.InstrumentFinish = 2;
            target.InstrumentColor = 7;
            var preview = library.Preview(2, target);
            Check(target.Hat == 0 && preview.Hat == 2, "preview changed wearer");
            library.Wear(2, target);
            Check(target.PersonalOutfit && target.Hat == 2 && target.HatColor == 5 && target.Accessory == 2 &&
                target.AccessoryColor == 5 && target.Bottom == 2 && target.ShoeColor == 4, "incomplete outfit");
            Check(target.Name == "Yui" && target.Style == 1 && target.Hair == 6 && target.Skin == 3 &&
                target.Eye == 3 && target.InstrumentFinish == 2 && target.InstrumentColor == 7,
                "applying clothes changed identity or instrument");
            library.SetCycle(4, true);
            library.SetCycle(1, true);
            library.Wear(0, group.Idols[1]);
            Array.Reverse(group.Order);
            var loaded = new Settings();
            loaded.Read(settings.Lines());
            Check(String.Join("\n", settings.Lines()) == String.Join("\n", loaded.Lines()), "save round trip");
            var draft = loaded.Group.Copy();
            draft.Outfits.Clear(2);
            draft.Outfits.Slots[1].Fabric = 5;
            draft.Outfits.SetCycle(4, false);
            Check(loaded.Group.Outfits.Count == 4 && loaded.Group.Outfits.Cycle[4] &&
                loaded.Group.Outfits.Slots[1].Fabric == 1, "canceled draft leaked");

            group = loaded.Group;
            library = group.Outfits;
            for (int i = 1; i <= 8; i++)
            {
                Check(library.Advance(group), "rotation did not advance");
                Check(library.Match(group.Idols[1]) == i % 4 && library.Match(group.Idols[4]) == (2 + i) % 4 &&
                    !group.Idols[0].PersonalOutfit, "member rotation followed stage order");
            }
            library.Clear(1);
            library.Clear(3);
            library.Advance(group);
            Check(library.Match(group.Idols[1]) == 2 && library.Match(group.Idols[4]) == 0, "gap in slots");
            library.Clear(0);
            Check(!library.Cycle[1] && !library.Cycle[4] && !library.Advance(group), "single slot kept cycling");

            var legacy = settings.Lines();
            Array.Resize(ref legacy, legacy.Length - OutfitLibrary.Capacity - 1);
            loaded.Read(legacy);
            Check(loaded.Group.Outfits.Count == 0 && !loaded.Group.Outfits.Cycle[1], "legacy settings");
            Playback();
            Console.WriteLine("PASS  Four shared outfits, member rotation, identity, draft isolation and track changes");
        }

        private static void Playback()
        {
            var show = new Performance();
            var a = new MediaFrame { Available = true, Playing = true, Source = "Test", Title = "A",
                Duration = 60, Position = 15 };
            var b = a;
            b.Title = "B";
            var stop = a;
            stop.Playing = false;
            stop.Ended = true;
            var pause = a;
            pause.Playing = false;
            pause.Paused = true;
            Action<double, bool, MediaFrame, bool> frame = (at, active, media, changed) => {
                show.Update(at, new AudioFrame { Active = active, Beats = at * 2, Bpm = 120 }, media);
                Check(show.ChangeOutfits == changed, "incorrect change at " + at);
                Check(!changed || show.StagePosition == 0, "changed in view");
            };
            frame(0, true, a, false);
            frame(3, true, a, false);
            frame(4, false, pause, false);
            frame(7, true, a, false);
            frame(8, true, b, false);
            frame(9, true, b, false);
            frame(10, false, a, false); // metadata before audio
            frame(11, true, a, false);
            frame(12, false, stop, false);
            frame(21, false, stop, false);
            frame(21.2, true, b, false); // interrupted exit
            frame(24, true, b, false);
            frame(25, false, stop, false);
            double clear = 25 + 8 + show.ExitLength;
            frame(clear - 0.05, false, stop, false);
            frame(clear + 0.05, false, stop, true); // several tracks, one full exit
            frame(clear + 0.1, false, stop, false);
            frame(37, true, a, false);
            frame(40, true, a, false);
            frame(41, false, pause, false);
            frame(41 + 8 + show.ExitLength, false, pause, false);
            frame(53, true, a, false); // same song after a long pause
            a.Position = 59;
            frame(56, true, a, false);
            a.Position = 0.1;
            frame(57, true, a, false); // repeat while still onstage
            frame(58, false, stop, false);
            frame(70, true, b, true);
            frame(71, true, b, false);
            show = new Performance();
            int changes = 0;
            for (int i = 0; i < 24 * 30; i++)
            {
                show.Rehearse(i / 30.0);
                if (!show.ChangeOutfits) continue;
                Check(show.Lingering && show.State == Act.Empty, "rehearsal quick change onstage");
                changes++;
            }
            Check(changes == 1, "rehearsal should rotate only on a full exit");
        }
    }
}
