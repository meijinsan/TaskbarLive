namespace Visualizer
{
    internal sealed partial class Stage
    {
        private const int HookX = Center - 14, HookY = 76;

        // StagePosition stays at 1 during the bow and the wait between songs.
        // Reading the same marks backwards lets her retrieve the headphones
        // on entry, even if playback restarts halfway through the handoff.
        private struct BoothCue
        {
            public const double Hooked = .50;
            public readonly double Reach, Lift, Lower, Hang, Release, Travel;
            public readonly double RightGrip;
            public double Lean { get { return Hang * (1 - Release); } }
            public double Dip { get { return Lift * (1 - Lower) + .6 * Lean; } }

            public double Turn(Performance show)
            {
                if (Travel == 0) return 0;
                // Face the direction of the next step. A mid-stride restart
                // takes a moment to turn her back toward the microphone.
                double direction = show.State == Act.Exit ? 1 :
                    show.SideStairs ? 1 - 2 * Performance.Ease(show.Age / .3) : -1;
                return Performance.Ease(Travel / .16) * (.5 + .5 * direction * show.ExitSide);
            }

            public int X(int head)
            {
                double carried = head - 5 * Lower;
                return HookX + Round((carried - HookX) * (1 - Hang));
            }

            public int Y(int head)
            {
                double carried = 65 + (head - 12 * Lift - 65) * (1 - Lower);
                return HookY + Round((carried - HookY) * (1 - Hang));
            }

            public BoothCue(double front)
            {
                Reach = Performance.Ease((1 - front) / .03);
                Lift = Performance.Ease((.97 - front) / .11);
                Lower = Performance.Ease((.86 - front) / .20);
                RightGrip = Reach * Performance.Ease((front - .65) / .10);
                Hang = Performance.Ease((.66 - front) / (.66 - Hooked));
                Release = Performance.Ease((Hooked - front) / .09);
                Travel = 1 - Performance.Ease(front / (Hooked - .09));
            }
        }

        private void StudioHands(BoothCue cue, int hx, int hy, int chest, int shoulder, int waist,
            double bow, int reach, double listen, int cloth, int skin, int swing = 0)
        {
            // Clear her hair with both hands, then slide the near hand from
            // the earcup to the band as the headphones pass her chest.
            int x = cue.X(hx), y = cue.Y(hy);

            double grip = cue.Reach * (1 - cue.Release);
            int left = chest - 8 - reach + Round(7 * bow) + swing, low = waist + 1 - reach * 2;
            left += Round((x - 10 * (1 - cue.Lower) + 3 * cue.Hang - left) * grip);
            low += Round((y + 2 - 13 * cue.Lower - low) * grip);
            int elbow = chest - 10 - Round((4 - 3 * cue.Lower) * grip) + swing / 2;
            int bendY = shoulder + 5 - Round((5 + 5 * cue.Dip - 10 * cue.Hang) * grip);
            Arm(chest - 4, shoulder, elbow, bendY,
                left, low, cloth, skin);

            int right = hx + 9 - Round(5 * bow) - swing, high = waist - Round((waist - hy - 2) * listen);
            right += Round((x + 10 - right) * cue.RightGrip);
            high += Round((y + 2 - high) * cue.RightGrip);
            int bend = Round(5 * listen + (5 - 6 * cue.Lower) * cue.RightGrip) - swing / 2;
            PlayingArm(chest, shoulder, chest + 10 + bend,
                shoulder + 6 - Round(4 * listen + (5 + 6 * cue.Dip) * cue.RightGrip),
                right, high, cloth, skin);
        }
    }
}
