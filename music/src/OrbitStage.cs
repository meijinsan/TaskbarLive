using System;

namespace Visualizer
{
    internal sealed partial class Performance
    {
        // The platform has its own brake. It holds through the curtain call
        // even if the next song starts immediately under the applause.
        private const double TravelTime = 1.05, SaluteTime = 1.14;
        private double lastStageBeat, callAt, backAt;
        internal double OrbitBeat { get; private set; }
        internal bool OrbitCall { get; private set; }
        internal double OrbitTime { get; private set; }
        internal double OrbitWalk { get { return Ease((OrbitTime - 0.18) / (TravelTime - 0.18)); } }

        partial void UpdateOrbit()
        {
            double moved = Math.Max(0, StageBeat - lastStageBeat);
            lastStageBeat = StageBeat;
            if (State == Act.Empty)
            {
                OrbitCall = false;
                OrbitTime = 0;
                return;
            }
            if (SongEnded)
            {
                // Another track can end during the first bow or while the
                // cast is walking back. Turn around at the current mark.
                if (!OrbitCall)
                    callAt = State == Act.Bow ? since : Math.Max(Now, arrivalAt + arrivalDuration);
                else if (Now >= backAt) callAt = Now - OrbitTime;
                OrbitCall = true;
                backAt = double.PositiveInfinity;
            }
            if (!OrbitCall)
            {
                OrbitBeat += moved;
                return;
            }
            // On a stair reversal, first return to the same five marks at
            // the lip. Short player pauses never enter the curtain call.
            if (State == Act.Live && double.IsInfinity(backAt))
                backAt = Math.Max(Now, callAt + CheerLength);
            OrbitTime = Now < backAt ? Math.Max(0, Now - callAt) :
                Math.Max(0, TravelTime - (Now - backAt));
            if (Now >= backAt + TravelTime) OrbitCall = false;
        }

        // This shallow copy shares the performer's visual joints so the last
        // live pose still eases into the walk. Only the drawing copy receives
        // the alternate bow clock and lowered equipment. No changes to roles,
        // playback state, the global exit deadline or the song detector.
        private Performance orbitActor;
        internal Performance OrbitPose(Performance clock, bool stand)
        {
            if (!clock.OrbitCall && (StagePosition >= 1 || SideStairs)) return this;
            if (orbitActor == null) orbitActor = (Performance)MemberwiseClone();
            var actor = orbitActor;
            actor.Follow(this, Part, PhraseOffset);
            actor.MemberId = MemberId;
            actor.Style = Style;
            actor.DanceStyle = DanceStyle;
            actor.InstrumentMix = InstrumentMix;
            if (stand) actor.InstrumentMix *= 1 - Ease(clock.OrbitTime / 0.2);
            if (SideStairs) return actor;
            if (StagePosition < 1)
            {
                actor.Route = StageRoute.Lift;
                return actor;
            }
            actor.Route = StageRoute.Wing;
            actor.Enter(Act.Bow, (clock.OrbitTime - TravelTime) * BowLength / SaluteTime);
            return actor;
        }
    }

    internal sealed partial class Stage
    {
        private const int HubX = Center + 5, HubY = 82, OrbitRadius = 86;
        private const double Turn = 2 * Math.PI;
        private struct OrbitMark
        {
            public int Slot, X, Y;
            public double Depth, Scale, Distance;
        }
        private readonly OrbitMark[] orbitOrder = new OrbitMark[5];

        // Use the rear seam of the circle to unroll the five positions in
        // order. The two farthest upstage come round the sides of the tower
        // instead of cutting through it or swapping places on the way in.
        private static OrbitMark OrbitPosition(int slot, double bearing, double walk)
        {
            double sector = Turn / 5;
            // Derive the permutation once from the shared bearing. Rounding
            // independently per player could duplicate a mark at a seam.
            double origin = (bearing + Math.PI) % Turn;
            int first = (int)(origin / sector);
            int rank = (first + slot) % 5 - 2;
            double start = (rank - first) * sector + origin - sector * 0.5;
            double finish = Math.Asin(rank / 2.0);
            double angle = start + (finish - start) * walk;
            double front = Math.Cos(angle);
            double settle = Performance.Ease((walk - 0.55) / 0.45);
            double depth = front + (1 - front) * settle;
            double distance = Math.Abs(finish - start) * OrbitRadius + 16 * (1 - Math.Cos(finish));
            return new OrbitMark {
                Slot = slot, X = HubX + Round(OrbitRadius * Math.Sin(angle)),
                Y = HubY + Round((Deck - HubY) * depth),
                Depth = depth, Scale = 0.66 + 0.13 * depth - 0.08 * settle,
                Distance = distance * Math.Min(walk, 1 - walk)
            };
        }

        private void OrbitStage(Performance show, Idol idol)
        {
            double bearing = (show.OrbitBeat % 32) * (Turn / 32);
            double on = show.StagePosition * (0.6 + 0.4 * Math.Max(show.Motion, show.Applause));
            int color = ConcertColor == 0 ? 0xff2d68 : ConcertColor;
            OrbitHall(show.StageBeat, on, show.ScenePulse, color);
            Turntable(bearing, on, show.ScenePulse, color);
            int count = show.State == Act.Empty || Band == null ? 0 : Band.Count;
            for (int i = 0; i < count; i++)
            {
                OrbitMark mark = OrbitPosition(i, bearing, show.OrbitWalk);
                int j = i;
                while (j > 0 && orbitOrder[j - 1].Depth > mark.Depth)
                {
                    orbitOrder[j] = orbitOrder[j - 1];
                    j--;
                }
                orbitOrder[j] = mark;
            }
            // The LED pillar occupies the center of the turntable. It
            // occludes upstage members, including their stands and instruments.
            int next = 0;
            while (next < count && orbitOrder[next].Depth < 0)
                OrbitPlayer(show, orbitOrder[next++]);
            OrbitTower(bearing, on, show.ScenePulse, color, show.OrbitWalk);
            while (next < count) OrbitPlayer(show, orbitOrder[next++]);
        }

        private void OrbitPlayer(Performance show, OrbitMark mark)
        {
            var s = Band.Shows[mark.Slot];
            var actor = s.OrbitPose(show, HasStand(s));
            var star = Band.Members[mark.Slot];
            if (show.SideStairs)
            {
                WalkStairs(actor, star, show.StagePosition, mark.X, mark.Y, mark.Scale,
                    HubX - show.ExitSide * OrbitRadius);
                return;
            }
            if (show.StagePosition < 1)
            {
                StageLift(actor, star, show.StagePosition, mark.X, mark.Y, mark.Scale, 22);
                return;
            }
            CapturePerformer(actor, star, mark.Distance / mark.Scale);
            ProjectCel(mark.X, mark.Y, mark.Scale, 0.16 * (1 - mark.Depth));
        }
    }
}
