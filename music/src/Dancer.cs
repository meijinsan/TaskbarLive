using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        // Draw at the front of the deck. StageRoutes projects the same
        // costume, hairstyle and instrument onto every route.
        private void Performer(Performance s, Idol star, double remaining, StairStep stair = default(StairStep))
        {
            const int x = Center;
            instrumentOwner = star;
            wornCostume = PreviewGroupCostume || !star.PersonalOutfit ? Costume : 0;
            var joints = s.Joints;
            joints.Begin(s);
            bool sideWalk = remaining > 0 && s.SideStairs;
            bool crossing = stair.Crossing != 0;
            bool liftRide = !sideWalk && remaining > 0 && s.Route == StageRoute.Lift;
            bool stairs = !sideWalk && remaining > 0 && s.Route == StageRoute.Rear;
            bool walk = remaining > 0 && !liftRide;
            bool leaving = walk && s.State == Act.Exit && remaining > 3;
            bool back = stairs && leaving;
            bool live = s.Dancing && !crossing;
            greeting = new Greeting(s, s.MemberId);
            bool instrument = s.PlayingInstrument;
            bool solo = s.DanceSolo && !crossing;
            double beat = s.Sound.Beats, bow = s.Bow;
            var pose = s.Pose;
            var playing = live && instrument ? PlayingPose.At(s) : default(PlayingPose);
            var move = live && !Waving && s.HasFretboard && s.InstrumentMix >= .99 && islandRig == 1
                ? GuitarMove.At(s, NeckSide, ref playing) : default(GuitarMove);
            back |= move.Away;
            bool reverse = back || (live && !Waving && !instrument && (pose.Back || pose.TurnRight));
            int facing = reverse ? -1 : 1;
            var drawing = instrument ? playing.Body : pose.Vocal();
            // Measure the gait in unscaled sprite pixels from the final
            // footprint. The planted boot moves exactly against the scroll
            // while its partner swings through. A reversal retraces the step.
            int stance = instrument ? 9 : 5;
            double stride = (stairs ? 18 : 24) + s.MemberId * 3 % 5;
            double phase = walk ? (remaining + stride / 2 - stance) % (2 * stride) : 0;
            double spread = stride / 2 - Math.Min(phase, 2 * stride - phase);
            double weight = walk ? Performance.Ease(remaining / 10) : 0;
            double swing = walk ? Math.Sin(phase * Math.PI / stride) * weight : 0;
            double step = walk ? spread * 2 / stride * weight : live ? drawing.Lean / 3.0 : 0;
            int direction = leaving || reverse ? 1 : -1;
            if (live && s.Part == PerformanceMode.Violin) direction = NeckSide;
            if (move.Spin > 0) direction = move.Spin < .5 ? 1 : -1;
            if (sideWalk || crossing)
            {
                swing = stair.Swing;
                step = stair.Sway;
                if (crossing) direction = stair.Crossing;
                else if (remaining > 3) direction = leaving ? s.ExitSide : -s.ExitSide;
            }
            int hop = live ? Math.Min(drawing.LeftLift, drawing.RightLift) : 0;
            int hipX = x + (live ? drawing.Hip : Round(step * 2));
            int hipY = Deck - 24 + (live ? drawing.Dip : -Round(Math.Abs(swing) * 2));
            int cx = hipX + (live ? drawing.Lean : crossing ? 2 * direction : -1 - Round(step + 4 * bow));
            int cy = hipY - 12 + Round(6 * bow);
            int hx = cx + Round(step - 4 * bow) + (walk && !sideWalk ? -1 : direction);
            int hy = cy - 10 + Round(8 * bow) + playing.Chin;
            hy += greeting.Nod;
            // Work in stage coordinates so a change of lean or facing
            // cannot pull the hands or the microphone across the body.
            joints.Place(Joint.Hip, ref hipX, ref hipY);
            joints.Place(Joint.Chest, ref cx, ref cy);
            joints.Place(Joint.Head, ref hx, ref hy);
            int skin = Idol.SkinColors[star.Skin];
            int fabric = wornCostume == 0 ? Idol.Fabrics[star.Fabric] : CostumeColors[wornCostume];
            int cloth = wornCostume == 0 && star.TopColor >= 0 ? Idol.Fabrics[star.TopColor] : fabric;
            int skirt = wornCostume == 0 && star.BottomColor >= 0 ? Idol.Fabrics[star.BottomColor] : fabric;
            int topStyle = wornCostume == 0 ? (star.Top < 0 ? star.Outfit : star.Top) : 0;
            int hemStyle = wornCostume == 0 ? (star.Bottom < 0 ? star.Outfit : star.Bottom) : 0;
            int hair = Idol.HairColors[star.Hair];
            int drift = crossing ? -direction * 3 + Round(step) : live ? (instrument ? playing.Drift : pose.FollowThrough()) :
                walk ? Round(step * 2 - swing * 2) : 0;
            drift = joints.Value(Joint.Drift, drift);
            int light = Mix(cloth, White, 0.56);
            if (!liftRide) FootShadow(live ? x + (drawing.Left + drawing.Right) / 2 : x, hop, Deck + stair.Floor);
            if (solo && s.Motion > 0.8)
            {
                if (pose.FootHit(true)) StepLight(x + drawing.Left, -1, Aqua, pose.Frame);
                if (pose.FootHit(false)) StepLight(x + drawing.Right, 1, Rose, pose.Frame);
            }
            bool amp = s.UsesAmp && remaining == 0;
            if (amp && move.Braced) GuitarAmp(s);
            if (move.Behind) Guitar(s, cx, cy, hipX, hipY, cloth, skin, playing.Angle, move);
            HairBack(star, hx, hy, drift, hair, fabric, bow);
            if ((star.Traits & 2) != 0)
                HorseTail(hipX, hipY, drift, facing, hair, HairShine(star, hair, 0.5));
            if (wornCostume != 0) Train(hipX, hipY, drift, beat, live);
            else if (Idol.IsKao(hemStyle)) KaoTails(hemStyle, hipX, hipY, skirt, drift);
            else if (topStyle == 10 || hemStyle == 11)
                Cape(topStyle == 10 ? cloth : skirt, hipX, hipY, drift, topStyle == 10);
            if (back && instrument) PlayPart(s, cx, cy, hipX, hipY, cloth, skin, playing.Angle, move);
            int highKnee = 0;

            // Draw the crossing boot last so the shin passes in front of the support leg.
            int farLeg = live && !instrument && drawing.FrontLeg > 0 ? -1 : 1;
            for (int leg = 0; leg < 2; leg++)
            {
                int side = leg == 0 ? farLeg : -farLeg;
                int lift = live ? (side < 0 ? drawing.LeftLift : drawing.RightLift) :
                    walk ? Round((stairs ? 6 : 5) * Math.Max(0, -side * swing)) : 0;
                int footX = x + (live ? (side < 0 ? drawing.Left : drawing.Right) :
                    stairs ? side * facing * Round(stance + (5 - stance) * weight) + Round(step) :
                    walk ? Round(side * spread) : side * stance);
                int footY = Deck - 2 - lift;
                if (sideWalk || crossing)
                {
                    var boot = side < 0 ? stair.Left : stair.Right;
                    footX = x + boot.X;
                    footY = Deck - 2 + boot.Y;
                }
                joints.Place(side < 0 ? Joint.LeftFoot : Joint.RightFoot, ref footX, ref footY);
                lift = Deck - 2 - footY;
                highKnee += lift * Math.Sign(footX - hipX);
                int bend = Math.Max(0, lift + (live ? drawing.Dip : 0));
                int legX = hipX + side * facing * 3;
                int bendToward = playing.Style == PlayingStyle.Wide || move.Braced ? side : direction;
                if (solo && lift > 0) bendToward = footX < hipX ? -1 : 1;
                bool pocket = live && !instrument && pose.PocketStep;
                int flex = pocket ? (side < 0 ? drawing.LeftKnee : drawing.RightKnee) :
                    bendToward * Math.Min(7, (bend + 1) / 2);
                // A heel flick folds the shin behind a low knee. On the
                // forward swing the knee rises ahead of the toe.
                int rise = 0, pitch = 0;
                if (pocket && lift > 0)
                {
                    double backFlick = Performance.Ease((side * (footX - hipX) - 5) / 9.0);
                    rise = Round(lift * (.15 - .62 * backFlick));
                    // Point down behind the knee and flex up on extension.
                    double kick = Performance.Ease((-side * (footX - hipX) - 5) / 10.0);
                    pitch = Round((backFlick - 2 * kick) * Performance.Ease((lift - 3) / 8.0));
                }
                joints.Place(side < 0 ? Joint.LeftKnee : Joint.RightKnee, ref flex, ref rise);
                int kneeX = (legX + footX) / 2 + flex, kneeY = (hipY + footY) / 2 - rise;
                int toe = crossing || (walk && !stairs && remaining > 3) ? direction : side * facing;
                if (pocket) toe = side < 0 ? drawing.LeftToe : drawing.RightToe;
                Bar(legX, hipY, kneeX, kneeY, Ink, 2);
                Bar(kneeX, kneeY, footX, footY, Ink, 2);
                Bar(legX, hipY, kneeX, kneeY, Mix(skin, Rose, 0.28), 1);
                Bar(kneeX - 1, kneeY - 3, kneeX - 1, kneeY, skin);
                if (hemStyle == 3) TrackLeg(legX, hipY, kneeX, kneeY, footX, footY, side * facing, skirt);
                int toeY = footY + (solo && pose.HeelDig && Math.Abs(footX - x) >= 16 ? -2 : pitch);
                Shoe(star, kneeX, kneeY, footX, footY, toe, toeY, skin, fabric);
                if (FittedLegs(hemStyle))
                    TrouserLeg(hemStyle, legX, hipY, kneeX, kneeY, footX, footY, side * facing, skirt);
            }

            if (amp && !move.Braced) GuitarAmp(s);
            // Let the sash and pleats lag a change in weight by one drawing.
            if (hemStyle < 3)
            {
                int tail = hipX + 12 - drift;
                Bar(hipX + 3, hipY - 1, tail, hipY + 3, Mix(skirt, Ink, 0.26), 1);
                Bar(tail, hipY + 2, tail + 3, hipY + 8 + Round(step * 3), skirt, 1);
                Dot(tail + 4, hipY + 8 + Round(step * 3), Gold);
            }
            int ex = cx - 8, ey = cy + 6, handX = hipX - 7, handY = hipY + 2;
            if (live && !instrument)
            {
                ex = cx + drawing.ElbowX * facing; ey = cy + drawing.ElbowY;
                handX = cx + drawing.HandX * facing; handY = cy + drawing.HandY;
            }
            else if (walk)
            {
                ex = cx - 8 * facing;
                handX = hipX - facing * (7 - Round(step * 6));
                handY += Round(step * 2);
            }
            else if (liftRide && !instrument)
            {
                double reach = Performance.Ease(remaining / 22);
                double wave = Math.Sin(remaining * Math.PI / 10);
                ex -= Round(4 * reach);
                ey -= Round(12 * reach);
                handX -= Round((10 - 3 * wave) * reach);
                handY -= Round(32 * reach);
            }
            // The free hand travels over the skirt to meet the mic hand
            // on the low, crossed-wrist finish.
            bool clasp = live && !instrument && pose.PocketStep && !Waving && drawing.HandY > 12;
            if (!instrument)
            {
                joints.Place(Joint.Elbow, ref ex, ref ey);
                joints.Place(Joint.Hand, ref handX, ref handY);
                if (Waving)
                    WaveArm(cx, cy, ex, ey, handX, handY, cloth, skin, -1);
                else if (!clasp)
                {
                    Arm(cx - 4 * facing, cy, ex, ey, handX, handY, cloth, skin);
                    if (live) Gesture(drawing, handX, handY, skin);
                }
                if (liftRide && handY < cy) Box(handX - 1, handY - 3, 2, 3, skin);
            }
            double pleats = live ? step * 0.5 - drift * 0.12 : step;
            var motion = new HemMotion(pleats, highKnee, hop, drift);
            if (wornCostume == 0) Body(star, cx, cy, hipX, hipY, cloth, skirt, skin, light, motion);
            else Couture(cx, cy, hipX, hipY, cloth, skin, motion);
            if (clasp) Arm(cx - 4, cy, ex, ey, handX, handY, cloth, skin);
            if (instrument && !back)
            {
                // The conductor sweeps the light over her forehead. Keep
                // the raised wrist and handle visible across the hairline.
                if (s.Part == PerformanceMode.Lightstick && s.LightstickSolo && !Waving && BatonMark.At(s).Blend > .5)
                {
                    Face(star, hx, hy, s, bow, skin, hair, fabric, direction, playing.Front, playing.Wink);
                    Conduct(s, cx, cy, cloth, skin);
                    return;
                }
                if (move.Behind) ReachForGuitar(cx, cy, cloth, skin, move);
                else PlayPart(s, cx, cy, hipX, hipY, cloth, skin, crossing ? 42 : playing.Angle, move);
                Face(star, hx, hy, s, bow, skin, hair, fabric, direction, playing.Front, playing.Wink);
                if (s.Part == PerformanceMode.Saxophone) SaxReed(s, cx, cy, hx, hy, playing.Front);
                else if (s.Part == PerformanceMode.Trumpet || s.Part == PerformanceMode.Trombone ||
                    s.Part == PerformanceMode.Flute) WindMouthpiece(s, cx, cy, hx, hy, playing.Front);
                return;
            }
            if (back || (live && !Waving && pose.Back))
            {
                // Cover the neckline with crossed straps and a waist bow.
                Box(cx - 3, cy - 2, 7, 11, Mix(cloth, Ink, 0.25));
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(cx + side * 3, cy, cx - side * 3, cy + 7, light);
                    Oval(hipX + side * 4, hipY, 3, 2, Ink);
                    Oval(hipX + side * 4, hipY, 2, 1, light);
                }
                TurnAway(star, hx, hy, hair, fabric, drift);
                if (instrument) return;
            }
            else if (bow < 0.25) Face(star, hx, hy, s, bow, skin, hair, fabric, direction);

            if (s.DanceOnly || s.DanceHeadset)
            {
                FreeArm(s, pose, cx, cy, facing, cloth, skin);
                if (bow >= 0.25) Face(star, hx, hy, s, bow, skin, hair, fabric, direction);
                return;
            }
            var arm = live ? pose.Microphone() : new DancePose.MicArm(8, 7, 7 + Round(2 * bow), 12, 2, -5);
            int gripX = cx + facing * arm.X, gripY = cy + arm.Y;
            int micX = gripX + facing * arm.TipX, micY = gripY + arm.TipY;
            int elbowX = cx + facing * arm.ElbowX, elbowY = cy + arm.ElbowY;
            joints.Place(Joint.MicElbow, ref elbowX, ref elbowY);
            joints.Place(Joint.MicHand, ref gripX, ref gripY);
            joints.Place(Joint.MicTip, ref micX, ref micY);
            int endX = gripX - Math.Sign(micX - gripX) * 2, endY = gripY - Math.Sign(micY - gripY) * 2;
            if (!live) endX = gripX - 1;
            Arm(cx + 4 * facing, cy, elbowX, elbowY, gripX, gripY, cloth, skin);
            HandheldMic(micX, micY, endX, endY);
            Box(gripX - 1, gripY, 3, 2, skin);
            Dot(gripX, gripY + 2, Gold);
            if (bow >= 0.25) Face(star, hx, hy, s, bow, skin, hair, fabric, direction);
        }

        // Follow the lower leg when a dancer bends her knee or lifts a heel.
        private void Shoe(Idol star, int kneeX, int kneeY, int x, int y, int toe, int toeY, int skin, int fabric)
        {
            int style = wornCostume == 0 ? star.Shoes : 0;
            bool dyed = wornCostume == 0 && star.ShoeColor >= 0;
            int color = dyed ? Idol.Fabrics[star.ShoeColor] : fabric;
            if (style >= 3)
            {
                StageShoe(style, kneeX, kneeY, x, y, toe, toeY, color);
                return;
            }
            if (style == 0)
            {
                int hem = star.Bottom < 0 ? star.Outfit : star.Bottom;
                if (wornCostume == 0 && Idol.IsKao(hem))
                {
                    int dye = star.BottomColor < 0 ? fabric : Idol.Fabrics[star.BottomColor];
                    KaoBoot(hem, kneeX, kneeY, x, y, toe, toeY, dye, dyed ? color : -1);
                    return;
                }
                int boot = dyed ? color : wornCostume == 1 ? 0x344094 : wornCostume == 2 ? 0xb72d51 :
                    wornCostume == 0 && star.Outfit == 1 ? 0x4a4973 : 0xfff6fa;
                int trim = dyed ? Mix(boot, White, 0.64) : color;
                Bar(kneeX, kneeY, x, y, Mix(boot, Steel, 0.36), 1);
                Bar(kneeX - 1, kneeY, x - 1, y, boot);
                Box(kneeX - 1, kneeY, 3, 2, trim);
                Box(x - 2 + toe, toeY, 5, 3, Ink);
                Box(x - 1, y - 2, 3, 4, boot);
                Box(x - 1 + toe * 2, toeY + 1, 3, 1, trim);
                Dot(x, y - 2, Gold);
                return;
            }
            bool trainer = style == 1;
            int ankleX = x + (kneeX - x) / (trainer ? 3 : 2);
            int ankleY = y + (kneeY - y) / (trainer ? 3 : 2);
            Bar(kneeX, kneeY, x, y, trainer ? White : skin, 1);
            Bar(ankleX, ankleY, x, y, Ink, 2);
            Bar(ankleX, ankleY, x, y, color, 1);
            Box(ankleX - 2, ankleY, 5, 1, trainer ? color : Gold);
            int tip = x + toe;
            Box(tip - 3, toeY - 1, 7, 4, Ink);
            Box(tip - 2, toeY, 5, 1, color);
            if (trainer)
            {
                Box(tip - 2, toeY + 1, 5, 1, White);
                Box(x - 1, y - 2, 3, 1, Ice);
                Dot(x + toe * 3, toeY, White);
            }
            else
            {
                Box(tip - 2, toeY + 1, 5, 1, Mix(color, Ink, 0.6));
                Box(tip - 2, toeY - 1, 4, 1, color);
                Dot(x, y - 1, White);
                Dot(tip + toe * 2, toeY, Gold);
            }
        }

        private void PlayPart(Performance s, int cx, int cy, int hipX, int hipY, int cloth, int skin, int angle, GuitarMove move)
        {
            switch (s.Part)
            {
                case PerformanceMode.Keytar: Keytar(s, cx, cy, hipX, hipY, cloth, skin, angle); break;
                case PerformanceMode.Drums: Drums(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Piano: StagePiano(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Violin: Violin(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Tambourine: Tambourine(s, cx, cy, cloth, skin); break;
                case PerformanceMode.DJ: Decks(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Saxophone: Saxophone(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Harp: Harp(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Cowbell: Cowbell(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Maracas: Maracas(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Trumpet:
                case PerformanceMode.Trombone: Brass(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Flute: Flute(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Accordion: Accordion(s, cx, cy, cloth, skin); break;
                case PerformanceMode.Lightstick: Conduct(s, cx, cy, cloth, skin); break;
                case PerformanceMode.DualLightsticks: DualLightsticks(s, cx, cy, cloth, skin); break;
                // Electric and acoustic guitars, bass and banjo share fingering geometry.
                default: Guitar(s, cx, cy, hipX, hipY, cloth, skin, angle, move); break;
            }
        }

        private void StepLight(int x, int side, int color, int frame)
        {
            // Light the landing only. Leave the floor clear under a lifted heel.
            int width = frame == 0 ? 8 : 6;
            Oval(x, Deck, width, 2, Mix(0x302053, color, 0.55));
            Box(x - width + 1, Deck, width * 2 - 1, 2, color);
            Box(x - 4, Deck + 1, 9, 1, White);
            if (frame == 0) Spark(x + side * 7, Deck - 4, 1, color);
        }

        private void FootShadow(int x, int hop, int y = Deck, double scale = 1)
        {
            Oval(x, y, Round((13 - hop / 2) * scale), 1, 0x514275);
            Oval(x, y, Round((8 - hop / 3) * scale), 1, 0x29204b);
        }

        private void Gesture(DancePose.Drawing pose, int x, int y, int skin)
        {
            switch (pose.Fingers)
            {
                case DancePose.Hand.Blade:
                    Box(x - 5, y - 1, 6, 4, Ink);
                    Box(x - 4, y, 5, 2, skin);
                    break;
                case DancePose.Hand.Stop:
                    Box(x - 1, y - 5, 4, 6, Ink);
                    Box(x, y - 4, 2, 5, skin);
                    break;
                case DancePose.Hand.Point:
                    int dy = pose.HandY < -10 ? -4 : -1;
                    Bar(x, y, x - 4, y + dy, Ink, 1);
                    Bar(x, y, x - 4, y + dy, skin);
                    Dot(x, y - 1, skin);
                    break;
                case DancePose.Hand.Peace:
                    Bar(x, y, x - 2, y - 4, Ink, 1);
                    Bar(x, y, x + 2, y - 4, Ink, 1);
                    Bar(x, y, x - 2, y - 4, skin);
                    Bar(x, y, x + 2, y - 4, skin);
                    break;
                case DancePose.Hand.Palm:
                    int dx = pose.HandY >= 0 ? -3 : -1;
                    Bar(x, y, x + dx, y - 3, Ink, 1);
                    Bar(x, y, x + dx, y - 3, skin);
                    Bar(x + 1, y, x + dx + 1, y - 3, skin);
                    break;
            }
        }

        private void Arm(int x, int y, int ex, int ey, int tx, int ty, int cloth, int skin)
        {
            Limb(x, y, ex, ey, Ink, 2);
            Limb(ex, ey, tx, ty, Ink, 2);
            Bar(x, y, ex, ey, skin, 1);
            Bar(ex, ey, tx, ty, 0xe5ddfa, 1);
            Bar(ex, ey, tx, ty, White);
            // Fit the sleeve cap into the torso, with a short highlight
            // following the upper arm instead of a separate ball joint.
            int capX = x + Math.Sign(ex - x), capY = y + Math.Sign(ey - y);
            Limb(x, y, capX, capY, cloth, 2);
            Bar(x - 1, y - 1, capX, capY - 1, Mix(cloth, White, .55));
            int style = instrumentOwner.Top < 0 ? instrumentOwner.Outfit : instrumentOwner.Top;
            if (wornCostume == 0 && style >= 3) Sleeve(style, x, y, ex, ey, tx, ty, cloth);
            Box(tx - 1, ty - 1, 3, 3, skin);
            int cuffX = (tx * 2 + ex) / 3, cuffY = (ty * 2 + ey) / 3;
            if (Math.Abs(tx - ex) > Math.Abs(ty - ey)) Box(cuffX, cuffY - 1, 1, 3, Gold);
            else Box(cuffX - 1, cuffY, 3, 1, Gold);
        }

        private void Body(Idol star, int x, int y, int hip, int bottom, int c, int skirt, int skin, int light, HemMotion motion)
        {
            int bodice = star.Top < 0 ? star.Outfit : star.Top;
            int top = bodice == 1 ? Rim : bodice == 2 ? White : c;
            if (star.TopColor >= 0)
                top = bodice == 1 ? Mix(c, Ink, 0.54) : bodice == 2 ? Mix(c, White, 0.7) : c;
            for (int j = y - 2; j <= bottom; j++)
            {
                int w = j < y + 5 ? 5 : 4;
                int u = x + Round((hip - x) * (j - y + 2.0) / (bottom - y + 2));
                Box(u - w, j, 2 * w + 1, 1, Ink);
                Box(u - w + 1, j, 2 * w - 1, 1, top);
                Box(u + w - 2, j, 2, 1, bodice == 1 ? c : Mix(top, Ink, 0.32));
                Dot(u - 2, j, light);
            }
            Box(x - 2, y - 3, 3, 5, skin);
            Bar(x - 4, y, x - 1, y + 4, bodice == 2 ? Rim : White);
            Bar(x + 4, y, x - 1, y + 4, bodice == 2 ? Rim : White);
            Box(x - 2, y + 3, 2, 3, bodice == 2 ? c : Gold);
            Dot(x - 1, y + 3, White);
            if (bodice >= 3) TailorTop(bodice, x, y, hip, bottom, c, light);
            int hem = star.Bottom < 0 ? star.Outfit : star.Bottom;
            if (hem >= 3)
            {
                TailorBottom(hem, hip, bottom, skirt, motion);
                return;
            }
            int sheen = Mix(skirt, White, 0.56);
            if (star.Bottom == 1)
            {
                // Short panels with a center seam and a bright side stripe.
                int dark = Mix(skirt, Ink, 0.47);
                for (int row = 0; row <= 6; row++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int leg = hip + side * (3 + row / 4) - Round(motion.Swing * row * 0.43);
                    int v = bottom + row;
                    Box(leg - 3, v, 7, 2, Ink);
                    Box(leg - 2, v, 5, 1, row == 6 ? Gold : row < 3 ? skirt : dark);
                    Dot(leg + side * 2, v, sheen);
                }
            }
            else Skirt(hem, hip, bottom, skirt, motion);
            Box(hip - 5, bottom - 2, 11, 3, Ink);
            Box(hip - 5, bottom - 1, 11, 1, sheen);
            Box(hip - 2, bottom - 2, 3, 3, Gold);
            Dot(hip - 1, bottom - 1, White);
        }
    }
}
