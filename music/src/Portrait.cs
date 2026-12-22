using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void HairBack(Idol star, int x, int y, int swing, int hair, int cloth, double bow)
        {
            int shade = Mix(hair, Ink, 0.44), shine = HairShine(star, hair, 0.42);
            if (star.Style >= 4)
            {
                StyledHair(star.Style, x, y, swing, Round(bow * 4), hair, shade, shine, cloth);
                return;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                bool tail = star.Style == 0 || (star.Style == 2 && side == 1);
                int length = tail ? 24 : star.Style == 3 ? 23 : 11;
                length -= Round(bow * 4);
                int origin = tail ? 8 : 5;
                for (int j = 0; j < length; j++)
                {
                    double t = (double)j / length;
                    int u = x + side * (origin + Round(Math.Sin(t * 4.5) * (tail ? 3 : 1)))
                        + Round(t * swing + Math.Pow(t, 4) * side * (tail ? 6 : 2));
                    int v = y - 5 + j;
                    int width = Math.Max(1, Round((tail ? 3 : 4) * (1 - t * t * t)));
                    Box(u - width - 1, v, 2 * width + 3, 2, Ink);
                    Box(u - width, v, 2 * width + 1, 1, shade);
                    Box(u - width + (side > 0 ? 1 : 0), v, 2 * width, 1, hair);
                    if (t < 0.65) Dot(u + side * (width - 1), v, shine);
                    if (j == 4) Box(u - 1, v, 3, 1, shine);
                }
                if (tail)
                {
                    int tx = x + side * 8;
                    Oval(tx, y - 5, 3, 3, Ink);
                    Oval(tx, y - 5, 2, 2, cloth);
                    Box(tx, y - 6, 1, 3, Gold);
                }
            }
        }

        private void BackCrown(Idol star, int x, int y, int hair, int drift)
        {
            int shade = Mix(hair, Ink, 0.44), shine = HairShine(star, hair, 0.46);
            if (star.Style >= 14)
            {
                SmoothCut(star.Style, x, y, Math.Max(-5, Math.Min(5, drift)), 0, hair, shade, shine, true);
                return;
            }
            int length = star.Style == 9 || star.Style == 11 ? 21 : star.Style == 3 ? 17 :
                star.Style == 10 ? 12 : star.Style == 8 ? 6 : 9;
            for (int row = -9; row <= length; row++)
            {
                int w = row < 0 ? Round(Math.Sqrt(90 - row * row)) : 9 - 3 * row / length;
                int u = x + Math.Max(0, row) * drift / 16;
                Box(u - w, y + row, w * 2 + 1, 1, Ink);
                if (row == length) break;
                Box(u - w + 1, y + row, 2 * w - 1, 1, row > length / 2 ? shade : hair);
                if (row == -4) Box(u - 5, y + row, 8, 1, shine);
                if (row == -5) Box(u - 4, y + row, 3, 1, Ice);
                if (row == -3) Box(u + 4, y + row, 3, 1, shine);
                if (row >= -2) Box(u - w + 1, y + row, 2, 1, shade);
                if (row > 1) Dot(u + 1 - row / 3, y + row, shade);
                if (row >= -3) Dot(u + w / 2, y + row, shade);
                if (row > 0) Dot(u - w / 2, y + row, shine);
            }
        }

        // The pivot exposes the back of the head for two drawings. The
        // pigtails, ribbons and long hair turn with the body.
        private void TurnAway(Idol star, int x, int y, int hair, int cloth, int drift)
        {
            BackCrown(star, x, y, hair, drift);
            if (ShowHorseEars(star)) HorseEars(x, y, drift, hair, HairShine(star, hair, 0.46));
            Hat(star, x, y, cloth, true);
            if (star.AccessoryColor >= 0) cloth = Idol.Fabrics[star.AccessoryColor];
            if (star.Accessory == 0)
            {
                Oval(x - 7, y - 7, 3, 2, Ink);
                Oval(x - 7, y - 7, 2, 1, cloth);
                Dot(x - 7, y - 7, Gold);
            }
            if (star.Accessory == 1) Oval(x - 8, y + 1, 2, 3, star.AccessoryColor < 0 ? Steel : cloth);
            if (star.Accessory == 2) Box(x - 4, y - 10, 9, 2, star.AccessoryColor < 0 ? Gold : cloth);
            Ornament(star, x, y, -1, drift);
        }

        private void Hat(Idol star, int x, int y, int cloth, bool back)
        {
            if (wornCostume != 0 || star.Hat == 0) return;
            int color = star.HatColor < 0 ? cloth : Idol.Fabrics[star.HatColor];
            int shade = Mix(color, Ink, 0.39), shine = Mix(color, White, 0.55);
            int side = back ? 1 : -1;
            x += 2 * side;
            if (star.Hat == 1)
            {
                // Slouching beret with a small button and a pinned star.
                Box(x - 1, y - 14, 3, 3, Ink);
                Dot(x, y - 13, shade);
                Oval(x, y - 9, 9, 4, Ink);
                Oval(x, y - 9, 8, 3, shade);
                Oval(x, y - 10, 7, 2, color);
                Box(x - 3, y - 11, 5, 1, shine);
                Bar(x + side * 6, y - 6, x - side * 6, y - 7, Ink);
                if (!back) Spark(x - 5, y - 8, 1, Gold);
            }
            else if (star.Hat == 2)
            {
                // Rounded crown and a contrasting flat peak.
                Oval(x - side, y - 8, 9, 6, Ink);
                Oval(x - side, y - 8, 8, 5, shade);
                Oval(x, y - 9, 7, 4, color);
                Box(x - 2, y - 12, 4, 1, shine);
                if (back)
                {
                    Box(x - 4, y - 7, 7, 3, Ink);
                    Box(x - 3, y - 6, 5, 1, color);
                }
                else
                {
                    Box(x - 11, y - 7, 16, 3, Ink);
                    Box(x - 10, y - 6, 14, 1, shine);
                    Box(x - 9, y - 5, 7, 1, shade);
                    Bar(x - 2, y - 10, x, y - 8, White);
                    Bar(x, y - 8, x + 2, y - 10, White);
                }
            }
            else if (star.Hat == 3)
            {
                // A miniature silk hat with a band and a gold diamond.
                x += 2 * side;
                Box(x - 5, y - 16, 11, 9, Ink);
                Box(x - 4, y - 15, 9, 8, shade);
                Box(x - 3, y - 15, 6, 8, color);
                Box(x - 2, y - 14, 2, 4, shine);
                Box(x - 4, y - 10, 9, 2, Rim);
                Box(x - 7, y - 8, 15, 3, Ink);
                Box(x - 6, y - 7, 13, 1, color);
                if (!back) Spark(x + 2, y - 9, 1, Gold);
            }
            else StageHat(star.Hat, x, y, color, shade, shine, side);
        }

        private static bool ShowHorseEars(Idol star)
        {
            // An ear headband covers the ears, leaving both saved traits intact.
            return (star.Traits & 1) != 0 && star.Accessory != 13 && star.Accessory != 14;
        }

        private void Ornament(Idol star, int x, int y, int side, int drift)
        {
            int style = star.Accessory;
            bool dyed = star.AccessoryColor >= 0;
            int color = dyed ? Idol.Fabrics[star.AccessoryColor] : Gold;
            int shine = dyed ? Mix(color, White, 0.6) : Ice;
            int u = x + 7 * side, v = y - 6;
            if (style == 4)
            {
                Bar(u - 4 * side, v - 2, u + side, v + 2, Ink, 1);
                Spark(u - 3 * side, v - 2, 2, color);
                Spark(u + side, v + 2, 2, shine);
                Dot(u, v - 1, White);
            }
            else if (style == 5)
            {
                Bar(u, v, u - 5 * side, v - 3, 0x34c995, 1);
                Bar(u, v, u + 2 * side, v + 4, 0x229984, 1);
                Oval(u, v, 4, 4, Ink);
                Oval(u, v, 3, 3, dyed ? Mix(color, Ink, 0.32) : 0xb61652);
                Oval(u - 1, v - 1, 2, 2, dyed ? color : Rose);
                Bar(u - 2, v - 2, u, v - 2, dyed ? shine : Warm);
                Dot(u, v, dyed ? Mix(color, Ink, 0.55) : 0x9a123f);
                Dot(u + 1, v + 2, dyed ? color : Rose);
            }
            else if (style == 6)
            {
                if (star.Hat != 0 && wornCostume == 0) y -= 6;
                for (int i = -8; i <= 8; i++)
                {
                    int h = Round(2 * Math.Sqrt(1 - i * i / 64.0));
                    Dot(x + i, y - 13 - h, color);
                    Dot(x + i, y - 13 + h, shine);
                }
                Spark(x + 6 * side, y - 14, 2, White);
            }
            else if (style == 13 || style == 14 || style == 18)
                Headband(style, x, y, side, drift, color, dyed, wornCostume == 0 && star.Hat != 0);
            else if (style == 16 && side < 0)
                Box(x - 9, y, 19, 2, dyed ? color : Aqua);
            else if (style > 6) ExtraClip(style, u, v, side, color, dyed);
        }

        private void Face(Idol star, int x, int y, Performance show, double bow, int skin, int hair,
            int cloth, int direction, bool front = false, bool wink = false, int speech = -1)
        {
            int dark = Mix(hair, Ink, 0.47), shine = HairShine(star, hair, 0.5);
            int shade = Mix(skin, 0x993c61, 0.37), eye = Idol.Eyes[star.Eye];
            var pose = show.Pose;
            bool dance = speech < 0 && show.Dancing && !show.PlayingInstrument && islandWave == 0;
            if (dance) { front = pose.FacingFront; wink = pose.Wink; }
            int tilt = Round(3 * bow);
            int fx = front ? x : x + direction * 2, fy = y + tilt;
            Oval(x, y, 9, 9, Ink);
            Oval(x, y - 1, 8, 8, dark);
            Oval(x, y - 2, 7, 6, hair);
            for (int j = -3; j <= 7 && fy + j <= y + 8; j++)
            {
                int r = Math.Min(6, 3 + (7 - j) * 2);
                Box(fx - r - 1, fy + j, 2 * r + 3, 2, Ink);
                Box(fx - r, fy + j, 2 * r + 1, 1, shade);
                if (j < 7 && j >= -1) Box(fx - r + 1, fy + j, 2 * r - 1, 1, skin);
            }
            bool cheer = dance && pose.Cheer;
            double blink = speech >= 0 ? show.StageBeat * .5 + direction * .48 + .5 :
                show.Now + (show.PlayingInstrument ? show.MemberId * 0.71 : 0);
            bool shut = bow > 0.32 || (dance && pose.Closed) || (!wink && blink % 3.7 < 0.13);
            for (int side = -1; side <= 1; side += 2)
            {
                int u = fx + side * 3;
                if (cheer)
                {
                    Box(u - 1, fy + 1, 3, 1, Ink);
                    Dot(u - 2, fy + 2, Ink);
                    Dot(u + 2, fy + 2, Ink);
                }
                else if (shut || (side < 0 && wink))
                {
                    Box(u - 1, fy + 2, 3, 1, Ink);
                    Dot(u + side * 2, fy + 1, Ink);
                }
                else
                {
                    Box(u - 1, fy, 3, 4, White);
                    Box(u - 1, fy, 3, 1, Ink);
                    Dot(u + side * 2, fy, Ink);
                    int iris = u + (front ? (side > 0 ? -1 : 0) : Math.Min(0, direction));
                    Box(iris, fy + 1, 2, 3, Ink);
                    Box(iris, fy + 2, 2, 2, eye);
                    Dot(u, fy + 1, White);
                    Dot(u, fy + 3, Mix(eye, White, 0.34));
                }
                if (bow < 0.45) Box(u + side - 1, fy + 4, 2, 1, Mix(skin, Rose, 0.55));
            }
            if (bow < 0.4)
            {
                double vocal = speech >= 0 ? speech :
                    show.Singing ? show.Sound.Mid * 2.3 + (pose.Frame % 2 == 0 ? 0.4 : -0.2) : 0;
                int lip = fx + (front ? -1 : Math.Min(0, direction));
                int width = front ? 3 : 2;
                Box(lip, fy + 5, width, 1, 0x702c50);
                if (vocal > 0.6) Box(lip, fy + 6, width, 1, vocal > 1 ? 0xfa7481 : 0x912d4e);
                else Dot(lip + (direction < 0 ? width : -1), fy + 4, 0x702c50);
            }

            // Short layered fringe over a turned face. The far cheek remains
            // visible as the head inclines left toward the lightsticks.
            int fringeStyle = star.Fringe == 0 ? AutoFringe[star.Style] : star.Fringe;
            for (int i = -7; i <= 7; i++)
            {
                int a = front ? Math.Abs(i) - 2 : i * direction;
                int fringe = a > 3 ? -2 : a > 0 ? -1 : a > -3 ? -3 : -1;
                if (a == 2) fringe = 0;
                if (a < -3) fringe = 3 + (a == -5 ? 2 : 0);
                if (fringeStyle > 1) fringe = Bangs[fringeStyle - 2][7 + (front ? i : -direction * i)];
                if (star.Style == 15 && fringeStyle == 2) fringe = -1;
                if (star.Style == 16 && fringeStyle == 3) fringe = PermSweep[7 + (front ? i : -direction * i)];
                int top = y - 8 + Round(0.091 * i * i);
                int end = Math.Min(y + 6, fy + fringe);
                Box(x + i, top, 1, end - top + 1, hair);
                Dot(x + i, end, dark);
                if (i != 0 && i != 4) Dot(x + i, top + 2 + tilt / 2, shine);
            }
            Box(x - 4, y - 5 + tilt / 2, 2, 1, Ice);
            FaceLocks(star, fringeStyle, x, y, tilt, hair, dark, shine, direction);
            if (ShowHorseEars(star)) HorseEars(x, y, tilt, hair, shine);
            Hat(star, x, y, cloth, false);
            if (star.AccessoryColor >= 0) cloth = Idol.Fabrics[star.AccessoryColor];
            if (star.Accessory == 0)
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    int u = x + 6 + i * 3, v = y - 7 + i;
                    Oval(u, v, 3, 3, Ink);
                    Oval(u, v, 2, 2, cloth);
                    Box(u - 1, v - 1, 2, 1, Mix(White, cloth, 0.6));
                }
                Oval(x + 6, y - 7, 1, 1, Gold);
                Dot(x + 6, y - 8, White);
            }
            if (star.Accessory == 1)
            {
                int u = x - 8 * direction;
                Oval(u, y + 1, 3, 4, Ink);
                Oval(u, y + 1, 2, 3, cloth);
                Oval(u, y + 1, 1, 2, Steel);
                Box(u, y, 1, 2, Ice);
            }
            if (star.Accessory == 2)
            {
                int u = x + (wornCostume == 0 && star.Hat != 0 ? 6 : 0);
                int crown = star.AccessoryColor < 0 ? Gold : cloth;
                for (int i = -4; i <= 4; i++)
                {
                    int h = 5 - Math.Min(Math.Abs(i), 4 - Math.Abs(i));
                    Box(u + i, y - h - 7, 1, h + 2, Ink);
                    Box(u + i, y - h - 6, 1, h, crown);
                }
                Box(u - 3, y - 8, 7, 1, star.AccessoryColor < 0 ? 0xea8742 : Mix(crown, Ink, 0.4));
                Box(u - 1, y - 10, 3, 2, star.AccessoryColor < 0 ? cloth : Gold);
            }
            Ornament(star, x, y, 1, dance ? pose.FollowThrough() : tilt);
            if (star.Accessory == 16) Visor(star, fx, fy);
            if (star.Accessory == 7 || star.Accessory == 10 || star.Accessory == 23)
                Glasses(star, fx, fy, star.Accessory == 10);
            if (speech < 0 && (show.WearingHeadset || show.DanceHeadset) && bow < 0.4)
                HeadsetMic(x - 8 * direction, fx - 2 * direction, fy, direction, star.Accessory == 1);
        }
    }
}
