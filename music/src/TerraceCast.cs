using System;

namespace Visualizer
{
    // A house dance troupe belongs to the set. It has no roster slots,
    // instrument assignments, solo turns or share of the group's earnings.
    internal sealed class TerraceCast
    {
        internal readonly Idol[] Members = new Idol[4];
        internal readonly Performance[] Dancers = new Performance[4];
        internal readonly int Seed;
        private readonly int pickup;

        internal TerraceCast(int seed)
        {
            Seed = seed;
            var random = new Random(seed);
            int[] cuts = { 0, 1, 2, 4, 5, 6, 7, 8, 10, 12, 13 };
            int[] colors = { 0xff508f, 0x42efdd, 0xffac3c, 0xb2ef54, 0xbc88ff, 0x61c7ff };
            int[] hair = { 0x372747, 0x914957, 0xd89754, 0x8259ae, 0x2e4c78, 0x308181, 0xb7a0cb };
            int[] skirts = { 5, 7, 12, 14 };
            int skirt = skirts[random.Next(skirts.Length)];
            pickup = random.Next(1, 4) * 2;
            for (int i = 0; i < Members.Length; i++)
            {
                int accent = Idol.Fabrics.FromRgb(Take(random, colors, i));
                Members[i] = new Idol {
                    Style = Take(random, cuts, i), Hair = Idol.HairColors.FromRgb(Take(random, hair, i)),
                    Fringe = random.Next(1, Idol.Fringes.Length), Eye = random.Next(Idol.Eyes.Length),
                    Skin = random.Next(Idol.SkinColors.Length), Accessory = 0, AccessoryColor = accent,
                    PersonalOutfit = true, Outfit = skirt, Top = 6, TopColor = Idol.Fabrics.FromRgb(0x282541),
                    Fabric = accent, Shoes = 2, ShoeColor = Idol.Fabrics.FromRgb(0x343055)
                };
                Dancers[i] = new Performance { DanceOnly = true, MemberId = Roster.Capacity + i };
            }
        }

        // Pick without replacement so all four silhouettes and accents differ.
        private static int Take(Random random, int[] pool, int index)
        {
            int at = random.Next(index, pool.Length);
            int value = pool[at];
            pool[at] = pool[index];
            return value;
        }

        internal void Follow(Performance show, Lineup quartet)
        {
            // Echo the first vocalist's steps in two mirrored pairs. Even a
            // fully instrumental lineup drives the shared automatic dance.
            Performance guide = show;
            for (int i = 0; i < quartet.Count; i++)
                if (!quartet.Shows[i].PlayingInstrument) { guide = quartet.Shows[i]; break; }
            for (int i = 0; i < Dancers.Length; i++)
            {
                int offset = (guide.PhraseOffset + (i % 2 == 0 ? 0 : pickup)) & 7;
                Dancers[i].Follow(show, PerformanceMode.Vocals, offset);
                Dancers[i].DanceStyle = guide.PlayingInstrument ? 0 : guide.DanceStyle;
            }
        }
    }

    internal partial struct DancePose
    {
        // The free right hand answers the left. Hit a V on jumps, alternate
        // high and low diagonals, then gather the hand in for a turn.
        private static MicArm Answer(Drawing key, int count)
        {
            if (key.Motion == Move.Jump) return new MicArm(12, -7, 18, -18, 0, 0);
            if (key.Motion == Move.Turn || key.Motion == Move.Crouch)
                return new MicArm(12, 5, 5, 10, 0, 0);
            if (key.HandY < -10)
                return (count & 2) == 0 ? new MicArm(11, -7, 16, -17, 0, 0) : new MicArm(12, 6, 20, 12, 0, 0);
            if (key.HandY > 3) return new MicArm(13, -3, 18, -12, 0, 0);
            return (count & 1) == 0 ? new MicArm(13, 0, 23, -1, 0, 0) : new MicArm(14, 1, 14, -9, 0, 0);
        }

        internal MicArm OpenHand()
        {
            if (SquareHands || PocketMotion) return Microphone();
            MicArm a = Answer(Key, Count);
            if (Frame < 2) return a;
            MicArm b = Answer(Next, Count + 1);
            double t = Frame == 2 ? .10 : .58;
            return new MicArm(Between(a.ElbowX, b.ElbowX, t), Between(a.ElbowY, b.ElbowY, t),
                Between(a.X, b.X, t), Between(a.Y, b.Y, t), 0, 0);
        }
    }

    internal sealed partial class Stage
    {
        private TerraceCast terrace;
        private const int WingDeck = 45;

        private void FreeArm(Performance dancer, DancePose pose, int x, int y, int facing, int cloth, int skin)
        {
            var arm = dancer.Dancing ? pose.OpenHand() : new DancePose.MicArm(8, 7, 7, 14, 0, 0);
            int ex = x + facing * arm.ElbowX, ey = y + arm.ElbowY;
            int hx = x + facing * arm.X, hy = y + arm.Y;
            dancer.Joints.Place(Joint.MicElbow, ref ex, ref ey);
            dancer.Joints.Place(Joint.MicHand, ref hx, ref hy);
            Arm(x + 4 * facing, y, ex, ey, hx, hy, cloth, skin);
            if (dancer.Dancing && pose.SquareHands)
            {
                int dx = Math.Sign(arm.TipX) * 4, dyTip = Math.Sign(arm.TipY) * 4;
                if (Math.Abs(arm.TipX) > Math.Abs(arm.TipY)) dyTip = 0;
                else dx = 0;
                Bar(hx, hy, hx + dx, hy + dyTip, Ink, 1);
                Bar(hx, hy, hx + dx, hy + dyTip, skin);
                Bar(hx + 1, hy + 1, hx + 1 + dx, hy + 1 + dyTip, skin);
                return;
            }
            int dy = hy < y + 2 ? -1 : 1;
            Bar(hx, hy, hx + facing * 2, hy + dy * 3, Ink, 1);
            Bar(hx, hy, hx + facing * 2, hy + dy * 3, skin);
            Box(hx - 1, hy + dy, 3, 2, skin);
        }

        private void TerraceWings(Performance show, double on, int accent)
        {
            for (int side = -1; side <= 1; side += 2)
                DanceBalcony(TierCenter + side * 91, on, show.SceneBeat, show.ScenePulse, accent);
            if (show.StagePosition <= 0 || Band == null || Band.Count != 4) return;
            if (terrace == null || terrace.Seed != show.TerraceSeed)
                terrace = new TerraceCast(show.TerraceSeed);
            terrace.Follow(show, Band);
            for (int i = 0; i < terrace.Dancers.Length; i++)
            {
                int side = i < 2 ? -1 : 1;
                bool outer = (i & 1) == 1;
                int x = TierCenter + side * (outer ? 108 : 74);
                // Independent lifts retract behind the lips of the balconies.
                // Retrace the same path if music returns during the exit.
                double lift = Performance.Ease((show.StagePosition - (outer ? .26 : .17)) / .70);
                if (lift <= 0) continue;
                int drop = Round((1 - lift) * 41);
                CapturePerformer(terrace.Dancers[i], terrace.Members[i], 0);
                ProjectCel(x, WingDeck + drop, .52, .04, bottom: WingDeck + 1, mirror: side > 0);
            }
        }

        private void DanceBalcony(int x, double on, double beat, double pulse, int accent)
        {
            int trim = Mix(0x615484, accent, on);
            int bulb = Mix(0x5b4869, TierGold, on);
            int edge = Mix(0x565091, Ice, on * (.52 + pulse * .48));
            // A pair of narrow LED screens with rounded marquee corners.
            for (int u = -34; u <= 34; u++)
            {
                int bend = Math.Max(0, Math.Abs(u) - 26);
                int top = 6 + bend * bend / 10;
                int panel = Mix(0x161431, TierBlue, on * (.45 + .35 * Math.Cos(beat * 1.4 + u * .15)));
                Box(x + u, top, 1, WingDeck - top, Ink);
                if (Math.Abs(u) < 32) Box(x + u, top + 3, 1, WingDeck - top - 3, panel);
                Dot(x + u, top + 1, trim);
                if (u % 5 == 0) Box(x + u, top + 1, 2, 2, bulb);
            }
            for (int j = -1; j <= 1; j += 2)
            {
                Box(x + j * 33, 13, 1, 30, trim);
                for (int v = 15; v < 42; v += 6) Box(x + j * 33, v, 1, 2, edge);
                // Backlight the two silhouettes, especially dark hair and jackets.
                Glow(x + j * 17, 24, 19, Lilac, on * (.47 + .16 * pulse));
                for (int k = 0; k < 7; k++)
                {
                    int u = x + j * (3 + 4 * k);
                    int h = 1 + Round(on * (3 + 2 * Math.Cos(k * 1.2 + beat * 1.6) + 2 * pulse));
                    for (int v = 0; v < h; v++)
                        Box(u - 1, 40 - v * 2, 3, 1, Mix(TierBlue, trim, on * (.48 - .02 * v)));
                }
            }
            Box(x - 35, 42, 71, 11, Ink);
            Box(x - 34, 43, 69, 4, Mix(TierBlue, 0xa99acc, on));
            Box(x - 34, 43, 69, 1, trim);
            Box(x - 34, 46, 69, 1, edge);
            Box(x - 33, 48, 67, 4, TierBlue);
            for (int u = -30; u <= 30; u += 5)
            {
                double t = .5 + .5 * Math.Cos(u / 7.0 - beat * Math.PI);
                Box(x + u - 1, 49, 3, 2, Mix(bulb, edge, t));
            }
        }
    }
}
