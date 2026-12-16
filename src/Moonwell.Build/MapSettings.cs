namespace Moonwell.Build
{
    /// <summary>What the map's <c>Moonwell.Map</c> class declares, read on .NET.</summary>
    /// <param name="TypeName">The full name of the map class, usable after <c>global::</c> in generated C#.</param>
    /// <param name="Name">The map's name; empty keeps World Editor's value.</param>
    /// <param name="Author">The map's author; empty keeps World Editor's value.</param>
    /// <param name="Description">The map's description; empty keeps World Editor's value.</param>
    /// <param name="RecommendedPlayers">The recommended players; empty keeps World Editor's value.</param>
    /// <param name="DataSet">The map's <c>Moonwell.DataSet</c> as its number: 0 Default, 1 Custom, 2 Melee.</param>
    /// <param name="DataVersion">The map's <c>Moonwell.DataVersion</c> as its number: 0 ReignOfChaos, 1 FrozenThrone, 2 ForsakenKingdom.</param>
    /// <param name="SaveFolder">The folder of CustomMapData for the map's player files; empty takes the map's name.</param>
    /// <param name="SaveKey">The private text every save's check covers; required when the map has a save class.</param>
    /// <param name="Slots">The slots the map class sets up, in its order; none keeps World Editor's players and forces.</param>
    /// <param name="Teams">The teams the slots name, numbered in the order the slots first name them.</param>
    /// <param name="Tiles">The ground tiles the map class declares, as their ids, in its order; none keeps World Editor's tile list.</param>
    /// <param name="LoadingScreen">The loading screen the map class sets; null keeps World Editor's.</param>
    /// <param name="CameraBounds">The playable area the map class sets; null keeps World Editor's.</param>
    /// <param name="LightEnvironment">The map's <c>Moonwell.LightEnvironment</c> as its tileset letter; null keeps World Editor's.</param>
    /// <param name="SoundEnvironment">The sound environment's name in the map info; empty keeps World Editor's.</param>
    /// <param name="AmbientDaySound">The ambient sound of the day; empty keeps the tileset's.</param>
    /// <param name="AmbientNightSound">The ambient sound of the night; empty keeps the tileset's.</param>
    /// <param name="SupportedGraphics">The map's <c>Moonwell.GraphicsModes</c> as its number (1 Classic, 2 Reforged, 4 DefinitiveEdition, added); null keeps World Editor's.</param>
    /// <param name="Commands">The command card texts the map class sets, in the order of their names; none keeps the game's.</param>
    /// <param name="MinimapPicture">The minimap picture's path in assets\; empty keeps World Editor's.</param>
    /// <param name="CasterDummy">The id of the map's own unit type that casts for <c>CastOn</c> and <c>CastAt</c>; empty has the build declare the dummy.</param>
    /// <param name="MaskedPartlyVisible">The map class's <c>MaskedPartlyVisible</c>: World Editor's "Masked areas are partially visible"; null keeps World Editor's.</param>
    /// <param name="HudRace">The map's <c>Moonwell.HudRace</c> as its number, the info file's HUD race (0 none, 1 Human, 2 Orc, 4 NightElf, 8 Undead, 64 Selectable, 128 Forsaken); null keeps World Editor's.</param>
    /// <param name="CooldownScale">The map class's <c>CooldownScale</c>: the factor the build scales the game's cooldown sweep model by; 1 writes none.</param>
    /// <param name="TerrainDds">Whether the build also writes each terrain BLP of the assets as a DXT5 DDS (the map class's <c>TerrainDds</c>); off by default.</param>
    /// <param name="Cliffs">The cliff changes the map class lists, in its order; none changes no cliff.</param>
    /// <param name="KeepPathing">Whether the build keeps the starting pathing of war3map.wpm in the script (the map class's <c>KeepPathing</c>); off by default.</param>
    /// <param name="OrderedDictionaries">Whether the build links the insertion-ordered <c>Dictionary</c> (the map class's <c>OrderedDictionaries</c>); off by default.</param>
    /// <param name="StockAssets">The map's <c>Moonwell.StockAssets</c> as its number: 0 None, 1 Classic (the build writes the Classic path of each stock object's model fields).</param>
    /// <param name="Melee">Whether the map has the melee flag in the end: the map class's <c>Melee</c>, else World Editor's; with it the game reads the Default data set as Melee.</param>
    /// <param name="MeleeSet">Whether the map class set <c>Melee</c>, to either value.</param>
    public sealed record MapSettings(string TypeName, string Name, string Author, string Description, string RecommendedPlayers, int DataSet = 0, int DataVersion = 2, string SaveFolder = "", string SaveKey = "", IReadOnlyList<SlotSetting>? Slots = null, IReadOnlyList<TeamSetting>? Teams = null, IReadOnlyList<int>? Tiles = null, LoadingScreenSetting? LoadingScreen = null, CameraBoundsSetting? CameraBounds = null, int? LightEnvironment = null, string SoundEnvironment = "", string AmbientDaySound = "", string AmbientNightSound = "", IReadOnlyList<CommandButtonSetting>? Commands = null, string MinimapPicture = "", string CasterDummy = "", int? SupportedGraphics = null, bool TerrainDds = false, bool? MaskedPartlyVisible = null, int? HudRace = null, float CooldownScale = 1.0f, IReadOnlyList<CliffSetting>? Cliffs = null, bool KeepPathing = false, int StockAssets = 0, bool OrderedDictionaries = false, bool Melee = false, bool MeleeSet = false);

    /// <summary>What the map class sets for one button of the command card, read on .NET.</summary>
    /// <param name="Name">The button's name in the map class's <c>Commands</c> (<c>Rally</c>).</param>
    /// <param name="Tip">The button's name in its tooltip; null keeps the game's.</param>
    /// <param name="Ubertip">The description in its tooltip; null keeps the game's.</param>
    /// <param name="Hotkey">The hotkey; null keeps the game's.</param>
    /// <param name="Column">The place's column, 0 to 3 from the left; null keeps the game's place.</param>
    /// <param name="Row">The place's row, 0 to 2 from the top; null keeps the game's place.</param>
    /// <param name="Art">The picture's path; null keeps the game's.</param>
    public sealed record CommandButtonSetting(string Name, string? Tip = null, string? Ubertip = null, string? Hotkey = null, int? Column = null, int? Row = null, string? Art = null)
    {
        /// <summary>Whether the button sets a text.</summary>
        public bool HasText => Tip != null || Ubertip != null || Hotkey != null;

        /// <summary>Whether the button sets a place, or half of one.</summary>
        public bool HasPlace => Column != null || Row != null;
    }

    /// <summary>One change of the map class's <c>Cliffs</c>, read on .NET.</summary>
    /// <param name="Left">The rectangle's left edge, in world coordinates.</param>
    /// <param name="Bottom">The bottom edge.</param>
    /// <param name="Right">The right edge.</param>
    /// <param name="Top">The top edge.</param>
    /// <param name="Level">The cliff level the corners get, 0 to 15; -1 leaves them.</param>
    /// <param name="Tile">The cliff <c>Tile</c> constant whose cliff type the corners get; 0 leaves theirs.</param>
    /// <param name="Ramp">Whether the corners are ramp corners; null leaves them.</param>
    public sealed record CliffSetting(float Left, float Bottom, float Right, float Top, int Level = -1, int Tile = 0, bool? Ramp = null);

    /// <summary>The playable area the map class sets, read on .NET.</summary>
    /// <param name="Left">The left edge, in world coordinates.</param>
    /// <param name="Bottom">The bottom edge.</param>
    /// <param name="Right">The right edge.</param>
    /// <param name="Top">The top edge.</param>
    public sealed record CameraBoundsSetting(float Left, float Bottom, float Right, float Top);

    /// <summary>The loading screen the map class sets, read on .NET (decision 412).</summary>
    /// <param name="Picture">The picture's path in assets\, as the map class wrote it.</param>
    /// <param name="Title">The small line above the subtitle; empty shows none.</param>
    /// <param name="Subtitle">The large line under the title; empty shows none.</param>
    /// <param name="Text">The text under the subtitle; empty shows none.</param>
    /// <param name="Texture">The map's <c>Moonwell.LoadingTexture</c> as its number: 0 Blp, 1 Pieces, 2 Dds.</param>
    public sealed record LoadingScreenSetting(string Picture, string Title = "", string Subtitle = "", string Text = "", int Texture = 0);

    /// <summary>A slot the map class sets up, read on .NET (decision 198).</summary>
    /// <param name="Number">The slot, from 0.</param>
    /// <param name="Team">The index of its team in the map's teams.</param>
    /// <param name="Controller">The slot's <c>Moonwell.Controller</c> as its number: 0 User, 1 Computer, 2 Rescuable, 3 Neutral.</param>
    /// <param name="Race">The slot's <c>Moonwell.Race</c> as its number, 0 Human to 3 NightElf; -1 for the player's pick.</param>
    /// <param name="Name">The slot's name; empty is "Player" and its number from 1.</param>
    /// <param name="Start">Where the map class starts the slot; null keeps its start location placed in World Editor.</param>
    /// <param name="Open">Whether the slot is one of <c>Slots.Open</c>'s: the lobby picks its race, team, colour and computer; its Team, Controller and Race are then not the map class's.</param>
    public sealed record SlotSetting(int Number, int Team, int Controller, int Race, string Name, System.Numerics.Vector2? Start = null, bool Open = false);

    /// <summary>A team of the map class's slots, read on .NET.</summary>
    /// <param name="Name">The team's name.</param>
    /// <param name="SharedVision">Whether its players see what each other sees.</param>
    /// <param name="SharedControl">Whether its players control each other's units.</param>
    /// <param name="AlliedVictory">Whether its players win together.</param>
    public sealed record TeamSetting(string Name, bool SharedVision, bool SharedControl, bool AlliedVictory = false);
}
