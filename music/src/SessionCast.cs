using System;

namespace Visualizer
{
    internal sealed partial class Performance
    {
        // A drawing-only copy keeps the house pianist focused on the keys
        // even if the saved part is vocals or piano hasn't been purchased.
        internal void FollowSession(Performance clock, bool pianist)
        {
            Follow(clock, PerformanceMode.Vocals, 0);
            if (!pianist) return;
            Mode = Part = PerformanceMode.Piano;
            vocalTime = 0;
        }
    }

    internal sealed partial class Stage
    {
        // These two venues have their own blocking. Use the regular wardrobe,
        // face and vocal gate, without changing the members' normal assignments.
        private enum SessionPart { Studio, Crooner, Pianist }
        private Performance sessionVoice;
        private int[] sessionFade;

        private void SessionActor(Performance show, Idol star, SessionPart role)
        {
            double front = show.StagePosition;
            if (front <= 0) return;
            bool studio = role == SessionPart.Studio, piano = role == SessionPart.Pianist;
            greeting = new Greeting(show, piano ? 1 : 0);
            int target = Center + (studio ? 11 : piano ? 52 : -35);
            int side = studio ? show.ExitSide : piano ? 1 : -1;
            // In the booth the performer emerges from behind a monitor.
            // At the club each performer takes the stairs on her own side.
            var cans = studio ? new BoothCue(front) : default(BoothCue);
            double travel = studio ? cans.Travel : 1 - Performance.Ease((front - .29) / .54);
            double turn = studio ? cans.Turn(show) : 0;
            double stairs = studio ? 0 : 1 - Performance.Ease((front - .10) / .19);
            int x = target + Round((Tread(side, 0).X - target) * travel + side * stairs * Run * Treads);
            int floor = studio ? Deck - 11 : Deck + Round(travel * 4 + stairs * Drop * Treads);
            double sit = studio ? 0 : Performance.Ease((front - .76) / .24);
            double playing = show.Motion * (studio ? 1 - cans.Reach : Performance.Ease((front - .81) / .19));
            double beat = show.SceneBeat, bow = show.Bow;
            double sway = Math.Sin(beat * Math.PI * .5) * playing;
            double walk = Math.Sin((Math.Abs(target - x) + stairs * 44) * Math.PI / 19);
            int waist = floor - 24 - Round((piano ? -1 : 13) * sit + Math.Abs(walk) * 2);
            int chest = x + Round(sway * 2 - bow * 5 - (piano ? 7 * sit : 0) - 5 * cans.Lean);
            int shoulder = waist - 12 + Round(5 * bow + playing * Math.Sin(beat * Math.PI) * .9);
            int hx = chest - 1 + Round(sway - 3 * bow + 2 * turn), hy = shoulder - 10 + Round(8 * bow);
            hy += Round(3 * cans.Dip) + greeting.Nod;
            int drift = Round(playing * Math.Sin(beat * Math.PI * .5 - .9) * 3 + walk * 2);

            // Fade on the last step only. The same coordinates run in reverse
            // on a mid-exit restart, including the climb onto the piano.
            double alpha = Performance.Ease(front / .14);
            if (alpha < 1) CaptureSessionTile(x);
            instrumentOwner = star;
            wornCostume = PreviewGroupCostume || !star.PersonalOutfit ? Costume : 0;
            int skin = Idol.SkinColors[star.Skin], hair = Idol.HairColors[star.Hair];
            int fabric = wornCostume == 0 ? Idol.Fabrics[star.Fabric] : CostumeColors[wornCostume];
            int cloth = wornCostume == 0 && star.TopColor >= 0 ? Idol.Fabrics[star.TopColor] : fabric;
            int skirt = wornCostume == 0 && star.BottomColor >= 0 ? Idol.Fabrics[star.BottomColor] : fabric;
            int top = star.Top < 0 ? star.Outfit : star.Top;
            int hem = star.Bottom < 0 ? star.Outfit : star.Bottom;
            if (sit < .2) Oval(x, floor, 12, 1, studio ? 0xb7bdcf : 0x240f2a);
            HairBack(star, hx, hy, drift, hair, fabric, bow);
            if ((star.Traits & 2) != 0)
                HorseTail(x, waist, drift, 1, hair, HairShine(star, hair, .5));
            if (wornCostume != 0) Train(x, waist, drift, beat, playing > .5);
            else if (Idol.IsKao(hem)) KaoTails(hem, x, waist, skirt, drift, sit);
            else if (top == 10 || hem == 11) Cape(top == 10 ? cloth : skirt, x, waist, drift, top == 10);

            for (int leg = -1; leg <= 1; leg += 2)
            {
                // The singer swings from two fixed knees. Her heels rise on
                // each arc, a fraction of a beat apart. The pianist pedals.
                double angle = playing * Math.Sin(beat * Math.PI * .5 + leg * .39);
                int footX = x + leg * 5 + Round(leg * walk * 8 * (1 - sit));
                int lift = Round(Math.Max(0, -leg * walk) * 6);
                int kneeX = x + leg * 4 - lift / 2 + Round((piano ? -10 : 3) * sit);
                int kneeY = waist + 11 - Round((piano ? 5 : 2) * sit) - lift / 2;
                int footY = floor - 2 - lift;
                footX += Round((piano ? -10 : 3 + 9 * angle) * sit);
                footY -= Round((piano ? leg > 0 ? 2 * show.ScenePulse : 0 : 13 + 4 * angle * angle) * sit);
                int baseX = x + leg * 3;
                Bar(baseX, waist, kneeX, kneeY, Ink, 2);
                Bar(kneeX, kneeY, footX, footY, Ink, 2);
                Bar(baseX, waist, kneeX, kneeY, Mix(skin, Rose, .25), 1);
                Bar(kneeX - 1, kneeY - 3, kneeX - 1, kneeY, skin);
                if (wornCostume == 0 && hem == 3)
                    TrackLeg(baseX, waist, kneeX, kneeY, footX, footY, leg, skirt);
                int toe = sit > .5 ? piano ? -1 : 1 : leg;
                if (studio && travel > .06) toe = turn > .5 ? 1 : -1;
                Shoe(star, kneeX, kneeY, footX, footY, toe, footY, skin, fabric);
                if (wornCostume == 0 && FittedLegs(hem))
                    TrouserLeg(hem, baseX, waist, kneeX, kneeY, footX, footY, leg, skirt);
            }
            var motion = new HemMotion(.36 * sway + .22 * walk, Round(4 * walk), 0, drift,
                piano ? -sit : sit);
            if (piano) JazzHand(show, -1, x, chest, shoulder, waist, sit, Mix(cloth, Ink, .2), skin);
            if (wornCostume == 0)
                Body(star, chest, shoulder, x, waist, cloth, skirt, skin, Mix(cloth, White, .56), motion);
            else Couture(chest, shoulder, x, waist, cloth, skin, motion);

            if (sessionVoice == null) sessionVoice = new Performance(choreographySeed: 32);
            sessionVoice.FollowSession(show, piano);
            if (piano)
            {
                JazzHand(show, 1, x, chest, shoulder, waist, sit, cloth, skin);
                Face(star, hx, hy, sessionVoice, bow, skin, hair, fabric, -1);
            }
            else
            {
                int reach = Round(playing * (1 + Math.Sin(beat * Math.PI * .25)) * 3);
                if (studio)
                {
                    // A wardrobe headset comes off with the studio headphones.
                    if (star.Accessory == 1 && cans.Lift > 0)
                    {
                        star = star.Copy();
                        star.Accessory = 3;
                    }
                    double listen = playing * Performance.Ease((1 + Math.Cos(beat * Math.PI / 4)) * .75);
                    // The bow puts her head in front of her folded hands.
                    if (bow > 0)
                        StudioHands(cans, hx, hy, chest, shoulder, waist, bow, reach, listen, cloth, skin);
                    Face(star, hx, hy, sessionVoice, bow + .4 * cans.Dip, skin, hair, fabric,
                        turn > .5 ? 1 : -1, turn > .25 && turn < .75);
                    if (front > BoothCue.Hooked) StudioCans(cans.X(hx), cans.Y(hy));
                    if (bow == 0)
                        StudioHands(cans, hx, hy, chest, shoulder, waist, bow, reach, listen, cloth, skin, Round(4 * walk));
                }
                else
                {
                    PlayingArm(chest, shoulder, chest + 10, shoulder + 6, x + 13 + reach / 2,
                        waist + 3 - reach, cloth, skin);
                    Face(star, hx, hy, sessionVoice, bow, skin, hair, fabric, -1);
                    JazzMicrophone(chest, shoulder, hx, hy, cloth, skin, sit * (1 - bow));
                }
            }
            if (alpha < 1) FadeSessionTile(x, alpha);
        }

        private void CaptureSessionTile(int x)
        {
            int left = Math.Max(0, Math.Min(W - 64, x - 32));
            if (sessionFade == null) sessionFade = new int[64 * H];
            for (int row = 0; row < H; row++)
                Array.Copy(pixels, row * W + left, sessionFade, row * 64, 64);
        }

        private void FadeSessionTile(int x, double alpha)
        {
            int left = Math.Max(0, Math.Min(W - 64, x - 32));
            for (int row = 0; row < H; row++)
            for (int i = 0; i < 64; i++)
            {
                int at = row * W + left + i;
                int bg = sessionFade[row * 64 + i], fg = pixels[at];
                if (bg == fg) continue;
                int opacity = Round(((uint)fg >> 24) * alpha + ((uint)bg >> 24) * (1 - alpha));
                pixels[at] = (opacity << 24) | Mix(bg, fg, alpha);
            }
        }
    }
}
