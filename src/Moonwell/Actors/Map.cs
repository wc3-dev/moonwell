using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The map a project declares: its settings, and the components the game and its players start with; a project has one class deriving from it.</summary>
    public abstract class Map
    {
        /// <summary>The name of the map; empty keeps the value World Editor set.</summary>
        public string Name { get; protected set; } = "";

        /// <summary>The author of the map; empty keeps the value World Editor set.</summary>
        public string Author { get; protected set; } = "";

        /// <summary>The description of the map; empty keeps the value World Editor set.</summary>
        public string Description { get; protected set; } = "";

        /// <summary>The players the map recommends, as free text such as "Any" or "2-4"; empty keeps the value World Editor set.</summary>
        public string RecommendedPlayers { get; protected set; } = "";

        /// <summary>The game data set the map plays with; a map that sets none keeps the one World Editor saved in the map, and this reads Default.</summary>
        public DataSet DataSet
        {
            get { return DataSetSetting ?? DataSet.Default; }
            protected set { DataSetSetting = value; }
        }

        /// <summary>The game data set the map's class set, null for none (the build keeps World Editor's).</summary>
        internal DataSet? DataSetSetting { get; private set; }

        /// <summary>
        /// Whether war3map.w3i carries World Editor's melee flag (since 0.63.0): a map that sets none keeps the one World Editor saved, and this
        /// reads false. The flag is no lobby switch only: the game reads the data set Default as Melee when it is set, with the Melee
        /// tables' values (a footman takes 80.36 of 100 pierce damage where Default's own tables give 89.29), and the build notes it
        /// when it sets or clears the flag. A map of <c>Slots.Open</c> that plays melee rules sets it.
        /// </summary>
        public bool Melee
        {
            get { return MeleeSetting ?? false; }
            protected set { MeleeSetting = value; }
        }

        /// <summary>The melee flag the map's class set, null for none (the build keeps World Editor's).</summary>
        internal bool? MeleeSetting { get; private set; }

        /// <summary>The folder of CustomMapData the map's player files go in, letters, digits, hyphens and underscores; empty takes the map's name in letters and digits only, so set it to keep players' files when the name changes.</summary>
        public string SaveFolder { get; protected set; } = "";

        /// <summary>
        /// The map's own private text that every save and encrypted file is sealed under, so one loads only in this map:
        /// required when the map has a save class or an encrypted file, and never changed, as a changed key fails every one
        /// made before (decisions 183 and 398).
        /// </summary>
        public string SaveKey { get; protected set; } = "";

        /// <summary>The picture and texts the map shows while it loads; null keeps the loading screen World Editor set (decision 412).</summary>
        public LoadingScreen? LoadingScreen { get; protected set; }

        /// <summary>The minimap's picture of the playable area, a PNG or a JPG in <c>assets\</c> such as <c>@"minimap\Siege.png"</c>, which the build scales to the area's part of the minimap and writes over the one World Editor saved; empty keeps World Editor's.</summary>
        public string MinimapPicture { get; protected set; } = "";

        /// <summary>
        /// The id of a unit type of the map's own that casts for <c>CastOn</c> and <c>CastAt</c>, such as <c>"h000"</c>, instead of the dummy the build declares (<c>hMWd</c>); empty has the build declare it. The unit type needs the Locust ability, no model or attack, no collision, no movement, and no sight, as the declared dummy has.
        /// </summary>
        public string CasterDummy { get; protected set; } = "";

        /// <summary>
        /// True to have the build also write each terrain texture of the assets, a <c>.blp</c> under <c>TerrainArt\</c>, as a DXT5 <c>.dds</c> with
        /// every mipmap at the same path, the form the game's own terrain sheets have in the install, so Reforged graphics read
        /// it; the BLP stays for Classic. A <c>.dds</c> the assets hold at that path is used as it is. False, the default, packs
        /// the files as they are.
        /// </summary>
        public bool TerrainDds { get; protected set; }

        /// <summary>
        /// Which graphics the game's own units, heroes, abilities, buffs, items and destructables draw with, as the map's models.
        /// <c>StockAssets.None</c>, the default, leaves them to the graphics mode the player picked. <c>StockAssets.Classic</c> has the
        /// build write, for each of them and for each object of the map based on one, the Classic path of every model field the map
        /// does not set (<c>war3.w3mod:</c> before the path), so the Reforged and Definitive Edition modes draw the Classic models.
        /// Covered: the fields of the kinds unit, ability, buff, item and destructable whose type in the game's metadata is a model or
        /// a list of models (a unit's model, portrait, missile, special and target art; an ability's or buff's caster, target,
        /// missile, special, effect and area art; an item's or destructable's model), also on an object based on a standard one
        /// that does not set the field. Not covered: icons, doodads (every other kind), the effect-id lists of abilities
        /// (<c>EfctID</c>), and any value that already has a storage in front of it or that a class sets: a path a class gives
        /// keeps exactly the path it was given (write <c>war3.w3mod:</c> by hand to point it at the Classic file). A path the
        /// Classic storage does not hold is left out.
        /// Needs the map to use <c>Moonwell.Objects</c>.
        /// </summary>
        public StockAssets StockAssets { get; protected set; }

        /// <summary>The playable area, which the camera stays in and the game takes as the playable map area; null keeps the one World Editor set. The build writes it into war3map.w3i and the script's main sets the camera bounds from it.</summary>
        public CameraBounds? CameraBounds { get; protected set; }

        /// <summary>The tileset whose day and night models light the map, as World Editor's lighting; a map that sets none keeps the one World Editor set, which is the tileset's own unless it was changed, and this reads LordaeronSummer.</summary>
        public LightEnvironment LightEnvironment
        {
            get { return LightEnvironmentSetting ?? LightEnvironment.LordaeronSummer; }
            protected set { LightEnvironmentSetting = value; }
        }

        /// <summary>The lighting the map's class set, null for none (the build keeps World Editor's).</summary>
        internal LightEnvironment? LightEnvironmentSetting { get; private set; }

        /// <summary>The sound environment, as World Editor's; a map that sets none keeps the one World Editor set, and this reads Default.</summary>
        public SoundEnvironment SoundEnvironment
        {
            get { return SoundEnvironmentSetting ?? SoundEnvironment.Default; }
            protected set { SoundEnvironmentSetting = value; }
        }

        /// <summary>The sound environment the map's class set, null for none (the build keeps World Editor's).</summary>
        internal SoundEnvironment? SoundEnvironmentSetting { get; private set; }

        /// <summary>The graphics modes the map says it supports, which the build writes into <c>war3map.w3i</c>, where World Editor keeps them (<c>GraphicsModes.Classic | GraphicsModes.Reforged</c>); null keeps the modes the source map has.</summary>
        public GraphicsModes? SupportedGraphics { get; protected set; }

        /// <summary>World Editor's "Masked areas are partially visible", which the build writes into <c>war3map.w3i</c>: true draws a masked area (the black of ground no unit has seen) partly see-through, false black; null keeps the one World Editor set.</summary>
        public bool? MaskedPartlyVisible { get; protected set; }

        /// <summary>The HUD race the map names, which the build writes into <c>war3map.w3i</c>, as World Editor's HUD race of the map's properties: seen to draw the emblem over a loading screen's picture. It was not seen to change the game's HUD (seen 12-13, game 3.0.1.24371): the HUD a player sees is that of the player's race, <c>HudRace.Orc</c> on a new map still drew the Night Elf HUD, and a slot whose race is selectable gets a race at the start, so the HUD differed from start to start (Undead, Night Elf, Orc in three starts of one map); set the slot's race to fix it. Selectable is the default; with a loading screen it draws no emblem (seen).</summary>
        public HudRace HudRace { get; protected set; } = HudRace.Selectable;

        /// <summary>
        /// True to start with the game's HUD hidden and a black cover over the whole screen, put up in the script's <c>main</c> before
        /// the map's game work starts, so the game's first picture is black; it stays until the map calls <c>Game.Reveal</c>. A
        /// constructor cannot call the game, and <c>OnAdded</c> and <c>OnGameStart</c> run after the world has drawn. False, the default, starts as World Editor's maps do.
        /// </summary>
        public bool StartHidden { get; protected set; }
        /// <summary>
        /// The factor the build scales the game's cooldown sweep by, the model <c>UI\Feedback\Cooldown\UI-Cooldown-Indicator.mdx</c> a command or item
        /// button draws as its cooldown runs: the game draws it at the button's stock size whatever a Fill or a Scale gives the button, so a button put
        /// in a smaller slot (0.028 for a stock 0.039) wants 0.72. 1, the default, leaves the sweep alone; the build refuses a value
        /// outside 0.1 to 4.
        /// </summary>
        public float CooldownScale { get; protected set; } = 1.0f;

        /// <summary>
        /// True to have the build keep the map's starting pathing, the cells of <c>war3map.wpm</c> (4 by 4 to a tile, 32 across),
        /// in the map's script, so <c>Terrain.StartingPathing</c> can say what the ground allowed before the game and before any
        /// building or tree: it costs about 2 characters in every 3 cells, 175,000 for a 128 by 128 tile map and 2.5 million for
        /// the largest. False, the default, keeps none, and <c>StartingPathing</c> fails.
        /// </summary>
        public bool KeepPathing { get; protected set; }

        /// <summary>
        /// True to have a <c>Dictionary</c> list its entries in the order they were added, as .NET does (J245). The game's Lua walks the
        /// table a <c>Dictionary</c> with string, number or object keys is by its hash, so a <c>foreach</c> over it, its <c>Keys</c>
        /// and <c>Values</c>, <c>ToList</c> and <c>First</c> give an order that changes with the keys and with what is added, where
        /// .NET gives the order of adding (a removed entry's place is the next added one's, as in .NET). The build then links
        /// <c>moonwell.ordered.lua</c> after the core system, which replaces the <c>Dictionary</c> of such keys. It costs a little in
        /// every <c>Dictionary</c> (the guide, "Dictionary order", has the times). False, the default, keeps the plain table, whose
        /// order a map must not depend on (a dictionary with a comparer, or with keys that have their own <c>GetHashCode</c>, is
        /// ordered either way).
        /// </summary>
        public bool OrderedDictionaries { get; protected set; }

        /// <summary>
        /// The children a scope may hold before a development build reports a scope leak (<c>holds 500 things it has not ended</c>), and
        /// again at each doubling: 500, the default, suits most maps. A map that makes thousands of things on purpose in one component, such as
        /// permanent scenery at its start, raises it (<c>ScopeLeakBudget = 5000;</c>); a release build reports nothing, whatever it says. A value
        /// under 1 is reported and leaves the 500.
        /// </summary>
        public int ScopeLeakBudget { get; protected set; } = 500;

        /// <summary>The ambient sounds of the day and the night, which the script's main sets; null keeps the tileset's.</summary>
        public AmbientSounds? AmbientSounds { get; protected set; }

        /// <summary>The command card's own buttons (<c>Commands.Rally = new CommandButton { Tip = "Sync", Column = 3, Row = 2 }</c>): their texts, places and art, which the build writes into the map's files; a button left null keeps the game's.</summary>
        public CommandButtons Commands { get; } = new CommandButtons();

        /// <summary>The game data version the map plays with; a map that sets none keeps the one World Editor saved in the map, and this reads ForsakenKingdom.</summary>
        public DataVersion DataVersion
        {
            get { return DataVersionSetting ?? DataVersion.ForsakenKingdom; }
            protected set { DataVersionSetting = value; }
        }

        /// <summary>The game data version the map's class set, null for none (the build keeps World Editor's).</summary>
        internal DataVersion? DataVersionSetting { get; private set; }

        /// <summary>The components the game starts with, added in list order when the game starts; the constructor lists them, or assigns a new list.</summary>
        protected List<GameComponent> Components { get; set; } = new List<GameComponent>();

        /// <summary>What makes the components each player in the game starts with, people and computers: when the game starts each maker runs once for each player, in list order, before the units already in the map come in. The constructor lists them, or assigns a new list.</summary>
        protected List<Func<PlayerComponent>> PlayerComponents { get; set; } = new List<Func<PlayerComponent>>();

        /// <summary>
        /// The player slots the map sets up, each on a team, in place of World Editor's players and forces: the build writes them
        /// into war3map.w3i, with fixed player settings, and numbers the teams in the order the slots first name them. Empty
        /// keeps World Editor's (decision 198).
        /// </summary>
        protected List<Slot> Slots { get; set; } = new List<Slot>();

        /// <summary>
        /// The ground tiles the map's code paints, as <c>Tile</c> constants: the build adds the ones war3map.w3e does not list
        /// to the end of the map's tile list, so the game draws them, and fails past the game's limit. Tiles World Editor
        /// listed stay where they are, and so does every painted corner. A tile whose summary says it needs Reforged graphics
        /// fails the build in a map that supports classic graphics (<c>SupportedGraphics</c>).
        /// </summary>
        protected List<int> Tiles { get; set; } = new List<int>();

        /// <summary>
        /// The changes to the ground's cliffs the build makes to <c>war3map.w3e</c>, in list order, and to the cliffs' pathing in
        /// <c>war3map.wpm</c> (<c>Cliff.AtLevel</c>, <c>Cliff.OnRamp</c>); a change made in World Editor stays where no change
        /// reaches it.
        /// </summary>
        protected List<Cliff> Cliffs { get; set; } = new List<Cliff>();

        /// <summary>The slots the map sets up, in the order they were listed.</summary>
        internal List<Slot> StartSlots => Slots;

        /// <summary>The starting components, in the order they were listed.</summary>
        internal List<GameComponent> StartComponents => Components;

        /// <summary>The makers of the starting player components, in the order they were listed.</summary>
        internal List<Func<PlayerComponent>> StartPlayerComponents => PlayerComponents;
    }
}
