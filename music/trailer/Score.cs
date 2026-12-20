using System;
using System.IO;
using System.Text;

namespace Visualizer
{
    // "Front Row" · 16 bars in E at 128 BPM. Synthesized offline for the trailer.
    internal sealed partial class TrailerScore
    {
        const int Rate = 48000, Beat = Rate * 60 / 128;
        readonly int Samples;
        readonly double[] left, right, room;
        readonly double[] table = new double[16384];
        readonly Random noise = new Random(2001);
        enum Voice { Hook, Keys, Glass, Pad, Bass, Chop, Guitar }

        TrailerScore(int bars)
        {
            Samples = bars * 4 * Beat;
            left = new double[Samples];
            right = new double[Samples];
            room = new double[Samples];
            for (int i = 0; i < table.Length; i++)
                table[i] = Math.Sin(i * Math.PI * 2 / table.Length);
        }

        static int At(double beat) { return (int)Math.Round(beat * Beat); }
        double Sin(double phase) { return table[(int)(phase * table.Length) & (table.Length - 1)]; }
        static double Smooth(double x) { return x <= 0 ? 0 : x >= 1 ? 1 : x * x * (3 - 2 * x); }

        // A note name is followed by octave and optionally sixteenth-note duration.
        static int Note(string s)
        {
            int sharp = s[1] == '#' ? 1 : 0;
            return (s[sharp + 1] - '0' + 1) * 12 + "C D EF G A B".IndexOf(s[0]) + sharp;
        }

        void Play(Voice v, double b, int pitch, double duration, double gain, double pan = 0)
        {
            double hz = 440 * Math.Pow(2, (pitch - 69) / 12.0);
            double attack = .005, release = .071, send = .25;
            switch (v)
            {
                case Voice.Glass: attack = .002; release = .42; send = .48; break;
                case Voice.Pad: attack = .085; release = .26; send = .33; break;
                case Voice.Keys: attack = .002; release = .19; send = .28; break;
                case Voice.Chop: attack = .003; release = .05; send = .14; break;
                case Voice.Guitar: attack = .002; release = .09; send = .20; break;
                case Voice.Bass: attack = .004; release = .03; send = 0; break;
            }
            gain *= Math.Min(1, Math.Sqrt(740 / hz));
            double gl = Math.Sqrt(1 - pan), gr = Math.Sqrt(1 + pan);
            double phase = 0, hold = duration * Beat / Rate;
            int start = At(b), end = Math.Min(Samples, start + (int)((hold + release) * Rate));
            for (int i = start; i < end; i++)
            {
                double t = (i - start) / (double)Rate;
                double env = Smooth(t / attack) * Smooth(1 - (t - hold) / release);
                double x, speed = hz / Rate;
                switch (v)
                {
                    case Voice.Hook:
                        // A rounded pulse, a little scoop and a second, drifting reed.
                        speed *= 1 - .044 * Math.Exp(-112 * t) + .0048 * Smooth((t - .08) / .18) * Sin(5.8 * t);
                        x = .74 * Sin(phase) + .19 * Sin(2 * phase) + .23 * Sin(3 * phase) +
                            .075 * Sin(5 * phase) + .21 * Sin(phase * 1.004);
                        env *= .77 + .23 * Math.Exp(-15 * t);
                        break;
                    case Voice.Glass:
                        x = Sin(phase) + .34 * Sin(phase * 2.006) * Math.Exp(-11 * t) +
                            .21 * Sin(phase * 3.981) * Math.Exp(-24 * t);
                        env *= Math.Exp(-4.9 * t);
                        break;
                    case Voice.Keys:
                        x = Sin(phase + .115 * Sin(2.002 * phase) * Math.Exp(-9 * t)) +
                            .33 * Sin(2.004 * phase) + .16 * Sin(3.01 * phase) * Math.Exp(-7 * t);
                        env *= Math.Exp(-4.1 * t);
                        break;
                    case Voice.Chop:
                        x = .69 * Sin(phase) + .49 * Sin(phase * .995) + .39 * Sin(2 * phase) +
                            .31 * Sin(3.006 * phase) + .2 * Sin(4.005 * phase) + .12 * Sin(6.01 * phase);
                        env *= .53 + .47 * Math.Exp(-19 * t);
                        break;
                    case Voice.Pad:
                        x = .43 * (Sin(phase * 1.006) + Sin(phase * .994) +
                            .46 * Sin(phase) + .48 * Sin(phase * 2.001) + .25 * Sin(phase * 3.008));
                        break;
                    case Voice.Guitar:
                        // A sharp pick, bent slightly high at the attack, through
                        // a soft clipper. Let the upper partials decay first.
                        double pick = Math.Exp(-12 * t);
                        speed *= 1 + .018 * pick + .006 * Smooth((t - .09) / .09) * Sin(5.3 * t);
                        double stringTone = Sin(phase) + .44 * Sin(phase * 2.001)
                            + .28 * Sin(phase * 3.004) + .13 * Sin(phase * 4.008)
                            + pick * (.38 * Sin(phase * 5.013) + .26 * Sin(phase * 7.024));
                        x = Math.Tanh((1.51 + .98 * pick) * stringTone) + .20 * Sin(phase * .996);
                        env *= .74 + .26 * pick;
                        break;
                    default:
                        speed *= 1 + .065 * Math.Exp(-92 * t);
                        x = Sin(phase) + .34 * Sin(phase * 2) - .15 * Sin(phase * 3) +
                            (.37 * Sin(phase * 4) + .14 * Sin(phase * 7)) * Math.Exp(-19 * t);
                        env *= .78 + .22 * Math.Exp(-11 * t);
                        break;
                }
                phase += speed;
                x *= env * gain;
                left[i] += x * gl;
                right[i] += x * gr;
                room[i] += x * send;
            }
        }

        void Line(int bar, string notes, Voice voice, double gain, double pan = 0, int shift = 0)
        {
            int pos = 0;
            foreach (string token in notes.Split(' '))
            {
                int span = token[token.Length - 1] - '0';
                if (token[0] != '-')
                {
                    double accent = pos % 4 == 0 ? 1 : pos % 2 == 0 ? .94 : .84;
                    Play(voice, bar * 4 + pos * .25, Note(token) + shift, span * .22, gain * accent, pan);
                }
                pos += span;
            }
            if (pos != 16) throw new InvalidDataException("Wrong note count in bar " + bar);
        }

        void Melody()
        {
            const string hook = "E53 C#52 B41 C#54 -2 E52 F#52";
            const string answer = "D#53 B42 A41 B46 -2 G#41 F#41";
            string[] phrases = {
                hook, answer,
                "G#43 E41 F#42 G#42 B44 -2 G#42", "C#53 B41 G#42 E42 F#43 G#41 B44",
                "C#53 E51 B42 A42 G#43 A41 B42 C#52", "B44 E52 F#52 D#54 B42 A42",
                "B43 G#42 F#41 G#42 C#53 B41 G#42 E#42", "F#44 A42 C#52 B42 D#52 E52 F#52",
                "G#56 E52 C#53 E51 F#52 E52", "D#54 B42 D#52 F#54 E52 D#52",
                "B43 G#41 B42 D#52 E54 C#52 B42", "A42 B42 C#52 A42 B42 D#52 -4",
                hook, "D#53 B42 A41 B44 D#52 E52 F#52",
                "G#53 F#51 E53 C#51 A42 B42 D#52 F#52", "E58 -8"
            };
            for (int bar = 0; bar < phrases.Length; bar++)
            {
                bool bridge = bar >= 2 && bar < 6;
                bool chorus = bar >= 12 || bar == 8 || bar == 9;
                Line(bar, phrases[bar], bridge ? Voice.Keys : Voice.Hook, bridge ? .203 : .159, -.05);
                if (bar <= 5 || chorus)
                    Line(bar, phrases[bar], Voice.Glass, bridge ? .077 : .054, .27, bridge ? 12 : 0);
                if (chorus || bar == 6 || bar == 7)
                    Line(bar, phrases[bar], Voice.Chop, .075, .12, -12);
            }
            Line(12, "C#53 A42 G#41 A44 -2 C#52 D#52", Voice.Hook, .052, -.42);
            Line(13, "B43 F#42 E41 F#44 B42 C#52 D#52", Voice.Hook, .055, .42);
            // The sparkle at the end of the tag answers the short Next sound.
            Play(Voice.Glass, 47.66, 83, .18, .126, -.2);
            Play(Voice.Glass, 47.81, 90, .18, .10, .2);
            int[] tag = { 76, 80, 83, 90, 88 };
            for (int i = 0; i < tag.Length; i++)
                Play(Voice.Glass, 60.5 + i * .245, tag[i], 1.3, .11, -.64 + i * .32);
        }

        void Band()
        {
            // Bass and four close-voiced upper parts. Most changes last half a bar.
            string[] chords = {
                "A1 E3 G#3 B3 C#4", "B1 F#3 A3 B3 D#4", "E2 E3 G#3 B3 F#4",
                "D#2 F#3 B3 D#4 F#4", "C#2 G#3 B3 C#4 E4", "B1 F#3 A3 B3 E4",
                "G#1 F#3 G#3 B3 D#4", "C#2 G#3 B3 C#4 F4", "F#2 E3 A3 C#4 F#4",
                "G#1 F#3 G#3 C4 D#4", "E2 E3 G#3 B3 E4"
            };
            int[] changes = {
                0,0,1,1, 2,3,4,1, 0,0,5,1, 6,7,8,1,
                0,0,1,1, 6,4,8,1, 0,0,1,1, 9,4,8,1, 10
            };
            int[] order = { 1, 3, 2, 4, 2, 3, 4, 3 };
            double b = 0;
            for (int j = 0; j < changes.Length; j++)
            {
                int[] p = Array.ConvertAll(chords[changes[j]].Split(' '), Note);
                double span = b >= 56 && b < 60 ? 1 : 2;
                bool breakDown = b >= 8 && b < 24, chorus = b >= 48, end = b == 60;
                double hold = b == 46 ? .92 : end ? 1.56 : span - .08;
                for (int k = 1; k <= 4; k++)
                {
                    double pan = k % 2 == 0 ? .68 : -.68;
                    Play(Voice.Pad, b, p[k], hold, breakDown ? .037 : .069, pan);
                    Play(Voice.Keys, b + k * .011, p[k], hold, breakDown ? .09 : .062, -pan);
                    if (end) Play(Voice.Chop, b, p[k] + 12, .87, .044, pan);
                }
                for (int n = 0; n < hold && n < 2 && !end; n++)
                {
                    for (int k = 1; k <= 4; k++)
                        Play(breakDown ? Voice.Keys : Voice.Chop, b + n + .5 + .006 * k, p[k],
                            breakDown ? .28 : .31, breakDown ? .046 : chorus ? .076 : .061, k % 2 == 0 ? -.72 : .72);
                }
                Play(Voice.Bass, b, p[0], end ? 1.37 : .41, .26);
                if (end) break;
                Play(Voice.Bass, b + .5, p[0], .32, .205);
                if (hold > 1)
                {
                    Play(Voice.Bass, b + 1, p[0] + 12, .23, .149);
                    Play(Voice.Bass, b + 1.5, p[0], .37, .21);
                    if (b >= 24 && j % 2 == 1)
                        Play(Voice.Bass, b + 1.25, p[0] + 12, .17, .118);
                }
                if (b >= 16 || b < 8)
                    for (int k = 0; k < 4 * hold; k++)
                    {
                        if (b < 16 && k % 2 == 0) continue;
                        Play(Voice.Glass, b + k * .25, p[order[k]] + 12, .26,
                            b >= 16 && b < 24 ? .085 : .044, k % 2 == 1 ? -.62 : .62);
                    }
                b += span;
            }
        }

        enum Drum { Kick, Snare, Open, Hat, Crash, Tom, Rise }
        void Hit(Drum v, double b, double gain, double seconds, double pan = 0)
        {
            int start = At(b), end = Math.Min(Samples, start + (int)(seconds * Rate));
            double gl = Math.Sqrt(1 - pan), gr = Math.Sqrt(1 + pan);
            double slow = 0, fast = 0, phase = 0;
            for (int i = start; i < end; i++)
            {
                double t = (i - start) / (double)Rate;
                double env = Smooth(t * 1100) * Smooth((seconds - t) * 29);
                double white = noise.NextDouble() * 2 - 1;
                slow += .116 * (white - slow);
                fast += .61 * (white - fast);
                double body = fast - slow, air = white - fast;
                double x;
                switch (v)
                {
                    case Drum.Kick:
                        phase += (49 + 146 * Math.Exp(-44 * t) + 460 * Math.Exp(-485 * t)) / Rate;
                        x = (Sin(phase) + .25 * Sin(2 * phase) * Math.Exp(-9 * t)) *
                            Math.Exp(-12 * t) + .57 * fast * Math.Exp(-167 * t);
                        break;
                    case Drum.Snare:
                        // Three staggered bursts form the clap behind the backbeat.
                        phase += (181 + 83 * Math.Exp(-65 * t)) / Rate;
                        double hand = t < .032 ? Math.Exp(-110 * (t % .011)) : .88 * Math.Exp(-21 * (t - .032));
                        x = (body + .31 * air) * hand + (.64 * Sin(phase) + .23 * Sin(1.62 * phase)) * Math.Exp(-25 * t);
                        break;
                    case Drum.Tom:
                        phase += (112 - 33 * pan + 64 * Math.Exp(-34 * t)) / Rate;
                        x = (Sin(phase) + .32 * Sin(phase * 1.68)) * Math.Exp(-13 * t) + body * Math.Exp(-94 * t);
                        break;
                    case Drum.Rise:
                        double s = t / seconds;
                        x = (slow + .42 * s * body + .085 * Sin(122 * t + 274 * t * s * s))
                            * s * s * (.85 + .15 * Sin(11 * t + 2 * t * s));
                        break;
                    default:
                        double tail = v == Drum.Crash ? 3.9 : v == Drum.Hat ? 67 : 17;
                        x = (air + .21 * body + .056 * Sin(t * 8130) * Sin(t * 6803)) * Math.Exp(-tail * t);
                        break;
                }
                x *= env * gain;
                left[i] += x * gl;
                right[i] += x * gr;
                if (v == Drum.Snare && i + 2141 < Samples)
                {
                    left[i + 1667] += .14 * x;
                    right[i + 2141] += .12 * x;
                }
            }
        }

        void Rhythm()
        {
            for (int n = 0; n <= 60; n++)
            {
                if (n == 47) continue;
                bool quiet = n >= 8 && n < 16;
                double strength = n >= 48 ? 1.06 : quiet ? .72 : n >= 40 && n < 46 ? .83 : 1;
                if (!quiet || n % 2 == 0)
                    Hit(Drum.Kick, n, .49 * strength, .265);
                if (n == 60) break;
                if (n % 2 == 1) Hit(Drum.Snare, n + .011, strength * .31, .247, -.12);
                Hit(Drum.Hat, n, .094 * strength, .14, -.25);
                Hit(quiet ? Drum.Hat : Drum.Open, n + .507, .159 * strength, .209, .21);
                if (!quiet && n % 4 == 2)
                {
                    Hit(Drum.Hat, n + .263, .065, .10, .37);
                    Hit(Drum.Hat, n + .76, .085, .10, -.43);
                }
                if (n >= 44 && n < 47)
                {
                    int steps = n == 44 ? 2 : n == 45 ? 4 : 8;
                    for (int j = 1; j <= steps; j++)
                        Hit(Drum.Snare, n + j / (double)steps, .086 + j * .012, .115, .18);
                }
            }
            foreach (int b in new[] { 0, 16, 24, 32, 48, 60 })
            {
                Hit(Drum.Crash, b, .113, 1.29, -.71);
                Hit(Drum.Crash, b + .019, .11, 1.19, .7);
            }
            foreach (int b in new[] { 7, 15, 23, 31, 39, 55, 59 })
                for (int i = 1; i <= 3; i++)
                    Hit(Drum.Tom, b + i * .25, .146 + .031 * i, .25, .52 * (i - 2));
            foreach (int b in new[] { 8, 16, 24, 32, 47, 60 })
            {
                double span = b == 47 ? 4 : 1;
                Hit(Drum.Rise, b - span, .242, span * Beat / Rate, -.52);
                Hit(Drum.Rise, b - span, .226, span * Beat / Rate, .52);
            }
        }

        static double FrontRowPulse(double beat)
        {
            // Duck the harmony for the kick. Let the keys breathe over
            // the lighter street corner beat and the final chord ring out.
            double pump = 1 - Smooth((beat - 7.92) / .08) * Smooth((16 - beat) / .1);
            pump *= Smooth((60.9 - beat) / .26);
            double pulse = 1 - .53 * pump * (1 - Smooth((beat % 1) / .43) + Smooth((beat % 1 - .964) / .036));
            return pulse * (1 - .78 * Smooth((beat - 47) / .16) * Smooth((47.66 - beat) / .13));
        }

        void Mix(Func<double, double> pulseAt)
        {
            // Diffuse the synth bus into a small stereo room. A dotted eighth
            // tap echoes the hook on the left and answers on the right.
            int[] delay = { 1429, 1667, 1769, 1811, 2011, 2137, 2281, 2371 };
            for (int k = 0; k < delay.Length; k++)
            {
                var line = new double[delay[k]];
                double low = 0;
                for (int i = 0, p = 0; i < Samples; ++i)
                {
                    double echo = line[p];
                    low += .34 * (echo - low);
                    line[p] = room[i] + low * .756;
                    if (++p == line.Length) p = 0;
                    left[i] += echo * (k % 2 == 0 ? .145 : .023);
                    right[i] += echo * (k % 2 == 0 ? .023 : .145);
                }
            }
            int tap = At(.75);
            for (int i = 0; i < Samples; i++)
            {
                if (i >= tap) left[i] += room[i - tap] * .31;
                if (i >= 2 * tap) right[i] += room[i - 2 * tap] * .23;
                double pulse = pulseAt(i / (double)Beat);
                // Widen the panned instruments without affecting a mono mix.
                double side = (left[i] - right[i]) * .23;
                left[i] = (left[i] + side) * pulse;
                right[i] = (right[i] - side) * pulse;
            }
        }

        void Master(string path, Func<double, double> gainAt)
        {
            double power = 0;
            for (int i = 0; i < Samples; i++) power += left[i] * left[i] + right[i] * right[i];
            double level = .208 / Math.Sqrt(power / (2 * Samples));
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write(Encoding.ASCII.GetBytes("RIFF"));
                file.Write(36 + 4 * Samples);
                file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16);
                file.Write((short)1);
                file.Write((short)2);
                file.Write(Rate);
                file.Write(Rate * 4);
                file.Write((short)4);
                file.Write((short)16);
                file.Write(Encoding.ASCII.GetBytes("data"));
                file.Write(4 * Samples);
                for (int i = 0; i < Samples; i++)
                {
                    double b = i / (double)Beat;
                    double drive = level * gainAt(b);
                    double volume = Smooth((Samples - 1 - i) / (.36 * Rate)) * 29000;
                    file.Write((short)Math.Round(volume * Math.Tanh(drive * left[i])));
                    file.Write((short)Math.Round(volume * Math.Tanh(drive * right[i])));
                }
            }
        }

        public static void Write(string path)
        {
            var cue = new TrailerScore(16);
            cue.Melody();
            cue.Band();
            cue.Mix(FrontRowPulse);
            cue.Rhythm();
            cue.Master(path, b => 1 - .31 * Smooth((b - 7.85) / .15) * Smooth((24 - b) / 8)
                + .15 * Smooth((b - 47.81) / .19));
        }
    }
}
