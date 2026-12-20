namespace Visualizer
{
    // Each style gets four phrases and four alternate answers. Start and
    // end with both feet on the same marks so any phrase can follow any
    // other. The dancers share timing but can answer in different styles.
    internal partial struct DancePose
    {
        private static Drawing[] SweetSteps()
        {
            // A cheek tap opens into a wave. Let the outside heel float
            // up in two stages while the weight stays over the other leg.
            var cheek   = new Drawing(-3,1,-2, -10,0, 9,0, -14, 1,-10,-7, Hand.Point, Look.Wink, Mic.Close);
            var pout    = new Drawing( 3,2, 2, -10,0, 9,0, -11, 5, -5,-2, Hand.Fist, Look.Closed, Mic.Close);
            var frame   = new Drawing( 1,2, 0, -10,0, 9,0, -14, 1,-11,-8, Hand.Peace, Look.Smile, Mic.Shoulder);
            var tiptoe  = new Drawing(-7,0, 1, -10,0,-3,3, -11, 6, -4, 1, Hand.Fist, Look.Front, Mic.Close);
            var curl    = new Drawing(-8,0,-2, -10,0, 1,13,-14,-1,-13,-9, Hand.Palm, Look.Wink, Mic.Shoulder);
            var flutter = new Drawing(-8,1, 2, -10,0, 4,10,-13,-1,-20,-8, Hand.Palm, Look.Front);
            var beam    = new Drawing(-1,0, 1, -10,0, 9,0, -12,-3,-18,-9, Hand.Peace, Look.Smile, Mic.Open);
            var peep    = new Drawing( 6,1,-2,   2,3, 9,0, -13, 2,-12,-6, Hand.Palm, Look.Front);
            var tuck    = new Drawing( 7,0, 2,  -3,12,9,0, -11, 5, -6, 1, Hand.Fist, Look.Smile, Mic.Shoulder);
            var blow    = new Drawing(-3,0,-1, -10,0, 9,0, -12, 5, -6,-3, Hand.Palm, Look.Closed, Mic.Hip);
            var kiss    = new Drawing(-5,0,-2, -10,0, 9,0, -12, 4,-20,-2, Hand.Palm, Look.Wink, Mic.Hip);
            var point   = new Drawing( 4,1, 3, -10,0, 9,0, -13,-3,-15,-9, Hand.Point, Look.Front);
            return new[] {
                cheek, tiptoe, curl, flutter, beam, peep, tuck, frame,
                pout, cheek, pout, point, peep, tuck, beam, Heart,
                beam, tiptoe, flutter, cheek, blow, kiss, peep, frame,
                point, peep, tuck, pout, tiptoe, curl, flutter, cheek,
                frame, peep, tuck, point, blow, kiss, beam, Heart,
                cheek, pout, tiptoe, flutter, curl, cheek, Peace, frame,
                blow, kiss, tiptoe, curl, beam, peep, tuck, cheek,
                pout, cheek, point, frame, peep, tuck, Peace, Heart
            };
        }

        private static Drawing[] WaltzSteps()
        {
            // A three-count rise, a three-count fall and a two-count
            // resolution. Sweep a low palm up and over the turning head.
            var sink    = new Drawing(-2,4,-2, -10,0, 9,0, -11, 7,-13,15, Hand.Palm, Look.Closed, Mic.Drop);
            var slide   = new Drawing(-6,2,-2, -10,0,-2,1, -12, 5,-20, 9, Hand.Palm);
            var arch    = new Drawing(-8,0, 1, -10,0,-5,0, -11,-4,-15,-13,Hand.Palm, Look.Front, Mic.Open);
            var cross   = new Drawing(-3,1, 1,   2,2,-5,0, -10,-7, -8,-16,Hand.Palm, Look.Front, Mic.Arc);
            var turn    = new Drawing(-2,0, 0,   2,0,-5,0, -12,-5,-16,-13,Hand.Palm, Look.Crowd, Mic.High, Move.Turn);
            var open    = new Drawing( 4,1, 3,   2,0, 9,0, -12,-1,-21,-4, Hand.Palm, Look.Front, Mic.Line);
            var soften  = new Drawing( 3,3, 0, -10,0, 9,0, -12, 5,-20, 7, Hand.Palm, Look.Closed, Mic.Low);
            var cradle  = new Drawing( 0,0,-1, -10,0, 9,0, -11, 5, -3, 4, Hand.Palm, Look.Front, Mic.Close);
            var floatUp = new Drawing( 6,0,-2,   0,2, 9,0, -12,-6, -9,-16,Hand.Palm, Look.Front, Mic.Arc);
            var trail   = new Drawing( 7,0, 2,  -4,8, 9,0, -13,-2,-21,-6, Hand.Palm, Look.Closed, Mic.High);
            var glide   = new Drawing(-8,0,-3, -10,0, 7,6, -12, 2,-21, 2, Hand.Palm, Look.Front, Mic.Line);
            var reach   = new Drawing(-3,0,-3, -10,0, 9,0, -10,-6,-14,-15,Hand.Palm, Look.Closed);
            return new[] {
                sink, slide, arch, cross, turn, open, soften, cradle,
                cradle, reach, glide, sink, floatUp, trail, soften, Unfold,
                soften, floatUp, trail, open, cradle, slide, arch, reach,
                reach, slide, arch, cross, turn, open, Unfold, sink,
                cradle, glide, arch, cross, turn, open, reach, soften,
                sink, floatUp, trail, soften, slide, glide, reach, Heart,
                soften, slide, arch, cross, turn, open, trail, cradle,
                reach, floatUp, open, sink, glide, arch, Offer, cradle
            };
        }

        private static Drawing[] LockingSteps()
        {
            // Keep the elbows high. Isolate the ribcage, freeze at a
            // right angle, then alternate the wrist and shoulder accents.
            var pop     = new Drawing( 0,1, 4, -10,0, 9,0, -13,-1,-13,-10,Hand.Fist, Look.Front, Mic.Shoulder);
            var clamp   = new Drawing( 1,6,-4, -10,0, 9,0, -13, 2,-13,11, Hand.Fist, Look.Crowd, Mic.Drop);
            var cut     = new Drawing(-6,4,-3, -10,0, 9,0, -13,-1,-22,-1, Hand.Point, Look.Crowd, Mic.Shoulder);
            var hold    = new Drawing(-6,4, 3, -10,0, 9,0, -13,-1,-13, 8, Hand.Palm, Look.Front, Mic.Line);
            var stop    = new Drawing( 4,2,-4, -10,0, 9,0, -13, 1,-20,-6, Hand.Palm, Look.Front);
            var roll    = new Drawing(-2,1, 0, -10,0, 9,0, -13, 4, -5, 7, Hand.Fist, Look.Front, Mic.Close);
            var lean    = new Drawing(-9,4,-3, -16,0, 9,0, -13,-1,-12,-10,Hand.Fist, Look.Crowd, Mic.Hip);
            var jab     = new Drawing(-8,4,-4, -16,0, 9,0, -13, 1,-22, 1, Hand.Point, Look.Crowd);
            var line    = new Drawing( 1,4, 1, -16,0,15,0, -13,-1,-22,-1, Hand.Palm, Look.Front, Mic.Line);
            var reverse = new Drawing( 6,3, 4, -10,0,15,0, -14, 0,-14,-9, Hand.Point, Look.Front, Mic.Line);
            var knee    = new Drawing( 7,2,-2,  -1,11,9,0, -12,-2,-12, 7, Hand.Fist, Look.Crowd, Mic.Shoulder);
            var tick    = new Drawing(-7,2, 2, -10,0,-1,11,-12,-2,-12,-11,Hand.Fist, Look.Front, Mic.Low);
            return new[] {
                pop, clamp, cut, hold, roll, knee, stop, clamp,
                stop, lean, jab, line, reverse, hold, roll, pop,
                cut, tick, cut, clamp, knee, pop, hold, roll,
                clamp, lean, line, reverse, reverse, pop, stop, hold,
                hold, cut, pop, knee, clamp, tick, stop, roll,
                pop, jab, lean, line, jab, clamp, cut, hold,
                roll, knee, pop, clamp, cut, tick, hold, stop,
                cut, lean, jab, line, reverse, pop, pop, clamp
            };
        }

        private static Drawing[] HouseSteps()
        {
            // Heel pulls, crossovers and side jacks. Every change of
            // direction has a planted pivot between the two free legs.
            var jack    = new Drawing( 0,4,-2, -10,0, 9,0, -11, 6,-19,10, Hand.Fist, Look.Crowd, Mic.Low);
            var up      = new Drawing( 0,0, 2, -10,0, 9,0, -12, 3,-16,-5, Hand.Fist, Look.Front);
            var pullL   = new Drawing( 7,1,-3,  -1,12,9,0, -12, 6, -7,12, Hand.Fist, Look.Crowd);
            var heelL   = new Drawing( 5,1, 2, -16,9, 9,0, -12,-1,-20,-6, Hand.Palm, Look.Front, Mic.Open);
            var stepL   = new Drawing(-4,4,-2, -14,0, 9,0, -13, 4,-16,-4, Hand.Fist, Look.Front, Mic.Low);
            var backL   = new Drawing(-7,1, 2, -14,0,-4,9, -12, 2,-18, 8, Hand.Fist, Look.Crowd);
            var pullR   = new Drawing(-7,1, 3, -10,0, 1,12,-12, 0,-19,-6, Hand.Fist, Look.Front, Mic.Hip);
            var heelR   = new Drawing(-5,2,-2, -10,0,15,9, -11, 6,-17,12, Hand.Palm, Look.Crowd);
            var stepR   = new Drawing( 4,4, 2, -10,0,14,0, -11, 6,-16,12, Hand.Fist, Look.Front);
            var backR   = new Drawing( 7,1,-2,   4,9,14,0, -13,-1,-19,-6, Hand.Fist, Look.Crowd, Mic.Hip);
            var inStep  = new Drawing(-7,2,-2, -10,0,-3,0, -11, 6,-20, 8, Hand.Palm, Look.Front, Mic.Drop);
            var over    = new Drawing( 0,1, 3,   4,0,-3,0, -12,-1,-17,-8, Hand.Fist, Look.Front);
            var skip    = new Drawing( 6,2, 2,   4,0, 9,0, -12, 3,-20, 6, Hand.Palm, Look.Front, Mic.Spread);
            return new[] {
                jack, pullL, heelL, stepL, backL, stepL, pullL, up,
                up, inStep, over, skip, heelL, jack, pullR, jack,
                jack, pullR, heelR, stepR, backR, stepR, pullR, up,
                up, pullL, jack, pullR, inStep, over, skip, jack,
                up, heelR, pullR, jack, pullL, stepL, heelL, up,
                jack, inStep, over, skip, over, inStep, heelR, up,
                up, stepR, backR, stepR, pullR, heelR, jack, up,
                jack, heelL, up, inStep, over, skip, pullL, jack
            };
        }

        private static Drawing[] CheerSteps()
        {
            // Make a T, a high V and a low V read across the venue.
            // Feet stamp through the diagonals and rebound into a tuck.
            var line    = new Drawing( 0,0, 0, -10,0, 9,0, -13,-1,-22,-1, Hand.Fist, Look.Smile, Mic.Line);
            var high    = new Drawing( 0,0, 0, -10,0, 9,0, -11,-7,-17,-15,Hand.Fist, Look.Front, Mic.High);
            var low     = new Drawing( 0,3, 0, -10,0, 9,0, -11, 6,-18,13, Hand.Fist, Look.Front, Mic.Low);
            var chest   = new Drawing( 0,1, 0, -10,0, 9,0, -13, 3, -5,-1, Hand.Fist, Look.Front, Mic.Close);
            var marchL  = new Drawing(-8,0, 0, -10,0, 1,13,-10,-7,-11,-17,Hand.Fist, Look.Front, Mic.Hip);
            var marchR  = new Drawing( 7,0, 0,   0,13,9,0, -11, 6, -7,12, Hand.Fist, Look.Front, Mic.High);
            var kickL   = new Drawing( 6,0, 2, -15,14,9,0, -12,-6,-19,-13,Hand.Palm, Look.Smile, Mic.Spread);
            var kickR   = new Drawing(-7,0,-2, -10,0,14,14,-13,-1,-22,-1, Hand.Fist, Look.Smile, Mic.High);
            var left    = new Drawing(-4,1,-1, -10,0, 9,0, -11,-6,-17,-14,Hand.Point, Look.Front, Mic.Low);
            var right   = new Drawing( 4,1, 1, -10,0, 9,0, -11, 6,-17,13, Hand.Fist, Look.Front, Mic.High);
            var star    = new Drawing( 0,-7,0, -15,10,16,15,-13,-1,-22,-1,Hand.Palm, Look.Smile, Mic.Line, Move.Jump);
            return new[] {
                high, line, chest, Crouch, star, Land, high, low,
                left, marchL, kickR, chest, marchR, kickL, right, high,
                line, low, right, left, chest, Crouch, star, Land,
                chest, marchR, line, marchL, high, Crouch, Leap, Land,
                line, high, low, Crouch, Leap, Land, chest, high,
                right, marchR, kickL, high, marchL, kickR, chest, line,
                high, chest, Crouch, star, Land, marchL, left, low,
                low, marchL, chest, marchR, line, Crouch, star, Land
            };
        }

        private static Drawing[] RockSteps()
        {
            // Plant a wide base for the heavy downbeats, throw the
            // shoulders forward, then pull the mic high for the answer.
            var howl   = new Drawing( 0,1, 4, -10,0, 9,0, -12,-6,-16,-15,Hand.Fist, Look.Closed, Mic.Close);
            var slam   = new Drawing(-4,5,-5, -10,0, 9,0, -12, 5,-19,12, Hand.Fist, Look.Crowd);
            var brace  = new Drawing(-7,4, 2, -16,0, 9,0, -12, 4,-18,10, Hand.Fist, Look.Crowd);
            var lunge  = new Drawing(-9,6,-4, -16,0, 9,0, -12, 2,-21, 3, Hand.Point, Look.Crowd);
            var wind   = new Drawing(-3,2, 4, -16,0,15,0, -12,-5,-18,-12,Hand.Fist, Look.Closed, Mic.Close);
            var dive   = new Drawing(-5,7,-5, -16,0,15,0, -12, 6,-16,15, Hand.Palm, Look.Closed, Mic.Drop);
            var stab   = new Drawing(-3,5,-3, -16,0,15,0, -13,-1,-22,-2, Hand.Point, Look.Crowd, Mic.Hip);
            var punch  = new Drawing( 5,4, 3, -16,0,15,0, -10,-7,-14,-16,Hand.Fist, Look.Front, Mic.High);
            var answer = new Drawing( 8,4, 2, -10,0,15,0, -13, 0,-21,-5, Hand.Palm, Look.Front, Mic.Open);
            var up     = new Drawing( 6,2,-3, -10,0,15,0, -13, 4,-17,-4, Hand.Fist, Look.Front);
            var roar   = new Drawing( 2,4,-3, -10,0, 9,0, -12,-2,-18,-9, Hand.Point, Look.Crowd, Mic.Close);
            return new[] {
                slam, brace, wind, dive, wind, dive, lunge, howl,
                roar, lunge, stab, punch, stab, answer, up, slam,
                howl, slam, up, punch, dive, wind, brace, roar,
                slam, lunge, wind, dive, punch, answer, up, howl,
                roar, brace, dive, wind, dive, wind, lunge, slam,
                howl, up, stab, punch, dive, lunge, brace, howl,
                slam, brace, wind, stab, wind, stab, answer, roar,
                howl, lunge, brace, dive, punch, up, answer, slam
            };
        }
    }
}
