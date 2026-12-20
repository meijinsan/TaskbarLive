using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        public Lineup Band;

        // Rows run from the front edge (0) to the footlights (2).
        // A duo can face either way on a diagonal.
        internal static int FormationRow(int formation, int count, int slot)
        {
            if (formation == 2) return slot % 2 * 2;
            if (formation != 1) return 0;
            if (count == 2) return slot == 0 ? 2 : 0;
            if (slot == 0 || slot == count - 1) return 2;
            return count == 5 && slot != 2 ? 1 : 0;
        }

        private void Ensemble(Performance show, Idol idol)
        {
            if (Band == null || Band.Count < 2)
            {
                Dancer(show, idol);
                return;
            }
            double front = show.StagePosition;
            if (front <= 0) return;
            int count = Band.Count;
            // Keep the procession together until everyone is in position.
            for (int i = 0; front < 1 && i < count; i++)
            {
                if (!HasStand(Band.Shows[i])) continue;
                front = ApproachMark(front);
                break;
            }
            int spacing = count == 2 ? 76 : count == 3 ? 64 : count == 4 ? 52 : 44;
            int half = spacing * (count - 1) / 2;
            const int mid = Center + 6;
            // Keep the wing procession spaced even while crossing the edge
            // of the window. The rear entrance gets one shared set of doors.
            double shift = !show.SideStairs && show.Route == StageRoute.Wing ? (W + 52 - mid + half) * (1 - front) : 0;
            int doors = !show.SideStairs && show.Route == StageRoute.Rear ? BackDoors(front, half / 2 + 27) : 0;

            // Paint the back row first so the downstage instruments and
            // hands stay in front. Slot order always reads left to right.
            for (int row = 2; row >= 0; row--)
            for (int i = 0; i < count; i++)
            {
                if (FormationRow(Band.Formation, count, i) != row) continue;
                var s = Band.Shows[i];
                var star = Band.Members[i];
                int offset = i * spacing - half;
                int x = mid + offset;
                int y = Deck + (Band.Formation == 0 ? 0 : 1) - 5 * row;
                double scale = 1 - 0.10 * (count - 2) - 0.04 * row;
                if (front < 1 && show.SideStairs)
                {
                    WalkStairs(s, star, front, x, y, scale, mid - show.ExitSide * half);
                    continue;
                }
                // A short center-out ripple for lift and rear arrivals.
                // Keep both endpoints fixed so all members land on cue.
                double delay = Math.Abs(offset) / (double)half * 0.36;
                if (front < 1 && show.Route == StageRoute.Rear)
                {
                    double stagger = delay * Math.Max(0, front - DoorsOpen) * (1 - front);
                    RearStairs(s, star, front - stagger, doors, x, y, scale, offset / 2);
                    continue;
                }
                if (front < 1 && show.Route == StageRoute.Lift)
                {
                    StageLift(s, star, front - delay * front * (1 - front), x, y, scale, spacing / 2 - 4);
                    continue;
                }
                WingArrival(s, star, x + Round(shift), y, scale, shift / scale);
            }
        }
    }
}
