using System;

namespace Visualizer
{
    // Seats fill in a fixed order. Growth adds one person without shuffling
    // existing listeners or changing which fan holds a playback sign.
    internal static class Crowd
    {
        internal struct Seat
        {
            public int Arrival, Row, Index, X, Seed;
        }

        public const int Capacity = 75, FrontCapacity = 14;
        public const int WingAnchor = Stage.CenterShift / 2;
        public static readonly Seat[] Seats = new Seat[Capacity];
        public static readonly Seat[] Centered = new Seat[Capacity];
        // Index 0 checks a phone on the right. Friends 2 and 4 sit on the
        // left. The first six seats line up with the two sets of board positions.
        internal static readonly int[] CenterFront = {
            Mirror(144), 48, 144, Mirror(48), 96, Mirror(96),
            72, Mirror(72), 168, Mirror(168), 24, Mirror(24), 120, Mirror(120)
        };
        private static readonly int[] front = new int[Capacity + 1];

        public static int Mirror(int x) { return Stage.W - 1 - x; }

        static Crowd()
        {
            Fill(Seats, false);
            Fill(Centered, true);
        }

        private static void Fill(Seat[] seats, bool centered)
        {
            // Nearby friends first, then fill gaps and spread along the rail.
            // Rows 0–2 face the stage from the left. Rows 3–4 face it head-on.
            int[][] order = {
                new[] { 0, 5, 10, 2, 14, 7, 17, 12, 21, 3, 9, 19, 23, 1, 15, 6, 11, 20, 4, 16, 8, 22, 13, 18 },
                new[] { 0, 5, 3, 8, 11, 1, 14, 6, 16, 9, 4, 12, 2, 17, 7, 15, 10, 13 },
                new[] { 2, 0, 4, 1, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13 },
                new[] { 2, 6, 0, 9, 4, 7, 1, 5, 3, 8 },
                new[] { 1, 7, 4, 0, 5, 8, 2, 6, 3 }
            };
            int[] start = { 380, 357, 332, 365, 379 }, step = { -14, -19, -24, 28, 28 };
            int[] opening = centered ? new[] { 2, 2, 2, 2, 2, 2 } : new[] { 2, 1, 2, 3, 2 };
            var occupied = new int[order.Length];
            for (int n = 1; n <= Capacity; n++)
            {
                int row = 0;
                if (n <= opening.Length) row = opening[n - 1];
                else
                {
                    // Fill the row furthest below its share of the audience.
                    int largest = Int32.MinValue;
                    for (int r = 0; r < order.Length; r++)
                    {
                        int gap = n * order[r].Length - occupied[r] * Capacity;
                        if (gap > largest) { largest = gap; row = r; }
                    }
                }
                int i = order[row][occupied[row]++];
                int x = start[row] + step[row] * i;
                if (!centered) front[n] = occupied[2];
                else if (row >= 3) x -= Stage.CenterShift;
                else if (row == 2) x = CenterFront[i];
                else
                {
                    // Fill a pair at a time, skipping gaps so small crowds
                    // spread across both flanks before the seats fill in.
                    int place = occupied[row] - 1;
                    int slot = (place / 2 * 5) % (order[row].Length / 2);
                    x = (row == 0 ? 177 : 170) + step[row] * slot;
                    if (place % 2 != row) x = Mirror(x);
                }
                seats[n - 1] = new Seat { Arrival = n, Row = row, Index = i, X = x,
                    Seed = (i * 73 + row * 31 + i * i * 11) % 101 };
            }
            // Back to front, with consistent occlusion as gaps fill in.
            Array.Sort(seats, (a, b) => a.Row == b.Row ? a.Index - b.Index : a.Row - b.Row);
        }

        public static int FrontSeats(int attendance) { return front[attendance]; }

        public static int Lightsticks(int attendance)
        {
            int first = Progress.Attendance[1], full = Progress.Attendance[5];
            if (attendance < first) return 0;
            if (attendance >= full) return attendance;
            return 1 + (attendance - first) * attendance / (full - first);
        }
    }
}
