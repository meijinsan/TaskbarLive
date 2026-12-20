using System;

namespace Visualizer
{
    // "One More Lightstick" · 32 bars in D at 128 BPM.
    // The 16 two-bar phrases land on the cuts in the one-minute film.
    internal sealed partial class TrailerScore
    {
        public static void WriteEncore(string path)
        {
            var score = new TrailerScore(32);
            score.EncoreMelody();
            score.EncoreBand();
            score.PianoBreak();
            score.Mix(EncorePulse);
            score.EncoreDrums();
            score.Master(path, EncoreLevel);
        }

        void EncoreMelody()
        {
            // The opening fanfare returns over the venue climb and modulates
            // through a secondary dominant in the arena. Leave the piano break
            // open for swung phrasing in PianoBreak.
            string[] bars = {
                "A53 F#51 D52 E52 F#53 E51 C#52 A42", "C#53 A41 F#42 A42 B45 D51 E51 F#51",
                "F#43 A41 D52 C#52 A44 -2 F#41 E41", "D42 F#42 B42 C#52 A45 -1 B41 C#51",
                "D53 B41 G42 B42 C#54 E52 C#52", "A42 C#52 E53 C#51 D#52 F#52 A54",
                "G53 E51 B42 D52 C#52 A42 B43 C#51", "E52 F#52 C#52 A42 B44 -2 A41 B41",
                "D53 G51 F#52 D52 E54 C#52 E52", "F#52 E51 C#51 A42 C#52 D56 B42",
                "G#43 B41 E52 F#52 G#52 E52 B41 E51 G#52", "A54 E52 C#52 G52 F#52 E52 C#52",
                "A53 F#51 D52 E52 F#53 E51 C#52 A42", "C#53 A41 F#42 A42 B44 F#52 D52",
                "E52 G52 B44 C#52 E52 A44", "B43 D51 G54 A54 -4",
                "-8 -8", "-8 -8",
                "B43 D51 G52 F#52 E53 C#51 A42 C#52", "F#54 E52 C#52 D#52 F#52 A52 F#52",
                "G53 E51 B42 D52 C#52 A42 B43 C#51", "E52 F#52 C#52 A42 B43 C#51 D52 F#52",
                "G53 D51 B42 D52 A#43 D51 G52 D52", "E52 D52 A44 C#53 D51 E52 F#52",
                "A53 F#51 D52 E52 F#53 E51 C#52 A42", "C#53 A#41 F#42 A#42 B43 C#51 D52 F#52",
                "G53 E51 D52 E52 A53 E51 C#52 A42", "B42 D52 G52 F#52 E53 C#51 E52 F#52",
                "F#42 A42 D54 C#54 A42 E42", "F#43 D41 B34 C#44 E42 F#42",
                "A53 F#51 D52 E52 F#52 E52 C#52 A42", "D58 -8",
            };
            for (int i = 0; i < bars.Length; i++)
            {
                int b = i * 4;
                bool keys = (b >= 8 && b < 24) || (b >= 72 && b < 80) || (b >= 112 && b < 120);
                bool band = b < 8 || (b >= 48 && b < 56) || (b >= 96 && b < 112);
                bool solo = b == 40 || b == 44;
                Line(i, bars[i], keys ? Voice.Keys : solo ? Voice.Guitar : Voice.Hook,
                    keys ? .218 : solo ? .18 : .166, solo ? -.21 : -.035);
                if (keys || band || b >= 120 || b == 24)
                    Line(i, bars[i], Voice.Glass, keys ? .071 : .053, .24, keys ? 12 : 0);
                if (band || (b >= 24 && b < 40) || solo || (b >= 80 && b < 96))
                    Line(i, bars[i], solo ? Voice.Chop : Voice.Guitar, solo ? .094 : .068, .22, -12);
            }
            // Answer the synchronized refrain in thirds and sixths.
            Line(24, "F#53 D51 B42 C#52 D53 C#51 A42 F#42", Voice.Hook, .068, -.45);
            Line(25, "A#43 F#41 C#42 F#42 G#43 A#41 B42 D52", Voice.Hook, .064, .45);
            Line(26, "E53 B41 B42 C#52 F#53 C#51 A42 F#42", Voice.Hook, .06, -.45);
            Line(27, "G42 B42 D52 D52 C#53 A41 C#52 D52", Voice.Hook, .065, .45);

            // A double chime on Next followed by a single glassy logo tag.
            Play(Voice.Glass, 63.73, Note("A5"), .23, .16, -.25);
            Play(Voice.Glass, 63.86, Note("E6"), .19, .13, .25);
            string[] tag = { "D5", "F#5", "A5", "E6", "D6" };
            for (int j = 0; j < tag.Length; j++)
                Play(Voice.Glass, 124.37 + j * .24, Note(tag[j]), 1.4, .135, j * .3 - .6);
        }

        void EncoreBand()
        {
            // One bass note plus four voices. Move the inner lines by step.
            string[] chords = {
                "G1 F#3 A3 B3 D4", "A1 E3 A3 C#4 F#4", "F#2 E3 A3 C#4 F#4", "B1 F#3 A3 B3 D4",
                "D2 F#3 A3 D4 E4", "C#2 E3 A3 C#4 E4", "A1 E3 G3 A3 C#4", "B1 F#3 A3 B3 D#4",
                "E2 G3 B3 D4 F#4", "E2 G#3 B3 E4 F#4", "E2 G#3 B3 D4 E4", "A1 E3 A3 C#4 E4",
                "G1 E3 G3 A#3 D4", "A1 E3 A3 D4 E4", "F#2 E3 A#3 C#4 F#4", "D2 D3 F#3 A3 E4"
            };
            int[] progression = {
                0,1,2,3, 4,5,3,1, 0,6,2,7, 8,6,2,3,
                0,1,2,3, 9,10,11,6, 0,1,2,3, 8,2,0,11,
                -1,-1,-1,-1, 0,1,2,7, 8,1,2,3, 0,12,13,11,
                0,1,14,3, 8,2,0,11, 4,5,3,1, 0,1,15
            };
            int[] order = { 1, 3, 2, 4, 2, 3, 4, 3 };
            for (int j = 0; j < progression.Length; j++)
            {
                if (progression[j] < 0) continue;
                int b = j * 2;
                int[] p = Array.ConvertAll(chords[progression[j]].Split(' '), Note);
                bool sparse = b >= 8 && b < 24 || b >= 72 && b < 76;
                bool booth = b >= 112 && b < 120;
                bool refrain = b < 8 || b >= 48 && b < 56 || b >= 96 && b < 112;
                bool tag = b == 124;
                double hold = b == 62 ? .88 : tag ? 2.65 : 1.9;
                for (int k = 1; k <= 4; k++)
                {
                    double pan = k % 2 == 0 ? .62 : -.62;
                    Play(Voice.Pad, b, p[k], hold, booth ? .031 : sparse ? .042 : .061, pan);
                    Play(Voice.Keys, b + k * (booth ? .069 : .013), p[k], hold,
                        booth || sparse ? .096 : .063, -pan);
                    if (tag) Play(Voice.Chop, b, p[k] + 12, 1.2, .048, pan);
                    if (booth || tag) continue;
                    // Upstrokes, with open space around the guitar break.
                    for (int n = 0; n < hold && n < 2; n++)
                    {
                        if (b >= 40 && b < 48 && n == 0) continue;
                        double onset = b + n + .50 + .008 * (n == 0 ? k : 5 - k);
                        Play(sparse ? Voice.Keys : Voice.Chop, onset, p[k],
                            n == 0 ? .21 : .34, sparse ? .044 : refrain ? .073 : .061, -pan);
                    }
                }
                if (booth)
                {
                    Play(Voice.Keys, b, p[0] + 12, 1.55, .161, -.11);
                    continue;
                }
                Play(Voice.Bass, b, p[0], tag ? 1.9 : sparse ? .84 : .38, sparse ? .203 : .258);
                if (tag) continue;
                if (!sparse) Play(Voice.Bass, b + .5, p[0], .32, .211);
                if (hold > 1)
                {
                    Play(Voice.Bass, b + 1, p[0] + 12, .24, .156);
                    Play(Voice.Bass, b + 1.5, p[0], .39, .20);
                    if (j % 2 == 1 && !sparse)
                        Play(Voice.Bass, b + 1.25, p[0] + 12, .17, .111);
                }
                if (sparse || b >= 40 && b < 48) continue;
                // Spin the high arpeggio across the stereo field with the ring.
                bool spin = b >= 88 && b < 96;
                for (int n = 0; n < 4 * hold; n++)
                {
                    if (!spin && n % 2 == 0 && !refrain) continue;
                    Play(Voice.Glass, b + n * .25, p[order[n]] + 12, .3, spin ? .098 : .046,
                        spin ? .87 * Sin((b + n * .25) / 4) : n % 2 == 0 ? -.61 : .61);
                }
                if (refrain)
                {
                    // Two independent guitar takes, playing a root and fifth.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double onset = b + .018 + side * .012;
                        Play(Voice.Guitar, onset, p[0] + 12, 1.27, .053, .75 * side);
                        Play(Voice.Guitar, onset + .017, p[0] + 19, 1.24, .039, .75 * side);
                    }
                }
            }
        }

        void PianoBreak()
        {
            // The lounge quotes the title at a swung eighth-note spacing.
            string[] voicings = { "F#3 A3 C#4 E4", "D#3 A3 C#4 F#4", "G3 B3 D4 F#4", "G3 B3 C#4 F#4" };
            string[] bass = { "D2", "A1", "B1", "D#2", "E2", "B1", "A1", "F#1" };
            string[] keys = { "A5", "F#5", "D5", "E5", "F#5", "D#5", "B4", "C#5",
                              "D5", "B4", "G4", "B4", "C#5", "E5", "F#5", "D5" };
            for (int n = 0; n < 8; n++)
            {
                double b = 64 + n;
                Play(Voice.Bass, b, Note(bass[n]), .77, .182, -.05);
                Play(Voice.Keys, b, Note(bass[n]) + 12, .54, .094, -.21);
                Play(Voice.Keys, b, Note(keys[2 * n]), .49, .25, .21);
                Play(Voice.Keys, b + .64, Note(keys[2 * n + 1]), .30, .178, .26);
                int k = 0;
                foreach (string pitch in voicings[n / 2].Split(' '))
                    Play(Voice.Keys, b + .014 * k++ + (n % 2 == 0 ? 0 : .61), Note(pitch),
                        n % 2 == 0 ? 1.18 : .23, n % 2 == 0 ? .128 : .075, -.34);
            }
        }

        void EncoreDrums()
        {
            for (int n = 0; n <= 124; n++)
            {
                if (n == 63 || n > 112 && n < 120) continue;
                if (n >= 64 && n < 72)
                {
                    Hit(n % 2 == 0 ? Drum.Kick : Drum.Snare, n + .018, n % 2 == 0 ? .184 : .106, .19);
                    Hit(Drum.Open, n, .143, .23, .3);
                    if (n % 2 == 1) Hit(Drum.Hat, n + .64, .116, .13, -.33);
                    continue;
                }
                bool sparse = n >= 8 && n < 16 || n >= 72 && n < 76;
                bool fill = n >= 46 && n < 48 || n >= 94 && n < 96 || n == 111;
                double strength = n >= 96 && n < 112 ? 1.08 : sparse || n == 112 ? .72 :
                    n >= 56 && n < 64 || n >= 120 ? .86 : 1;
                if (n % 2 == 0 || !sparse && !fill) Hit(Drum.Kick, n, .50 * strength, .255);
                if (n == 124 || n == 112) continue;
                if (n % 2 == 1 && !fill) Hit(Drum.Snare, n + .011, .32 * strength, .249, -.1);
                Hit(Drum.Hat, n, .097 * strength, .128, -.27);
                Hit(sparse ? Drum.Hat : Drum.Open, n + .505, .17 * strength, .214, .17);
                if (n % 4 == 2 && !sparse && !fill)
                {
                    Hit(Drum.Hat, n + .255, .079, .09, .45);
                    Hit(Drum.Hat, n + .76, .082, .10, -.4);
                }
                if (n >= 60 && n < 63 || n >= 92 && n < 96)
                {
                    int steps = n == 60 || n == 92 ? 2 : n == 62 || n == 95 ? 8 : 4;
                    for (int j = 0; j < steps; j++)
                        Hit(Drum.Snare, n + j / (double)steps, .09 + j * .011, .13, .21);
                }
                if (fill)
                    for (int k = 0; k < 4; k++)
                        Hit(k < 2 && n % 2 == 0 ? Drum.Snare : Drum.Tom, n + .25 * k,
                            .213 + k * .014, .26, .34 * k - .49);
            }
            foreach (int b in new[] { 0, 16, 24, 32, 40, 48, 72, 80, 88, 96, 104, 112, 120, 124 })
            {
                Hit(Drum.Crash, b, .113, 1.31, -.71);
                Hit(Drum.Crash, b + .019, .115, 1.21, .69);
            }
            foreach (int b in new[] { 7, 15, 23, 31, 39, 55, 79, 87, 103, 123 })
                for (int k = 1; k <= 3; k++)
                    Hit(Drum.Tom, b + k * .25, .151 + .026 * k, .23, .46 * (k - 2));
            foreach (int b in new[] { 8, 16, 24, 32, 40, 48, 63, 72, 80, 88, 96, 112, 120 })
            {
                double span = b == 63 || b == 96 ? 4 : b == 48 || b == 120 ? 2 : 1;
                Hit(Drum.Rise, b - span, .243, span * Beat / Rate, -.53);
                Hit(Drum.Rise, b - span, .226, span * Beat / Rate, .53);
            }
        }

        static double EncorePulse(double b)
        {
            double depth = (b >= 8 && b < 16 || b >= 72 && b < 76) ? .22 : .51;
            depth *= 1 - Smooth((b - 63) / .25) * Smooth((72 - b) / .18);
            depth *= 1 - Smooth((b - 112) / .28) * Smooth((120 - b) / .16);
            depth *= Smooth((125 - b) / .28);
            double gain = 1 - depth * (1 - Smooth((b % 1) / .44) + Smooth((b % 1 - .962) / .038));
            return gain * (1 - .86 * Smooth((b - 63) / .15) * Smooth((63.73 - b) / .11));
        }

        static double EncoreLevel(double b)
        {
            return 1 - .11 * Smooth((b - 7.83) / .17) * Smooth((24 - b) / 5)
                + .14 * Smooth((b - 63.84) / .16) * Smooth((72 - b) / .49)
                + .047 * Smooth((b - 95.83) / .17) * Smooth((112 - b) / .13);
        }
    }
}
