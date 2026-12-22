using System;

namespace Visualizer
{
    // The part and model indices are stable save keys. Model zero comes
    // with the part. Each starter branch leads to its own second model.
    internal static class InstrumentModels
    {
        public const int Count = 5, PartCount = (int)PerformanceMode.DualLightsticks;
        private static readonly string[,] Names = {
            { "Stage mic", "Heart Pop", "Angel Wing", "Vintage Radio", "Volt Star" },
            { "Studio guitar", "Candy Pop", "Shooting Comet", "Midnight Hollow", "Thunder V" },
            { "Studio bass", "Bubble Bass", "Manta Ray", "Split Horn", "Battle Axe" },
            { "Studio keytar", "Ribbon Keys", "Swan Song", "Circuit Board", "Light Blade" },
            { "Stage kit", "Cat Beat", "Royal Parade", "Octa Pads", "Twin Kick" },
            { "Stage piano", "Tea Room", "Grand Swan", "Rack Synth", "Twin Synth" },
            { "Concert violin", "Rosewood", "Butterfly", "Open Frame", "Dragon Bow" },
            { "Jingle ring", "Heart Ring", "Sunburst", "Crescent", "Double Moon" },
            { "Dreadnought", "Parlor", "Floral Cut", "Resonator", "Road Jumbo" },
            { "Open back", "Daisy", "Sun Wheel", "Hex Head", "Twin Rail" },
            { "Twin decks", "Bubble Deck", "Wing Party", "Club Rack", "Beat Tower" },
            { "Alto", "Mini Alto", "Flower Bell", "Baritone", "Big Brass" },
            { "Stage harp", "Lyre", "Angel Harp", "Arc Harp", "Dragon Crest" },
            { "Studio bell", "Ribbon bell", "Twin blossoms", "Iron block", "Wild horns" },
            { "Gourd pair", "Berry shake", "Pineapple", "Bit blocks", "Rockets" },
            { "Concert brass", "Flower bell", "Butterfly", "Power horn", "Twin blast" },
            { "Silver flute", "Bamboo", "Ivy bloom", "Night blade", "Double pipe" },
            { "Tenor slide", "Pennant", "Royal parade", "Bass slide", "Dragon" },
            { "Piano box", "Sweetheart", "Garden waltz", "Speaker stack", "Overdrive" },
            { "Glow baton", "Heart beam", "Nova star", "Pulse blade", "Twin prism" },
            { "Glow pair", "Heart duet", "Twin stars", "Cross blades", "Prism fans" }
        };

        public static string Name(PerformanceMode part, int model) { return Names[(int)part - 1, model]; }
        public static int Requires(int index) { return index == 2 || index == 4 ? index - 1 : 0; }
        public static int Price(int index)
        {
            return index < 1 || index >= Count ? 0 : Requires(index) == 0 ? 500 : 3500;
        }
    }
}
