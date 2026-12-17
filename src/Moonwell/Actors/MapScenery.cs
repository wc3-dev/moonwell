namespace Moonwell
{
    /// <summary>
    /// The playable area of the map, set as the map class's <c>CameraBounds</c>: the build writes it into <c>war3map.w3i</c>, where
    /// World Editor keeps it, and the script's <c>main</c> sets the camera bounds from it. The camera stays inside it, less the
    /// game's margins, and the game's own playable map area is the same rectangle.
    /// </summary>
    public sealed class CameraBounds
    {
        /// <summary>The area's four edges, in world coordinates.</summary>
        /// <param name="left">The left edge, a whole number of tiles (128) from the ground's left edge.</param>
        /// <param name="bottom">The bottom edge, a whole number of tiles from the ground's bottom edge.</param>
        /// <param name="right">The right edge, a whole number of tiles from the ground's right edge.</param>
        /// <param name="top">The top edge, a whole number of tiles from the ground's top edge.</param>
        public CameraBounds(float left, float bottom, float right, float top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        /// <summary>The left edge.</summary>
        public float Left { get; }

        /// <summary>The bottom edge.</summary>
        public float Bottom { get; }

        /// <summary>The right edge.</summary>
        public float Right { get; }

        /// <summary>The top edge.</summary>
        public float Top { get; }
    }

    /// <summary>
    /// World Editor's lighting list, the map class's <c>LightEnvironment</c>: the tileset whose day and night models light the
    /// terrain and the units. The value is the tileset's letter in <c>war3map.w3i</c>.
    /// </summary>
    public enum LightEnvironment
    {
        /// <summary>Ashenvale.</summary>
        Ashenvale = 'A',

        /// <summary>Barrens.</summary>
        Barrens = 'B',

        /// <summary>Black Citadel.</summary>
        BlackCitadel = 'K',

        /// <summary>Cityscape.</summary>
        Cityscape = 'Y',

        /// <summary>Cityscape ruins (3.0).</summary>
        CityscapeRuins = 'P',

        /// <summary>Dalaran.</summary>
        Dalaran = 'X',

        /// <summary>Dalaran ruins.</summary>
        DalaranRuins = 'J',

        /// <summary>Dungeon.</summary>
        Dungeon = 'D',

        /// <summary>Felwood.</summary>
        Felwood = 'C',

        /// <summary>Icecrown Glacier.</summary>
        IcecrownGlacier = 'I',

        /// <summary>Lordaeron capital (3.0).</summary>
        LordaeronCapital = 'e',

        /// <summary>Lordaeron capital ruins (3.0).</summary>
        LordaeronCapitalRuins = 'R',

        /// <summary>Lordaeron Fall.</summary>
        LordaeronFall = 'F',

        /// <summary>Lordaeron Summer.</summary>
        LordaeronSummer = 'L',

        /// <summary>Lordaeron Winter.</summary>
        LordaeronWinter = 'W',

        /// <summary>Miscellaneous (3.0).</summary>
        Misc = 'M',

        /// <summary>Northrend.</summary>
        Northrend = 'N',

        /// <summary>Outland.</summary>
        Outland = 'O',

        /// <summary>Sunken Ruins.</summary>
        SunkenRuins = 'Z',

        /// <summary>Undercity (3.0).</summary>
        Undercity = 'u',

        /// <summary>Underground.</summary>
        Underground = 'G',

        /// <summary>Village.</summary>
        Village = 'V',

        /// <summary>Village Fall.</summary>
        VillageFall = 'Q',
    }

    /// <summary>The graphics modes a map supports, the map class's <c>SupportedGraphics</c>: World Editor's Supported Modes. Combine them with <c>|</c>.</summary>
    [System.Flags]
    public enum GraphicsModes
    {
        /// <summary>Classic graphics (World Editor's SD).</summary>
        Classic = 1,

        /// <summary>Reforged graphics (World Editor's HD).</summary>
        Reforged = 2,

        /// <summary>Definitive Edition graphics (World Editor's DE).</summary>
        DefinitiveEdition = 4,
    }

    /// <summary>Which graphics the game's own objects draw with, the map class's <c>StockAssets</c>.</summary>
    public enum StockAssets
    {
        /// <summary>The graphics mode the player picked.</summary>
        None = 0,

        /// <summary>The Classic models and icons, whatever the graphics mode: the build writes each stock object's model and icon fields with a <c>war3.w3mod:</c> prefix, and the Classic scale, animation speeds and tints beside the models.</summary>
        Classic = 1,
    }

    /// <summary>The HUD race of a map, its <c>HudRace</c>, as World Editor's HUD race of the map's properties: seen to draw the emblem over a loading screen's picture, not seen to change the game's HUD, which follows the player's race (seen 12-13): set the slot's race.</summary>
    public enum HudRace
    {
        /// <summary>No HUD race: the game's own default HUD.</summary>
        None = 0,

        /// <summary>The Human HUD.</summary>
        Human = 1,

        /// <summary>The Orc HUD.</summary>
        Orc = 2,

        /// <summary>The Night Elf HUD.</summary>
        NightElf = 4,

        /// <summary>The Undead HUD.</summary>
        Undead = 8,

        /// <summary>World Editor's Selectable; draws no emblem over a loading screen (seen).</summary>
        Selectable = 64,

        /// <summary>The Forsaken HUD, which draws its emblem over a loading screen.</summary>
        Forsaken = 128,
    }
    /// <summary>World Editor's sound environment list, the map class's <c>SoundEnvironment</c>: how the game shapes sounds, as echo.</summary>
    public enum SoundEnvironment
    {
        /// <summary>The game's default, as World Editor's "Default".</summary>
        Default = 0,

        /// <summary>A dungeon's.</summary>
        Dungeon = 1,

        /// <summary>A lake's.</summary>
        Lake = 2,

        /// <summary>The psychotic one.</summary>
        Psychotic = 3,
    }

    /// <summary>
    /// The ambient sounds of the day and of the night, the map class's <c>AmbientSounds</c>, each the label of one of the game's
    /// ambient sounds, such as <c>"LordaeronSummerDay"</c>. World Editor derives them from the tileset; a label left empty keeps that one.
    /// </summary>
    public sealed class AmbientSounds
    {
        /// <summary>The ambient sound of the day; empty keeps the tileset's.</summary>
        public string Day { get; set; } = "";

        /// <summary>The ambient sound of the night; empty keeps the tileset's.</summary>
        public string Night { get; set; } = "";
    }
}
