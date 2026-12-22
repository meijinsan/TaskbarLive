using System;
using System.Drawing;

namespace Visualizer
{
    // The feed exists only inside this renderer. Keep each reaction as it was
    // when the line arrived, even if the voice or beat detector changes.
    internal sealed class StudioChat
    {
        private static readonly string[] Voices = { "THAT NOTE!", "SO CLEAR!", "HER VOICE!", "SING IT!", "CHILLS!" };
        private static readonly string[] Fast = { "LET'S GO!", "ON REPEAT!", "THAT BEAT!", "TURN IT UP!", "SO FAST!" };
        private static readonly string[] Soft = { "SO SOFT", "DREAMY...", "LATE NIGHT", "SO CALM", "BEAUTIFUL" };
        private static readonly string[] Crowd = { "LOVE THIS", "SO GOOD!", "MY FAVE", "WOW!", "AGAIN!" };
        private static readonly string[] Cheers = { "ENCORE!", "BRAVO!", "MORE!", "CLAP CLAP", "THANK YOU!" };
        internal const string Chant = "★", Hearts = "♥♥♥";
        private readonly string[] messages = new string[5];
        private Performance session;
        private double lastBeat, lastTime, encore;
        private int last = -1;

        internal int First { get; private set; }
        internal int Shift { get; private set; }
        internal string Line(int row) { return messages[(First + row) % messages.Length]; }

        private static string Reaction(int n, Performance show)
        {
            if (show.State == Act.Bow || show.State == Act.Break) return Cheers[n % Cheers.Length];
            if (n % 4 == 1) return Chant;
            if (n % 4 == 3) return n % 8 == 3 ? Hearts : Crowd[(n / 8) % Crowd.Length];
            if (show.State == Act.Entrance) return n == 0 ? "HI CHAT!" : n == 2 ? "WE'RE LIVE!" : "LET'S GO!";
            var sound = show.Sound;
            string[] group;
            if (sound.Vocals >= .55 && (n % 4 == 0 || sound.Energy < .55)) group = Voices;
            else if (sound.Energy >= .6 || sound.Bpm >= 145) group = Fast;
            else if (sound.Bass > .6) return "THAT BASS!";
            else group = sound.Energy < .28 ? Soft : Crowd;
            return group[(n / 2) % group.Length];
        }

        internal void Update(Performance show)
        {
            if (show.State == Act.Empty)
            {
                session = null;
                return;
            }
            if (session != show || show.StageBeat < lastBeat)
            {
                session = show;
                last = -1;
                encore = 0;
                lastTime = show.Now;
            }
            // Two beats per line, with a short final burst during the bow.
            if (show.State == Act.Bow) encore += Math.Max(0, Math.Min(show.Age, show.Now - lastTime)) * 1.8;
            lastTime = show.Now;
            lastBeat = show.StageBeat;
            double scroll = lastBeat * .5 + encore;
            First = (int)scroll;
            Shift = (int)Math.Round(14 * Performance.Ease((scroll - First - .65) / .35));
            int end = First + (Shift == 0 ? 3 : 4);
            for (int i = Math.Max(First, last + 1); i <= end; i++)
                messages[i % messages.Length] = Reaction(i, show);
            last = end;
        }
    }

    internal sealed partial class Stage
    {
        private readonly StudioChat chat = new StudioChat();
        private static readonly string[] ChatFans = { "NICO", "RAY", "LUNA", "SKY", "MOMO", "FINN", "MEI" };
        private static readonly int[] ChatInks = { 0x7de5ff, 0xff9bac, 0x97f2af, 0xffcd7b, 0xbdacff, 0xff8bda, 0x67f7ec };
        private string cheerFor, chant;
        private bool[,] nameLabel;
        // Each digit is one row of a three-pixel glyph. Wide letters have
        // separate five-bit rows to keep names legible at native resolution.
        private const string ChatChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ!.'";
        private static readonly string[] ChatFont = {
            "25755","65656","34443","65556","74647","74644","34553","55755","72227",
            "11152","55655","44447",null,null,"25552","65644","25573","65655",
            "34216","72222","55557","55552",null,"55255","55222","71247","22202","00002","22000"
        };
        private static readonly int[] ChatM = { 17, 27, 21, 17, 17 }, ChatN = { 17, 25, 21, 19, 17 },
            ChatW = { 17, 17, 21, 21, 10 };
        private static int[] WideGlyph(char ch)
        {
            return ch == 'M' ? ChatM : ch == 'N' ? ChatN : ch == 'W' ? ChatW : null;
        }

        private void ChatName(string name)
        {
            if (cheerFor == name) return;
            cheerFor = name;
            chant = "GO " + name.ToUpperInvariant() + "!";
            int width = 0;
            foreach (char ch in chant)
            {
                width += WideGlyph(ch) == null ? 4 : 6;
                if (width > 58 || (ch != ' ' && ChatChars.IndexOf(ch) < 0))
                {
                    nameLabel = Lettering(name + "!", 57, 10);
                    return;
                }
            }
            nameLabel = null;
        }

        private void ChatText(int x, int y, string text, int ink, int right, int top = 25, int bottom = 81)
        {
            foreach (char ch in text)
            {
                int index = ChatChars.IndexOf(ch);
                int[] wide = WideGlyph(ch);
                int w = wide == null ? 3 : 5;
                if (x + w > right) break;
                if (index >= 0)
                for (int j = 0; j < 5; j++)
                {
                    if (y + j < top || y + j >= bottom) continue;
                    int bits = wide == null ? ChatFont[index][j] - '0' : wide[j];
                    for (int k = 0; k < w; k++)
                        if ((bits & (1 << (w - k - 1))) != 0) Dot(x + k, y + j, ink);
                }
                x += w + 1;
            }
        }

        internal static Rectangle StudioDisplay(int position)
        {
            return new Rectangle(RequestState.RoomCenter(position) + (position == 0 ? 38 : -118), 7, 81, 82);
        }

        private void StudioScreen(Performance show, Idol star)
        {
            chat.Update(show);
            bool on = show.State != Act.Empty;
            var screen = StudioDisplay(alignment);
            int x = screen.Left;
            // Monitor foot, brushed bezel and recessed glass.
            Box(x + 31, 88, 19, 7, Ink);
            Box(x + 34, 88, 13, 5, 0x495571);
            Box(x + 17, 93, 47, 2, Ink);
            Box(x, 9, 81, 78, Ink);
            Box(x + 2, 7, 77, 82, Ink);
            Box(x + 1, 9, 79, 78, 0x475371);
            Box(x + 2, 8, 77, 1, Edge);
            Box(x + 2, 10, 77, 76, 0x292d46);
            Box(x + 3, 11, 75, 72, 0x090e20);
            Box(x + 68, 84, 5, 1, on ? Aqua : Gold);
            Box(x + 4, 12, 73, 12, 0x23293c);
            Box(x + 4, 24, 73, 1, 0x454b65);
            int badge = on ? 0xff224c : 0x606783;
            Box(x + 6, 14, 12, 7, badge);
            Box(x + 7, 13, 10, 9, badge);
            for (int i = 0; i < 4; i++) Box(x + 10 + i, 15 + i / 2, 1, 5 - i / 2 * 2, White);
            Dot(x + 14, 17, White);
            int pen = x + 21;
            foreach (char ch in on ? "LIVE CHAT" : "OFF AIR")
            {
                if (ch == ' ') { pen += 3; continue; }
                int[] glyph = PixelAlphabet.Letters[ch - 'A'];
                for (int j = 0; j < 7; j++)
                for (int i = 0; i < 5; i++)
                    if ((glyph[j] & (16 >> i)) != 0) Dot(pen + i, 14 + j, on ? White : Edge);
                pen += 6;
            }
            if (!on)
            {
                ChatText(x + 21, 51, "STANDING BY", Edge, x + 77);
                return;
            }
            ChatName(star.Name ?? "");
            for (int row = 0; row < 5; row++)
            {
                int y = 26 + row * 14 - chat.Shift;
                if (y >= 81 || y + 12 < 25) continue;
                int n = chat.First + row;
                int fan = (n + n / ChatFans.Length * 2) % ChatFans.Length;
                int color = ChatInks[fan];
                // A tiny avatar and two lines scroll together, clipped to the glass.
                for (int j = 0; j < 9; j++)
                {
                    int v = y + j + 1;
                    if (v < 25 || v >= 81) continue;
                    int r = j == 0 || j == 8 ? 2 : j < 2 || j > 6 ? 3 : 4;
                    Box(x + 11 - r, v, r * 2 + 1, 1, color);
                    if (j == 3 || (j == 4 && fan % 2 == 1))
                    {
                        Dot(x + 9, v, Ink);
                        Dot(x + 13, v, Ink);
                    }
                    if (j == 5)
                    {
                        Dot(x + 9, v, Ink);
                        Dot(x + 13, v, Ink);
                        if (fan % 3 == 2) Box(x + 10, v, 3, 1, Ink);
                    }
                    if (j == 6) Box(x + 10, v, 3, 1, Ink);
                }
                string line = chat.Line(row);
                if (line == StudioChat.Chant && nameLabel != null)
                {
                    for (int j = 0; j < Math.Min(12, nameLabel.GetLength(1)); j++)
                    for (int i = 0; i < nameLabel.GetLength(0); i++)
                        if (y + j >= 25 && y + j < 81 && nameLabel[i, j]) Dot(x + 19 + i, y + j, color);
                    continue;
                }
                ChatText(x + 19, y, ChatFans[fan], color, x + 76);
                if (line == StudioChat.Hearts)
                {
                    for (int k = 0; k < 3; k++)
                    for (int j = 0; j < 5; j++)
                    {
                        int v = y + 6 + j;
                        if (v < 25 || v >= 81) continue;
                        int u = x + 22 + k * 9;
                        int hue = k == 1 ? 0xff83b0 : Rose;
                        if (j == 0) { Box(u - 3, v, 3, 1, hue); Box(u + 1, v, 3, 1, hue); }
                        else Box(u - 4 + j, v, 9 - 2 * j, 1, hue);
                    }
                }
                else ChatText(x + 19, y + 6, line == StudioChat.Chant ? chant : line, White, x + 76);
            }
        }
    }
}
