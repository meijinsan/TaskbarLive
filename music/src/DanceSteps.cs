namespace Visualizer
{
    // A shared set of keys. A familiar step returns with a different lead-in,
    // a different answer, or a different mic hand. Each row is an eight-count.
    internal partial struct DancePose
    {
        //                               Body     Boots      Elbow  Hand
        private static readonly Drawing
            Reach    = new Drawing(-4, 1,-3, -10,0,  9,0, -12, 0, -21, -1, Hand.Point),
            Touch    = new Drawing(-8, 0, 1, -10,0, -2,4, -11, 6,  -7, 12, Hand.Fist),
            Diagonal = new Drawing( 3, 0, 1, -10,0,  9,0, -11,-6, -17,-13, Hand.Point),
            Salute   = new Drawing( 7, 1, 2,   2,5,  9,0, -15,-4, -11,-13, Hand.Palm, Look.Wink),
            Punch    = new Drawing( 0, 0, 0, -10,0,  9,0, -11,-8, -13,-18, Hand.Fist),
            Pull     = new Drawing(-4, 2,-2, -10,0,  9,0, -14, 4, -15, -4, Hand.Fist),
            Flick    = new Drawing(-9, 0,-3, -10,0,  3,9, -12,-3, -20, -6, Hand.Palm),
            Invite   = new Drawing(-5, 1,-2, -10,0, 12,2, -12, 5, -21,  3, Hand.Palm),
            Listen   = new Drawing(-8, 0, 1, -10,0, -1,5, -15, 0, -13, -9, Hand.Palm, Look.Front),
            Peace    = new Drawing( 2, 0, 2, -10,0,  9,0, -13,-5, -18,-12, Hand.Peace, Look.Wink),
            Knee     = new Drawing( 7, 1, 2,  -4,7,  9,0, -11, 6,  -7, 12, Hand.Fist),
            Kick     = new Drawing( 5, 0, 3, -14,7,  9,0, -12,-2, -20, -5, Hand.Point),
            Reset    = new Drawing( 0, 2, 0, -10,0,  9,0, -13, 4, -14, -4, Hand.Fist),
            Beckon   = new Drawing(-6, 1,-1, -10,0,  9,0, -14, 3, -18, -5, Hand.Palm, Look.Wink),
            Trace    = new Drawing( 4, 0, 2, -10,0,  9,0, -10,-5,  -5,-13, Hand.Point, Look.Front, Mic.Open),
            Toss     = new Drawing( 6, 0, 1,  -1,6,  9,0, -11,-4, -22,-10, Hand.Peace, Look.Smile, Mic.Hip),
            Dip      = new Drawing(-7, 4,-3, -10,0,  9,0, -10, 7, -18, 14, Hand.Palm, Look.Closed, Mic.Low),
            Echo     = new Drawing( 1, 1, 0, -10,0,  9,0, -13, 2, -12, -8, Hand.Palm, Look.Front, Mic.Spread),
            Burst    = new Drawing( 0, 0, 0, -10,0,  9,0, -13,-6, -21,-14, Hand.Palm, Look.Smile, Mic.High),

            // The ballad moves through the shoulders and arms. A toe draws
            // in under the skirt while the other boot takes her weight.
            Heart    = new Drawing( 0, 0, 0, -10,0,  9,0, -11, 5,  -4,  3, Hand.Fist, Look.Front),
            Cradle   = new Drawing(-3, 1,-1, -10,0,  9,0, -10, 6,  -5,  1, Hand.Fist, Look.Closed),
            Sweep    = new Drawing(-5, 1,-2, -10,0,  9,0, -10, 8, -18, 11, Hand.Palm),
            Offer    = new Drawing(-6, 0,-1, -10,0,  9,0, -12, 5, -21,  1, Hand.Palm),
            OpenLeft = new Drawing(-7, 0, 1, -10,0, -3,1, -11, 5, -17, -1, Hand.Palm, Look.Front, Mic.Open),
            OpenRight= new Drawing( 6, 0,-1,   2,1,  9,0, -11, 5, -17, -1, Hand.Palm, Look.Front, Mic.Open),
            Unfold   = new Drawing( 0, 0, 0, -10,0,  9,0, -12, 3, -20,  2, Hand.Palm, Look.Front, Mic.Spread),
            Float    = new Drawing( 4, 0, 2, -10,0,  9,0, -12, 1, -21, -3, Hand.Palm),
            Lace     = new Drawing( 6, 0, 1,   3,1,  9,0, -12, 6, -16, 13, Hand.Palm, Look.Closed),
            Wave     = new Drawing( 6, 0, 1, -10,0,  9,0, -14,-1, -16,-10, Hand.Palm, Look.Front),
            Sky      = new Drawing( 3, 0, 2, -10,0,  9,0, -12,-6, -14,-16, Hand.Palm, Look.Front),
            Glance   = new Drawing( 0, 0,-1, -10,0,  9,0, -13, 2, -12, -6, Hand.Point, Look.Wink),

            // Close, cross, pivot on the right boot, then open on the other
            // side. The ribbon trails through a full back and profile view.
            Close    = new Drawing(-6, 1, 0, -10,0, -4,0, -11, 6,  -7, 12, Hand.Fist, Look.Front),
            Cross    = new Drawing(-4, 1,-1,   2,2, -4,0, -11,-5, -14,-14, Hand.Palm),
            Spin     = new Drawing(-2, 0, 0,   3,0, -4,0, -11,-7, -12,-17, Hand.Palm, Look.Crowd, Mic.Hip, Move.Turn),
            Finish   = new Drawing( 6, 0, 2,   3,0,  9,0, -12,-3, -20, -8, Hand.Palm, Look.Smile, Mic.Spread),
            Tip      = new Drawing( 7, 0, 2,   0,5,  9,0, -12, 3, -12, -6, Hand.Point, Look.Front, Mic.Hip),
            Snap     = new Drawing(-7, 0,-2, -10,0, -2,6, -14, 0, -17, -9, Hand.Point, Look.Wink, Mic.Hip),
            Fan      = new Drawing( 0, 0, 0, -10,0,  9,0, -13,-1, -22, -3, Hand.Palm, Look.Front, Mic.Spread),

            // The strong accents make a wide V, a level line or a low
            // scoop. The smaller in-between shapes keep the beat readable.
            Raise    = new Drawing( 0, 0, 0, -10,0,  9,0, -11,-7, -14,-17, Hand.Palm, Look.Front, Mic.High),
            Down     = new Drawing( 0, 3,-1, -10,0,  9,0, -11, 6, -18, 12, Hand.Fist, Look.Front, Mic.Low),
            Drive    = new Drawing(-8, 2,-3, -10,0,  9,0, -13,-2, -22, -4, Hand.Fist, Look.Crowd, Mic.Hip),
            HighStep = new Drawing(-8, 0, 2, -10,0, -1,9, -10,-8, -11,-18, Hand.Point, Look.Front, Mic.Hip),
            Stamp    = new Drawing( 3, 3, 2, -10,0,  9,0, -13, 6,  -9, 12, Hand.Fist, Look.Front),
            Slash    = new Drawing( 7, 0, 3, -10,0,  9,0, -11,-6, -18,-13, Hand.Point, Look.Front, Mic.Low),
            Crouch   = new Drawing( 0, 4,-2, -10,0,  9,0, -10, 6, -16, 13, Hand.Palm, Look.Crowd, Mic.Low, Move.Crouch),
            Leap     = new Drawing( 0,-8, 0, -14,8, 15,16,-11,-7, -17,-15, Hand.Point, Look.Smile, Mic.High, Move.Jump),
            Hop      = new Drawing( 0,-8, 0, -14,8, 15,16,-11,-7, -17,-15, Hand.Point, Look.Smile, Mic.Sing, Move.Jump),
            Land     = new Drawing( 0, 3,-3, -10,0,  9,0, -12, 6, -19, 10, Hand.Palm, Look.Crowd, Mic.Sing, Move.Land);

        // Each eight ends centered with both boots down. In particular the
        // takeoff and landing always belong to the same eight-count.
        private static readonly Drawing[][] Steps = {
            new[] { // Sway
                Heart, Cradle, Sweep, Offer, OpenLeft, Unfold, OpenRight, Heart,
                Float, Lace, Float, Wave, Sky, Diagonal, Offer, Heart,
                Cradle, Sweep, Offer, OpenLeft, Unfold, OpenRight, Wave, Glance,
                Heart, Cradle, Float, Sky, Wave, Float, Sweep, Heart,
                Cradle, Heart, Float, Trace, OpenRight, Wave, Beckon, Heart,
                Float, OpenRight, Unfold, OpenLeft, Offer, Sweep, Cradle, Glance,
                Sweep, Dip, Offer, Wave, Lace, Trace, Echo, Heart,
                Heart, Sky, Trace, Float, Cradle, OpenLeft, Unfold, Glance
            },
            new[] { // Pop
                Reach, Touch, Diagonal, Salute, Punch, Pull, Flick, Reset,
                Invite, Listen, Peace, Knee, Kick, Stamp, Wave, Glance,
                Reach, Touch, Diagonal, Tip, Drive, Snap, Punch, Reset,
                Invite, Listen, Heart, Crouch, Hop, Land, Peace, Reset,
                Beckon, Listen, Reach, Toss, Peace, Punch, Pull, Glance,
                Offer, Touch, Flick, Reach, Toss, Kick, Echo, Reset,
                Punch, Salute, Trace, Beckon, Listen, Snap, Fan, Heart,
                Reach, Flick, Echo, Crouch, Hop, Land, Burst, Reset
            },
            new[] { // Twirl
                Wave, Close, Cross, Spin, Finish, Fan, Peace, Reset,
                Reach, Snap, Slash, Tip, Fan, OpenLeft, Unfold, Glance,
                Diagonal, Close, Cross, Spin, Finish, Raise, Fan, Heart,
                Float, Lace, Wave, Tip, Drive, Snap, Peace, Reset,
                Trace, Close, Cross, Spin, Finish, Toss, Fan, Heart,
                Beckon, OpenLeft, Sweep, Dip, Offer, Snap, Wave, Glance,
                Peace, Close, Cross, Spin, Finish, Sky, Trace, Reset,
                Echo, Salute, Toss, Wave, OpenLeft, Beckon, Unfold, Glance
            },
            new[] { // Rally
                Drive, HighStep, Stamp, Crouch, Leap, Land, Punch, Reset,
                Raise, Fan, Down, Drive, Slash, Knee, Kick, Reset,
                Punch, Pull, Punch, Flick, Drive, HighStep, Slash, Down,
                Raise, Fan, Down, Crouch, Leap, Land, Peace, Reset,
                Burst, Down, Stamp, Crouch, Leap, Land, Echo, Reset,
                Drive, Flick, Raise, Toss, Kick, Slash, Fan, Down,
                Punch, Dip, Drive, HighStep, Stamp, Knee, Burst, Reset,
                Echo, Punch, Pull, Crouch, Hop, Land, Raise, Down
            },
            SweetSteps(), WaltzSteps(), LockingSteps(), HouseSteps(), CheerSteps(), RockSteps(),
            PrismSteps(), CascadeSteps(), PocketSteps()
        };
    }
}
