using System;
using System.Drawing;

namespace Visualizer
{
    internal enum ControlStyle { Signs, Bubbles, Mixer }

    // All measurements here use the original 640 x 128 concert coordinates.
    // A fan can lift the sign without moving its target out from under the mouse.
    internal sealed class RequestState
    {
        private const int HoverDelay = 180, LeaveDelay = 100;
        private const double RaiseTime = 270, LowerTime = 240;
        private readonly Action<Transport, MediaFrame> send;
        private readonly double[] emphasis = new double[3];
        private long entered = -1, outside = -1, previous = -1;
        private bool raised;
        private double travel;
        private MediaFrame down;

        public RequestState(Action<Transport, MediaFrame> command = null)
        {
            send = command;
            Hot = Pressed = -1;
        }

        public MediaFrame Player { get; private set; }
        public ControlStyle Style { get; private set; }
        public bool Bubbles { get { return Style == ControlStyle.Bubbles; } }
        public bool Mixer { get { return Style == ControlStyle.Mixer; } }
        public int Center { get; private set; }
        public int Hot { get; private set; }
        public int Pressed { get; private set; }
        // Reverse the same gesture on departure. The middle fan leads the
        // others by one frame, so they don't all move in perfect unison.
        public double Lift { get { return travel; } }
        public double Tuck(int i) { return Performance.Ease((travel - Delay(i)) / 0.37); }
        public double BoardLift(int i) { return Performance.Ease((travel - Delay(i) - 0.19) / 0.70); }
        private static double Delay(int i) { return i == 1 ? 0 : i == 0 ? 0.06 : 0.11; }
        public bool Interactive { get { return raised && travel >= 0.8; } }
        public int TargetMask
        {
            get
            {
                if (!Mixer) return 7;
                return (Player.Can(Transport.Previous) ? 1 : 0) | (Player.Can(Transport.PlayPause) ? 2 : 0)
                    | (Player.Can(Transport.Next) ? 4 : 0);
            }
        }
        public double Highlight(int index) { return Performance.Ease(emphasis[index]); }
        internal static int FirstSeat(int fans) { return 332 - (Math.Max(5, Crowd.FrontSeats(fans)) - 1) * 24; }
        public static int Anchor(int fans, int alignment = 2)
        {
            if (alignment == 1) return Crowd.WingAnchor;
            // The first three listeners sit two seats apart. Each can raise
            // their own sign without having to slide to an empty seat.
            int x = Crowd.FrontSeats(fans) < 5 ? 284 :
                Math.Min(284, Math.Max(FirstSeat(fans) + 36, 137 + (75 - fans) * 8 / 3));
            return alignment == 0 ? Crowd.Mirror(x) : x;
        }
        // Both rooms move with the stage. Keep their controls in reading
        // order and use the same marks for drawing and hit testing.
        internal const int TableSpacing = 62, BubbleSpacing = 74, BubbleY = 89;
        internal static int RoomCenter(int alignment)
        {
            const int center = Stage.Center + 5;
            return alignment == 0 ? Crowd.Mirror(center) :
                alignment == 1 ? center - Stage.CenterShift : center;
        }
        internal const int MixerY = 115, MixerSpacing = 26;
        internal static int MixerAnchor(int alignment)
        {
            return RoomCenter(alignment) + (alignment == 0 ? -73 : 73);
        }
        internal static Rectangle MixerPad(int center, int index)
        {
            return new Rectangle(center + (index - 1) * MixerSpacing - 11, MixerY - 10, 23, 21);
        }
        public int X(int index) { return Center + (index - 1) * (Mixer ? MixerSpacing : Bubbles ? BubbleSpacing : 48); }
        public Rectangle Target(int index)
        {
            if (Mixer) return MixerPad(Center, index);
            return Bubbles ? new Rectangle(X(index) - 16, BubbleY - 11, 33, 23) :
                new Rectangle(X(index) - 21, 69, 43, 44);
        }

        // A wide middle and narrower caps keep the empty corners of a
        // thought bubble click-through. The native window uses these too.
        public int TargetBands { get { return Bubbles ? 3 : 1; } }
        public Rectangle TargetBand(int index, int band)
        {
            Rectangle r = Target(index);
            if (Bubbles)
                r.Inflate(band == 0 ? 0 : band == 1 ? -4 : -9, band == 0 ? -6 : band == 1 ? -3 : 0);
            return r;
        }

        public int Hit(Point point)
        {
            for (int i = 0; i < 3; i++)
            for (int band = 0; band < TargetBands; band++)
                if (TargetBand(i, band).Contains(point)) return i;
            return -1;
        }

        public void Dismiss()
        {
            entered = outside = previous = -1;
            raised = false;
            Hot = -1;
            travel = 0;
            Array.Clear(emphasis, 0, emphasis.Length);
            CancelPress();
            Player = MediaFrame.Empty;
        }

        public void Update(long now, int fans, Act state, Point pointer, MediaFrame player,
            bool mouseDown = false, int alignment = 2, ControlStyle style = ControlStyle.Signs)
        {
            int anchor = style == ControlStyle.Mixer ? MixerAnchor(alignment) : RoomCenter(alignment);
            if (style != Style || (style != ControlStyle.Signs && Center != anchor)) Dismiss();
            Style = style;
            if (style != ControlStyle.Signs) Center = anchor;
            if (!Mixer && (state == Act.Empty || state == Act.Entrance))
            {
                Dismiss();
                return;
            }
            Player = player;
            double dt = previous < 0 ? 0 : Math.Max(0, now - previous);
            previous = now;
            if (Mixer)
            {
                // Fixed keys remain available to resume a long pause after the idol leaves.
                raised = TargetMask != 0;
                travel = raised ? 1 : 0;
                if (Pressed >= 0 && !player.Can((Transport)Pressed)) CancelPress();
            }
            else UpdateGesture(now, fans, state, pointer, mouseDown, alignment, dt);
            Hot = raised ? Hit(pointer) : -1;
            for (int i = 0; i < 3; i++)
            {
                bool selected = Hot == i && player.Can((Transport)i) && (Pressed < 0 || Pressed == i);
                emphasis[i] = Math.Max(0, Math.Min(1, emphasis[i] + dt / (selected ? 150 : -135)));
            }
        }

        private void UpdateGesture(long now, int fans, Act state, Point pointer, bool mouseDown, int alignment, double dt)
        {
            // Measure hover from the outside edge of the audience. Keep the
            // raised targets in screen order, even when the seats are mirrored.
            bool split = alignment == 1;
            bool mirror = alignment == 0 || (split && pointer.X >= Stage.W / 2);
            int x = mirror ? Crowd.Mirror(pointer.X) : pointer.X;
            int first = split ? 0 : FirstSeat(fans);
            if (!Bubbles && !raised && travel == 0)
            {
                if (split && (Center >= Stage.W / 2) != mirror) entered = -1;
                int anchor = split ? Crowd.WingAnchor : Anchor(fans);
                if (!split && Crowd.FrontSeats(fans) >= 5 && Math.Abs(x - anchor) > 74)
                    anchor = Math.Min(297, Math.Max(Math.Max(76, first + 36), x));
                Center = mirror ? Crowd.Mirror(anchor) : anchor;
            }
            int distance = Math.Abs(pointer.X - Center);
            bool front = x >= Math.Max(0, first - 16) && x < (split ? Stage.CenterShift : 386) &&
                pointer.Y >= 90 && pointer.Y < Stage.H;
            bool near = distance <= 102 && pointer.Y >= 56 && pointer.Y < Stage.H;
            if (Bubbles)
            {
                front = distance <= TableSpacing + 15 && pointer.Y >= 103 && pointer.Y < Stage.H;
                near = distance <= BubbleSpacing + 22 && pointer.Y >= BubbleY - 16 && pointer.Y < Stage.H;
            }
            if (state == Act.Exit)
            {
                raised = false;
                entered = outside = -1;
                CancelPress();
            }
            else if (!raised)
            {
                if (mouseDown || !(travel > 0 ? near : front)) entered = -1;
                else if (travel > 0) raised = true;
                else
                {
                    if (entered < 0) entered = now;
                    if (now - entered >= HoverDelay)
                    {
                        raised = true;
                        dt = Math.Min(dt, now - entered - HoverDelay);
                    }
                }
            }
            else if (near) outside = -1;
            else
            {
                if (outside < 0) outside = now;
                if (now - outside >= LeaveDelay)
                {
                    dt = Math.Min(dt, now - outside - LeaveDelay);
                    raised = false;
                    entered = outside = -1;
                    CancelPress();
                }
            }

            travel = Math.Max(0, Math.Min(1, travel + dt / (raised ? RaiseTime : -LowerTime)));
        }

        public bool Press(Point point)
        {
            int index = Hit(point);
            if (!Interactive || Pressed >= 0 || index < 0 || !Player.Can((Transport)index)) return false;
            Pressed = index;
            down = Player;
            return true;
        }

        public void CancelPress()
        {
            Pressed = -1;
            down = MediaFrame.Empty;
        }

        public bool Release(Point point)
        {
            int index = Pressed;
            var target = down;
            CancelPress();
            if (!Interactive || index < 0 || Hit(point) != index ||
                MediaSource.Validate((Transport)index, target, Player) != "") return false;
            if (send != null) send((Transport)index, target);
            return true;
        }
    }
}
