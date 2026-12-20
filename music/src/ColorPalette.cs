using System;

namespace Visualizer
{
    // The first eight choices retain their saved numbers. A tag above the
    // 24 color bits keeps pure black and very dark blues distinct from those
    // numbers. -1 is still reserved for an inherited color.
    internal sealed class ColorPalette
    {
        private const int TrueColor = 1 << 24;
        private readonly int[] presets;

        public ColorPalette(params int[] values) { presets = values; }
        public int Length { get { return presets.Length; } }

        public int this[int choice]
        {
            get { return (choice & TrueColor) != 0 && choice >= 0 ? choice & 0xffffff : presets[choice]; }
        }

        public int FromRgb(int rgb)
        {
            int value = rgb & 0xffffff;
            int preset = Array.IndexOf(presets, value);
            return preset >= 0 ? preset : TrueColor | value;
        }

        public int Read(string[] fields, int index, int fallback = 0)
        {
            int choice;
            if (index >= fields.Length || !Int32.TryParse(fields[index], out choice)) return fallback;
            if ((uint)choice < presets.Length || (choice >= TrueColor && choice < 2 * TrueColor)) return choice;
            return fallback;
        }
    }
}
