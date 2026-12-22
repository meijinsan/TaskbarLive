using System;

namespace Visualizer
{
    internal sealed partial class Stage
    {
        private void PodcastSeat(Performance show, PodcastCue cue, Idol star, int seat, int direction, int desk)
        {
            if (show.StagePosition <= 0) return;
            bool speaking = cue.Host == (direction > 0);
            int mouth = speaking ? cue.Mouth : 0;
            double lift = speaking ? cue.Gesture : 0;
            double answer = speaking ? .5 * cue.Nod : cue.Nod * cue.Nod;
            // Assemble the portrait at the same native scale as the regular
            // cast. The camera enlarges the entire seated pose in one pass.
            const int x = 36, y = 24, table = y + 18;
            int lean = direction * Round(lift);
            int hx = x + lean, hy = y + Round(answer);
            // The left edge of the camera buffer is reserved for this tile.
            for (int row = 0; row < table; row++) Array.Clear(pixels, row * W, 2 * x);
            if (star == null) PodcastHost(hx, hy, x, y + 10, mouth, cue.Beat);
            else
            {
                instrumentOwner = star;
                wornCostume = PreviewGroupCostume || !star.PersonalOutfit ? Costume : 0;
                int skin = Idol.SkinColors[star.Skin], hair = Idol.HairColors[star.Hair];
                int fabric = wornCostume == 0 ? Idol.Fabrics[star.Fabric] : CostumeColors[wornCostume];
                int cloth = wornCostume == 0 && star.TopColor >= 0 ? Idol.Fabrics[star.TopColor] : fabric;
                int skirt = wornCostume == 0 && star.BottomColor >= 0 ? Idol.Fabrics[star.BottomColor] : fabric;
                HairBack(star, hx, hy, -lean, hair, fabric, 0);
                if (wornCostume == 0)
                    Body(star, hx, y + 10, x, y + 22, cloth, skirt, skin, Mix(cloth, White, .56), default(HemMotion));
                else Couture(hx, y + 10, x, y + 22, cloth, skin, default(HemMotion));
                Face(star, hx, hy, show, 0, skin, hair, fabric, direction, speech: mouth);
            }
            PodcastPhones(hx, hy, direction);
            // The desk hides the lap, but the forearms rest on top.
            for (int row = table; row < table + 10; row++) Array.Clear(pixels, row * W, 2 * x);
            int armSkin = star == null ? 0xd38b68 : Idol.SkinColors[star.Skin];
            int sleeve = star == null ? 0xffecd0 : wornCostume != 0 ? CostumeColors[wornCostume] :
                Idol.Fabrics[star.TopColor >= 0 ? star.TopColor : star.Fabric];
            PodcastArm(x, y, direction, cue.Emphasis ? 0 : lift * .38, armSkin, sleeve, star == null);
            PodcastArm(x, y, -direction, cue.Emphasis ? lift : lift * .21, armSkin, sleeve, star == null);

            double zoom = cue.Split ? 1.75 : 2.5;
            double opacity = Performance.Ease(show.StagePosition / .7);
            int shift = direction * Round((speaking ? 3 : 1) * cue.Gesture - 4 * (1 - opacity));
            int eye = desk - Round(18 * zoom) + Round(8 * (1 - opacity) + answer);
            int width = Round(27 * zoom);
            for (int v = 6; v <= 98; v++)
            {
                int row = y + Round((v - eye) / zoom);
                if (row < 0 || row >= table + 10) continue;
                for (int u = -width; u <= width; u++)
                {
                    int color = pixels[row * W + x + Round((u - shift) / zoom)];
                    if (color != 0) Light(seat + u, v, color, opacity);
                }
            }
        }

        private void PodcastPhones(int x, int y, int direction)
        {
            Box(x - 5, y - 12, 11, 3, Ink);
            Box(x - 4, y - 11, 9, 1, 0x706c80);
            for (int side = -1; side <= 1; side += 2)
            {
                int ear = x + side * 9;
                Bar(x + side * 5, y - 11, ear, y - 6, Ink, 1);
                Bar(x + side * 5, y - 11, ear, y - 6, 0x736373);
                Box(ear - 1, y - 6, 3, 6, Ink);
                Box(ear, y - 5, 1, 4, Edge);
                int radius = side == direction ? 2 : 3;
                Oval(ear, y + 1, radius, 5, Ink);
                Oval(ear, y + 1, radius - 1, 4, 0x544e63);
                Oval(ear, y + 1, radius - 1, 3, 0x272238);
                Dot(ear, y - 2, 0x968f9b);
                if (side != direction)
                {
                    Box(ear - 1, y, 2, 3, 0x6d687c);
                    Bar(ear, y + 5, ear + side, y + 11, Ink);
                    Bar(ear + side, y + 11, ear, y + 17, Ink);
                }
            }
        }

        private void PodcastArm(int x, int y, int side, double lift, int skin, int cloth, bool host)
        {
            int shoulder = x + side * (host ? 7 : 4), elbow = x + side * (host ? 12 : 10);
            int floor = y + 18;
            // Rotate the forearm around a planted elbow. The palm opens as
            // it clears the microphone, then folds in on the return.
            double angle = lift * 2.25;
            int hand = elbow - side * Round(8 * Math.Cos(angle));
            int palm = floor - Round(9 * Math.Sin(angle) + 3 * lift);
            if (host)
            {
                Limb(shoulder, y + 11, elbow, floor, Ink, 4);
                Limb(shoulder, y + 11, elbow, floor, skin, 3);
                Limb(shoulder, y + 11, shoulder + 2 * side, y + 13, 0xdfbfa2, 4);
                Limb(shoulder, y + 10, shoulder + 2 * side, y + 12, cloth, 3);
                Limb(elbow, floor, hand, palm, Ink, 3);
                Limb(elbow, floor, hand, palm, skin, 2);
                // Dark, broken bands wrap around both tattooed forearms.
                for (int i = 0; i < 6; i++)
                {
                    int u = elbow + (hand - elbow) * i / 7, v = floor + (palm - floor) * i / 7;
                    int ink = i % 2 == 0 ? 0x594351 : 0x96574c;
                    Bar(u - 1, v, u, v - 2, ink);
                    Box(u, v + 1, 2, 1, ink);
                }
                Box(hand - 2, palm - 1, 5, 3, skin);
                Box(hand - 1, palm - 2, 3, 1, 0xf8b18c);
            }
            else Arm(shoulder, y + 10, elbow, floor, hand, palm, cloth, skin);
            if (lift < .65) return;
            int shade = Mix(skin, 0xa24142, .36);
            int reach = Round(4 * Performance.Ease((lift - .65) / .35));
            Limb(hand, palm, hand + side, palm - reach, Ink, 2);
            Limb(hand, palm, hand + side, palm - reach, skin, 1);
            Bar(hand - side, palm, hand - 2 * side, palm - 1, shade);
            Dot(hand - 2 * side, palm - 2, skin);
            if (reach > 2) Bar(hand + side, palm - reach, hand + side, palm - reach + 1, shade);
        }

        // The solo guest's interviewer, drawn from the supplied host still.
        private void PodcastHost(int x, int y, int body, int shoulder, int mouth, double beat)
        {
            const int shadow = 0x9e5547, skin = 0xe69a71, light = 0xffbf8c;
            // Cream shirt, crew neck and a worn circular print.
            Oval(body, shoulder + 8, 12, 11, Ink);
            Oval(body, shoulder + 8, 11, 10, 0xe1c0a4);
            Oval(body, shoulder + 7, 9, 9, 0xffecd0);
            Oval(body + 1, shoulder + 6, 5, 4, 0x916659);
            Oval(body + 1, shoulder + 6, 4, 3, 0xf6d7ac);
            Oval(body + 1, shoulder + 6, 3, 2, 0xbd5542);
            Box(body - 1, shoulder + 5, 4, 1, 0xf7c277);
            Oval(body, shoulder - 1, 5, 2, 0x99604f);
            Box(body - 4, shoulder - 4, 9, 4, shadow);

            // Dome, temple shadow, cheekbones and square jaw.
            Oval(x, y - 1, 9, 10, Ink);
            Oval(x, y - 1, 8, 9, shadow);
            Oval(x + 1, y - 2, 7, 8, skin);
            Oval(x + 1, y - 5, 6, 4, light);
            Box(x - 3, y - 8, 4, 1, 0xffe6b3);
            Box(x - 4, y - 7, 2, 1, 0xffdca4);
            Box(x - 3, y - 4, 8, 1, 0xe69871);
            Box(x - 5, y + 1, 13, 7, Ink);
            Box(x - 4, y + 2, 11, 7, Ink);
            Box(x - 4, y, 11, 7, 0xac6654);
            Box(x - 3, y + 5, 9, 3, 0xb7775c);
            Box(x - 4, y + 1, 11, 3, skin);
            Box(x - 4, y + 2, 3, 1, light);
            Box(x + 2, y + 1, 2, 2, light);
            Box(x + 2, y + 3, 3, 1, shadow);
            int brow = mouth == 2 ? -1 : 0;
            bool blink = (beat + .9) % 7.3 < .22;
            for (int side = -1; side <= 1; side += 2)
            {
                int u = x + 2 + side * 3;
                Bar(u - side, y - 2 + brow, u + side, y - 3 + brow, 0x60323a);
                Box(u - 1, y, 3, 1, 0x512f38);
                if (!blink)
                {
                    Box(u - 1, y, 3, 2, 0xffe5c2);
                    Box(u, y, 2, 2, 0x3e2731);
                    Dot(u, y, 0xfce4c4);
                }
                Box(u - 1, y + 2, 2, 1, 0xb56b55);
            }
            Box(x, y + 5, 5, 1 + mouth, 0x562d36);
            if (mouth > 0) Box(x + 1, y + 5, 3, 1, 0xffe7c9);
            if (mouth == 2) Box(x + 1, y + 7, 3, 1, 0xc26362);
            for (int i = 0; i < 3; i++) Dot(x - 3 + i, y + 7 - i % 2, 0x835045);
        }
    }
}
