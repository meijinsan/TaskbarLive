using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Visualizer
{
    internal static class Art
    {
        private static readonly string[] Icon = {
            "......cccc......", "....cc!!!!cc....", "...c!!....!!c...", "..c!..pppp..!c..",
            ".c!..pp..pp..!c.", ".c!..p.gg.p..!c.", ".c..pp.gg.pp..c.", ".c..pggggggp..c.",
            "cccpp.gggg.ppccc", "c!cp..gggg..pc!c", "c!cp.gg..gg.pc!c", "c!cpp......ppc!c",
            "c!c.pp....pp.c!c", "ccc..pppppp..ccc", ".c.....pp.....c.", "................"
        };

        public static void Main()
        {
#if DEV_BUILD
            const string file = @"..\build\music\Live.Dev.ico";
            const int band = 0x72ff83, shadow = 0x19ad7e;
#else
            const string file = @"..\build\music\Live.ico";
            const int band = 0x34e7ff, shadow = 0x6286ff;
#endif
            using (var output = new BinaryWriter(File.Create(file)))
            {
                var sizes = new[] { 16, 32, 48, 64, 128, 256 };
                var frames = new byte[sizes.Length][];
                int offset = 6 + 16 * sizes.Length;
                output.Write((short)0);
                output.Write((short)1);
                output.Write((short)sizes.Length);
                for (int i = 0; i < sizes.Length; i++)
                {
                    int size = sizes[i];
                    using (var image = new Bitmap(size, size))
                    using (var data = new MemoryStream())
                    {
                        for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            char c = Icon[y * 16 / size][x * 16 / size];
                            if (c == '.' && (y < 4 * size / 16 || x < 4 * size / 16 || x >= 12 * size / 16)) continue;
                            int color = c == 'c' ? band : c == '!' ? shadow :
                                c == 'g' ? 0xffdc6d : c == 'p' ? 0xff4d8a : 0x211f43;
                            image.SetPixel(x, y, Color.FromArgb(color | unchecked((int)0xff000000)));
                        }
                        image.Save(data, ImageFormat.Png);
                        frames[i] = data.ToArray();
                    }
                    output.Write((byte)size);
                    output.Write((byte)size);
                    output.Write((short)0);
                    output.Write((short)1);
                    output.Write((short)32);
                    output.Write(frames[i].Length);
                    output.Write(offset);
                    offset += frames[i].Length;
                }
                foreach (byte[] bytes in frames) output.Write(bytes);
            }
        }
    }
}
