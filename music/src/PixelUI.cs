using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;

namespace Visualizer
{
    // Hand-drawn type for the taskbar menus. The cap rows share the same
    // alphabet as the concert displays. Lowercase has two descender rows.
    internal static class PixelUI
    {
        private sealed class Glyph
        {
            internal int Width;
            internal readonly int[] Rows;

            internal Glyph(params int[] bits)
            {
                Rows = bits;
                int mask = 0;
                foreach (int row in bits) mask |= row;
                if (mask == 0) { Width = 2; return; }
                while ((mask & 1) == 0)
                {
                    for (int i = 0; i < bits.Length; i++) bits[i] >>= 1;
                    mask >>= 1;
                }
                while (mask != 0) { Width++; mask >>= 1; }
            }
        }

        private static readonly Dictionary<char, Glyph> Type = new Dictionary<char, Glyph>();
        private static void Set(char letter, params int[] rows) { Type[letter] = new Glyph(rows); }

        static PixelUI()
        {
            for (int i = 0; i < 26; i++)
                Set((char)('A' + i), (int[])PixelAlphabet.Letters[i].Clone());
            Set('a',0,0,14,1,15,17,15);
            Set('b',16,16,30,17,17,17,30);
            Set('c',0,0,7,8,8,8,7);
            Set('d',1,1,15,17,17,17,15);
            Set('e',0,0,14,17,31,16,15);
            Set('f',3,4,15,4,4,4,4);
            Set('g',0,0,15,17,17,17,15,1,14);
            Set('h',16,16,30,17,17,17,17);
            Set('i',1,0,1,1,1,1,1);
            Set('j',1,0,3,1,1,1,1,1,6);
            Set('k',8,8,9,10,12,10,9);
            Set('l',2,2,2,2,2,2,1);
            Set('m',0,0,26,21,21,21,21);
            Set('n',0,0,30,17,17,17,17);
            Set('o',0,0,14,17,17,17,14);
            Set('p',0,0,30,17,17,17,30,16,16);
            Set('q',0,0,15,17,17,17,15,1,1);
            Set('r',0,0,11,12,8,8,8);
            Set('s',0,0,7,8,6,1,14);
            Set('t',4,4,15,4,4,4,3);
            Set('u',0,0,17,17,17,17,15);
            Set('v',0,0,17,17,17,10,4);
            Set('w',0,0,17,17,21,21,10);
            Set('x',0,0,17,10,4,10,17);
            Set('y',0,0,17,17,17,17,15,1,14);
            Set('z',0,0,31,2,4,8,31);
            Set('0',14,17,17,21,17,17,14);
            Set('1',4,12,4,4,4,4,31);
            Set('2',14,17,1,6,8,16,31);
            Set('3',30,1,1,14,1,1,30);
            Set('4',2,6,10,18,31,2,2);
            Set('5',31,16,16,30,1,1,30);
            Set('6',14,16,16,30,17,17,14);
            Set('7',31,1,2,4,8,8,8);
            Set('8',14,17,17,14,17,17,14);
            Set('9',14,17,17,15,1,1,14);
            Set(' '); Set('.',0,0,0,0,0,0,1); Set(',',0,0,0,0,0,0,1,2);
            Set('·',0,0,0,3,3); Set('…',0,0,0,0,0,0,21); Set(':',0,0,1,0,0,1);
            Set(';',0,0,1,0,0,1,2); Set('!',1,1,1,1,1,0,1); Set('?',14,17,1,2,4,0,4);
            Set('\'',1,1); Set('"',5,5); Set('#',10,10,31,10,31,10,10);
            Set('%',25,25,2,4,8,19,19); Set('&',12,18,20,8,21,18,13);
            Set('(',1,2,4,4,4,2,1); Set(')',4,2,1,1,1,2,4);
            Set('[',7,4,4,4,4,4,7); Set(']',7,1,1,1,1,1,7);
            Set('+',0,4,4,31,4,4); Set('-',0,0,0,15); Set('_',0,0,0,0,0,0,31);
            Set('=',0,0,31,0,31); Set('/',1,1,2,4,8,16,16); Set('\\',16,16,8,4,2,1,1);
            Set('×',0,17,10,4,10,17); Set('‹',0,1,2,4,2,1); Set('›',0,4,2,1,2,4);
            Set('→',0,4,2,31,2,4); Set('←',0,4,8,31,8,4);
            Set('↺',6,9,16,28,1,9,6); Set('♥',0,10,31,31,14,4);
            Set('★',4,4,31,14,14,17); Set('|',1,1,1,1,1,1,1); Set('*',0,10,4,31,4,10);
            Set('@',14,17,23,21,23,16,14); Set('~',0,0,0,9,22);
            Type['’'] = Type['‘'] = Type['\''];
            Type['–'] = Type['−'] = Type['—'] = Type['-'];
            Type['<'] = Type['‹']; Type['>'] = Type['›'];
        }

        private static float Size(Font font, float dpi)
        {
            return font.Unit == GraphicsUnit.Pixel ? font.Size : font.SizeInPoints * dpi / 72f;
        }

        private static int Advance(Glyph glyph, int size)
        {
            return Math.Max(glyph.Width, (glyph.Width * size + 4) / 8) + Math.Max(1, (size + 3) / 8);
        }

        private static int Length(string value, int size)
        {
            int total = 0;
            foreach (char c in value)
            {
                Glyph glyph;
                if (!Type.TryGetValue(c, out glyph)) return -1;
                total += Advance(glyph, size);
            }
            return total;
        }

        internal static int Measure(string value, Font font, float dpi = 96f)
        {
            if (String.IsNullOrEmpty(value)) return 0;
            int width = Length(value, Math.Max(8, (int)Math.Round(Size(font, dpi) * .86)));
            return width >= 0 ? width : (int)Math.Ceiling(value.Length * Size(font, dpi));
        }

        internal static void Text(Graphics g, string value, Font font, Color ink, Rectangle box,
            StringAlignment align = StringAlignment.Near)
        {
            if (String.IsNullOrEmpty(value) || box.Width <= 0 || box.Height < 7) return;
            float em = Size(font, g.DpiY);
            int height = Math.Max(7, Math.Min((box.Height * 7) / 9, (int)Math.Round(em * (font.Bold ? .98 : .84))));
            int size = Math.Max(8, (int)Math.Round(em * .86));
            int length = Length(value, size);
            if (length < 0)
            {
                // Keep native shaping, combining marks and Unicode fallback
                // for user-supplied names that aren't in the bitmap alphabet.
                var before = g.TextRenderingHint;
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                using (var brush = new SolidBrush(ink))
                using (var format = new StringFormat(StringFormatFlags.NoWrap) {
                    Alignment = align, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                    g.DrawString(value, font, brush, box, format);
                g.TextRenderingHint = before;
                return;
            }
            while (length > box.Width && size > Math.Max(8, (int)Math.Round(em * .58)))
                length = Length(value, --size);
            if (length > box.Width)
            {
                int n = 0;
                length = Advance(Type['…'], size);
                if (length > box.Width) return;
                while (n < value.Length && length + Advance(Type[value[n]], size) <= box.Width)
                    length += Advance(Type[value[n++]], size);
                value = value.Substring(0, n) + "…";
            }
            int x = box.Left + (align == StringAlignment.Center ? (box.Width - length) / 2 :
                align == StringAlignment.Far ? box.Width - length : 0);
            int y = box.Top + (box.Height - height) / 2 - height / 14;
            var spans = new List<Rectangle>(value.Length * 9);
            foreach (char c in value)
            {
                var glyph = Type[c];
                int advance = Advance(glyph, size);
                int width = advance - Math.Max(1, (size + 3) / 8);
                for (int v = 0; v < glyph.Rows.Length; v++)
                {
                    int bits = glyph.Rows[v];
                    if (bits == 0) continue;
                    int top = y + (v * height + 3) / 7, bottom = Math.Min(box.Bottom, y + ((v + 1) * height + 3) / 7);
                    int col = 0;
                    while (col < glyph.Width)
                    {
                        if ((bits & (1 << (glyph.Width - col - 1))) == 0) { col++; continue; }
                        int start = col++;
                        while (col < glyph.Width && (bits & (1 << (glyph.Width - col - 1))) != 0) col++;
                        int left = (start * width + glyph.Width / 2) / glyph.Width;
                        int right = (col * width + glyph.Width / 2) / glyph.Width;
                        if (bottom > top) spans.Add(new Rectangle(x + left, top, right - left, bottom - top));
                    }
                }
                x += advance;
            }
            if (spans.Count != 0)
                using (var brush = new SolidBrush(ink)) g.FillRectangles(brush, spans.ToArray());
        }

        internal static void Fill(Graphics g, Color color, int x, int y, int w, int h)
        {
            if (w <= 0 || h <= 0) return;
            using (var brush = new SolidBrush(color)) g.FillRectangle(brush, x, y, w, h);
        }

        // Two clipped corners like the speaker enclosures on stage.
        internal static void Panel(Graphics g, Rectangle r, Color fill, Color line, int cut = 4)
        {
            if (r.Width < 2 || r.Height < 2) return;
            int unit = Math.Min(r.Width, r.Height) >= 19 ? 2 : 1;
            cut = Math.Min(Math.Min(r.Width / 3, r.Height / 3), Math.Max(0, cut)) / unit * unit;
            using (var frame = new SolidBrush(line))
            using (var face = new SolidBrush(fill))
            {
                int top = r.Top;
                for (int step = 0; step < cut; step += unit)
                {
                    g.FillRectangle(frame, r.Left, top + step, r.Width - cut + step, unit);
                    g.FillRectangle(frame, r.Left + cut - step, r.Bottom - step - unit, r.Width - cut + step, unit);
                    if (step == 0) continue;
                    g.FillRectangle(face, r.Left + unit, top + step, r.Width - cut + step - 2 * unit, unit);
                    g.FillRectangle(face, r.Left + cut - step + unit, r.Bottom - step - unit, r.Width - cut + step - 2 * unit, unit);
                }
                g.FillRectangle(frame, r.Left, top + cut, r.Width, r.Height - 2 * cut);
                int inset = Math.Max(unit, cut);
                if (r.Width > 2 * unit && r.Height > 2 * inset)
                    g.FillRectangle(face, r.Left + unit, top + inset, r.Width - 2 * unit, r.Height - 2 * inset);
            }
        }
    }
}
