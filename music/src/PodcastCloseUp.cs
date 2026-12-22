using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void PodcastCloseUp(Performance show, PodcastCue cue, int c, Idol star)
        {
            // Frame the original seated sprite with the appropriate set and
            // boom. Leave room between the mouth and the mic at full lean.
            int desk = cue.Host ? 85 : 89;
            if (cue.Host) HostWall(c, star != null);
            else GuestCurtain(c);
            PodcastTable(c, desk);
            PodcastSeat(show, cue, star, c + (cue.Host ? -4 : 2), cue.Host ? 1 : -1, desk);
            if (cue.Host) HostBoom(c);
            else GuestBoom(c);
        }

        private void HostWall(int c, bool duo)
        {
            Timber(c - 121, c + 121);
            // The backlit plaque runs off the top of the picture. Both the
            // lettering and the small light box sit behind the host.
            for (int i = -97; i <= 58; i++)
            {
                int h = 77 - Math.Max(0, -i - 67) * 2 / 3 - Math.Max(0, i - 36);
                Box(c + i, 0, 1, h, 0x20141e);
                Box(c + i, 0, 1, h - 3, 0x84452b);
                Box(c + i, 0, 1, h - 5, Mix(0x412023, 0x64331e, (i + 97) % 18 / 28.0));
            }
            for (int i = -79; i <= 40; i += 16)
                Glow(c + i, 23, 23, 0xff7a19, .28);
            Neon(c - 61, 6, duo ? "ON AIR" : "THE", 1, 0xff453f);
            Neon(c - 20, 14, duo ? "TASKBAR" : "JOE ROGAN", 3, 0xffda45);
            Neon(c - 5, 35, duo ? "LIVE" : "EXPERIENCE", 2, 0xff594b);
            for (int i = 0; i < 3; i++)
            {
                int y = 51 + i * 7;
                Box(c - 75, y, 60, 7, 0xc18a5b);
                Box(c - 74, y + 1, 58, 6, 0xffe9ac);
            }
            ChatText(c - 66, 52, "LIVE", 0x522722, c - 20);
            for (int i = 0; i < 3; i++)
            {
                Box(c - 120, 19 + i * 12, 16, 8, 0x35202a);
                Box(c - 119, 19 + i * 12, 14, 7, 0x955126);
            }
            Box(c - 121, 81, 243, 4, 0x311c23);
        }

        private void GuestCurtain(int c)
        {
            // Broad velvet folds behind the guest.
            for (int p = 0; p < 243; p++)
            {
                double fold = p * .168 + .46 * Math.Sin(p * .062);
                double light = .41 + .35 * Math.Sin(fold) + .16 * Math.Sin(2 * fold + .8);
                int red = Mix(0x190f1b, 0x962837, light * (.78 + .18 * Math.Sin(.07 * p)));
                for (int j = 0; j < 12; j++)
                    Box(c - 121 + p, 6 + j * 8, 1, 8, Mix(red, 0x1d0e22, .025 * Math.Abs(j - 4)));
            }
        }

        private void HostBoom(int c)
        {
            // A suspended mic with the cable looped under the rail.
            int joint = c + 54;
            Box(joint + 2, 50, 24, 2, Ink);
            Box(joint + 24, 48, 8, 2, Ink);
            Box(joint + 30, 46, 6, 2, Ink);
            Box(joint + 34, 40, 2, 8, Ink);
            BoomRail(c + 124, 30, joint, 46, 0x574956, 0x87777a);
            Box(joint - 3, 46, 6, 27, Ink);
            Box(joint - 1, 46, 2, 25, 0x625763);
            Box(joint - 9, 68, 10, 6, Ink);
            BoomJoint(joint, 46);
            BoomJoint(joint, 71);
            PodcastMic(c + 36, 49, 1, 3);
            // Just the rims of the vessels on the near edge of the table.
            for (int i = 0; i < 2; i++)
            {
                int x = c + (i == 0 ? -6 : 53), y = i == 0 ? 98 : 92, r = i == 0 ? 20 : 13;
                Box(x - r, y, 2 * r + 1, 12, 0x473640);
                Box(x - r + 4, y, 4, 11, 0xaf9790);
                Box(x + r - 4, y, 2, 11, Warm);
                Oval(x, y, r, 3, 0xdac3ad);
                Oval(x, y, r - 2, 2, i == 0 ? 0x382631 : 0x776055);
            }
        }

        private void GuestBoom(int c)
        {
            // The guest arm is clamped to the near edge of the desk.
            int pivot = c - 58;
            BoomRail(c - 126, 100, pivot, 92, 0x753b39, 0xd78c69);
            Box(pivot - 3, 72, 6, 20, Ink);
            Box(pivot - 1, 72, 2, 20, 0x625763);
            BoomJoint(pivot, 92);
            BoomJoint(pivot, 72);
            PodcastMic(c - 40, 50, -1, 3);
        }
    }
}
