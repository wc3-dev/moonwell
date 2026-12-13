# Making a map with Moonwell

This guide describes Moonwell 0.42.0; the guide for 0.41.0 is at the
[`v0.41.0` tag](https://github.com/wc3-dev/moonwell/blob/v0.41.0/docs/guide.md).
A type, member, map setting or analyzer rule added in 0.35.0 or later is marked "(since 0.3x.0)" where it is
described. A map on an older Moonwell package than this guide should read the guide at its version's tag, or it may use
a member its package does not have (CS0103, CS1061).

- [Start a map](#start-a-map)
- [The project](#the-project)
- [The map's settings](#the-maps-settings)
- [Objects](#objects): [Turning](#turning), [Setup that classes share](#setup-that-classes-share),
  [The default object and the name](#the-default-object-and-the-name), [What a member means](#what-a-member-means),
  [Migrating from 0.42.0](#migrating-from-0420)
- [Components and reactions](#components-and-reactions)
- [Units, heroes and items](#units-heroes-and-items)
- [Placed things](#placed-things)
- [Stats and scores](#stats-and-scores): [A stat and its formula](#a-stat-and-its-formula), [Bases](#bases),
  [Modifiers and stacking](#modifiers-and-stacking), [Reading](#reading),
  [Knowing when a stat changes](#knowing-when-a-stat-changes), [Stats from other stats](#stats-from-other-stats),
  [The game's stats, and owning one](#the-games-stats-and-owning-one),
  [One-time steps](#one-time-steps), [Below 0](#below-0), [Saving](#saving), [Data](#data),
  [Ready-made stats](#ready-made-stats), [Scores](#scores)
- [Spells](#spells)
- [Casting real spells](#casting-real-spells)
- [Summons](#summons)
- [Special effects](#special-effects)
- [Floating text](#floating-text)
- [Sound and music](#sound-and-music)
- [Weather, lightning, vision and the minimap](#weather-lightning-vision-and-the-minimap)
- [Damage](#damage)
- [Maths](#maths)
- [Terrain](#terrain)
- [Pathing](#pathing)
- [Procedural terrain](#procedural-terrain)
- [AI: brains and blackboards](#ai-brains-and-blackboards)
- [AI: choosing by scores](#ai-choosing-by-scores)
- [AI: behaviour trees](#ai-behaviour-trees)
- [AI: combat](#ai-combat)
- [AI: tools](#ai-tools)
- [Fast simulation](#fast-simulation)
- [Interactions and finding](#interactions-and-finding)
- [Physics and missiles](#physics-and-missiles)
- [Spell templates](#spell-templates)
- [Areas](#areas)
- [Mouse, keyboard and camera](#mouse-keyboard-and-camera)
- [Frames](#frames)
- [Quests](#quests)
- [Cinematics](#cinematics)
- [The UI kit](#the-ui-kit): [HUD parts](#hud-parts)
- [Boards and dialogs](#boards-and-dialogs)
- [Colours and text](#colours-and-text)
- [Random numbers](#random-numbers)
- [Players](#players): [Research](#research), [Construction, training and deliveries](#construction-training-and-deliveries),
  [The 3.0 bag and equipment slots](#the-30-bag-and-equipment-slots), [Shops](#shops)
- [Multiplayer](#multiplayer)
- [Files and sharing](#files-and-sharing)
- [Game cache and W3MMD](#game-cache-and-w3mmd)
- [Saves](#saves)
- [JSON](#json)
- [Data files](#data-files)
- [Code that runs while the map builds](#code-that-runs-while-the-map-builds)
- [The game's tables with your map's](#the-games-tables-with-your-maps)
- [Lua libraries](#lua-libraries)
- [Old maps](#old-maps)
- [C# the game's Lua cannot run](#c-the-games-lua-cannot-run)
- [Assets](#assets)
- [The build](#the-build)
- [Debug mode](#debug-mode)
- [The analyzer's rules](#the-analyzers-rules)

## Start a map

Moonwell needs the .NET 10 SDK and Warcraft III 3.0, whose `common.j` and `Blizzard.j` the build reads from the
install. Name an install outside `C:\Program Files (x86)\Warcraft III` with the `MOONWELL_WAR3` environment variable.
The build keeps a copy of those two files in `%LOCALAPPDATA%\Moonwell\scripts`; the `MOONWELL_SCRIPTS` environment
variable names another folder for it, and `moonwell game scripts` fills it, which helps where the build may not write.
Install the `moonwell` command once:

```
dotnet tool install --global Moonwell.Cli
```

Then make a map and play it:

```
moonwell new MyMap
cd MyMap
moonwell run
```

`dotnet new moonwell -n MyMap` makes the same project, after `dotnet new install Moonwell.Templates`.

The folder keeps the name as you give it. The project file and the code's namespace come from it: the name is split at
`-`, `.` and spaces, each part starts with a capital, and `_` stays, so `moonwell new peasant-life-moonwell` makes the
folder `peasant-life-moonwell` with `PeasantLifeMoonwell.csproj` and the namespace `PeasantLifeMoonwell`. A name that
starts with a digit gets a `_` in front (`2maps` gives `_2maps`). `--namespace <Name>` picks the namespace instead
(`moonwell new peasant-life-moonwell --namespace PeasantLife`); it takes letters, digits and `_`, not starting with a
digit and not a reserved C# keyword such as `class`, and the build stops at a name that gives none. The `--namespace` option is since 0.38.0, and the hyphen in a name
too; before it `moonwell new` refused a name that was no namespace.

The template's ground is 64 by 64 tiles. `moonwell new MyMap --size 128 128` (since 0.39.0) makes it that size: the
width and height in tiles, each a multiple of 32 from 32 to 480. To change the size of a map
that exists, see [Another size for the ground](#another-size-for-the-ground).

A map builds with the Moonwell version its `Moonwell.*` package references name. If you update the global `moonwell` and
the map is still on an older version, `moonwell build`, `run`, `watch`, `clean` and `objects` pass the command on to that
version, when this machine has it, and say so. It finds that version in the map's local tool manifest
(`dotnet new tool-manifest`, then `dotnet tool install Moonwell.Cli --version 0.27.0 --local`), or in a folder of its
own, `%USERPROFILE%\.moonwell\0.27.0` (`dotnet tool install Moonwell.Cli --version 0.27.0 --tool-path %USERPROFILE%\.moonwell\0.27.0`).
When it has neither, the build stops and the message names those commands and, when the map's version is the older one
(since 0.41.0), the [page of what a map has to change](breaking.md) between the two. A map whose package references name
different versions, or one in a property, is built by the installed version as before.

To move a map to a newer version, change its `Moonwell.*` package references to that version, then read
[What a map has to change, by version](breaking.md): every entry after the map's old version, up to the new one, is
something to check in the map's code and tests. A map that skips versions has to read every entry in between.

`moonwell import <map> --terrain` without `--write` only reads the ground files, so when this machine has no matching
version it prints a warning and goes on (since 0.41.0); with `--write`, and for every command that builds, it stops.

The game opens the map and shows the Moonwell version. Player 1 has a Champion, a Paladin of the map's own, with
three footmen to fight. Learn Smite and cast it: the screen names the target. Each kill shows the Champion's count and heals it a tenth of its life.

## The project

| Path | What it is |
|---|---|
| `MyMap.csproj` | The C# project; the built map takes its name |
| `Map.cs` | The map's settings, and the components the game starts with |
| `Start.cs` | The game's start: makes the Champion and the footmen |
| `Heroes/` | One feature: the Champion, its spell and its kill counter |
| `.gitattributes` | Marks `map.w3x/**` as `-text`, so git stores the map's files (the CRLF ones too) as they are, whatever `core.autocrlf` is |
| `map.w3x/` | The World Editor map, saved as a folder |
| `assets/` | Files packed into the map at the same paths (models, icons, sounds; a PNG becomes a BLP; a `.looks.csv` or `.models.csv` lists copies the build makes), named with ASCII characters only; make it when you need it ([Assets](#assets)) |
| `buildtime/` | Code that runs while the map builds and reads the map's files; make it when you need it ([Code that runs while the map builds](#code-that-runs-while-the-map-builds)) |
| `build/` | What the build writes: the staged map and `MyMap.w3x`; do not commit it |

Code can sit in any folder and any namespace not named like a native (MW0044): the build finds objects and the map
class by what they inherit. The template keeps one folder per feature, each with its own namespace (`MyMap.Heroes`).
Don't name one after a group of `Moonwell.Objects` (`Human`, `Items`): with `MyMap.Items` in the project, `Items.X`
finds that namespace and fails with CS0234.

Most Moonwell packages put their types in the `Moonwell` namespace, so `using Moonwell;` reaches `Frames`, `Input`, `Kit`,
`Damage`, `Stats`, `Maths`, `Terrain`, `Pathing`, `Physics`, `Areas` and `Interactions`, and `using Moonwell.Frames;` is
CS0234; only `Moonwell.Objects`, `Moonwell.AI`, `Moonwell.AI.Combat`, `Moonwell.Procgen`, `Moonwell.Spells`, `Moonwell.Json` and
`Moonwell.BuildTime` have a namespace of their own.

World Editor is for terrain and placed things: regions, cameras, units, items, trees. Open `map.w3x/` in World Editor,
change it and save (Ctrl+S): the save goes into the same folder, and the next build takes it. Objects, triggers and
the map's settings are in code; the build replaces the saved script.

A project made before 0.20.1 has the folder as `map/`, and still builds. World Editor does not save into a folder of
that name: it saves a new folder, `map.w3m/`, beside it, which the build does not read. Rename `map/` to `map.w3x/`
once, and saves go into it. With both there, the build takes `map.w3x/`. A map saved inside the map folder stops the
build, which names it.

## The map's settings

`Map.cs` holds the one class of the project that inherits `Map`. Its constructor sets `Name`, `Author`, `Description`
and `RecommendedPlayers`; one left empty keeps World Editor's value, and one that replaces a different value there is
noted by the build. `DataSet` and `DataVersion` pick the balance the
map plays with, as World Editor's Data Set and Data Version; a map that sets neither keeps the ones World Editor saved in
`war3map.w3i`, which is what an imported map plays with (the build notes a map that changes them). `Components` lists the game components the game
starts with: `Components.Add(new Start(), new Rules());` adds them, and `Components = new() { new Start(), new Rules() };`
replaces the list.

`PlayerComponents` lists what every player in the game starts with, people and computers:
`PlayerComponents.Add(() => new Aim(), () => new Score());`. A component is on one actor only, so each `() =>` makes a
new one for each player. They are added when the game starts, before the units already in the map come in, so their
`OnUnitCreated` hears of their own player's units among those. One added later, such as `player.Add(new Aim())` for a
single player or a neutral one, does not.

`Slots` sets up the player slots in place of World Editor's players and forces. Each slot, numbered from 0 as
`Player.Get` takes it, is on a team, played by a person or a computer, with a race or, without one, the player's pick.
A team is declared on the map class as a static field, so code finds it by name; its players are allies, and
`SharedVision` and `SharedControl` share more between them. `AlliedVictory` is World Editor's Allied Victory: the
team's players win together in the game's own victory checks, such as the melee ones.

```csharp
public sealed class Arena : Map
{
    public static readonly Team West = new("West") { SharedVision = true };
    public static readonly Team East = new("East") { SharedVision = true };

    public Arena()
    {
        Slots.Add(
            new Slot(0, West, Controller.User),
            new Slot(1, West, Controller.User),
            new Slot(4, East, Controller.User, Race.Orc),
            new Slot(10, East, Controller.Computer, Race.Undead) { Name = "The Scourge" });
    }
}
```

The build writes them into the map's `war3map.w3i` with fixed player settings: the lobby shows the teams, nobody changes
their team or race there, and the game starts with each team's alliances set. Teams are numbered in the order the
slots first name them. A slot starts at its start location placed in World Editor; one without starts in the map's
middle, and the build notes it. `Start` sets it in code instead, `new Slot(0, West, Controller.User) { Start = new(64,
5120) }`, and two slots may share one. The game reads only the code's start then: World Editor's start location for
that slot is left in the map but not used, and the build notes a slot whose two starts are in different places. The lobby's map preview still shows
World Editor's markers, as it draws them from `war3map.mmp`. Fixed settings lock alliance changes: the Allies menu (F11) is greyed out, and only
code changes alliances. A map with no slots keeps World Editor's setup.

A `moonwell run` game seats the computers World Editor's players set up on a map without custom forces, or with custom
forces and fixed player settings, as `Slots` writes them. With custom forces and fixed player settings off, it leaves
them empty and seats a computer in slot 1 instead; the build notes such a map.

### The playable area, lighting and sounds

`CameraBounds`, `LightEnvironment`, `SoundEnvironment`, `AmbientSounds`, `SupportedGraphics`, `MaskedPartlyVisible` and `HudRace` set what World Editor's Scenario menu sets, with
no World Editor step. One left out keeps World Editor's value, and one that replaces a different value is noted by the
build.

```csharp
CameraBounds = new CameraBounds(-2560, -2048, 2304, 2560);     // left, bottom, right, top
LightEnvironment = LightEnvironment.Dungeon;                   // the day and night models of a tileset
SoundEnvironment = SoundEnvironment.Lake;                      // Default, Dungeon, Lake or Psychotic
AmbientSounds = new AmbientSounds { Day = "DungeonDay", Night = "DungeonNight" };
SupportedGraphics = GraphicsModes.Classic | GraphicsModes.Reforged;   // Classic, Reforged and DefinitiveEdition
MaskedPartlyVisible = true;                                    // masked areas drawn part see-through (since 0.35.0)
HudRace = HudRace.Selectable;                                  // the default; None, Human, Orc, NightElf, Undead, Forsaken (since 0.35.0)
StartHidden = true;                                            // black screen and no HUD until Game.Reveal() (since 0.35.0)
```

- **The playable area is the one place for the camera's bounds.** `war3map.w3i` holds it, as World Editor's border in
  tiles on each side, and the script's `main` (World Editor's own, written the same way by the build) reads it there:
  `SetCameraBounds(left + GetCameraMargin(CAMERA_MARGIN_LEFT), bottom + GetCameraMargin(CAMERA_MARGIN_BOTTOM), right -
  GetCameraMargin(CAMERA_MARGIN_RIGHT), top - GetCameraMargin(CAMERA_MARGIN_TOP), ...)`, with the area's edges. The game's
  playable map area (`GetPlayableMapRect`) is the same rectangle. `CameraBounds` writes it into the info file, so nothing
  else holds a second copy: a map that sets none keeps the one World Editor saved, and its `main` is as before. Each
  edge must be a whole number of tiles (128) from the ground's edge, inside the ground, and the area wider than 1024 and
  higher than 512; the build stops naming the edge that is not. A slot with no start location starts in the middle of the
  area's camera bounds. `CameraBounds` cannot make the ground larger, as it stays inside the ground; `moonwell resize`
  makes the ground itself another size ([Another size for the ground](#another-size-for-the-ground)).
- **The margins are the game's, not the map's.** `GetCameraMargin` read 512 at the left and right and 256 at the top and bottom
  at every point seen: while the script loaded, in `main` when it set the bounds, when the game started and up to 7.5 s
  after (classic and Reforged graphics, a hidden window). So `GetCameraBoundMinX` and the others read the area's edges
  moved in by those: for the area above, -2048, -1792 to 1792, 2304, as the build writes them into the info file. A map
  cannot set the margins, and its camera bounds need no second `SetCameraBounds`; to let the camera go further out, give
  a larger `CameraBounds`. A smaller margin (256 and 128 while the map loaded) was once reported and did not come back in
  these runs, so code should read `GetCameraMargin` when it needs it, never keep a number.
- **`LightEnvironment`** is World Editor's lighting: the tileset whose day and night models light the terrain and the
  units. The map's own tileset lights it when none is set. The build writes the tileset's letter into the info file, which
  the `main` turns into `SetDayNightModels`.
- **`SoundEnvironment`** is World Editor's list of four, written into the info file and set by the `main`'s
  `NewSoundEnvironment`.
- **`AmbientSounds`** names the labels of the ambient sounds of the day and the night (`"LordaeronSummerDay"`). World
  Editor sets them from the tileset only and has no field for them, so the build writes them into the `main`'s
  `SetAmbientDaySound` and `SetAmbientNightSound`; a label left empty keeps the tileset's. The build does not check the
  labels.
- **`SupportedGraphics`** is World Editor's Supported Modes: the graphics modes the map says it plays in, Classic (SD),
  Reforged (HD) and DefinitiveEdition (DE), combined with `|`. The build writes them into the info file. A map that sets
  none keeps the modes of its source map, and a set that replaces different ones is noted. The build stops for a value
  that names no mode. A player's graphics mode, not this setting, decides which per-mode values a unit reads
  ([Objects](#objects)).
- **`MaskedPartlyVisible`** (since 0.35.0) is World Editor's "Masked areas are partially visible", a flag of the info file: `true`
  draws the black of ground no unit has seen part see-through, `false` solid black. Left out, it keeps World Editor's, and
  a value that replaces a different one is noted. How the game draws it has not been checked in the game.
- **`HudRace`** (since 0.35.0) is the HUD race of World Editor's map properties, written into the info file: `HudRace.Selectable`, the
  default, a race's HUD (`Human`, `Orc`, `NightElf`, `Undead`, `Forsaken`) or `None`. Unlike the other settings it always
  writes, so a map class that sets none gets Selectable, not the race World Editor saved (Moonwell's template map names
  Selectable, no longer Forsaken). The build notes a value that replaces a different one. What each race's HUD looks like
  in the game has not been checked in the game, apart from the emblem over a loading screen ([The loading
  screen](#the-loading-screen)).
- **`StartHidden`** (since 0.35.0; `StartHidden = true;`, off by default) starts the map with the game's HUD hidden and a black cover over
  the screen until the map calls `Game.Reveal()` (`yield return Game.Reveal(1.0f)` fades the cover out over a second). The
  runtime puts them up in the script's `main`, as soon as it starts and before it adds the map's components, not in
  `OnGameStart`, which runs after the game has drawn its first picture. A map's own code that hides the HUD with
  `GameUi.Visible = false` does so again after `Reveal`, as `Reveal` shows the game's whole HUD. The HUD reads hidden at
  `OnGameStart` and shown after `Reveal` (seen 12-11); whether the first picture the game draws is already black has not
  been checked in the game.
- **`KeepPathing`** (since 0.36.0; `KeepPathing = true;`, off by default) has the build keep the cells of `war3map.wpm` in the script, for
  `Terrain.StartingPathing` ([Terrain](#terrain)): it needs the map to reference the terrain package, and costs two
  characters of the script for every three 32 by 32 cells (about 175,000 for a map of 128 by 128 tiles, 2.5 million for
  the largest; whether the game loads a script that long has not been checked in the game). The build notes a map that
  sets it without the package.
- **`OrderedDictionaries`** (since 0.37.0; `OrderedDictionaries = true;`, off by default) has the build link a `Dictionary` that lists its entries in
  the order they were added, as .NET's does, in place of the game's plain table of the keys, which a `foreach` walks in the table's
  hash order ([Dictionary order](#dictionary-order) has what it costs).
- **`Cliffs`** (since 0.36.0; `Cliffs.Add(Cliff.AtLevel(0, 0, 512, 384, 3, Tile.LordaeronSummerGrassCliff));`) has the build change the
  ground's cliffs in the map's `war3map.w3e` and bring `war3map.wpm` in step, so a map needs no World Editor session to
  raise a plateau. `Cliff.AtLevel(left, bottom, right, top, level, tile)` gives the corners on or inside a rectangle a cliff
  level (0 to 15; 2 is the ground at height 0, each level 128 higher, as `Terrain.CliffLevel` reads it) and, when `tile` is
  given, a cliff type: the cliff `Tile` constants (`Tile.LordaeronSummerGrassCliff`, `cLc1`) are the ids the game's
  scripts give a cliff's ground tile, and the build lists the cliff type war3map.w3e knows it by (`CLgr`, the id World
  Editor's palette uses) in the map's cliff list, marked custom like a tile of another tileset, up to the 16 a corner can
  name. `Cliff.OnRamp(left, bottom, right, top)` marks corners as ramp corners (`ramp: false` clears the mark). The
  changes apply in list order; a corner is one of the points 128 apart from the ground's left and bottom edge, and the
  build refuses a level outside 0 to 15 and a tile that is no cliff tile. A tile with corners on more than one level and no
  ramp corner is a cliff, as `Terrain.IsCliff` reads it: the build blocks walking and building on its 4 by 4 cells of
  `war3map.wpm` (flying stays), and opens the cells of a tile a change made level or a ramp. World Editor writes a
  cliff's pathing finer and wider than that, from each cliff model's path texture, so the cells are an approximation, and
  what the game does with them has not been checked in the game. A map with no `war3map.wpm` gets the ground changed and a
  note. The ground the terrain package reads (`Height`, `IsCliff`, `CliffLevel`) is the changed one.
- **`ScopeLeakBudget`** (since 0.41.0; `ScopeLeakBudget = 5000;`, 500 by default) sets how many things a scope may hold, that
  it has not ended, before a development build reports it as a leak ([The leak check](#the-leak-check)). Raise it for a
  component that makes many things on purpose and keeps them, such as permanent scenery made at the start. A release build
  reports no leaks, so the setting changes nothing there; a value under 1 is reported and the 500 stays.
- **`TerrainDds`** (`TerrainDds = true;`, off by default) has the build write each terrain texture in `assets\`, a `.blp` or a
  `.png` under `TerrainArt\`, also as a `.dds` at the same path: DXT5 with every mipmap down to 1x1, the form the game's own
  terrain sheets have in the install (`TerrainArt\LordaeronSummer\Lords_Dirt.dds` is a 512 by 256 DXT5 of ten levels). The BLP
  stays for Classic. The picture keeps its size, so a sheet made for another size than the game's own needs resizing
  first; a `.dds` of your own at that path is used as it is. Whether Reforged and Definitive Edition draw the converted
  sheet as the game's own has not been checked in a game.
- **`StockAssets`** (since 0.36.0; `StockAssets = Moonwell.StockAssets.Classic;`, `None` by default) has the build write the Classic
  model of the game's own objects: every standard unit, hero, ability, buff, item and destructable gets, in the map's
  object files, each model field (a unit's model, portrait, missile, special and target art; an ability's or buff's
  caster, target, missile, special, effect and area art; an item's or destructable's model) with `war3.w3mod:` in front of the Classic path, so the Reforged and Definitive Edition modes read the
  Classic file. A list of paths takes the prefix on each. The same goes for each object of the map based on a standard
  one, declared or kept from World Editor's files, for each model it does not set; a model a class sets, and a value that
  already has a storage in front of it, stay as they are. Where the Definitive Edition's tables name another file than
  Classic's (337 units, among them Cenarius, whose Classic model is the Keeper of the Grove's), the Classic name is
  written. The build log says how many paths it wrote. It needs the map to use `Moonwell.Objects`. Not written: doodads,
  icons, and the effect lists of abilities (`EfctID`, which hold effect ids, not paths). Whether the game reads
  `war3.w3mod:` before a model path without an extension (the units' own), or before each path of a list, and whether a
  new object keeps its base's value as a map's own is not checked in the game. The prefix is the form a map has used by
  hand (`war3.w3mod:Abilities\Spells\Human\Brilliance\Brilliance.mdl`), which started in `-hd 2`; what it drew was not
  looked at.
- The music a map starts with stays `SetMapMusic("Music", true, 0)` in the `main`, as World Editor writes it; change it
  in code with `Music.PlayLabel` or `Music.Play` ([Sounds and music](#sound-and-music)).

### The minimap's picture

`MinimapPicture` puts a picture of the map's own on the minimap, with no World Editor step:

```csharp
MinimapPicture = @"minimap\Siege.png";
```

- The picture is a PNG or a JPG in `assets\` of the playable area, of any size. The build does not pack it as a texture:
  it writes it over the map's `war3mapMap.blp`, 256 by 256 pixels. Without `MinimapPicture`, the one World Editor saved
  is kept.
- On a map that is not square the game shows the playable area in the middle of the square minimap, the longer side
  across all of it (seen), so the build scales the picture into that part and leaves the rest black. Give the picture the
  area's shape (520 by 200 for an area of 52 by 20 tiles); another shape is stretched to it, which the build notes.
- The picture is the minimap's ground only: the game draws units, icons, fog and the camera's frame over it. A
  see-through part shows black (seen).
- The build stops, naming each mistake, for a picture that is not in `assets\`, is no PNG or JPG or can't be read, and
  for a file in `assets\` that would be `war3mapMap.blp` too.

### The loading screen

`LoadingScreen` shows a picture of the map's own while it loads, with up to three lines of text, with no World Editor
step:

```csharp
LoadingScreen = new LoadingScreen(@"loading\Siege.png")
{
    Title = "The siege",
    Subtitle = "|cffffcc00Hold the walls|r",
    Text = "Twenty waves.\nBuild towers between them.",
};
```

- The picture is a PNG or a JPG in `assets\`, of any shape, at least 256 pixels on each side. The build does not pack it
  as a texture: it writes it at the map's root, in the way `Texture` asks, with a model of its own, `LoadingScreen.mdx`,
  that shows it.
  - `LoadingTexture.Blp`, the default, writes it as one BLP, `LoadingScreen.blp`, up to 4096 pixels on a side, which
    the model shows at full resolution.
  - `LoadingTexture.Pieces` cuts it into four BLPs (`LoadingScreen-TopLeft.blp` and the others), as the game's own
    loading screens are made, up to 2048 pixels on a side.
  - `LoadingTexture.Dds` writes it as one DDS, `LoadingScreen.dds`, compressed as DXT1 with its mipmaps, up to 4096 on a
    side. DXT1 is close to the picture in a photo but bands smooth gradients: their steps come out two to three times
    wider (seen in the build's output). Keep `Blp` or `Pieces` for a picture of soft gradients.
  - All three, at 1920 by 1080 and one BLP or DDS at 4096 by 2304, were seen in classic and Reforged graphics.
  - A larger picture is scaled down to fit, keeping its shape, and the build notes it. 1920 by 1080 suits most screens.
  - A DDS of the project's own (`new LoadingScreen(@"loading\Siege.dds")`) goes in as it is, as `LoadingScreen.dds`.
    DXT1 and DXT5 with mipmaps are taken; the build refuses an uncompressed one, which the game does not show (seen),
    and one with no mipmaps.
- What each takes in the map, for a photo of 1920 by 1080: four pieces about 560 KB, one BLP about 540 KB, one DDS about
  710 KB. A picture with less detail takes less.
- The game shows the picture as large as fits in the window and keeps its shape: a 16:9 picture fills a 16:9 window; a
  4:3 window shows it across the width with bars above and below; a wider window (about 21:9) shows it at full height
  at the left, with a black band at the right only (seen, both graphics modes). The loading bar is drawn under the
  picture's middle, and the texts at its right, a little above the middle, so keep those parts quiet.
- A text left empty is not shown, and the game's own (the map's name and description) neither. A line break starts a new
  line, and colour codes work.
- A HUD race of one race, such as Forsaken, draws its emblem over the picture, above the texts; Selectable and none draw
  none (seen). The build notes it and leaves the HUD race as the map class's `HudRace` (Selectable unless set) or World
  Editor set it, as it picks the game's HUD too; set `HudRace` to `Selectable` or `None` for the picture alone.
- Without `LoadingScreen`, the loading screen World Editor set is kept. With it, World Editor's is replaced, and the
  build notes what it replaced.
- The build stops, naming each mistake, for a picture that is not in `assets\`, is no PNG, JPG or DDS, can't be read, is
  smaller than 256 pixels on a side or is a DDS the game does not show, and for a file in `assets\` at one of the paths
  the build writes. Each texture of a loading screen must load, or the game shows none of it: the screen stays black, or
  shows only the HUD race's emblem (seen). The build writes only textures the game was seen to show.

### The command card's buttons

`Commands` sets the command card's own buttons (Move, Attack, Rally and the rest), which are no object data: the texts
(`Tip`, the name in the tooltip; `Ubertip`, its description; `Hotkey`), the place on the card (`Column` and `Row`) and the
picture (`Art`). A setting left out keeps the game's.

```csharp
Commands.Rally = new CommandButton { Tip = "Sync", Ubertip = "Sends new units to the target.", Hotkey = "Y" };
Commands.Stop = new CommandButton { Tip = "Halt", Column = 2, Row = 1 };
Commands.HoldPosition = new CommandButton { Art = @"ReplaceableTextures\CommandButtons\BTNStop.blp" };
```

- The buttons are `Move`, `Attack`, `AttackGround`, `Stop`, `HoldPosition`, `Patrol`, `Rally`, `SelectSkill` (Hero
  Abilities), `Purchase` (Sell Items), `Cancel`, `CancelBuild`, `CancelTrain`, `CancelRevive`, `Build` and the workers'
  `BuildHuman`, `BuildOrc`, `BuildNightElf`, `BuildUndead` and `BuildNaga`: one for each section `[Cmd...]` of the
  game's `Units\CommandStrings.txt`.
- **The build writes the whole file.** A `Units\CommandStrings.txt` in a map replaces the game's whole file, so a button
  it leaves out loses its text. When `Commands` sets any text, the build writes the file into the map: it starts from
  the map's own copy when it has one (`assets\Units\CommandStrings.txt`, then the map's folder), else from the game's
  file, and replaces only the keys the map class sets. Every other line stays as it was. A value that replaces a
  different one in the map's own copy is noted. With none set, the map's file, if it has one, is copied as it is.
- **The text is English.** The game's file the build starts from is the English locale's, so a map played in another
  language shows English command texts, the ones it sets and the game's. The game reads a map's strings file for the
  player's language (`assets\_Locales\deDE.w3mod\Units\...`) over the map's `Units\` one (seen with unit names), so a
  `CommandStrings.txt` the map has there stands for that language, in place of what `Commands` writes.
- A text cannot hold a line break (write `|n` in a tooltip) or a double quote. `Hotkey` is a letter, or the key's code as
  the game's file writes it: Cancel's `27` is Escape. Setting `Hotkey` of a Cancel button changes the file's `Hotkey` line
  only; its `Hotkey:custom` and `Hotkey:melee` lines stay.
- **Places.** `Column` is 0 to 3 from the left and `Row` 0 to 2 from the top, as the game's `Buttonpos=x,y` reads. Set both
  or neither: the build stops, naming the button, for one alone or a number outside the card. The places are in
  `Units\CommandFunc.txt`, which the game also replaces as a whole (a button it leaves out loses its art and place), so the
  build writes it the same way: from the map's own copy when it has one, else from the game's file, replacing only the
  `Buttonpos` line of each button placed and leaving every other line as it was. Buttons that share a place move to the next
  free one (seen). The file is written only when a button is placed. The game's file has no section for `BuildNaga`, so
  placing it stops the build. Seen: Stop and Hold Position, placed anew, stood there on a footman's card, a peasant's
  and two other workers', and the other buttons of the footman's kept their places.
- **Art.** `Art` is a texture's path. The game's `Units\CommandFunc.txt` does not hold the pictures: each button's `Art=`
  there names a skin key (`Art=CommandMove`), and the game's `UI\war3skins.txt` gives the key its path. The build sets
  the key in the map's own `war3mapSkin.txt`, section `[CustomSkin]` (`CommandMove=ReplaceableTextures\CommandButtons\BTNMove.blp`),
  from the map's own copy when it has one and else a new file, replacing only the keys set. A key serves every button that
  names it: `Cancel`, `CancelBuild`, `CancelTrain` and `CancelRevive` share `CommandCancel`, so they take one picture (the
  build stops when they are given different ones), and `BuildNaga` has no key. Seen (classic graphics, the Orc HUD):
  `Move` and `Cancel` drew the pictures set. **The build buttons did not**: a peasant's with `BuildHuman.Art`, and the
  `Build` button of two workers of other races with `Build.Art`, kept the game's own pictures, so don't count on a build
  button's `Art`; another race's HUD is not seen. The build still writes those keys, and warns when `Build.Art` or
  `BuildHuman.Art` is set. The path is not checked, and a wrong one shows a green square.
- The build reads the game's files from the install, so it stops, naming `Commands`, when the game cannot be read and the
  map has no copy of its own.

## Objects

A unit, hero, item, ability, buff, destructable, doodad or upgrade is a class that inherits one of the game's own,
from `Moonwell.Objects`, by race and kind: `Human.Units.Paladin`, `Human.Abilities.Defend`, `Human.Upgrades.Defend`,
`Campaign.Units.ArthasHart`, and `Items.ClawsOfAttack15`, `Destructables.X` and `Doodads.X` for the kinds with no race.
`using Moonwell.Objects;` reaches all of them; `using static Moonwell.Objects.Human;` lets a file write
`Abilities.Defend`. A class takes the object's in-game name. Where objects of one race and kind share a name, the one
World Editor lists without an editor suffix keeps it and the others get their id added: `Orc.Abilities.Shockwave` is
the Tauren Chieftain's, `Orc.Abilities.ShockwaveAOs2` Cairne's. Campaign units that share a name all get their id
(`ArthasHart`, `ArthasUear`). A class's hover shows its name, editor suffix and id: "Shockwave (Cairne), AOs2."
Its constructor sets fields on `Default`; a field it does not set keeps its base's value, and a value it sets that is the
base's is not written. A value the game reads differently from the base's is written: a choice the base leaves empty (the game
reads an empty weapon type as none, not as `WeaponType.Normal`), a field the map's data set has no value for (it reads
0, false or none, not the base tables' value), and a value that is the base's in one graphics mode but another in
another (a Footman's run speed in Classic). Every new object
has its id on the class, as World Editor shows it: a hero's starts with an upper-case letter, another unit's with a
lower-case one.

A class sets a field for every graphics mode, so one value it writes holds in Reforged and in Classic. The game keeps
some unit values one for each mode in its `Units\UnitSkin.txt` (`run:sd`, `run:hd`, `modelScale:hd`, `Art:hd`):
Reforged reads `:de`, else `:hd`, and Classic `:sd`, each else the plain key. A value a class writes replaces all of
them. One value per mode can only come from the map's own copy of `Units\UnitSkin.txt`, and that copy replaces the
game's whole file, so it holds every line, with the changed lines changed.
`moonwell game extract Units\UnitSkin.txt --out assets\Units\UnitSkin.txt` writes the game's file to start from, and
[Assets](#assets) says how a file in `assets/` goes into the map. Moonwell doesn't write or check such a file. The
game reads no section of that file for a new object's own id: a new object takes its base's lines, changed ones too,
for each field its class doesn't set. So a value per mode can be given to a standard object only, and it reaches the
map's objects based on it.

```csharp
[ObjectId("H001")]
public sealed class Champion : Human.Units.Paladin
{
    public Champion()
    {
        Default.Name = "Champion";
        Default.MaxLife += 200;
        Default.HeroAbilities.Replace<Human.Abilities.HolyLight, Smite>();
        Components.Add(new KillCounter());
    }
}
```

The class's own members are the object's, live values and the object's code; the values it declares are on `Default`
([What a member means](#what-a-member-means)). `Components.Add(new KillCounter())` is no field: it adds a component to
each unit of the class.

- A field's hover in the editor gives World Editor's label, its id and what it allows:
  `Acquisition Range (uacq), 0 to 20000.`
- A field with levels takes `Levels(75f, 150f, 225f)`, one value for each level (another count fails the build),
  `PerLevel(level => ...)` to compute each level, or one value for every level: an upgrade's
  `Default.Name = "Sharpened Blades"`. Raising an ability's `LevelCount` past the game's writes every level you give; a field
  you leave keeps the game's own data there (a Storm Bolt of 6 levels deals 325 at levels 4 to 6, its table's 4th
  level), and reads so.
- A field World Editor offers a list of values for holds an enum of them, named as the game's data spells them, or
  from World Editor's label where the data has a code, which stays in the hover (`WeaponType.MissileSplash`,
  `UpgradeEffect.HitPointBonus`): `Default.AttackType = AttackType.Magic`. One that takes several, such as the targets, holds flags:
  `Default.Attack1TargetsAllowed = Targets.Air | Targets.Ground`. A flags field of 0 has none of them; `Targets.None` is
  World Editor's target "none", a value of its own. The numbers are Moonwell's, in World Editor's order, not the
  natives' (JASS's `ATTACK_TYPE_MAGIC` is 4, `AttackType.Magic` is 6): never cast one to or from a native's value.
  The placement fields are the exception, named as World Editor shows them: `Default.PlacementRequires =
  PathingRequire.Buildable`, `Default.PlacementPreventedBy = PathingPrevent.Unblighted`. The game stores each as its opposite
  ("unbuildable", "blighted"), and the build writes that.
  In the game an enum of `Moonwell.Objects` has its numbers only, no names: `ToString` (also `choice?.ToString()`), a
  string made with one (`+`, `+=`, interpolation, or a call that takes an `object`: `string.Format`,
  `StringBuilder.Append`, a method of your own), a list of them given to `string.Join`, and `Enum.GetValues` and the
  other `Enum` methods are rejected as error MW0010, a nullable choice too; compare with its members, `|`, `&`,
  `HasFlag` and `CompareTo`, and show the number with `(int)`, `Convert.ToInt32` or `ToString("D")`.
- `AttackType`, `DefenseType` and `WeaponSound` are core Moonwell's (`Moonwell.AttackType`), shared with hits and the
  damage package, and keep their names in the game. A file writes them with `using Moonwell;`; a name of the old
  `Moonwell.Objects.AttackType` is error MW0011. `Attack1WeaponSound` takes `None` and the 13 sounds World Editor lists: the
  stab, claw and wood slice sounds are for hits, and are error MW0009 there, as what the game does with them on a
  unit is not known. In a unit's class the field goes straight into a hit:
  `this.Damage(target, 10f, sound: Default.Attack1WeaponSound)`.
- A field that a `Unit`, `Hero`, `Item` or `Destructable` also has as a live value has the same name there and on
  `Default`, and the two mean two things (since 0.43.0): `MaxLife += 10` in `OnKill` is this unit's, and
  `Default.MaxLife += 200` in the constructor is what every unit of the class starts with. In a declared class's
  constructor the bare name is error MW0012, which says to write `Default.`. The names are `MaxLife`, `MaxMana`, `Mana`
  (what it starts with), `Scale`, `FlyHeight`, `Name` and `Icon` on a unit and hero, `Level` on a unit that is not a
  hero, `Strength`, `Agility` and `Intelligence` on a hero, `Name` and `Charges` on an item, and `MaxLife` and `Name` on a
  destructable. They were `HitPoints`, `ManaPoints`, `ManaInitialAmount`, `ScalingValue`, `Height`, `UnitLevel`,
  `StartingStrength`, `StartingAgility`, `StartingIntelligence`, `NumberOfCharges` and a destructable's `HitPoints`,
  which are gone. An item's `Level`, `Scale` and `HitPoints` and a doodad's `Scale` keep their names on `Default`, and six
  ability fields are named apart: `Inferno.InfernalDuration`, `Taunt.PreferHostiles` and `PreferFriendlies`,
  `WindWalk.BackstabDamage` and `Backstab`, `HealingModifier.HealingPercent`.
- A field with no live value (`Model`, `Tooltip`, `GoldCost`) keeps World Editor's name and is on `Default` only: a bare
  `GoldCost` is error CS0103, since the class has no such member. It is set only in the constructor
  (`Default.GoldCost = 120`) or in a method that only constructors call, which takes the fields (Setup that classes
  share, below), and it reads the declared value anywhere (`Default.GoldCost`, `unit.Default.GoldCost`), inside
  `Local.For` too, as do a `Levels` value, a field's `Is<T>()` and a list field's `Count` and `Contains<T>()`.
  A set anywhere else is error MW0054, and the build fails it too, naming the class and method but no line:
  `MyMap.Heroes.Champion.OnKill sets GoldCost; declared fields are set only in the constructor, or in a method that only
  constructors call`. C# itself accepts `unit.Default.GoldCost = 5` in any code on a standard class, as the setter is
  public for such a method to reach; the analyzer and the build are what stop it.
- A unit's portrait follows its `Model` by itself: a class that sets only `Model` shows that model in the portrait
  box, though the unit it is based on names a portrait file of its own. `PortraitModelFile` need not be set. Seen in
  classic graphics; HD graphics was not tried.
- A hero's `Default.MaxLife`, `Default.MaxMana` and `Default.Mana` are the totals it starts with: `Default.MaxLife = 800`
  starts a Paladin at 800 life. The build takes off what its starting strength and intelligence give (25 life per
  strength and 15 mana per intelligence, or the map's own in `war3mapMisc.txt`) and writes the rest as the base field. A
  total the attributes alone pass fails the build with its line: `Champion.MaxLife is 400; its 30 strength already give
  750 (751 at least)`. A hero class that sets `Default.Strength` but not `Default.MaxLife` keeps its base, so its life
  follows the strength. A hero starts at level 1: `Level` in a hero's constructor is error MW0012, and `Default.Level`
  has no setter on a hero; use `SetLevel` in the game. `Default.Set("ulev", 1)` in a hero's constructor declares World
  Editor's Stats - Level of the type, which standard heroes have as 5 and which the build writes into the object file
  as for any unit. The game reads it for the experience a kill of the hero gives: a nearby level-1 Paladin gained 80
  for a standard Paladin, 40 for one of `ulev` 1 and 27 for one of `ulev` 9, each of hero level 1, while `Level` read
  the hero level, 1 (seen 12-11; the rule behind the numbers is not known). A unit's `Level` has no setter, since the
  game has none: `Default.Level = 3` in its declared class's constructor declares it, and `unit.Level = 3` does not
  compile (error CS0200).
- A list takes `Set<A, B, C>()` (the whole list, in order), `Replace<Old, New>()` (in the old one's place), `Add<T>()`
  and `Remove<T>()`, each on `Default` (`Default.Abilities.Add<Smite>()`). Where the game's list differs by level, as a
  tiered upgrade's requirements do, the build makes the same changes to each level's own list:
  `Default.Requires.Add<Blacksmith>()` on a copy of Iron Forged Swords keeps the Keep and Castle its later levels need.
  Read in C#, such a list is level 1's with the changes. `At(level)` (since 0.36.0) changes the list of one
  level only, after what is done to the list itself: `Default.Requires.At(2).Set<Keep>()` changes level 2's requirements and
  leaves the others, and a field with no list for each level fails the build. The list keeps each class once; where the
  game's own data repeats an entry (an item listing one ability four times), `Clear()` and then `Append<T>()` for each
  keeps the repeat, and the build counts it toward the field's most entries. An object no class names (one an imported
  map keeps in its object files, or a standard one Moonwell has no class of) is named by its id (since 0.36.0): `Default.Requires.Add("tec1")`,
  `Remove("tec1")`, `Append("tec1")`, `Contains("tec1")`. The id is not checked in the C#; the build writes it as it is.
  Not checked in the game.
- A reference to one object (`Mil1`, a unit type) takes `Set<T>()`, `Set("tec1")` for an object no class names, and
  `Clear()` for none (`Set("tec1")`, `Clear()`, `Is<T>()`, `Is("tec1")` and `IsNone()` are since 0.36.0), where the standard object has one and the map's has not (a summoning ability that summons nothing
  at a level, an item with no cooldown group); `Is<T>()`, `Is("tec1")` and `IsNone()` read it. Not checked in the game. A reference an ability has for each level, such as
  `SummonWaterElemental.SummonedUnitType`, is a `Levels<ObjectRef<T>>`: set one level with
  `Default.SummonedUnitType[2].Set<Boss>()` or `Default.SummonedUnitType[2].Clear()`, and levels you leave keep the game's own object.
  Levels count from 1. Read it with `Default.SummonedUnitType[2].Is<Boss>()`. Every such field is of this form, in every ability
  that has one. Since 0.31.0 `SummonedUnitType.Set<Boss>()` with no level did not compile; since 0.41.0 `Default.SummonedUnitType.Set<Boss>()` sets every level,
  as before 0.31.0, whether the ability's `LevelCount` is put before or after it, and a level set by itself after it wins
  at that level. The compiler does not check that the class fits the field (a unit for `SummonedUnitType`): the build's run of the
  constructor stops with the class named. `Clear()` and `Set("tec1")` have no every-level form: put them on each level.
- A choice the game's data leaves empty has a `None` member (since 0.36.0): a hero with no primary attribute (`AttributeType.None`), a
  unit with no weapon (`WeaponType.None`), move type (`MoveType.None`) or shadow (`ShadowImage.None`). The object file
  holds the empty text for it, and a standard object whose value is empty reads as `None`. Not checked in the game.
- A requirement counts unit types, so a class based on a standard building does not count as it: a copy of the
  Stronghold does not meet the "requires Stronghold" a class based on the Beastiary inherits. Two ways out. Name the
  map's own class, `Default.Requires.Set<MyHold>()`; a real Stronghold then does not count. Or make the class count as the
  standard building, by listing it on that building: `Default.DependencyEquivalents.Add<MyHold>()` in a `[Replaces]` class of
  `Orc.Units.Stronghold`. Listing the Stronghold on the copy does nothing. A hero's tier requirements name buildings
  the same way; they were not tried in the game.
- The tooltips are World Editor's four: `Tooltip` (Tooltip - Normal), `TooltipExtended` (Tooltip - Normal - Extended),
  `TooltipLearn` (Tooltip - Learn) and `TooltipLearnExtended` (Tooltip - Learn - Extended). A tooltip shows an
  object's values with World Editor's placeholders: `<A000,Dur1>` an ability's at a level, `<h000,realHP>` a unit's,
  `<I000,uses>` an item's charges. The game rounds a value down to a whole number, so a decimal one takes `,.` (one
  decimal, `<A000,DataA1,.>`) or `,%` (times 100). The game shows a map's own buff's extended tooltip only up to its
  first comma, quoted or not, so a comma in it fails the build, and placeholders, which hold one, cannot go in it. A new
  buff that keeps a standard text with a comma (Flame Strike's) fails too: set `TooltipExtended`. Write `‚` (U+201A)
  for a comma there: the game draws it as one and does not cut the text at it.
- `Default.Describe` writes an ability's, an item's or an upgrade's tooltips from one text, so they show its own numbers:
  `Default.Describe("Smite", tip => $"Deals {tip[Default.Damage]} damage.", TipLines.Cooldown)`. In a level's text `tip[Default.Damage]` is
  that level's value in the game's tooltip gold; in the learn tooltip, which tells of every level, it is `75/150/225`,
  or one number when every level has the same. `tip.Percent(...)` shows 0.25 as 25%, `tip.Number(250)` a number that
  doesn't change by level, and `tip.Level` the level (0 in the learn tooltip). An ability gets its four tooltips,
  titled as the game's own (`Smite - [Level 2]`, the name alone for a unit's ability of one level, and
  `Learn Smite - [Level %d]`); `TipLines` adds mana, cooldown, range, area and duration lines from its fields, each
  left out where it is 0. An item gets `Purchase Tonic` and its extended tooltip. An upgrade gets `Upgrade to` each
  level's name, as in `Default.Describe(Levels("Iron Swords", "Steel Swords", "Mithril Swords"), ...)`, and each level's
  text. A title of your own goes last, `Default.Describe("Cheese", tip => ..., "Buy Cheese")`, and replaces the made title (for
  an ability or an upgrade, at every level); the learn title and the texts are still made. `Describe` reads the fields when it is called, so it goes after the values it shows, and a tooltip set after
  it wins. Like a set, it belongs in the constructor: anywhere else fails the build.
- A field with no name of its own is set by its id: `Default.Set("Htb1", 2, 250f)`, or `Default.Set("ua1w", WeaponType.Missile)` for a
  choice. The value has exactly the type the field holds, so `1.5f` or `5` in the wrong field, a choice's number and an
  id the class doesn't have are error MW0049. Since 0.42.0 `Set` takes any field id the object's file kind has, so a
  unit that is no hero may carry a hero's field (`Default.Set("uhhd", true)` on a Footman class); an id no field of that kind
  has is still MW0049. A choice may also be given as the game's text (since 0.42.0), which is written as given, and the build refuses
  a text that is none of the choice's values: `Default.Set("ucs2", "")`
  puts the empty text, which no member of `WeaponSound` says (`WeaponSound.None` writes `Nothing`). `Default.Set("unam", "")`
  (since 0.42.0) puts an empty name, which `[Required]` (MW0009) allows only in this form, as the class then says in so many words
  that the field is empty; `Default.Name = ""` is still error MW0009. A list of numbers held as text (`Default.RequirementsLevels = "1,2"`) is only
  numbers: any other part is error MW0009, which `[BeyondLimits]` doesn't lift.
- A constructor may compute, but must not call the game: the build fails at such a line. The build runs it before any
  game exists, with the class's field initializers, its static setup and the components it makes (the map class's too),
  so a native, a timer (`After`), `Game.Print`, a player's gold or any other call that needs the game fails the build,
  naming the line and the call. Such work goes in the class's `OnCreated` (a unit, hero, item or destructable),
  `OnLearned` (an ability), `OnResearched` (an upgrade) or `OnApply` (a buff), a component's `OnAdded`, or a game
  component's `OnGameStart` (the map class, a doodad). A live member
  there (`Life = 300`, `Kill()`, `X`) is error MW0012, which says what to write instead where there is one: a unit
  or destructable starts with full life, so set `Default.MaxLife`, and a unit's speed is the declared `Default.Speed`, not
  `MoveSpeed`. So are the live members that also have a declared value (`MaxLife`, `MaxMana`, `Mana`, `Level`, `Scale`,
  `FlyHeight`, `Name` and `Icon` of a unit, `Strength`, `Agility` and `Intelligence` of a hero, `Charges` and `Name` of an item,
  `MaxLife` and `Name` of a destructable): without `Default.` they are the object's own, and the message says to write
  `Default.MaxLife`. A static field or property that a declared class's constructor writes and a declared class's constructor reads (`Count++` in one, `Default.Name = "Mage " + Count` in it or another) is error MW0069: the build runs the constructors in its own order with no game, so the fields baked into the map depend on that run, while the game starts the static fresh; keep the value in the class's declared fields or set it in the code that runs in the game, such as `OnCreated`. A static only written there, for a test to read, is fine, but what it counts is not the units made: in the game a class's constructor runs once for the class when the map starts, once for each unit, and once more for the first read of the class's default through a plain `Unit`, `Hero` or `Item` (`Unit.DefaultOf<T>()`, the `Default` or `TypeDefault` of a unit typed as a plain `Unit`), on an object that is not kept; a later read runs none, and neither does `Default` of a standard class or `StandardUnit.DefaultOf<T>()`, which read the values the build wrote (seen 12-13, 3.0.1.24371, for `Unit.DefaultOf<T>()` and the standard class's; the `TypeDefault` is by the code, not seen). On .NET (the simulation and tests) the first `StandardUnit.DefaultOf<T>()` of a class runs it too, and a simulation's first unit of a class once more, as it reads the class's default for the unit's numbers.
  A native, or a member of Moonwell that makes a handle or changes the game (marked `[CreatesHandle]`, `[ChangesState]` or `[Desyncs]`), called there is error MW0070 (since 0.37.0), and so is one the constructor reaches through the map's own methods, accessors and constructors (a component it makes included, no lambda): it names the call and the way. A setup call that does nothing with the game is accepted by the mark `[BuildSafe]` (a `Stat` made there has it); a map's library marks its own the same way.
- A class with no `[ObjectId]` is error MW0013, and the build names a free id to use. A new buff also gives the id of
  its carrier, the hidden ability the build makes to show its icon, so no class of the map declares that id:
  `[ObjectId("B001", Carrier = "A002")]`. A `[Replaces]` buff needs no carrier: it is the game's own buff, which its
  standard abilities apply. Only a buff the map applies itself (`unit.Add(new Slowed())`) shows its icon through one,
  as `[ObjectId(Carrier = "A002")]` with `[Replaces]`; without it, that buff has its effect and no icon. An id is four ASCII
  characters, none of them a comma (the game splits a list field that names the object at a comma), and only a hero's
  starts with an upper-case letter (MW0014).
- `[Replaces]` makes the class the game's object itself: every unit of that type is made as the class.
- A library project of the map's own can name, make and inherit the standard classes, as an abstract base the map's
  classes inherit. An object class itself is declared in the map's own project: one in a library fails the build.
- `Unit.Create<Champion>(player, x, y, scope)` makes one in the game, in the scope named (scopes, below), facing 270
  degrees unless a facing follows; `Item.Create<EmberBlade>(x, y, scope)` makes an item, `(hero, scope)` in a unit's
  inventory and `(hero, slot, scope)` into a slot of it, or at the unit's feet when it has no room, and
  `Destructable.Create<Gate>(x, y, scope)` a destructable, facing 270 degrees, at scale 1 and in its type's first model
  (variation 0) unless they follow. `new Champion()` gives an object with nothing in the game behind it, and is error
  MW0046.
- `gate.Replace(typeId)` (or `gate.Replace<Stump>()`) swaps a destructable for another type in the same place and
  scope: it makes the new one first, at the ground's height, then removes the old one, so a type the game makes none of
  throws and leaves the old one standing. The game gives no facing, scale or variation to read back, so pass them
  (`gate.Replace(typeId, facing: 90f, scale: 1.5f)`) or the new one gets the defaults; the old one's components, life,
  name and tint are not carried over. The old object is gone after, and the call returns the new one.
- `[Pooled]` on a unit class keeps its units when they end (`Remove()`, or their scope ending) hidden, and
  `Unit.Create` gives a kept one out again, as a new object of the class: making a unit costs the game about ten times
  what hiding, moving and showing one does (0.4 ms against 0.04), which shows when a wave of units comes at once. A
  kept unit has its items removed and its buffs taken off, and comes out with its life and mana as made; anything else
  code changed on the unit itself (its scale, its colour, abilities added with natives) stays. A dead unit, a hero, an
  illusion, a unit inside a transport and a transport carrying units are never kept,
  and `[Pooled]` on a hero class fails the build.
- A unit keeps the class it came in as, also when the game changes its type. A morph (Bear Form, Metamorphosis) and a
  building's upgrade change the type of the same unit: a morph when its morph time is up, an upgrade when it finishes.
  `TypeId` reads the type the unit has now, so `hall.TypeId == ObjectTypes.IdOf<Keep>()` tells that a `Hall` has
  become a keep. Everything else stays the first class's: the object, its reactions and components, its declared
  fields and its `Default`. The new type's class runs nothing for it, `OnCreated` neither, but the unit's own
  `OnTypeChanged` does (since 0.43.0; [A unit's type changing](#a-units-type-changing)); its declared values are
  `Unit.DefaultOf<Keep>()`'s, and `unit.TypeDefault` is the default object of the type the unit has now, which is not
  always an object of the unit's own class (`Default` stays the first type's, as the class it came in as does). A unit
  of a `[Pooled]` class that has morphed is removed, not kept.

Each value a class sets is checked against World Editor's limits. One outside them fails the build with its line, and
a constant is marked in the editor as error MW0009:

```
Heroes/Giant.cs:12: Giant.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it
```

`[BeyondLimits(nameof(Fields.MaxLife))]` on the class goes past a range on purpose. It lifts ranges, lengths, counts and a
negative on a field the game never lets go below 0 (a duration of -1, say), as World Editor refuses all of these. An
empty name and a choice that is none of the enum's values still fail. The values a standard class has are the game's, and
are never checked. A maximum is never below a value a standard object holds, though World Editor's own is: the Taunt's
Max Units allows 0 to 10, as the Taunt holds 10.

To see a standard object's values, go to its class: Go to Definition on `Paladin` opens the class's source, which
`Moonwell.Objects` embeds in its library, in an editor that navigates to embedded sources (the editors on Microsoft's C#
language server do). Its constructor sets each value of the base tables, World Editor's
Default. A map on another data set plays that set's values for the fields it leaves unset.

Some data sets lack standard objects: Default with Frozen Throne has no `fapo` (the Forsaken Apothecary) and 1,234 more.
A class based on one of them fails the build, and so does `[Replaces]` of one: the game has no such object to change.
`[ObjectId]` may name such an id, as `[ObjectId("fapo")]` on a class of another standard object (`Footman`): the build
writes a custom object with that id, which has its base's fields and the class's changes, and nothing from the base
tables' own `fapo`. Any other standard id stays refused. Seen in the game (3.0.1.24371): `CreateUnit` of `fapo` makes
that unit. An ability's data fields are the exception: where the game's metadata names the ability's own id for a data
field, the game reads that slot by that field, whatever the base is. A copy of `Aslo` under `Aap5` read the set's value
for the `Slo1` the class wrote, and under `AIa5` it read 0; under `AHnt`, `Amgi`, `AIa2` and an id of your own it read
what was written (seen). So the build refuses an ability under such an id when the metadata names that id for a data slot
its base also has (`Aap5` on `Aslo`, both slot A) and says which slot and which fields; an id whose slots the base lacks
(`AHnt`, slots F to J, on `Aslo`) is taken. Give an ability an id of your own unless a map needs the standard one.

A unit's attack works only when `AttacksEnabled` has its bit and the unit has damage dice (`DamageDice`, or the second
attack's, above 0): enabling an unarmed unit's attack alone gives it none (seen).

### Turning

Four fields of a unit's class set how it turns. Measured in the game (3.0.1, classic graphics):

| | |
|---|---|
| `TurnRate` (0.1 to 3) | how soon the unit sets off toward a place it doesn't face; higher is sooner. For a place straight behind: 0.66 s at 0.1, 0.14 s at 0.6, 0.06 s at 3. It doesn't set how fast the model turns |
| `OrientationInterpolation` (0 to 8) | how fast the unit's facing, and so its model, comes round. Not a ramp. A half turn, fastest first: 6 0.5 s (the fastest start), 0 0.5 s, 2 0.7 s, 1 1 s, 5 1 s and 4 1.2 s (both most of the way round in 0.6 s, then a long ease), 3 1.6 s, 7 2 s, 8 3.3 s |
| `PropulsionWindowDegrees` (1 to 180) | how far off its heading the unit may be and still walk. A wider one lets a slow-turning unit set off sooner, turning as it goes: at `TurnRate` 0.3, 0.38 s at 1, 0.26 s at 60 and at once at 180 |
| `AnimationBlendTimeSeconds` (0 to 1) | the time the model takes to blend from one animation into the next, as from walking into standing. Looks only: nothing about turning or walking changes |

- For a snappy turn, set `Default.TurnRate = 3` and `Default.OrientationInterpolation = 6` (or 0). At `TurnRate` 3 the unit sets
  off at once, so the window adds nothing.
- With a high `TurnRate` and a slow interpolation the unit walks off before its facing has come round.
- `Facing = 180` (and `SetUnitFacing`) turns at the interpolation's speed whatever the `TurnRate`.
- `FaceNow` toward an order's place from `OnOrdered` turns the unit's facing at once, and it sets off at once.

### Setup that classes share

Classes with different bases cannot share a base class. What their constructors have in common goes in a method that
takes the fields of the kind, a setup helper, and each constructor calls it with its `Default`:

```csharp
public static class Clan
{
    public static void Look(StandardUnit.Fields unit, string name, string model, int x, int y)
    {
        unit.Name = name;
        unit.Model = @"war3mapImported\Clan_" + model + ".mdx";
        unit.Icon = @"ReplaceableTextures\CommandButtons\BTNClan" + model + ".blp";
        unit.Tooltip = "Train " + name;
        unit.ButtonPositionX = x;
        unit.ButtonPositionY = y;
    }
}

[ObjectId("o000")]
public sealed class ClanGrunt : Orc.Units.Grunt
{
    public ClanGrunt()
    {
        Clan.Look(Default, "Clan Grunt", "Grunt", 0, 0);
    }
}

[ObjectId("o001")]
public sealed class ClanRaider : Orc.Units.Raider
{
    public ClanRaider()
    {
        Clan.Look(Default, "Clan Raider", "Raider", 1, 0);
        Default.AttackRange = 450;
    }
}
```

- The helper takes the `Fields` of the kind base its classes share: `StandardUnit.Fields`, `StandardHero.Fields`,
  `StandardItem.Fields`, `StandardAbility.Fields`, `StandardBuff.Fields`, `StandardUpgrade.Fields`,
  `StandardDestructable.Fields` or `StandardDoodad.Fields`; an ability with fields of its own has its own
  (`Human.Abilities.StormBolt.Fields`). A hero's fields are not a `StandardUnit.Fields`, so heroes take a helper of their
  own. A helper that takes the object itself (`StandardUnit unit`) no longer reaches the fields: `unit.GoldCost` is not a
  member, error CS1061.
- It sets fields, changes lists (`unit.Requires.Clear()`) and may call other helpers. `Set` by id and `Describe` are on
  the fields, so a helper calls them on what it is given, `ability.Set("acdn", 1, 99f)`; the analyzers check the id, the
  type and the limits as for a class's own `Set`, against the fields the helper is given. For a kind base
  (`StandardAbility.Fields`) a field only some abilities have is left to the build.
- Only constructors call a helper, straight or through another helper, as its sets do nothing in the game. A call from
  anywhere else fails the build, naming the caller:
  `MyMap.Clan.Look sets Model, and MyMap.ClanGrunt.OnDeath calls it; declared fields are set only in the constructor, or
  in a method that only constructors call`. A helper held as a delegate (`var look = Clan.Look;`), a set in a lambda
  inside a helper and a helper nothing calls fail the same way. The analyzer reports a set through a `Default` anywhere
  but in a standard class's own constructor (MW0054), except on a helper's parameter, and does not follow a helper handed
  a `Default` from run-time code: the build catches that call.

### The default object and the name

`Default` is the class's declared values as an object (since 0.43.0, with `Unit.DefaultOf<T>()` and the `Fields` types), which never changes when the unit does. Every unit, hero and
item has it, a plain standard unit too: `unit.Default.MaxMana` is 255 whatever this Champion's is now. From the class
alone it is `Unit.DefaultOf<Champion>().MaxMana`: `Unit.DefaultOf<T>()` takes a unit class (`Hero.DefaultOf<T>()` works too),
`Item.DefaultOf<T>()` an item class; a class of another kind (`Item.DefaultOf<Guard>()` for a unit class) does not compile, as
the type parameter is limited to its kind. On a plain `Unit`, `Hero` or `Item` it is a `UnitDefault`, `HeroDefault` or
`ItemDefault`: the values only, read-only, with the twelve a unit also has live (`MaxLife`, `MaxMana`, `Mana`, `Level`,
`Scale`, `FlyHeight`, `Name`, `Icon`, a hero's `Strength`, `Agility` and `Intelligence`, an item's `Charges` and `Name`)
and `TypeId`; it is not a unit, so it cannot be given where a unit is wanted. A class's default is one thing: any two
reads of it are equal (`==`, `!=`, `Equals` and as a key of a `Dictionary`), whether they come from one unit, from two units
of the class or from `Unit.DefaultOf<T>()`, and the default of another class is not equal to it. On a standard class `Default` is typed as the fields of its kind
(`StandardUnit.Fields`, `StandardHero.Fields`, `StandardItem.Fields`), so it holds every field of it (`Default.Model`,
`Default.GoldCost`), and `StandardUnit.DefaultOf<T>()` gives them from the class alone. A class's constructor sets its
values there (`Default.MaxLife += 200`), and a setup helper that several classes share takes the fields
(`Look(StandardUnit.Fields fields)`) and is called with `Default`. Setting a value through a `Default` or
`DefaultOf<T>()` anywhere else (`unit.Default.MaxLife = 500` on a standard class, a `Default.Damage = ...` in `OnCast`) is
error MW0054: in the game it does nothing, and in the build, which runs on .NET, it changes the one object every read of
that default gives, so the build and the game would differ. Declare the value in the class's constructor, or in a helper
it calls with `Default`. On a plain `Unit` or `Item` the compiler refuses the set, as its `Default` is read-only.

An ability, buff, upgrade, destructable and doodad class has a `Default` as well, typed as its fields
(`Default.Damage` in a `StormBolt` class, `Default.Cooldown`), which its constructor sets and its reactions read:
`Default.Damage[cast.Level]` in `OnCast`. `unit.AbilityOf<Smite>()` is the object a unit has of the ability, made if the
unit has none yet, and `.Default` of it the class's declared values. Only a unit, hero and item have a static
`DefaultOf<T>()`.

`Default` of a type made or changed in World Editor reads its values as World Editor made them; a class of the map with
its id wins over them. A value the game keeps for each graphics mode (a unit's `Scale` and `Icon`) reads Reforged's there, on every
machine, so a footman's `Default.Scale` is 0.8 where its unit in Classic graphics reads 1.0 (seen 12-13 for `Scale`; `Icon`
is by the data, not seen).

Seen in the game (12-13, 3.0.1.24371): the game's natives read the declared values of a unit, hero, item and ability class
and of a class derived from one, and of a flyer; `unit.Default`, `Unit.DefaultOf<T>()` and an ability's `Default.Damage[level]`
give them, and a live member (`unit.MaxLife += 50`, `Name`, `Scale`, a hero's `Strength`, an item's `Charges`) changes the
unit and its native and leaves its `Default`, and a second unit of the class, alone. Two defaults of one class are equal, and
a default of another class, of a derived class and of a plain type is not; reading the default of a class no unit of
which exists makes no unit. Not seen: the same in Reforged graphics, a hero's declared `ulev` in effect beyond the
experience above, and gold costs against a native (the game has none).

`unit.Name` reads the game's name, which is in each player's language, so reading it is error MW0002 outside
`Local.For`, also in a line printed to one player: read it inside `Local.For(player, ...)`, as the message says; setting it is fine anywhere outside `Local.For`. Reading `Name` on a
`Default` (`unit.Default.Name`, or a copy of one) is allowed, and the same on every machine; in a declared class's constructor a bare `Name` is the unit's own, so it is MW0002 and MW0012 both: write `Default.Name`. A hero's `Name` is its type's ("Paladin"). `Hero.ProperName`
("Arius the Seeker") has no declared value: it is read inside `Local.For` only, set anywhere outside it, and a hero's default has no such member.

`unit.GivenName` (since 0.38.0) is the last name the map set with `unit.Name = ...`, kept in Moonwell's own state, so it is
the same on every machine and may be read anywhere: in synced code, in a line printed to everyone and inside
`Local.For`. It is empty when the map set none (it does not read the game's own name), and a removed unit gives the
last one set. A name set only by a native call is not seen. The analyzer does not refuse it. MW0002 on `Name` is for a
read outside `Local.For`; inside `Local.For` the read is allowed (checked by the analyzer tests, not in the game).

A map porting old code, with raw ids from its data, reads a type's name and icon by id: `ObjectTypes.NameOf(id)` (the
game's `GetObjectName`) and `ObjectTypes.IconOf(id)` (`BlzGetAbilityIcon`). Both are in each player's language or
graphics mode, so reading them is error MW0002 outside `Local.For`, as `unit.Name` is. The game answers for unit,
ability and upgrade names and for unit and ability icons. It can't for a buff's or a destructable's name (a
destructable's needs an instance, `Destructable.Name`) or a buff's icon, and an item's name and icon, and an upgrade's
icon, were not seen to read. In the simulation both read what `FakeWorld.SetObjectName` and `SetIcon` were given, else
the type's declared values, and are empty for an id with neither.

`ObjectTypes.TrainsOf(id)` (since 0.36.0) gives the unit types a type trains, as its Techtree - Units Trained list holds them (a
barracks' footman, rifleman and knight, an altar's heroes), in the list's order and empty for a type that trains none. The
natives read no such list, and the runtime holds only the fields a map reads of a type's default object, so the build
writes the whole table, every standard type's and every type of the map's own (a declared class's list, else its
standard root's; World Editor's changes included), into a map whose own code calls `TrainsOf`. The same on every
machine, so it is allowed anywhere. A call from a package, which the build does not look into, in a map whose own code
never calls it throws, naming the cause. In the simulation, `ObjectTypes.RegisterTrains` stands in for the build's table.
Not checked in the game.

### What a member means

A member of a unit, hero, item or destructable is always the live value of that object, and `Default` is always what its
class declares (since 0.43.0). Where the code is written no longer changes which one a name is.

```csharp
public sealed class Champion : Human.Units.Paladin
{
    public Champion()
    {
        Default.MaxLife += 200;          // what every Champion starts with
        Default.GoldCost = 450;          // a field with no live value is on Default only
    }

    public override void OnKill(Unit killedUnit)
    {
        MaxLife += 10;                   // this Champion's, now
        var start = Default.MaxLife;     // the class's, whatever this one's is now
    }
}
```

- A member (`MaxLife`, `Mana`, `Name`, `Level`) is the live value, in a constructor too. In a declared class's
  constructor a live member is error MW0012, and the message says to write `Default.`.
- `Default` on an object is its type's declared values: `unit.Default.MaxLife`, and for a standard class every field
  (`unit.Default.GoldCost`). On the class it is `Unit.DefaultOf<Champion>()` for the twelve names a unit, hero or item has
  live, and `StandardUnit.DefaultOf<Champion>()` (`StandardHero`, `StandardItem`) for every field.
- A class sets its values on `Default` in its constructor, or in a helper that takes the fields
  (`StandardUnit.Fields`) and is called with `Default`; a set through `Default` anywhere else is error MW0054. In the game
  the constructor's lines do nothing, as before: the build writes the values into the object files.
- A field with no live value has no member of its own name: a bare `GoldCost` is error CS0103, and `unit.GoldCost` error
  CS1061.

### Migrating from 0.42.0

A map that declared its values as members of the class (`Name = "Champion"; MaxLife = MaxLife + 200;`) moves to
`Default`. `moonwell migrate objects [folder]` does it:

```
moonwell migrate objects             # lists each change: file(line): old → new; ends with 1 when anything would change
moonwell migrate objects --write     # makes the changes in place
```

It reads the project as `dotnet build` does (it restores the packages, takes the C# files and the references the project
compiles with), so the project must name `Moonwell.Objects` and may already have the 0.43.0 packages, in which the old
code no longer compiles: the command does not need it to. It finds a field by the name in the `Fields` class of the
class's standard base, not by what the name binds to. A project still on 0.42.0 works too. It changes only the text it
must: each file keeps its line endings, its encoding with or without a byte order mark, its indentation and its comments,
and a second run changes nothing. A file that does not parse is not touched, and named.

- A bare field name in a declared class's constructor, in its methods and in the helpers it calls, bare or after `this.`,
  gets `Default.` (`Mana = MaxMana` is `Default.Mana = Default.MaxMana`), as do `Set(...)`, `Describe(...)` and the list
  calls (`Abilities.Add<T>()`), also inside a lambda, and in a `nameof` (`nameof(Set)` is `nameof(Default.Set)`). A lambda that
  is the whole value of a local variable (`Action learn = () => Abilities.Add<T>();`) becomes the local function
  `void learn() => Default.Abilities.Add<T>();`, as MW0054 reports a set in a lambda even in a constructor.
- `other.MaxMana` of another object of a declared class, and `unit.GoldCost` read anywhere, become `other.Default.MaxMana`
  and `unit.Default.GoldCost`; a live member outside a constructor (`unit.MaxLife += 50` in an event) stays.
- `Level = 3` on a hero becomes `Default.Set("ulev", 3)`, as a hero's fields have no `Level`.
- `[BeyondLimits(nameof(MaxLife))]` becomes `[BeyondLimits(nameof(Fields.MaxLife))]`, and `nameof(Paladin.GoldCost)` becomes
  `nameof(Paladin.Fields.GoldCost)`.
- `Unit.Default<T>()` (and `Hero.`, `Item.`) becomes `Unit.DefaultOf<T>()`; where a field only the standard class has is read
  from it, the receiver becomes `StandardUnit` (`StandardHero`, `StandardItem`).
- A helper that sets the fields of its parameter, called only from constructors with `this`, takes `StandardUnit.Fields` in
  place of `StandardUnit` and is called with `Default`, one helper calling another included; so is the type of a field
  that holds the helper as a delegate (`Action<StandardUnit, int>` is `Action<StandardUnit.Fields, int>`).

A default compared with another (`Default == Unit.Default<T>()`) stays as it is: it is the same class's default, equal on
.NET and in the game.

What it leaves for the hand, each reported with its line and what to do: a helper it cannot change (it is called with
something other than `this`, outside a constructor or as a delegate it cannot follow: split it, or give it the fields), a
field set outside a constructor or another object's field set (it is written on `Default`, where MW0054 reports it: move the
set into the constructor, or into a helper that takes the fields), a lambda that is not a local variable's whole value but
sets a field in a constructor (MW0054 reports it: write the lambda as a local function), and a default used as a unit:
passed as one (`Take(Default)`), asked for a member it has not (`Default.Damage(...)`), or read for fields from
`Unit.Default<T>()` where the code uses it as a unit.

A map on the 0.43.0 packages that has not migrated sees these errors, each fixed by what the command does:

| Error | Where | Write |
|---|---|---|
| CS0103 `The name 'GoldCost' does not exist in the current context` | a field with no live value, bare in a constructor or a method | `Default.GoldCost` |
| MW0012 | a live name (`MaxLife`, `Name`) bare in a constructor | `Default.MaxLife` |
| CS0200 `Property or indexer 'Unit.Level' cannot be assigned to` | `Level = 3` on a unit or `unit.Level = 3` | `Default.Level = 3` (a hero: `Default.Set("ulev", 3)`) |
| CS0307 `The property 'Unit.Default' cannot be used with type arguments` | `Unit.Default<T>()` | `Unit.DefaultOf<T>()` |
| CS1061 `'StandardUnit' does not contain a definition for 'GoldCost'` | `unit.GoldCost` | `unit.Default.GoldCost`, or a helper's parameter of the `Fields` type |
| CS1061 `'UnitDefault' does not contain a definition for ...`, or CS1503 | `Default.Damage(...)`, a default passed where a unit is wanted | the live unit, or the values on `Default` |

Run the command before upgrading the packages or after; the result is the same. `moonwell build` after it says what is
left.

## Components and reactions

A reaction is a method on the thing involved: `OnDamaged`, `OnDeath` and `OnKill` on a unit, `OnCast` on an ability,
`OnPickedUp` on an item, `OnDeath` and `OnRestored` on a destructable. A component is a class that carries reactions and state, and is added to a unit, item,
destructable, player or the game: it inherits `UnitComponent`, `ItemComponent`, `DestructableComponent`,
`PlayerComponent` or `GameComponent`.

```csharp
public sealed class KillCounter : UnitComponent
{
    private int kills;

    public override void OnKill(Unit killedUnit)
    {
        kills++;
        Unit.Owner.Print("Kills: " + kills);
    }
}
```

- A type lists the components its instances start with in its constructor. `unit.Add(new KillCounter())` adds one in the
  game, and `unit.Remove<KillCounter>()` removes it (`End()` ends a component from inside). `HasEnded` is false inside
  `OnRemoved`, `OnLeave` and `OnEnd`, and true once the removal or `End()` returns. A component object is on one
  actor only: adding it to a second, applying a buff that is on a unit already, or removing a component from an actor
  it is not on is reported and refused, in a release build too. A component's `Actor` is set from `OnAdded` on: read in
  its constructor, a development build reports it.
- Reactions to the whole map (`OnGameStart`, `OnUnitCreated`, `OnUnitDamaged`, `OnUnitDied`, `OnUnitCast`,
  `OnHeroLevelUp`, `OnHeroSkillLearned`, `OnLeave`, `OnAllianceChanged`) go on a game or player component. A game
  component hears them for every unit; a player's components only for its own player's units: the unit's owner (the
  caster's for `OnUnitCast`, which runs when the spell takes effect, as `OnCast` does), for `OnUnitDamaged` the damaged
  unit's owner, then the source's, and for `OnUnitDied` the dying unit's owner, then the killer's. A reaction to every unit goes on a game component.
  `OnUnitSelected` and `OnUnitDeselected` go there too, and run for the selecting player's components ([Players](#players)),
  and so do a building's construction reactions and `OnDelivered` ([Construction, training and deliveries](#construction-training-and-deliveries))
  and `OnUnitPetChanged` ([Pets](#pets)). `OnUnitAttacked(attacker, target)`, `OnItemUsed(unit, item)`,
  `OnUnitCasting(cast)`, `OnUnitOwnerChanged(unit, previous)`, `OnHeroRevived(hero)` and `OnUnitTypeChanged(unit, previous)`
  (since 0.43.0) go there too, with the unit's
  own versions below, and so do a building's `OnTrainStarted`, `OnTrainCancelled` and `OnTrained`
  ([Construction, training and deliveries](#construction-training-and-deliveries)).
  `OnItemPickedUp(Unit, Item)`, `OnItemDropped(Unit, Item)` and `OnItemSold(Item, Unit shop, Unit buyer)` run for any
  unit and item, with or without a class of your own (a map whose items are imported objects needs no component on every
  unit): the game's components first, then the picking or dropping unit's player's; for a sale the buyer's player's, then
  the shop's when that is another player (a neutral shop's). They run after the item's and the unit's own reactions and
  their components, and a pick-up that a reaction undid (the item dropped or removed) runs none. A sale runs before the
  buyer's pick-up. Moonwell takes in a unit and an item it has not seen when one of these is wanted.
  `OnUnitCreated` runs once for each unit, when it comes into the game (one that came in before anything wanted it
  runs none; one that an `Area`'s enter or other code takes in just before its own entry arrives still runs it, once,
  when the entry arrives); a unit's own is `OnCreated`. `OnDawn` and `OnDusk` go on a game component only (see the time of day
  below), and so does `OnGameLoaded`, which runs once when a game saved with the game's own Save Game is loaded, after
  Moonwell has made the map's frames again (see Frames).
  A game or player component added while the game starts, from an `OnGameStart` or an `OnAdded` that runs then, is
  started too: it hears `OnGameStart` once in that start, after the components there, in the order added, and so does a
  component that one adds. A component added after the start, from a timer or an event, hears none: do its work in
  `OnAdded`. This holds wherever it is added from: the start goes round again, the game's new components first, then each
  player's in slot order, until no component is new, and each starts once. A component put in `Components` is added before the start and runs as any
  other.
- A hero's own reactions, `OnLevelUp(int reachedLevel)` and `OnSkillLearned(Ability learnedAbility)`, go on a hero
  class or a `UnitComponent`, where they run only for a hero. The game fires one event for a jump of several levels,
  and `OnLevelUp` runs once for each level gained, in order, while `Level` already reads the last; levels taken away
  run nothing. An ability's `OnLearned` runs first when a hero learns it or raises its level. Inside these the skill
  point is not spent yet: `SkillPoints` reads one more than after. A hero skill given in code, by `AddAbility` or a
  higher `Level`, runs them too, once for each level gained, and `RemoveAbility` runs the ability's `OnLost`, where a
  passive undoes what `OnLearned` set up. Code spends no skill point that way, and taking a skill gives none back;
  `hero.Learn<Smite>()` (or `Learn(id)`) is what spends one, as a click on the learn button does (`SelectHeroSkill`): the
  skill is added at level 1 or goes up one level, the reactions above run inside the call, and the answer is true when
  the skill's level went up, false for no skill point, a skill the hero cannot learn or one at its last level.
- A unit's own reactions to what happens to it, each on the unit's class, then its components, then the game's
  components, then the players' (the unit's player; for an attack the attacker's, then the attacked unit's):
  `OnAttacking(Unit target)` when it starts an attack, and `OnAttacked(Unit attacker)` when another unit starts one on
  it, both from the game's attacked event, which comes at the start of the attack, before the damage; the map's
  `OnUnitAttacked(attacker, target)` runs after both. `OnItemUsed(Item item)` when it uses an item, and the map's
  `OnItemUsed(unit, item)`; a powerup used up on pick-up is a pick-up, not a use. `OnCasting(Cast cast)` when it starts
  to cast, for every ability with or without a class, after the ability's own `OnCasting`; a cast that `OnCasting`
  refuses runs none, nor does a dummy's. The map's is `OnUnitCasting(cast)`. `OnCastEnded(Cast cast)` when a cast ends
  (the game's end-of-cast event: stopped, finished, or cut short by a stun or a death), for every ability with or
  without a class, before the cast itself ends, so `cast.TookEffect` and `cast.RanToEnd` say how it went; the map's is
  `OnUnitCastEnded(cast)`. A cast that the caster's next cast already ended runs it once, not twice. `OnOwnerChanged(Player previous)` when it
  changes hands, by `Owner`, `SetOwner`, a native, a charm or a possession, inside the change with `Owner` already the
  new player; the map's `OnUnitOwnerChanged(unit, previous)` runs for the new owner's components, then the previous
  owner's. Giving a unit to the player that has it runs none. A hero's `OnRevived()` runs when its revive finishes,
  at an altar or by `Revive`, with the hero alive; the map's is `OnHeroRevived(hero)`. The game fires no revive event when
  an Ankh of Reincarnation brings a hero back, so Moonwell infers it: when a hero uses an Ankh (the game's item-use
  event, which it does fire, at the moment of the kill) and is then seen dead and alive again within 12 s (it looks
  every quarter second), the same reactions run, once; the game's own revive event ends the look. What was seen is the
  Ankh's item use and the hero back at about 500 life within 6 s; the look itself, and that the hero reads dead in
  between, are inferred. A hero that reincarnates by its own ability (the Tauren Chieftain's) is not heard. A map listens for each of these only when its code writes the reaction.
- A reaction is a method the class overrides: one written without `override`, or with `new`, never runs, and is error
  MW0041, as is a method named like a reaction (`On...`) with other parameters. Moonwell calls a reaction: a call to one
  runs it with no event behind it and is error MW0047, except `base.OnDeath(killerUnit)` inside its own override. What a
  reaction shares with other code goes in a method of its own.
- A reaction's parameters say the role: `OnPickedUp(Unit carrierUnit)`, `OnUnitDied(Unit dyingUnit, Unit? killerUnit)`,
  `OnKill(Unit killedUnit)`. The killer is null when no unit's damage killed: `Kill()` or `Life = 0` from code, timed
  life running out, or a unit's own damage.
- An event runs the type's reaction first, then its components' in the order added, then the game's, then those of
  the players whose units it involves (above). A reaction that fails is reported, and the others still run.
- An event the game fires inside a call a reaction makes runs its reactions inside that call: `next.Kill()` in an
  `OnDeath` runs the other unit's `OnDeath` before it returns. The game stops running events nested too deep, with no
  error: past 98 in a plain Lua map, and sooner in C#, where each `try` takes some of that room. Events nested more
  than 20 deep are reported once for the chain, with the reaction the newest one runs (`game events nested more than
  20 deep, ... at OnDeath for Bomb`), in a release build too; they still run. A chain that long starts its next step
  from a timer, which runs a moment later with nothing nested: `Game.Instance.After(0f, () => next.Kill())`.
- A buff is a class that inherits `Buff`, or a standard buff to show its icon. `Duration` and `Tick` set its time,
  `OnApply`, `OnTick` and `OnExpire` are its reactions, and `unit.Apply(new Burn())` puts it on a unit. A second
  apply of its class refreshes the one there, unless its `Stacking` says otherwise: that one lasts the new apply's
  `Duration` from then on, and keeps its other values and what it has counted. `Stacking.Strongest` keeps one buff whose
  `Strength` (set in the constructor) is the strongest of its applies still on: `OnApply` runs again whenever that
  changes, up or down, so a stronger aura takes over at once and a weaker one takes over again with no gap when it
  leaves. A buff class's own member named `Strength` hides it.
- A buff class marks itself in its constructor, as it sets `Stacking`: `IsHarmful = true` for a buff that hurts the
  unit it is on, and `IsCrowdControl = true` for a stun, a slow, a root or a silence. A crowd control buff reads
  harmful too. A `BuffRow` can show only the harmful buffs or only the others.
- `Stat.CrowdControlReduction`, in percent points from 0 to 100, shortens a crowd control buff on the unit that has
  it. A buff put on by `Apply` lasts that percent shorter, worked out when its time starts: at its first apply, at a
  refresh (the reduction then) and at each apply of a `Stacking.Strongest` buff, for the time of that apply. `Duration`
  stays what the class set and `Remaining` tells the shortened time; a buff with no `Duration` stays until removed, and
  at 100 a buff ends at once. A crowd control buff a spell lists is taken off early, as `Remove<T>()` takes it off, at
  the spell's duration (the hero duration for a hero, the normal one for another unit, at the level of the spell that
  gave it) shortened the same way, and the time starts again each time it is given again. When that duration cannot be
  known (the buff has no `Source`, which has lost the ability, or the spell has no duration, as an aura's) the game ends
  it as before.
- The game's dispels (Dispel Magic, Abolish Magic, Purge) and spell immunity do not reach a buff put on by `Apply`: it
  goes on and its icon stays, on a spell-immune unit too. A dispel of the map's own removes it, with `unit.Remove<Burn>()`, which takes
  the first of a class, whoever added it.
- `unit.HasGameBuff(id)` asks the game whether the unit has a buff of its own by the buff's id, with no class of the map
  for it: `unit.HasGameBuff(ObjectTypes.FourCC("Bclf"))`. It is false once the unit is gone.
- `unit.HasGameBuffs(...)` asks whether `CountGameBuffs(...)` with the same filters is above 0: `unit.HasGameBuffs(positive: false)`
  is whether any harmful buff is on, and `HasGameBuffs(negative: false, magic: true)` whether a positive magic buff is, the
  ones `RemoveGameBuffs(negative: false, magic: true)` dispels.
- `unit.RemoveGameBuffs(...)` and `unit.CountGameBuffs(...)` take the game's own filters as named arguments (`positive`,
  `negative`, `magic`, `physical`, `timedLife`, `aura`, `autoDispel`: the seven of `UnitRemoveBuffsEx` and
  `UnitCountBuffsEx`, in that order). `positive` and `negative` (both true by default) say the polarities; with both
  false nothing is removed, while a count takes both. `magic`, `physical` and `autoDispel` narrow to buffs of that kind,
  so `magic` and `physical` together match nothing, and with neither every buff is taken, a stun or Frost Armor's slow,
  which are neither, included. `aura` and `timedLife` add the auras' buffs and a summon's timed life (removing it kills
  the summon); the timed life of `UnitApplyTimedLife` with `'BTLF'` is not reached. A dispel of a positive magic buff
  only reads `unit.RemoveGameBuffs(negative: false, magic: true)`. They reach the game's buffs only, not one put on by
  `Apply`. A test says a buff's kind with the flags of `GameBuffs.Give` (negative and magic unless given). A gone unit
  counts 0 and takes no removal.
- A buff class a spell lists (`Default.Buffs.Set<Frozen>()` in an ability class, or a `[Replaces]` class of a standard buff)
  runs its code when the game puts its buff on, from a spell, an aura or an attack. Moonwell sees it in the same instant
  after a hit, a cast or an aura, and within a second otherwise; its `Source` is the caster, the attacker or the
  strongest aura holder in reach, and its `Level` that ability's level (null and 0 when nothing matched). A second cast,
  a hit or a stronger aura gives it again: the new `Source` and `Level`, and `OnApply` again. The game decides when it
  ends (the spell's duration, a dispel, death), and `Remove<Frozen>()` takes the game's buff off too, which ends its slow
  or stun. Such a class is not applied with `Apply`, does not set `Duration`, `Stacking` or `EndsOnDeath`, and has a
  constructor with no parameters (error MW0051); for the same effect from code, write a second class that shares the
  code through a base class.
- A component or buff belongs to the actor it is added to, whoever added it: it ends when it is removed or that actor
  ends. Held by a scope, it also ends when that scope ends: `unit.Add(new Haste(), heldBy: Item.Carry)`,
  `pair.Other.Apply(new Chilled(), Holder, heldBy: pair)`. A buff given again from another holder joins the one there,
  as its `Stacking` says, and ends with its last holder or at its `Duration`, whichever comes first; one given with no
  holder stays after its holders let go. A component is never joined, so two holders give two. A holder that has
  ended adds nothing, and a player as the holder is error MW0043.
- `Remove<T>()` takes the first component of the class, whoever added it, so an item that removes its gift in
  `OnDropped` or `OnUnequipped` takes another item's when two give the same class: warning MW0055. Give it with
  `heldBy: Item.Carry` instead, and it ends with this item's carry.
- Game work starts in a reaction. Top-level code and static fields make nothing in the game.

**Scopes.** What code makes belongs to the scope named where it is made, and ends when that scope ends: the game, a
unit, item or destructable, a component, a buff, an ability, a cast, an area, an interaction or its pair, or a gizmo.
Timers are made on their scope: inside a class, `After(2f, Puff)` and `Every(1f, Pulse)` are the class's own;
elsewhere the line names it, as `cast.Every(0.5f, Pulse)` or `Game.Instance.After(30f, Respawn)`. `Create`, `Fire`,
`Wall.Create` and `Interact` take the scope as an argument. Nothing has a default, so a static helper is given one. A
player is a scope too, but it lasts the whole game, and one where a scope goes is most often meant as the owner
(`Gizmo.Create(gizmo, x, y, scope, owner)`), so it is error MW0043: write `Game.Instance`, or pass it as the owner. A
map's classes cannot inherit `Scope` itself, or `Scoped`, `Actor`, `Widget` or `MapComponent`: a scope the map ends
itself is a game component, as `var round = Game.Instance.Add(new Round());` and later `round.End();`.

```csharp
public sealed class Respawns : UnitComponent
{
    public override void OnDeath(Unit? killerUnit)
    {
        Game.Instance.After(30f, Respawn); // the game's: runs even if the corpse goes first
        After(2f, Puff);                   // the component's: ends when the corpse goes
    }
}

static void Smoke(Scope scope, Unit unit) // a helper is told whose
{
    scope.Every(1f, () => Puff(unit));
}
```

- An ability's scope lasts as long as the caster is in the game, so what its `OnCast` makes there runs after the spell
  has ended; work that should stop with a channel is made on the cast: `cast.Every(0.5f, Pulse)`. On a spell with no
  channel a cast lasts only as long as the spell's animation, or no time at all.
- Death is not an end: a unit and its components last until the corpse goes, which can be at once (exploded or raised),
  so a respawn timer is made on the game.
- `After(0, action)` inside a timer runs in the same instant, as the game's own 0 s timer does. More than 10000 timer
  runs in one instant (a timer that keeps starting itself, say) are reported, and the rest wait 1/32 s. `Every` needs
  seconds above 0: 0 or less is reported, and that timer never runs.
- Timers due in the same instant run by due time, then in the order they were started, as the game's do: an `After` or
  `Every` is started when it is made, and a repeating timer keeps the place of its start at every run. A repeating timer
  is moved on to its next run before its action runs, as the game's periodic timer is (its due time is its start plus a
  whole number of intervals, so it does not drift), so `Remaining` inside its run is the time to the next one. So an
  `Every(1f, ...)` made first runs at 2 s before an `After(2f, ...)` made after it, and before an `After(1f, ...)` made
  at 1 s, by a wait or by the Every's own run. Timers due within the same millisecond count as the same
  instant. The two exceptions are Moonwell's own: a buff's expiry runs after the other timers due in its millisecond, so
  the buff's last tick comes first. Stopping a repeating timer with `End` inside its own action works, and it does not
  run again. The same order holds in a simulation.
- Inside a timer's action `Game.Time` is never less than the time the timer was due, so a check against the time it
  waited for (`lockEnd - Game.Time > 0`) is false there. The scheduler runs the timers due within 0.001 s of its wake in
  one go, and a timer due a little after the wake would otherwise read an earlier time; a timer made inside the action
  starts from that time. A read outside a timer's action is the game's own time.
- A development build reports a timer its scope ended in the instant it was made, before it ran: its line named a scope
  on its way out, as `After` in a missile's `OnImpact` does when a `Stop` ends the missile. Two game events in one frame
  can trip it when the line was right: a buff whose `OnApply` makes a timer, applied by a hit that kills, or a channel
  stopped in the frame it began. A halt or a step of the debug mode in between does not.

**Ticks** (since 0.40.0). `Ticks` runs many small systems on one timer of the game's, in a fixed order, so a map with
dozens of per-frame jobs pays for one timer and plays the same every time. `Ticks.Create(scope, perSecond: 30)` makes it
in a scope, and it ends with the scope. In the game it ran 1,800 ticks in 60 s of `Game.Time` at 30 a second, with no drift (seen 12-11); longer games are not checked.

- `Add(system, every: n, offset: k, name: "...")` runs the system at every n-th master tick, in the ticks whose number
  (from 0) leaves k when divided by n. `AddRate(system, perSecond)` says the same as a rate that divides the master's (10
  a second on a 30 a second master is every 3rd tick); a rate that does not divide it throws `ArgumentException`.
- Without an offset the systems of one cadence are spread over its cycle in the order they were added: the first at 0,
  the next at 1, and round again. Five systems every 3 ticks sit at 0, 1, 2, 0, 1. An explicit offset counts as one of
  them, so give it first, or spread them yourself.
- A tick runs the commands first, then the systems in the order they were added. `Post(command)` queues a command from a
  chat line, a click or another system. It runs at the start of the next tick, in the order posted. A command a command
  posts waits one more tick.
- A system added in a tick, by a command or by a system, first runs in the next one. `system.Remove()` inside a tick takes effect after the tick: a
  system later in the order still runs once more in it. A scope that ends inside a tick stops the rest of that tick.
- A command or system that throws is reported as `Ticks.Command` or `Ticks.<name>`, and the others still run. The one that
  threw runs again at its next turn.
- `ticks.Tick` is the number of the tick running. `ticks.Step(n)` runs n ticks at once with no timer and no game time:
  a test plays a system with `Step`, or moves time with `world.Advance(1f)` (30 ticks). The two share the count.

There is no event bus: use C# events (`public event Action<Unit>? Died;`), which Moonwell compiles to Lua. There is no
new random: `new Dice(seed)` is a generator of its own that gives the same numbers on every machine, in the game and in
.NET (see Random numbers). Pools of units are `[Pooled]`; for other objects keep a `Stack<T>` of your own.

```csharp
var ticks = Ticks.Create(Game.Instance);            // 30 a second
ticks.Add(MoveCreeps);                                // every tick
ticks.AddRate(AcquireTargets, 10, name: "Targeting"); // 10 a second, every 3rd tick
ticks.AddRate(RefreshTowerA, 10);                     // offset 1: not the tick of AcquireTargets
ticks.AddRate(RefreshTowerB, 10);                     // offset 2
ticks.AddRate(UpdateHud, 5);                          // 5 a second, every 6th tick

// A chat line or a click only posts; the change runs at the start of the next tick.
Game.Instance.Command("build", (player, rest) => ticks.Post(() => Build(player, rest)));
```

`Game.Time` is the seconds since the game started, on the timers' clock. `Game.TimeOfDay` is the hour of the game's
day, read and set: `6.5f` is 6:30, and a time past the day's 24 hours wraps (`26f` is 2:00). `Game.IsDay` is true from
dawn (6:00) up to dusk (18:00). `Game.DaySpeed` is 1 for an hour every 20 s, 2 for twice as fast, 0 to stop and below 0
to run backward; `Game.DayStopped = true` stops the day and keeps its speed for when it goes on. A map whose gameplay
constants change dawn, dusk or the day's hours gets its own, but the game reads no time past 24, and the build warns of a
longer day. The debug mode halts `Game.Time` but not the day.

A game component's `OnDawn` runs when `Game.IsDay` turns true, and `OnDusk` when it turns false: within 0.25 s after
the time passes the hour (Moonwell checks four times a second, on the timers' clock), and at once when `Game.TimeOfDay`
is set across it. A time set within the day, or over a whole night (17:00 to 7:00), runs neither, as it is day before
and after. Running backward, passing dusk is the dawn and passing dawn the dusk.

```csharp
public sealed class Torches : GameComponent
{
    public override void OnDusk() => Game.Print("Light the torches.");
    public override void OnDawn() => Game.Print("Put them out.");
}
```

`RealTime.Now` is the real-world date and time, in UTC and the same on every machine, so any code can use it:
`if (RealTime.Now.Month == 12)`. It is the first person's clock, shared while the map loads (the game's start waits for
it), and the game time since, so a long pause makes it run behind the wall clock; after a game saved with the game's
own Save Game is loaded, it is shared again. `RealTime.LocalNow` is this machine's clock in its own time zone, read
inside `Local.For`, to show a player their own time. A `RealTime` has `Year`, `Month`, `Day`, `Hour`, `Minute`,
`Second`, `DayOfWeek` and `Seconds` (since 1970), `AddDays` and the like, compares with `<` and `==`, and writes itself
as "2026-11-03 14:05". It lasts to January 2038, as the game's own clock does. .NET's `DateTime` and `TimeSpan` fail in
the game, whose integers are 32 bits, and are MW0030.

## Units, heroes and items

A unit's members read and change the game's. Once the game has removed a unit, item or destructable they give the last
value read or set, and setting does nothing. A member never read or set while it was in the game gives 0 then, as in
`OnLeave` after the game removed it, and a development build reports that read: read it into a variable while the unit
is in the game, and use that. Where a unit died is kept as its `X` and `Y` when a death reaction (`OnDeath`, `OnKill`,
`OnUnitDied`) sees the death, so a timer started there can read them after the corpse is gone. In the
quarter second before Moonwell notices a removal, a read that gives 0 on a removed unit keeps the last value too. A read is safe in
`Local.For`, a change is not.

A map that calls the game's unit field natives itself (`Natives.BlzGetUnitIntegerField` and the Real, Boolean and String
ones, the setters, and `BlzGetUnitWeapon*Field`) must give each unit only a field its kind has. A field the unit's kind
lacks (a hero's attribute fields on a unit that is not a hero) crashes the game to the desktop, and `pcall` does not
catch it, so check the kind first (`Natives.IsHeroUnitId`, `Natives.IsUnitType(u, Natives.UNIT_TYPE_STRUCTURE)`). The
members here read only fields every unit, hero and building has.

| Unit | |
|---|---|
| `Life`, `MaxLife`, `Mana`, `MaxMana` | read and set; a `Life` of 0.405 or less kills, above the most it clamps; the most are whole numbers |
| `MoveSpeed` | read and set; the game's speed now, with what Moonwell's [stats](#the-games-stats-and-owning-one) put on it, held to the map's least and most speed (150 to 400 under standard gameplay constants, configurable in map constants and in tests via `sim.World.MinMoveSpeed` and `sim.World.MaxMoveSpeed`); 0 once the unit is gone; in a declared class's constructor it is error MW0012, set `Default.Speed` |
| `Owner` | read and set; the player the unit belongs to; setting gives the unit the new owner's colour |
| `X`, `Y` | read; `MoveTo(x, y)` through the game's pathing, `PlaceAt(x, y)` with none, not even the map's edge |
| `Facing` | read and set (the unit turns over time, [as its type's fields say](#turning), so a read at once gives the old one); `FaceNow(degrees)` turns at once, a walking unit turns back |
| `Level` | read; a hero's hero level; a unit's level is declared with `Default.Level` in its class's constructor |
| `IsAlive`, `Kill()` | whether it lives; kills it, with `OnDeath` run |
| `Kill(explode)`, `Explodes` | `Kill(true)` sets `Explodes` and then kills, as `ExplodeUnitBJ` does. `Explodes` sets whether the unit bursts apart as it dies (`SetUnitExploded`), say at training. The game can't be asked, so it reads what the map last set, false until then. It changes only the death of a unit that leaves a corpse: one that leaves none (a Water Elemental, a Flying Machine, a Wisp) goes when its death time ends either way. Once the unit is gone it reads the last value and setting does nothing |
| `IsIllusion` | an illusion (Mirror Image, a Wand of Illusion) has its hero's type but is a plain unit, not the hero's class: no starting components, no `OnCreated`; map-wide reactions still see it |
| `IsStructure`, `IsWorker`, `IsTownHall`, `IsSummoned` | read; the kinds the game gives the unit's type (a building; a classification of worker, town hall or summoned); a unit summoned in play (`Summon`, a timed life) is summoned too. `IsMechanical`, `IsUndead`, `IsAncient`, `IsGiant`, `IsTauren` and `IsSuicidal` read the other classifications. A hero is `unit is Hero` |
| `FoodUsed`, `LiveAttackCooldown`, `AcquireRange`, `IsRanged`, `IsMelee`, `AttacksGround`, `AttacksAir` | read from the game now: `IsMelee` is the melee attacker kind (UNIT_TYPE_MELEE_ATTACKER), `AttacksGround` and `AttacksAir` the kinds for an attack that reaches ground or air (UNIT_TYPE_ATTACKS_GROUND, UNIT_TYPE_ATTACKS_FLYING); the food the unit uses; the seconds between its first weapon's attacks, which attack speed bonuses do not shorten; how far it looks for an enemy when idle (`AcquireRange` is also set, [below](#weapons)); whether it attacks from range. A standard class's `AttackCooldown` and `AcquisitionRange` are its type's, as an ability's `Cooldown` stands beside its `LiveCooldown`. The attack range is `Get(Stat.AttackRange)` |
| `IsSpellImmune`, `LiveCollisionSize`, `IsSelectable` | read from the game now: spell immunity (`UNIT_TYPE_MAGIC_IMMUNE`: Spell Immunity, Avatar, a Serpent Ward), the size of the collision circle (`BlzGetUnitCollisionSize`, 31 on a footman; a standard class's `CollisionSize` is its type's, as `AttackCooldown` stands beside `LiveAttackCooldown`), and whether a player can select it (`BlzIsUnitSelectable`; what it reads for a Locust or hidden unit is not checked in the game). All false or 0 once the unit is gone |
| `Serial` | the number Moonwell gave the unit as it took it in: 1 for the first, 2 for the next, never given twice in a game and the same on every machine, kept after the unit is gone; for ordering and keys where a handle will not do |
| `RallyUnit` | the unit a building's rally point is set on (`GetUnitRallyUnit`); null when it is on the ground, not set, or the unit has gone. Set it with `OrderOn(Orders.SetRally, target)`. Not for `Local.For` |
| `IsUnderConstruction` | whether a building is being built, from the game's construction events: true from the start of the construction until it finishes or is cancelled. The game has no read for it, so Moonwell starts listening for the events at the first read (as a construction reaction does) and a building begun before that reads false until it finishes. Not for `Local.For`; a direct read is not checked in the game |
| `AddKind(kind)`, `RemoveKind(kind)` | add or take off a classification (`UnitAddType`, `UnitRemoveType`), as `UnitKind.Summoned` for a summon; a timed life's effect on a removed kind is not checked in the game |
| `Replace(typeId, scope, state)`, `Replace<T>(scope, state)` | puts a unit of another type in this one's place as `ReplaceUnitBJ` does: a new unit for the same owner, place and facing; life and mana by `ReplaceState` (`Relative`, the same share of the most, is the default; `Absolute`, `Defaults`, `Maximum`); a mine's gold, and for two heroes the experience (no effect) and the items, in slot order, go across; the old unit is removed. Returns the new unit, or null when this one is gone. Abilities, damage, armor and move speed are the new type's (seen 12-06). The blighted gold mine special case and a hidden old unit (the BJ kills it first) are not made or checked |
| `Unit.Preload(typeId)`, `Unit.Preload<T>()` | has the game load a unit type by making a unit of it at (0, 0) for Neutral Passive and removing it in the same instant; Moonwell takes none of it in, so no `OnCreated` or `OnUnitCreated` runs. False when the game makes none. Do it while the map loads. That it shortens the first real unit's creation is not checked in the game |
| `Resources` | read and set; the gold a gold mine holds; a mine made in play starts with its Gold Mine ability's Max Gold |
| `CanCast<StormBolt>()`, `CanCast(id)` | whether the unit could cast the ability now: it has it, it is not disabled with `Disable`, its cooldown is over and its mana is at least the cost, all read from the game; a stun, a silence and the range to a target are not asked |
| `CanAttack(target)` | whether an attack ordered at the target would start, as the game decides it: an enabled weapon's Targets Allowed takes the kind the target is targeted as (ground, air, a structure, a ward), invulnerable or not, a hero, a machine, a sapper, an ancient, each read live. An ordered attack takes a unit of any owner, the unit's own too, whatever the list names, and never a corpse. An ethereal unit attacks nothing, an ethereal target takes only a magic attack, and a spell-immune one any but a magic attack. False for a unit with no attack and for itself; range, sight and a stun are not asked |
| `IsHidden`, `IsInvulnerable` | read and set; `IsHidden` is `ShowUnit` (a hidden unit is not drawn or selectable and blocks no unit; region events do not fire for hiding or showing, and a unit in a transport stays aboard; Moonwell's speech, pushes and interactions skip it), `IsInvulnerable` is `SetUnitInvulnerable` (`Kill()` and `Life` still kill) |
| `HasCollision` | read and set, true unless set: `SetUnitPathing`. The game has no read for it, so the unit's object keeps the last value set; a unit taken from a pool has it on again |
| `IsFlying`, `IsGround` | read from the game now: `IsUnitType` flying and ground |
| `LiveDefenseType` | the unit's defense type as a `DefenseType`, read from the game now and set for good (`UNIT_IF_DEFENSE_TYPE`), not for one hit as a damage reaction's `hit.DefenseType` is; a standard class's `DefenseType` is its type's, as its `AttackCooldown` stands beside `LiveAttackCooldown` |
| `LiveArmor` | the unit's armor as the game reads it now (`BlzGetUnitArmor`), items, auras and stats included, and set as the unit's own base armor (`BlzSetUnitArmor`); a standard class's `Armor` is its type's. See [the game's stats](#the-games-stats-and-owning-one) for how it sits with `Stat.Armor`; in a simulation it reads the armor the world gives the unit |
| `Bounty`, `LumberBounty` | read: what the unit awards for its death as the game holds it now, each a value with `Base`, `Dice` and `Sides` (the award is the base plus that many dice of that many sides); 0 once the unit is gone. In a simulation they read the unit type's object data on .NET, else 0 |
| `ResetCooldowns()` | ends the cooldown of every ability the unit has, and of its items' (`UnitResetCooldown`); the game leaves 0.01 s on an ability that was cooling (seen 11-21) |
| `Expire(seconds)` | the game's timed life and its bar (`UnitApplyTimedLife`, `BTLF`) on any unit, as a summon has: when it runs out the unit dies with no killer, so `OnDeath` and the death reactions run. The unit reads `IsSummoned` from then on; a second call does not restart the time, as the unit dies at the earlier of the two ends; 0 or less does nothing |
| `IsPaused`, `Scale`, `FlyHeight` | read and set; a paused unit takes no orders but still animates; `Scale` reads its type's scale until set; `FlyHeight` also lifts a ground unit |
| `Name` | read inside `Local.For` only (each player's language), set anywhere outside it |
| `GivenName` | the last name the map set, empty when none; the same on every machine, read anywhere (since 0.38.0) |
| `Icon` | its type's icon path, read inside `Local.For` only, as the game picks a type's icon by each player's graphics mode (the game's Phoenix names one icon for Reforged and another for the other modes); declared with `Default.Icon` in its class's constructor, as the game has no icon per unit |
| `Tint(red, green, blue, alpha)` | colours the model, each value clamped to 0-255; an alpha of 0 makes the unit's portrait black too, where a `Scale` of 0.01 hides the model and keeps the portrait |
| `SetTeamColor(PlayerColor.Blue)` | draws the model's team-coloured parts in that colour, whoever owns the unit; nothing to read back; a new `Owner`, or a set of the owner's `Color`, gives it that player's colour again |
| `PlayAnimation(name)`, `QueueAnimation(name)` | as an effect's ([below](#special-effects)); it plays once, then an idle unit stands; a walking unit keeps walking and only stutters; a name the model lacks plays its stand, and a name picks no variant (`"attack 2"` is any attack) |
| `PlayAnimation(index)` | by the animation's index in the model, from 0: the one way to pick a variant; indices differ between models |
| `AnimationSpeed` | read and set, 1 unless set; 0.5 plays at half speed, 0 holds the unit still mid-animation |
| `AddAnimationTag(tag)`, `RemoveAnimationTag(tag)` | `AnimationTag.Defend`, `Alternate`, `Gold`, `Lumber`, `Work`, or any tag the game takes (`"upgrade first"`): the unit's animations play with it until it is removed |
| `Order(order)`, `OrderAt(order, x, y)`, `OrderOn(order, target)`, `Stop()` | orders by the game's order string, `Orders.Move` and the other constants, or a spell's (`"holybolt"`). In the game, `OrderAt("smart", ...)` / `OrderAt(Orders.Smart, ...)` can return false even though the unit takes the order, while a simulation returns true |
| `Order(id)`, `OrderAt(id, x, y)`, `OrderOn(id, target)` | the same by the game's order id (`unit.OrderOn(852004, item)` moves a carried item to slot 3), for an order that has no order string. `Orders.NameOf(id)` gives the string of an id that has one, "" when the game has none |
| `Queue(order)`, `QueueAt(order, x, y)`, `QueueOn(order, target)`, each also by id | queue an order (`BlzQueue...OrderById`), giving the game's answer; false, with no call to the game, once the unit or the target is gone, and for an order string the game has no id for (the game's calls take ids only). **From code the game puts it in front**, not behind as a Shift-click does: it starts at once, and the order the unit was on comes back after it, each with its order event. To walk points 1, 2 and 3: `OrderAt` 3, then `QueueAt` 2, then 1. A queued attack on a living unit drops the orders behind it; an attack queued on a dead unit goes to its place. The order that comes back runs `OnOrdered` again (the game fires its event), and counts as given by code when it was, so full control does not take it for a player's |
| `ClearOrders(queuedOnly = false)` | clears the unit's orders (`BlzUnitClearOrders`), with no order event: `ClearOrders(true)` those waiting only, the order it carries out going on; `ClearOrders()` that one too. Nothing once the unit is gone |
| `Build<T>(x, y)`, `Train<T>()`, each also by type id | order a worker to build and a building to train, giving the game's answer: no for a place where the building can't stand, a type it can't build or train, and, for a training, too little gold or a queue of seven. A build with too little gold is answered yes, but the worker doesn't go: its `CurrentOrder` reads "" just after. Each `Train` is one more unit |
| `UseItem(item)`, `UseItemAt(item, x, y)`, `UseItemOn(item, target)` | use an item the unit carries, as a click on it does, giving the game's answer; false once the unit, the item or the target is gone |
| `CurrentOrder`, `LastOrder`, `Reissue()` | the name of what the game says the unit does now, "" when idle, a building's id (`"hhou"`) while a worker goes to lay it down; the last order worth giving again (below); gives it again |
| `InventorySize`, `ItemIn(slot)`, `Give(item)`, `Give(item, slot)`, `Drop(item)` | the inventory, slots from 0; `Give` and `Drop` run the pick-up and drop reactions inside the call; `Give` answers false, with no reaction, for a full inventory; giving an item the unit holds runs a drop and then a pick-up, but giving it into a slot only moves it, swapping with the item there |
| `AddAbility<T>()`, `RemoveAbility<T>()`, `HasAbility<T>()` | give an ability at level 1, kept through a morph (`AddAbility<T>(permanent: false)` leaves it unkept, and a morph takes it away), and return its object; take one, its type's own too; whether the unit has it, a carried item's included. Each takes an id too |
| `CastOn<T>(target, scope)`, `CastAt<T>(x, y, scope)` | cast a real spell for the unit through a hidden dummy ([below](#casting-real-spells)) |

`unit.AddAbility<Smite>().Level = 3` gives an ability and sets its level. A level the ability doesn't have is kept
between 1 and its last, as the game does, and a level set on an ability the unit lacks does nothing; a development
build reports both. `ability.LiveLevelCount` is how many levels the ability has on the unit, read from the game (0 when
the unit lacks it), so `ability.Level = ability.LiveLevelCount` is the last level; a declared ability's `LevelCount` is
its type's. Removing an ability ends a cast of it that is running, and adding it back clears its cooldown.
`ability.Disable()` greys the ability's button and stops it being cast until `Enable()` (`BlzUnitDisableAbility`);
`Disable(hideButton: true)` hides the button too, and `ability.Disabled` reads what was last set, as the game has no
getter. `Ability.SetButtonPosition(abilityId, column, row)` (or `SetButtonPosition<T>(column, row)`) moves the ability's button
on the command card for every unit that has it (`BlzSetAbilityPosX` and `PosY`), and `ability.ButtonColumn` and `ButtonRow`
read it; whether a button already on a card moves at once, and whether the change shows on every machine or must be made
inside `Local.For` for one player, are not checked in the game. Nothing of the ability is lost while it is disabled, and `CanCast` reads false. The game forgets the disable when
the ability leaves the unit (seen 12-09): `RemoveAbility` sets `Disabled` back to false, but a native that takes the ability
away leaves it reading true. In a simulation `LiveLevelCount` reads the count the world was
given (`SetLevelCount`), else the level the ability has, and a disabled spell is not played.

`OnOrdered(Order order)` on a unit's class and its components, and `OnUnitOrdered(Order order)` on game and player
components, hear each order a player or code gives (code's inside the call), before the unit carries it out:

```csharp
public sealed class Border : GameComponent
{
    public override void OnUnitOrdered(Order order)
    {
        // No walking past x 2000: a right-click is Orders.Smart.
        if (order.Kind == OrderKind.Place && order.X > 2000f && (order.Name == Orders.Move || order.Name == Orders.Smart))
        {
            order.Cancel();
        }
    }
}
```

- `order.Cancel()` refuses it: the unit carries on with the order it was carrying out, which Moonwell gives back, or stops
  when it had none (after a stop or a build), and the order's other reactions still run and read `IsCancelled`. An order
  given in a reaction replaces the one heard; a stop given there holds too, as Moonwell repeats it a moment later. A
  refused Shift-queued order ends the queue, as the game can't skip one.
- `order.Kind` is `None`, `Place` or `Target`; a target order's `X` and `Y` are its target's place, and one with
  neither the unit's. The game's own orders run nothing: the stunned order, and the order a stun's end gives back.
  Undefend (`order.Name` is `"undefend"`, id 852056) is heard when the unit stays, alive, not paused and not in a
  transport, as when a player ends its Defend. The game gives it too just before a death, when a unit is removed, when a
  pause begins and when a unit is loaded; those run nothing. The end of a pause made through `Unit.Paused` is not heard
  either: the game gives that undefend about 0.01 s later (seen 12-09), when the unit reads as it does for a player's,
  so Moonwell drops an undefend within 0.05 s of its own un-pause (a player's undefend that close to one is lost too). A
  raw `PauseUnit` in map code, bypassing Moonwell, can't be tracked, and its undefend is heard. A unit given to another player also gets it, after
  its owner change, and that one is heard.
- `LastOrder` keeps the last three orders worth giving again (moves, attacks, right-clicks, patrols, holding position,
  spells; not stops, toggles or items), each reaching the one before with `Previous`; an order that repeats the last
  takes its place. `Reissue()` gives the last again, after a knockback say; a spell already cast is not cast again. A
  map listens for orders only when its code writes an order reaction or reads `LastOrder` or `Reissue`; a
  [fast simulation](#fast-simulation) always does.

| Hero (a unit the game makes as a hero) | |
|---|---|
| `Experience` | read and set; a higher value gives the levels that come with it, a lower one keeps the level |
| `AddExperience(amount)` | adds, or takes with a negative amount, as `Experience` does; `showEffect:` turns the effect off |
| `SetLevel(level)`, `LevelUp()`, `Revive(x, y)` | `showEffect:` turns the effect off; a lower level takes levels away; `LevelUp` gives one level, none at the top |
| `ExperienceToNextLevel`, `LevelProgress` | read; what the next level still needs, and how far through the level from 0 to 100; 0 and 100 at the top level |
| `Strength`, `Agility`, `Intelligence` | the base, read and set |
| `StrengthWithBonus`, `AgilityWithBonus`, `IntelligenceWithBonus` | with items and auras, read |
| `StrengthBonus`, `AgilityBonus`, `IntelligenceBonus` | what items and auras add alone, read |
| `SkillPoints` | read and set |
| `ProperName` | read inside `Local.For` only, set anywhere outside it |

The experience each level needs, and the top level, come from the map's gameplay constants (`war3mapMisc.txt` in the
map or its assets, as for a hero's life above), else the standard ones: 200 for level 2, then 100 more per level, up
to 5400 for level 10. The build gives the map's own to the runtime.

| Item | |
|---|---|
| `Charges`, `Owner` | read and set; 0 charges leaves the item in place; `Owner` is the player the item belongs to: each pick-up makes it the carrier's player, and a drop leaves it |
| `Name` | its type's name until set; read inside `Local.For` only (each player's language), set anywhere outside it: it renames this item only; the name every item of the class starts with is `Default.Name`, set in its class's constructor |
| `Item.InRange(x, y, radius)`, `Item.InRect(left, bottom, right, top)` | the items lying on the ground there, as a new list, or into a list you keep as `Unit.InRange` does, with the same last argument, a filter; an item counts by its place; one a unit carries is not in it; not for `Local.For`. For where a unit can stand, `Terrain.CanStand` (Moonwell.Terrain) is the walkability check |
| `X`, `Y` | read; `MoveTo(x, y)` goes to a pathable spot; while a unit holds the item, in its inventory, bag or equipment slots, they read the unit's place |
| `Carrier`, `IsCarried` | the unit that picked it up, while it still holds it: null for an item in a bag or equipped (the 3.0 inventory), and in `OnDropped` it is still the unit, except for a drop at a death or after `RemoveUnit` (below), where it is already null |
| `Carry` | a scope from each pick-up into the inventory or an equipment slot to the drop: what it holds, `heldBy: Item.Carry` in `OnPickedUp`, ends at the drop, with no `OnDropped` to write; still live in `OnDropped`; it ends inside `Drop`, and a moment after a drop the player makes, since the game fires a drop for a move between slots too, which keeps it; the 3.0 bag starts none, so a gift held by it is not given there |

| `Place` | read: `ItemPlace.Ground` (or gone), `Inventory` (the six slots), `Bag` or `Equipped` (the 3.0 slots); in the drop of a dying unit, where Moonwell saw the item go, as the game crashes if asked there: don't call `IsItemEquipped` or `IsItemInBag` yourself in a death's drop |

A powerup (a tome, a rune: an item the game uses up as it is picked up) runs `OnPickedUp` and the unit's `OnItemPickedUp`, starts no carry (its `Carry` has ended), runs no `OnEquipped`, and reads `ItemPlace.Ground`, as no slot holds it.

`ItemIn` is not for `Local.For`: it takes in an item Moonwell has not seen, which has to happen on every machine.
Moonwell listens for pick-ups and drops from the start, so an item a unit picks up is taken in; one a unit held before
the map began has no `Carrier`, and its `X` and `Y` read where it lay before. A unit whose inventory drops its items at
death (a footman's) drops them as it dies, and the drop reactions run before its `OnDeath`, with `Carrier` already null;
a hero keeps them. When a unit is removed from the game (`RemoveUnit`), its items leave it inside the call, but the game
fires the drops after it. For a unit Moonwell removed (`Remove()`, or its scope ending) no drop reaction runs; for one a
native removed, the drop reactions run for an object about to be swept, with `Carrier` already null. The items of a
removed hero are removed with it, as seen; other units are assumed to do the same. A member's exact behaviour is in its
comment.

| Destructable | |
|---|---|
| `Life`, `MaxLife` | read and set; a `Life` of 0.4 or less kills (0.405 does not), above the most it clamps, and on a dead destructable it does nothing; the most is a whole number, and a full destructable stays full |
| `IsAlive`, `Kill()` | whether it lives; kills it, with `OnDeath` run; it stays in the game, dead, until it is removed or restored |
| `Restore()` | brings a dead destructable back at its most life, with `OnRestored` run; `Restore(showBirth: true)` plays its birth animation; does nothing to a living one |
| `X`, `Y` | read; where the game put it, which is not always where it was asked: a tree asked at 1000 stands at 960 |
| `Open()`, `Close()`, `IsOpen` | a gate, as World Editor's gate action: `Open` kills it with its "death alternate" animation, `Close` brings it back with its birth; neither runs `OnDeath` or `OnRestored` |
| `Show()`, `Hide()`, `IsShown` | a hidden destructable keeps its life and is still found |
| `PlayAnimation(name)`, `QueueAnimation(name)`, `AnimationSpeed` | as on units, by name only |
| `Tint(red, green, blue, alpha)` | tints its model; nothing to read back |
| `Invulnerable`, `OccluderHeight` | read and set; `Kill()` and `Life` still kill an invulnerable one |
| `Name` | its type's name, in each player's language, so read inside `Local.For` |

`Destructable.InRange(x, y, radius)` is the destructables near a place, in core with no package: it asks the game
(`EnumDestructablesInRect`) at each call and takes in one Moonwell has not met, as `Destructable.Of` does (not for
`Local.For`). `Destructable.InRange(x, y, radius, list)` fills a list you keep, cleared first, and gives the count; both
take a last argument, a filter. A destructable counts by its place, trees included, and a dead one still standing in the
game is in it, so filter with `IsAlive`. For many reads a tick use `Find` of the Interactions package.

A destructable brought back by the native `DestructableRestoreLife` runs no `OnRestored`, as the game tells nothing. The
game sends no damage event for a destructable and names no killer in its death, so there is no `OnDamaged`. A tree that
regrows is a component of Moonwell.Interactions: `tree.Add(new Regrow(30f))` brings it back 30 seconds after each death.

The game gives no handle to a doodad, so code can only play an animation on the doodads of a type in a place:
`Doodad.PlayAnimation<T>(x, y, radius, "death")`, with `nearestOnly: true` for the nearest one, and
`Doodad.PlayAnimationIn<T>(left, bottom, right, top, name)` inside a rect.

### Weapons

A unit has two weapons, as its type's Attack 1 and Attack 2. `unit.Weapon(0)` is the first and `unit.Weapon(1)` the
second; each is a view that reads and sets the game's numbers when you use it:

```csharp
var sword = unit.Weapon(0);
sword.BaseDamage = 30;    // before its dice and bonuses
sword.DiceCount = 2;      // 2 dice of DiceSides sides on top
sword.Cooldown = 1.2f;    // seconds between attacks, before attack speed
sword.Range = 150;        // how far it reaches, centre to centre
unit.AcquireRange = 700;  // how far the idle unit looks for an enemy; one number for both weapons
```

`BaseDamage`, `DiceCount`, `DiceSides` and `Cooldown` are read and set on either weapon. `Range` is read on either and
set on the first only: the game sets a weapon's range as an add to the first weapon's, so a set on the second is refused
with an error and changes nothing. The game takes no direct set of a weapon's range: `BlzSetUnitWeaponRealField` of the
attack range on the first weapon answers true and changes nothing, and on the second it adds its value to the first
weapon's range (seen 11-20), so there is no per-weapon setter. A set on `Weapon(0)` therefore adds the difference to the
first weapon's range alone; what it does to the second weapon's range read is not measured. A unit with one weapon has a second whose numbers read 0. A hero's base damage includes
its primary attribute, and a number set takes the place of all of it, so a later attribute gain adds on top (seen
11-20). The second weapon reads and sets apart from the first: a Gryphon Rider's read 44, 1d11, a cooldown of 2.4 and a
range of 450 (the first's cooldown 2.2), set to 300 and 1d1 its hits on an air target were 301 before the attack and
armor types, and the first weapon read as before; a footman's reads 0 with its attack off (seen 12-04).
Once the unit is removed, a read gives 0 and a set does nothing.

`weapon.Enabled` reads and sets whether the weapon attacks (`UNIT_WEAPON_BF_ATTACKS_ENABLED`): with the first weapon off
the unit does not acquire targets, hit back or answer a call for help, and an attack order on a target is dropped about
0.8 s later with no hit (seen 11-14). `weapon.TargetsGround`, `TargetsAir` and `TargetsStructures` read its Targets Allowed
(`UNIT_WEAPON_IF_ATTACK_TARGETS_ALLOWED`), and `weapon.Allows(target)` asks the list about one unit, whether the weapon is on
or not; `unit.CanAttack(target)` asks the whole question. A set of the list is not offered.

These are the weapon's own numbers, the bases the stats work on, so a stat's bonus never appears in them and a set never
removes one:

| Weapon | Stat | How they sit together |
|---|---|---|
| `BaseDamage`, `DiceCount`, `DiceSides` of the first weapon | `Stat.Damage` | `Stat.Damage` reads the middle of the white damage, the base and the middle of the dice, and puts its bonus as the green number. A set here moves the white damage and the stat's flat, percent and multiplier follow it (a +100% on 17 reads 34, and on a base set to 20 with the same dice 54). A base owned with `SetBase(Stat.Damage, ...)` moves by the amount the set changed the white damage by, so it is not put back over the set. The second weapon's numbers have no stat |
| `Range` of the first weapon | `Stat.AttackRange` | the number set is the base the stat works on: its bonus stays on top (a +400 stat on a range set to 150 reads 550), and `GetBase(Stat.AttackRange)` reads the number set. A base owned with `SetBase(Stat.AttackRange, ...)` is replaced by it. A negative number is 0 |
| `AcquireRange` | `Stat.AttackRange` | a stat that raises the attack range past the acquisition range raises the acquisition range with it, and reads as the raised number; a number set meanwhile is the unit's own, which comes back when the stat's part ends. The game takes a number above 50 only |
| `Cooldown` | `Stat.AttackSpeed` | separate numbers: the game divides the cooldown by 1 plus the attack speed bonus, and the cooldown read never includes the bonus. A cooldown of 1.2 at +100% attack speed is a hit every 0.6 seconds |

In a simulation each weapon reads what its unit type declares (the second weapon's from `Attack2Damage` and the other Attack 2
fields, or `UnitNumbers.SecondDamage` and the like), and a played unit's swings follow its first weapon's damage, dice,
cooldown and range; the second weapon is read and set but never swings.

### Transports

A unit loaded into a zeppelin, a ship or a burrow runs `OnLoaded(transport)`, then its components, then the
transport's `OnCargoLoaded(cargo)` and its components, then `OnUnitLoaded(cargo, transport)` on the game's components
and on the cargo's player's. Coming out runs `OnUnloaded`, `OnCargoUnloaded` and `OnUnitUnloaded` the same way: for an
unload, an unload all, and a transport that dies or is removed, which puts its cargo down alive where it was. The game
has no unload event; Moonwell sees it from the order the game gives the cargo as it comes out. A unit that dies or is
removed inside runs no unload reaction.

`unit.Transport` is the transport carrying it, or null, and `transport.Cargo` the units aboard in the order they were
loaded; the game finds no loaded unit around a transport, so `Cargo` is the way to them. A loaded unit's `X` and `Y`
read where it was loaded. `CargoCapacity` reads and sets how much the cargo hold holds, for this unit alone (8 for a
zeppelin). `transport.Load(unit)` orders the unit to board the transport, and a zeppelin comes for it; loading several
in one instant takes them all, one after another, a burrow too. A ship stays where it is: the unit walks to the water's
edge and is taken in from there. `Load` answers false for a full transport and for a unit too big for the room left,
as the game refuses the order, and for another player's transport, an ally's too, which the game would take the order
for and load nothing, so Moonwell gives no order and a development build reports it. While a unit boards, its brains
send it no orders, and a transport under a brain's full control lets the game's own load go on. `Unload(unit)` and
`UnloadAll(x, y)` are the transport's orders.

```csharp
public sealed class Ferry : Unit
{
    public override void OnCargoLoaded(Unit loadedUnit)
    {
        Owner.Print(Cargo.Count + " aboard");
        if (Cargo.Count == CargoCapacity) UnloadAll(4000f, 0f);
    }
}
```

## Placed things

What any editor placed in the map is in the class `Placed`, which the build writes from the map's files before it
compiles. Each member is named as World Editor names its variable, without `gg_`: a unit, item or destructable by its
type's id and number, a region, camera or sound by its name with `_` for spaces. A name that is gone from the map is a
compile error.

```csharp
Placed.Units.Hpal_0002?.Kill();                       // null once the unit has left the game
var spawn = Placed.Regions.Spawn_Left;                // a PlacedRegion: Name, Left, Bottom, Right, Top, CenterX, CenterY
Unit.Create<Footman>(player, spawn.CenterX, spawn.CenterY, Game.Instance);
Placed.Sounds.Intro?.Play();                          // with the Sound Editor's volume, pitch, 3D and fades
```

| Kind | In `Placed` | By a name built in code |
|---|---|---|
| Unit | `Placed.Units.hfoo_0001`, typed as the map's class when its `[ObjectId]` is the unit's type | `Unit.Named("hfoo_0001")` |
| Item | `Placed.Items.ratc_0005`, typed the same way | `Item.Named("ratc_0005")` |
| Destructable | `Placed.Destructables.LTg1_0002`, trees left out | `Destructable.Named("LTlt_0012")`, trees too |
| Region | `Placed.Regions.Spawn_Left`, a `PlacedRegion`; goes where `Bounds` does | `AreaShape.Region("Spawn Left")` |
| Camera | `Placed.Cameras.Intro`, a `PlacedCamera`; goes where `CameraSetup` does | `CameraSetup.Named("Intro")` |
| Sound | `Placed.Sounds.Intro`, a `PlacedSound` with `Play()`, `PlayAt(x, y)`, `PlayOn(unit)`, `Stop()` | `PlacedSound.Named("Intro")` |

- A lookup gives null for a name the map does not have, and once the thing has left the game; the build fails at the
  line of a name written as text that the map does not have.
- A unit or item placed of the map's own class comes back as that class, as `Unit.Of` gives it.
- A destructable is matched once, as the game starts, to the nearest of its type to its place, as the game makes most
  of them itself and may move one a little. The match costs a pass over the map's destructables at the start, made only
  when the code uses `Destructable.Named` or `Placed.Destructables` (and over the trees only for `Named`).
- `Placed` changes when the map does: after placing something in an editor, build once before naming it.
- Any number of each kind builds. Past 150, as Lua allows 200 locals in a function, a kind's class takes the rest from
  classes in `Moonwell.PlacedParts`; name them through `Placed.Units` and the others as ever (Rider may hint that the
  member is declared in a base class).

## Stats and scores

A stat is a number a unit or a player has: a base, then modifiers, each held by a scope, which takes it off when it ends
(an item's `Item.Carry`, a buff, a talent, the unit itself). The sections below take it in order: the formula, bases,
modifiers, reading, change reactions, stats made from stats, the game's own stats, saving and data files. The stats
Moonwell ships ready-made, and then scores, come after them.

### A stat and its formula

A stat is worked out in four stages: (base + flat) × (1 + percents / 100) × each multiplier + late flat, then held to
its least and most, and rounded half up when it is whole. A base of 100 with +20 flat, +50% and +50%, ×1.5 and +10 late
is (100 + 20) × 2 × 1.5 + 10 = 370.

```csharp
public static class Stats
{
    // A base, limits and whole numbers are all optional: new Stat("Spell power") is a plain number.
    public static readonly Stat Rage = new Stat("Rage", 0, least: 0, most: 100, whole: true);
}

// A buff: +20% damage and -30% move speed while it is on.
protected override void OnApply()
{
    Unit.Modify(Stat.Damage, percent: 20, heldBy: this);
    Unit.Modify(Stat.MoveSpeed, percent: -30, heldBy: this);
}

// An item component: +5 armor and +10 rage while carried.
Carrier.Modify(Stat.Armor, 5, heldBy: Item.Carry);
Carrier.Modify(Stats.Rage, 10, heldBy: Item.Carry);

hero.Modify(Stat.Damage, times: 1.5f, heldBy: this);    // a multiplier: each one multiplies
hero.Modify(Stat.MoveSpeed, late: 30, heldBy: this);    // a flat amount after the multipliers

var rage = hero.Get(Stats.Rage);
```

A map's own stat is only a number the map reads, on units and players. `Least` and `Most` can be set afterwards, so a
map can move a ready-made stat's limits, and `energy.CappedBy(maxEnergy)` makes another stat's total on the same unit
the most. A second `CappedBy` replaces the first: the stat follows the new cap only.

```csharp
Stat.CooldownReduction.Most = 40;
Stats.Energy.CappedBy(Stats.MaxEnergy);
```

Reading a stat (`Get`, `GetBase`, `GetBonus`, `Modifiers`) makes and stores nothing, so it may be done inside `Local.For`: a
unit or player that never had a stat set or a modifier added keeps none, and reads the same whether or not something read it
first.

A map that names `Stat.Damage`, `Stat.Armor` or `Stat.AttackSpeed` anywhere in its code gets three abilities in its
object data: `AMWd` (Damage bonus), `AMWa` (Armor bonus) and `AMWs` (Attack speed bonus), copies of the item bonuses
`AItg`, `AId1` and `AIsx`. Any use of the name counts, a read (`Get`, `GetBase`, `GetBonus`), a `Modify` or a `SetBase`,
and naming one writes all three. They give nothing until a modifier moves the stat, and the green number is the field
Moonwell sets on them. No other stat adds an object. The abilities need the `Moonwell.Objects` package (the build fails
without it), and a class or a source map object with one of the three ids fails the build. To read the number without
naming the stat, use the game's own: `Natives.BlzGetUnitArmor(unit.Handle)` for armor, green bonus included,
`Natives.BlzGetUnitBaseDamage(unit.Handle, 0)` for the first weapon's base damage, and `unit.LiveAttackCooldown` for the
seconds between its attacks. Attack speed has no read of its own.

`Stat.Named("Rage")` finds the stat made with a name, the first when two share one (a second is reported in development
builds). It finds a ready-made or game stat by its display name too ("Life", "Crit chance", "Fire resistance"), even
when nothing has used it yet.

### Bases

The base of a map's own stat on a unit is the first of: the unit's own, its class's or type's, the stat's own.

```csharp
Stats.Rage.SetBase<Paladin>(20);        // every unit that came in as a Paladin (and the classes that inherit it)
Stats.Rage.SetBase(typeId, 10);         // every unit of a type id
Stats.Rage.SetBase("Paladin", 20);      // by text, as a data file gives it: an id or a class's name
Stats.Rage.SetBases(rageByType);        // a table built at run time, a Dictionary<int, float> of type ids and bases (or two arrays, ids and values)
hero.SetBase(Stats.Rage, 50);           // this unit; a player has SetBase, GetBase and AddBase too
hero.AddBase(Stats.Rage, 5);            // a set of the base plus an amount, for a tome or a level
```

A game stat takes a base too, with a meaning of its own: see [the game's stats](#the-games-stats-and-owning-one).

A table of types needs no class for each type: `SetBases` is a `SetBase(typeId, value)` for every row, so a generated
table of hundreds of types is one call at the start, and each unit of a listed type comes in with Moonwell owning the
stat at that base. The type a base is found by is the unit's type now: a unit that morphs or is upgraded into another
type takes the new type's row, which Moonwell notices within a quarter of a second of the game's change (at once for a
building's upgrade finish). It then works the stat out again, puts a game stat in the game from the new row (a type with
no row leaves the stat to the game's number) and announces the change to `OnStatChanged`. Until then the unit reads the
old row. A unit's own `SetBase` still outranks a type's, and a base set for a class (`SetBase<Paladin>`) follows the
class the unit came in as. That the game keeps or resets its own number for the stat across a morph is not checked in
the game.

### Modifiers and stacking

`Modify` gives back the modifier, whose `End()` takes it off sooner. Its `Amount`, `Percent`, `Times` and `Late` can be
set afterwards (a talent's rank, a stack count) and the stat follows; on an ended modifier a set does nothing. A holder
that has ended adds nothing, reported in development builds. A buff that gives a modifier in `OnApply` need not take it
off when it is applied again: the modifiers its last `OnApply` made end before it runs again.

A modifier can name a group and a stacking rule, in the words buffs use. Within one unit, one stat and one group:

```csharp
hero.Modify(Stat.Armor, 5, heldBy: Item.Carry, group: "Ring of Protection");     // two rings give 5, not 10
hero.Modify(Stat.Armor, 3, heldBy: this, group: "Bleed", stacking: Stacking.PerSource, source: caster);
```

| Rule | What happens |
|---|---|
| `Strongest` | Only the modifier farthest from no change counts (the largest amount, percent or late flat, or multiplier away from 1; with several numbers they are added by size), and when it ends the next one counts. A group with no rule is this |
| `Refresh` | A new one ends the older ones of the group |
| `PerSource` | As `Refresh`, among those with the same `source` |
| `Separate`, or no group | Every modifier adds up |

A rule with no group is reported in development builds and ignored. `modifier.Counts` says whether a rule left it out.

### Reading

`Get(stat)` is the total, `GetBase(stat)` the base, `GetBonus(stat)` the total less the base ("bonus armor"), and
`Modifiers(stat)` a copy of the stat's modifiers, with `Amount`, `Percent`, `Times`, `Late`, `Group`, `Source` and
`Parent` (their holder), so a loop may end them.

### Knowing when a stat changes

To know when a stat changes, override `OnStatChanged(stat, before)` on a unit class or a unit component. A game
component or a player component has `OnUnitStatChanged(unit, stat, before)` for the units' stats (a player component,
for that player's units) and `OnPlayerStatChanged(player, stat, before)` for a player's own. It runs once for each
change of a total, after the game has the new number, with `before` the old total, for the unit, its components, the
game's components, then the unit's player's. It does not run when the total did not change: a modifier a stacking rule
leaves out, a value a limit holds. A change made inside a reaction to another is announced from the total last announced, so a
listener that adds up `Get(stat) - before` counts each change once, and a stat already announced at its present total is not
announced again. A reaction may change stats; more than 16 nested changes in one instant are reported
once and the innermost is not announced (the game drops deeper chains without a word). Nothing is worked out for it
until some class overrides one.

```csharp
public override void OnStatChanged(Stat stat, float before)
{
    if (stat == Stat.MaxLife && Get(stat) < before) { /* it dropped */ }
}
```

### Stats from other stats

A stat can be made from other stats. `From` adds another stat's total times a number to the base, on every unit, and
`Formula` is the general form: a function that reads stats on the same holder, with the stats it reads listed. Their
results join the base, so percents scale them, and several add up.

```csharp
Stat.MaxLife.From(Stats.Stamina, 10);                                        // 10 most life for each point of stamina
Stat.AttackPower.From(Stat.Strength, 2);                                     // a map's stat may read a game stat, and the reverse
Stats.Dodge.Formula(read => read(Stat.Agility) / 10 + read(Stats.Luck), Stat.Agility, Stats.Luck);
```

They are kept current: when a stat changes on a unit, every stat that reads it (through `From`, `Formula` or `CappedBy`)
is worked out again there and put in the game if it is one. A loop (A from B from A, through any mix of the three) is
refused and reported when it is declared, and that declaration is ignored. `GetBase` includes what they give.

### The game's stats, and owning one

The game's stats are units' only, and change the unit in the game:

| Stat | |
|---|---|
| `Damage`, `Armor` | the card's green bonus, red when negative; whole numbers; a percent of damage is of the middle of the white damage; for a stat Moonwell owns, `Get` is the number the game has: the white number and a whole green bonus on it |
| `AttackSpeed` | percent points, as an item's "+15% attack speed": no base |
| `MaxLife`, `MaxMana` | the unit's own most, shown white; whole numbers, and `Get` gives the whole number the game has; the most life never goes below 1 |
| `MoveSpeed` | the unit's own, held to the map's least and most speed (150 to 400 unless its gameplay constants say otherwise, and configurable in tests via `sim.World.MinMoveSpeed` and `sim.World.MaxMoveSpeed`) |
| `LifeRegen`, `ManaRegen` | the unit's own a second, to which a hero's strength and intelligence add |
| `Strength`, `Agility`, `Intelligence` | a hero's base, shown white; whole numbers, in `Get` too: a base of 10.5 reads 11, as the hero has |
| `AttackRange` | the first weapon's range, in game units; the game takes a change only as an add, so Moonwell puts the difference between the range wanted and the range read. `unit.Weapon(0).Range` sets the base it works on ([Weapons](#weapons)) |

A unit picks no target past its acquisition range by itself, so when the attack range Moonwell puts is above the unit's
acquisition range, the acquisition range is raised to it, and the unit's own is put back when the range falls under it
again.

A game stat never goes below 0 unless the map says so ([Below 0](#below-0)). Until the map sets a base for it, its base is the game's number less Moonwell's part,
read live, so what the game changes meanwhile (a tome) stays. `Get` reads what the game shows, without what items and
the game's own abilities add to damage and attack speed. When a hero gains a level, or Moonwell puts one of its
attributes (a modifier, a base, a `From`), every game stat of that hero with a percent or multiplier counting, an owned
base (below) or a `From` or `Formula` is worked out and put again before the map's `OnLevelUp` runs, so a hero's +10%
life covers the life its strength gave at the level; a change the game makes any other way (a tome, an item) is seen at
the next level-up or the stat's next change. Damage, armor and attack speed go through three abilities Moonwell
declares, so a map that reads them needs Moonwell.Objects.

When Moonwell changes a unit's most life or most mana through a stat, the unit's current life or mana keeps its percent
of the most: 325 of 650 with +100 becomes 375 of 750, and back. A dead unit is left alone, and a unit alive keeps at
least 1 life. A most mana of 0 before or after is not divided by. `Life +=` stays a raw set.

A game stat takes a base too, and that means Moonwell owns that stat on the unit from then on: the base is Moonwell's
number, the total by the four stages goes to the game, and `Get` is Moonwell's total, not what the game shows.

```csharp
hero.SetBase(Stat.MaxLife, 800);                    // this hero's most life is 800 plus its modifiers, whatever the game says
Stat.MaxMana.SetBase<Paladin>(400);                 // every Paladin; each takes it in the game as it comes in
hero.AddBase(Stat.Armor, 2);                        // on a stat not yet owned, starts from the game's present base
```

`unit.MoveSpeed` (read and set) mixes with this: it reads the game's speed, modifiers included. Setting it while modifiers
sit on `Stat.MoveSpeed` and Moonwell does not own the stat makes the value the new game base, with the modifiers back on
top (`Get` and the game read the value plus what they add, `GetBase` reads the value). Once Moonwell owns the stat,
setting `MoveSpeed` sets that base, as `SetBase` does, and Moonwell stays in charge. A map that sets no modifier gets the
game's speed as given.

`unit.LiveArmor` mixes with `Stat.Armor` the same way. It reads the game's armor, modifiers included, and setting it
with modifiers on `Stat.Armor` and the stat not owned makes the value the new game base, with the modifiers back on top
(`Get` and the game read the value plus what they add, `GetBase` reads the value). Once Moonwell owns the stat,
setting `LiveArmor` sets that base, as `SetBase` does. Use `LiveArmor` to change one unit's armor as the game has it,
and `SetBase(Stat.Armor, ...)`, `AddBase` or a modifier when the stats are in charge of armor. Setting `LiveArmor` on a unit
whose armor Moonwell owns changes that base, so the two never disagree about the number.

Most life and mana, move speed, both regenerations and the attributes go to the game as the unit's own number. Armor
goes as the unit's own base armor and damage as its own base damage (the dice kept, so the middle of the white damage is
the base), and the green bonus makes up the rest; attack speed has no base in the game, so its base only joins the
bonus. What a game item's own ability adds still shows in the game on top and is not in `Get`: a map with stats of its
own gives its items Moonwell modifiers. A level-up puts an owned stat again, so what the level added is overwritten. A
stat nobody set a base for works as before, and a player takes no game stat. Setting a type's base, or a stat's `Least`
or `Most`, after units exist announces nothing: a unit takes it at the stat's next change on it.

#### One-time steps

A modifier is held and ends. A step is made once, on the number the unit has now, and rounded at once: a perk that cuts
a unit's most life to 80% and a later one that gives it 12% back are two steps, and the second works on what the first
left.

```csharp
unit.Step(Stat.MaxLife, times: 0.8f);                       // 101 becomes 81
unit.Step(Stat.MaxLife, times: 1.12f);                      // and 81 becomes 91
unit.Step(Stat.MaxMana, amount: 50, keeping: Keeping.Gain); // 50 more most mana, and the mana rises by 50
```

A step is `(base + amount) x (1 + percent / 100) x times`, as a modifier's stages are, on the stat's base and not on
its total, so the modifiers a unit holds stay on top of the new base and a later upgrade is scaled too. What `From` and
`Formula` add is not stepped. Two modifiers of times 0.8 and 1.12 on 101 give 90, because a modifier rounds once, at the
end; two steps give 91, because each rounds as it is made.

A step covers the stats the game keeps whole: the most life and mana, the attributes and the damage. The result is
rounded half up, and the most life never goes below 1. Armor, speeds, regeneration and range are real numbers in the
game, so a step on them is refused and reported: use `SetBase` or `AddBase`. A map's own stat is stepped on its base,
and rounded when it is whole. For a game stat Moonwell owns (it has a base), the step is the new base; for one it does
not own, the game's own number moves by the step, so what a level or an item added stays.

`keeping` says what the unit's life (for the most life) or mana (for the most mana) does, and does nothing for another
stat:

| `Keeping` | 325 of 650, stepped to 750 | stepped to 600 |
| --- | --- | --- |
| `Percent` (default) | 375 of 750, the same percent | 300 of 600 |
| `Amount` | 325 of 750, as it is | 325 of 600 |
| `Gain` | 425 of 750, by what the most moved | 275 of 600 |

A dead unit is left alone, a unit alive keeps at least 1 life, and the change reactions of the stat run as for any
other change.

#### Below 0

A game stat is held at 0 or more by default, so a modifier cannot take a building's mana regeneration to a drain. The
game itself drains at a rate below 0: life regeneration at -20 took 20 life a second and killed the unit at 0, and mana
regeneration at -20 took 20 mana a second (seen 12-04). A map that wants a drain lowers the floor, for one unit or for
the stat:

```csharp
building.SetLeast(Stat.ManaRegen, null);     // this unit's mana regeneration may go below 0
building.SetLeast(Stat.ManaRegen, -2);       // or to -2 at the least
building.ResetLeast(Stat.ManaRegen);         // the stat's own least again
Stat.Armor.Least = null;                     // every unit's armor, from its next change
```

`SetLeast` works the stat out again at once and puts it in the game; another unit keeps the stat's floor. A stat's own
`Least` is set once for every unit and announces nothing until a unit's stat next changes. A least set on a unit is not
saved. A map's own stat takes its least from `new Stat(..., least: ...)`, as before.

### Saving

Stats are not saved by themselves. A `StatSet` names the stats a save keeps, in a fixed order. `set.Save(unit)` gives a
`List<float>` for a `[Saved]` member of a save class, as the talent window's `Ranks()` gives a `List<int>`, and
`set.Restore(unit, list)` puts it back on a unit, the new hero of a later game. A player has the same two, for the stats
a map keeps on players.

```csharp
public static class Stats
{
    public static readonly Stat Rage = new Stat("Rage", 0, least: 0, most: 100, whole: true);
    public static readonly StatSet Kept = new StatSet(Stat.MaxLife, Rage);
}

public sealed class HeroSave : SaveGame
{
    [Saved(1)] public int HeroType;
    [Saved(2)] public List<float> Stats = new();
}

var save = new HeroSave { HeroType = hero.TypeId, Stats = Stats.Kept.Save(hero) };    // saving
Stats.Kept.Restore(newHero, loaded.Stats);                                           // loading
```

For each stat the list holds six numbers, in the set's order: 1 or 0 for whether the holder has a base of its own, that
base, and then the totals of the modifiers the holder itself holds (`heldBy:` the unit, or the player), one for each
stage: the flat amounts added, the percents added, the multipliers multiplied, and the late flat amounts added.

- A base kept is the holder's own (`SetBase`, `AddBase`), never one its type gives, which the map sets again at the
  start. A game stat's base is kept only when the unit has one: Moonwell owns that stat on it. A game stat on a player
  keeps six numbers of nothing and restores nothing.
- Modifiers held by an item, a buff or a talent are not saved: they come back when the map gives those back. A modifier
  a stacking rule leaves out is not saved either.
- `Restore` sets the base where there was one, and gives back one modifier held by the holder, carrying the four totals;
  when all four are at no change there is none. A base the list does not have is left as it is. The modifiers the map
  made itself stay, so a map that restores a stat's modifiers should not also make them again.
- Restoring twice does not double: the modifier a restore makes has the set as its group, under the `Refresh` rule, and
  a restore first ends the one an earlier restore made.
- A list that does not fit the set restores what fits and never throws. A save from before a stat was added to the end
  of the set has fewer stats than the set, and the stats after it are left as they are; a longer list, or a damaged one
  with a number too many, restores the stats the set names, and the rest is left out. A development build reports each.
  Add a stat to the end of a set only, and never reorder one.

A stat takes six floats, 24 bytes, in the save, and a code the player types holds about 60 bytes ([Saves](#saves)), so a
save of more than two stats is typed in parts ([Saves](#saves)), though it loads from its file as any save does. A part class of
Moonwell's own cannot be a saved member in place of the list: the build takes part classes from the map's own assemblies
only.

### Data

The typed rows of the `data` folder ([Data files](#data-files)) give a map's stats and bases without a new build step or
a loader: two loops over the rows do it. A file cannot say "no limit" (an empty value is 0), so a stat is made from the
file with both limits, and a stat with none is made in code.

```
data\stats.csv                       data\unit bases.csv
Name,Base,Least,Most,Whole           Value,Stat,Unit
Rage,0,0,100,1                       20,Rage,hfoo
Dodge,5,0,60,0                       35,Rage,Paladin
                                     12.5,Dodge,hfoo
```

```csharp
public sealed class Setup : GameComponent
{
    protected override void OnAdded()
    {
        foreach (var row in Data.Stats.All)
        {
            new Stat(row.Name, row.Base, least: row.Least, most: row.Most, whole: row.Whole == 1);
        }

        foreach (var row in Data.UnitBases.All)
        {
            Stat.Named(row.Stat)!.SetBase(row.Unit, row.Value);
        }
    }
}
```

- Add the component to the map's `Components`. The map's components are added before the units already in the map come
  in, so a game stat's base for a type is put on each unit as it comes in.
- A stat is found by name afterwards: `Stat.Named("Rage")`. A bases row can name a game or ready-made stat by its
  display name ("Life", "Crit chance"), which needs no row in the stats file. `Stat.Named` gives null for a name nothing
  made, and the `!` stops the loop there.
- `Unit` is a unit type's four-letter id (`hfoo`), or the name of a unit class the map declares, in any case: that is
  `SetBase<Paladin>`, so it reaches the classes that inherit it. A class's name is tried first. Any other text is
  reported in development builds and sets nothing; a four-letter id that nothing has is not told from a typo.
- The value comes first in the bases file because a first column of text names each row, and two rows named `Rage` would
  not build.

### Ready-made stats

The stats most maps want are on `Stat` already, each with a name, a base and limits of its own: `Stat.CritChance`,
`Stat.Evasion`, `Stat.Resistance(DamageKind.Fire)` and the rest of the table below. Read and modify them as any stat.
On their own they are bare numbers; add the `Moonwell.Stats` package (the template's `.csproj` has the line, commented;
it needs `Moonwell.Damage`, which comes with it) and they act on every hit and heal, with no line in the map. The
package adds one game component, so every hit in the game then goes through the damage package's stages. A unit that
never had one of these stats set costs a hit no more than a lookup or two.

```csharp
Stat.CritChance.SetBase<Blademaster>(15);                  // a base for a type, as for any stat
hero.Modify(Stat.Evasion, 20, heldBy: Item.Carry);         // 20% of attacks on the hero miss while the item is carried
hero.Modify(Stat.LifeSteal, 10, heldBy: this);             // a tenth of each attack's damage comes back as life
hero.AddBarrier(200, heldBy: this, seconds: 8);            // a shield of 200 for 8 s
```

Percent stats are in percent points (20 is 20%) and roll with `Game.Random`, so every machine agrees and a simulation's
seed fixes them. A chance of 0 never happens and 100 always does.

| Stat | What it does | Base and limits |
|---|---|---|
| `CritChance`, `CritDamage` | A hit or a heal the unit gives rolls the chance; a crit is the amount times crit damage over 100, and `IsCrit` is set. Not the hits the package deals itself | `CritChance` 0 to 100; `CritDamage` base 200, 0 up |
| `HitChance`, `Evasion` | An attack misses at 100 - the attacker's hit chance + the target's evasion, held to 0 to 100. A spell never misses | `HitChance` base 100, 0 up; `Evasion` 0 to 100 |
| `Parry` | A melee attack from the front half of the target (within 90 degrees of where it faces, an attacker at exactly 90 degrees on either side included) is parried, a miss with the text "parry" | 0 to 100 |
| `BlockChance`, `BlockAmount` | An attack is blocked at the chance, after armor, and loses up to the amount, written to `hit.Blocked`; the text "block" shows when nothing is left | `BlockChance` 0 to 100; `BlockAmount` 0 up |
| `AttackPower` | Added to each attack's amount, before armor | no limits |
| `SpellPower` | Added to each spell hit's amount, times the hit's `power:` (1 unless the caller says) | no limits |
| `ArmorPenetration` | The target's armor is that many points lower for the hit, down to 0; an armor already below 0 stays | 0 up |
| `Resistance(kind)` | That percent off hits of the kind, after armor; below 0 adds damage. One stat for each `DamageKind` | most 100 |
| `SpellPenetration` | The target's resistance is that many points lower for the hit; a positive one never goes below 0, a negative one is left as it is | 0 up |
| `AreaDamageReduction` | That percent off hits marked as an area's (`area: true`, and the spell templates' area hits) | 0 to 100 |
| `Barrier` | What the unit's barriers have left; `unit.AddBarrier` adds one | 0 up |
| `Stagger`, `StaggerTime` | That percent of each hit taken is dealt instead over the seconds, in even ticks every half second, the last taking the rest | `Stagger` 0 to 100; `StaggerTime` base 4, 0 up |
| `LifeSteal`, `ManaLeech` | That percent of an attack's landed amount heals its source, or is given to it as mana | 0 up |
| `HealingBonus` | That percent more on the heals the unit gives | -100 up |
| `CooldownReduction`, `ManaCostReduction` | That percent off the cooldown and the mana cost of every ability the unit has, kept through levels and new abilities; a mana cost is a whole number, rounded half up | 0 to 100 |
| `CastRange` | That percent more cast range on every ability of the unit: 50 is half as far again, -50 half as far | -100 up |
| `CastSpeed` | The unit's cast point and backswing are its own numbers divided by 1 + cast speed / 100: 100 halves them, -50 doubles them; its own come back exactly at 0 | -90 up |
| `ExperienceGain`, `GoldBonus` | At a kill, Moonwell adds that percent of the experience (to each hero) or the bounty (to the killer's player) the game gave; a unit's and its player's add up | -100 up |
| `CrowdControlReduction` | A crowd control buff put on the unit lasts that percent shorter ([Components and reactions](#components-and-reactions)); it acts in core, with no package | 0 to 100 |
| `LootBonus`, `DropRate`, `ItemLevel` | Bare numbers in core: nothing in Moonwell reads them | none, `ItemLevel` whole |

A map whose code reads a stat that needs the package, without referencing it, does not build: the build says which
stat and that it needs `Moonwell.Stats`. The build reads the map's code for it.

For each hit the steps run in this order, each with its own roll, and the reactions of units and their components run
before them (the package is a game component, so it comes after the unit's own):

1. Before armor, for an attack with a source: the **miss** (hit chance and evasion), then the **parry**. A missed or
   parried hit gets none of the steps below, and no later stage runs for it.
2. Before armor: **attack power**, or **spell power** for a spell, then the **crit**, then **armor penetration**.
3. After armor: **resistance** (less the source's spell penetration), **area damage reduction**, **block**, the
   **barriers**, then **stagger**, each on what the one before left.
4. Landed: **life steal** (a heal from the attacker to itself, through `Heal`) and **mana leech**, on the landed amount,
   and the crit's text.

A heal's first stage takes the source's **healing bonus**, then its **crit**. The hits and heals the package makes itself,
a staggered hit's ticks (damage kind `Universal`, which armor does not cut) and life steal's heals, are tagged and get none
of the effects, so nothing feeds itself. A hit that started at 0 gets none either.

`unit.AddBarrier(200f, heldBy: this, seconds: 8f)` gives the unit a barrier, a `Barrier` with `Left` and `End()`. It ends
with the scope that holds it, after its seconds (none, by default), or when nothing is left. A hit's barriers take what is
left after armor and block, the one ending soonest first and one with no end last, and `hit.Absorbed` says how much.
`Stat.Barrier` on the unit reads the total its barriers have left: the package keeps the unit's base of it equal to that,
so `OnStatChanged` and a bar follow. Do not set that base yourself. A holder that has ended gives a barrier that has ended, with
nothing raised and no change reaction, reported in development builds.

The package shows texts, in the game's red. "miss", "parry" and a crit's landed amount (a whole number with "!", shown
when the hit lands) start over the attacker and low, where the game starts its own miss and crit text: the words a little
right of the unit, the crit's number at its x. A hit with no source shows them over the target. "block", shown when a
block leaves nothing, starts over the target like the words, as the game has no text for it. The place is what a game
check left it at. `StatsSystem.ShowTexts = false` turns all of them off at once; a miss still misses, with no text (`hit.Miss("")`).
That one switch is all there is: a map that wants other words, places or colours turns the texts off and draws its own
from a game component that reads the hit:

```csharp
public sealed class Texts : GameComponent, IDamageWatch
{
    public void OnUnitTaking(Hit hit)                    // before armor: Missed is set by now
    {
        if (hit.Missed)
        {
            hit.Target.PopText("Missed", Color.White);
        }
    }

    public void OnUnitHurt(Hit hit)                      // landed: the crit and the block are written
    {
        if (hit.IsCrit)
        {
            hit.Target.PopText((int)hit.Amount + "!", Color.Orange);
        }
        else if (hit.Blocked > 0f)
        {
            hit.Target.PopText("-" + (int)hit.Blocked, Color.Gray);
        }
    }
}

// in the map's Settings:  Components.Add(new Texts());   and, once the game has started:  StatsSystem.ShowTexts = false;
```

The order matters for `Missed`: the package makes the miss in the before-armor stage, as a game component, and game
components run in the order they were added. The package is added first, in the build's start-up step, before the map's
own `Components`, so a component listed in `Components` or added with `Game.Instance.Add` comes after it and reads
`Missed` already set. A component added before the package, or a unit's own `OnTaking`, runs earlier and sees
`Missed` false. What the example cannot tell: a parry is a miss too, so `Missed` is true for both and nothing on the hit
says which it was. A missed hit runs no later stage, so a miss is seen only before armor; `IsCrit` and `Blocked` are
seen in the landed stage (`OnUnitHurt`), where a hit blocked down to nothing still arrives with `Amount` 0.

The ability stats and cast speed take effect from the ability's next cast: a cooldown that is already running is not
touched (`ResetCooldown` and `StartCooldown` stay yours). They work on each ability's own number, so setting a stat again
never compounds, and a number the map sets itself (`ability.LiveCooldown = 12`, `LiveManaCost`, `LiveRange`) becomes
that base, which the stat then works on. That number goes with the ability, as the game's own does: an ability removed
and given back (by `RemoveAbility` or a native, a hero's skill learned again, one a morph takes and gives back) starts
from its object data, times the stats, so set it again after (in `OnLearned`, or after `AddAbility`). An ability a morph
keeps, as `AddAbility` makes it permanent, keeps it. Moonwell puts them when one of the stats changes and when the unit's abilities
or an ability's level change through Moonwell (`AddAbility`, `RemoveAbility`, `Level`, a hero learning a skill). An
ability the game gives or takes by itself, in a morph, is scaled at the unit's next such change. An item's ability is
a separate instance that the game keeps on the item (seen 12-05): the package scales it with the carrier's stats while
the unit carries the item, in its six slots, its 3.0 equipment slots or its bag, at the pick-up, at each change of the
stats, and for an item carried before the stats were set, and the drop puts the item's own numbers back. So the next carrier's stats work on the item's own numbers and
never on the first carrier's scale. Two of one item are two instances, and each is scaled and given back on its own.
A map that sets an item ability's numbers through the unit (`ability.LiveCooldown`, `LiveManaCost`, `LiveRange`)
should know that the unit-level calls reach only the instance added last: while the unit carries an item that gives
the ability, they read and set the item's, not the unit's own instance of it, if the unit has one too. The package
leaves the unit's own instance alone while the item covers it, and puts it again a moment after the drop; a number
the map sets on an item's instance while it is carried is replaced at the next change of the stats and goes with the
drop. A unit that never had
one of these stats set is never touched. A base set for a type (`Stat.CastSpeed.SetBase<Blademaster>(30)`) acts on each unit as it
comes in, for all six of these stats, as does a `From`, a `Formula` or a `CappedBy` on one of them; units already in the game get it at their next change of the stat.

Experience and gold are added by Moonwell at the kill, as the game's XP handicap (`SetPlayerHandicapXP`) does nothing
for kills. The game gives its experience and bounty when a hit kills, before the death event; Moonwell notes what each hero
and the killer's player have once every reaction to the killing hit has run, and at the start of that death event, before
any `OnKill` or `OnUnitDied` of the map runs, adds the percent of what the game gave each hero,
and of the bounty the killer's player got, as a whole number rounded half up, with each kill rounded on its own. A
negative percent takes away, down to all of it at -100. A hero's `ExperienceGain` adds to its player's, and the killing
unit's `GoldBonus` to its player's. It acts on kills made by a hit that goes through the damage package (the game's
attacks, `Damage` from code), not on `Kill()` or any death no hit made. Experience or gold the map gives itself
in `OnKill`, or in a reaction to the killing hit, is not multiplied, and the game's own bonuses (a tome, a bounty item) stay outside: the game sends no event
for them.

The limits are the game's. Its own Evasion (`ACes`), crit and bash send no event, so they stay outside the stats, and a
missed hit still gets a poison or a bash from the game: Moonwell cannot stop what the game puts on a hit. The game's own
heals send no event either, so healing bonus and a heal's crit work on `healer.Heal(...)` only, and a unit's life steal
heals through the same call. A hit with no source is never missed, parried or crit.

### Scores

A score is a whole number for each player that the map counts itself, as a kill means something else in each map:

```csharp
public static readonly Score Kills = new Score("Kills");

public override void OnUnitDied(Unit dyingUnit, Unit? killerUnit)
{
    if (killerUnit != null && killerUnit.Owner.IsEnemy(dyingUnit.Owner))
    {
        Kills.Add(killerUnit.Owner, 1);
    }
}
```

`Kills[player]` reads it, 0 until counted, and `Set` sets it. A score is not saved by itself: a save class copies what it
keeps ([Saves](#saves)); stats have `StatSet` for it ([Saving](#saving)). The game's own counts stay on its score screen,
which a map cannot add to.

## Spells

A spell is an ability class: the game keeps its button, targeting, mana and cooldown, and the class adds what the
game cannot. `OnCasting` runs as the caster starts to cast, before anything is spent, and can refuse the cast;
`OnCast` runs when it takes effect; `OnFinished` only when it runs to its end.

```csharp
public sealed class Execute : Creeps.Abilities.Channel
{
    public override void OnCasting(Cast cast)
    {
        if (cast.Target!.Life > cast.Target.MaxLife / 2)
        {
            cast.Refuse("Target must be below half life"); // the game's error line; no mana, cooldown or effect
        }
    }

    public override void OnCast(Cast cast) => cast.Caster.Damage(cast.Target!, 500f);

    public override void OnFinished(Cast cast) => cast.Caster.Owner.Print("The channel ran its whole time.");
}

hero.AbilityOf<Execute>().ResetCooldown();
```

- `OnCasting` gets the cast `OnCast` gets later, with its target, place and level. `cast.Refuse(text)` stops the
  caster, shows the text to its owner where the game shows its errors, with the sound, and spends nothing; empty text
  shows no line. Anywhere but `OnCasting` it is too late, and a development build reports it.
- A cast stopped before it takes effect ends with no `OnCast`. `OnFinished` runs before the cast ends, when a channel
  ran its whole time or another spell its casting animation; one stopped early, by a stun, an order or a death, ends
  without it.
- A cast says how it went: `cast.Ended += c => ...` runs once as it ends, with the cast, at the spell's end, at the
  caster's next cast, at a refusal or when the caster leaves. There `TookEffect` is false for a cast stopped before its
  effect, which spent nothing, and `RanToEnd` is true for one that reached its finish, as `OnFinished` did. A spell
  with no finish, as Mirror Image, ends with `RanToEnd` false.
- `cast.CastSeconds` is the spell's casting time at the cast's level, the seconds the caster goes on casting after the
  effect before it finishes (Flame Strike's 1.33), and `cast.ChannelSeconds` how long it channels: the follow through
  time of a spell based on Channel (`ANcl`), declared or from World Editor; any other spell reads 0, as the game's
  own channels, Blizzard and Starfall, have no such time (the game's field reads another spell's first number: Flame
  Strike's damage). Both are read from the game, so a field a map changes counts; `ability.LiveCastTime` reads the casting time at
  the ability's level now, beside the declared `CastTime`.
- `OnCasting`, `OnCast` and `OnFinished` run on the ability class only. The caster's `OnCast` and the game's
  `OnUnitCast` hear the effect; the caster's `OnCasting` and the game's `OnUnitCasting` hear the start, for abilities
  with no class too (see the unit's reactions above). A dummy's cast runs none.
- Cooldown and mana, per unit: `CooldownLeft` reads what is left; `StartCooldown(seconds)` starts it at any length,
  shown on the button, and 0 makes the spell ready, as `ResetCooldown()` does. `LiveCooldown` and `LiveManaCost` read
  and set the full cooldown and the cost at the ability's level now, for its next casts, where the declared fields
  `Default.Cooldown` and `Default.ManaCost` set every unit's in the constructor; a level gained later has its own. On a unit without
  the ability they read 0 and setting does nothing; a development build reports it. `LiveRange` does the same for the
  cast range, as the game's `ABILITY_RLF_CAST_RANGE`.
- Each of the three keeps the ability's own number for each level as its base, read from the game the first time it is
  needed. A number you set becomes that base, and a percent from a package (the cooldown reduction of
  `Moonwell.Stats`) multiplies the base into what the game gets, so putting a percent again never compounds it. What
  the three read is always what the game has, scaled. The game's numbers go with the ability: one removed and given
  back has its object data's again (seen 12-02), so `RemoveAbility` forgets the bases, and a package's next put reads
  the base again when the game no longer has the number last put (a removal by a native, a morph, the game's own
  relearning, or a native that set it). That check costs no call to the game: a put reads the game's number anyway,
  and a read checks nothing.
- `ability.CanTarget(target)` asks whether the spell's order would take a unit, before trying it: its Targets Allowed at
  its level on this unit, level 1's when the unit lacks it (for a `CastOn`), read against the target live. A list with
  no owner takes any; neutral is Neutral Passive's units, Neutral Hostile's count as enemies, friend is the player's own
  and its allies' but not the caster, and notself every owner but the caster. A list that names neither alive nor dead
  takes the living, and neither vulnerable nor invulnerable the vulnerable; an empty list takes ground, air and
  structures. A spell-immune unit is always refused. It does not ask `CanCast` (mana, cooldown), the range, sight, or a
  spell's own rule beyond its list, such as Holy Light harming only the undead:
  `if (unit.AbilityOf<HolyLight>().CanTarget(ally) && unit.CanCast<HolyLight>()) { unit.OrderOn("holybolt", ally); }`. The natives
  read no ability's list, so the build writes them into a map whose code calls `CanTarget`, for the abilities its code
  names, those of its object files and every standard ability, so one a unit has only through `LiveAbilities` answers
  too. The standard ones cost about 9 to 13 KB of the map's script, before the map's compression. Another ability
  answers false, and a development build reports it.
- `unit.LiveAbilities` is the abilities the unit has in the game now, not the ones its type starts with, as the same objects `AbilityOf` gives, in the game's
  order. It is a new list each read, so a loop may add or remove abilities. Moonwell's own helper abilities are not in
  it: the three bonus abilities the stats use, a buff's carrier and its game buff, and the game buffs a buff class of
  the map watches. A carried item's ability counts, as `HasAbility` says. It makes the object of an ability not asked
  for before, so it is not for `Local.For` code. A declared unit class's `Abilities` is the other thing: the abilities
  its type starts with, in its object data. An ability the unit loses or gains through a morph, or another change the
  game makes itself, is in the list at the next read, but no notice comes for it.

  ```csharp
  foreach (var ability in hero.LiveAbilities)
  {
      if (ability.LiveCooldown > 30f) { ability.LiveCooldown = 30f; }   // every ability the hero has, cooldowns capped at 30
  }
  ```

## Casting real spells

A unit, or a player with no unit, casts any spell through a hidden dummy: a Storm Bolt from a hero's passive, a trap's
Flame Strike, an item's Polymorph. The spell is the game's own, with its looks, immunities and rules.

```csharp
public sealed class Tempest : Creeps.Abilities.Channel
{
    public override void OnCast(Cast cast)
    {
        Unit.CastOn<Human.Abilities.StormBolt>(cast.Target!, cast, level: Level);
        Unit.CastAt<Human.Abilities.Blizzard>(cast.X, cast.Y, cast); // stops when this cast ends
    }
}

Player.NeutralAggressive.CastAt<Human.Abilities.FlameStrike>(x, y, Game.Instance);
```

- `CastOn<T>(target, scope, level: 1)` casts at a unit, item or destructable, `CastAt<T>(x, y, scope, level: 1)` at a
  place, and each takes an id too: of the map's own abilities, declared or from World Editor, or of a standard one its
  code names as a class. A spell with no target (Thunder Clap) is cast around the target or the place. They
  answer as the game does: false for a target the spell can't take (an ally for an enemy spell, a spell-immune or dead
  unit), a spell the player hasn't researched, a unit cast for that is gone, or a scope that has ended.
- The dummy stands at the unit cast for, so a missile flies from it, and the spell's range, mana and cooldown are taken
  off the dummy's own copy: the unit spends none and needn't have the spell. Hero skills cast at any level they have.
- The spell's buff, hits and kills are the unit's: a spell buff's `Source`, a hit's `Source` (the unit's
  `OnDealtDamage` runs), and the killer in `OnDeath`, `OnKill` and `OnUnitDied`; the game gives the bounty and
  experience to its player. A player's cast names no unit: the `Source` and the killer are null.
- A dummy's cast runs no cast reaction: not the spell class's `OnCast`, not the unit's, not `OnUnitCast`. Call a spell's
  own code directly.
- Ending the scope stops what the dummy still does, a channel; a missile or a wave already on its way still lands. A
  channel also stops when the unit cast for changes hands, as the unit's own would.
- A target in the player's fog is seen for the instant of the cast: its ground stays explored afterwards, and the game
  shows it for a moment as the spell lands. An invisible target is refused, as for any caster.
- A spell that needs research the player lacks is refused, and a development build says which; a copy without the
  requirement casts:
  ```csharp
  [ObjectId("A0P1")]
  public sealed class DummyPolymorph : Human.Abilities.Polymorph
  {
      public DummyPolymorph() { Default.Requires.Remove<Human.Upgrades.SorceressAdeptTraining>(); }
  }
  ```
- A spell aimed at its caster lands on the dummy: one whose targets are only "self" is reported in a development build,
  and one with no target that acts on its caster alone (Avatar, Divine Shield) does nothing useful.
- The dummy is a unit type the build declares when the map's code names `CastOn` or `CastAt`, with the id `hMWd`, which
  no class or object of the map may have. Map code never meets a dummy: no `OnUnitCreated`, no order reactions, no object
  from `Unit.Of`. A dummy keeps its player until its spell is over (its channel, its duration and its missile's
  flight), as a hit names its source when it lands, and goes with its unit when the unit changes hands.
- A map that has a dummy unit type of its own names it in `Map.cs`, `CasterDummy = "h000";`, and the build then declares no
  `hMWd`: the casts use that type. The id is four characters, and a unit type of the source map's files, a declared
  class's or a game unit's (the build stops for any other). Moonwell changes nothing in the type, so it needs what `hMWd`
  has: the Locust ability only (it can't be selected or targeted, and it is not counted as an attacker or a worker), no
  model (`.mdl`) and no shadow, no attack, no collision, movement of 0 (flying, so it stays where it stands), no cast
  animation time (cast point and backswing 0), no mana or food use, hidden on the minimap, and a sight radius of 0, so
  that a dummy left standing reveals nothing. The build does not check the type for any of these. The map's code never
  meets a unit of that type either, as with `hMWd`.
- The calls change what every machine shares, so they are not for `Local.For`.

## Summons

`unit.Summon<T>(x, y, seconds, scope)` makes a unit of class `T` for the unit's player, as the game's summons are: it
has the summoned type, so a dispel hurts it (Dispel Magic took 200 life), and with seconds above 0 the game's timed
life and its bar, which kills it with no killer when it runs out. `Summon(typeId, ...)` takes an id.

```csharp
public sealed class CallWolves : Creeps.Abilities.Channel
{
    public override void OnCast(Cast cast)
    {
        // At most three wolves from one shaman: a fourth kills the oldest. They die with him too.
        cast.Caster.Summon<SpiritWolf>(cast.X, cast.Y, 60f, this, limit: 3, diesWithSummoner: true);
    }
}

public sealed class Howl : GameComponent
{
    public override void OnUnitSummoned(Unit summoningUnit, Unit summonedUnit) => summoningUnit.Owner.Print("A summon!");
}
```

- `summon.Summoner` is the unit that summoned it, and `unit.Summons` the living ones it summoned, oldest first. The
  game's own summons (a Water Elemental, Feral Spirit's wolves, an illusion) are linked too, from the game's summon
  event, once the map's code reads `Summoner` or `Summons` or a reaction below is written; a dummy's spell links them
  to the unit it cast for.
- A summon dies when its scope ends, as when its time runs out, and leaves its corpse; it is not removed. Made in a
  scope that has ended, it dies at once and runs no reaction. With `diesWithSummoner: true` it dies when its summoner
  dies or leaves the game; otherwise it lives on, as a Water Elemental outlives its Archmage.
- `limit:` above 0 keeps at most that many of the class from that summoner: a summon past it kills the oldest.
- `OnSummon(Unit summonedUnit)` runs on the summoner's class, then its components, then `OnUnitSummoned(summoningUnit,
  summonedUnit)` on the game's components and the summoner's player's, for a summon by code or by the game. The summon's
  own `OnCreated` and `OnUnitCreated` run first, while its `Summoner` is still null.

### Pets

`hero.Pet = wolf` marks any unit as another's pet, summoned or not, and `wolf.Master` is then the hero. It only links the
two: the pet's orders, owner and life are the map's. Kit's `PetFrame` shows it ([HUD parts](#hud-parts)).

```csharp
hero.Pet = hero.Summon<SpiritWolf>(hero.X, hero.Y, 0f, this);

public sealed class PetCard : UnitComponent
{
    public override void OnPetChanged(Unit? before) => Unit.Owner.Print(Unit.Pet == null ? "Your pet is gone." : "A new pet!");
}
```

- A unit has one pet and one master: a new pet replaces the old one, which lives on with no master, and a pet given to
  another master leaves the first. `hero.Pet = null` lets it go.
- `Pet` is null again once the pet dies, after the death's reactions, or leaves the game. A master that dies keeps its
  pet, for a hero that is revived; one that leaves the game frees it, with no reaction.
- `OnPetChanged(Unit? before)` runs on the master's class, then its components, then `OnUnitPetChanged(unit, before)` on
  the game's components and the master's player's, once for each change, with `Pet` already the new one. When a pet
  moves from one master to another, the old master's run first.
- A unit as its own pet, a pet that is dead or gone and a master that has left the game throw a `MoonwellException`.

## Special effects

A special effect is a model the game draws at a point or on a unit: a glow while a buff lasts, a ring when a spell is
cast. It is in the scope named where it is made, and ends with it.

```csharp
public sealed class Blessed : Buff
{
    protected override void OnAdded() // once: OnApply runs again at each refresh
    {
        Unit.AddEffect(@"Abilities\Spells\Human\InnerFire\InnerFireTarget.mdl", AttachPoint.Overhead, this);
    }
}

SpecialEffect.PlayOnce(@"Abilities\Spells\Human\ThunderClap\ThunderClapCaster.mdl", x, y); // made and gone at once
var mark = SpecialEffect.Create(@"Abilities\Spells\Other\TalkToMe\TalkToMe.mdl", x, y, this, shownTo: caster.Owner);
mark.Height = 60f;
After(3f, mark.End);
```

| SpecialEffect | |
|---|---|
| `X`, `Y`, `Height`, `PlaceAt(x, y)` | read and set; `Height` is above the ground and stays so as it moves; on a unit's effect `X` and `Y` read the unit's place, `Height` 0, and setting does nothing |
| `Facing`, `Pitch`, `Roll` | read and set, in degrees; `Facing` reads 0 to 360 as a unit's does, and a positive pitch noses it down |
| `Scale`, `AnimationSpeed` | read and set, 1 unless set |
| `Tint` | read and set, a `Color`; its alpha is the model's opacity; white unless set |
| `TintFor(color, viewer)` (since 0.35.0) | tints the model for one player: every machine makes the call, in `Local.For` too, and only the viewer's asks the game, so the others see the effect as it was; `Tint` does not change. It makes no handle on any machine (seen 12-11); whether the game draws it for that player only has not been checked in the game |
| `TeamColor` | read and set, a `Player`: the model's team-coloured parts are drawn in that player's colour; null unless set, and setting null does nothing |
| `PlayAnimation(name)`, `QueueAnimation(name)` | by name: `Animation.Stand`, `Animation.Attack`, or any name the model has (`"attack slam"`); the name picks exactly, so `"morph"` is the plain one and `"morph alternate"` the other |
| `PlayAnimation(type)` | by kind: `AnimationType.Morph`, `AnimationType.Attack`; which of that kind plays goes by the effect's sub-animations, so with none it is the plain one |
| `AddSubAnimation(sub)`, `RemoveSubAnimation(sub)`, `ClearSubAnimations()` | `SubAnimation.Alternate`, `Gold`, `Defend` and the rest of the game's: the word after the kind in an animation's name; with `Alternate` added, `AnimationType.Morph` plays "Morph Alternate" |
| `PlaysDeath` | true unless set; false makes it vanish at once instead of playing its death |
| `Model`, `Unit`, `AttachPoint`, `IsShownTo(player)` | read |
| `Handle` | the game's effect, for anything Moonwell does not do: stretching by axis |

- `End()` ends an effect, and its scope's end does too. It plays its death animation, the way the game's effects go,
  unless `PlaysDeath` is false. A model with no death animation stands about 4 to 5 seconds before it goes, so set
  `PlaysDeath = false` for one to go at once. An effect on a unit also ends when the unit ends, if that comes first.
- `unit.AddEffect(model, point, scope)` puts one on a unit, at an attachment point of its model, and it follows the
  unit; it stays over the corpse when the unit dies, until the corpse goes. `AttachPoint` has the common points
  (`Overhead`, `Origin`, `Chest`, `HandLeft`, `WeaponRight` and the rest) as the text the game takes, so any other text
  works too (`"chest mount"`); Moonwell does not check it, and at a point the model lacks the game draws nothing. Effects on items
  and destructables are not drawn, so only units have it.
- `SpecialEffect.PlayOnce(model, x, y)` and `unit.PlayEffectOnce(model, point)` play one once: it is made and ended at
  once, and the game shows its death. One that needs a scale or a tint first is made with `Create`, set, and `End()`ed.
- `shownTo: player` on any of them shows it to that player only: the other machines make it with an empty model, so the
  game's handles stay the same everywhere. Who sees it cannot change later. Seen in single player; with two players it
  is not checked yet.
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting and making are
  not.
- An effect made on a cast with no channel time can end in the instant it is made, and show only its birth and death:
  make one that should last on the ability, as `mark` above, and end it with `After`.
- With `Moonwell.Maths`, `effect.Position()` and `effect.PlaceAt(vector)`.
- Missiles keep their own: `Model`, `Scale`, `Tint` and `AddEffect` on the missile, and `missile.Effect` for the rest.

## Floating text

Floating text is words the game draws at a place or over a unit: a damage number, gold, a label. As with effects, one
is played once or held in a scope.

```csharp
target.PopText("-" + (int)hit.Amount, Color.Red);                          // rises, fades and goes by itself
FloatingText.Pop("+25", x, y, Color.TooltipGold, shownTo: killer.Owner);   // for one player

var label = boss.AddText("Enraged", this);                                  // follows the unit
label.Color = Color.Red;
var sign = FloatingText.Create("Shop", x, y, Game.Instance);
sign.Duration = 3f;                                                         // goes after 3 s,
sign.FadeOut = 1f;                                                          // fading over the last 1
sign.Effect = TextEffect.Rainbow();                                         // its colours turning by themselves
```

| FloatingText | |
|---|---|
| `Text`, `Size`, `Color` | read and set; `Size` is World Editor's font size, 10 unless set; `Color`'s alpha is the opacity a fade lowers from |
| `Height`, `PlaceAt(x, y)` | read and set; above the ground at a place, above the health bar on a unit (0 is just over it); `PlaceAt` does nothing on a unit |
| `Speed`, `Angle` | read and set; how fast it moves by itself, a second, and which way in degrees (90, the default, is up the screen) |
| `Duration`, `FadeOut` | read and set; the seconds from when it was made to when it ends by itself (0, the default, lasts until ended), and the seconds before that end over which it fades |
| `Effect` | read and set; a `TextEffect` that moves its colours by itself, null unless set ([Colours and text](#colours-and-text)) |
| `Unit`, `IsShownTo(player)`, `IsVisibleTo(player)` | read |
| `SetVisible(player, bool)` | hides the text from one player and shows it again |

- `FloatingText.Pop(text, x, y)` and `unit.PopText(text)` play one once: it rises 64 a second, lasts 2 s and fades over
  the last 1. A colour follows the text, and `shownTo:` a player. A unit's starts above its health bar and rises from
  there.
- `FloatingText.Create(text, x, y, scope)` and `unit.AddText(text, scope)` hold one in a scope, which ends it when it
  ends, as `End()` and its `Duration` do. A unit's follows the unit, stays over its corpse after a death, and ends when
  the unit ends, if that comes first. It does not move by its `Speed`.
- Text on a unit shows only to the players who see the unit: in the fog, invisible, or inside a transport, it is
  hidden. A Pop is checked when it is made, a held text as it follows, so it shows again when the unit comes out.
- `shownTo: player` makes the text on that player's machine only, so each player has the game's room for text to
  themselves. A text takes no handle id (seen in single player); with two players it is not checked yet. Who it was
  made for cannot change later.
- `text.SetVisible(player, false)` hides a text made for everyone from one player, and `true` shows it again, as often
  as the map likes. Every machine makes the call; only that player's machine changes what the game draws, and no text
  is made, so the machines stay in step. `IsVisibleTo(player)` reads the result on every machine: the text is visible
  to a player it was made for and not hidden from. It never shows a `shownTo:` text to another player. A hidden text
  keeps its words, colour, place and end, and one on a unit shows only when this and the unit's sight allow it.
- Moonwell times and fades every text itself, on the timers' clock, and never lets the game end one: the game gives an
  ended text's number to the next text made, and a late end would take that one. 120 texts at once all showed; the
  game's old limit of 100 was not seen.
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting and making are
  not.

## Sound and music

```csharp
Sound.Play(@"Sound\Interface\Rescue.wav");                  // 2D, everyone
Sound.Play(path, x, y, volume: 60);                         // 3D at a place, once
unit.PlaySound(path, heardBy: unit.Owner);                  // 3D on the unit, one player

var hum = unit.AddSound(@"...\Loop.wav", this);             // loops, follows the unit, ends with the scope
hum.Volume = 50;
hum.FadeOut = 1f;

Music.Play(trackA, trackB, trackC);                         // a playlist
Music.Play(new[] { trackA, trackB, trackC }, shuffle: true);
Music.PlayOnce(victory);                                    // cuts in once, then the playlist goes on
Music.PlayLabel("Music");                                   // one of the game's own music labels, the tileset's music
Music.Stop();
Music.SetVolume(60);
```

- `Sound.Play(path)` plays a file once, 2D, as loud on the whole screen; `Sound.Play(path, x, y)` 3D at a place, and
  `unit.PlaySound(path)` 3D on a unit, which it follows. `volume:` is 0 to 100. The game frees each when it has played.
- `Sound.Create(path, scope)`, `Sound.Create(path, x, y, scope)` and `unit.AddSound(path, scope)` loop until their scope
  ends, as `End()` does, or the unit ends. `Volume` (0 to 100) and `FadeOut` (0.5 s unless set, 0 to stop at once) are
  read and set, as on the physics package's `LoopingSound`, and `PlaceAt(x, y)` moves one at a place. The fade runs on a
  timer of the game's, so it outlives the scope.
- `Sound.FromLabel(path, label, milliseconds, scope)` is World Editor's `InitSounds` pattern with no Sound Editor
  entry: a sound made ahead from a file, a label of the game's sound table (the name `SetSoundParamsFromLabel` takes, which gives its volume,
  pitch, distances and channel) and its length in milliseconds.
  It returns a `PreparedSound` to play again and again with `Play()`, `PlayAt(x, y)` and `PlayOn(unit)`, `Stop()` it,
  and set its `Volume` (0 to 100); it ends, stopped and freed, with its scope. It is 3D unless `is3D: false`, and
  `heardBy:` works as below. The game has one sound of it, so playing it while it plays starts it again. The length
  is yours to give: the game reads none from the file for this (`Music` does, on the first person's machine). The pattern
  is World Editor's own, but that a sound made this way plays again after it has finished, and that `Stop` followed by
  a play works, are not checked in the game.
- `heardBy: player` plays it for that player only: every machine makes and plays the sound, the others at volume 0, so
  the game's handles stay in step. Reads give what the map set, the same on every machine.
- `Music.Play` plays one file again and again, or a playlist: its files in order from the first, then again.
  `shuffle: true` mixes the order once, with the game's random numbers, on every machine. Moonwell plays a playlist
  itself, one file at a time, each for its length: the game's own list plays once from a place it picks, then goes back
  to the map's music (seen). The lengths are read on the first person's machine and shared, so the first file plays at
  once and the next comes at the same moment on every machine. The music goes on while the game is paused, and the
  playlist moves on when play does; it goes on after a saved game loads (seen).
- `PlayOnce` cuts in with a file that plays once, on Moonwell's clock too; the playlist then goes on from the file it is
  at, and with no playlist the music stops. It is not the game's own cut-in (`PlayThematicMusic`), after which a stop
  did not hold (seen). `Stop()` fades the music out, the file played once included; `Stop(fadeOut: false)` stops it at
  once. After a stop the map has no music until the next `Play`, its own included.
- `Music.PlayLabel("Music")` plays one of the game's own music labels, such as `"Music"`, the tileset's music that a map starts with: the game plays and shuffles its own playlist for the label (seen, `SetMapMusic("Music", true, 0)` then `PlayMusic("Music")`). Moonwell asks for it once and runs no clock, as a label has no file or length; a file played once cuts in over it, the label goes on after, and `Play` or `Stop` ends it. A label is not a file name: `Play("Music")` asks the game for a file of that name, which it does not have.
- Every `Music` call takes `heardBy:` too, which changes the music for that player only; the others' stays as it is.
- A file of the map's own goes in `assets/` ([Assets](#assets)). A path to one of the game's sounds works with `.wav`,
  `.flac` or `.ogg` alike.

## Weather, lightning, vision and the minimap

Weather, lightning, a player's vision and minimap icons are in the scope named where they are made, and end with it,
as effects do. Places are plain numbers: a rect is its left, bottom, right and top edges.

```csharp
var rain = Weather.Create(WeatherKind.LordaeronHeavyRain, this);               // the whole map
Weather.Create(WeatherKind.NorthrendLightSnow, -2048f, -2048f, 0f, 0f, this);  // a rect
var drain = Lightning.Between(LightningKind.DrainLife, caster, target, cast);  // follows both, ends with the cast
Lightning.PlayOnce(LightningKind.ChainLightningPrimary, caster, first);        // one hop
var sight = player.Reveal(x, y, 600f, this);
player.Hide(x, y, 600f, this, black: true, overUnits: true);
Game.Ping(x, y);
var skull = boss.AddMinimapIcon(MinimapIcon.Boss, Color.Red, this);
```

- `WeatherKind` names the game's 48 weathers (rain, snow, wind, dungeon fog, rays of light, energy fields and the
  rest), and any id of the map's own Weather.slk works too. `Weather.Create(kind, scope)` covers the whole map,
  `Weather.Create(kind, left, bottom, right, top, scope)` a rect.
- `Lightning.Create(kind, x1, y1, x2, y2, scope)` draws one between points, which `MoveTo` moves;
  `Lightning.Between(kind, from, to, scope)` one between units, moved every 1/32 s, which also ends when either unit
  ends. Each end is drawn `FromHeight` and `ToHeight` (60 unless set) above the ground, or above a unit's feet and
  its flying height. Of the game's looks, Drain Life, Drain Mana and Aerial Shackles stay drawn; Chain Lightning,
  Healing Wave, Spirit Link, Mana Burn, Mana Flare, Forked Lightning and Finger of Death fade at once by themselves
  (seen), so they are for `Lightning.PlayOnce`, which draws one and removes it 2 s later. `LightningKind` says which
  each is; the rest are not seen yet.
- `WorldImage` (since 0.35.0) is a flat picture the game draws on the ground from a texture: `WorldImage.Create(texture, x, y, width,
  height, scope)` places it by its centre in a scope, which ends it. `MoveTo(x, y)` moves it, `SetColor(red, green, blue,
  alpha)` colours it (0 to 255), `Layer` sets the game's image type (`WorldImageLayer`: selection, indicator, occlusion
  mask, ubersplat), `RenderAlways` (true unless set) draws it out of the camera's sight too, `AboveWater` asks for it to
  be drawn above the water and `Shown` turns it off and on. `shownTo: player` makes it on every machine and shows it at
  that player's alone, as weather is. The game has no call to size an image, so `Resize(width, height)` destroys the
  game's image and makes another with all that was set on it, and `Handle` is the new one. A width or height below 0 is
  refused; the game makes an image of a size of 0, and takes the four layers (seen 12-11). A path the game cannot read
  gives an image that draws nothing, with no error, and showing or destroying it does not crash (seen 12-11): check the
  path when nothing shows. The texture needs a transparent edge, which is the community's word and not checked in the
  game, as are which layer draws over which, `AboveWater` and whether a saved game's load keeps an image.
- Every player sees a lightning, in the fog and the black mask too (seen), so a link to a unit in the fog shows where
  it is. The game drew no colour set on a Drain Life bolt (`SetLightningColor` answered true and read the colour back, but
  the bolt looked the plain one beside it, 3.0.1.24371), so there is no shown-to for who sees it, and a colour is a
  request that may do nothing:
  `bolt.SetColor(new Color(255, 0, 0, 128))` asks the game for a colour and alpha for everyone, and `bolt.SetColor(255, 0,
  0, 128, viewer: player)` for one player only (every machine keeps it, only that player's machine asks the game, so the
  others see the bolt as it was). `bolt.Colour` reads the one set for everyone, white until set. The colours are set
  again, in the order they were, on a bolt Moonwell makes again after a load. **Not checked in the game:** whether a bolt
  made for a flat line (`FromHeight` and `ToHeight` 0) is drawn in the colour, or in the colour only for that viewer;
  a Drain Life bolt was not.
- `player.Reveal(x, y, radius, scope)` lets the player see a circle, `Reveal(left, bottom, right, top, scope)` a rect
  and `Reveal(scope)` the whole map; allies who share the player's vision see it too (seen). The ground stays explored
  after. `player.Hide` covers a place in fog, or in the black mask with `black: true`; `overUnits: true` asks the game
  to cover what the player's units see there too: it beats a Reveal or Hide without it (seen). Of a player's visions on
  one place, the newest wins: the game itself keeps the oldest once it recomputes the fog, so each new vision makes the
  player's older ones that share ground with it, or with one that does, and so on, again after its own, in the order
  they were asked (seen for two that meet; a chain of three is not checked in the game). A vision that shares ground
  with none of the player's others is added alone, with no fog modifier ended or made again.
- `Game.Fog` and `Game.BlackMask` turn the fog of war and the black mask off and on for every player. With the fog off
  and the mask on, the ground a player has not explored is still black (seen). For one player, reveal the whole map:
  `player.Reveal(this)`.
- `Game.WorldBounds` is the rect of the whole map, as the game gives it, a `PlacedRegion` with `Left`, `Bottom`, `Right`
  and `Top` (it converts to `Bounds` where the maths package is used). It is the same on every machine.
- `Game.Ping(x, y)` pings the minimap for everyone and `player.Ping(x, y)` for one player, in white for 3 s unless
  given a colour and seconds; they change nothing in the game, as `Print` does. `PingStyle.Flashy` adds rings, and
  `PingStyle.Attack` is the game's red warning ping. A pure red (255, 0, 0) is drawn 254, 0, 0, as `Blizzard.j` does,
  since the game would make it the warning ping.
- `player.PanCamera(x, y)` pans that player's camera at the game's own glide, and `player.PanCamera(x, y, seconds)` over some
  seconds (0 is at once); it moves only that player's camera, so it is safe anywhere. A map that only pans needs no
  `Moonwell.Input`; its `player.Camera().PanTo(x, y, seconds)` is this same call. In tests, `world.CameraPans` lists each pan
  with its player.
- `MinimapIcon.Create(path, x, y, color, scope)` puts an icon on the minimap and `unit.AddMinimapIcon(path, color,
  scope)` one that follows a unit and ends when the unit ends. `MinimapIcon.QuestGiver`, `QuestObjective`,
  `QuestBonus`, `QuestTurnIn`, `Boss` and `ControlPoint` are the campaign's, the same in HD and SD, and any model works.
  An icon shows over the fog and the black mask, as the campaign's do.
- `shownTo: player` on weather and icons shows them to that player only: every machine makes them and turns them on
  (weather) or leaves them shown (icons) at that player's alone, so the game's handles stay the same everywhere. Seen
  in single player; with two players it is not checked yet.
- Reads give what the map made, the same on every machine; making, setting and ending are not for `Local.For`, and
  pings are fine anywhere. `Handle` on each is the game's, for anything Moonwell does not do.

## Damage

`OnDamaged` sees a hit after armor. `source.Damage(target, 10f)` deals damage from code, as a spell does: magic,
of the spells attack type. `DamageKind.Fire`, `attackType:`, `isAttack:`, `ranged:`, `sound:` and `tag:` (read back as
`damage.Tag`) change it. The reactions run inside the call, which returns the damage they saw, or null when the game
dealt nothing. In a unit's own class, write `this.Damage(target, 10f)`: `Damage` is an extension method, which C# finds
only after a dot, so a bare `Damage(...)` binds to the type `Damage` and is error MW0050 beside the compiler's CS1955 (attack 1's base
damage is the field `Default.Damage`).

For more, add the `Moonwell.Damage` package to the project, at the same version as
Moonwell (the template's `.csproj` has the line, commented). The build starts it once the map's code uses one of its
types, and a map that does not carries none of its code. Its reactions come through interfaces, which a unit's class,
its components and buffs implement, writing only the methods they need as public methods:

```csharp
public sealed class Shield : Buff, IDamageTarget
{
    public void OnTaken(Hit hit) { hit.Amount *= 0.5f; }
}
```

The game sends two events for each hit. Before armor, the hit has its full amount and its types can still change;
after armor, the target's armor has cut it and only the amount can change. The life drops after that. Armor cuts only
`DamageKind.Normal`, what attacks deal, so `source.Damage`'s magic is not cut.

| Stage | When | `IDamageSource` | `IDamageTarget` | `IDamageWatch` |
|---|---|---|---|---|
| Before armor | the hit starts | `OnDealing` | `OnTaking` | `OnUnitTaking` |
| After armor | armor has counted | `OnDealt` | `OnTaken` | `OnUnitTaken` |
| Lethal | the hit would kill | `OnKilling` | `OnDying` | `OnUnitDying` |
| Landed | 0 s later, the life has dropped | `OnLanded` | `OnHurt` | `OnUnitHurt` |
| Burst | 0 s later, once per source | `OnBurst` | | `OnUnitBurst` |

- Each stage runs the source and its components, then the target and its components, then the game's components that
  implement `IDamageWatch`, then the target's player's and the source's player's (once when one player owns both; the
  burst, the source's player's only). A damage meter of every hit goes on a game component; one that only adds up what
  each hit dealt needs no package: core's `OnUnitDamaged(Damage)` on a game component sees every hit after armor.
  `OnDamaged` and `OnDealtDamage` still run, first in the after-armor stage.
- A `Hit` has the amount, `Original`, `IsAttack`, `IsSpell`, `IsMelee`, `IsRanged`, `IsCode` and `Tag`. Before armor
  a reaction may also change `DamageKind`, `WeaponSound`, `AttackType`, the target's `DefenseType` and its `Armor` for
  this hit; the target has its own defense type and armor back afterwards. A `DamageKind` or `WeaponSound` the game
  has no number for, such as a cast of 99, is refused: a development build reports it, and the hit keeps the one it had.
- The lethal stage sees the life after any hit the after-armor reactions dealt, such as an on-hit bonus, and after any
  hit an earlier lethal reaction dealt. `hit.Spare()` keeps the target alive, and the lethal reactions after it no
  longer run. In the landed stage `hit.Killed` tells whether this hit was the one that killed.
- `source.Damage(...)` goes through the stages too, and what it returns is the `Hit`: `(Hit?)source.Damage(target, 10f)`.
  It is null when the hit dealt nothing, as when spell immunity stops it; such a hit runs before armor only.
- Every hit made while a reaction runs belongs to the hit it reacted to, whether it comes from `source.Damage`, a native
  or an area. A chain ends at 8 hits by default (configurable per map via `Hit.MaxChain`), so two units that hit each other back never loop: a hit beyond the cap
  throws from `source.Damage` (which ends that reaction with its error), and one from the game is set to 0 and reported.
- A hit of 0 that the game starts and that is no attack, such as Storm Bolt's first, or Firebolt's before and after its
  real one, runs no reaction of the package; `OnDamaged` still sees it. An attack of 0, and a hit of 0 from
  `source.Damage`, are not silenced.
- A reaction the package would never call is an error, MW0036, for the heal interfaces (`IHealSource`, `IHealTarget`,
  `IHealWatch`) and the physics interfaces (`IPushTarget`, `IMissileTarget`) as for these: one that is not public or takes another parameter, a
  public one a letter off a reaction's name, a name from before 0.3, a reaction in a unit or component without its
  interface, or an interface on a class the package does not call it on. `#pragma warning disable MW0036` keeps a
  helper's name.

A miss, the marks and area hits:

- `hit.Miss()` before armor makes the hit a miss as the game's own look: the amount is 0, the weapon sound is none,
  `hit.Missed` is true and a red "miss" shows over the source, as the game shows its own (over the target for a hit with
  no source). `hit.Miss("dodge")` shows another word, `""` none. The
  rest of that stage's reactions still run and can read `Missed`, and setting `Amount` on the hit does nothing. No later
  stage runs for it, nor `OnDamaged` and the rest of core's family, and it takes no life; a burst still lists it. Called
  later than before armor, it is reported and does nothing. The game's own on-hit effects, such as a poison or a bash,
  still land on a missed hit, which Moonwell cannot stop, and the game's own Evasion sends no event, so it stays outside.
- `hit.IsCrit` is a mark for a before-armor reaction to set and later stages to read. `hit.Blocked` and `hit.Absorbed`
  are plain amounts, 0 unless a reaction writes them, for a map's texts and bars; nothing in the package reads them.
- `source.Damage(target, 10f, area: true)` marks the hit as one of an area's, which `hit.IsArea` reads; `power:` (1
  unless given) is carried as `hit.Power`. The spell templates mark the hits of a blast, a pulse, a dash, a wave and a
  leap as an area's, and those of a bolt and a chain jump not. A hit the game made reads false and 1, so the game's own
  splash cannot be told.

### Heals

`healer.Heal(target, 120f)` heals through two stages of its own, with `tag:` as for a hit. It returns the `Heal`, or null
for a target that is dead or gone, or an amount of 0 or less. The first stage runs before the life is set and may change
`Amount`; then the life is set, never past the most life; the second stage sees `Done`, the life that went in, and
`Over`, the part that did not fit. Setting `Amount` in the second stage does nothing. `heal.IsCrit` is a plain mark, as
on a hit.

| Stage | When | `IHealSource` | `IHealTarget` | `IHealWatch` |
|---|---|---|---|---|
| First | before the life is set | `OnHealing` | `OnReceiving` | `OnUnitReceiving` |
| Second | the life is set | `OnHealed` | `OnReceived` | `OnUnitReceived` |

- The interfaces go on the same classes as the damage ones, and run in the same order: the source and its components,
  the target and its components, the game's, the target's player's, then the source's player's. A hit's reactions never
  see a heal, nor a heal's a hit.
- A heal made from a reaction, or a hit made from a heal's reaction, belongs to the chain that reaction is in, and the
  `Hit.MaxChain` cap (8 by default) counts both: the next `Heal` or `Damage` beyond it throws.
- `unit.Life += 10f` stays raw, with no reaction, and the game's own heals send no event, so they stay outside.

## Maths

Add the `Moonwell.Maths` package (the template's `.csproj` has the line, commented) for vectors, angles, easing,
bounds, polygons and raycasts. A map that does not reference it carries none of its code.

```csharp
var start = target.Position();
var end = start.Offset(caster.AngleToPoint(target), 300f);
target.PlaceAt(Vector2.Lerp(start, end, Ease.OutQuad(t)));
```

- Angles are degrees, as `Facing`: 0 along +X, 90 along +Y. `MathF.Sin` takes radians; use `Angles.Sin`.
- y grows north, where Godot's grows down the screen: `Vector2.Up` is `(0, 1)` here and `(0, -1)` there, and `Rotated`
  and `Cross` turn the other way on the screen. In a `Vector3`, height is Z, as in the game's natives; Godot's is Y.
- `Vector2`, `Vector3`, `Bounds`, `Ray` and `RayHit` are values that never change once made, so they are shared and
  never copied. Their names follow Godot's where the idea is the same.
- A `Bounds` is made by `FromCorners`, `FromSize` or `FromCenter`. Its edges are inside it: `Contains` counts all four,
  and `Intersects` counts touching. Godot's `Rect2` leaves them out.
- In the game a vector is a table to make: in code that runs every tick on many objects, use the float forms in
  `Maths` (`Maths.Distance`, `Maths.AngleToPoint`, `Maths.Polar`), which make none.
- `unit.Position()` is a method. `PlaceAt` ignores pathing and keeps the unit's order, which a push wants; `MoveTo`
  goes through pathing and ends it.
- `unit.OrderAt("move", place)`, `owner.CreateUnit<Footman>(place, scope)` and `player.Start()` take or give a
  `Vector2` where core takes two floats. `CreateUnit` is the owner's method, as a package can add no static method to
  `Unit`.
- `Raycast.Circle`, `Segment`, `Bounds` and `Polygon` give the first hit along a segment in an `out` value, with a
  normal for `Bounce` and `Slide`. After a hit, a step goes on for the rest of its time with the new velocity, as
  below; moved only to `hit.Point`, something pulled into a surface at every step (by gravity) hits at the start of each
  step and stands where it landed. A segment that starts on a surface (within 0.02) hits it only when it goes in, and
  the hit is then put on the surface; one that starts deeper inside hits at once, with the normal against its direction.
- A wall (`Segment`) has no inside, so a point that slides along it, or meets it within 0.01 of where another wall
  joins it, can end up on its far side. Make something solid from a `Polygon` or `Bounds`.
- The game's numbers are not .NET's. These pass on .NET and go wrong only in the game:
  - A float that should be whole can land just under it, and a cast truncates: with `count` at 10, `(int)(count * 0.7f)`
    is 6. Round first: `(int)MathF.Round(count * 0.7f)`.
  - A loop on a float can run once more: `for (var t = 0f; t < 1f; t += 0.1f)` runs 11 times. Count in an `int` and work
    out `t = i * 0.1f`.
  - Added-up floats run low: a clock adding 0.03 each tick is 15 s short after an hour, and an addition drops what is
    below two float steps of its result (0.004 at 20,000). Count ticks in an `int` and multiply, or step by 1/32, which
    stays exact.
  - Compare with `Near`, not `==`: its own tolerance grows with the value, as a float's step does. It sees only the two
    numbers, so a short distance read at 20,000, where points are off by 0.002, needs a tolerance: `Near(a, b, 0.01f)`.
  - `MathF.Sqrt` is up to 2 parts in 100,000 high; `Maths.Sqrt`, `Length` and `DistanceTo` are right to a float's
    rounding. Sines and cosines are off by up to 6 parts in a million.
  - Dividing by 0 gives a number, and which one depends on what is divided (1 gives 2^127, 100 gives 0). A product past
    the float's range gives 0 or nonsense (1e30 times 1e30 is 0). Test first (MW0042).

```csharp
var left = dt;                                     // the step's seconds
for (var hits = 0; hits < 4 && left > 0f; hits++)  // at most 4 hits in a step
{
    var to = pos + vel * left;
    if (!Raycast.Polygon(pos, to, rock, out var hit)) { pos = to; break; }
    pos = hit.Point;
    vel = vel.Slide(hit.Normal);                   // or Bounce
    left *= 1f - hit.Fraction;
}
```

## Terrain

Add the `Moonwell.Terrain` package (the template's `.csproj` has the line, commented) for the ground's height, slope,
pathing and rays. A map that does not reference it carries none of its code and no grid.

```csharp
var z = Terrain.Height(target.X, target.Y);     // or Terrain.Height(target.Position())
if (Terrain.Raycast(from, to, out var hit)) { /* the missile meets the ground at hit.Point */ }
```

- The build writes the height grid from the map's terrain file, so it is the same on every machine. It does not see
  deformations or bridges; `Terrain.LocalHeight`, inside `Local.For` only, reads the live height and sees both.
- A height blends the four corners of each 128 tile, as the game does. It is the game's at the corners, and on Lost
  Temple it fit the game's within 0.05 on 8,536 of the 8,648 sloped tiles away from cliffs, ramps and water. Within 128
  of a cliff or ramp it is rough, up to 96 off, and it can miss at water's edge; over the rest of the ground it was 0.05
  off on average and 77 at worst. `IsCliff` tells a cliff tile, for treating it as a wall, and `CliffLevel(x, y)` the
  cliff level of the corner nearest a point, the number World Editor saved (2 is the ground at height 0, each level 128
  higher). Water reads its surface where that is above the ground. Over the water at the map's outer edge, far outside the playable area, heights can differ
  from the game's.
- `IsWalkable`, `IsFlyable`, `IsBuildable` and `IsWater` are terrain only, as the game's own. After changing pathing with
  natives, call `Terrain.Refresh(area)`, or ask the game at once with `Terrain.IsWalkableNow(x, y)`, which keeps nothing
  and costs one native call; the game's walkable read does not see a building's footprint (seen 10-01), and what it reads
  after a destructable is removed is not checked in the game. `CanStand` also sees trees and buildings and needs walkable ground, but it
  places a hidden item, so it changes game state and is not for `Local.For`.
- `Terrain.StartingPathing` (since 0.36.0; `IsWalkable`, `IsFlyable`, `IsBuildable` and `IsWater`, as the others) reads what the map's
  pathing file allowed before the game started: no tree, building, unit or change made in the game, and no game call, so
  every machine reads the same. The map class sets `KeepPathing = true;` for the build to keep the file's cells (they cost
  script length: see the map settings); a map that keeps none gets an `InvalidOperationException` that says so. It is not
  `Terrain.Pathing`, as `Pathing` is the kinds `Block` and `Allow` take. A cell written walkable under a placed bridge
  reads as the file has it, as `IsWalkable` does.
- Pathing is read from the game a block of 16 by 16 cells of 32 at a time, the first time a cell in it is asked for
  (1,024 reads, about 0.3 ms), and kept: all of the largest map is about 8 MB of Lua's memory in the test host's Lua
  (not measured in the game).
- On a bridge, `Height` reads the water or ground beneath, and `CanStand` reads false. `IsWalkable` reads the map's
  pathing file, which World Editor writes walkable under a placed bridge's deck; under a bridge made at runtime, or in
  a map whose pathing file a tool wrote, it reads the water or ground beneath.
- `Terrain.Raycast(from, to, out hit)` is for a missile against the ground; a ridge narrower than 32 can be stepped over.
- Each query of a point takes `(x, y)` or a `Vector2`. A vector is a table in the game's Lua, so code that runs every
  tick on many points passes the floats.
  As with the maths raycasts, a missile goes on when its step moves on after a hit for the rest of its time. Only the
  part of a ray over the map is cast: past the map's edge it meets nothing, and a long ray reads the ground at most
  about 2,700 times (across the largest map, about 25 ms).
- A `Height` read costs about 9 microseconds in the game, so code that runs every tick on many objects should read it
  sparingly.

### Changing the ground

Every change is held in a scope and taken back when it, or the scope, ends; `Game.Instance` keeps it for the game. Each
returns a `TerrainChange` to `End()` early.

```csharp
Terrain.Raise(x, y, 300f, 200f, Game.Instance);                     // a hill; Lower digs
Terrain.Block(x, y, 128f, Pathing.Walk | Pathing.Build, cast);      // Allow gives pathing
Terrain.SetTile(x, y, Tile.LordaeronSummerGrass, 256f, cast);      // or a Bounds
Terrain.Blight(x, y, 400f, Game.Instance);                          // Cleanse takes it off
Terrain.WaterTint(new Color(120, 255, 120), poison);
Terrain.Ripple(x, y, 400f, 30f, 2f);                                // Wave and Shake too: look only
```

- Where changes of a kind overlap, the newest held wins, and ending one shows what is under it. Raises add up, as the
  game's craters do. `Height`, `Normal`, `Raycast` and physics follow a raise on every machine; ripples, waves and
  shakes are only for the look.
- A raise moves each corner it reaches by its amount rounded to the nearest quarter, with one lasting crater of the
  game's at that corner alone (duration 1, which both graphics modes draw; one of duration 0 reads the same but is often
  drawn flat). The game keeps its ground in quarters, so `Height` and the game's own ground (`LocalHeight`) agree at
  every corner, and ending a raise takes off exactly its own, however often the same ground is raised. A raise costs a
  crater for each corner it moves, and as many again to take back: a round one centred on a corner up to 9 at radius 256,
  25 at 384, 45 at 512, 109 at 768 and 193 at 1024 (fewer where the amount rounds to 0 near the rim).
- The game's `TerrainDeformStop` takes back nothing of such a crater, so a save can't be made without the raised ground,
  and a save reads and asks nothing. A load drops that ground: at the load event the game reads its own ground at every
  raised corner, in classic and Reforged (3.0.1.24371). So at a load Moonwell reads the ground at every corner its
  raises hold, and where a corner reads the game's own ground there (read once, when Moonwell first raised it) with
  none of its raises, it makes them again; a corner reading anything else is left as the game has it (kept by a load,
  or changed by the map's own code, which Moonwell can't tell apart). It reads at the game's pace, the 5,000 corners a
  second it shares with raises, so after a load a player sees raised ground flat until the look has passed it: a few
  thousand corners come back within a second, a whole generated 480 map in about 44 s, while `Height` is right at
  once. What it sets right is each machine's own and changes nothing the machines share. It looks three times, once no
  crater waits and a second apart after. It also paints its tiles again at a load, before `OnGameLoaded`, as a load
  shows the map's own. Pathing, blight and the water's tint last by themselves (the tint was seen in classic graphics
  only). Craters and tiles a map makes with natives are not looked after.
- Pathing changes are per 32 cell, and the reads see them at once. A tile is painted per 128 corner; the game draws only
  the map's own tiles, so a development build reports another. The map class lists the tiles its code paints,
  `Tiles.Add(Tile.LordaeronWinterSnow, Tile.BarrensDesert);`, and the build adds those World Editor's list lacks to its
  end, painted ground unchanged, and marks the list custom as World Editor does when its list is changed: Reforged
  graphics draw a listed tile of another tileset than the map's as the map's own ground without that mark (Winter snow
  on a Summer map as dirt), while classic graphics draw it either way (3.0.1.24371). The game draws up to 64 (16 in a
  map saved before patch 2.0.3); past that the build fails.
- The core reads and paints tiles with no package and no scope: `GroundTiles.At(x, y)` and `GroundTiles.VariationAt(x, y)`
  read the corner nearest a point, and `GroundTiles.Paint(x, y, tile, variation: -1, area: 1, shape: TileShape.Square)`
  paints it for good. `area` 1 paints the one corner and area n the corners within n - 1 corners of it, `TileShape.Circle`
  or `Square` (area 2 is 5 or 9 corners, area 3 is 13 or 25; area 0 paints nothing). That paint is the game's and nothing
  more: it ends with no scope and Moonwell does not paint it again after a load, so for ground that comes back use
  `Terrain.SetTile`. `Terrain.Tile` reads through `GroundTiles.At`, and `SetTile` paints through `GroundTiles.Paint`, one
  corner each. The tile is a number as `Tile`'s, and the map's tile list still decides what is drawn.
- `GroundTiles.Replace(from, to, scope)` makes every corner of the whole map that holds one tile hold another, and
  `GroundTiles.Replace(from, to, left, bottom, right, top, scope)` those in a rect. It reads each corner and paints the
  ones that match, so a map of 480 by 480 (231,000 corners, 65 by 65 on a 64 map) is not done in one frame: it takes 1,500
  corners every 1/32 s, about 5 s on a 480 map (`cornersPerStep` changes that). It returns a `TileRetile` with
  `Progress` (0 to 1), `IsDone`, `Examined` and `Painted`, and calls the `done` given once, at the end. Ending its scope
  stops it, and what it painted stays. It is the game's paint as `GroundTiles.Paint` is: not held, not painted again
  after a load. How long the game's reads take over a whole map has not been measured: the default step is a guess
  from the 3 µs a paint took (not checked in the game), so set a smaller `cornersPerStep` if a frame stutters.
- `Raise`, `SetTile` and `Block` also take a grid of corners as one change: `Terrain.Raise(x, y, columns, amounts,
  scope)` moves each corner by its own amount, from the map's corner nearest `(x, y)`, row by row from the bottom
  left. An amount or tile of 0, or `Pathing.None`, leaves a corner. A blocked corner takes the 16 cells around it.
- The game makes a corner's crater in 9 to 16 µs, the same with 220,000 made, as long as it is asked for no more than
  about 5,000 a second; at 20,000 a second each cost 11 µs at first and 600 µs past 200,000, with frames of seconds
  (3.0.1.24371, classic graphics). So Moonwell asks at most 5,000 a second, 500 at once: a raise of more corners has
  them asked over the next moments, in order. `Height` has a raise at once; the game's ground and what is drawn follow
  as `Terrain.CratersWaiting` comes down to 0. A raise costs a crater a corner it moves, to make and again to take
  back. `Terrain.Raise(x, y, columns, amounts,
  scope, spacing: 4, radius: 768f)` gives the amounts one every `spacing` corners, each moving the corners within its
  radius by its amount x cos(90 degrees x distance / radius), so a corner moves by the sum of those that reach it; it
  is a shape, not a saving: each corner it moves still takes a crater.
- The game can't take off blight a building made, and a development build reports a `Cleanse` whose centre stays
  blighted. Blight the map was made with goes under an ended `Blight` too.
- Near blight, also just outside it, `Tile` can read another tile than the one painted, and at other corners after a
  load, so don't rely on it there. Seen with two blights of radius 256 on Lordaeron Summer, before a save and after
  each of three loads: rough dirt, at most 572 from a blight's centre, which is what that run saw and not a known
  limit (3.0.1.24371, classic graphics; Reforged not tested). That the game changes these tiles is a conclusion: none
  differed at the load, just after Moonwell painted its tiles again, and some did within half a second, when Moonwell
  painted none.
- The water can't be made, moved or raised at runtime. `WaterTint` multiplies its colour: white leaves it.
- `Terrain.Spread(radius, speed, (r, scope) => ..., scope)` grows a change from nothing to a radius; `Terrain.Trail(unit,
  seconds, (x, y, scope) => ..., scope)` lays one behind a moving unit, each piece ending after its seconds.

## Pathing

Add the `Moonwell.Pathing` package for where a unit fits, the nearest spot it can stand, free spots for a group, and
paths by its size. It brings `Moonwell.Terrain` and `Moonwell.Objects` with it.

```csharp
if (!caster.CanStand(x, y)) { var landing = caster.NearestSpot(x, y); }
var spots = Paths.Spots(31f, x, y, 5);           // five free spots, nearest first, not overlapping
var route = unit.FindPath(x, y);                   // route.Points, route.Length, route.Reaches
var lane = Paths.FindPathFor(kind, x1, y1, x2, y2); // the route a unit of a type would get, with no unit made
var turns = Paths.FindPathFor(kind, new[] { start, corner, hall }); // one route through places, in order
if (unit.CanReach(x, y)) { /* it can walk there and stand */ }
Paths.Wall(x1, y1, x2, y2, cast);                  // walkers and ships can't cross it while the scope holds it
if (Paths.CanBuild<Human.Units.Farm>(x, y, player)) { /* the game would take a Farm there */ }
var sites = Paths.BuildSpots<Human.Units.Barracks>(x, y, 3, player); // three places, nearest first, not overlapping
var stands = Paths.BuildPlace<Human.Units.Farm>(x, y);            // where a Farm asked at (x, y) stands
```

- A unit takes a square of the game's 32 cells by its collision size: below 16 one cell, 16 to 31 two, 32 to 47 three,
  48 and up four. A gap of 64 lets sizes up to 31 through; 128 lets every size through.
- `CanStand`, `NearestSpot` and `Spots` are the game's own answer: a hidden helper of the unit's square is put there,
  about 10 microseconds a try. They see terrain, trees, buildings and the units standing there. A unit's own
  `CanStand` and `NearestSpot` leave the unit itself out, so its own place reads free: it gets Ghost (Visible) for the
  moment of the try, which fires no event and keeps its orders and selection.
- `FindPath` and `CanReach` are Moonwell's own search on the same cells. They see terrain, destructables, buildings and
  pathing set by code, never units. A target that can't be reached gives the route to the reachable spot nearest it,
  where the game's own walker would stop, with `Reaches` false, however far away the target is: a route to a hall ends
  beside it. How far the route's last point is from the target tells a stop beside it from one across a river. The
  game's walkers also go round units that stand in the way when they are ordered, and stop farther from a unit than its
  square needs.
- A route never squeezes between two blocked cells that touch only at a corner, as the game's walkers don't.
- A test that runs on .NET gets the same route as the game: the search decides by whole numbers only, which .NET,
  desktop Lua and the game's 32-bit integers give alike, where the game's floats round differently from both.
- A search costs about the cells that look nearer than the way round what is in it. A target a unit can't stand on,
  such as a hall's middle, is searched for from both ends, which share what they find, and the end that meets what is
  in the way first takes the cells, so buildings round it cost a far search about what they cost a short one from
  beside them, and a hall behind a wall 4,000 long about what the nearer end alone costs, 21,100 cells asked on a
  ground not asked before where a cell each in turn asked 31,400. A map's lane searches to halls past their barracks
  and towers ask at most 940.
- `Paths.FindPathFor(typeId, places)`, or `Paths.FindPath(size, places)`, gives one route from the first place through
  each of the others in order, such as a lane that turns at chosen corners. Where a place can't be reached, the route
  goes to the reachable spot nearest it and on from there. `Reaches` is true only when every place after the first is
  reached. A place whose route stops beside it doesn't count as reached, so a hall among the places makes it false,
  whether it is last or in the middle. The first place is where the route starts, and whether a unit can stand there
  isn't checked. A place listed twice in a row becomes one point. Fewer than two places throw an `ArgumentException`, and
  each place after the first costs a search.
- A `LaneWalker` and `squad.March` walk a route through places as any other. They take it up at the end of the stretch
  (the straight line between two points) nearest them, the later of two equally near, and a `LaneWalker` does so again
  after each fight. So after a fight beside its stretch it still goes to the corner ahead. It can skip the corner when
  the fight ends inside it, nearer the stretch after it or as near, or past it, and it can skip more where the route
  comes back near itself. A lane whose walkers must pass each corner needs a route for each stretch, with the brain's
  `Route` set to the next one when its unit is within 64 of the end.
- `Paths.FindPathFor(typeId, ...)`, `Paths.CollisionOf(typeId)` and `Paths.MovementOf(typeId)` read a unit type's
  collision size and movement from the map's object data (the standard unit, the map's own change of it in World
  Editor, or its declared class), so no unit of the type has to be made to ask. The build writes the table only into a
  map whose code calls one of them. A unit's own collision can change in the game; these give its type's.
- `Paths.Wall` takes walking and floating from the cells along a line through `Terrain.Block`, one cell thick; fliers
  cross it. It ends with its scope.
- Ships take `Movement.Float`, amphibious units `Movement.Amphibious` and fliers `Movement.Fly` (a straight line); a
  unit's own calls take its movement from the unit. Foot, horse and hover units are all `Movement.Ground`.
- A path search keeps what the game said of each cell. Moonwell's own destructable changes, the buildings it sees come
  and go, a building's death, and the death of a destructable next to a cell a search found blocked all drop it. After
  changing destructables or buildings with natives, call `Paths.Refresh(area)`.
- `Paths.CanBuild<T>(x, y)` (or `CanBuild(typeId, x, y)`) answers as the game's placement answers a worker's build
  order, checked against the game at 69,221 places: the building takes every cell of its pathing texture, the
  unbuildable ring of a Town Hall's or a Barracks' texture too, so two such buildings stand 512 or 384 apart, not
  touching; every cell must be in the playable area, on ground its object data allows (buildable for most, every cell
  blighted for a Ziggurat; cells that are only unwalkable don't matter), clear of other buildings' cells, trees and
  other destructables; and a building that takes gold in (a Town Hall or Great Hall, with Return Gold and Lumber) stands
  768 or more from every gold mine. The place is first moved onto the building's grid, as the game moves it:
  `BuildPlace` gives it (a Farm asked at (100, -100) stands at (64, -64), a Burrow at (96, -96)).
- Units count only when a builder's player is given: then every ground unit on the building's cells refuses it,
  but that player's own unpaused units, which the game pushes aside when the building is laid down. Fliers and hidden
  units never count. Without a player, no unit does.
- `Paths.BuildSpots<T>(x, y, count)` is to buildings what `Spots` is to units: up to `count` places nearest the point,
  each one `CanBuild` takes, none on another's cells, out to 1,024 each way. It looks at the units round the area once,
  so ten Farms take about 10 ms in the game and four Town Halls about 30 ms; one `CanBuild` takes 35 microseconds for a
  Farm and 0.3 ms for a Town Hall.
- They don't ask about the player's gold, its tech or whether a worker can reach the place, and they don't check a
  shipyard's water, which their object data asks for in a way not yet measured. The build writes the buildings' cells
  and rules into a map whose code calls one of them, from the game's own pathing textures or the map's own TGA in its
  folder or assets.
- While a worker walks to lay a building down, `unit.CurrentOrder` (and the order reactions' `order.Name`) is the
  building's four-character id, `"hhou"` for a Farm: the game gives that order no name of its own.
- These calls move a hidden helper or item, so they change game state and are not for `Local.For`; `BuildPlace` only
  reads the table, and so do `CollisionOf` and `MovementOf`. `Refresh` and `Wall` change what every machine shares, and
  are not for `Local.For` either.

### Grids and flow fields for mazing (since 0.40.0)

A tower defense map lets players build towers that bend the creeps' way, and refuses a tower that closes it. `Grid2D`
and `FlowField` (`Moonwell.Pathing`) are for that: a grid of open and blocked cells, and the shortest way from every
cell to a goal, through waypoints if the map has them.

```csharp
// Once, at the start: the grid from the game's pathing over the lane's area, 64 wide cells.
var grid = Grid2D.FromPathing(Bounds.FromCorners(new Vector2(-2048f, -2048f), new Vector2(2048f, 2048f)));
var waypoints = new[] { grid.IndexAt(-1800f, 1800f), grid.IndexAt(1800f, 1800f), grid.IndexAt(1800f, -1800f) };
var field = FlowField.Through(grid, waypoints);     // leg 0 to waypoint 1, leg 1 to waypoint 2, leg 2 to the goal
var spawn = grid.IndexAt(-1800f, -1800f);

// A creep: its leg is its own state; every half second it is ordered two cells along the field.
var leg = 0;
Every(0.5f, () =>
{
    var cell = grid.IndexAt(creep.X, creep.Y);
    leg = field.Advance(cell, leg);                 // on waypoint 1's cell, go on to leg 1
    var way = field.Direction(creep.X, creep.Y, leg);   // a vector of length 1; zero in the goal
    if (way.X != 0f || way.Y != 0f) { creep.OrderAt(Orders.Move, creep.X + way.X * 128f, creep.Y + way.Y * 128f); }
});

// A building: refuse it when it would leave the spawn no path, else block its cells and make the field again.
var footprint = Bounds.FromCenter(new Vector2(x, y), new Vector2(128f, 128f));
if (field.WouldBlock(footprint, spawn))
{
    player.Print("That would close the maze.");
}
else
{
    Build(x, y);
    grid.Block(footprint);
    field = FlowField.Through(grid, waypoints);     // the old field says IsStale
}
```

- `Grid2D.Empty(originX, originY, width, height, cellSize)` or `Empty(bounds, cellSize)` is open ground.
  `Grid2D.FromPathing(bounds, cellSize, movement)` reads the game's pathing as `Paths.FindPath` sees it (terrain,
  destructables, buildings and pathing set by code; not units): a grid cell is blocked when any of the game's 32 cells
  in it is, so a creep is never sent through a gap too small for it. It asks the game about every 32 cell once, so make
  it once and keep it. `Paths.Refresh(area)` first if something changed that Moonwell did not see.
- A cell is a column and a row from the lower left corner, or an index, `row * Width + col` (`Index`, `ColOf`,
  `RowOf`, `IndexAt(x, y)`, `CenterOf(index)`). Outside the grid every cell is blocked. `Block` and `Open` take a cell, a
  rectangle of cells (`Block(col, row, cols, rows)`) or a `Bounds` (every cell it covers, not a cell it only touches).
  `IsBlocked` tells; `Version` goes up at each change.
- The default cell size is 64. A building takes 64 steps of the grid (`Paths.BuildPlace`), and a gap of 64 lets units
  of collision size up to 31 through (see above), so one cell is one tower step and one unit width. Use 128 for a
  big map where every lane is wider, which builds four times faster; use 32 only when towers sit on the 32 grid.
- The field is 8 ways, a straight step costs 70 and a diagonal one 99 (the square root of 2 to within 0.01%), as
  `FindPath` counts, and a diagonal step needs both cells beside it open: creeps do not squeeze between two towers
  that touch at a corner. `Distance(cell, leg)` is the length in those units (`Length` in world units), -1 where no
  way leads. The field is the exact shortest way, 8 ways with the diagonal cost, not a 4 way field smoothed after:
  smoothing needs a line check for each cell and cuts corners the rule forbids. It needs a heap, not a plain queue.
- Of equal ways a cell steps to the first of east, north, west, south, north east, north west, south west, south
  east, on every machine. A field is whole numbers and arrays; `Next`, `Step`, `Distance` and `Reaches` allocate
  nothing (`Direction` and `CenterOf` make a vector, which in Lua is a table).
- `FlowField.To(grid, col, row)` is one goal; `To(grid, goalCells)` is several, each cell leading to the nearest;
  `Through(grid, waypointCells)` is one leg for each waypoint, the last the goal, and costs one build each. A unit
  keeps its own `leg` and gives it to `Next`, `Direction` and `Distance`; `Advance(cell, leg)` returns the next leg when
  the cell is the leg's waypoint.
  A goal or waypoint that is blocked or outside the grid reaches nothing: `Reaches` is false from every cell that
  needs it, and no call throws.
- `Reaches(from)` is true when a way leads from the cell through every leg: O(1), it was found when the field was made.
- `WouldBlock(footprint, from)` (or `WouldBlock(col, row, cols, rows, from)`) answers whether blocking the footprint
  would leave no way from the cell through the legs, without changing the grid. It follows the field's own way from
  the cell: when the footprint is not on it, the answer costs a step for each cell of the way and no search. When it
  is, it searches the grid once for each leg with the footprint blocked, stopping at the leg's goal. A footprint on a
  cell, the waypoint or the goal covers it, so that is a block. A map with several spawns asks once for each. A field
  made before the grid changed (`IsStale`) is always searched.
- A field is a picture of the grid when it was made: after `Block` or `Open`, make the field again. Doing it on each
  building is the usual use; for many buildings at once, change the grid first and make one field.
- The package runs in Lua and in .NET alike, and its answers are the same in both (the cases check it). Times, best
  of five, an arena with one cell in eight blocked (a serpentine maze in brackets):

  | | 64 by 64, .NET | 64 by 64, desktop Lua 5.4 | 128 by 128, .NET | 128 by 128, desktop Lua 5.4 |
  |---|---|---|---|---|
  | `To` (build the field) | 1.8 ms (0.9) | 34 ms (10) | 7.8 ms (3.5) | 141 ms (39) |
  | `Through` three waypoints | 6.0 ms (2.0) | 106 ms (30) | 25 ms (8.7) | 444 ms (116) |
  | `WouldBlock` off the way | 3 microseconds | 20 microseconds | 9 microseconds | 50 microseconds |
  | `WouldBlock` on the way, a search | 0.9 ms | 10 ms | 5.2 ms | 43 ms |

  The game's Lua is about 1.5 times slower than desktop Lua: on an open 64 by 64 grid in the game, `FromPathing` took
  123 ms, `To` 49 ms, `Through` three waypoints 153 ms, `WouldBlock` 0.03 ms off the way and 15 ms on it (seen 12-12,
  one run; 128 by 128 is not measured in the game). Build the field when a building is
  placed, not each frame, and for a big grid with many waypoints spread the builds over frames.

## Procedural terrain

Add the `Moonwell.Procgen` package to make ground from a seed while the game runs: hills, the tiles on them, where
units can't walk, and trees. It brings `Moonwell.Terrain` and `Moonwell.Maths` with it.

```csharp
using Moonwell.Procgen;

var hills = new TerrainGenerator(Game.Random.Int(0, 1000000)) { Highest = 400f, FeatureSize = 2048f };
hills.Paint(Tile.LordaeronSummerGrass);
hills.Paint(Tile.LordaeronSummerDirt, fromHeight: 0.5f, cover: 0.6f);   // patches on the upper half
hills.Paint(Tile.LordaeronSummerRock, fromSlope: 25f);                  // later rules paint over earlier ones
hills.Block(Pathing.Walk | Pathing.Build, fromSlope: 35f);
hills.Level(spawn.X, spawn.Y, 512f);                                    // a level place, never blocked
hills.Plan(Terrain.Playable).Apply(Game.Instance);
```

- The same seed, settings and area give the same ground on every machine and in every game. A seed from
  `Game.Random` gives new ground each game; a fixed number gives the same ground each time.
- The ground comes from where each corner is in the world, so an area's hills depend on where it is, and plans of
  one generator meet where their areas touch: plan a world in pieces with `EdgeFade = 0` and the shared edges have
  the same heights, tiles and blocked corners, a `Level` place across an edge too.
- `Plan(area)` only works the ground out: a `TerrainPlan` with a height, a tile and blocked pathing for each 128
  corner. A map may change it (`plan.Heights[column, row]`, `plan.Tiles`, `plan.Blocked`) before `Apply`.
- `Apply(scope)` makes it as terrain changes held in the scope: ending the scope takes the ground back.
- `Make(area, scope)` makes the same ground in steps over frames, for an area that would freeze the game in one go, and
  gives a `TerrainMaking` to draw a bar from (the bar is the map's own):

  ```csharp
  var making = hills.Make(Terrain.Playable, Game.Instance);
  Every(0.1f, () =>
  {
      bar.Value = making.Progress;   // 0 to 1
      label.Text = making.Step;      // "Roads", "Heights", "Tiles", "Blocked", "Trees", "Places"
  });
  making.Done += StartPlay;
  ```

  `Progress` never goes back and is 1 only once the ground is made; `Done` runs once, then. Each step does a fixed
  amount of work counted in corners, never timed, so every machine makes the same corners at the same moment.
  `msPerStep` (4 unless set) is how much: more finishes sooner and costs smooth frames, as suits a loading screen that
  holds play. It takes the settings as they are at the call, so a plan made this way cannot be changed before it is
  made. Ending the scope stops it and takes back what was made so far. A development build reports the first step that
  took over a second of real time, with how many craters the making had asked for by then.
- Heights stay between `Lowest` and `Highest` (150 below to 150 above, unless set), measured from the ground as it
  was; most areas reach close to both, and a few corners sit flat on them. A range all above 0 makes a plateau with
  a steep rim. `EdgeFade` (512 unless set) brings the heights back to the ground at the area's edge, so an area
  inside a hand-made map has no seam; set it to 0 for pieces that meet each other.
- Flat land skips the heights: when every biome the plan reads, at its corners and along its roads, has `Lowest` and
  `Highest` at 0, no hills, fade or craters are worked out, so `Make` goes from the roads to the tiles, with at most a
  short "Heights" step to level its places. A flat biome `Use`d over the whole area hides the generator's own hills, as
  the cells past the area's edge fade to 0 (with an `EdgeFade` of 0 they are read, and hills there bring the heights
  back). A whole 480 by 480 map of flat `SnowyForest` with a road takes 411 steps instead of 986, about 8 s instead of
  20 at 20 ms a step (counted in .NET).
- Every area is raised a crater a corner, each corner once, by its height rounded to the nearest quarter, so the plan's
  heights are the ground's exactly, the game's own too. Big areas are the same ground as the pieces they are made of.
  The game takes about 5,000 corner craters a second (see Terrain), so the heights go at that pace: a whole 480 by
  480 map of `SnowyForest` with a road (219,961 corners) was made at 20 ms a step in 60 s of game time, 67 to 75 s of
  real time, with the longest frame 150 ms in Reforged and 724 ms once in classic, and every corner the plan's height
  in the game (3.0.1.24371). Before
  0.25, raises were single craters the game made slower the more it held, so an area past 20,000 corners was fitted
  with wide craters, smoother hills and 19 s for a whole 480 map; those are gone, and the same seed now gives a big
  area its hills exactly.
- Since 0.15, the same seed gives other ground than in 0.13 and 0.14: the ground follows the world, an area's
  heights are no longer stretched to its own lowest and highest, and a `Level` place is level at the ground as it was.
- A rule's heights are a share of the range (0 lowest, 1 highest) and its slopes are degrees. Slopes are read from the
  heights the plan adds, so the rules fit ground that starts flat.
- The game makes no cliffs, ramps or water while it runs, so the ground is slopes, and tiles come from the map's own
  list: declare the ones `Paint` uses in the map class's `Tiles`. A height changes no pathing by itself: `Block` rules do.
- The minimap keeps the ground World Editor saved (`war3mapMap.blp`): with a whole map made into snowy forest it still
  showed the old tiles and no trees (3.0.1.24371). That nothing redraws it while the game runs is inferred.
- Trees are real destructables: they block, peasants cut them for lumber, they die and `Regrow` brings them back. Three
  rules stand them, each limited by height, slope and tile as `Paint` is:

  ```csharp
  var tree = ObjectTypes.FourCC("LTlt");                              // Summer Tree Wall
  hills.Forest(tree, cover: 0.4f, density: 0.8f, toSlope: 30f);       // patches about 1024 across
  hills.Wall(tree, spacing: 2048f, width: 2f, gaps: 0.15f);           // winding walls, with openings
  hills.Scatter(tree, chance: 0.02f, onTile: Tile.LordaeronSummerGrass); // single trees
  ```

  - `Forest`'s `cover` is as `Paint`'s, and `density` is the share of a patch's corners with a tree. `Wall` stands
    lines through the world about `spacing` apart and `width` trees thick, so they edge open ground and channel
    movement; `gaps` is the share of their length left open, in gaps about 512 across. `Scatter`'s `chance` is the share
    of the corners that get one.
  - A corner has one tree at most, at the corner itself, and a later tree rule takes a corner from an earlier one.
    `onTile` is a tile this generator paints there, so put the `Paint` rules first; 0 (the default) is any corner.
    Trees keep off `Level` places.
  - `variations` is how many models the type has (10 unless set, as the game's tree walls have); each tree takes one
    of them from the seed.
  - The plan holds them as `plan.Trees` (a type for each corner, 0 for none) and `plan.TreeVariations`. `Apply` and
    `Make` stand them after the ground, at its height, so they stand on the hills; `Destructable.Create` with a height
    (`Destructable.Create(type, x, y, Terrain.Height(x, y), scope)`) does the same for a map's own trees, as the game
    draws a destructable made without one at the ground as it was, sunk into a hill. Ending the scope removes every
    tree, cut and dead ones too.
  - Like the ground, the trees follow the world: plans of one generator stand the same trees on a shared edge. To
    make a world in pieces with no tree twice, let each corner belong to one piece (one ends a corner before the next
    starts).
  - Costs (3.0.1.24371): about 45 µs a tree to make and 30 to remove (200 trees in 9 ms and 6 ms). Each tree made and
    removed leaves about 5 KB and a handle id that the game does not give back, and its death registration stays,
    which slows Moonwell's death trigger a little, so a game that makes and takes back forests again and again grows:
    about 20 MB per 10,000 trees. A path search (`FindPath`) round a long wall took about 100 ms.
- Biomes give parts of the world their own hill shape, tiles, trees and blocking. A `Biome` takes the generator's
  settings (`Lowest`, `Highest`, `FeatureSize`, `Layers`, `Roughness`) and rule calls, and the generator's own are the
  ground outside every biome:

  ```csharp
  var snow = new Biome { Lowest = -50f, Highest = 300f };
  snow.Paint(Tile.LordaeronWinterSnow);
  snow.Paint(Tile.LordaeronWinterRock, fromSlope: 22f);
  snow.Forest(ObjectTypes.FourCC("WTst"), cover: 0.5f);

  hills.Use(snow, north);                                       // one kind of land in an area
  hills.Mix(south, 4096f, new Grassland(), new RockyHills());   // several, in patches about 4096 across
  ```

  - `Use` puts one biome in an area. `Mix` puts several in patches about the size across, picked from the seed; a
    biome listed twice covers about twice the ground. Later calls lie over earlier ones.
  - Borders blend over `BiomeBlend` (512 unless set): past the edge of a `Use`'s or `Mix`'s area into what lies under
    it, and across the borders of a `Mix`'s patches. The heights blend smoothly; each corner takes its tiles, trees and
    blocking from one biome, so the border is ragged and each side keeps its own rules. 0 gives sharp borders.
  - A rule's heights are a share of its own biome's range. Level places, roads, `RoadTile` and the edge fade are the
    generator's and work across biomes: a road over a border keeps its easy slope.
  - Borders come from the world, so plans of one generator agree on a border across their edge. A plan reads each
    biome as it is when the plan starts (for `Make`, at the call).
  - Cost, inferred and not measured: a corner reads the hills of every biome with a share of it, and a `Mix` two layers
    of noise for each of its biomes, so a border or a mix of three costs about three times the heights alone.
- Presets are biomes to start from: `Grassland` and `RockyHills` (Lordaeron Summer), `SnowyForest` (Lordaeron Winter)
  and `Desert` (Barrens). Each names its rules, and a map changes them one by one:

  ```csharp
  var north = new SnowyForest();
  north.Highest = 250f;                                       // the hill shape
  north.Trees.Density = 0.4f;                                 // a rule's setting
  north.Trees.Type = ObjectTypes.FourCC("NTtw");
  north.Remove(north.Rock);                                   // drop a rule
  north.Scatter(ObjectTypes.FourCC("NTtw"), chance: 0.02f);   // add one
  hills.Use(north, northArea);
  ```

  - Every rule call (`Paint`, `Block`, `Forest`, `Wall`, `Scatter`), on a biome or the generator, gives its rule, with
    its settings as fields to change later: `FromHeight`, `ToHeight`, `FromSlope`, `ToSlope`, and `Tile` and `Cover`,
    `Kinds`, or `Type`, `OnTile`, `Variations` and the kind's own (`Density`, `Spacing`, `Chance` and so on).
  - The rules each preset names: `Grassland` `Grass`, `DarkGrass`, `Rock`, `Groves`, `Trees`; `RockyHills` `Dirt`,
    `Grass`, `Rock`, `Cliffs` (blocks steep ground), `Trees`; `SnowyForest` `Snow`, `GrassySnow`, `Rock`, `Trees`,
    `Single`; `Desert` `Sand`, `DarkSand`, `Pebbles`, `Rock`, `Trees`.
  - A preset's tiles go in the map's tile list: `Tiles.AddRange(new SnowyForest().Tiles);` in the map class. A map's own
    presets are classes of its own deriving from `Biome`, setting their rules in the constructor as these do.
- Places are level ground for bases, camps, shops and exits: level at the ground as it was, never raised, as the game
  draws buildings and items sunk on raised ground; never blocked, with no trees. A map sets its own with `Level` and has
  the generator pick more from the seed:

  ```csharp
  var home = hills.Level(spawn.X, spawn.Y, 768f);                                  // the map's own spot
  var colony = hills.Level(Bounds.FromCenter(spawn, new Vector2(4096f, 4096f)));   // a clearing 32 by 32 tiles
  var camps = hills.Places("Camp", Terrain.Playable, 20, radius: 320f, spacing: 1500f, from: home, difficulties: 3);
  camps.Add(1, ObjectTypes.FourCC("nkob"), ObjectTypes.FourCC("nkob"));           // a group for difficulty 1
  camps.Add(1, ObjectTypes.FourCC("ngno"), ObjectTypes.FourCC("ngno"));           // another: each camp takes one
  camps.Add(2, ObjectTypes.IdOf<Ogre>(), ObjectTypes.IdOf<Ogre>());               // a class of the map's
  camps.Add(3, ObjectTypes.FourCC("nrdk"));
  var shops = hills.Places("Shop", Terrain.Playable, 2, radius: 384f, owner: Player.NeutralPassive);
  shops.Add(1, ObjectTypes.FourCC("ngme"));                                         // a building goes in the middle
  var gate = hills.Exit("North gate", Terrain.Playable, Side.Top);                  // a spot on the top side
  ```

  - `Places` picks up to the count, each at least `spacing` from every other place and never overlapping one, the whole
    place inside the area; fewer come back when no more fit. With `from`, the nearest share are difficulty 1 and the
    farthest `difficulties`, in even shares; without it, all are 1. The same seed and calls pick the same spots.
  - `Add(difficulty, types...)` adds a group; each place takes one group of its difficulty, picked from the seed, and
    it is made when the place's plan is made: the first type at the centre, the rest in a ring round it facing in,
    owned by Neutral Hostile unless `owner:` says. `place.Units` lists them; ending the scope removes them. A place
    whose difficulty has no group, or one from `Level` or `Exit`, makes nothing.
  - `Exit` puts a place on one side of an area, where it joins the next, at a spot from the seed; the map puts what
    leads on (a gate, a way to the next area) there. Its centre is on the side itself, so on the edge of
    `Terrain.Playable` its outer half is the map's boundary; give a zone's own area for an exit to the next zone.
  - `Level(Bounds)` makes a rectangular place over an area (a region drawn in the editor works too), level, unblocked
    and treeless out to its corners; past its nearest edge it blends back over `blend:`, so the band is as wide all
    round and rounded at its corners. `Places` keeps its spots off it; `Places` and `Exit` themselves stay round.
  - A place reads `Name`, `X`, `Y`, `Radius`, `Width`, `Height`, `IsRectangle`, `Difficulty` and `Units`; a
    rectangle's `Radius` is half its shorter side. It is made by the one plan holding the corner
    nearest its centre (`plan.Places`), so in a world made in pieces each place is made once.
- Roads join places with path data a map can send units along:

  ```csharp
  hills.RoadTile = Tile.LordaeronSummerRoughDirt;
  var top = hills.Road(west, east, through: new Vector2(-6000f, 6000f));     // three lanes between two bases
  var middle = hills.Road(west, east, width: 384f);
  var bottom = hills.Road(west, east, through: new Vector2(6000f, -6000f));
  hills.Join();                                                             // roads until every place is reached
  ```

  - A road runs from one place's centre to the other's, through the points given, bent a little from the seed. Where a
    plan holds it, the ground along it is cut and filled to an easy slope (about 8 degrees), painted with `RoadTile` (0
    leaves the tiles the rules paint), and kept clear of blocked corners and trees; past its edge the ground blends
    back to the hills over 256. It goes over hills, not round them. `Width` is 256 unless set. `Join` adds roads 256
    wide, the shortest gaps first, until every place reaches every other.
  - Roads come from the seed and the calls, not from a plan, so plans of one generator (with `EdgeFade = 0`) agree on a
    road that crosses their edge. They see only the generator's ground: the map's own cliffs, water and buildings are
    not in them, and `unit.CanReach` (`Moonwell.Pathing`) checks the live ground.
  - A road is path data: `Points` from `From` to `To`, a point about every 256 with straight lines down its middle,
    `Length` and `Width`. `road.Toward(place)` gives it as a `Route`, the type `FindPath` gives, ending at that place,
    and `hills.Route(a, b)` the shortest way over the roads (the start alone, with `Reaches` false, when no roads join
    them). Several roads between two places are several lanes; read each one's own.
  - A unit is sent along a route a point at a time, the next order when it is near the point it was sent to:

    ```csharp
    public sealed class FollowRoute : UnitComponent   // creep.Add(new FollowRoute(top.Toward(east)))
    {
        private readonly Route route;
        private int next = 1;

        public FollowRoute(Route route) { this.route = route; }

        protected override void OnAdded()
        {
            Unit.OrderAt(Orders.Attack, route.Points[next].X, route.Points[next].Y);   // attack-move: fights on the way
            Every(0.25f, () =>
            {
                if (next == route.Points.Count - 1 || new Vector2(Unit.X, Unit.Y).DistanceTo(route.Points[next]) > 192f) return;
                next++;
                Unit.OrderAt(Orders.Attack, route.Points[next].X, route.Points[next].Y);
            });
        }
    }
    ```

  - `road.Outline(from, to)` is a `Polygon` of a stretch of it, from one length along it to another, as wide as the
    road, for an area that hears units enter and leave that stretch (`Moonwell.Areas`); with no lengths, the whole road:

    ```csharp
    public sealed class LaneSection : Area
    {
        public LaneSection(Polygon stretch) { Shape = AreaShape.Polygon(stretch); }
        public override void OnUnitEntered(Unit enteringUnit) { /* a creep wave reached this stretch */ }
    }

    Game.Instance.Add(new LaneSection(top.Outline(0f, top.Length / 3f)));
    ```

  - Costs, inferred and not yet measured: a road near a plan about 15 µs a point and 1 µs a corner near it, a group
    about 0.3 ms a unit. `Make` works roads out first, as "Roads", and makes the groups last, as "Places".
- A growing world makes the ground only near heroes, a chunk at a time, for a world too big to make at once:

  ```csharp
  var world = hills.Grow(Terrain.Playable, Game.Instance);   // chunks of 16 by 16 corners, 2048 across
  world.Made += chunk => { /* chunk.Area, and chunk.Scope: what the map makes in it goes with it */ };
  world.TakingBack += chunk => { /* just before its ground goes */ };
  ```

  - Every living hero, any player's, makes the chunks within `Near` of it (2048 unless set), nearest first; a made
    chunk is taken back once every hero is farther than `Far` (4096). A dead hero holds none until it lives again.
    `chunkSize:` in `Grow` sets the corners a chunk is across.
  - A chunk's ground is its part of `Plan(area)`: each chunk holds its own corners, so chunks meet in any order, come
    back the same, and the world's own edge fades by `EdgeFade` as a whole plan's does. Set the generator and its
    biomes up before `Grow`: a chunk is made from the settings and rules as they are when it is made.
  - Chunks are made one at a time in steps of 4 ms, as `Make` makes ground, and taken back one a step, so no frame
    does more than one.
  - Once a chunk is made, a unit by one of its new trees or blocked corners is put back through the game's pathing at
    its own place (`MoveTo`): the game finds the nearest free spot, and the unit's order ends. Flying, hidden and dead
    units are left as they are. Then `Made` runs. Taking a chunk back traps nobody, and moves nobody.
  - Taking a chunk back removes its heights, tiles, blocked corners and trees, cut and dead ones too, and what the map
    made in `chunk.Scope`. A cut tree stands again when its chunk is made again.
  - A camp is made the first time its chunk is, and is held by the world, not the chunk: it stays while the chunk is
    gone, on level ground that never changes, so a cleared camp stays cleared.
  - Ending the scope the world was grown in takes all of it back, camps too, with no `TakingBack`.
  - Each tree made and taken back leaves about 5 KB and a handle id behind (3.0.1.24371), so a chunk of 50 trees taken
    back and made again 100 times grows the game by about 25 MB. The gap between `Near` and `Far` keeps a hero walking
    along a chunk's edge from making it again and again; keep it at least a chunk wide.
  - Its chunks are raised a crater a corner and taken back with as many again: a chunk of 16 by 16 is about 256 craters
    each way, about 3 ms of the game's work at 12 µs a crater, which stays the same however many were made (3.0.1.24371).
- `Noise` and `Field` are the numbers under it, for a map's own generators: `Noise.At(seed, x, y)` is smooth noise
  from 0 to 1, `Noise.Layered` adds finer layers, and a `Field` is a grid of numbers to fill (`Field.FromNoise`),
  `Normalize`, `FadeEdges` and `Smooth`.
- Inside `Local.For` a generator, a biome and its rules, a plan, a place, a road, a field and `Noise` are read, and
  `Plan` and `Field.FromNoise` make what only the block holds. Setting a number, adding a rule, a place or a road,
  `Make`, `Grow`, `Apply` and a field's `Normalize`, `FadeEdges` and `Smooth` change an object every machine holds or
  the game, and are not for `Local.For` (MW0001).
- A plan of 53 by 53 corners took 62 ms to work out in the game, and its 2,601 craters 14 ms to make (3.0.1.24371).
  Planned and made in one go with tiles and blocked corners it took 132 ms, a frozen frame; made in steps of 1 to
  8 ms no frame was longer than the game's own (about 30 ms), and at 4 ms a step it took 1 s (3.0.1.24371).

## AI: brains and blackboards

Add the `Moonwell.AI` package for units, players and the game that think on their own: brains that think on a tick or
when woken, and blackboards of facts they read.

```csharp
using Moonwell.AI;

public sealed class Guard : UnitBrain
{
    public static readonly Fact<Unit?> Alarm = new Fact<Unit?>("alarm");          // written by the map
    static readonly Fact<bool> Hurt = new Fact<bool>("hurt", keep: 0.5f,          // worked out when read
        read: board => board.Unit!.Life < board.Unit!.MaxLife / 2f);

    public float HomeX, HomeY;

    protected override void OnAdded() => ThinkEvery = 0.25f;

    public override void OnDamaged(Damage damage) => Wake();    // think now, not at the next tick

    protected override void Think()
    {
        var raider = Read(Alarm);
        if (Read(Hurt))
        {
            OrderAt(Orders.Move, HomeX, HomeY);
        }
        else if (raider != null)
        {
            OrderOn(Orders.Attack, raider);                       // reaches the game once, not every think
        }
    }
}

unit.Add(new Guard { HomeX = unit.X, HomeY = unit.Y });
player.Blackboard().Set(Guard.Alarm, raider);                    // every guard of the player reads it
```

- A brain is a component, a `UnitBrain`, `PlayerBrain` or `GameBrain`: it is added like any other, hears its actor's
  reactions, and ends with it. Its `Think` runs every `ThinkEvery` seconds, when woken, or both. `ThinkEvery` is
  rounded to whole milliseconds, as timers are, then to whole steps of 0.02 s, a half step up (0.25 s is 13 steps,
  0.03 s is 2), and is at least one step; 0, the default, thinks only when woken. Set it in `OnAdded` or at any time:
  a change thinks within the new tick from then.
- `Wake()` has the brain think at the next step: once, however many wakes come and with a tick due then too. A wake from
  inside a `Think` goes to the step after, unless the woken brain still waits to think from a wake in this one: then that
  think answers it.
- One loop runs every brain: a timer of 0.02 s steps, on while any brain is. Brains spread their first thinks over
  their tick, each on a phase of its own among the step numbers, so 1,000 brains started at once at 0.25 s think about
  77 a step, not 1,000 in one, and neither do brains started at a steady rate land on one step. Within a step, brains
  think in the order they became due. A `Think` that fails is reported, and the other brains still think. The time is
  read once a step, and facts written and aged in a `Think` use it.
- A fact is a typed key made once, as a static readonly field. A written fact is set with `blackboard.Set(fact, value)`,
  and `Remove` takes it off. `Read` gives `default` (0, false, null) when nothing holds it, and `Age` the seconds since
  the value found was written, `float.MaxValue` when there is none.
- A worked-out fact has a `read` function instead, run for the blackboard the read starts on: its value is kept there
  and given again until it is older than `keep` seconds (0 works it out once an instant). It never looks up the chain.
  `Set` on one is reported and refused, in a release build too, and a `keep` below 0 throws.
- Each brain has a blackboard of its own, which ends with it; each player has one (`player.Blackboard()`), and so has the
  game (`Game.Instance.Blackboard()`). A read goes up a chain, and the first blackboard holding the fact wins: a unit
  brain's, then its unit's owner's, then the game's; a player brain's, then its player's, then the game's; a game
  brain's, then the game's; a player's, then the game's. A blackboard's `Unit` and `Player` say whose it is, for a read
  function: a unit brain's `Player` is the unit's owner now.
- A unit given to another player (`unit.Owner = other`) has its brain read the new owner's blackboard from then on,
  with its own facts kept. The brain is not woken.
- A unit brain's `Order`, `OrderAt` and `OrderOn` reach the game only when the order is new. A repeat, the same order
  on the same target or to a place within 32 of the last, gives true and is dropped while the unit still carries out
  the order its `CurrentOrder` read just after the last one was sent, or while the unit is idle and has done it:
  within 64 of the place asked for, its target dead or gone, or neither. It is sent again once another order took
  over, when the unit is idle with its target alive, and after its owner changed, as the game stops a unit it gives
  away. A unit idle short of the place gets it once more; idle again within 32 of where it stood then, as in a crowd
  jammed at one place, it has done it, and only an idle stop elsewhere, an order that is no repeat or a new owner sends
  it again. An order the game refused is not kept, so the next is sent. The unit's own `Order`, `OrderAt` and
  `OrderOn` send every time.
- `Build<T>(x, y)` and `Train<T>()` (or with a type id) build and train: see [below](#building-and-training).
- Brains and blackboards are the same on every machine: think, read and write outside `Local.For`.

### Full control

A unit brain leans on the game by default: between its orders the game's own unit AI acts, as for any unit. An idle
unit picks enemies near it and fights them, hits back, answers a call for help, a creep goes home, and a computer's
unit is sent back after its attack-move ends. Set `FullControl = true`, in `OnAdded` or at any time, and the unit does
only what code orders:

```csharp
protected override void OnAdded()
{
    ThinkEvery = 0.25f;
    FullControl = true;                                           // the unit no longer fights or walks by itself
}
```

- A target the unit picks by itself while it carries no order, idle or on Moonwell's hold, is answered at once with
  hold position, and the unit's brains are woken to think at the next step, so a unit that killed its target is
  ordered on within 0.02 s. A unit that code put on hold position already holds, and gets nothing.
- Every order not from code, the game's own, an AI script's or a person's click, is answered with hold position at the
  loop's next step, within 0.02 s. The unit's brains forget the order they last sent, so their next one reaches the
  game, and are woken to think in that step. It is not answered inside its event: there hold position doesn't hold,
  and for a computer's unit sent back after an attack-move it closes the game. Several in one step get one answer, an
  order from code before the step drops it, and so does a reaction that refuses it. The unit's `OnOrdered` and the
  map's `OnUnitOrdered` still hear them. An item's use, a toggle or an autocast change nothing the unit does and get
  no answer.
- An order from code always goes through: the brain's own, the unit's `Order`, `OrderAt`, `OrderOn`, `Build` and
  `Train`, and the stop that `MoveTo` or a change of owner gives. The order that comes back after a queued one from
  code (`Queue`, `QueueAt`, `QueueOn`) counts as from code when it was, so a unit given a move and then a queued
  order in front of it goes on with the move; one that was a player's is answered as before. The repair the game
  orders a human's worker to do on the building its `Build` just laid down counts as from code too; a build given with the natives does not. On the brain's attack-move the unit fights what it meets, as an attack-move
  does. An order the unit already carries when control begins goes on until the brain orders it.
- An enemy right beside the unit is still hit, as on hold position. The unit doesn't sleep at night.
- The unit is under full control while any of its brains has it. Setting it false, or the last such brain ending,
  gives the unit back: it sleeps again if it could, and one left on Moonwell's hold gets a stop, so the game picks up
  at once. A hold from code is left as it is, and a dead or removed unit gets no stop.

### Building and training

A unit brain gives build and train orders by class or type id. They count as from code, so a worker or a hall under
full control isn't put on hold for them:

```csharp
public sealed class Mason : UnitBrain
{
    public float SiteX, SiteY;                                    // from Paths.BuildSpots

    protected override void OnAdded() { ThinkEvery = 0.5f; FullControl = true; }
    protected override void Think() => Build<Human.Units.Farm>(SiteX, SiteY);  // builds it, and again if it is destroyed
}

public sealed class HallBrain : UnitBrain
{
    public int Wanted;

    protected override void OnAdded() => ThinkEvery = 1f;

    protected override void Think()
    {
        if (Wanted > 0 && Train<Human.Units.Peasant>())           // false with too little gold or a full queue
        {
            Wanted--;
        }
    }
}
```

- `Build` can be called at every think. A repeat, the same type at a place within 32, sends nothing and gives true
  while the worker goes there, while its building is raised, and once it is finished, until the building is cancelled
  or destroyed. With nothing laid down the order is sent again, so a worker that had too little gold goes once there
  is enough. The brain knows its building by its type, place and player, and by the worker that still carries the order.
- A human's worker that left its unfinished building, put on hold or sent elsewhere, is sent back to it with
  `Orders.Repair` at the next `Build`. The other races' buildings don't need it: an orc's or a night elf's worker is
  inside its building, reading the building's id as its order, and an acolyte is free about a second after it starts.
- A place the game refuses gives false, and leaves the worker on the order it had. Ask `Paths.CanBuild` or
  `Paths.BuildSpots` for a place first; another worker may still take it on the way.
- `Train` reaches the game at every call, as each is one more unit, so count what you ask for. `OnTrained` tells when
  one is done.
- In a tree, the `Build` node builds one building and ends with it ([behaviour trees](#ai-behaviour-trees)).

The melee and campaign AI scripts are the game's natives: `Natives.StartMeleeAI(p, "human.ai")` runs from a Moonwell
map, as do `StartCampaignAI`, `PauseCompAI` and `CommandAI`. A full-control brain on a unit of such a player undoes
the script's orders to it.

## AI: choosing by scores

A brain with several things it could do can score each one at every think and run the best, which is called utility
AI. An option's score comes from facts on the blackboard, each put through a curve.

```csharp
using Moonwell.AI;

public sealed class Grunt : UnitBrain
{
    static readonly Fact<float> Life = new Fact<float>("life", keep: 0.25f,
        read: board => board.Unit!.Life / board.Unit!.MaxLife);
    static readonly Fact<int> EnemiesNear = new Fact<int>("enemies near", keep: 0.5f, read: board =>
        Find.InRange<Unit>(board.Unit!.X, board.Unit!.Y, 600f, u => board.Player!.IsEnemy(u.Owner)).Count);

    public float HomeX, HomeY, GoalX, GoalY;
    readonly Choice choice;

    public Grunt()
    {
        choice = new Choice
        {
            new Option("flee", Flee)
            {
                { Life, Curve.Falling },                     // life is 0..1 already
                { EnemiesNear, 0, 6, Curve.Rising },         // 0 to 6 enemies, scaled to 0..1
            },
            new Option("fight", Fight) { { Life, Curve.S(0.3f, 10f) } },
            new Option("rest", Rest, weight: 0.2f),          // no inputs: scores its weight
        };
    }

    protected override void OnAdded() => ThinkEvery = 0.25f;

    protected override void Think() => choice.Run(Blackboard);   // scores the options and runs the best

    void Flee() => OrderAt(Orders.Move, HomeX, HomeY);
    void Fight() => OrderAt(Orders.Attack, GoalX, GoalY);       // attacks what it meets on the way
    void Rest() => Order(Orders.Stop);
}

unit.Add(new Grunt { HomeX = unit.X, HomeY = unit.Y, GoalX = camp.X, GoalY = camp.Y });
```

- An option is a name, the method it runs and a `weight`, 1 unless given; a weight below 0 throws `ArgumentException`,
  in the constructor or when `Weight` is set. Its inputs go in braces after it, each a fact and a curve.
- An input reads its fact as `Read` does: up the chain, and worked out when the fact is. A `float` fact with no range is
  taken as 0..1 already. With a range, the value is scaled from min..max to 0..1, as (value - min) / (max - min), and
  clamped: 4 enemies of 0 to 6 is 0.67, and 9 is 1. A max below the min turns the range round, and a min equal to the
  max throws `ArgumentException` when the input is added. An `int` fact always has a range, and a `bool` fact none:
  false is 0, true is 1.
- An option's score is its inputs' scores multiplied, evened out over how many there are (the n-th root: the square
  root for two), times its weight. With life at 0.2 and 4 enemies near, flee's inputs give 0.8 (0.2 through `Falling`)
  and 0.67 (4 of 0 to 6 through `Rising`): 0.8 × 0.67 = 0.53, evened over two inputs 0.73. Fight scores 0.27 and rest
  0.2, so the grunt flees. One input's score is taken as it is, and an option with no inputs scores its weight.
- Inputs are read in the order added, and once one scores 0 the option scores 0 and the facts after it are not read:
  put a fact that rules an option out first, and a costly worked-out one last.
- `choice.Run(board)` scores every option once and runs the best, on a tie the one added first. The option it picked
  stays `Current` until another scores more than its score times 1 + `Keep`; then the best of those wins. `Keep` is
  0.1, so 10% (below 0 throws `ArgumentException`): flee at 0.73 stays against fight at 0.80 and gives way to 0.81.
  This stops a unit flipping between two options that score about the same: a brain's orders drop only a repeat of
  the same order, and every new one holds the unit up.
- An option scoring 0 never wins: a current one at 0 gives way to anything above 0, and when every option scores 0, or
  there are none, nothing runs and `Current` is null.
- `Pick(board)` gives the winner, or null, without running it, and `Current` is what the last `Pick` gave; `Run` is a
  `Pick`, then the winner's `Run()`. `option.Score(board)` gives one option's score. A `Choice` belongs to one brain,
  as it keeps `Current`: make it in the brain's constructor, where the options' methods are the brain's own.
- A curve turns an input of 0..1 into a score of 0..1, and `curve.Of(x)` gives it. The input is clamped to 0..1 first,
  and so is the result.

| Curve | Gives |
|---|---|
| `Curve.Rising` | x |
| `Curve.Falling` | 1 - x |
| `Curve.Line(from, to)` | from + (to - from) × x: `from` at 0, `to` at 1, a straight line between |
| `Curve.Power(exponent)` | x to the power `exponent`: above 1 it rises late, below 1 early; 0 or less throws `ArgumentException` |
| `Curve.S(middle, steepness)` | 1 / (1 + e^(-steepness × (x - middle))): 0.5 at `middle`, sharper the higher `steepness`; a negative one falls |
| `Curve.Step(at)` | 0 below `at`, 1 from `at` on |
| `Curve.Points(x, y, x, y, ...)` | straight lines between the points |

- `Points` takes x, y pairs, x never going down: below the first x it gives the first y, past the last x the last y,
  and two points at the same x make a jump, the later y at exactly that x. No points, an odd count or an x below the
  one before throws `ArgumentException`. A map makes no curve of its own: `Points` draws any shape.
- Weights, ranges and whole curves can come from a CSV in `data` ([Data files](#data-files)), a curve as its `Points`
  in one list column. With `data\grunt.csv` holding the header `Id,Weight,Enemies,Curve:float` and the row
  `Flee,1,6,0;1;0.5;0.6;1;0`, the constructor reads `var flee = Data.Grunt.Flee;` and gives `weight: flee.Weight`,
  `{ Life, Curve.Points(flee.Curve) }` and `{ EnemiesNear, 0, flee.Enemies, Curve.Rising }`. The `:float` keeps a
  curve of whole numbers, such as `0;1;1;0`, a list of `float`s, as `Points` takes. `Keep` can be set from data too.
- An option's action is a plain method, so it can run anything, a behavior tree included.

### Scoring a list

A brain choosing among things it is given at each think, a colony worker among the jobs a planner posts or a gatherer
among the trees near its mill, uses a `Choice<T>`: each option is scored for each thing, with inputs that read the
thing, and the best option wins with its thing.

```csharp
public sealed class Worker : UnitBrain
{
    public Planner Planner = null!;                        // the map's own: posts Job objects
    readonly Choice<Job> work;

    public Worker()
    {
        work = new Choice<Job>
        {
            new Option<Job>("build", Build)
            {
                { "urgency", job => job.Urgency, Curve.Rising },                              // 0..1 already
                { "distance", job => Maths.Distance(Unit.X, Unit.Y, job.X, job.Y), 0, 4096, Curve.Falling },
            },
            new Option<Job>("repair", Repair, weight: 0.3f) { { Tired, Curve.Falling } },     // a fact, as on an Option
        };
    }

    protected override void OnAdded() => ThinkEvery = 0.5f;

    protected override void Think() => work.Run(Blackboard, Planner.Jobs);   // scores every pair and runs the best

    void Build(Job job) => OrderAt(Orders.Move, job.X, job.Y);
    void Repair(Job job) => OrderOn(Orders.Repair, job.Building);
}
```

- `Choice<T>` takes things of a class (a unit, a destructable, a job of the map's own), told apart by reference, and
  `Option<T>`'s action takes the thing it won with. The list is the brain's to give at each think, as it changes:
  any `IReadOnlyList<T>`, a `List<T>` or an array.
- An input is a function of the thing and a curve, `{ job => value, curve }` for a value of 0..1, or with a range,
  `{ job => value, min, max, curve }`, scaled and clamped as a fact's is; a name in front (`"urgency"`) is what the
  brain view shows, and one with none shows as `input 1`, `input 2`. A fact input, as on an `Option`, reads the
  blackboard and scores the same for every thing. The inputs are multiplied, evened out and weighted as an `Option`'s.
- `Run(board, list)` scores every option for every thing, the options in the order added and for each the things in
  the list's order, and runs the best pair: on a tie the option added first, then the thing first in the list. The
  pair it picked stays, `Current` and `CurrentItem`, until another scores more than its score times 1 + `Keep`, as a
  `Choice`'s option does. A current thing gone from the list scores 0, so the best above 0 takes over. An empty list,
  or every pair at 0, runs nothing, and `Current` and `CurrentItem` are null.
- `Pick(board, list)` gives the winning option without running it, its thing in `CurrentItem`, and
  `option.Score(board, thing)` one pair's score. Scoring reads every input for every thing at every think: with 3
  options and 40 trees that is 120 scores, so a long list wants a longer `ThinkEvery` or a shorter list.
- The brain view and the log show it as a `Choice`: each option with its best score over the list, `>` on the current
  one with its thing (a Moonwell object by its panel name, anything else by its `ToString()`) and its inputs' values
  for that thing. `-force` has an option win with the thing it scored best for, and the log keeps a line when the
  option or the thing changes: `choice 1: build Farm 2 0.92 (was build Farm 1 0.82)`.

## AI: behaviour trees

A brain can think with a behaviour tree: nodes built once, run from the root at each think, going on where the last
pass left off.

```csharp
using Moonwell.AI;
using static Moonwell.AI.Nodes;

public sealed class Guard : UnitBrain
{
    public static readonly Fact<Unit?> Alarm = new Fact<Unit?>("alarm");
    static readonly Fact<bool> Hurt = new Fact<bool>("hurt", keep: 0.5f,
        read: board => board.Unit!.Life < board.Unit!.MaxLife * Data.Guards.Gate.FleeBelow);

    public float HomeX, HomeY;
    public Route? Out, Back;
    readonly Tree tree;

    public Guard()
    {
        tree = new Tree(this,
            Select(
                When(Hurt, MoveTo(() => HomeX, () => HomeY)),   // cuts in when Hurt turns true
                When(Alarm, Attack(Alarm)),
                Repeat(Sequence(FollowRoute(() => Out), FollowRoute(() => Back)))));
    }

    protected override void OnAdded() => ThinkEvery = 0.25f;
    protected override void Think() => tree.Run();
}
```

- A brain makes its tree in its constructor, `new Tree(this, root)`, from the helpers of `Nodes`, and runs it in
  `Think`: each `tree.Run()` is one pass from the root, giving `Status.Running`, `Succeeded` or `Failed`. A node that
  gives Running goes on at the next pass, and a root that ended starts again. A node is in one tree, at one place, so
  each brain builds its own: a node put in a second place throws. `tree.Stop()` cuts off every running node; called
  from a node during a pass, it waits for the pass to end. A `Run` from inside a `Run` of the same tree is reported
  and refused.
- Control: `Sequence` runs its children in order until one fails, `Select` until one succeeds; `Parallel` runs every
  child at each pass, failing as soon as one fails; `Repeat(child, times)` starts the child anew each time it
  succeeds, forever without `times`; `Invert` swaps success and failure, and `Succeed` succeeds however its child ends.
- Checks and waits: `If(condition)` checks once, as a sequence's guard, and `When(condition, child)` runs the child
  while the condition holds, checked at every pass; both also take a fact, a `Fact<bool>` holding when true and a fact
  of a class when not null. `Wait(seconds)` waits; `Cooldown(seconds, child)` fails without starting the child until
  that long after it ended; `Timeout(seconds, child)` halts a child that has run that long and fails. `Do(() => ...)`
  is a leaf of your own function.
- Unit actions order the unit through its brain, so a repeat it carries out never reaches the game. Each fails for a
  dead or removed unit and a refused order, and on a player or game brain's tree is reported and fails.
  - `MoveTo(() => x, () => y)` succeeds within 64 of the place, read at every pass so a moving place is followed.
  - `Attack(target)`, a function or a `Fact<Unit?>`, follows a new target, succeeds once it dies, and fails when the
    unit stands idle with it alive, as one that can't see or reach it.
  - `Cast(order)`, at a place or on a target, runs while the unit carries the order out and succeeds once it stops: a
    stun reads the same as a spell that went off. A second cast of the same spell is sent, and so is one on another
    target; a cast the unit still carries out as its brain last gave it is only watched. `Cast<Human.Abilities.Thunderclap>()`,
    with the same forms, takes the order from the ability's class: the one the build registered for it, or for Life Drain
    (`ANdr`, `ACdr`) and Firebolt (`ANfb`, `ACfb`, `Awfb`), whose game data gives no order, the engine's `"drain"` and
    `"firebolt"`. A class with no order known throws; give `Cast` the string then.
  - `FollowRoute(() => route)` walks a `Route`'s points from the end of the stretch between two points nearest the
    unit; `FollowRoute(() => route, Orders.Attack)` attack-moves. A route has no loop, so a patrol is a way out and a
    way back, repeated. A map gets a `Route` from `unit.FindPath(x, y)` (Moonwell.Pathing) or a procgen road's
    `road.Toward(place)`.
  - `UseItem(() => item)`, at a place or on a target, watches the use as `Cast` does, and a use of the item the unit
    still carries out is only watched. A potion leaves no order to watch, so it succeeds at once.
  - `Nodes.Build<Human.Units.Farm>(() => x, () => y)`, or with a type id, reads the place at its start, runs while the
    worker goes there and the building is raised, and succeeds once it is finished. It sends a human's worker back to
    its unfinished building. It fails when the game refuses the place, when the unit is idle just after the order, as
    with too little gold, when it is found idle a second time with nothing laid down, and when the building is cancelled
    or destroyed. Write `Nodes.Build` in a brain's class, where `Build` alone is the brain's own order. A night elf's
    ancient uses up its wisp as it is finished, and the wisp's brain ends soon after.
  - `MoveTo` and `FollowRoute` also fail when the unit is idle short of the place just after the order, as one jammed in
    a crowd after its one more try.
- Utility AI: `Pick(Scored(() => score, child), ...)` runs the option with the best score, re-scored at each pass; 0 or
  less is never picked. A running option is kept unless another beats it by more than a tenth or its own score drops
  to 0 or less, and with none above 0 it fails.
- Interrupts: a `When` directly in a `Select` is watched. While a child below it runs on, the first `When` above it
  whose condition holds and whose child does not fail at once cuts in: its branch takes over, then the child that ran
  is stopped, so that child's `Stop` runs after the new branch has started. A `When` whose child fails at once, as an
  attack on a dead target, leaves the running child alone. A running `When` whose condition no longer holds fails, and
  the select goes on to the next child in the same pass. Nothing outside the select is watched, and an `If` never is.
- Thresholds and timings are numbers to tune: keep them in a `data` file and read them through `Data`, as
  `Data.Guards.Gate.FleeBelow` above comes from `data\guards.csv` ([Data files](#data-files)).

A map's own node derives from `Node`:

```csharp
public sealed class Chop : Node
{
    protected override void Start() => OrderOn(Orders.Harvest, Read(TreeNear)!);
    protected override Status Run() => Read(TreeNear)!.IsAlive ? Status.Running : Status.Succeeded; // until it falls
    protected override void Stop() { }   // cut off by an interrupt
}
```

- `Start` runs when the node starts, at the first pass that reaches it and again after it ended; `Run` gives its status
  at each pass; `Stop` runs only when it is cut off while running, by an interrupt, its parent ending or `tree.Stop()`,
  never when it ends by itself.
- It reads `Unit`, `Blackboard` and `Read(fact)` (here `TreeNear`, a map's `Fact<Destructable?>`) and orders the unit
  through the brain with `Order`, `OrderAt` and `OrderOn`, so repeats are dropped as the actions' are.

## AI: combat

Add the `Moonwell.AI.Combat` package, on `Moonwell.AI`, for units that walk a lane and fight what they meet: a ready
`LaneWalker` brain, and the fighter and tree nodes it is built of, for a map's own brain. It also has
[squads](#squads), units that stand and march together.

```csharp
using Moonwell.AI.Combat;

unit.Add(new LaneWalker(road.Toward(camp))                // a Route: a procgen road, or unit.FindPath(x, y)
{
    MeetRange = 600f,                                     // 0, the default: the unit's acquisition range
    Targets = { Target.Nearest, Target.Weakest.Weight(2f), Target.By(u => u is Hero ? 1f : 0.3f) },
    Spells =
    {
        Spell.On(StormBolt, "thunderbolt", when: t => t is Hero),               // on its target
        Spell.Self(ThunderClap, "thunderclap", when: f => f.EnemiesNear >= 3),  // no target
        Spell.OnSelf(FrostArmor, "frostarmor", when: f => f.EnemiesNear >= 2),  // on itself
        Spell.Ally(HolyLight, "holybolt", when: a => a.Life < a.MaxLife / 2),   // a hurt ally, itself counted
        Spell.At(Blizzard, "blizzard"),                                         // at its target's place
    },
    PullBack = { Below = 0.25f },                         // the rest stay at their defaults
});
```

- `StormBolt` and the others are ability ids, `ObjectTypes.FourCC("AHtb")`; `Spell.On<StormBolt>("thunderbolt")`
  takes a registered ability class instead. The order string is the one the game casts the ability with.
- A lane walker thinks every 0.25 s with full control ([Full control](#full-control)), both set in its `OnAdded`; a
  map's own `OnAdded` changes them after `base.OnAdded()`. Its tree, built at its first think, pulls back while it
  should, else fights while it meets an enemy, else walks its route.
- It meets, at each think, a living enemy unit its owner sees (an order at an unseen unit is refused), structures too,
  within its meet range, and one that damaged it in the last 3 s however far. It keeps the spot where it stood at the
  first think with a target, and an enemy farther than `Leash` from it is not fought: 2,100, the default, about the
  game's own chase limit. That limit ends only a chase of a target the unit picked itself; an `attack` from code chased
  3,960 in 15 s (3.0.1.24371), so the leash is the walker's only one. A fleeing enemy that crosses it is dropped and the
  walker goes back. Once back on its route, within 64 of it anywhere along it, with no target, it forgets the spot.
- An enemy it can't attack is set aside for 3 s, and the next best is fought at once: one whose attack the game
  refuses, or one still alive when the unit is found idle after its attack on it, as it can't reach or see it. It
  still counts near.
- `Fights = u => ...` keeps it to a set of units: asked at each think for every unit it finds, enemy or ally, an
  attacker too, a unit it says false for is neither met nor counted in `EnemiesNear`, `AlliesNear` or the outnumbering,
  so an arena's walkers leave out units of the same players outside their battle. The default leaves out Neutral
  Passive's units (a gold mine, critters, a shop), which count as enemies; a map's own filter replaces it, so one that
  should still leave them out says so (`u => u.Owner != Player.NeutralPassive && ...`). Set to null, every unit.
- It walks its route with `move`, which never fights on the way, taking it up at the end of the stretch between two
  points nearest it, as `FollowRoute` does, so after a fight it goes on from where it is. With no route it stands and
  fights where it is, and walks back to where its fight started.
- `ByAttackMove = true` makes it march instead and leave the fighting to the game, as a Castle Fight map's units do:
  at its first think it has the unit attack-move (`attack`) to the next point ahead on its route, taken up as above, and
  then to each later point (it orders the last point and queues the earlier ones, as the game runs queued orders newest
  first), so the game carries the unit along the route and picks its targets on the way: a unit with an attack before a
  building, and one that runs is followed however far off the route. The brain gives no order after that: a think only watches the unit, which is
  done once it stands within 64 of the last point. It has no full control, which would answer the game's own picks with
  hold position, and `Targets`, `Spells`, `PullBack`, `MeetRange` and `Leash` do not apply. Set it before the brain is
  added. A unit that goes idle on the way, as when something cleared its orders, stands until it is ordered again,
  unless `Resend` is set.
- `Resend = new IdleResend { Period = 0.25f, BatchSize = 10, Throttle = 1f }` (those are the defaults) sends units
  that stand idle (`CurrentOrder == ""`) on again, as the first orders did, from the next point ahead. Walkers given the same `IdleResend` share its one timer and its one batch: at each `Period` it
  goes round them, taking up where the last period left off so that every idle unit has its turn, and sends on at most
  `BatchSize` of them (0 sets no limit), none that was sent on in the last `Throttle` seconds. The timer runs while a
  walker uses it; a walker whose unit has died or whose brain ended is forgotten. A unit at the last point is not sent.

```csharp
var resend = new IdleResend();                            // one for all the walkers of a lane
unit.Add(new LaneWalker(lane) { ByAttackMove = true, Resend = resend });
```

The target is picked by rules, each scoring every enemy met from 0 to 1 against the others met at the same think, so
the best of them scores 1 and none scores 0:

| Rule | Scores an enemy |
|---|---|
| `Target.Nearest` | the nearest distance over its distance, a distance below 16 counted as 16 |
| `Target.Weakest` | the least life left over its life left, as amounts, not shares of the most |
| `Target.MostDangerous` | its damage a second over the most: the middle of its white damage over its attack cooldown, below 1 counted as 1 |
| `Target.Attacker` | 1 when it damaged the walker in the last 3 s, else 0.5 |
| `Target.By(u => ...)` | the function's value, clamped to 0..1; 0 rules the enemy out |

- An enemy's score is its rules' scores, each to the power of its weight, multiplied, then to 1 over the sum of the
  weights: (s1^w1 × s2^w2)^(1 / (w1 + w2)). `Weight(2f)` counts a rule twice, and 0 leaves its score out but still
  rules out at 0; a weight below 0 throws `ArgumentException`. With no rules, `Nearest`.
- With `Nearest` and `Weakest`, an enemy 200 away at full life and one 400 away at half life both score
  (1 × 0.5)^(1/2) = 0.71, and the first in the game's list of units in range wins. With `Weakest.Weight(2f)` the far
  one scores (0.5 × 1²)^(1/3) = 0.79 against (1 × 0.5²)^(1/3) = 0.63.
- The best wins, among equals the first in the game's list of units in range (an attacker met from beyond it comes
  after them), and stays the target until another scores more than its score times 1.1, 10% more, so a walker does
  not flip between two enemies. A target that died, can't be seen or is no longer met is dropped.
- Casting: at each think in a fight, the first spell in `Spells` whose aim has someone, whose condition holds and that
  is ready is cast through the brain: ready as `unit.CanCast(id)` says, the unit has the ability, its cooldown is over
  and its mana is at least the ability's mana cost now, all read from the game. The walker watches the cast as `Cast` does, while the unit's
  order id is the one read just after it, then goes back to the attack. At a cast's end the game leaves the unit idle,
  so the brain is woken once the unit's order id changes and attacks again within 0.04 s, not at its next think. A cast
  on a target out of range walks up to it first. The brain forgets its last order before a cast, as `Cast` does, so
  the same spell cast again once the last is over reaches the game.
- A spell the game refuses gives way to the next, and then the attack, in the same pass. A refused cast leaves the
  attack the unit carries out alone (3.0.1.24371), so that attack is not sent again.
- `On` and `At` take a condition on the target, `Self` and `OnSelf` (a spell on a unit, cast at the walker itself)
  one on the fighter, and `Ally` one on each ally in meet range, its own unit counted, checked from the most hurt (the
  least share of its most life) until it holds. With no condition, `Ally` takes the most hurt whose life is below its
  most, and the others always cast when ready.
- Pulling back: below 30% of its life (`Below`), or outnumbered, with at least 2 (`Outnumbered`) enemies in its meet
  range to each allied unit there, its own counted, structures on neither side and attackers beyond its meet range not
  counted. It walks back with `move` along its route to the start, from the start of the stretch between two points
  nearest it (the earlier of two equally near), or to `To`, and stands there on hold position, or as near as it gets in
  a crowd. Only there does it judge again, and it comes back when its own reason is gone: pulled back hurt, at or above
  70% of its life (`ComeBackAt`); outnumbered, once no longer outnumbered in its meet range where it stands, at any
  life. Then it is judged afresh. A `Below` and an `Outnumbered` of 0 never pull back. The settings are read at each
  think, so a `Below` set to 0 while it walks back for its life, or an `Outnumbered` set to 0 while it walks back
  outnumbered, lets it go at once, wherever it is.

A map's own brain makes a `Fighter` and builds a tree of its own from the same nodes:

```csharp
using Moonwell.AI;
using Moonwell.AI.Combat;
using static Moonwell.AI.Nodes;
using static Moonwell.AI.Combat.CombatNodes;

public sealed class CampGuard : UnitBrain
{
    public float HomeX, HomeY;
    readonly Fighter fighter;
    readonly Tree tree;

    public CampGuard()
    {
        fighter = new Fighter(this) { MeetRange = 800f, Targets = { Target.MostDangerous } };
        tree = new Tree(this,
            Select(
                When(fighter.ShouldPullBack, PullBack(fighter)),
                When(fighter.Meets, Fight(fighter)),
                MoveTo(() => HomeX, () => HomeY)));
    }

    protected override void OnAdded() => ThinkEvery = 0.25f;
    public override void OnDamaged(Damage damage) => fighter.Hurt(damage);   // notes the attacker
    protected override void Think() => tree.Run();
}
```

- `fighter.Meets()` and `fighter.ShouldPullBack()` check once an instant, whichever comes first: they find the enemies
  met and pick the target. `Target`, `EnemiesNear`, `AlliesNear` and `PullingBack` read what the last check found.
  Once it pulls back, `ShouldPullBack` holds until the unit is within 64 of where `PullBack` takes it.
- `Leash` counts from where the fight started. In a tree with no `WalkLane`, as this one, the fighter forgets that spot
  when the fight is over: at a check with no target and no enemy its owner sees in its meet range, nor one that
  damaged it in the last 3 s, the leash not counted. So each fight has its own leash, wherever the tree has moved the
  unit since. An enemy dropped at the leash keeps the spot while it stays in meet range, so it is not chased again
  from where the unit stands. While the fighter pulls back, the spot is kept.
- `Targets` and `Spells` are lists every machine shares: change them outside `Local.For` (MW0001).
- `fighter.Hurt(damage)` in `OnDamaged` notes the attacker and wakes the brain when it is new; a lane walker does it.
- `Fight(fighter)` casts or attacks the target and fails with none; `PullBack(fighter)` walks back and stands;
  `WalkLane(fighter)` walks the fighter's `Route`, and its fighter keeps the spot where a fight started until it is
  back on its route, or at the spot with no route, as a lane walker does. `AttackMoveRoute(fighter)`, or over a
  `Func<Route?>`, is the march of `ByAttackMove`: it gives its orders once, at its start, and is Running while the unit
  lives, Succeeded at the last point, Failed with no route, for a dead unit and for a refused first order. A class that
  inherits `LaneWalker` overrides `Root()` for its own tree.
- In a fast simulation a walker meets, walks, fights, casts and pulls back. A cast is held as any order, then its
  cooldown starts and its mana is spent, and the walker attacks again; what the spell does stays the game's (see
  [Fast simulation](#fast-simulation)).

### Squads

A `Squad` is units that stand and march together: each gets a spot of its own around a place, and on a march they keep
together on the way.

```csharp
var squad = new Squad(footman, knight, priest) { Fits = Terrain.IsWalkable };   // Moonwell.Terrain
squad.Stand(x, y);                        // each straight to its own spot around (x, y)
squad.March(x, y);                        // together, straight there
squad.March(knight.FindPath(x, y));       // together, along a route (Moonwell.Pathing, or a procgen road)
Every(0.25f, () => squad.Order());        // gives the orders that are due; Order(Orders.Attack) attack-moves
if (squad.Arrived) { /* all in their spots */ }
```

- A squad gives no orders by itself. Use one of three: call `squad.Order()` about every 0.25 s, put `Lead(squad)` in
  the tree of a brain that commands them all, or put `KeepPlace(squad)` in the tree of each member's own brain. A
  member whose own brain orders it takes `KeepPlace`, so that the two don't order it by turns.
- The spots are the place itself, then rings around it, `Spacing` apart (176, the default). Standing, a member less than
  half of that from a spot keeps it, so one at the place stays there. The others get theirs by where they are among
  each other, so their ways don't cross. `squad.SpotOf(unit)` gives a member's.
- On a march the faster members have the spots in front, so none stands waiting in a slower one's way, and the spots
  turn with the way. Move speeds are read as the march is given its place, and those within 1 count as the same.
- `Fits` says where a unit can walk. It is asked at most each 32 from the place to each spot, so no spot is beyond a
  wall or a cliff. On a march, a member's spot on the way is moved in toward the route where it doesn't fit, as in a
  narrow pass. With none, every spot is taken. Members with no spot left, past 16 rings, get the place itself.
- On a march each member walks to its spot around a point ahead of the squad. The point moves on by `Step` (400, the
  default) once the member farthest from its spot is within half of it, so the fast wait for the slow. Move speeds are
  not changed. A longer step gives fewer orders and lets the squad spread more.
- A squad never waits for good: once the farthest member has come no nearer for 3 s, as one jammed or in a fight, the
  point moves on all the same. `Remove(unit)` leaves one behind at once. The dead, and those in a transport, are not
  waited for. `Add(unit)` gives a new member the first free spot.
- In the game (3.0.1.24371), squads of footmen and knights, every third unit slowed to 200, marched about 3,100. Ten
  came to their spots within 1.3 s of each other, the last after 16 to 18 s, and thirty within 2.4 s, the last after
  21 s, with 7 to 8 orders each. Round a wall with a gap 256 wide, 3,500 along the route, thirty came within 2.7 s, the
  last after 38 to 41 s, up to 1,900 apart on the way. Ten sent by one plain `move` each to the same place came
  within 400 of it 6.3 s apart.
- A straight march goes to its place as if nothing were in the way, so give it a route round walls and cliffs. A
  march along a route goes first to the end of the stretch between two points nearest the squad's centre.
- `Stand` and `March` to a place within 32 of the one they have change nothing, nor does `March` along the same route,
  so a brain can call them at every think.

In a tree, `Lead` works in any brain's, a player's too, and `KeepPlace` in a member's own:

```csharp
// A commander: a player brain whose members have no brains of their own.
tree = new Tree(this, Lead(squad, Orders.Attack));   // Running on the way, Succeeded once the squad has arrived

// A soldier: each member's own brain, with a fighter; it fights what it meets, else keeps its place.
tree = new Tree(this, Select(When(fighter.Meets, Fight(fighter)), KeepPlace(squad)));
```

- `Lead` fails with no place, or with no living member outside a transport. `KeepPlace` succeeds at the member's spot
  around the squad's place, and fails for a unit that is no member and one that can't get nearer, as `MoveTo` does. Put
  it in every member's brain: one that doesn't walk holds the march up, 3 s at each step.
- A fast simulation shows the spots, the pace and the orders, but not crowding, as its units have no collision.

## AI: tools

In a development build, the [debug mode](#debug-mode) shows what a brain thinks and lets you push it from chat. Select
a unit, a player or the game holding a brain (Ctrl + click, or `-brain Guard`), and the panel shows each of its brains:

```
Guard  every 0.25 s  logged
1 > Select
2   When hurt false
3     MoveTo
4 >   Repeat
5 >     Sequence
6 >       FollowRoute
7         FollowRoute
choice 1
8 > flee 0.73  life 0.20, enemies near 4.00
9   fight 0.27
facts
  hurt false 0.1 s
  food (Player 1) 12 3.0 s
```

- The head line: the brain's class, how it thinks (every so many seconds, or on wake), and `logged` while the log
  follows it.
- Its trees, in the order made, a line a node: indented by depth, `>` on a running node, the fact a `When`, `If` or
  `Attack` was made with, a `When`'s or `If`'s last value, and `forced`.
- Its choices, each one picked on the brain's blackboard: the options with their last scores, `>` on `Current`, and the
  current one's inputs with their last values.
- Its facts: every fact held on its blackboard and up its chain, with its value and age; one from up the chain says
  whose. An enum shows as its number, as the game's Lua keeps it.
- Nodes and options are numbered for `-force`, through the object's brains in the order added: each brain's trees
  depth first, then its choices' options. A brain whose lines don't fit shows each subtree that isn't running as one
  line ending in `+n`, the nodes it folds, and the numbers skip them.

| Chat | Does |
|---|---|
| `-brain Guard` | counts the brains of a class (in any case) and selects the next object holding one |
| `-brainlog` | logs the selected object's brains; `-brainlog Guard` every brain of a class, those made later too; either again stops the log and writes it to `CustomMapData\Moonwell\brains.txt` |
| `-force 3` | forces line 3: a `Select`'s or `Pick`'s child runs, the parent trying no other; a `When`'s condition reads true; a choice's option wins whatever the scores. `-force` alone lets go of every force on the selected object |
| `-fact hurt true` | sets a written fact for the selected object's brains where each one's read finds it, up its chain (its own blackboard, its player's, the game's), or on its own when none holds it: the value is the last word, read as the fact's `int`, `float`, `bool` (`true`, `false`, `1`, `0`) or `string` |
| `-fact game food 0` | sets it on the game's blackboard; `-fact player food 0` on the selected brain's player's, or with nothing selected yours |
| `-wake` | wakes the selected object's brains |

- The log keeps a line only when what won changes: a choice's `Current`, a `Select` or `Pick` running another child, or
  a `When` cutting in or ending. A line has the game time, the brain's object (and its class when the object holds
  more than one brain), the change, and up to 8 facts the brain read in that think, with their values and ages:

  ```
  12.25 Footman 3  choice 1: flee 0.61 (was fight 0.40)  life 0.31 0.2s, enemies near 4 0.1s
  12.40 Footman 3  tree: line 2 When hurt cut in  hurt true 0.0s
  ```

  One log runs at a time. It keeps the newest 2,000 lines, and the panel shows the last 5 while it runs.
- A brain adds lines of its own reasoning with `Log(text)`, for a rule-based brain whose decisions are no choice or
  tree: written in a think, a line is kept at the think's end, before its choices' and trees' changes, with the facts
  read in that think; written anywhere else, at once with none. Nothing while the log doesn't follow the brain, and a
  release build leaves the call out, text and all.

  ```csharp
  if (Read(FarmsMake) < Read(ColonyEats))
  {
      Log("farms short: " + Read(FarmsMake) + " for " + Read(ColonyEats));
      PostFarm();
  }
  ```

- A force holds until `-force` alone, with the mode off too. A `When` forced in a `Select` is both: the select runs it,
  and its condition reads true.
- `-fact` finds the fact by its name, in any case, among the facts made so far. It refuses a worked-out fact, a name
  two facts share, and a fact of another type. A fact whose own name starts with `game` or `player` is still found by
  its whole name. Up the chain, `-fact food 0` on a unit whose player holds `food` changes it for every brain of that
  player, as their reads find it there; a brain holding its own copy reads that first.
- The commands answer only while the mode is on and are listed by `-help`; a map's own command of the same name wins,
  with a plain note once, not a failure (since 0.38.0).
  Everything they read and change is the same on every machine. A release build has none of it.

## Fast simulation

The `Moonwell.Simulation` package runs a map's own code in .NET on a fake of the game, faster than real time: its
components, brains, reactions and timers, with units that walk, chase and fight by their object data. A test plays a
map's AI through a fight or a long game and checks what it decided. The same seed gives the same run.

It goes in a test project beside the map project, or in the map project's `tests` folder, which a new project's
`.csproj` leaves out of the map (`<Compile Remove="tests/**" />`): the build compiles every other `.cs` under the map
project into the map. Only the test project references `Moonwell.Simulation`; a package the map project uses goes into
the map's Lua.

```
MyMap\MyMap.csproj                the map
MyMap.Tests\MyMap.Tests.csproj    the tests
MyMap.Tests\GuardTests.cs
```

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\MyMap\MyMap.csproj" />
    <PackageReference Include="Moonwell.Simulation" Version="0.16.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>

</Project>
```

`dotnet test MyMap.Tests` runs them. A map whose code names `Data`, `Placed` or `Lua` needs a `moonwell build` first,
which writes those classes for the compile.

Moonwell's analyzer leaves a test project alone (one the test SDK marks with `IsTestProject`, as
`Microsoft.NET.Test.Sdk` does): its code runs only on .NET, so a test may loop over a dictionary such as
`sim.World.Files`. The map's own code is checked in the map's project as before.

```csharp
using Moonwell;
using MyMap;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)] // one simulation at a time

public class GuardTests
{
    [Fact]
    public void AGuardAnswersTheAlarmOnce()
    {
        var sim = Simulation.Start<Settings>(seed: 7);           // the map's start, as the game runs it
        var guard = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
        guard.Add(new Guard { HomeX = 0f, HomeY = 0f });
        var raider = Unit.Create(ObjectTypes.FourCC("ogru"), Player.Two, 1500f, 0f, Game.Instance);
        Player.One.Blackboard().Set(Guard.Alarm, raider);

        sim.Run(1f);                                             // the guard's brain thinks on its own meanwhile
        Assert.Equal(1, sim.OrdersOf(guard));                    // one attack reached the game, not one a think
        Assert.InRange(sim.StoodOf(guard), 0.15f, 0.17f);        // held once, at that order
        Assert.True(guard.X > 0f);                               // and on its way
    }

    [Fact]
    public void TheRaidsAreBeaten()
    {
        var sim = Simulation.Start<Settings>();
        Assert.True(sim.RunUntil(() => sim.Alive(Player.Two) == 0, 600f));   // ten minutes of the map's own raids
        Assert.True(sim.Alive(Player.One) > 0);
    }
}
```

- `Simulation.Start<Settings>()` starts the map as the game would: it makes the map on the fresh game, with no object
  class registered, as the game does (so an `ObjectTypes.IdOf<T>()` in a static field the map's constructor reaches
  throws, MW0067), then puts its slots playing on their teams (slot 0 as a person when it lists none), with teammates
  allied as the built map's `config` makes them (`Alliance.Allied`, plus shared vision and shared control when the team
  has them), registers its object classes, adds its `Components` and its `PlayerComponents` on each playing slot, then
  every `OnGameStart`.
  `Simulation.Start(map)` does the same with a map the test made before the call, when an earlier start's classes may
  still be registered, so it cannot show that throw. `Simulation.Start()` starts an empty game, with nothing of the
  map's, for units and brains the test makes by id. Either knows every standard class by its game id, so `hero.AddAbility<Human.Abilities.StormBolt>()`,
  `Unit.Create<Human.Units.Footman>(...)` and `ObjectTypes.IdOf<T>` work in both; the map's own classes, its
  `[Replaces]` ones too, are known only with the map's start. Either takes a `seed`: it gives the dice of the attacks,
  and the seed after it the map's own random numbers (`Game.Random` and a `Dice` made without a seed).
- `Simulation.Start<Settings>(components: [new Melee(), new MeleeAi()])` starts those components in place of the map's
  `Components`, each with its `OnGameStart`, to test a mode the map's start leaves out; the map's slots, classes and
  `PlayerComponents` stay. A component added after the start hears no `OnGameStart`, as in the game.
- Each start is a fresh game. It takes every stat's links and bases away (`From`, `Formula`, `CappedBy`, `SetBase`), the
  map's own stats in static fields too, puts the ready-made stats' limits back as they were made, and turns
  `StatsSystem.ShowTexts` back on; a stat the start makes anew is the one `Stat.Named` finds. A `Choice` kept in a static
  field starts with no current option, and a scoreboard of an earlier start lets go of a `Score` kept in one. An
  `Option` or `Choice` (`Option<T>` and `Choice<T>` too) kept in a static field and given inputs or options in the
  map's start code has each once after a second start: an input or option of an earlier start takes the place of the
  same one added again (the same fact or name, the same lambda for an unnamed input, an option of the same name), and
  what a static initializer or static constructor gave stays, whichever start ran it first. Two adds in one start still give two. Set stats up in the
  map's start code (its constructor, `OnGameStart`), not in a static initializer: that runs once in a process, so a
  test's second start would not see it.
- With the [Interactions](#interactions-and-finding) package in the map, `Find`, interactions and gizmos answer from the
  simulation's units where they stand: a unit has a place while it is alive, shown and not in a transport, and an item
  while it lies on the ground.
- A simulation installs neither the [Terrain](#terrain) nor the [Pathing](#pathing) package by itself, so code that
  calls `Paths.FindPathFor`, `Paths.CanStand`, `Terrain.IsWalkable` and the like throws until the test installs them:
  `var ground = sim.InstallPathing();` (after the start, before the code that asks). The ground is open: flat at height 0
  over the whole fake world (-4096 to 4096), walkable, flyable and buildable everywhere and with no water. Shape it with
  `ground.Block(minX, minY, maxX, maxY, GroundKinds.Walk | GroundKinds.Build)` (`GroundKinds.Fly` and `Float` too),
  `ground.Water(...)` and `ground.Clear(...)`, each by the 32 by 32 cells the rect touches; and give the types the code
  asks of with `ground.UnitType("hfoo", 31f, Movement.Ground)` (the simulation does not read the map's object files, so
  `Paths.CollisionOf` and `FindPathFor` know only the types given). Units stand in the way as the package sees them in
  the game: a living, shown unit on the ground, a building too, takes the square its collision size gives, and a unit's own
  square does not count against it; paths, as in the game, see the ground and what is set on it, destructables and
  buildings, not units. Left out: a unit's movement reads as `Ground` unless it flies, tiles, deformations and blight are
  not kept, and the ground does not read the map's own pathing, so a map's walls are the ones the test blocks. The
  answers are the packages' own code on a fake ground, not the game's: not checked in the game, so check a route's exact
  points there.
- With the [Frames](#frames) package in the map, the simulation installs a fake frames world before any `OnGameStart`,
  so a component that adds a frame at its start, or a test that adds one before it, works. `sim.Of(frame)` reads what
  the map set on the frame (`Text`, `Value`, `Alpha`, `Scale`, `Shown` on this machine, and the rest), and
  `sim.ShownTo(frame, player)` whether that player sees it: it and every frame it is in have not ended, are `Visible`
  (honouring `Visible` set inside `Local.For` on `sim.World.LocalSlot`), and none is
  another player's. `sim.Click(button, player)` raises the click as that player, so `Clicked` runs with them, and throws
  when the player could not click: the frame is hidden to them or does not take the mouse, or nothing listens to it.
  A frame set inside `Local.For` is one machine's alone: `sim.Of(frame).Shown` reads this game's local machine
  (`sim.World.LocalSlot`), and `sim.ShownTo` and `sim.Click` follow it for that slot. `sim.Frames` is the fake world itself, for the rest (the frames made, the TOC files loaded).
  `sim.TypeInChat(player, "-hi")` types in a person's chat box (its text becomes that, which runs `TextChanged` with it),
  `sim.PressEnterInChat(player)` sends the line as the game does (the chat line reaches `Chat` and `Command` first, then
  `TextChanged` with nothing and `Submitted` with the line; an empty line sends no chat line) and `sim.PressEscInChat(player)`
  closes the box and clears it, sending nothing. They throw `ExpectationFailed` for a slot no person plays.
- No destructable type is a tree in a simulation until a test adds it to `sim.World.TreeTypes`: `IsTree()` reads false.
- With a map, a player's files go in the folder the build would pick: the map's `SaveFolder`, else its name, else the
  map project's name, in letters and digits (and hyphens and underscores in a `SaveFolder`), so `sim.World.Files` holds `MyRpg\settings.txt`. An empty game writes
  under `Map`. A computer's slot has its `Slot`'s `Name`, as in the game; a person's slot stays `Player 1`, where the
  game shows the person's own name.
- With a map, each slot the map does not list is seated as the game has it: slots 0 to 23 are `Empty` with
  `Controller.None`, and slots 24 to 27 `Playing` as `Controller.Creep`; a listed slot has the controller its `Slot`
  gives (a `Controller.None` one is `Empty`). So a wait for every `Player.Users` slot counts only the slots the map
  lists for a person. A test that seats a slot itself, `sim.World.SetSlot(5, SlotState.Playing, Controller.User)`, wins
  over this. A game started with no map seats nothing.
- A removed unit's handle stays queued in `FakeWorld` until the next clock advance and is forgotten by the 0.25 s sweep
  (and development builds track ended objects weakly for leak checks), so `WeakReference` collection tests after `Remove()`
  should advance time (such as `sim.Run(1f)` or `sim.Run(5f)`) inside a non-inlined helper before triggering GC.
- To find out whether your own code still holds a unit it removed, keep a `WeakReference` to it, as the
  [leak check](#the-leak-check) does in the game, and look after a collection:

  ```csharp
  [MethodImpl(MethodImplOptions.NoInlining)] // so this method's locals are gone when it returns
  static WeakReference MakeAndRemove(Simulation sim)
  {
      var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
      var weak = new WeakReference(unit);
      unit.Remove();
      return weak;
  }

  var weak = MakeAndRemove(sim);
  sim.Run(5f);
  GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
  Assert.False(weak.IsAlive); // true: something of the map still holds it
  ```
- `sim.World.Chat(player, "-go now")` types a line as a person; it throws `ExpectationFailed` for a slot no person plays
  (not `Playing`, or not `Controller.User`), as the game sends no chat from one. Seat the slot first with `SetSlot`.
- `sim.World.StartCasting(unit, abilityId, target, x, y)` and `TakeEffect(unit, abilityId)` run a cast's events: the
  effect event has the target and place `StartCasting` was given, unless `TakeEffect` is given its own.
- With the [Areas](#areas) package in the map, an `Area` hears units enter and leave in a simulation: a unit that walks
  or is moved by code (`MoveTo`) across its edge fires `OnUnitLeft` and then `OnUnitEntered` inside the step or call; a
  unit made inside enters when time next advances; a unit that dies leaves at its death; a unit removed, hidden or
  loaded leaves at the area's own check, up to a quarter second later, as in the game. The area covers the whole 32 cells
  the game gives it. A World Editor region (`AreaShape.Region("Shop")`) is not read in a simulation: use a rect, circle or
  polygon there, or the map's own bounds.
- `Run(seconds)` plays steps of 0.02 s. The seconds are rounded to whole milliseconds and added to what the earlier calls
  asked for, and the steps played are the whole steps of that total, a half step up, so calls add up: 27 calls of
  `Run(0.25f)` play the 338 steps of one `Run(6.75f)`, and a `0.25 s` `Every` runs 27 times in both. A run of less than
  half a step plays nothing until the runs before it add up to a step. `RunUntil(check, seconds)`
  stops at the first step its check holds and gives true, or false when it never did; the time it did not play is not
  asked for. In each step Moonwell's timers
  run first, the brains' own 0.02 s step among them, so brains think as in the game; then each unit acts, in the order
  made. `sim.World.Advance` moves the fake's time without the play, so units neither walk nor fight: use `Run`.
- A simulation that a later `Simulation.Start` (or the fresh world of another case) replaced throws an
  `InvalidOperationException` from `Run`, `RunUntil`, `SetNumbers`, `OrdersOf`, `StoodOf` and `Alive`: the game's state
  is static, so only one simulation runs at a time, and the first one's calls would run on the second's game. Stop using
  the first before starting a second, and run tests that start simulations one after the other. Starting a second after
  the first is done is as before.
- `player.Select(unit)`, `AddToSelection`, `Deselect` and `ClearSelection` raise the selection reactions as the game
  does, 0.1 s later and not inside the call: a deselected for each unit the selection held, then a selected for the new
  one. A dead, hidden or Locust unit is not selected. Only the machine of `sim.World.LocalSlot` (slot 0) selects, as in
  the game's local blocks, so another player's `Select` raises nothing; `sim.World.PlayerSelects(unit.Handle, slot)`
  raises one for any player at once.
- `Alive(player)` counts the player's units alive and not removed, Moonwell's dummies left out. `OrdersOf(unit)` counts
  the orders the unit was given, repeats included, and `StoodOf(unit)` the seconds it stood at their holds. `Time` is
  the game's seconds so far.
- A unit plays by its type's numbers: on .NET those of its object data (the map's class for the type, else the standard
  object), or those `SetNumbers(typeId, new UnitNumbers { ... })` gives for units made from then on. A unit takes its
  attack range, cooldown, damage, dice and acquisition range when it is made; its life, mana, move speed, armor and
  defense type (which the damage package reads in a hit) start from them and count as they are at each step; `UnitNumbers.DefenseType` is Normal unless given. From its object data it also starts with its type's abilities at level
  1, so a Priest has Heal and 75 of its 200 mana; a hero's hero abilities wait to be learned. Numbers from `SetNumbers`
  give no abilities, and mana only by their `Mana` and `MaxMana`. A unit of a type with no numbers never moves, and its
  orders are neither counted nor held. The standard objects come from `Moonwell.Objects`, which `Moonwell.Simulation`
  brings along, so `Unit.Create(ObjectTypes.FourCC("hfoo"), ...)` has a footman's 420 life, and a unit of a class of the map
  that inherits a standard class starts with the life the class sets. An object that only the map's object files keep
  (an imported or custom unit no class declares) is not read: its unit has 0 life until `SetNumbers` gives the type
  numbers.
- From its object data a unit also has its type's kinds, so a Peasant `IsWorker` and a Barracks `IsStructure`. A unit of
  a type the simulation knows nothing of (no class, no standard object, no numbers given) throws an
  `InvalidOperationException` naming the id when `IsStructure` is read, as an answer of false would be a guess; say what
  the unit is with `sim.World.MakeKind(unit.Handle, UnitKind.Structure)` right after it is made, or declare a class for
  the type or give it numbers. Numbers
  from `SetNumbers` give none: a test gives a unit a kind with `sim.World.MakeKind(unit.Handle, UnitKind.Worker)`.
- From its object data a unit also has its type's food (`FoodUsed`, or `Food` in `SetNumbers`), and a Gold Mine its
  ability's Max Gold (`Resources`, 12500). `IsRanged` holds when the type's first attack has a weapon type other than
  Normal, so a Rifleman's instant one is ranged; a test gives it with `UnitKind.Ranged`. `IsMelee` holds when that first
  enabled attack has a Normal weapon type (a Footman), so a unit with no enabled attack is neither; `AttacksAir` and
  `AttacksGround` hold when an enabled attack's targets allow air or ground (a Gryphon Rider is air only). A test gives
  them with `UnitKind.Melee`, `UnitKind.AttacksAir` and `UnitKind.AttacksGround`. `player.Sees(unit)` is true
  unless a test hides the unit: `sim.World.Dummies.Hide(player.Handle, unit.Handle)`.
- A hero's life counts its strength as the build counts it: `Start(map)` reads the hero bonus (life a point of strength,
  mana a point of intelligence) that the map's last `moonwell build` wrote, so a hero class's constructor reads `Default.MaxLife`
  as the total there too (700 for the Mountain King). Build the map before its tests; a map never built, and `Start()`
  with no map, read the base field (100).
- Every order holds the unit 0.16 s (8 steps) before it starts, a repeat of the same order too, as the game holds a
  unit up at each order. Then a move walks straight at the move speed and ends on the point; a speed set on the way is
  the speed of the steps after it (the walk is planned again from where the unit stands). An attack on a unit chases
  to its range and swings at each cooldown, until the target is dead or gone. `smart` attacks an enemy and walks to
  anything else. An attack to a point fights the nearest enemy within acquisition range on the way, then walks on. Hold
  position never moves and swings at an enemy within range, its `CurrentOrder` reading "" as in the game. `stop` leaves
  the unit idle, patrol stands, and any other order that is no cast (`attackground`, `harvest`) ends after its hold.
- The fake knows the game's id of every order string in its ability data and of its base orders, in any case of the
  string. A name the game has no id for leaves the unit idle at once, and is neither counted nor held.
- The simulation always listens for orders, so `unit.LastOrder` (name, kind, place, target, `Previous`) is kept for every
  order the test or the map gives, whether or not the map's code reads it.
- `unit.Queue`, `QueueAt` and `QueueOn` (by string or id) work as in the game: the queued order starts at once with its
  event and the order the unit was on waits behind it. `sim.World.QueueOf(unit.Handle)` reads the waiting orders, in the
  order they come back, as `Order` objects (kind, id, name, place, target; a target's place and a no-place order's unit
  place are read at that moment, and `IsQueued` says whether more wait after it). When the play ends the unit's order (a
  walk arriving, an attack ending), the next comes back in that step as a fresh order held 8 steps, with its event. A
  queued attack on a unit drops the orders behind, a queued stop or hold ends at once, `ClearOrders(true)` empties the
  queue, `ClearOrders()` also sets the current order to 0 with no event, and an order given without queuing drops the
  queue. A waiting attack on a unit that has died or gone becomes an attack-move to its place, and other waiting orders
  on it are skipped. A unit the play doesn't play (a type with no numbers) never ends its orders, so what waits stays.
  A queued order is refused (false, nothing queued, no event) for the order id 0, on a paused or dead unit, and for a
  spell a played unit has no ability for, has on cooldown or lacks the mana for. Other refusals, a move on a building
  among them, are not modelled: set `OrderAnswer` to false.
- A spell's order casts the unit's ability whose order string it is, read from the ability's object data on .NET (a
  test can give one with `sim.World.SetAbilityOrder(abilityId, "thunderbolt")`). The cast is taken, with its order
  event, and held as any order; then it goes off: the ability's cooldown starts and its mana cost is spent, those of
  the unit's level, and the unit is left idle, as the game leaves it at a cast's end. The cooldown and cost are the
  unit's own (`LiveCooldown`, `LiveManaCost`), from the object data unless code changed them. While the cooldown runs, or
  with less mana than the cost, the order is refused as the game refuses it: false, no order event, and the unit's
  attack goes on. A spell's order of an ability the unit lacks is taken as a name the fake does not know.
- A cast goes off where the unit stands, whatever its range, at once after its hold, with no cast or backswing time; it
  fires no spell events, deals no damage and gives no buff.
- A swing is an attack of damage type normal, its damage and dice plus the green damage bonus the unit has at that
  swing (`Stat.Damage`), and the next one comes a cooldown later: the base cooldown over 1 plus the unit's attack speed
  bonus then (`Stat.AttackSpeed`), held between a fifth and five times the base. The attack range is a number of the
  unit's own that starts as its type's. An idle unit with an acquisition range and a damage attacks the nearest enemy
  within that range, never Neutral Passive or Moonwell's dummies, with no order event, not counted or held. A unit under
  a brain's full control is put on hold position at that moment instead, as in the game.
- A swing has a damage point and a missile has a flight, since 0.43.0 (seen 12-13, 3.0.1.24371). The attacked event, and
  the cooldown, come at the swing's start. The hit comes the unit type's damage point later (`Attack1AnimationDamagePoint`:
  a footman's 0.50 s, an archer's 0.72 s, a rifleman's 0.17 s), divided by 1 + the attack speed bonus as the cooldown is,
  rounded to whole steps. A melee unit's hit lands then. A ranged unit's missile leaves then (a weapon type other than
  normal or instant, at `Attack1ProjectileSpeed`, starting `ProjectileLaunchY` in front of the unit) and turns after its
  target all the way, landing when it gets there: an archer's 300 away lands 50 steps, 1.00 s, after the swing where the
  game's read 0.99 s. A way (the distance less the launch Y) of 90 or less lands with the damage point, no flight;
  a rifleman's instant weapon has none. A type with no damage point (numbers a test gives without
  `UnitNumbers.AttackDamagePoint`, which is 0) lands its hit in the swing's own step and has no flight, as every
  swing did before 0.43.0; `AttackMissileSpeed`, `AttackLaunchY` and `AttackRangeBuffer` are the other numbers, read from
  the object data on .NET. Only the first weapon is played, and the backswing is not: nothing the game showed depended
  on it (not checked in the game: a move or stop in the backswing). The rules were measured in the game on a footman,
  an archer and a rifleman: the footman's hit at 0.50 s in six swings, the archer's at 0.73, 0.99 and 1.16 s on targets 150,
  300 and 450 away, the rifleman's at 0.16 to 0.17 s from 400 to 531 away, and the gaps between swings were exactly the
  cooldowns, 1.35, 1.50 and 1.40 s. Not measured: other weapon types than normal, instant and missile, a stun while the
  missile flies, and melee reach between 300 and 500.
  - A swing that has not reached its damage point is dropped, nothing dealt, when its attacker is given any order (a
    stop, a move, an attack again), is paused, dies or is removed. The cooldown it began is given back for an order and
    a pause (the next swing begins when the unit next acts: 0.16 s after an order, a step after the unit is freed),
    which the game showed for a stop, a move, a pause and a storm bolt's stun (the stun is not simulated). A hidden
    attacker's swing lands: the game's did.
  - At the damage point the swing, or at the launch the missile, is dropped, with nothing dealt and the cooldown given back,
    when the target is dead, hidden, loaded, invulnerable, or farther than the attack range and the buffer (`AttackRangeBuffer`,
    the object data's Range Motion Buffer, 250 for a footman: its hit landed on a target put 300 away and not on one put 500
    away; not checked in the game between those, nor for ranged units except an archer's target put 900 away). The attack
    order then ends, as it does against a hidden unit, unless the target is only out of reach: the attacker chases.
  - A missile in the air is not its attacker's any more: it lands whatever the attacker is then given, a stop, a move,
    a pause, a hiding, a death or a removal. A dead attacker's arrow lands with the dead unit as the source and the
    killer; a removed attacker's lands with no source and no killer. Its target hidden, loaded or dead in the air makes it
    fly on to nothing. Its target invulnerable in the air takes it as a hit of 0 with its damage events. A missile that
    follows is the only kind played: an artillery shell (which the game sends to where the target stood) follows here too;
    not checked in the game: a target put away while the missile flies.
- A hidden unit and a unit loaded into a transport are out of the play's fights (seen 12-12): an idle one acquires
  nothing, no unit acquires it or holds position and swings at it, and an idle pair with one hidden does nothing for as
  long as it stays hidden; shown again, the two acquire each other at the next step, as any idle pair does. An attack
  order on one is taken and reads attack, the unit walks up to its attack range and the order ends there in that step,
  with no swing and no damage (the game's ended within half a second of arriving; the exact moment is not known).
  An attacker whose target is hidden or loaded in the middle of a fight makes no swing at it once in range, and its
  order ends there (seen 12-12 on attackers that had acquired the target and on ones ordered to attack it,
  where the game's ordered attacker walked up to the hidden unit's place and went on trying for seconds). A hidden unit
  that is already fighting goes on swinging at its enemy, and hurts it (seen 12-12 in four fights, the first
  hit 0.36 s to 1.02 s after the hide); a unit loaded in the middle of a fight is given the stop order and attacks no
  more (seen 12-12). A swing or arrow in the air when its target is hidden or loaded does not land (seen 12-12 and 12-13),
  and since 0.43.0 the simulation's does not either: the target keeps the hits that had landed before. A loaded unit's
  own swing is dropped by the stop order it is given. A unit let out of its transport (`sim.World.LetOut`) is
  an idle unit again, and it and its enemy acquire each other and fight on (seen 12-13: the game's zeppelin let the cargo out
  0.05 s after a target order or an `unloadall` at a point, and both acquired within 0.1 s). The simulation has no unload
  orders; the game's `IssueImmediateOrder` of `unloadall` and `unloadallinstant` left the cargo loaded (seen 12-13). Shown again,
  an attacker that walked away acquires its enemy again within its acquisition range and not beyond it (seen 12-13).
  Not checked in the game, and played as for a shown unit: hold position and the other orders against a hidden target.
  Not played as the game's: a hidden attacker's next swings come at the cooldown, where the game's came 1.5 s to 1.9 s apart
  for a footman, and it chases at its speed to any distance, where the game's followed to 800 and not to 1200; an
  ordered attacker's give-up on a hidden target (a footman's went on for 12 s, an archer's gave up after 3 s) is the
  order ending in range; an acquired archer pair did not fight in the game's run at 400 apart where the simulation's does.
- The [Damage](#damage) package runs on the simulation, as in a map that uses it: every swing and every
  `source.Damage(...)` from code goes through the before-armor stage, the armor, the after-armor stage, the lethal stage
  (`Spare` works), and landing and the burst 0 s later, with core's `OnDamaged` family as the package runs it. A miss
  takes no life, and `healer.Heal(target, amount)` runs its two stages. The armor is the game's: it cuts only damage
  type normal, so a before-armor reaction that changes `hit.Armor` or `hit.DamageKind` changes the hit. Attack types,
  defense types and weapon types are carried through the reactions and change no amount, and a hit lands at its damage
  point or when its missile arrives (since 0.43.0). A death runs `OnDeath` and `OnKill` with the attacker as the killer. A map with no
  reaction to damage plays as it did before, apart from damage from code: a hit of damage type normal now loses armor,
  where magic, the default, never did.
- Left to the game: pathing round blocked ground, trees and other units; collision and crowding (units here pass
  through each other, where in the game 300 footmen ordered at once started 0.56 s after the order on average,
  3.0.1.24371); turning, vision, buffs, and what spells do; a backswing, the second weapon's attacks, a missile that does
  not follow (an artillery shell), and a stun; what heroes' attributes add to damage, armor and attack speed; the game's own miss, crit and
  evasion; units placed in World Editor; and the Terrain, Input and Physics systems. A simulation shows how the
  map's own logic decides, not exactly how a fight goes in the game.
- A raw native (`Natives.X`) is the game's own and has no body on .NET: a call throws there, so the map's code must not
  reach one in a simulation. `Start`, `Run` and `RunUntil` throw it again as an `InvalidOperationException` naming the
  native and the reaction it failed in. Keep each raw native inside `#if MOONWELL_LUA`, which the map's build defines,
  with what the simulation should do in `#else`, best in one class of the map's:

  ```csharp
  public static class Raw // the map's raw natives
  {
      public static int CliffLevel(float x, float y)
      {
  #if MOONWELL_LUA
          return Natives.GetTerrainCliffLevel(x, y);
  #else
          return 2; // flat ground in a simulation
  #endif
      }
  }
  ```
- The game's runtime is one per process, so one simulation runs at a time: the `CollectionBehavior` line keeps xunit
  from running tests side by side.

## Interactions and finding

Add the `Moonwell.Interactions` package (the template's `.csproj` has the line, commented) for things that react to what
comes near them, gizmos, and finding. A map that does not reference it carries none of its code.

```csharp
public sealed class FireAura : Interaction<Unit, Unit> // held by a unit, pairs with units
{
    public FireAura() { Range = 300f; Tick = 0.5f; }
    public override bool Accepts(Unit other) => Holder.Owner.IsEnemy(other.Owner);
    public override void OnTick(Pair pair) { Holder.Damage(pair.Other, 10f); }
}

public sealed class FrostAura : Interaction<Unit, Unit>
{
    public FrostAura() { Range = 600f; }
    public override void OnMeet(Pair pair) { pair.Other.Apply(new Chilled(Holder.Level), Holder, heldBy: pair); } // ends when the last aura parts
}

public sealed class Chilled : Buff
{
    public Chilled(int level) { Stacking = Stacking.Strongest; Strength = 0.1f * level; } // two levels: the stronger counts
    public override void OnApply() { /* slow the unit by Strength */ }
}

unit.Interact(new FireAura(), this); // in a buff's scope: it ends with the buff, or with the unit
var well = Gizmo.Create(new Well(), x, y, this, caster.Owner); // a gizmo is a map's own object with a place
var near = Find.InRange<Unit>(x, y, 500f);                // a new list; or Find.InRange(x, y, 500f, list)
```

- `Range` is centre to centre and flat. A pair is found at the next tick after they come within range, so a 1 s tick
  may start up to 1 s late (interactions started together take turns over its steps). Only a unit in the game (alive,
  not hidden, not loaded), a visible item on the ground, a live destructable and a gizmo have a place; `OnPart` runs
  once, when a pair ends. A timer made on the pair (`pair.After`) ends when it parts, one made with plain `After`
  is the interaction's; a buff or component the reactions add is the unit's, and held by the pair (`heldBy: pair`) it
  ends when the pair parts, as `FrostAura`'s does, or with the last of several auras that give it.
- `Accepts` is asked before a meeting and again before each tick: a no parts the pair (`OnPart`), and the two meet
  again once it says yes, so `FireAura` stops burning a unit that changes sides (Charm, a new owner). Set
  `RecheckAccepts = false` in the constructor to ask only before a meeting, a call less per pair at each tick. Units
  with Locust pair like any other, so a map filters its dummies here.
- A thing moved far in one jump (a teleport, a unit unloaded or revived, an item dropped far from where it was picked
  up) is found at its new place within `CellCheck` (0.1 s). A pair whose holder and other moved together stays paired.
- From the first interaction or `Find` that asks for units, Moonwell takes in every unit in the game, and each one
  that comes in after, also those the game makes with no code of the map (trained, summoned, made by a native).
  The first ask also starts the package. The take-in runs at once, inside that call, so on a map with many units it is
  a pause at that moment; its time grows with the units and was not measured. To have it at the start instead of in
  the middle of a fight, ask once in a game component's `OnGameStart`: `Find.InRange<Unit>(0f, 0f, 0f);`.
- The first interaction or `Find` that asks for destructables takes in every destructable on the map at once: 0.3 s
  and 18 MB on a map of 18,600 (measured). Asking for items starts a look for new ground items once a second. `Actor`
  and `Widget` ask for every kind (`Find.InRange<Actor>`, `Interaction<Gizmo, Actor>`), so ask for `Unit` or a gizmo
  class when that is what is meant. The holder of an interaction is tracked on its own: a tree that holds one takes
  in no other destructable. Past 2,000 destructables taken in, the check for those a raw native removed takes turns, so
  it notices one later: up to 2.5 s on a map of 18,600, where `Remove()` is at once.
- `Find.ClosestTree(x, y, range)` gives the nearest living tree, and takes in only that one while nothing has asked
  for destructables: it asks the game for the square round the point and reads the rest through the game, so a lumber
  mill on a generated forest takes in only the trees it is given. Once something has asked for destructables
  it searches the grid as `Closest` does. Inside `Local.For` it takes nothing in and finds only the trees Moonwell knows.
- A check or `Find` reads every cell of its box, empty or not: a `Range` of 5,000 is about 6,400 cells, near 2.6 ms a
  check (estimated). Keep a range to what the interaction needs, and a search of the whole map for a rare moment.
- `Find` has `InRange`, `InRect`, `InPolygon`, `AlongLine`, `Closest` and `ClosestTree`. Each gives a new list, or
  fills a list the map keeps (which makes none; use it every tick); `Closest` gives the nearest one, or the nearest few
  into a list.
- `Interactions.CellSize` (128), `CellCheck` (0.1), `Slack` (64) and `Step` (1/32) are set in the map's constructor.
- `Find` is fine inside `Local.For`: it reads and changes nothing there, and starts nothing. A kind nothing outside has
  asked for yet is searched through the objects Moonwell holds already, slower, and what it does not hold is not
  found, with no message. Before a `Find` outside, that leaves out a unit of a standard type the game trained or
  summoned, until Moonwell meets it (in an event, or through `Unit.Of`), unless a component has `OnUnitCreated`, which
  has each unit that enters taken in. Ask once outside `Local.For` first, as above, and a `Find` inside finds them all.
- `destructable.IsTree()` is core's, so a map needs no package for it: whether the type's "Targeted As" holds tree, read
  from a table the build writes for a map that calls it or references this package. It needs `Moonwell.Objects`, whose
  standard data makes the table; the build warns if it is missing.

## Physics and missiles

Add the `Moonwell.Physics` package (the template's `.csproj` has the line, commented) for missiles, knockback, walls
and ballistics. It brings `Moonwell.Maths`, `Moonwell.Terrain` and `Moonwell.Interactions` with it. A map that does not
reference it carries none of its code.

```csharp
public sealed class Firebolt : Missile // a bolt that flies straight and burns the first enemy it meets
{
    public Firebolt()
    {
        Model = @"Abilities\Weapons\RedDragonBreath\RedDragonMissile.mdl";
        Speed = 900f;
        Radius = 24f;
        ImpactDamage = 75f;
        DamageKind = DamageKind.Fire;
    }

    public override bool CanHit(Actor other) => other is Unit unit && Source!.Owner.IsEnemy(unit.Owner);
}

caster.Fire(new Firebolt(), target, this); // in this scope; or Fire(missile, x, y, scope), Fire(missile, x, y, z, scope)

public sealed class Shell : Missile // a mortar shell that arcs to a point and blasts what is near where it lands
{
    public Shell()
    {
        Model = @"Abilities\Weapons\Mortar\MortarMissile.mdl";
        Speed = 700f;
        Arc = 0.35f;                // the game's Missile Arc: the peak is this times the distance
        UnitContact = Contact.None; // flies over units; only the ground stops it
        Components.Add(new Shadow());
    }

    public override void OnImpact(Impact impact)
    {
        foreach (var unit in Find.InRange<Unit>(impact.X, impact.Y, 200f, u => Source!.Owner.IsEnemy(u.Owner)))
        {
            Source!.Damage(unit, 60f, tag: this);
        }
    }
}

target.Knockback(caster.AngleToPoint(target), 300f, 0.5f); // 300 away over half a second, slowing to a stop
```

- Every missile moves the same way: `Acceleration` (up to `MaxSpeed`), `Gravity` (`Physics.Gravity` is 800), then the
  move. Set `Speed` or `Velocity`, and `Radius` (16), `Mass`, `Bounciness`, `Friction`, `Duration` or `MaxDistance`, in
  the constructor.
- `Fire` starts it `LaunchHeight` (60) above the unit, with the unit as `Source`. With `Arc` it sets its own `Gravity`
  and lands on the mark: the peak is above the line from launch to mark, an arc at a point lands with its bottom on the
  ground there, and an arc at a unit lands on its middle.
  `Missile.Create(missile, x, y, z, scope, owner)` places one at rest; one made touching the ground with
  `GroundContact = Stop` ends at once.
- `ImpactDamage` and the rest go through `source.Damage` with the missile as `Tag`. A missile with damage and no
  `Source` deals none. `Homing { TurnRate }` is given its target by `Fire(missile, unit)`.
- **Contacts**: `UnitContact` and `GroundContact` are `Stop`; `DestructableContact`, `ItemContact`, `MissileContact`
  and `WallContact` are `None` (not checked). The others are `Bounce`, `Pass` and, for ground and walls, `Slide`.
- A unit is met as an upright cylinder its collision size around and 3 times that tall (a footman 93, a tauren 144),
  from the ground plus its fly height; a `Body` on the unit sets its own `Height`.
- **At a contact**: the missile's `OnImpact` and its components'; then `OnStruck` of `IMissileTarget` on a unit, so the
  defender has the last word (a shield sets `impact.Contact` to `Bounce`); then the damage; then the outcome.
- A `Bounce` or `Slide` that something keeps pulling onto the ground or into a wall, such as a slope's gravity, goes on
  along it for the rest of its step with no impact, as the loop in Maths does after a hit; it does not stand still.
  Going along the ground, both lose their `Friction` (200) a second, and rest (`OnRest`) where a slope's pull, by
  `Physics.Gravity` whatever their own `Gravity`, cannot move them against it, or where walls take that pull (a corner
  on a hill: one resting against a wall wakes when the wall ends or moves away from it); with `Friction = 0` they never
  slow.
- **Scope**: a missile is in the scope `Fire` or `Create` names. A `Stop` ends it right after `OnImpact`, so what should
  outlast it is made on another scope, such as the ability's or `Game.Instance`.
- **Knockback** keeps the unit's order. It stops at trees, buildings, cliffs, walls (`Wall.Create`) and a bridge's
  rail, which keeps its body on the deck (a unit wider than the deck rides with it over both sides). A stopped push
  stops short of the edge, by up to a step's move and the unit's collision size (about 37 and its collision size at
  1,200 a second). `IPushTarget` has `OnPushed`, `OnSlammed` and `OnGrounded`; an `OnPushed` that pushes its own unit
  calls itself again, without end.
- **Bridges**: placed bridges are ground, for missiles landing (from above: one below a deck flies under it) and units
  standing, until the bridge dies; missiles do not meet it as a destructable. Brought back with `Restore()` it is ground
  again at once. With its birth animation the game's own deck comes back lower and rises to its old height within 7
  seconds (26 below at first on a Long Stone Bridge). Brought back by the native, it stays no ground. A deck stands on the ground beneath any water at its bridge's place, as in the game; the build writes
  that ground, which `Terrain.Height` does not read (it reads the water's surface). A bridge made by code is not
  ground, nor a type with no deck Moonwell knows (an ice floe, or the map's own type with its model changed): the build
  warns of it. A pushed unit uses the deck, whatever the pathing under it; the game's own pathing (move orders) walks a
  deck only where the map's pathing file says so, which World Editor writes for a placed bridge, but not for a bridge
  made at runtime or in a map whose pathing file a tool wrote. The decks are Reforged's unless the map is classic only: in
  classic graphics most decks differ a little (165 of 184 blocks; a Long Stone Bridge's middle is 274.6 against 286.5, seen
  12-11), and a map that sets `SupportedGraphics = GraphicsModes.Classic` alone takes every block from `Data/DecksClassic.txt`,
  measured in classic graphics as Reforged's were. A map that supports Reforged too has Reforged's for every machine, as
  players in one game can run different modes and every machine needs the same ground.
- Everything runs on every machine. Reads are safe in `Local.For`; firing, pushing and every set are not.
- In the debug mode, a selected missile's panel shows its speed, velocity and radius, and a pushed unit's its push;
  `-stats` counts the missiles (and how many rest) and the pushed units.
- **Known limits**:
  - A ball rolling along a wall into a square or sharper corner on a hill comes to rest the moment it meets the second
    wall, without bouncing back.
  - A `Bounce` with low `Friction` (about 20) in a very shallow corner (about 160 degrees) on a steep hill (1 in 1) can
    bounce between the walls for more than 16 seconds before it rests.
  - Walls do not push missiles: a wall moved into a resting missile goes into it, and lowering a wall's `Height` does
    not wake what rests against it or on its top.
  - A wall moved slowly away from a ball resting against it on a hill (under about 0.2 a step) wakes it each time it
    rests again, so `OnRest` runs once for every short roll after the wall.
  - On a bridge turned off the axes, a unit standing with its body slightly over the side (a footman, about 1 or 2.5
    over) may be stopped when pushed along the deck.
  - A unit as wide as a bridge's deck crosses it only when pushed straight along it; pushed slightly sideways, it stops
    where the rail begins.
  - A unit pushed on a bridge's deck costs about half again as much a step as one pushed on the ground.

## Spell templates

Add the `Moonwell.Spells` package (the template's `.csproj` has the line, commented) for ready spells: each is an
ability class to inherit and set numbers on, on a Channel ability whose targeting the template sets. It brings
`Moonwell.Objects` and `Moonwell.Physics`.

```csharp
using Moonwell.Spells;

[ObjectId("A0F1")]
public sealed class Firebolt : Bolt
{
    public Firebolt()
    {
        Default.Name = "Firebolt";
        Model = @"Abilities\Weapons\RedDragonBreath\RedDragonMissile.mdl";   // the template's own numbers are members
        Damage = new PerLevel(75f, 150f, 225f); // or Damage = 75f at every level
    }

    public override void OnHit(Cast cast, Unit target) => target.Apply(new Burn(), cast.Caster);
}
```

| Template | What it does | Its numbers |
|---|---|---|
| `Bolt` | a missile at a unit, which it follows, or at a place; hits the first unit | `Model`, `Speed`, `Arc`, `TurnRate` |
| `Wave` | goes out along the ground and hits each unit it passes once | `Model`, `Speed`, `Distance`, `Radius` |
| `Dash` | the caster rushes towards the place, hitting each unit it passes once | `Distance`, `Seconds`, `Radius` |
| `Leap` | the caster jumps in an arc and slams where it lands | `Speed`, `Radius`, `Model` |
| `Blast` | hits everything near the place once; `AroundCaster` for no target | `Radius`, `Model`, `AroundCaster` |
| `PulseChannel` | hits near the place at once and every `Interval` while it channels (5 s) | `Interval`, `Radius`, `Model`, `AroundCaster` |
| `Chain` | hits the target, then jumps to the nearest unit not hit yet | `Jumps`, `JumpRange`, `Falloff`, `Delay`, `Look` |
| `Summon<T>` | summons units of class `T` in front of the caster ([Summons](#summons)) | `Count`, `Lifetime`, `Limit`, `DiesWithSummoner` |

- Every template but `Summon<T>` deals `Damage` (by the cast's level, magic unless `DamageKind` says otherwise) to
  each unit it hits, from the caster, with the ability as the hit's tag, then runs `OnHit`. `CanHit(cast, target)`
  chooses whom it hits: living enemies of the caster's player unless overridden.
- The map's class adds what the game needs, as fields on `Default` (`Default.Name`): its name, icon, hotkey and levels, an Area of Effect for the targeting
  circle, and a Base Order ID of its own when one unit has two Channel abilities. A channel's length is its Follow
  Through Time: 0 for every template but `PulseChannel`, so the cast ends at once. Each template's button sits at
  (0, 2), the bottom row's left: two on one unit need a Button Position of their own.
- What a template sends out (a missile, a jump, the next link of a chain) belongs to the ability, so it goes on after
  an instant cast has ended; `PulseChannel`'s pulses belong to the cast, and stop with the channel.
- `Dash` and `Leap` move the caster as a knockback does, so trees, buildings, cliffs and walls stop them short, and
  they land where Physics leaves the caster, with no search for a free spot.
- A template's numbers are read inside `Local.For` (`Speed`, `Damage.At(level)`); setting one changes every cast after,
  and `OnCast`, `CanHit` and `OnHit` are not for `Local.For` (MW0001).

## Areas

Add the `Moonwell.Areas` package (the template's `.csproj` has the line, commented) for parts of the map that units enter,
stay in and leave. A map that does not reference it carries none of its code.

```csharp
public sealed class ShopFloor : Area // a game component: Components.Add(new ShopFloor()) in the map, or Game.Instance.Add
{
    public ShopFloor() { Shape = AreaShape.Region("Shop"); Tick = 1f; } // the region's name in World Editor
    public override bool Accepts(Unit unit) => unit is Hero;
    public override void OnUnitEntered(Unit enteringUnit)
    {
        enteringUnit.Owner.Print("Welcome.");
        enteringUnit.Apply(new Rested(), heldBy: Stay(enteringUnit)); // a buff of the map's: it ends when the unit leaves
    }
    public override void OnUnitStays(Unit stayingUnit) { stayingUnit.Life += 20f; }
    public override void OnUnitLeft(Unit leavingUnit) { leavingUnit.Owner.Print("Come again."); }
}
```

- A shape is a World Editor region by name, a rect, a polygon, a circle, `AreaShape.Cells(points)` (since 0.36.0) for a set of whole 32 cells, or `AreaShape.Of(a, b)` for several. The build
  fails at the line of an `AreaShape.Region("Shop")` whose name the map does not have; a name it cannot read there (a
  variable, `using static`, an alias) throws when the area is added. `OnUnitStays` runs every `Tick` seconds; 0 never
  runs it.
- Only units count, alive and with a place: a dead, hidden or loaded unit leaves, and one hidden at the start enters
  once shown (the game sends no event for hiding, so that is up to 0.25 s late). `End()` lets every unit inside leave.
  Units with Locust count like any other, so a map filters its dummies in `Accepts`.
- `Accepts` is asked as a unit comes inside, and again every 0.25 s for each unit inside and each one in the area it
  refused: a no makes a unit leave (`OnUnitLeft`), a later yes lets it enter. An area whose answer for a unit never
  changes sets `RecheckAccepts = false;` in its constructor to save the calls; a refused unit is then asked again only
  when it next comes inside.
- `AreaShape.Cells(points)` takes the 32 by 32 cells that hold the points (a flood fill's cells, a map's buildable ground)
  and gives the game exactly those cells, as one region of rects: a run of cells in a row is one rect, and the same run on the
  next row joins it. `Contains` is whole cells (a cell holds its lower left edge up to, not including, its upper right), and no
  cell of its own centre is added, as a polygon's is. A set past 4,096 cells either side of 0, or with no point, throws
  `ArgumentException`. Whether a region of many rects slows the game's enter and leave events has not been checked in the game.
- The game sees an area in whole 32 cells: a rect or World Editor region is rounded out to the cells it touches (an
  edge on the 32 grid ends its cells, so two that share an edge do not overlap), a polygon or circle is the cells whose
  centre is inside, and always the cell its own centre is in (a polygon's centroid). So a small circle (a landmine) or a
  band thinner than a cell is never left without cells, but it may be only that one. `Contains` is the true shape, so
  the two can disagree within a cell of an edge.
- `Stay(unit)` is the scope of one unit's stay, from its `OnUnitEntered` until it leaves or the area ends, so what an
  area gives needs no taking back: a buff, component or stat modifier held by it (`heldBy: Stay(enteringUnit)`) ends
  when the unit leaves, right after `OnUnitLeft`, and a timer made on it (`Stay(unit).Every(1f, Pulse)`) ends then
  too. A buff two areas give this way stays until the unit has left both, where `Remove<T>()` in `OnUnitLeft` takes it
  at the first. For a unit that is not inside, as in `Accepts` and `OnUnitLeft`, the stay has ended and holds nothing,
  which a development build reports.
- A timer an area's reaction makes with plain `After` is the area's and ends with it, so one made in `OnUnitLeft` while
  the area ends is ended at once; make it on `Game.Instance` to outlive the area. A buff or component added with no
  `heldBy` is the unit's.
- Costs: a unit inside, hidden, dead or refused keeps a check running every 0.25 s; the 1/32 s step for `OnUnitStays`
  runs only while an area with a `Tick` has a unit inside. Adding an area lists every unit of every player once to find
  those already inside, so on a map of thousands of units an area made at each cast pays that at each cast.

## Mouse, keyboard and camera

Add the `Moonwell.Input` package (the template's `.csproj` has the line, commented) for each player's mouse, keyboard and
camera.
A map that never names `Mouse` or `IMouseWatch` listens to no mouse event. One that never reads a mouse's `X`, `Y`,
`Position` or `HasPosition` and writes no `OnMouseMoved` listens to presses and releases only, not to the moves, which
are synced events, 120 to 240 a second for each player moving the mouse.

```csharp
public sealed class Aim : PlayerComponent, IMouseWatch // write only the reactions needed
{
    public void OnMousePressed(Mouse mouse, MouseButton button) { /* the press is synced: safe to change the game */ }
}
player.Camera().Apply(CameraSetup.Named("Intro"), 2f); // World Editor's camera, checked by the build
```

- The mouse's `Position`, `X`, `Y`, `HasPosition` and `IsDown` are the same on every machine and read anywhere;
  `ScreenX`, `ScreenY`, `FocusUnit` and `IsHeldNow` are this machine's own, whichever player's mouse they are read from:
  inside `Local.For`. `IsDown` is for holds: a press and its release can arrive in one instant, so a click is heard by
  `OnMousePressed`, not by checking `IsDown` on a timer.
- Online the events arrive after the network delay. A press over the command card, minimap or portrait arrives with the
  ground under it. The position does not follow a camera move, and (0, 0) and the world's top-right corner less 32 are
  not places: the mouse keeps its last position on them.
- A camera is read inside `Local.For`, and a read is this machine's camera whichever player's it is read from; changing
  it (`PanTo`, `SetDistance`, `Follow`, `Apply`, `Reset`) is safe anywhere and moves only that player's camera.
  `CameraSetup.Named` may sit in a field: named before the package starts, it is looked up when applied.

A map whose code names `Keyboard` or `IKeyWatch` hears every key of each person playing, with any modifiers, as synced
events; the registrations (about 6,000 for each person) are made only for such a map, while it loads.

```csharp
public sealed class Dash : PlayerComponent, IKeyWatch // write only the reactions needed
{
    public void OnKeyPressed(Keyboard keyboard, Key key)
    {
        if (key == Key.Q && keyboard.Shift) { /* the press is synced: safe to change the game */ }
    }
}
```

- `OnKeyPressed` runs once per press: a held key's repeats run nothing, and `keyboard.IsDown(Key.W)` stays true until
  its release, which is what movement reads. `Shift`, `Control` and `Alt` are what the player's last key event held, the
  same on every machine, so a mouse reaction reads them too (`mouse.Player.Keyboard().Shift`). `IsHeldNow` is this
  machine's own, inside `Local.For`.
- The game sends no release for a key held when it loses the keyboard (Alt+Tab, a click outside its window, the Start
  menu): each machine checks its own keyboard every quarter second and sends one after two checks in a row find the key
  let go, so that `OnKeyReleased` comes up to half a second and the network delay late. Windows' switch of keyboard
  language (Alt+Shift) makes the game forget the keys held, so they come up then too, though still held. A player who
  leaves holds no keys from then on, and no reaction runs for them.
- The game still does what it does with a key (a hotkey, the arrows moving the camera), and keys typed in the chat box
  fire nothing. `Key` has .NET's names (`Key.Enter`, `Key.D0` for the 0 above the letters, `Key.LeftShift`); the
  punctuation keys are numbered (`Key.Oem1`), as each keyboard layout puts other characters there.

## Frames

Add the `Moonwell.Frames` package (the template's `.csproj` has the line, commented) for the map's own UI: panels, labels,
images, buttons and the other controls on each player's screen. A frame is made with `new`, set, and added: to the screen in a scope, which ends it
when it ends, or to another frame, which ends it with itself. It is added once: adding it again, to the screen or to a
frame, is refused and reported.

```csharp
public sealed class Hud : GameComponent
{
    public override void OnGameStart()
    {
        var quest = Screen.Add(new Panel { Width = 0.24f, Height = 0.1f, Anchor = FramePoint.TopRight, Offset = new Vector2(-0.01f, -0.05f) }, this);
        quest.Add(new Label { Text = "Find the sword", Anchor = FramePoint.Top, Offset = new Vector2(0f, -0.015f), Alignment = FramePoint.Top });
        quest.Add(new Image { Texture = @"ReplaceableTextures\CommandButtons\BTNFootman.blp", Width = 0.03f, Height = 0.03f, Anchor = FramePoint.Left, Offset = new Vector2(0.015f, 0f) });
        Screen.Add(new Label { Text = "Only you see this" }, this, shownTo: Player.One);
    }
}

public sealed class Shop : Panel // a window of the map's own, made for one buyer: Screen.Add(new Shop(), this, shownTo: buyer)
{
    public Shop()
    {
        Width = 0.3f;
        Height = 0.16f;
        var row = Add(new Row { Width = 0.26f, Height = 0.04f, Gap = 0.01f, Anchor = FramePoint.Top, Offset = new Vector2(0f, -0.03f) });
        var buy = row.Add(new Button { Text = "Buy", Width = 0.12f, Height = 0.035f });
        buy.Clicked += who => who.Gold -= 100; // synced: safe to change the game
        var amount = Add(new Slider { Max = 10f, Anchor = FramePoint.Bottom, Offset = new Vector2(0f, 0.03f) });
        amount.ValueChanged += (who, value) => buy.Text = "Buy " + value;
    }
}
```

- Two layers: `Screen.Add` puts a frame on the whole width of each player's window, beneath the game's HUD, whose art
  draws over it; `Screen.AddOver` puts one over the HUD, within the screen's 4:3 middle, for what must cover it. No frame
  a map makes can do both (seen). Beneath the HUD, the top bar covers the top 0.022 of the whole width, a hero's
  button the window's left edge below it (0.04 wide, down to 0.075), and the console the bottom of the 4:3 middle, up
  to 0.16 (seen, Classic graphics); the screen's sides and the wide-screen margins are clear. Places and sizes are in
  the game's units: the 4:3 middle is 0.8 wide and 0.6 high from its bottom left, and the whole width runs from 0.4 -
  0.3 * the window's width / height to 0.4 + 0.3 * it. Frames placed by the screen's edges follow the window when it is
  resized, within half a second.
- A frame sits by its `Anchor` on the same point of its parent, the screen or the frame it was added to, moved by
  `Offset`; `Center` unless set. `Attach(point, other, otherPoint, x, y)` ties one of its points to another frame's in
  place of the anchor, and a second `Attach` stretches it between the two; `Fill(other)` covers another frame. A frame
  tied to one not added yet is placed when that one is added. `Attach` or `Fill` to a frame that has ended is refused
  and reported, as its game frame may go to the next frame of its kind, and so is a `Fill` of the frame itself or of
  one that covers it. `Width`, `Height`, `Scale`, `Visible`, `Alpha` (0 to 255) and `Level` (drawn above siblings of a
  lower one) do as named. `Visible` set inside `Local.For` shows or hides the frame on that player's machine only,
  and reads the value every machine shares still; set outside, it is every player's again (below). A side left at 0 keeps the size the frame's template gives, read once, when the frame is made
  (a template's size reads at once, seen), so a button given only a `Width` keeps its height; one made by its type, as
  a label is, has 0 there, and a label given only a `Width` is as tall as its lines.
- `panel.Add(child, x, y, width, height)` places a child from the panel's top left, y down, with its size, so a layout
  copied from pixels is written as it is. The numbers are in the units `Screen.DesignHeight` sets, the screen's height:
  0.6, the game's, unless set. Set it once, before adding (`Screen.DesignHeight = 768` for a layout made for a screen
  768 high); a frame added already keeps its place. `Offset`, `Width` and `Height` still read the game's units. Given a
  frame already added to the panel, it places it again, as a kit part's pieces are moved.
- Tweens move a value over time: `MoveTo(offset, seconds)`, `SizeTo(width, height, seconds)`, `ScaleTo`, `FadeTo` (an
  alpha) and a label's `ColorTo`, each with an ease from `Ease` (linear unless given), and `Tween(seconds, ease, t =>
  ...)` for anything else, given how far along it is, eased, ending with 1. A tween steps 32 times a second on every
  machine, as a timer in the frame's scope, so it ends with the frame and goes on after a load; a new tween of a kind
  stops the frame's last one of that kind, from where it had got to. Each gives a `Tween` with `Stop()`, `IsRunning` and
  `Finished`, which runs once the end is reached, not when stopped. `SizeTo` grows from the size the map set, so give the
  frame one first. Not inside `Local.For`.

  ```csharp
  toast.FadeTo(255, 0.3f).Finished += () => toast.After(2f, () => toast.FadeTo(0, 0.5f, Ease.InQuad));
  panel.MoveTo(new Vector2(0f, -0.05f), 0.4f, Ease.OutBack);
  icon.Tween(1f, Ease.InOutSine, t => icon.Scale = 1f + 0.2f * t);
  ```
- `Panel` holds others and has the game's window look (`EscMenuBackdrop`) unless its `Template` says otherwise;
  `Template = ""` makes an empty one that draws nothing.
  The window's border is thick, 0.024 on each side, so a compact panel looks big and a child placed 0.008 from the
  edge lies on it. `Inset` (since 0.38.0) is the border's width for the panel's `Template`: 0.024 for the window,
  0 for an empty template, 0.01 for the slim look; a map's own template reads 0.024 unless it sets `Inset`. Place
  children from it: `Offset = new Vector2(panel.Inset, -panel.Inset)` from the top left. `Slim = true` (since 0.38.0,
  or `Template = Panel.SlimTemplate`) gives a thin border from the same art as the window, made smaller. The game makes a
  frame from its template (seen 12-11); how it looks and whether 0.01 clears it are not checked in the game. `Label` shows `Text` in the game's font, set where its
  `Alignment` says (a `FramePoint`: `Left` for the middle of the left edge; `TopLeft` unless set). `Size` sets the
  text's height in the units `Screen.DesignHeight` sets (12 is the game's own at 768), `Font` a `.ttf` in the map's
  assets by its path in the map (`"war3mapImported\\Fonts\\Title.ttf"`), and `Shadow` a black shadow and `Outline` a colour
  round the text. They are read when the label is made, so set them before adding it: the game takes a label's font and height only from a template, and
  changing them later does nothing (seen). The build writes a template for each height from 0.005 to 0.04 of the
  game's units, in steps of 0.0005, for the game's font and each `.ttf` in the assets, and a label takes the nearest.
  `Scale` sizes the text too, and leaves the label's place and box alone: the game scales a label's offset and box with
  it (seen), so Moonwell gives them divided by it. That is so since 0.17.0, where a scaled label used to move: a map
  that divides a label's place or box by its `Scale` itself should stop, or the label is off by the scale twice.
  The game has no outline for text, so `Outline` draws what a map draws by hand: eight copies of the text in the outline's
  colour, each moved 0.001 of the game's units to one side, under the text itself. The copies are children of the label,
  so they follow its text, `Alignment`, place, `Scale`, `Visible` and `Alpha`, and colour codes in the text stay out of
  them. A label with an `Outline` is nine texts and its own frame draws none, so use it for a few labels, such as an
  icon's count, not for a whole list.
  `label.Measure(text)` (since 0.35.0) adds up a width for each letter of the label's font at its text height, alike on every machine (a
  table of the widths the game draws its own font at is built in; `TextMetrics.Register(font, letters, widths)` gives a font of the
  map's own its widths) and returns the text's width and height as a `Vector2`: the widest line, and a line's height
  (`TextMetrics.LineSpacing`, 1, times the text's height) for each line. A newline or `|n` ends a line, colour codes take no
  room, and `Measure(text, maxWidth)` wraps as the game does (since 0.42.0, seen 12-12): letters and spaces are laid on a
  line, and when one passes `maxWidth` the line breaks at the last space on it, so a word only fits with the space after
  it, and the spaces after that break are left off the next line (no new line when nothing is left). A line with no space
  to break at breaks before the letter that passes the width, a space too: `"aaaaa "` in the width of `"aaaaa"` is two
  lines, the second a space; a line that starts with spaces breaks at them, so `" aaaaa"` too narrow for the word is the
  space and then the word (since 0.43.0, seen 12-13). The game's font's widths were measured in the game (12-13, Warcraft III
  3.0.1.24371): all 95 printable ASCII letters alone, between spaces and in runs, every ordered pair of them, a label of the
  game's font at 71 text sizes (0.005 to 0.04) with the letters at 36 of them and the pairs at five.
  The game draws a text at a whole number of the player's own screen pixels, a pixel being 0.6 of the game's height over the
  height of the player's window (seen: the window measured, of a hidden game, was 1013 pixels high and drew 16 pixels for the text height 0.0095 and the
  default, 24 for 0.014, 32 for 0.019, 40 for 0.0235, 51 for 0.03; other window heights are the rule's prediction, not seen). Each letter advances by
  its thousandths of the em (the font's own widths, a table of 95 whole numbers) times that size, rounded up to a whole pixel,
  and the last letter of a text takes its unrounded size; a kerned pair (227 of the 9,025, AV, To, `r.`, the digits 1 and 7 beside others
  among them; 225 of them fit one value of thousandths) adds its thousandths to the first letter's before it rounds. For that window `Measure` does all of it: of 3,325 advances measured
  (95 letters at 35 sizes) it gives every one, the widths alone to 0.009 of a pixel, and the 225 kerned pairs that fit one value at the five
  sizes. Sizes above 64 pixels are drawn from the 64-pixel size and scaled up, as seen at 0.04
  (68 pixels, 95 letters).
  So no one width is every player's. `TextMetrics.ScreenHeight` (since 0.43.0; 1080 unless a map sets it, once, at its start, the same on every
  machine; never the local window's height, which differs per player) is the window height `Measure` works for, and
  `label.MeasureWidest(text, maxWidth)` (since 0.43.0) is the size on any window of the common heights 720, 768, 900, 1080, 1200, 1440 and 2160 and
  `ScreenHeight`: the widest line over them and the lines of the layout that fits the width on all of them. What `Label` itself cuts and
  fits, the same on every machine, uses it: `Overflow` Clip and Scroll, `LineCount`, `VisibleLines` and a tooltip's and a rich
  tooltip's `FitText`. How far a text measured for 1080 is off on another window, by the model (the long mixed text of the
  tests and five like it; `+` is wider than on 1080; only 1013 is measured, the rest is the rule's prediction):

  | Window height | 720 | 768 | 900 | 1013 (the window measured) | 1080 | 1200 | 1440 | 2160 |
  |---|---|---|---|---|---|---|---|---|
  | long text at 0.0095, against 1080 | -1.9% | +3.8% | -1.3% | +2.3% | 0 | -1.4% | -1.4% | -3.5% |
  | worst of six texts at 0.0095 | 5.7% | 4.7% | 2.5% | 3.5% | 0 | 2.9% | 1.4% | 3.5% |
  | typical of six texts at 0.0095 | 1.8% | 3.3% | 1.3% | 2.3% | 0 | 1.0% | 0.7% | 2.6% |
  | long text at 0.014, against 1080 | +4.3% | +2.6% | +2.4% | +4.1% | 0 | +1.2% | +0.7% | -1.4% |
  | worst of six texts at 0.014 | 4.5% | 5.6% | 3.5% | 5.8% | 0 | 1.7% | 2.5% | 1.6% |
  | typical of six texts at 0.014 | 4.0% | 3.4% | 2.7% | 4.4% | 0 | 1.3% | 1.3% | 0.9% |

  Not measured: sizes of 65 to 67 pixels and the sizes between the ones measured for the
  letters (the rule fits the 35 measured, so they are a prediction), a kerning to the thousandth (the pairs'
  values are the middle of the range that fits the five sizes, up to 19 thousandths wide, so a pair can be a pixel off at a size not
  measured), `1l` and `l1` (a pixel wider at every size: the only two pairs that no thousandths explain), a window other than 1013 pixels high
  (the pixel is the window's own at 1013, the sizes at the boundary of two pixel sizes may round the other way on another),
  other fonts (give a font of the map's own its widths with `TextMetrics.Register`, which has no kerning, no rounding and one
  reading for every window), characters outside ASCII 32 to 126, a kerning across a colour code, and `Scale` other than 1. The wrap
  holds a line that is drawn up to 0.05 of an em wider than the width (the game fitted a line 0.025 wider and broke one 0.081
  wider, so where the limit lies between is not seen): a width chosen at exactly a wrapped text's width is within that slack
  of the game's break, so leave room of a tenth of a letter where a wrap decides.
  `Overflow` (since 0.35.0, with `ScrollLine`, `LineCount` and `VisibleLines`) says what a label does with text that does not fit its `Width` and `Height`: `TextOverflow.Show` (unless set)
  draws it all as the game does, `Clip` wraps it at `Width` and draws the lines that fit `Height`, and `Scroll` does the same
  from `ScrollLine`, which the mouse wheel over the label moves on every machine. `LineCount` and `VisibleLines` are the
  lines the text has and the box holds, for a scroll bar the map draws. The game cannot clip a text, so Moonwell cuts
  the lines by `MeasureWidest`, so that every line fits on a window of any common height: the cut can differ from the game's wrapping by a word where the two disagree. A label
  with no `Width` shows it all, one with no `Height` is wrapped and not cut.
  `Image` shows a `Texture`; a piece, a colour or a round cut of one is a copy the build makes ([Assets](#assets)). A
  map's own panel inherits `Panel` and keeps its frames in fields.
  `AnimatedImage` (since 0.35.0) is an `Image` that plays frames: `new AnimatedImage { Frames = Looks.Logo.Run, Interval = 0.1f }`,
  then `Play()`, swaps its `Texture` for the next every `Interval` seconds on every machine, as a timer in its scope,
  so it stops with it. `Loop` (true unless set) starts again after the last frame, `Index` reads or shows a frame,
  `Stop()` stops on the one shown, and `IsPlaying` says whether it plays. The game's image has no cut of a texture, so
  each frame is a texture of its own: a sprite sheet is cut into them by the build with a `Frames` column in a
  `.looks.csv` ([Assets](#assets)), which names them. With `Preload` (true unless set) the image draws each texture once
  at alpha 1 for 0.25 s when it is made, and the swaps wait for it, as a map did by hand to have its textures ready.
  What an `AnimatedImage` plays, and when its timer starts, ends and ticks, is the same on every machine, so `Frames`,
  `Index`, `Loop`, `Interval`, `Preload`, `Play()` and `Stop()` are not for `Local.For` (MW0001); reading them is. To show
  an animation to one player, make it on every machine and show it to that player with `Visible`, which is local inside
  `Local.For`: `animation.Play();` outside it, then `Local.For(player, () => animation.Visible = true);`, with
  `animation.Visible = false;` set before for everyone else.
  **Not checked in the game:** whether a texture set at once shows late or blank the first time, so the preload is the
  safe choice and not a measured one (the map that did it by hand drew them, seen); `scratch\gate\p35-image-preload` is
  the probe, to read by eye.
- A panel with a look catches the clicks on it, so they do not reach the units under it, unless `Enabled` is false.
  Labels, images and empty panels let clicks through, until they are listened to for the mouse. `CatchesClicks = true`
  on an empty panel or an image catches them, by an empty text over it as a panel's look has, so a click on a panel of
  the map's own art does not order the hero to walk there; the frames on the panel still take their own clicks.
  `Panel` has `Clicked` too, with the player, for a whole card that takes a click, with no icon button over it:
  a click on a frame on the panel goes to that frame and does not reach the panel.
- A frame's events are C# events, run with the player, and a value where there is one, as synced events: so a handler
  may change the game. Every frame has `Wheel` (notches, up positive); `Button` has
  `Clicked` and `DoubleClicked` (two clicks by one player within 0.3 s), `IconButton` and `Panel` `Clicked`, `CheckBox` `Toggled`,
  `Slider` `ValueChanged`, and `TextBox` `TextChanged` and `Submitted` (Enter). A frame listened to for the mouse takes
  it, so a click there stops there. There are no events for the mouse coming onto a frame or going off it: listening for
  them makes the cursor flicker over the frame (seen), and a tooltip shows what hovering is for. A handler that throws is reported, and the frame's other handlers still run. A frame for one
  player hears only that player, and subscribing inside `Local.For` is refused (MW0048).
- `Enabled = false` turns a frame off for everyone. To turn a shared frame off for one player, call
  `SetEnabledFor(player, false)` (and `true` to turn it on again): it is synced, so every machine keeps who the frame
  is off for, and on that player's machine the frame stops taking the mouse (an icon button draws its grey look). It is
  how a screen that every player sees disables a player's choices once they pick, with no copy of each button per seat.
  `Enabled` set inside `Local.For` is refused (MW0001), as the other machines would still take the frame for on, and so
  is `SetEnabledFor`; `IsEnabledFor(player)` reads the same on every machine (`Enabled`, and not turned off for that
  player), and may be read inside `Local.For`. The two are independent: `Enabled = true` does not turn on a frame
  turned off for a player, and `Enabled = false` turns it off for all. Only the frame itself is turned off, not the
  frames in it. A click, wheel turn or edit a player sent before the turn-off reached every machine still arrives; it is
  dropped on every machine, so it does not run the choice. In a simulation, `Click(frame, player)` throws for a frame
  turned off for that player.

  ```csharp
  choice.Clicked += who =>
  {
      foreach (var c in choices) c.SetEnabledFor(who, false); // synced: the others' buttons stay on
      Pick(who, choice);
  };
  ```
- After a click on a button, an icon button or a check box, Moonwell gives the keyboard back to the game on that
  player's machine, so the hotkeys go on (a clicked button keeps it otherwise, seen); a text box keeps it while typed in.
  Giving it back blinks the clicked frame's tooltip and the cursor once (seen). `KeepsKeyboard = true` leaves the
  keyboard with the frame instead: no blink, but the game's hotkeys stop until the player clicks the world.
- Drag and drop is two clicks, as a frame gives no mouse down or up (seen): a click picks up a frame with `Draggable =
  true`, and a click on a frame listened to for `Dropped` drops it there, running `Dropped` with the player and the
  frame dropped, synced. Right-click, Esc, a click on the frame held, or a left click on anything else puts it back; a
  click on another draggable frame picks that one up instead. A click that picks up or drops runs nothing else. While a
  frame is held, its `DragIcon` (unless set, an icon button's `Icon` or an image's `Texture`), the frame's size or
  0.04 square, follows that player's cursor on their screen alone; a frame with none to draw, as an empty slot, is not
  picked up, and its click is a click. While all of it is in the 4:3 middle, the icon draws over the HUD and the frames
  added with `AddOver`. While any of it is past either edge, it draws whole on the whole width's layer (seen in
  Classic graphics). There it goes beneath the HUD, the frames added with `AddOver` and a moved minimap, and above the
  frames of that layer whose `Level` is not set (seen with a still icon only). A load puts every drag back.

  ```csharp
  var sword = bag.Add(new IconButton { Icon = item.Icon, Draggable = true });
  var hand = gear.Add(new IconButton());
  hand.Dropped += (who, dragged) => hand.Icon = ((IconButton)dragged).Icon; // synced: safe to move the item
  ```
- `CheckBox` (`Checked`), `Slider` (`Min`, `Max`, `Step`, `Value`) and `TextBox` (`Text`, `MaxLength`) are one player's
  only: add them to a frame made for that player, as the shop above; a development build reports one that is not, so
  the screens never disagree. They read what their last event brought or what the map last set, the same on every
  machine, and an event that brings the value they already read runs nothing, so a value the map sets never runs its
  own handler. Once a text box has a `MaxLength` of the map's, setting 0 is refused and reported, as the game's own
  limit cannot be given back. Moonwell draws the check box from the game's textures, as the game's own cannot be set
  from code (seen).
  A slider being dragged sends about 85 events a second, each synced; what that costs online is not measured yet.
- `TextArea` shows lines (`Text`, `AddLine`), the last one added at the bottom; `ProgressBar` draws its `Texture` over
  the share of its width that `Value` is of `Min` to `Max`: the fill is as high as the bar, and its width is the share of
  the bar's `Width`, or of the frame it covers with `Fill` (or that frame covers), whose new size it follows (the game
  gives a size from points too late to read), and a bar's look from a `.looks.csv` is cut over that share, not
  squashed ([Assets](#assets)); a label's `Color` colours its text, white unless set, as a colour code
  around it: a label lets clicks through by being turned off, and the game draws a turned-off label's text colour grey
  (seen). Codes in the text draw over it, and its alpha is not drawn, so fade a label with `Alpha`. A label's `Effect`
  moves its colours by itself ([Colours and text](#colours-and-text)).
- `ModelView` shows a model, such as a unit in a window:

  ```csharp
  Screen.Add(new ModelView { Model = Models.Portraits.Footman, Width = 0.12f, Height = 0.15f }, scope);
  ```

  The model stands on the middle of the view's bottom edge, as high as the view's `Height`, or as the frame it covers
  with `Fill`. The view does not cut it, so a weapon or a wing can reach past the sides. Set `Model` again to show
  another, or to `""` for none. A frame added to the view draws over the model, but words on a model are hard to read,
  so put a name below it. The model fades with the window it is in, takes the window's `Scale`, lets clicks through to
  the units under it, and comes back after a load (seen in classic graphics). It shows the
  copies the build makes of the models a `.models.csv` lists ([Assets](#assets)), not just any model: the game draws
  one straight from its files seen from above, in Reforged graphics black, and some of them over the whole screen
  (seen). No call turns a model in a frame or gives it another team colour; list another copy. The model plays its
  Stand, and no other animation can be chosen.
- `frame.Tooltip = new Tooltip { Text = "..." }` shows a bordered box with the text above the frame while a player's
  mouse rests on it, on that machine alone and with no event sent; the frame takes the mouse for it. It is made for the
  frame's player, on the frame's layer (beneath the HUD for a frame added with `Screen.Add`, over it for one added with
  `Screen.AddOver`), and ends with the frame; taken away, or ended, it shows no more; it is 0.2 by 0.06 unless sized, and placing it (`Anchor`,
  `Attach`) puts it elsewhere. Unplaced, it opens above the frame, or below it where there is no room above (near the
  top bar), and kept in at the screen's sides: as it shows, Moonwell judges the room from the cursor on that machine,
  as a frame's place on the screen cannot be read.
- `Row`, `Column` and `Grid` draw nothing unless given a `Template`, and place the frames added to them in the order
  added: a row left to right, a column top to bottom, a grid in cells (`Columns`, `CellWidth`, `CellHeight`), with `Gap`
  between and `Padding` around; when one ends the rest close up. Their size, and their frames', are the map's.
- `shownTo: player` makes a frame for that player only: it is made on every machine, so the game's handles stay the same
  everywhere, and shown on that player's. A frame added to it is shown to the same player. Seen in single player; with
  two players it is not checked yet.
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting, making and
  adding are not, but for `Visible`: set inside `Local.For`, it shows or hides the frame on that machine only, as a
  card that follows what one player sees; `Visible` keeps reading the shared value, and setting it outside
  `Local.For` shows that everywhere again. `label.ShowLocal(text)`, inside `Local.For`, shows a text on that machine
  only, as a number only one player sees; `Text` keeps the shared text, and setting it shows that everywhere again.
  `label.ShowNameOf(unit)`, outside `Local.For`, shows each machine its own name for a unit (a hero's proper name, else
  the unit's name, as both are in each player's language), and `Text` reads the type's name. It shows the name at the
  call: call it again after a rename.
- `End()` hides a frame with the frames added to it. Nothing is destroyed, as destroying a frame can desync (a claim):
  the next frame of its class and template is given the hidden one, with none of its old values. One sized on a
  template goes only to a frame given a size. One that a frame still showing is tied to is not given out again, so the
  tied frame stays where it was.
  A map that makes frames with the natives itself should do the same: in the game (3.0.1.24371), `BlzDestroyFrame` on text
  frames made from a template and given a text crashed it after a few thousand (between 3,400 and 8,900 in the runs,
  by the pace), while hiding and reusing, as `End()` does, ran 20,000 labels on 100 game frames (seen 12-13).
- A template the game does not have, as one from an `.fdf` whose TOC is not loaded, is reported in every build, and the
  frame is made by its type instead.
- `player.GameUi()` is the player's own view of the game's HUD: what is set on it changes only that player's screen,
  and lasts until set again, as a camera's does. `Visible = false` hides the whole HUD: the console's art goes, clicks
  reach the world down to the window's bottom with nothing left behind taking them, the map's frames still draw, and
  the command buttons and life bars stay, as the game leaves them; the hero buttons' glows go too. Its pieces,
  `Minimap`, `MinimapButtons`, `Portrait`, `HeroBar`, `HeroButtons`, `TopBar`, `CommandButtons`, `ItemButtons`,
  `SelectionIcons` (the selection panel: a group's icons), `UnitDetails` (one unit's damage, armour and stat boxes),
  `UnitName` (the selected unit's or building's name with its class or level line), `BuildQueue` (a building's
  training or research: its name, the "Training" line and bar, the icon in progress and the queued icons, which cancel
  when clicked), `InventoryText` and `InventoryCover` (the stone over the slots of a unit with no inventory) and
  `Find(name, context)` gives any other frame of the game's by the name in its `.fdf` and its create context (0 for most;
  the game's dialog frames `ScriptDialog`, `ScriptDialogBackdrop` and `ScriptDialogButton` have contexts of their own,
  0 to 256) as a piece with `Visible`, and `null` where the game has none; `Parent` on it gives the frame's parent in
  the game, as a piece too. Call them on every machine, outside `Local.For`, as the first lookup of a frame gives it a
  handle id, and only for frames known to be safe: the game crashed on the parent of some of its frames (seen).
  `ChatMessages` (the players' chat lines at the lower left, which only shows and hides; hidden, a line sent meanwhile
  shows once it is shown again, and the lines a map prints stay, as they are not in it, seen 12-04), each have `Visible`. With the whole HUD hidden, a piece set `Visible` shows
  alone: item buttons come without the inventory's text and cover, and the selection icons without one unit's details,
  a building's queue and the name, unless those are set `Visible` too. The queue moves with the selection icons, and
  hidden it takes the building's name with it. What the game shows or places again by itself is set again every second
  on the player's machine, and at the end of a cinematic with a letterbox, which brings back the portrait and the
  selection panel. The minimap, the command buttons, the item buttons and the selection icons also move,
  `Attach(point, frame, framePoint)` to a map's frame, and size by `Scale`; they keep their own size between two
  `Attach` points. `Fill(frame)` puts one centred on a map's frame at the frame's size: a command button (0.039 square)
  or an item button (0.031) takes the size, but the game's cooldown sweep does not: it keeps drawing at the button's stock
  size (0.039) from its bottom left, over the bar and its neighbours, for a button put in a smaller slot with `Fill` and
  for one given a `Scale` (seen 11-14 and 12-07, Classic graphics). A map says `CooldownScale = 0.72f;` (since 0.35.0) in its
  map class (0.028 over 0.039), and the build writes the game's sweep model, `UI\Feedback\Cooldown\UI-Cooldown-Indicator.mdx`,
  scaled by it about its origin, into the map; the default 1 leaves the game's sweep alone, and a value outside 0.1 to 4 or a model of the
  same path in `assets` stops the build. A map can still ship its own scaled copy at that path instead, as one map did (by 0.72).
  That the game draws the scaled sweep over a smaller slot is the one map's picture (seen 11-14); the build's own copy has not been checked in the game. The minimap, which draws at one size, about 0.139 square, whatever size
  it is given, is scaled to fit inside the frame (seen). A moved minimap is tied again every second, as one scaled in
  the instant it is tied draws only a white dot until a later tie (seen). One scaled in its own place is not drawn until
  it is given its size again, so Moonwell does that 0.1 s after each scale, back at 1 too, and every second. It then draws
  up and right from its bottom left corner (seen in Classic and Reforged graphics). A moved button leaves nothing
  behind taking clicks, and the first move stops the game placing its HUD again when the window changes, but for a
  letterbox on that player's screen, which needs it for its portrait (see Cinematics). Once the window has changed
  shape, the HUD's own portrait can be beside its box: it was with the minimap moved (seen twice), and was in it again
  after the next letterbox (seen once), all in Classic graphics. The selection icons move at
  no size, so they take no clicks: a group's icons draw up and left of the point, one unit's name hangs from it. The
  inventory's bar sits in the selection panel, so moving the icons moves the inventory's text, and the item buttons not
  moved, with them. A map's frame
  ties itself to a piece with `Attach` too: `label.Attach(FramePoint.Bottom, player.GameUi().Minimap, FramePoint.Top)`,
  with the label added by `Screen.AddOver`, as the console's art covers a frame beneath the HUD there. Moving the chat
  and the game's messages is not offered, nor moving the hero icons, as the game crashes or draws them wrong (seen).
  `OpenMenu()`, `OpenAllies()`, `OpenQuests()` and `OpenLog()` open the game's menu, allies, quest log and message log
  on that player's screen, as a click on the top bar's button does, even with the top bar or the HUD hidden, so a map's
  own button can stand in for them: `menu.Clicked += who => who.GameUi().OpenMenu();`.
  `Menu` holds the game's menu's own buttons, `Pause`, `SaveGame`, `LoadGame`, `Options`, `Help`, `Tips`, `EndGame` and
  `Return`, each with `Visible`, `Enabled` and `Text`, for that player's menu alone. The End Game panel the End Game button
  opens has `Restart`, `Quit`, `Exit` and `Previous`, and the quit confirmation its `ConfirmQuit` and `ConfirmCancel`
  buttons, each the same, and `ConfirmTitle` and `ConfirmMessage`, texts with `Visible` and `Text`, so a campaign mission's
  quit can be hidden or disabled without raw natives. The game's names for them (`QuitButton`, `ConfirmQuitMessageText`)
  are from its `.fdf` files; the confirmation's two texts are not yet seen in the game: a map that saves its progress to a
  file of its own can switch off Save Game, or give it its own word. An empty `Text` is the game's own label, and set
  empty again it puts back the label this machine read before the first set. A set is made at once and kept: in single
  player the game left what was set as it was when the menu closed and opened again, and when a button was set while the
  menu was open (seen in classic graphics, by reads of the game's frames), so nothing is set again each second; it is
  set again once the game's menu frames are back after a load, within a fraction of a second (they are not found at the load event itself, and are the game's own when found, seen 12-11; Moonwell looks every 0.1 s for 5 s). A button the game has not in some game (Pause, say) takes the set and does nothing.
  A disabled or hidden button's hotkey does nothing (S for Save Game), and a relabelled one keeps its letter (seen). Do
  not disable `Return` without a way back: it holds Esc too, so in single player neither R nor Esc closed the menu and
  the game stayed paused (seen); hiding it with `Visible = false` left Esc working, and the analyzer warns of a
  disabled one (MW0068). A way back that works: a click event on another of the menu's buttons (Help, say)
  that enables `Return` again and clicks it (`BlzFrameClick` on its `Handle`) closed the menu, as click events run
  while the menu pauses the game and key events do not (seen). On the screen (seen in classic graphics): a hidden
  button leaves its gap, as the others keep their places; a disabled one is greyed, its hotkey letter still marked; a
  relabelled one shows its label in plain yellow, with no letter marked, though its hotkey still works. Not seen yet:
  whether the game puts a button back in a game with several players, and what a load does to them.

  ```csharp
  foreach (var player in Player.Users) { player.GameUi().Menu.SaveGame.Enabled = false; }   // the map saves in its own way
  ```
  `ChatBox` is the game's chat box, the edit box a player types a chat line into, read only: `Text` is what the player
  has typed in it so far (empty when it is not open), `TextChanged += (who, text) => ...` runs at each change with the
  whole text (a letter, Backspace, a paste, and the clearing when a line is sent), and `Submitted += (who, line) => ...`
  runs when the player presses Enter, with the line typed (empty for an empty line). The game gives a map no read of the
  box's text and takes no set of it (`BlzFrameGetText` reads nothing and `BlzFrameSetText` changes nothing there, seen),
  so there is no setting `Text`, and the box has no `Visible`: it opens and closes by the player's Enter and Esc, and no
  event tells that (Esc runs `TextChanged` with nothing, as the clearing does, and not `Submitted`). When a line is sent
  the game's chat event comes first (a scope's `Chat` and `Command`), then `TextChanged` with nothing, then `Submitted`,
  so a map that wants the line itself, cheat words included, can use either. Each player has a box; it runs for the
  player who typed, on every machine, as the frames' events do (not checked with two players yet). The game names the
  box nowhere, so Moonwell finds it by its place in the game UI, which
  holds in the game version the check was made on (seen in classic and Reforged graphics); in a game laid out
  differently there is no box to hear and `Text` stays empty. No frame is made, and the listening costs a few events
  when a player types a line.

  ```csharp
  player.GameUi().ChatBox.Submitted += (who, line) => { if (line == "iseedeadpeople") who.Print("no cheats here"); };
  ```
  `Portrait.Fill(frame)` puts the portrait, the first unit selected, on a map's frame at its place and size: the game
  places the portrait across the whole window's width, not the 4:3 middle, so Moonwell works out where the frame is
  from how the map placed it and squeezes it for the window's shape, again every second and when the window changes
  (seen in classic and Reforged graphics). A frame tied to a piece of the HUD, or with no size, is refused, as its
  place cannot be known; the game has one portrait, so it shows in one frame at a time. The portrait draws over the
  frames beneath the HUD (`Screen.Add`) and under those over it (`Screen.AddOver`), so put the frame it fills beneath
  the HUD. A frame added to the portrait itself, `Screen.AddTo(frame, player.GameUi().Portrait, scope)`, draws over it
  (seen in classic and Reforged graphics).
  The game plays a unit's voice, when it is selected or ordered, only while the portrait shows. With
  `Portrait.Visible = false`, or the whole HUD hidden, the unit says nothing. `Portrait.PictureVisible = false` hides
  the picture and keeps the voice. With the whole HUD hidden, set `Portrait.Visible = true` as well:
  `ui.Visible = false; ui.Portrait.PictureVisible = false; ui.Portrait.Visible = true;`. A portrait filled into a frame
  off the screen keeps the voice too, but there is no call that puts it back in its own place (heard, classic
  graphics). In a
  development build, `-frames` writes the game's frame tree to `CustomMapData\Moonwell\frames.txt`:
  each frame's index under its parent, name, size, whether it shows and how many children it has. It walks the game UI, the world frame, the simple UI's parent and ConsoleUI, and writes a frame it reaches twice once (the simple UI's parent is not checked in the game by this walk; the game has given it with 8 children since 11-29).
- `Screen.AddTo(frame, gameFrame, scope)` adds a frame that shows only while one of the game's HUD frames shows, named
  as in the game's `.fdf` files (`"EscMenuMainPanel"`, the F10 menu; `"SimpleInfoPanelUnitDetail"`, one unit
  selected) or given as a piece (`player.GameUi().Portrait`). Under the F10 menu's panel, the minimap or the portrait
  the frame is the game frame's own child, placed from it. The rest of the HUD is simple frames, under which the game
  gives a map's frame another parent and it never draws (seen), so there Moonwell adds it over the HUD, placed as
  `AddOver` places it, and shows and hides it with the game frame, checked every 0.03 s on each player's machine. A
  String or Texture by name is error MW0057, as reading whether it shows crashes the game. A frame on the minimap draws
  whole past the 4:3 middle, added before the minimap is moved or after it, and after a load (seen at both sides of
  the window, in Classic and Reforged graphics, and after a load at the right, in Classic). For that, the first frame
  added there, whoever it is for, gives the minimap another parent on every player's screen, the one it moves under;
  left in its own place, the minimap looks the same (seen in both) and takes clicks and pings (seen in Classic).
- A window from the map's own `.fdf` comes whole: put the `.fdf` files in `assets/`, and the build lists them in a TOC
  the package loads after the game's. `new Panel { Template = "ShopWindow" }` makes one, and any kind takes a template
  of the map's, as a label with the font and size its `.fdf` gives. `window.Child<Label>("ShopTitle")` finds a part of
  the window by its name in the `.fdf`, at any depth, as the kind asked for: the same object each time, shown to the
  window's player, and ending with the window; the frames its kind's constructor adds are made in it. It is null, and
  reported, before the window is added or once it has ended, for a name the window lacks, for a part that has ended or
  was found as another kind, and for a `CheckBox`, `IconButton` or `ProgressBar`, which Moonwell draws from parts of
  its own. A window whose parts were found is not given out again when it ends, as the game cannot give back what was
  set on them. A template that inherits one of the game's (`INHERITS "EscMenuBackdrop"`) is made empty (seen), so the `.fdf`
  gives its look in full; a `SIMPLEFRAME` template is not made, as no kind is one (seen).
- `Handle` is the game's frame, for anything Moonwell does not do yet.
- Some of the HUD's parts that `Natives.BlzGetFrameByName` finds are a String or a Texture of a simple frame in the
  game's `.fdf` files, not frames of their own: `SimpleNameValue`, `SimpleClassValue`, `InventoryCoverTexture` and the
  info panel's texts among them. The game crashes to the desktop given one to `BlzFrameSetVisible`, `IsVisible`,
  `SetAlpha`, `SetLevel`, `SetEnable`, `SetScale`, `SetParent`, `GetParent` or `BlzDestroyFrame`, so that is error
  MW0057 when the name is written as text. Clearing its points, absolute points, a size and its text took one with no
  crash (seen).
- A game saved with the game's own Save Game and loaded loses every frame the map made: they keep their handles but
  show nothing, and setting them does nothing (seen). So Moonwell makes every frame on the screen again at the load,
  with all it keeps: text, colour, values, checks, visibility, size, places, tooltips, the frames found in a window's
  `.fdf`, and the events listened to; ended frames stay gone. Each player's HUD is set again as the map left it. The
  objects stay the same, but `Handle` is a new frame, so what the map did itself on it is redone in a game
  component's `OnGameLoaded`, which runs after. A text box loses the keyboard, and a slider being dragged stops.

## Quests

A quest is a line in the game's quest log (F9): main quests on the left, optional ones on the right. As with effects,
it is in a scope, which takes it out of the log when it ends.

```csharp
var sword = Quest.Create("Find the sword", "The blade lies in the crypt.", this);       // the new-quest message
var wolves = sword.AddRequirement("Wolves killed: 0/5");
wolves.Text = "Wolves killed: 3/5";                                                    // no message
wolves.Done = true;                                                                    // the quest-updated message
sword.Complete();                                                                      // completed: message, sound, flash
Quest.Create("Your own task", text, this, shownTo: hero.Owner, optional: true);       // in one player's log
Quest.Create("The hidden shrine", text, this, discovered: false).Discover();           // later: the new-quest message
```

- `Create`, `Discover()`, `Complete()`, `Fail()` and a requirement turned `Done` each show the game's quest message: a
  gold heading ("MAIN QUEST", "OPTIONAL QUEST COMPLETED", "QUEST UPDATED") and the title, for 20 s, with the game's own
  sound for it and the quest button's flash, as World Editor's Quest Message does. `quiet: true` leaves one out, and a
  quest's `Quiet` (or `Create(..., quiet: true)`) every one. The new-quest message of `Create` comes in the instant after,
  so it lists the requirements added on the lines after it.
- A requirement's `Text` changes with no message, so it can count. One turned done on a quest that is undiscovered,
  completed or failed shows none.
- `Title`, `Description` and `Icon` are read and set; `Quest.DefaultIcon` unless given. `IsOptional`, `IsDiscovered`,
  `IsCompleted` and `IsFailed` read the state. `Complete` after `Fail` turns it completed, and the other way round.
- The log shows an undiscovered quest as "Undiscovered Quest" with a "?" icon, a done requirement as "- text ( Completed
  )" and a completed or failed quest with "Completed" or "Failed" under its title (seen).
- `shownTo: player` puts the quest in that player's log only, with its messages: it is made on every machine and shown
  on that player's (seen in single player; enabling a quest for one player inside a local-player block is common practice in
  maps, but it is not seen with two machines yet).
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting and making are
  not.

## Cinematics

A cinematic plays a scene on its watchers' screens: a method that returns `IEnumerable<Wait>` and waits at each
`yield return`, as GDScript's `await` waits for a timer. Moonwell goes on with the method when the line, the fade or the
wait is over.

```csharp
public sealed class Intro : GameComponent
{
    private static readonly CameraSetup Gate = CameraSetup.Named("Gate");

    public override void OnGameStart()
    {
        var cine = Cinematic.Play(Scene, this);
        cine.Ended += skipped => cine.Camera().Reset();          // at the end, or after Esc
    }

    private IEnumerable<Wait> Scene(Cinematic cine)
    {
        yield return cine.FadeIn(1f);
        cine.Camera().Apply(Gate, 2f);                             // Moonwell.Input: every watcher's camera
        yield return cine.Say(arthas, "We march at dawn.", @"Sound\Dialogue\Arthas01.flac");
        yield return Wait.Seconds(2f);
        yield return cine.Say(uther, "As you command.");
        yield return cine.FadeOut(1f);
    }
}

Transmission.Play(uther, "Hold the bridge!", voice);              // a line in play, with no cinematic
```

- A cinematic is a scope: what is made on it (its lines, `cine.After` timers, effects, sounds, frames) ends with it, when
  the scene's method returns or at a skip, so a skip stops the scene at the step it is at. `Ended` runs after, with
  `true` for a skip: the place to set things up for play, whichever way it ended. The scene starts in the instant after
  `Play`, so `Ended` can be set first. A scene that throws is reported, and the cinematic ends.
- While it plays, each watcher's screen has the letterbox and no HUD, no controls (no orders, no camera moves, no
  cursor), the game's sounds lowered as its cinematic mode does, and the messages before it cleared. The map's frames
  beneath the HUD go with it (seen); those over it are hidden by Moonwell, but those made on the cinematic, as a
  `Screen.AddOver(new Label { Text = "Esc to skip" }, cine)`. `letterbox: false` keeps the HUD for a scene in play, its
  controls still off. Fog, the game's speed, the day and the random numbers are left as they are, unlike World Editor's
  cinematic mode: stop the day (`Game.DayStopped`) or show the place (`Reveal`) yourself.
- After the letterbox the game fades the HUD back in over 0.5 s. As it fades, the game gives the frames a map added to the
  minimap or the portrait (`Screen.AddTo`) the opacity the HUD has (read in Classic and Reforged graphics). So Moonwell
  keeps those over the minimap, `MinimapCluster`'s border too, hidden on the watchers' screens until 0.6 s after the
  cinematic ends. It then gives each its own `Alpha` and shows them all at once. One the map adds or shows before then
  waits too, and one it hides stays hidden; `Visible` reads what the map set throughout. A cinematic with a letterbox that
  starts before then keeps them hidden until 0.6 s after its own end. For a frame that must show right as the cinematic
  ends, use `Screen.Add` or `Screen.AddOver`. Frames over the portrait, which the game hides through the fade, get their
  own `Alpha` back too (seen in Classic and Reforged graphics). In the game the minimap itself is drawn near the end
  of the fade, at the same time as the frames over it or up to 0.15 s before them (seen). Frames on the F10 menu's
  panel, and a saved game loaded during a cinematic or the fade, are not tested in the game.
- Esc skips it once every person watching has pressed it (one press in single player). `skippable: false` turns that
  off, and `cine.Skip()` skips it from code. Esc is the game's skip-cinematic event, which comes on every press, also with
  the controls off (seen); a map that names `Keyboard` hears it too, as `Key.Escape`.
- `shownTo: player` plays it on that player's screen only, and only their Esc counts. A player watches one cinematic at a
  time: a new one for them ends the one before (not as a skip). `Cinematic.Of(player)` is the one they watch, or null.
- `cine.Say(unit, text, voice)` is a line of the scene, to its watchers: the unit's talking portrait in its owner's
  colour, its name (a hero's proper name, or `name:`) and the text, in the letterbox, and the voice. It lasts the voice's
  length, read on the first person's machine and shared, as music's lengths are; with no voice 2 s and 0.05 s a letter;
  `seconds:` sets it. The portrait stays 1.5 s more, unless the next line comes. The unit flashes red and the minimap is
  pinged at it, as the game's transmissions do. The subtitles show whatever the player's setting. A line starts once
  the letterbox is in, 0.6 s after `Play`: said while the HUD fades, the game shows its words and no portrait (seen).
  Once a piece of the HUD has moved (`player.GameUi()`), Moonwell lets the game place its HUD again while a letterbox
  is on that player's screen, and stops it as the letterbox goes, before it puts the moved pieces back. Without that the
  first letterbox's portrait filled most of the screen and not its box. With it the portrait was in its box with each
  kind of piece moved; after the window changed shape too, tried with the minimap and the portrait (seen in Classic
  graphics). Reforged graphics show no portrait in a letterbox, moved or not (seen).
- Esc that starts a cinematic, heard by a trigger of the map's own, does not also skip it: a press in the instant the
  cinematic starts is not counted.
- `Transmission.Play(unit, text, voice)` says a line with no cinematic: the portrait shows in the HUD's portrait place
  (seen). `Transmission.Play<Paladin>("Uther", text)` uses a unit class's portrait, for a speaker not on the map. Both
  take `shownTo:`, and a scene can `yield return` one; `IsOver` reads whether it is over.
- `cine.FadeOut(seconds)` covers the watchers' screens with black, or a `Color` (honouring `Color.A`, 0 to 255, for partial-opacity fades), and `cine.FadeIn(seconds)` uncovers
  them from it; a scene that starts with `FadeIn` starts black. A cinematic that ends covered fades back in over 1 s,
  and a newer fade of the game or of that player is left as it is.
- `Game.FadeOut(seconds)` and `Game.FadeIn(seconds)` do the same for every player's screen with no cinematic, as a
  round start does: `yield return Game.FadeIn(1f)` from black. `FadeOut` covers the screen with black, or a `Color`
  (honouring `Color.A` for end opacity), and
  it stays covered; `FadeIn` uncovers it from black, or a `Color` (honouring `Color.A` for start opacity), and takes the cover away after. Both return a `Wait`;
  seconds must be 0 or more (0 is at once). `player.FadeOut(seconds)` and `player.FadeIn(seconds)` fade one player's
  screen only; `FadeOut` is safe inside `Local.For`, `FadeIn` is not, as it makes a timer for its end. The game has one
  screen filter, so the newest fade of the game, a player or a cinematic wins, and an older fade's end leaves it be.
  The cover is over the terrain and units; the HUD, and the health bars of a player who has them on, stay over it
  (seen).
- `cine.Camera()`, with `Moonwell.Input`, changes the camera of every person watching, as a player's `Camera()` does.
  The camera stays where the scene left it: put it back in `Ended`.

## The UI kit

Add the `Moonwell.Kit` package (the template's `.csproj` has the line, commented) for UI made of parts on top of frames:
windows, tabs, lists, icon slots and rich tooltips. Each part is a frame: set it, listen to its events, add frames to it,
or inherit it.

```csharp
var bag = Screen.Add(new Window { Title = "Bag", Width = 0.3f, Height = 0.25f }, this, shownTo: owner);
var tabs = bag.Add(new Tabs());
var slots = tabs.Page("Gear").Add(new SlotGrid { Columns = 4, Rows = 3 });
slots[0].Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp";
slots[0].Tooltip = new RichTooltip { Icon = slots[0].Icon, Title = "Sword", Text = "+10 damage", Cost = "150 gold" };
slots.Moved += (who, from, to) => from.SwapWith(to); // synced: move the items too
var heroes = tabs.Page("Heroes").Add(new ScrollList<Unit> { Rows = 6 });
heroes.Items = party;
heroes.Show = (row, hero) => row.Text = hero.Name;
heroes.Picked += (who, hero) => who.Select(hero);
```

- `Window` is a panel 0.3 square with a `Title`, a close button (`Closable`) that hides it and runs `Closed`, and a
  title bar: a click on it picks the window up and the next puts it down, following that player's cursor on their
  screen alone until then; its new place reaches every machine when it is put down, as its `Offset` from the screen's
  centre. Only a window added to the screen moves, and `Movable = false` keeps it still. A frame added to a window with
  no place or size of its own covers the body, below the title.
- `Tabs` has a row of tab buttons over its pages: `Page(title)` adds one and gives its panel. The first shows unless
  `Selected` is set; the chosen tab's button is turned off. A click on a tab shows its page and runs `Changed`.
- `ScrollList<T>` shows `Rows` rows (8 unless set) of its `Items`, as frames cannot be clipped: the rows stay and the
  items move through them, with the wheel or the two buttons at its side. `Show` writes an item onto its row, a button
  (its text unless set), and `Picked` runs with a clicked row's item. After changing the list itself, call `Refresh()`.
- `SlotGrid` is `Columns` by `Rows` icon slots (`IconSlot`, with its `Grid` and `Index`), 0.04 square unless
  `SlotSize` is set, sized by them. `new IconSlot()` is a slot the map places alone, as a paper doll's slots round the
  hero: 0.04 square unless sized, its `Grid` null and `Index` -1, dragged and swapped as a grid's are, and its own
  `Moved` runs when a slot is dropped on it. `EmptyIcon` is what a slot draws while it shows no icon, the game's black
  unless set. A slot showing an icon can be dragged, as frames are, onto another slot of any grid,
  which runs that grid's `Moved` with the two slots; an empty slot only takes drops. The grid keeps nothing but icons,
  so the map moves what the slots hold. `from.SwapWith(to)` in `Moved` swaps the two slots' icons and tooltips, and
  the tooltips move and do not end, as one set in place of another does; a handler that does not call it leaves both
  slots as they were.
- `RichTooltip` is a tooltip with an `Icon`, a `Title` and a `Cost` (written as the map likes, "150 gold") over its
  `Text`, 0.24 by 0.12 unless sized.
- `tooltip.FitText()` (since 0.35.0, with `Padding`) sizes a `Tooltip` or `RichTooltip` to its text, as wide as the longest line and as tall as the lines
  (a rich tooltip's title, icon and cost too), and `FitText(maxWidth)` no wider than that, wrapping the text inside it.
  The size comes from `Label.MeasureWidest` and is set once: call it again
  after the text changes. `Padding` is how far the text, and a rich tooltip's icon, title and cost, sit in from the
  edge: 0.024 unless set, which clears the game's ornate border, and a thinner `Template` can take less.
- A list, tabs and every other part keeps one set of values for everyone, as frames do: a click on a tab or the wheel
  over a list changes every player's view of it. Give each player a window of their own with `shownTo:`.
- `Kit.Theme` sets the look of the windows and rich tooltips made from then on, and a window's `Theme` its own:
  `Theme.PlayersRace` (unless set) is the game's window, which shows each player their own race's art; `Theme.Human`,
  `Orc`, `NightElf` and `Undead` show that race's to everyone. A theme is the template windows are made from and the
  colours of titles and text, so `new Theme { Window = "MyWindow" }` uses a window of the map's own `.fdf`. The build
  writes the four races' templates into a map that uses the kit, before the map's own `.fdf` files.
- Every part, the HUD parts below too, takes `Kit.Theme` when it is made unless it is given a `Theme` of its own
  (`new UnitFrame { Theme = wow }`), and passes it down to its pieces: a unit frame to its bars, buffs and stats, a
  window to its title, close button and a ready window's tooltips, a talent window to its talents' tooltips. Setting
  `Kit.Theme` changes only the parts made after.
- A theme's `TitleSize`, `TextSize` and `BarTextSize` (in `Label.Size`'s units, 0 for the game's) and `Font` (a `.ttf`
  in the map's assets, as `Label.Font`) are the parts' text: titles of windows and tooltips, other text, and the text
  over a bar. A label takes them only when it is made, as the game reads a label's font and height from its template,
  so give a part its `Theme` before it is added; set later, a part's colours and textures change and its text keeps
  its size.
- A window's close button is the game's dialog button with an X label inside it, which fits where the button's own
  text was cut by its edge. `Theme.Close` names a texture for an icon button instead (WoW's red cross), at `CloseSize`
  (0.024 unless set) and `CloseInset` from the top right corner (0.014); `CloseButton` is the one shown, which a map
  may place again.
- `ShopWindow` is a ready shop: `Sell(new ShopEntry { Icon, Name, Text, Cost })` puts a good in it (four a line unless
  `Columns` is set), as an icon button with a rich tooltip, and `Remove` takes one out. A click runs `Bought` with the
  player and the good; the shop takes no gold and gives nothing, so the map does both there. Inherit `ShopEntry` to
  carry what is sold.

  ```csharp
  var shop = Screen.Add(new ShopWindow { Title = "Blacksmith" }, this, shownTo: buyer);
  shop.Sell(new ShopEntry { Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp", Name = "Sword", Text = "+10 damage", Cost = 150 });
  shop.Bought += (who, entry) =>
  {
      if (who.Gold >= entry.Cost)
      {
          who.Gold -= entry.Cost; // synced: give the item here too
      }
  };
  ```

  `Sell<T>(entry)` makes the window sell an item class itself: a click checks that there is a `Buyer`, that the good is
  in stock and that the player has its `Cost` in gold and its `Lumber`, takes them and gives the `Buyer` the item; a
  refusal shows the game's error line. `Stock` is the most the window holds (0, no limit) and `Restock` the seconds until
  one comes back; a good sold out is greyed, and `Left` says how many are left. The stock is the window's, shared by
  everyone it is shown to, and `Bought` does not run for such a good. The game gives no item's cost at runtime, so the
  entry carries it.

  ```csharp
  var potion = StandardItem.DefaultOf<Items.PotionOfHealing>();
  var shop = Screen.Add(new ShopWindow { Buyer = hero }, this, shownTo: hero.Owner);
  shop.Sell<Items.PotionOfHealing>(new ShopEntry { Icon = potion.Icon, Name = potion.Name, Cost = potion.GoldCost, Stock = 3, Restock = 30f });
  ```
- `SettingsWindow` is a ready settings window, one player's: a line for each setting, `Check(label, on)` a check box,
  `Slider(label, min, max, value, step)` a slider, and `Choice(label, "Slow", "Fast")` a button that steps through
  choices. Each gives a `Setting` with its `Value` and a `Changed` event, synced. The values are kept in the player's
  `kit-settings.txt` (`FileName`) and come back in their next game a moment after the window is added, running
  `Changed` once, so the map applies a setting in one place; a spoiled file, or a value out of range, is let be.
  Reading the file needs the `Moonwell.Objects` package, as every file does.

  ```csharp
  var settings = new SettingsWindow();
  var damage = settings.Check("Show damage numbers", on: true);
  var zoom = settings.Slider("Camera distance", 1650f, 3000f);
  zoom.Changed += (who, distance) => { /* synced: set that player's camera distance */ };
  Screen.Add(settings, this, shownTo: player);
  ```
- `Scoreboard` is a ready scoreboard: a row for each player in the game, in their colour, and a column for each
  `Column(score)` ([scores](#stats-and-scores)), `Column(name, player => number)` or `Column(name, player => text)`.
  When a team has more than one player, the players go under a line for each team with its totals. Rows are sorted by
  the first number column, highest first, or the one `SortBy(name)` names. A score's column follows the score by
  itself; call `Refresh()` once what another column reads has changed. It shows and hides with `Visible`; to show it
  while a key is held, set `Visible` in `OnKeyPressed` and `OnKeyReleased`.

  ```csharp
  var board = Screen.Add(new Scoreboard(), Game.Instance);
  board.Column(Kills);
  board.Column("Gold", player => player.Gold);
  ```
- `TreeView` is a tree of items in tiers and columns, as a research screen: add a `TreeItem` for each with its `Tier`,
  `Column` and `Needs`, and the tree places them, draws a line to each from what it needs and sizes itself to them. A
  `TreeItem` is an icon button, and everything it does is the map's: its `Clicked`, its `Tooltip`, its look, and a label
  added to it (a rank, a cost), which moves with it. Inherit it to carry what it stands for. `Enabled = false` greys an
  item and stops its clicks, but the game then shows no tooltip on it (seen); to grey one that still says what it needs,
  give it the game's grey copy as its `Icon` (`ReplaceableTextures\CommandButtonsDisabled\DISBTNSteelMelee.blp`) and
  check the need in `Clicked`. `Foot` is the height kept under each item for its labels, which the lines stay clear of;
  `ItemSize` (0.04 unless set), `ColumnGap` (0.03), `TierGap` (0.024), `Padding` (0) and `LineWidth` (0.002, 0 draws
  none) are the rest of the layout. The lines are in the tree's `Theme.TreeLine` texture, and an item's `LineTexture`
  draws the lines to it in another, over the rest, as once what it needs is done. `Needs` may name an item added later;
  a line is drawn only between items of the same tree, and goes round the items between. Set `Needs` again after
  changing its list.

  ```csharp
  public sealed class Research : TreeItem
  {
      public int Gold, Lumber;
      public float Seconds;
  }

  var tree = new TreeView { ColumnGap = 0.06f, TierGap = 0.02f, Foot = 0.015f, Anchor = FramePoint.TopLeft, Offset = new Vector2(0.04f, -0.05f) };
  var steel = tree.Add(new Research { Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp", Gold = 100, Seconds = 30f });
  var mithril = tree.Add(new Research
  {
      Icon = @"ReplaceableTextures\CommandButtons\BTNThoriumMelee.blp", Tier = 1, Column = 1, Gold = 250, Lumber = 100, Seconds = 60f,
      Needs = new[] { steel },
  });
  var cost = mithril.Add(new Label { Text = "250 gold", Alignment = FramePoint.Top, Width = 0.09f, Height = 0.012f });
  cost.Attach(FramePoint.Top, mithril, FramePoint.Bottom, 0f, -0.002f);
  mithril.Clicked += who => Start(who, mithril);  // synced: the map checks the need, takes the cost and runs the time
  var screen = Screen.Add(new Window { Title = "Research", Width = tree.Width + 0.08f, Height = tree.Height + 0.08f }, this, shownTo: player);
  screen.Add(tree);
  ```
- `TalentWindow` is a ready talent tree built on `TreeView`, one hero's. A talent is a class inheriting `Talent`, whose
  constructor sets `Name`, `Icon`, `Text`, `MaxRank`, `Tree`, `Row`, `Column` and `Needs<OtherTalent>(rank)`. The window
  adds it to the hero as a component at its first rank, so it can override reactions, and `OnRankChanged` runs at each
  rank with `RankScope` new, which ends at the next rank: a modifier held by it is that rank's. A click by the hero's
  owner learns a rank when the hero has a point, the talent is below its most rank, `Row × PointsPerRow` points (5
  unless set) are spent and the talent it needs is at its rank; `Learned` runs after. The map gives the points
  (`tree.Points += 1`, as in `OnLevelUp`), shown under the grid. Talents that set `Tree = "Arms"` go on a tab of that
  name: the trees share the points, and a row opens by the points spent in its own tree; every talent of a window names
  a tree, or none does. `Ranks()` gives a list for a `[Saved]` field of a save class and `Restore(ranks)` brings it
  back, running each talent once at its rank; the save keeps `Points` itself. `Reset()` takes every rank back and gives
  the points back. A line runs to each talent from the one it needs on the same tab.

  `TooltipFor` gives each talent a tooltip of the map's own in place of the window's, made from the talent and its rank.
  It runs when it is set, when a talent is added, when its rank changes, when its row opens or shuts, when what it needs
  is met or lost, and when the window's `Theme` is set: give a new tooltip each time, as the one before ends. The window's
  own tooltips take its `Theme`; give the map's the same one to match. `TopLeftInset` is how far the talents (or their
  tabs) sit in from the window's top left corner, across and down (0.05, 0.05 unless set), `BottomRightInset` the
  space to the bottom right corner (0.05, 0.035), and `ColumnGap` (0.03) and `RowGap` (0.024, less for a tree of many
  rows) the space between talents; the window is sized from them.

  ```csharp
  public sealed class Cleave : Talent
  {
      public Cleave()
      {
          Name = "Cleave";
          Icon = @"ReplaceableTextures\CommandButtons\BTNCleavingAttack.blp";
          MaxRank = 3;
          Column = 1;
      }

      protected override void OnRankChanged()
      {
          Hero.Modify(Stat.Damage, percent: 5 * Rank, heldBy: RankScope);
      }
  }

  var tree = Screen.Add(new TalentWindow(hero), hero, shownTo: hero.Owner);
  tree.TooltipFor = (talent, rank) => new RichTooltip { Theme = tree.Theme, Title = talent.Name, Text = 5 * rank + "% more damage" };
  tree.TopLeftInset = new Vector2(0.06f, 0.08f);  // for a look with a wider border
  tree.Add(() => new Cleave());
  ```
- Events run as frames' do: synced, with the player, and not inside `Local.For`.

### HUD parts

The kit's HUD parts are frames for a unit's frame, its bars, action buttons, a cast bar, a row of buffs, a list of the
units selected and the minimap with the player's resources. Each is laid out in the theme (`Kit.Theme.Hud` for the
border, `LifeBar`, `ManaBar`, `CastBar`, `Interrupted` and `Backing` for the bars), and each of its pieces is a frame of
its own, which a map may place again, size or give another texture.

```csharp
var frame = Screen.Add(new UnitFrame { Anchor = FramePoint.Left }, this, shownTo: player);  // clear of the HUD
frame.Show(hero);                               // icon, name, level, life, mana and buffs, followed from now on
frame.Add(frame.Life, 90, 45, 119, 12);         // a piece placed again, in Screen.DesignHeight units: Add with a place
                                                // moves a frame already added to this one
frame.Life.Bar.Texture = Looks.Wow.HealthFill;  // and given the map's own art
frame.Art.Texture = Looks.Wow.PlayerFrame;      // over the bars, under the texts

var fire = bar.Add(new ActionButton { Icon = @"ReplaceableTextures\CommandButtons\BTNFireBolt.blp", Hotkey = "Q" });
fire.Clicked += who => CastFireball(who);
fire.Cooldown(8f);                              // dark, then uncovered clockwise over 8 s
fire.Count = 3;

var cast = Screen.Add(new CastBar(), this, shownTo: player);
cast.Follow(hero);                              // the hero's casts and channels, as the game runs them
cast.Start("Fireball", 2.5f, @"ReplaceableTextures\CommandButtons\BTNFireBolt.blp");  // or driven by the map
cast.Channel("Drain Life", 5f);                 // drains over 5 s
cast.Stop();                                    // hidden, no interrupted look
cast.Interrupt();                               // red, "Interrupted", faded out

var selected = Screen.Add(new SelectionList { Anchor = FramePoint.Left }, this, shownTo: player);
selected.Follow(player);

var pet = Screen.Add(new PetFrame { Anchor = FramePoint.Left }, this, shownTo: player);
pet.Follow(hero);                               // hero.Pet, whichever it is; hidden while there is none

var party = Screen.Add(new UnitList { Anchor = FramePoint.TopLeft, Most = 4 }, this, shownTo: player);
party.Follow(player, unit => !unit.IsStructure && !unit.IsIllusion && unit != hero && unit != hero.Pet);

var cluster = Screen.Add(new MinimapCluster { Anchor = FramePoint.Right }, this, shownTo: player);
cluster.Follow(player);                         // their minimap in a border, with their gold, lumber and food
```

- `StatusBar` is a `Backing`, a `Bar`, an `OverlayBar` and a `Label` over both. A texture the map gives one of them,
  before or after `Follow`, is kept: following life, then mana, or another `Theme` changes only a piece still in the
  theme's texture. `Follow(unit, Vital.Life)`, `Vital.Mana`
  or `Vital.Experience` follows a unit, read 20 times a second on one timer for every part, and drawn again only when it
  changed; a dead or gone unit reads 0 (out of its most while it is dead, for mana and experience too), and `null` empties
  the bar. `Text` is `BarText.Values` (`123 / 450`, life
  rounded up as the game shows it), `Percent` or `None`.
- `Follow(unit, stat, outOf)` makes the bar any stat out of another stat or a number, as `bar.Follow(hero, Energy,
  MaxEnergy)`; the text works as for life. It is drawn again at once when either stat changes on that unit, not by the
  20-a-second poll, which only looks for the unit going: a removed unit reads 0 at once, though a removal changes no
  stat. Following something else, or `null`, drops the old following.
- `Overlay(stat)` draws a second layer over the bar for another stat of the followed unit, as a share of the bar's own
  most and never wider than the bar: `frame.Life.Overlay(Stat.Barrier)` fills a quarter of a life bar of 800 for a
  barrier of 200. `Overlay(null)` takes it off. `OverlayBar` is the layer's frame, in the theme's `OverlayBar` texture at
  `OverlayAlpha`, which a map may restyle.
- `Vital.Experience` is a hero's progress to its next level: the fill is `Hero.LevelProgress` and the `Values` text its
  experience past its level's out of what the next level needs (`300 / 600`); at the top level the last step shows
  full, and a unit that is no hero shows an empty bar.
- `StatList` is rows of a stat's name and value for one unit: `list.Show(hero, Stat.Armor, Stat.CritChance)`. A whole
  stat shows whole, another with at most one decimal, a large number as its digits (`300000000`), and a row is drawn
  again when its stat changes. A row's tooltip
  lists the base, then each modifier that counts (`+5`, `+20%`, `x1.5`, `+10 after` for a late flat) with what holds it,
  then those a stacking rule leaves out under "Left out:", drawn again when any modifier's numbers change, also one
  that is left out. A modifier is named by its holder: an item's carry by its
  item's class, a buff or a component by its class. `Show(null)` or no stats empties it.
- `UnitFrame` has `Portrait`, `NameLabel`, `LevelLabel`, `Life`, `Mana`, `Buffs` (a `BuffRow` below the frame), `Stats`
  (a `StatList` below the buffs, empty until the map calls `frame.Stats.Show(...)`, and emptied when the frame shows
  another unit) and `Art`, an empty image over the bars and under the texts for a map's own frame art. It is hidden
  until `Show(unit)`, and `Show(null)` hides it again. The portrait is the unit's icon, each machine its own as the graphics mode can give
  another, so its `Texture` reads empty; the name is each machine's own, as `ShowNameOf` gives it. To put the game's
  moving portrait in it, `player.GameUi().Portrait.Fill(frame.Portrait)`.
- `RoundPortrait = true` draws the icon's round copy, for a ring around it. The build makes the copies a `.looks.csv`
  asks for, and one row asks for every icon the object data names ([Assets](#assets)); an icon with no copy stays square.
- `Clickable = true` makes a click anywhere on the frame select its unit alone, for the player who clicked. The click
  lies over the frame's pieces, and not over the buffs and stats below it.
- A map's own class of `UnitFrame` overrides `OnShown(Unit shownUnit)`, which runs each time the frame has shown a unit,
  once its pieces show it, whoever called `Show`; `Show(null)` runs none. A list's entry can be shown the same unit again.

  ```csharp
  public sealed class HeroCard : UnitFrame
  {
      public HeroCard() => RoundPortrait = true;

      protected override void OnShown(Unit shownUnit) => Art.Texture = shownUnit is Hero ? Looks.Wow.Elite : Looks.Wow.Plain;
  }
  ```

- `PetFrame.Follow(unit)` shows the unit's `Pet` ([Pets](#pets)) and the next one when it changes, read 20 times a
  second, and hides while there is none. It is a `UnitFrame` laid out by `Compact()` and `Clickable`, which a map may
  change. `Follow(null)` follows no one, and `Followed` reads the unit.
- `ActionButton` is an icon button with `Hotkey` (the key's text in the top right corner; it only shows the key, see
  below), `Count` (a number in the bottom right, `null` for none) and `Cooldown(seconds)`, which darkens the icon and
  uncovers it clockwise from the top until the time is up; `Cooldown(0)` ends it and `CooldownLeft` reads what is left.
  `Selected` shows a frame of four edges round the button, in `Theme.Selected` (the game's yellow team colour unless
  set), for the chosen one of a row; it is only a look, the map's click handler sets it. The button still takes clicks
  while it cools. The sweep is 64 dark images the build writes into a map that uses the
  kit: the game's own sweep model, put in a frame, draws at a size of its own, dark blue, with a second sweep standing
  under it (seen 11-14).
- `GameButton` (since 0.37.0) is Kit's look laid over one of the game's own command or item buttons, which keep casting, targeting and
  their own cooldown: an `ActionButton` cannot be one, as it is a button of the map's own. Add it to the screen, size it
  (0.04 square unless set), and `Follow(player, place)` puts the player's game command button of that place on it with
  `GamePiece.Fill` (0 to 11 on the card, from the top left, four to a row) or `FollowItem(player, slot)` the item
  button of that slot (0 to 5). A second `Follow` is refused: a game button cannot be taken off a frame it fills. What
  Kit draws over the game's button takes no click, so the click reaches it: the sweep, `Hotkey`, `Count` and `Selected`
  as on an `ActionButton`. The sweep follows the cooldown of the first selected unit's ability that sits on that place
  (`Ability.ButtonRow` times four plus `ButtonColumn`) as a share of the full cooldown when it was first seen running, or
  the longest left seen; an item button shows the charges of the item in that slot of that unit while it has any, else
  the `Count` the map set. The selection is read 20 times a second and when it changes. The game's own sweep, hotkey
  letter and charges are not taken off its button, so they show under Kit's. Seen 12-11: a shown command button has a
  child of 0.015625 square (two on some), an item button with charges two; a cooldown starting adds two children of size
  0, hidden; a child the map hides reads hidden 2 s later, and the game shows it again when the unit is selected again.
  Not checked in the game: whether Kit's frames draw over the game's button, which child is the sweep, the hotkey or the
  charges, which unit's card the game shows with several selected (the first selected unit is used), the cooldown of
  an item, and the hotkey, which the map gives.
- A key that presses an action button is the map's, from `Moonwell.Input`:

  ```csharp
  public sealed class ActionKeys : PlayerComponent, IKeyWatch
  {
      public void OnKeyPressed(Keyboard keyboard, Key key)
      {
          if (key == Key.Q) { CastFireball(Player); }
      }
  }
  ```

- `CastBar.Follow(unit)` shows the unit's casts as the game runs them, from each spell's effect: a casting time
  (`cast.CastSeconds`, as Flame Strike's) fills the bar, and a channel (`cast.ChannelSeconds`, a spell based on
  Channel) drains it; a spell with both shows its casting time, and an instant spell shows nothing. The game's own
  channels have no channel time to drain: Blizzard fills over its casting time (1 s) and stays full until it ends. The spell's name and icon are the game's, each machine its own, as the
  name is in each player's language (`label.ShowNameOf(ability)` shows it; reading it yourself is MW0002 outside
  `Local.For`), so `Label.Text` reads empty. The bar then waits, full or empty, for the spell's end: one that ran to its
  end hides it, and one stopped early, by a stun, an order, a death or the unit's next cast, shows `Interrupted`.
  `Follow(null)` follows none, and following another unit hides a followed cast on the bar. `Followed` reads the unit.
- The map can drive it too: `Start(name, seconds, icon)` shows it and fills it over the seconds, then hides it;
  `Channel(name, seconds, icon)` starts it full and drains it the same way; `Stop()` hides it at once with no
  interrupted look; `Interrupt()` fills it in the theme's `Interrupted` texture, says `InterruptedText` and fades it
  out over half a second. A `Start` or `Channel` replaces a cast running or fading, a followed one too, until the
  unit's next cast. `Casting` reads whether a cast or channel is on the bar, `Channeling` whether it drains. Its bar
  starts at the icon's edge and runs to inside the theme's `Hud` border, or, in a theme with none (`Hud = ""`), across
  the rest.
- `BuffRow.Show(unit)` shows the unit's buffs that have an icon, in the order they came on, with the seconds left under
  each (`2m` from a minute on, nothing for a buff with no expiry). `Show(unit, harmful: true)` shows only the buffs
  marked `IsHarmful` (crowd control reads harmful too) and `harmful: false` only the others, for a row of buffs and
  one of debuffs. The icon is the buff class's `HudIcon`, set in its
  constructor; with none, a declared buff class shows its object data's `Icon`, which the build writes into the map, as
  the game gives no buff's icon while it runs. A buff with neither is left out, and so are the game's own buffs that
  have no Moonwell class. Eight to a line unless `Columns` says otherwise.

  ```csharp
  public sealed class Burning : Buff
  {
      public Burning()
      {
          Duration = 6f;
          HudIcon = @"ReplaceableTextures\CommandButtons\BTNImmolationOn.blp";
      }
  }
  ```

- `SelectionList.Follow(player)` shows one small `UnitFrame` (icon, name, life and mana) for each unit the player has
  selected, up to 24, in the order selected, one column down unless `Columns` is set. It changes with
  `OnSelectionChanged` and drops a unit that dies or goes at once. It is as high as the entries showing, so it is best
  placed by its top (`Anchor = FramePoint.TopLeft`). A click on an entry selects that unit alone, for the player who
  clicked; frames do not see Shift, so there is no Shift-click. `Entry = () => new PartyFrame()` makes a
  map's own `UnitFrame` class for each, set before `Follow`; `Compact()` lays a unit frame out as Kit's own entries are
  (icon, name and two thin bars, 0.14 by 0.036), for an entry that adds a backing or textures to the default. Kit's own
  entries take the list's `Theme`, the one of the moment the list was made. The game's active subgroup (Tab) is not shown: no native
  reads it.
- `UnitList` shows units whether selected or not, as a party's frames, with `SelectionList`'s entries, click, `Entry`,
  `Theme` and `Columns`, and at most `Most` of them (24 unless set).
  - `Follow(player, filter)` shows the player's living units the filter takes. They are read four times a second, so a
    new unit, or one the filter now takes, shows within a quarter second, after those there, which keep their places.
    One that dies leaves at once. The filter runs on every machine, so it may not read this machine's own state.
  - `Follow(units)` shows a list the map keeps (a `List<Unit>` or `List<Hero>`), in its order, read 20 times a second:
    add to it and remove from it. A dead unit stays, with no life, until the map takes it out, as a hero waiting to be
    revived; one that has left the game is not shown. `Follow(null)` empties it.
- `MinimapCluster.Follow(player)` puts the player's own minimap on `MapArea`, scaled to fit, draws a border over it and
  shows the player's gold, lumber and food below (`GoldLabel`, `LumberLabel` and `FoodLabel`, each with an icon), read
  20 times a second. Add it for that player only (`shownTo`). While it follows a player, the minimap shows and hides
  with it, also while the HUD is hidden (`player.GameUi().Visible = false`), and it sets the minimap's `Visible`
  itself, so hide the cluster instead. `Follow(null)` empties the texts, and the minimap stays where it is, as it
  does once the cluster ends. To size the minimap, size `MapArea`: the minimap keeps its shape and fits inside it
  within a second.
  - The border is the theme's `MinimapBorder`, a square one the build writes into a map that uses the kit, or the
    cluster's own `BorderTexture`. It reaches a little past the minimap's sides, so a map's own texture must be clear
    where the map shows, and the minimap takes clicks there as usual (seen). It draws whole at the window's sides too,
    in a 4:3, a 16:9 and a wider window (seen in classic graphics). After a cinematic with a letterbox it shows again once
    the HUD has faded back in, as every frame over the minimap does.
  - The game cannot cut the whole minimap round. `Natives.BlzChangeMinimapTerrainTex` with a picture that is clear
    outside a circle cuts only the ground: unit dots, icons and pings still draw in the corners, and the fog of war
    fills them (seen). A border texture of a ring with solid corners round a clear circle makes it look round, and
    hides the ground, dots, icons and fog in the corners; a ping's ring can still show past it (seen).

## Boards and dialogs

A multiboard is the game's table in the top right; a leaderboard its list of names and numbers there; a dialog its
popup of buttons. As with effects, each is in a scope, which ends it when it ends.

```csharp
var board = Board.Create("Kills", Player.Users, this);                  // a row for each player
board.Column("Player", p => p.ColoredName);
board.Column("Kills", p => kills[p].ToString(), width: 0.03f);
Every(0.5f, board.Refresh);                                              // read the rows again

var info = Board.Create("Round 3", columns: 2, rows: 2, this, shownTo: player);  // cells by hand
info[0, 0].Text = "Wave";
info[0, 1].Text = "3 of 10";
info[1, 0].Icon = @"ReplaceableTextures\CommandButtons\BTNFootman.blp";

var top = Leaderboard.Create("Team gold", teams, this);
top.Label(t => t.Name).Value(t => gold[t]);                              // sorted, highest first
Every(1f, top.Refresh);

var mode = Dialog.Create("Pick a mode", this);
mode.AddButton("Easy", who => votes[who] = Mode.Easy, hotkey: 'E');
mode.AddButton("Hard", who => votes[who] = Mode.Hard, hotkey: 'H');
mode.ShowTo(Player.Users);

var timer = After(30f, () => Start(MostVoted(votes)));                    // the map's timer
TimerWindow.Show("Mode selection", timer, this);                         // the game's timer window, counting it down
```

- `Board.Create(title, rows, scope)` makes a row for each of the rows, any list (players, teams, heroes), and
  `Column(name, row => text)` a column, with `width:` (`Board.DefaultWidth`, 0.06, unless given) and `icon: row => path`.
  When any column has a name, the first row is the names, in the game's gold. `Refresh()` reads the rows again and
  writes only the cells that changed; it runs by itself in the instant after `Create`, so the columns added on the next
  lines show, and after that when the map calls it, as in `Every` above.
- `Board.Create(title, columns, rows, scope)` makes a board of empty cells. `board[row, column]`, from 0, has `Text`,
  `Icon` (none unless set), `Color` (white unless set) and `Width`; `Title`, `Rows` and `Columns` are read and set. A cell
  outside the board is reported. A cell kept past a change of `Rows` or `Columns` that took its place away is not the
  board's any more: writing to it shows nothing, even once the board grows again (a development build reports it), so
  read `board[row, column]` again after a resize. Colour codes work in a text.
- A player sees one multiboard, the newest shown to them; when it ends, or is set `Visible = false`, the one before
  shows again, and set `Visible` again it is the newest (seen). A board hides while the game's tooltip for a button
  shows, as it would cover it and no frame change puts it under (seen): `HidesForTooltips = false` keeps it.
- `Leaderboard.Create(title, rows, scope)` makes a leaderboard, `Label(row => text)` (a player's name unless given) and
  `Value(row => number)` its rows, sorted highest first, and `Refresh()` reads them again, as a board's does. The game
  keys each row to a player slot, and two rows on one slot crash it (seen), so Moonwell gives row 1 slot 1, row 2 slot 2,
  and a leaderboard shows at most `Leaderboard.MaxRows`, 24: the rest are left out and reported. A player sees one
  leaderboard, the newest shown to them, as with multiboards, and a leaderboard shows beside a multiboard (seen).
- `shownTo: player` makes a board or leaderboard for that player: it is made on every machine and shown on theirs
  (seen in single player; with two players it is not checked yet).
- `Dialog.Create(message, scope)` makes a dialog and `AddButton(text, who => ..., hotkey: 'E')` a button: its action
  runs with the clicking player, as a synced event, so it may change the game, and the click closes the dialog for that
  player. `ShowTo` takes a player or a list of them; `IsShownTo(player)` reads whether it is on their screen now.
- A player sees one dialog at a time: one shown while another is up waits, and shows once that one is answered or
  ended. A dialog shown from a button's action waits behind those waiting already. `End()` takes it off every screen.
- In single player a dialog pauses the game while it shows (seen), so a timer that waits for the answers waits too.
  14 buttons fit on the screen (seen); a development build reports more than `Dialog.MaxButtons`.
- `TimerWindow.Show(title, timer, scope)` puts the game's timer window (top right) on a Moonwell `Timer`, which the
  game's own window cannot read: the window counts on a timer of its own and is set again to the timer's `Remaining`
  when it is off by more than 0.05 s, checked every 0.25 s, so it follows a repeating timer into its next interval. It
  ends with its scope, and by itself once its timer has ended. `Title`, `TitleColor` and `TimeColor` (white unless
  set) and `Visible` are read and set; `shownTo: player` shows it on that player's machine only. Several windows stand
  in one row at the top right, the first made at the right end and each new one to the left of the last, without
  overlapping; when one ends, those made after it move right to close the gap, and a new one goes at the left end
  (seen, three and four windows). When the one at the right end goes, the game would leave space there, so Moonwell ends
  the others' game windows and makes them anew in their order (their `Handle` changes). Hiding a window ends the game's
  window, so those made after it close the gap; showing
  it again makes a new game window at the left end of the row, with the same title, colours and time left, so the
  windows do not overlap (`Handle` is null while hidden).
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting, making and
  showing are not. `Handle` on each is the game's, for anything Moonwell does not do.

A vote is a dialog, a map and a timer:

```csharp
var votes = new OrderedMap<Player, Mode>();
var mode = Dialog.Create("Pick a mode", this);
mode.AddButton("Easy", who => votes[who] = Mode.Easy);
mode.AddButton("Hard", who => votes[who] = Mode.Hard);
mode.ShowTo(Player.Users);
After(15f, () =>
{
    mode.End();
    Start(MostVoted(votes)); // the map's own
});
```

## Colours and text

`Color` is a colour as the game takes it, each part 0 to 255: `new Color(255, 204, 0)`, `Color.FromHtml("#ffcc00")`,
the named ones (`Color.Red`, and `Color.TooltipGold` for the game's own gold) and `Color.Of(PlayerColor.Blue)`. `Lerp`,
`Darkened`, `Lightened`, `Inverted` and `Color.FromHsv` make one from another, as in Godot. `unit.Tint(color)` takes
one too.

`"Gold".Colored(Color.TooltipGold)` colours text, and `player.ColoredName` is a player's name in their colour. Letter by
letter: `Rainbow()` (a shift turns it round), `Gradient(a, b)` through two colours or more, `Alternate(a, b)` and
`Confetti()`; `Highlight("Stun", Color.Red)` colours a word wherever it appears.
`"Victory".Sweep(Color.Gold, Color.White, time)` draws a band of white in gold where it is at that time, moving 20
letters a second; `SweepShape.Wide`, `Sharp`, `Comet` and `Repeating` (a new band every second) change its shape. A
screen line shows 1,023 characters, and a colour code takes 10: `Rainbow` and `Gradient` share codes on a long text to
keep within them, while `Alternate` and `Confetti` fit about 90 letters. The game shows no alpha in text, and `|r` goes
back to white, not to an outer colour. `Text.Clock(125f)` writes "2:05", and `Text.TimeOfDay(6.5f)` "06:30".

`Text.ToInt("12abc")` and `Text.ToReal("1.5")` read a number from typed text as the game's `S2I` and `S2R` do, and
give the same in a test: digits up to the first other character, 0 when there are none (also for `null`). `ToInt`
skips spaces, takes one sign, and holds at the integers' ends (`"99999999999"` is 2147483647), where `int.Parse`
throws; `"0x10"` is 0 and `"1.9"` is 1. `ToReal` skips no space (`" 1.5"` is 0), reads no exponent (`"1e3"` is 1) and
reads the digits in the game's floats, cut toward zero, so compare it with a margin, not with `==`. Only the first nine
digits count (from the first one that is not 0): later digits before the point add a factor of ten each, and later
digits after it are not read.

A label or floating text moves its colours by itself with an `Effect`: `TextEffect.Rainbow()` turns the rainbow, its
colours flowing along the text, once round in 2 s unless `seconds:` is set, and `TextEffect.Sweep(main, sweep, shape)`
passes a band again and again, 20 letters a second unless `speed:` is set.

```csharp
var title = Screen.Add(new Label { Text = "Victory" }, this);
title.Effect = TextEffect.Rainbow();                                        // turns by itself
var sign = FloatingText.Create("Shop", x, y, this);
sign.Effect = TextEffect.Sweep(Color.TooltipGold, Color.White, SweepShape.Comet, speed: 10f);
title.Effect = null;                                                        // stands still again
```

Moonwell redraws every moving text 32 times a second on one timer, counting from when the effect is set, until the
`Effect` is set to null or the text ends. `Text` reads the words as set, and a new `Text` keeps the effect; `Color` is
not drawn while it runs (a floating text's alpha and fade are). A label's `ShowLocal` and `ShowNameOf` text take it too.
A redraw is mostly the colouring in Lua: about 0.1 ms for 13 letters and 0.2 to 0.4 ms for 53 (seen), so each moving
text of 13 letters takes about 3 ms of every game second, and one of 53 about 11.

## Random numbers

`Game.Random` draws from the game's own random generator, the one every machine shares: `Game.Random.Int(1, 6)` (both
ends included), `Real(0f, 1f)`, `Chance(0.25f)` (true one time in four), `Angle()` in degrees, `Pick(list)` and
`Shuffle(list)`. `Real` draws through `GetRandomInt`; `Game.Random.NativeReal(low, high)` draws through the game's `GetRandomReal` instead, for a port that must replay the game's own real draws (on a `new Dice(seed)` it is `Real`). `Pick(list)` draws once (`Int(0, list.Count - 1)`), unlike Blizzard's `ForcePickRandomPlayer`, which draws once per force member and consumes more RNG calls on the same seed. `new Dice(seed)` is a generator of its own with the same methods: the same seed gives the same numbers
in every game and in .NET tests, for a level built from a seed. Neither may be used inside `Local.For`, where only one
machine would draw (MW0001), and `new Random()` without a seed is refused everywhere (MW0038).

```csharp
var spawn = Game.Random.Pick(spawnPoints);
if (Game.Random.Chance(0.1f)) Game.Print("A rare creep appears.");

var level = new Dice(seed: 1234);
var rooms = level.Int(5, 9);
```

## Players

`Player.One` to `Player.TwentyFour` are the player slots, as the lobby numbers them; `Player.Get(slot)` takes the
slot from 0, so `Player.Get(0)` is `Player.One`. A slot is not a colour: a map can recolour its players. `Player.Red`
to `Player.Peanut` are whoever in the game has that colour, and `Player.ByColor(color)` the same for a colour in a
variable: the first in slot order, or null when nobody in the game has it, so check before using one.
`Player.NeutralAggressive`, `NeutralPassive`, `NeutralVictim` and `NeutralExtra` are the neutral players, and
`StartX` and `StartY` a player's start location.

`player.Print("Kills: 3")` shows a line to one player and `Game.Print("Wave 2")` to everyone; both take a time on
screen, `seconds: 10f`. The game's own kinds of message have their sounds: `player.Hint("Press F to open the shop")`
and `player.Warning("The boss wakes")` show as the game's hints and warnings, and `player.Error("Not enough mana.")`
like its errors: the same letters and colour, with the error sound, one line above the game's own error line (as low
as a message goes), and kept in the message log (F12). It is not allowed inside `Local.For`, as the sound is made on
every machine. `player.ClearMessages()` clears the player's screen. A team has `Print`, `Hint`, `Warning`, `Error` and
`ClearMessages` too, for each of its players. `Game.Log("wave 2 started")` writes a line to the log file instead (under The build). `Package.Version` is the version of Moonwell the map is built with. `Gold`, `Lumber`, `FoodUsed`, `FoodCap`, `FoodCapCeiling`, `GoldGathered`, `LumberGathered`,
`GoldUpkeepRate` and `LumberUpkeepRate` are the player's own: `player.Gold += 25`. `HeroTokens` (the free heroes an
altar still gives) and `MaxHeroes` (how many heroes the player may have, `Player.NoLimit` unless set) are read and set
too.

`player.GoldSpent` and `player.LumberSpent` are what the player spent in the game, for a run's stats or an AI that
weighs them against `GoldGathered` and `LumberGathered`; they are only read. A map pays for them only when its code
names one of them: then the build has the game tell every change of each player's gold and lumber from the start, and
every unit order, unit death, construction start and cancel, and a map that names neither has none of that. How they
count:

- The game tells each change of a player's gold and lumber but not why, so every fall counts: buildings (paid when the
  build is ordered, before the builder walks there), training (a queued unit too), research, upgrades, a hero's
  revival, hired units, bought items, and repairs, also a second builder's. A fall made by setting `player.Gold` or
  `player.Lumber` does not count. One made by the natives or `AdjustPlayerStateBJ` does, and gold sent to an ally would
  too.
- Refunds are taken off: those of a cancelled building, upgrade, training, research or altar revival, and those of the
  training, research or revival in a building that dies. The game gives no reason for these rises either: Moonwell
  takes a rise for a refund when it comes in the same instant as a cancel event of the player's, or before the death of
  one of its buildings in the same instant. Until that instant ends a total may still hold what was refunded, and a
  bounty or other income that comes then may be taken for one. What workers gather is not.
- A build that never starts is refunded in full, with no event: its builder is stopped, sent elsewhere, given another
  build, killed or removed, or its site is taken. So Moonwell remembers what each build order cost until construction
  starts, and takes a rise of exactly that gold, then exactly that lumber, for its refund. It forgets the cost within
  0.25 seconds once the builder is dead, removed or another player's, or its player has left. Income of exactly the same
  amounts in between is taken for the refund, and the real one is then missed. A refund names no builder, so it takes
  the oldest build of its cost; but the game gives the builder's own event right after the refund, in the same instant
  (its stop, move or pause order, the stop it gets when given to another player, or its death), and when that event
  names the builder of another waiting build of the same cost, that build is the one refunded and the oldest waits
  again. A builder that is removed gives no event: then the oldest stays taken, and if that was another builder's, its
  own refund is missed. Of two refunds of one cost that come before their builders' events, only the second is
  matched to its builder. A player that cannot pay for
  a build and spends in the same instant may have that spending taken for the build's cost.
- A cancel event claims its own refund, so a cancelled unit's, research's or revive's refund (which comes after the
  event) or a building's or upgrade's (which comes before it) that is exactly the cost of a build that never started
  leaves that build waiting, and the build's own refund is found. A hero trained with a token costs no gold and its
  cancel gives the token back, so a rise of the player's hero tokens is that cancel's refund, before the event or
  after it, and a build's refund in the same instant is the build's. Of two builds with the same cost that wait, a
  refund takes the oldest off. The refunds of the queued units and research of a building that dies (no cancel event
  follows) come before its death: a build they took off the list is put back when the death comes, and so is a build
  whose own refund came in the instant of any building's death. What is still missed: a token's rise that comes after
  a build's refund in the instant of the cancel, which leaves that build waiting.
- Refunds with no such event are not taken off: those of a building that is removed or changes owner with something in
  its queue, and of a hero that `hero.Revive` revives while an altar does.
- Other income takes nothing off: items sold back, gold and lumber items, bounties, Pillage and Unsummon. Upkeep is no
  spending: the gold it takes never reaches the player, and `GoldGathered` leaves it out too.
- Each total starts at 0 as the map loads, and never goes below 0.
- The totals are not checked in the game for upkeep, Pillage, items from the player's own Arcane Vault, a second builder
  helping, `hero.Revive` while an altar revives the hero, gold sent to an ally, builds queued with Shift, builds ordered
  on a target instead of a place, a builder that changes owner or whose player leaves, buildings killed in combat (the
  check killed them by code), buildings killed with a hero in training or several kinds of work queued, other income
  that matches a refund or comes in the same instant as one, or Reforged graphics.

`player.Units` is a new list at each read of the player's living units, in the game's order: hidden ones too (inside a
transport), Moonwell's dummies left out. It takes in a unit Moonwell has not met yet, so it is not for `Local.For`.
`Unit.InRange(x, y, radius)` is the units near a place, in core with no package: it asks the game (the game's
`GroupEnumUnitsInRange`) at each call, so it is always current, and takes in a unit Moonwell has not met, as `Unit.Of`
does (not for `Local.For`). `Unit.InRange(x, y, radius, list)` fills a list you keep, cleared first, and gives the count;
both take a last argument, a filter, `u => u.IsAlive && player.IsEnemy(u.Owner)`. A unit counts by its origin, not its
size (`IsUnitInRangeXY` is the one that adds the size). Corpses that are not yet gone are in it, so filter with
`IsAlive`; a unit inside a transport, a Locust dummy and a unit hidden with `ShowUnit` are not (seen 12-04). Use it for a one-off query or a few at long intervals
(a cast, a click, a timer that ticks each second), and for a map that uses no `Find` or `Interact`. Use `Find.InRange<Unit>`
(Interactions package) for many reads a tick, for a Vector2 or other shapes (`InRect`, `InPolygon`, `Closest`), and
where every unit is tracked anyway; it keeps living, shown units in a grid and gives them in the grid's order, and the
first ask takes in every unit of the game. `player.Units` lists one player's units instead.
`player.Sees(unit)` says whether the player sees the unit now, so that its units may target it: no fog, black mask or
invisibility hides it from the player.

`viewer.ShowChat(from, line, channel)` shows the viewer a chat line as if the player `from` had sent it, with that
player's name and colour and the channel's tag (`ChatChannel.All`, `Allies`, `Observers` or `Private`, `All` unless
given), through the game's `BlzDisplayChatMessage`. The line is the text as given. It shows on the viewer's machine only,
reaches no chat listener and changes nothing in the game, so it is safe anywhere, as `Print` is; `Print` shows no sender.

`Player.Playing` is every player in the game, people and computers, and `Player.Users` the people:
`foreach (var player in Player.Users)`. `player.SlotState` is `Empty`, `Playing` or `Left`, and `player.Controller`
says who plays it. `OnLeave(Player leavingPlayer)` runs on the game's components, then the leaving player's.

`Name` and `Color` are read and set, and `Race` read; setting `Color` also recolours the player's units. `Team` is the
player's team: the map's own (under The map's settings), or, in a map without `Slots`, one named after the game's team
number ("Team 1"). `player.Team == Arena.West` compares, and `team.Players` is the team's players in the game. Setting
`Team` moves the player: it becomes an ally of the new team's players, with the team's shared vision and control, and an
enemy of the old team's, both ways. A team no slot names is refused. `player.SetTeamNumber(number)` is the game's own
`SetPlayerTeam`: it changes the number and no alliance (seen 11-06), for a map that sets its alliances itself.
`player.SetController(controller)` is `SetPlayerController`: only the controller changes, and what the game does with a slot
that was a person's or an empty one is not checked in the game. A neutral end of the game for one player is `player.Draw()`,
and for everyone `Game.Draw()`.

**Victory and defeat.** `player.Win()` and `player.Lose("Your hero has fallen.")` take one player out, as World Editor's
Victory and Defeat do, and the others play on. A person sees the victory or defeat box, which pauses a single-player
game. The victory box's Continue ends their game with the score screen: `Win(scores: false)` leaves the scores out, and
`Win(dialog: false)` ends it at once. The defeat box shows the message, or the game's own words without one, and offers
Restart in single player. A loser's slot turns `Left` and a winner's stays `Playing`; the units of both stay, and
neither runs `OnLeave`, which is for a player who quits. `Game.Over(Arena.West)` ends the game: the team's players in
the game win and everyone else in it loses, the losers first; `Game.Over(player)` has one winner. A player who has won
or lost already is left as they are, and a second `Win` or `Lose`, or one for a player not in the game, is refused.
A slot the map seats a computer in without a player is played by the map and takes a result as any player does (its
victory or defeat event fires, and the person sees "was victorious" or "was defeated", seen 12-04); a slot nobody plays
is refused. `player.Draw()` ends one player's game as neither winner nor loser (as `RemovePlayerPreserveUnitsBJ` with a
neutral result does): the slot turns `Left`, the units stay, and `OnLeave` does not run. The person who drew sees a
"Game over." box with OK and the line that they left, and the game runs on behind it (seen 12-04). It is also the call to end one person's game and keep their units. `Game.Draw()` does it for everyone in
the game who has no result yet, and `player.HasDrawn` reads it. In a game with one person the victory and defeat boxes
pause the game, as the game's own do. `Game.PauseOnResult = false` has the game's functions act as in a game of several
people, so the "was victorious" or "was defeated" line shows too, but it does not stop that pause: a shown dialog pauses a
single-player game (seen 11-07), and the result boxes are dialogs, so the person's own box still stops it (seen 12-04). The person's
own `Lose` box is unseen with `PauseOnResult = false`, and is expected to stop the game the same way. To keep the game
running, let the map show its own result with frames and call `Win` later; `Win(dialog: false)` shows no box but ends
the person's game at once. `player.Draw()` keeps the game running behind its box.
`player.HasWon` and `player.HasLost` read the result a player took through Moonwell; the game has no read of a result,
so a victory it gives by itself is not seen. The game and the players are not scopes to end: `Game.Instance.End()` is
refused.

`Command("zoom", (player, rest) => ...)` on a scope hears a chat command: a line a person types that starts with `-zoom`,
in any case. `rest` is what follows, trimmed, so `-zoom 2000` gives `"2000"`. It runs on every machine, as chat reaches
them all, and ends with its scope, or when the `ChatCommand` it gives back ends. A chat line holds 127 characters. A
name that is empty, holds a space or starts with the dash is reported and refused in every build, and a development
build notes `debug`, `step`, `speed` and `stats`, the debug mode's own commands, since both would run there. The note is
one plain line, shown once ("Moonwell: -help is the map's command; the debug -help steps aside in this development build"),
not a failure: the map's command runs and the debug one steps aside (since 0.38.0; before it the line was a red failure).

A command hears the whole word after the dash. `Command("rr", (player, rest) => ..., new CommandOptions { Prefix = true })`
hears every word that starts with its name: `-rr`, `-rr1` and `-rr 5` give `rest` as `""`, `"1"` and `"5"`, and
`-pg3` for `Command("pg", ..., prefix)` gives `"3"`. The name still matches in any case, and `rest` is what follows the
name, trimmed, in the case typed, so a word that holds its own arguments (`-ud1-ur-na-it7`) arrives whole after the name.

`new CommandOptions { Exact = true }` makes a command keep what was typed, for a map that cuts the line as an older
script did. The name still matches in any case (`Command("zoom", ..., exact)` hears `-zoom` and `-ZOOM`), and
`rest` is everything after the name, untrimmed: `-zoom  2000` gives `"  2000"`, `-zoom 2000` gives
`" 2000"` (the space is kept) and `-zoom` gives `""`. It combines with `Prefix`: `Command("rr", ..., exact + prefix)` hears
`-rr`, `-rr1` and `-rr 5` and `-RR1`, giving `""`, `"1"`, `" 5"` and `"1"`. Without `Exact` the rest is trimmed, so `-ZOOM 2000` and
`-zoom  2000` both give `"2000"`. The name matches in any case either way, as the game's own chat event minds no case:
a script's event for `-Abc` with an exact match heard `-abc`, and one for `-abc` without heard `-ABC rest` and
`xx-abcxx` (seen 12-04).

`Chat((player, text) => ...)` on a scope reacts to every chat line, a command or plain text, from any person, on every
machine, and ends with its scope or when the `ChatListener` it gives back ends. `text` is the line as the game gives it,
untrimmed. A line that starts with a dash reaches both kinds: the commands run first, the oldest first, then the chat
listeners, the oldest first; plain text reaches only the listeners. A handler made during a line hears from the next
line, and one that throws is reported while the rest still run. The game tells nothing of whether a line went to allies
or to all, so the listener gets no such flag: a line sent with Shift+Enter fires the same chat event (seen 12-04). The game's own chat box, its typed text and Enter, is
`player.GameUi().ChatBox` ([Frames](#frames)).
In the simulation, `world.Chat(player, text)` sends a line of either kind. The first command or chat reaction listens in all 24 slots, seated or not, so a slot seated later is heard in the simulation as in the game.

`a.MakeAllies(b)` and `a.MakeEnemies(b)` go both ways and replace what the two gave each other: `MakeEnemies` leaves
nothing between them, and `a.MakeAllies(b, sharedVision: true)` lets each see what the other sees. `a.ShowVisionTo(b)`
lets `b` see what `a` sees, `a.HideVisionFrom(b)` stops it and `a.ShowsVisionTo(b)` reads it: these go one way and leave
the alliance as it is. `a.ShareControlWith(b)` lets `b` control `a`'s units and buildings (it gives shared control and
advanced control), `a.StopSharingControlWith(b)` ends both and `a.SharesControlWith(b)` reads whether both are given;
they go one way and leave the alliance as it is. For anything finer, `a.SetAlliance(b, Alliance.Allied | Alliance.SharedControl)` sets what `a`
gives `b`, one way as the game keeps it, and `a.AllianceWith(b)`, `a.IsAlly(b)` and `a.IsEnemy(b)` read it.

`OnAllianceChanged(Player givingPlayer, Player receivingPlayer, Alliance before)` runs on the game's components, then
the giving player's, then the receiving player's, inside the change, once for each pair whose alliance changed, made by
code, a native or the game. `before` is what was given until then, and `givingPlayer.AllianceWith(receivingPlayer)` reads
what is given now. `MakeAllies` runs it once for each way that changed, and a team move for each pair it changes. A raw
native that sets the alliance one type at a time runs it once for each type.

**Selection.** `player.Select(unit)` selects only that unit for the player, as a click does; `AddToSelection(unit)`,
`Deselect(unit)` and `ClearSelection()` do the rest. `player.Selection` is the units the player has selected, in the
order selected, the same on every machine, so it is read anywhere, `Local.For` included:

```csharp
Command("kill", (player, rest) =>
{
    foreach (var unit in player.Selection)
    {
        unit.Kill();
    }
});

public sealed class Tavern : UnitComponent
{
    public override void OnSelected(Player selectingPlayer) => selectingPlayer.Print("Pick a hero.");
}
```

- `OnSelected(Player selectingPlayer)` and `OnDeselected(Player deselectingPlayer)` on a unit's class and its components,
  then `OnUnitSelected(Unit selectedUnit, Player selectingPlayer)` and `OnUnitDeselected` on the game's components and
  the selecting player's (whoever owns the unit), run as the game's events come. Inside them `Selection` already holds
  the unit, or no longer does.
- The events reach every machine a moment after a click or a `Select` (0.1 to 0.2 s in single player, the network's
  delay online), and `Selection` follows them, so it does not hold a unit in the instant `Select` is called.
- They run as the game fires them: a click on another unit, a drag or a control group deselects every unit, then
  selects the new ones, a unit already selected among them; a click on a selected unit selects it again; a double-click
  selects each unit of its type on screen.
- The game drops a unit from a selection with no event when it dies, is removed, hidden, gets Locust, or changes hands to
  a player who does not share control: `Selection` leaves it out and no `OnDeselected` runs, so what `OnSelected` set up
  is also undone in `OnDeath` or `OnLeave`. A unit hidden and shown again in one instant stays in `Selection`, though the
  game dropped it.
- `Select` and the rest change the selection on the player's own machine only, unit by unit, as the game takes it; they
  are changes, not for `Local.For`. A dead, hidden or Locust unit is not selected. Seen in single player; with two
  players it is not checked yet.
- `OnSelectionChanged(Player player)` on the game's components and that player's runs once when a player's selection
  has changed: after the instant's events are all in, so a drag over twelve units is one change, not 24, and only when
  the units or their order differ from the last time; read `player.Selection` inside. A unit the game drops with no
  event shows at the next change.
- A map listens for selections only when its code writes a selection reaction or reads `Selection`.

`LevelOf<T>()`, `SetLevel<T>(2)` and `AddLevel<T>()` take an upgrade class;
`SetMaxAllowed<T>(1)` a unit or upgrade class, where 0 forbids it and `Player.NoLimit` lifts a unit's limit; and
`SetAvailable<T>(false)` an ability class. For an object id known only from data (an imported unit), `MaxAllowed(id)` and `SetMaxAllowed(id, max)` take the raw id and work the same way; a negative maximum reads back as `Player.NoLimit`.

### Research

An upgrade class can run code for each level a player gains, and a building hears its own research:

```csharp
[ObjectId("R000")]
public sealed class SharpBlades : Human.Upgrades.IronForgedSwords
{
    public override void OnResearched(Player player, int level) => player.Print("Blades " + level);
}

[ObjectId("h000")]
public sealed class Smithy : Human.Units.Blacksmith
{
    public override void OnResearchStarted(Upgrade upgrade) { }
    public override void OnResearchCancelled(Upgrade upgrade) { }
    public override void OnResearchFinished(Upgrade upgrade) { }  // after the upgrade's OnResearched
}
```

- `OnResearched` runs on every machine, once per level, in order: when the game's research finishes, and inside
  `SetLevel` and `AddLevel` for each level they raise. Lowering a level runs nothing, nor does a level set with the
  natives. `AddLevel` stops at the top level (`MaxAllowed`).
- The building's three reactions run on it and on its components; `upgrade` is the upgrade class's object, or a plain
  `Upgrade` with its `TypeId` for an upgrade with no class.
- A requirement of the map's own ("needs 10 kills") is `SetMaxAllowed<T>`: 0 hides the button, the level count shows it.

### Construction, training and deliveries

A building hears its own construction, the units it trains and the gold and lumber workers bring to it, and the map's
components hear every construction and delivery:

```csharp
[ObjectId("h000")]
public sealed class Mill : Human.Units.LumberMill
{
    public override void OnConstructionStarted() { }
    public override void OnConstructionCancelled() { }  // the game removes it right after
    public override void OnConstructionFinished() { }
    public override void OnTrained(Unit trainedUnit) { }
    public override void OnDelivered(Unit worker, int gold, int lumber) => Owner.Print("+" + lumber);
}

public sealed class Tally : GameComponent
{
    public override void OnConstructionFinished(Unit building) { }
    public override void OnDelivered(Unit worker, Unit building, int gold, int lumber) { }
}
```

- Each runs on the building's class, then its components, then the game's components, then a player's: the building's
  owner's for a construction, the worker's player's for a delivery. `OnTrained(trainedUnit)` runs on the building and
  its components. The game's and the owner's components hear training with `OnTrainStarted(building, unitTypeId)`,
  `OnTrainCancelled(building, unitTypeId)` and `OnTrained(building, trainedUnit)`, for any building, with or without a
  class, after the building's own. The unit type of a start and a cancel is the type being trained; the unit comes
  into the game at the finish.
- A construction's start runs as the builder lays the building down, before the game's enter for it; Moonwell takes the
  building in first, so its `OnCreated` and the map's `OnUnitCreated` have run. A cancel runs after the building's
  death (its `OnDeath` and `OnUnitDied` come first), with the refund already given, and the game removes it at once.
  Upgrading a Town Hall to a Keep is no construction and runs none of the three; it has its own reactions (below).
- `OnTrained`'s unit has come into the game: its `OnCreated` and the map's `OnUnitCreated` have run.
- The game has no delivery event, so Moonwell reads one from two that come in the same instant: the player's gathered
  gold or lumber rises, then the game orders the worker back to its mine or tree. The building is the one the worker's
  way back went to (or that a player right-clicked it on), else the player's nearest building within 400. `gold` is the
  rise of the player's gathered gold, which upkeep may make less than the load. Gold or lumber that comes in with no
  trip (a wisp's lumber, an acolyte's or an entangled mine's gold) and gold set by code run none: read the player's
  `GoldGathered` and `LumberGathered` for those. A map with `OnDelivered` listens for every unit's orders.

### A building's upgrade

A building's own upgrade (a Town Hall to a Keep, a Keep to a Castle) runs three reactions on the building, its
components and the map's components, the same way a construction does:

```csharp
[ObjectId("h000")]
public sealed class Hall : Human.Units.TownHall
{
    public override void OnUpgradeStarted() { }
    public override void OnUpgradeCancelled() { }
    public override void OnUpgradeFinished(int previousTypeId) { }
}

public sealed class Tiers : GameComponent
{
    public override void OnUpgradeFinished(Unit building, int previousTypeId) { }
}
```

- Each runs on the building's class, then its components, then the game's components, then the building's owner's. The
  game's own start, cancel and finish events for an upgrade are what runs them. Research is a different thing and has
  its own reactions (above); a construction's reactions run for neither.
- The type id changes when the upgrade finishes, not when it starts, on the same unit. A start and a cancel see the old
  `TypeId`; the finish sees the new one, and `previousTypeId` is the type the building had before: the one it had at
  the start when Moonwell saw it, else the last one Moonwell had read, and 0 when it knows none (a building it first
  met at its finish).
- The unit keeps its object. A building that was a map's `Hall` is still that object, of that class with that class's
  components, fields and `Default`, after it is a Keep: no object of the map's class for the new type is made or
  swapped in, so `OnUpgradeFinished` runs on the class the building came in as. A class for the Keep's type is for
  buildings that are placed or built as Keeps. To know the new type, read `TypeId` or compare it with `previousTypeId`;
  a map that only reads `TypeId` each tick can use these instead.
- A building Moonwell does not hold yet is taken in at its upgrade, without the map's `OnUnitCreated` (it did not come
  into the game now).
- A building destroyed during its upgrade fires no cancel and no finish event, only its death, and in its death event
  and after it the building's type reads the upgrade's new type: a Town Hall killed mid-upgrade gave no refund and died
  as a Keep (seen 12-04). Moonwell runs none of the three for a building that dies mid-upgrade; its death runs
  `OnDeath` on the class it came in as, a `Hall`'s and not the Keep's class's, with `TypeId` already the new type and
  `Default` the first type's, and the map's `OnUnitDied` gets the same object (seen 12-04). Not seen in the game: what the
  game gives as the new type at the start, so the start has no new type to give.

### A unit's type changing

A unit whose type the game changes (Bear Form and back, Metamorphosis, Burrow, Stone Form, Robo-Goblin, a tech that
swaps a type such as the Berserker, a building's upgrade) runs a reaction on the same unit (since 0.43.0):

```csharp
public sealed class Druid : Unit
{
    public override void OnTypeChanged(int previousTypeId) { }
}

public sealed class Shapes : UnitComponent
{
    public override void OnTypeChanged(int previousTypeId) { }
}

public sealed class Forms : GameComponent
{
    public override void OnUnitTypeChanged(Unit unit, int previousTypeId) { }
}
```

- It runs on the unit's class, then its components, then the game's components, then the owner's (a player component
  hears it for its own player's units). The new type is `unit.TypeId`; the old one is the argument. It runs after the
  unit's per-type stat bases (`Stat.SetBase` and `SetBases` by type id) are the new type's, so `GetBase` reads the new
  row inside it.
- The unit keeps its object, its class, its components, its declared fields and its stats: no object of a class for the
  new type is made or swapped in, as for an upgrade ([A building's upgrade](#a-buildings-upgrade)).
- It runs once for each change. A building's upgrade finish runs `OnUpgradeFinished` on all of them first, then this.
  A change back (Bear Form ending) is a change of its own.
- A unit the game has removed reads type 0, which is no change: nothing runs. A skin change (`BlzSetUnitSkin`) and a
  cancelled upgrade change no type and run nothing (seen 12-12).
- When it runs: at once at the game's event where the type already reads the new one (a spell's finish and its end
  for Bear Form, Storm Crow, Burrow, Stone Form, Robo-Goblin and Metamorphosis; an upgrade's finish), and for every
  other way (a Chaos ability added by code, a tech set by `SetPlayerTechResearched`, Metamorphosis ending) within a
  quarter of a second, when Moonwell reads every unit's type. A map that declares none of these reactions listens for
  nothing more and reads nothing more.
- Seen in the game (12-12 and 12-13, 3.0.1.24371): Bear Form, Burrow and Metamorphosis through the reaction itself, and
  with the game's own events Storm Crow, Stone Form and Robo-Goblin, each reading the new type at its spell's finish; a
  Town Hall to Keep and a Scout Tower to Guard Tower upgrade ran `OnUpgradeFinished` first, then the type reactions, once
  each. The two that only the sweep reaches are Metamorphosis ending (the game changes the type with no event) and a type
  changed by code (Chaos by an added ability, Berserker by a tech): the game gave no event for either, and the reaction
  for Metamorphosis ending ran at the sweep. Not seen through the reaction: Chaos and Berserker. Orders for Militia,
  Call to Arms, Destroyer Form, and Ethereal and Corporeal form changed no type, and an upgrade cancelled, a skin change
  and a removed unit ran nothing. A Chaos ability added without the tech changed nothing.

### The 3.0 bag and equipment slots

A hero given the equipment slots (`AEqu`) and the bag (`AIni`) has nine equipment slots (head, chest, gloves, boots, two
rings, primary, offhand, trinket, in that order) and a bag of 30, with the game's own panel:

```csharp
hero.Equip(ring);               // from the ground, the six slots or the bag; false when its slots are full (it goes to the bag)
hero.Unequip(ring);             // into the bag
var worn = hero.Equipped;       // a new list each read, in slot order
var bagged = hero.Bag;

[ObjectId("I000")]
public sealed class Helm : Items.AncientBronzeHelmet
{
    public override void OnEquipped(Unit carrierUnit) { }    // after OnPickedUp, then the unit's OnItemEquipped
    public override void OnUnequipped(Unit carrierUnit) { }  // after OnDropped, then the unit's OnItemUnequipped
}
```

- Equipping and unequipping are a drop and a pick-up in the game; `OnEquipped` runs after the pick-up into the slots,
  `OnUnequipped` after the drop of an item Moonwell saw equipped. A player's own move in the game's panel fires neither,
  so Moonwell runs the same drop, pick-up and equip reactions for it, just after the move: there `Place` already reads
  where the item went, in `OnDropped` too. `Item.Carry` runs in the equipment slots, so a gift
  `heldBy: Item.Carry` holds while the item is worn and ends when it goes to the bag, where an item's abilities do
  nothing.
- `Equipped` and `Bag` take in items Moonwell has not seen, so they are not for `Local.For`. Items do not stack: the game
  never stacked any in the probes, the Max Stacks field set or not.

### Shops

A shop of the game's (a unit that sells items) runs reactions on itself and its components (a game or player component's `OnItemSold(item, shop, buyer)` hears a sale at any shop; see the reactions to the whole map):

```csharp
[ObjectId("n000")]
public sealed class Goblin : Other.Units.GoblinMerchant
{
    public override void OnItemSold(Item item, Unit buyer) { }    // before the buyer's pick-up; the gold is already taken
    public override void OnItemPawned(Item item, Unit seller) { } // a unit sold it an item: before its drop and its gold
    public override void OnUnitSold(Unit soldUnit, Unit buyer) { }
}

market.AddStock<Items.PotionOfMana>(count: 2, max: 3);           // a shop with Sell Items (Asid), as the Marketplace has
market.RemoveStock<Items.PotionOfMana>();

bool taken = market.Sell<Items.PotionOfMana>(player);  // as a click on the shop's button: the game's answer
bool hired = camp.SellUnit<Units.Footman>(player);     // a mercenary, from a shop whose data lists the unit
bool byId = market.Sell(ObjectTypes.FourCC("pman"), player); // an object known only from data
```

- `Sell` buys for a player as a click does (`IssueNeutralImmediateOrderById`): the gold and lumber are taken, the shop's
  `OnItemSold` (or `OnUnitSold`) runs inside the call, then the buyer picks the item up. It answers whether the game took
  the order; false takes nothing and runs nothing. The game needs a unit of the player's beside the shop (sold to at
  300, refused at 350), with a free slot for an item, the gold and lumber, and the good on sale with some in stock, after
  its stock start delay and the shop's first 2 s. With several units near, the item went to the same one whatever was
  selected, and not to the nearest: a Paladin 292 away made before an Archmage 180 away took it each time (seen 12-04).
  A hired unit takes its food at once, a hire past the food cap is refused with nothing paid, and the unit stands beside
  the shop (seen 12-04). A simulation sells as the game does for what it knows: set a shop's
  own goods with `world.SetSold(shop, typeId, stock)` (`isUnit: true` for a mercenary) and prices with
  `world.SetCost(typeId, gold, lumber)`; it ignores the start delay and the first 2 s. With several units of the buyer near, a simulation gives the good to the first made in reach; the game follows no simple rule there (of 1,260 pairs measured, the order was refused 451 times and where the units stood decided most, seen 12-11), so a test should keep one unit near.

- The reactions run for a shop Moonwell knows: one of a class of the map's, or one with components.
- `AddStock` works only on a shop with Sell Items, and only on goods it added: a good of the shop's own data (Items
  Sold) can't be changed at runtime. A development build reports a shop without Sell Items. A neutral passive shop takes
  a good sold out of its stock (Blizzard.j does, in every map), so an added good there does not restock.
- A good is not for sale before its stock start delay, counted from the start of the game, and a shop sells nothing in
  its first moment. Units can't be put on sale by code: the game sold none in the probes.
- For prices and stock of the map's own, or a shop window of its own look, use the kit's `ShopWindow`.

The `Natives` class has every native of the game for what Moonwell does not cover yet.

## Multiplayer

Code that differs between players' machines goes in `Local.For(player, () => ...)`, as Smite reads a unit's name,
which is in each player's language. The build rejects, as compile errors:

- A change to the game inside it (MW0001). The analyzer follows what the block runs: your methods and their
  overrides, the classes it makes or first touches (their field initializers and static constructors), operators, a
  `using`'s `Dispose`, a `foreach`'s enumerator, and the delegates it runs. A lambda you hand on through a parameter
  of your own (`ShowTo(p, () => ...)`, where `ShowTo` gives it to `Local.For`) is checked as part of the block; calling
  that parameter outside `Local.For` too is MW0040. A delegate it cannot follow (a list's element, a library's
  result) is MW0039: write the lambda in place.
- A member of Moonwell's inside it that its package does not mark safe (MW0001 too), in every package: a member is
  allowed there only when it reads, or changes only what one player sees or hears, as each section says. A unit's or
  item's `Default` is made at its first read by its class's constructor, so inside a block the constructor of each class
  of yours the object may be is checked, as a `new` is.
- A library's method, property, constructor or operator inside it (MW0039 too): a library project of your own, or a
  NuGet package. The analyzer cannot see a library's code, so the library says what a block may call, with
  `[LocalSafe]` or `[MachineLocal]` (below). .NET's own classes need no mark.
- A machine-local read outside it (MW0002): the local player, the camera, the mouse's screen position, frame text,
  localised names, `RealTime.LocalNow`, `PlayerFile.Read`, and .NET's own clock and addresses (`DateTime.Now`, `Environment.TickCount`, a `Stopwatch`'s
  reading, `GetHashCode` of a handle or of a class without its own, a handle turned into text). A frame's parent and
  children (`BlzFrameGetParent`, `BlzFrameGetChild`, `BlzFrameGetChildrenCount`) are the same on every machine: read
  them outside it, as `BlzGetFrameByName` is.
- A change inside it to something every machine shares (MW0048), in the block or in what it calls: a field or
  auto-property of your map, a local or parameter from outside the block, an event of your map, or a collection held in
  one of those (`Scores.Add(x)`, `Scores[i] = x`, on .NET's collections, arrays, `StringBuilder`, `Random`, `OrderedMap`,
  `OrderedSet`, `JsonObject` and `JsonArray`). What the block makes is free: a constructor writing its own object,
  `new Panel { Count = 3 }`, a local that only holds a `new` of the block, and a struct in a local. A method called on a new object is still checked.
  A list assigned to a local later, given as a parameter, or returned by a method or a property with a body, is not seen.
- `new Random()` without a seed, anywhere (MW0038): it reseeds the game's own random generator with each machine's
  clock. Use `Game.Random`, or `new Dice(seed)` with a seed every machine shares (see Random numbers).
- `GetHandleId` (MW0003), looping over a `Dictionary` or `HashSet`, or one held as `IDictionary`, `ISet` or an
  `ICollection` (MW0004; use `OrderedMap` and `OrderedSet`), and `long`, `ulong`, `uint`, `double` and `decimal`
  (MW0005), written or given by a member of .NET or a library (`Math.PI`, `Math.Sin(x)`, `long.Parse(s)`, `double.MaxValue`,
  `Average()`); use `MathF`, `int.Parse` and `float`. The game's numbers are 32-bit floats, so a `double` computes
  differently there: write `float` and `MathF.Pow`, `MathF.Floor`, and convert the result to `int` at the end. A
  `HashSet` or `Dictionary` given to a method of yours as an `ICollection<T>` or `IReadOnlyCollection<T>` is fine while
  the method only calls `Contains`, `Count`, `Add`, `Remove` or `Clear` on it, which do not depend on the order; the
  error names the other member the method uses (`foreach`, `CopyTo`, passing it on). A `double` cast straight to `float` or `int`
  (`(float)Math.Sqrt(x)`, `(int)Math.Floor(x)`) is fine.
- A blizzard.j function that changes the game inside its own `GetLocalPlayer()` block, such as
  `SelectGroupForPlayerBJ`, which desyncs wherever it runs (MW0006).

`OrderedMap` and `OrderedSet` keep the order things were added in, the same on every machine.
`foreach (var pair in map)` gives each key and its value in that order (`pair.Key` and `pair.Value`, or
`foreach (var (key, value) in map)`), and LINQ works on both. A loop that adds or removes a key or an item throws: to
change one as you go, loop over `set.Snapshot()`, or over a map by index from the end. In the game each pair is a small
table, so code that runs every tick over many keys loops by index with `KeyAt` and `ValueAt`, which makes none.

Some of Moonwell's calls work differently inside `Local.For`. A frame's `Visible` set there shows or hides it on that
machine only, and the value every machine shares stays ([Frames](#frames)). A `Find` there takes nothing in, so
before any `Find` outside it finds only what Moonwell holds already ([Interactions and finding](#interactions-and-finding)).

`[MachineLocal]` on a method of your own makes it code of one machine: its body is checked as a `Local.For` block, and
calling it outside one is MW0002. Where the code runs on every machine anyway, on an override of Moonwell's
(`OnGameStart`) or on a lambda given to a scope's `Every`, the attribute is MW0040.

`[MachineLocal]` on a field or auto-property of your own makes its value one machine's: code of one machine writes it,
and any other read is MW0002, `+=`, `++` and `.Add` included. A plain `=` is allowed anywhere, as it reads nothing: a
reset in a constructor needs no block. A local or an event cannot be marked.

In a library project of your own, the marks also say what a map's `Local.For` may call. `[MachineLocal]` on a method
works as above: its body is checked when the library is built. `[LocalSafe]` goes on a method, a constructor, a
property (its getter only), a property's setter (`[LocalSafe] set { ... }`) or a class (every member), and says it only
reads, or changes only what one player sees or hears. The analyzer takes the library's word, so a wrong `[LocalSafe]` builds with no error.
A development build reports at run time a handle made, the game's state changed, a timer started or a game event first
listened for while a `Local.For` block runs, whoever's code did it, at the line inside the block; the change still happens, as in a release build, which has no check. A simulation reports the timers and events.
A library you cannot mark, such as someone else's package, is called from a block marked `[SyncUnchecked]` (next).

`[SyncUnchecked]` on a method turns the checks off in its own body, except `decimal`; `Local.For` still follows a method
so marked, so a block whose changes are meant is marked itself: `Local.For(p, [SyncUnchecked] () => ...)`. That is the
way for MW0048's false alarms: a lazy `instance ??= new Hud()`, or a cache filled inside a block.
`Natives.BlzSendSyncData` inside `Local.For` sends a machine-local value to every machine.

A `#pragma warning disable`, `[SuppressMessage]`, `NoWarn` or `.editorconfig` on one of these rules removes its
protection. To turn the checks off where you mean it, use `[SyncUnchecked]`. Every build lists each place that turns a
Moonwell rule off, `[SyncUnchecked]` included, so nothing is silenced unseen (see The build).

### Dictionary order

A `Dictionary` of string, number or object keys is, in the game's Lua, the table of those keys, which Lua walks in the order of its
hash: a `foreach` over it, its `Keys` and `Values`, `ToList()`, `First()` and `ToArray()` give an order that changes with the keys
and with what was added and removed, where .NET gives the order the entries were added in (a removed entry's place going to the next
one added). A map whose code does not depend on the order does not need anything. For one that does (a `foreach` that picks the first
fit, a list written out from a `Dictionary`), `OrderedMap` is the way; setting `OrderedDictionaries = true;` in the map class is the
other, for code that cannot change: the build then links `moonwell.ordered.lua` after the core system, and every `Dictionary` with
string, number or object keys is one that keeps its entries in an array as .NET's does, with a table of key to place beside it. After
any run of adds, sets, removes and clears it lists as .NET's does (Moonwell's tests check 16,000 random steps against .NET's
`Dictionary`). It throws what the plain one throws, a `foreach` that adds or removes a key included. A `Dictionary` with a comparer, or
with keys that have their own `GetHashCode` (a record, a struct with `GetHashCode`), is ordered either way.

Its cost, measured in a Lua 5.4 on a desktop (not the game's 5.3, so the times compare one `Dictionary` with the other), 300,000 entries
with int keys and with string keys, the faster of seven runs, two sets of runs, in milliseconds:

| for 300,000 entries | int keys, plain | int keys, ordered | string keys, plain | string keys, ordered |
|---|---|---|---|---|
| `Add` into an empty one | 50 to 75 | 57 to 65 | 95 to 103 | 131 to 134 |
| `dict[key]`, found | 15 to 25 | 16 | 40 to 44 | 53 to 54 |
| `dict[key] = value`, key there | 24 to 37 | 19 | 48 to 53 | 58 to 59 |
| `TryGetValue`, key not there | 34 to 56 | 27 | 63 to 69 | 67 |
| `foreach` over all | 98 to 156 | 85 to 153 | 125 to 131 | 84 |
| `Remove` every other | 33 to 35 | 35 to 58 | 51 to 57 | 58 to 59 |
| `Add` those again | 18 | 19 to 34 | 33 to 36 | 40 to 44 |
| memory for the entries | 42 bytes each | 98 bytes each | 42 bytes each | 98 bytes each |

So it is about as fast as the plain table to look up, set and walk, up to a third slower to add and remove, and holds the entries in
twice and a third the memory, which matters for a `Dictionary` of hundreds of thousands of entries and not for one of hundreds. The
runs vary by a fifth either way (`OrderedDictionaryTests`, in `Moonwell.Lua.Tests`, prints them: `dotnet test --logger
"console;verbosity=detailed"`). Not checked in the game's own Lua. A NaN key stops the script with either.

## Files and sharing

`PlayerFile.Write(player, "settings.txt", text)` writes a file on that player's computer, in
`Documents\Warcraft III\CustomMapData\` and the map's save folder, replacing what it held; no other machine writes
anything. The folder is the map's `SaveFolder` (`SaveFolder = "MyRpg";` in `Map.cs`), else its name, in letters and
digits only; a `SaveFolder` keeps hyphens and underscores too, where a folder taken from the name keeps the spelling it has had, so players' saves stay found. A file name has letters, digits, `-`, `_` and `.`, and ends in `.txt` or `.pld`, the files the game reads
back. A file holds about 40,000 characters, fewer with quotes, tildes, backslashes and line breaks; a name the game cannot use, or a
longer text, writes nothing, and a development build reports it.

A map that has files of its own already, with its own layout, can read and write them. `PlayerFile.WriteTexts(player,
@"my-rpg\save-1.txt", texts)` writes the texts as they are, one `Preload` call each, and `PlayerFile.ReadPieces(path,
"A0P1")` inside `Local.For` reads a file through the tooltips of the map's ability `A0P1`: the file's texts are
`call BlzSetAbilityTooltip('A0P1', "piece", 0)` lines (the extended tooltips take the pieces after the first 100), and the
pieces come back in order. The ability must keep a tooltip for each level, as a multi-level ability such as `AHbz` does: one that keeps only level 0 (`Ahea`) gave the same piece at every level (seen 12-11), so the read returns null there and a development build reports it. The read overwrites that ability's tooltips, so use one no unit shows. A text is kept up to
259 characters. These paths are under `CustomMapData` itself, not the map's save folder, and may name folders with letters,
digits, `-`, `_` and `.`, joined by `\` or `/`; a path with `..`, an empty part or another ending writes nothing, and a
development build reports it. `PlayerFile.WriteAs(player, path, "A0P1", text)` and `PlayerFile.ReadAs(path, "A0P1")` are
`Write` and `Read` with that path and ability: the same escaping and pieces, in a file and an ability of your own. The
map's `SaveFolder` keeps hyphens and underscores too (read back equal in the game, 12-11), and drops other
characters.

`ReadFile(player, "settings.txt", text => ...)` on a scope reads the file on that player's machine and hands its text to
every machine once it has arrived, a moment later. The text is null when there is no file, when the player leaves first,
or when they are not a person playing. Like a timer, it belongs to its scope: nothing runs if the scope ends first.
Inside `Local.For`, `PlayerFile.Read(path)` reads this machine's file at once.

`Share(player, () => value, value => ...)` on a scope hands every machine what one machine knows, the same way: a text, a
whole number, a float or a bool. The first lambda runs on the player's machine only and is checked as a `Local.For`
block; the second runs on every machine. `Share(p, () => RealTime.LocalNow.Hour, hour => ...)` gives everyone that
player's hour.

A replay runs the map again, but writes no files, so watching one leaves the players' files as they were. A file written
in a game's first moments waits until Moonwell knows it is no replay. `Game.IsReplay` reads that answer: true on the
machine that watches a replay, which has one viewer, and false in a live game on every machine. The game gives no flag
for it: Moonwell finds out when the value each person's machine shares comes back changed, so it reads false until that
answer is in, a moment after the start, and it may differ between machines in that moment. It is read inside
`Local.For`.

The player can open and change a file, so check what you read, or write it encrypted: `PlayerFile.Write(player,
"unlocks.txt", text, encrypted: true)`, read back with `ReadFile(player, "unlocks.txt", text => ..., encrypted: true)` or
`PlayerFile.Read("unlocks.txt", encrypted: true)`. An encrypted file is sealed as a save is ([Saves](#saves)): under the
map's `SaveKey`, which the build then requires and keeps a fingerprint of in `moonwell-saves.txt`, as for saves, for
that player's name and that file name. On disk it is letters that show
nothing of the text, and it holds about 29,000 characters. A file that was changed, copied from another player or
another file, or never encrypted reads as null and writes a line to the log; no file reads as null alone. `ReadFile`
shares it as it is on disk, and every machine opens it, so a player's own machine cannot hand the others a text it made
up. Leave a file plain when the player may edit it, as settings.

`ByteWriter` writes whole numbers, floats, bools and
texts as compact bytes, and `ByteReader` reads them back in the same order; a read past the end throws a
`FormatException`. `ToCode()` gives the bytes as letters easy to type, `X7KQ-M3PA`, and `ByteReader.FromCode(text)` reads
them back, null for a text that is no code; it reads lower case too, and O for 0 and I or L for 1. `ToArray()` gives
the bytes for .NET's `Convert.ToBase64String`.

The game gives a file back through an ability Moonwell adds to the map, with the id `AMWf`, so reading files needs the
`Moonwell.Objects` package, and no object of the map may have that id.

## Game cache and W3MMD

`GameCache` is the game's cache: values kept by a mission and a key, one kind at a time (a whole number, a real number, a
true or false, a text), and optionally written to a file. A map uses it for its own values, or through `W3Mmd` to hand a
match's result to the replay.

```csharp
var cache = GameCache.Open("mymap.w3v");           // every call makes a new cache; a game holds at most 255
cache.StoreInteger("wave", "best", 12);            // StoreReal, StoreBoolean, StoreString too
var best = cache.GetInteger("wave", "best");       // 0 (false, "") for a value never stored
cache.Has("wave", "best", CacheKind.Integer);
cache.Flush("wave", "best", CacheKind.Integer);    // FlushMission("wave"), FlushAll()
cache.Save();                                      // SaveGameCache: false when the game could not
```

- Sync rules. The stores, the flushes, `Save` and `Open` change the game on every machine, so the analyzer refuses them
  inside `Local.For` (a cache opened there would be one machine's handle). The reads and `Sync` may be called anywhere.
  `Sync(mission, key, kind)` is SyncStored*: it sends the value this machine holds to every machine, and the replay
  records it. Called on every machine after the same stores, which is how W3MMD uses it, the machines already agree and
  only the record is made. Moonwell has no store for one machine alone (it would be a store inside `Local.For`); to give
  every machine a value only one player knows, see [Files and sharing](#files-and-sharing): a scope's `ReadFile` hands one machine's text to every machine over the sync messages.
- Units (StoreUnit, RestoreUnit) are not offered.
- Not checked in the game: what a sync of each kind costs, how often it can be called, and what the replay keeps of it.

`W3Mmd` writes the match results of the W3MMD format as the W3MMD library does (w3ts-w3mmd): message N (from 0 in the
order sent) is stored in the cache `MMD.Dat` as a whole number under the mission `val:N` with the message as its key, the
number a check of it (`N × length % 127`), and the first playing person's machine syncs it, so the replay records it once.
The first call starts it with `init version 1 1` and an `init pid` line for each person.

```csharp
W3Mmd.DefineVariable("kills", W3MmdType.Integer, W3MmdGoal.High, W3MmdSuggest.Leaderboard);
W3Mmd.SetVariable(player, "kills", 3);             // VarP 0 kills = 3
W3Mmd.AddToVariable(player, "kills", 2);           // VarP 0 kills += 2
W3Mmd.SetFlag(player, W3MmdFlag.Winner);           // FlagP 0 winner  (Loser, Draw as drawer, Leaver, Practicing)
W3Mmd.DefineEvent("tower down", 1, "Tower {0} fell");
W3Mmd.Event("tower down", "north gate");
W3Mmd.Custom("round", "2 of 3");             // custom round 2\ of\ 3
```

- A name or text is sent as one word: a space and a backslash in it get a backslash before them.
- A test reads what a map reported: `W3Mmd.Messages` lists the lines sent, and the simulation's fake world keeps the cache
  (`world.CacheOf("MMD.Dat")` is a `FakeGameCache` with `Text(mission, key)`, `Synced`, `Saves`, and the stored
  `Integers`, `Reals`, `Booleans` and `Strings`), as it keeps any cache a map opens.
- Not checked with a W3MMD reader or in the game: a replay has to be read with one. The library's queue, which holds
  messages until the map says it is ready, is not copied: a message is sent when it is made.

## Saves

A save keeps a player's progress for a later game: a class deriving from `SaveGame`, with `[Saved(n)]` on each field to
keep. Each field has a number of its own, so renaming and reordering fields is safe. A field an old save lacks keeps the
value the class gives it, and a field the class no longer has is skipped. Never give a removed field's number to another.

```csharp
public sealed class RpgSave : SaveGame
{
    [Saved(1)] public int HeroType;
    [Saved(2)] public int Level;
    [Saved(3)] public List<int> Items = new();
    [Saved(4)] public RealTime LastClaim;
}

public sealed class MyMap : Map
{
    public MyMap() { Name = "My RPG"; SaveKey = "a long private text, never changed"; }
}
```

A saved field is an `int`, `float`, `bool`, `string`, an enum of an `int` or smaller, a `RealTime`, a `List` or array of
those, or a part: a class of the map's own with `[Saved]` fields of its own, such as a hero's gear. It is public, and a
property has a public `get` and `set`. A save class and a part have a public constructor without parameters and no `required` member, and are
not private, protected, file-local or generic, as the build's code names them. An override of a saved property is saved
under its base's number. Error MW0052 says when one doesn't hold, or when a number is used twice. A library of the map's
own may hold save classes too; they are public.

A unit's or a player's stats are kept as a `List<float>` by a `StatSet` ([Saving stats](#saving)).

`SaveGame.Save(player, save)` runs on every machine: it sets `save.Code`, a code the player can type, such as
`X7KQ-M3PA-...`, and writes it to a file on the player's computer, in the map's save folder. `Load<RpgSave>(player, save
=> ...)` on a scope reads the file back and hands the save to every machine a moment later, null when there is none.
`SaveGame.FromCode<RpgSave>(player, text)` reads a code at once, null when it is no code. It reads lower case, spaces and
missing dashes, O as 0 and I or L as 1.

```csharp
public sealed class Saving : PlayerComponent
{
    public void SaveHero(Hero hero)
    {
        var save = new RpgSave { HeroType = hero.TypeId, Level = hero.Level };
        SaveGame.Save(Player, save, "paladin");
        Player.Print("Your code: " + save.Code);
    }

    public void LoadHero()
    {
        Load<RpgSave>(Player, "paladin", save =>
        {
            if (save == null) return;
            // make the hero
        });
    }
}
```

Slots keep several saves apart, one file each: `"paladin"` and `"mage"` are letters, digits, `-` and `_`, and with no
slot named a save goes in one default slot. A code holds one save and can be loaded into any slot.

The map hears `-load` with a chat command (under Players): `Command("load", (player, rest) => ...)` gives what was typed
as `rest`. Prefer files: `Load` reads the slot's file and needs no typing. A typed code is for another computer, where the
file is not.

A chat line holds 127 characters, so after `-load ` a code has 121: 67 bytes of save. A code that fits is one line, as
before, and `FromCode(player, rest)` reads it. A longer code is typed in numbered parts, up to 8, which is about 565 bytes
of save. `save.Lines` (since 0.39.0), set by `SaveGame.Save`, holds the lines to show the player, each one to type after
`-load `: one line for a short code, `1/3 ...`, `2/3 ...`, `3/3 ...` for a long one, and none for a save that needs more
than 8 parts, which is too long to type: nothing is reported for it, as the save went to its file and loads from there
as any save does, so a map shows the player a code only when `save.Lines` has lines. A part line is the number and the count,
then letters: 2 for the code's tag, 2 for the part's check and up to 113 of the code. `SaveGame.Typed(player, rest)`
(since 0.39.0) takes each line the player types and says what it made:

```csharp
Command("load", (player, rest) =>
{
    var typed = SaveGame.Typed(player, rest);
    if (typed.Status != TypedStatus.Code) { player.Print(typed.Message); return; }   // waiting, or refused
    var save = SaveGame.FromCode<RpgSave>(player, typed.Code);
    if (save == null) { player.Print("That is no save of yours."); return; }
    // make the hero
});

SaveGame.Save(player, save, "paladin");
foreach (var line in save.Lines) player.Print("-load " + line);                       // what to type
```

`Waiting` says which part comes next, as "Part 1/3 taken: type part 2/3". `Refused` says why: a letter is wrong or the
part is cut off (its own check fails), the part is from another code than the ones before it (its tag differs), it was
already typed, it comes too soon, there is no part 1 yet, or its numbers are no part (a count under 2 or over 8). A refused
part leaves the earlier parts as they were, so the player types it again. A part 1 of another code starts over, also one with the
same tag and count whose letters differ (a tag is 10 bits, so two saves can share one); a later part whose letters differ
from the held part of its number is refused as from another code. When the last part comes, the joined letters must give
the tag, else the parts are refused and forgotten, and the player types them again from part 1. `SaveGame.ForgetTyped(player)` forgets the parts. After the last part the joined code is read as any code: the seal below
checks it whole, so a code of another player, class or key gives null from `FromCode`. Parts are kept for each player.
Typing parts is tested in .NET and in Lua; not checked in the game, nor that the game's chat event gives a 127-character
line whole.

A save is sealed under the map's `SaveKey` for the player's name and the save class: encrypted with ChaCha20, with a
check of 8 bytes from HMAC-SHA256. Without the key a save cannot be read, changed or made, so a code is no use to
another player, and a changed key fails every save made before. Single player names player 1 "Local Player", so a save
made offline does not load online. A file that fails its check loads as null and writes a line to the log, so "no file"
and "changed" can be told apart. A save made before 0.23, with its older and weaker check, still loads; saving again
writes it the new way.

What the seal cannot stop: the key is in the map's script, which anyone with the map can read, and the game has no
server and gives a map nothing secret, so whoever reads the key there can make any save. Nor can it stop a player
putting back an older save of their own.

One save class may go without an id. Every other one has `[SaveId("settings")]`, never changed, so a code of one class
fails for another.

The build keeps a record of the saves in `moonwell-saves.txt` beside the project file: each class's numbers and types (a
part's or an enum's with its class), each save class's id, a fingerprint of the key and the save folder. Commit it with
the map. The build stops on a change old saves would not survive (a number used again after its field was removed, a
field whose type changed, a part or enum swapped for another, a changed id, a new key or folder), and names the line to
delete when the change is meant. A lost record loses only these checks.

## JSON

Add the `Moonwell.Json` package (the template's `.csproj` has the line, commented) to read and write JSON, as a tree with
the names of .NET's `System.Text.Json.Nodes`. A map that does not reference it carries none of its code.

```csharp
using Moonwell.Json;

var settings = new JsonObject { ["volume"] = 80, ["name"] = "Åsa", ["shown"] = new JsonArray { "gold", "kills" } };
PlayerFile.Write(player, "settings.txt", settings.ToJsonString()); // {"volume":80,"name":"Åsa","shown":["gold","kills"]}

ReadFile(player, "settings.txt", text =>
{
    var read = text == null ? null : JsonNode.Parse(text);
    var volume = read?["volume"] is { } found ? (int)found : 100;
});
```

A number is an `int` when it is whole and within `int`, else a `float`, as the game has no `double`: `(int)node`,
`(float)node`, `(bool)node`, `(string?)node` and `GetValue<T>()` read a value, and `node.AsValue().TryGetValue(out int
gold)` says whether it is one. A missing key reads as null. An object's keys keep the order they were added or read in,
so a loop over one goes the same way on every machine. `ToJsonString()` writes compact JSON with letters outside ASCII as
they are. A node is in one object or array at most, as in .NET.

All of it may be used inside `Local.For` on a tree made there. Changing a tree every machine holds there is MW0048, and
so is taking a node of one into a tree made there, as that sets the node's parent.

`JsonNode.Parse` throws a `JsonException`, whose `Position` says where, for text that is no JSON or nests deeper than 64,
and a file a player edited can be either: catch it where you read one.

## Data files

CSV and JSON files in the project's `data` folder become typed C# the build writes before it compiles, so object
constructors and game code read them by name, and a wrong name is a compile error. The class is `Data`, with a class
for each file (`data\abilities.csv` is `Data.Abilities`). Run a build once after adding a file, so the editor sees it.

```
data\abilities.csv            data\waves.csv
Id,Damage:float,Cooldown      Wave,Unit,Count
Smite,75;150;225,9            1,Footman,10
                              2,Knight,4
```

```csharp
Default.Damage = Levels(Data.Abilities.Smite.Damage);   // in Smite's constructor
foreach (var wave in Data.Waves.All) { ... }            // in game code: wave.Unit, wave.Count
```

- A CSV file's first line names its columns, and each line after it is a `Row`, in `All` in the file's order. When the
  first column holds names, not numbers, each row is also a member named by it, its words run together
  (`Big Bash` is `BigBash`). Values are separated by commas, decimals by points, and a value with a comma is quoted.
- A column is `int` when every value is a whole number, else `float` when every value is a number, else text. A value
  with a `;` makes the column a list: `75;150;225`. `Damage:float`, `:int` or `:text` in the header gives the type,
  as `Levels(...)` for a `float` field takes only `float`s. An empty value is 0, or the empty text or list.
- A JSON file is typed from its shape: an object is a class of its keys (`Data.Quests.Intro.Title`), the objects in a
  list share a class with every key they have (`StepsItem` for `Steps`), and a whole number is an `int`. A list at
  the top of the file is `All`.
- Names are made of the letters a to z, digits and `_`, starting with a letter. A file, column, key or row name the
  build can't make one from, two that make the same, a CSV line with more values than columns and a value its column's
  type doesn't take, or a list whose items differ, are mistakes. The build reads on past each one, then stops and names
  every mistake of every file, each with its line and the column of the cell: `data\units.csv:4:9: the column Life is
  int, and '1.5' is not a whole number`, and a JSON file's at its key or list item, `data\quests.json:6:5: Rates holds
  a number in one place and text in another; a list's items share one shape`. A file it can't read at all, as a CSV with
  a quote that is not closed or a file that is not JSON, is one mistake, at the line where reading stopped (a JSON
  file's with its column too), and the other files are still read. It names
  at most 50 for a file and counts the rest. Only the files directly in `data` are read.

## Code that runs while the map builds

C# files in the project's `buildtime` folder are build code. `moonwell build` compiles and runs them on .NET before it
compiles the game code. Build code reads the map's files, works something out, and hands the result to the game by
name, or stops the build. None of it reaches the game.

A step is a class that inherits `BuildStep`. Every step runs once a build, in the order of their names.

```csharp
// buildtime/CreepPath.cs
using System.Collections.Generic;
using System.Linq;
using Moonwell.BuildTime;
using War3Net.Common.Extensions;

public sealed class CreepPath : BuildStep
{
    public override void Run()
    {
        // The build fails unless the creeps can walk from the spawn to the goal.
        var spawn = Map.Region("Spawn");
        var goal = Map.Region("Goal");
        var reached = Map.Cells.Where(cell => cell.CanWalk).FloodFrom(spawn.CenterX, spawn.CenterY);
        if (!reached.Contains(goal.CenterX, goal.CenterY))
        {
            Fail("the creeps cannot walk from Spawn to Goal");
        }

        // The game gets the trees in each region, by the region's name.
        var tree = "LTlt".FromRawcode();
        var trees = new Dictionary<string, object>();
        foreach (var region in Map.Regions.Regions)
        {
            var cells = Map.Cells.In(region);
            trees[region.Name] = new { Count = Map.Doodads.Doodads.Count(doodad => doodad.TypeId == tree && cells.Contains(doodad.Position.X, doodad.Position.Y)) };
        }

        Give("Trees", trees);
    }
}
```

```csharp
var wood = Data.Trees.Goal.Count;      // in game code, or in an object's constructor
```

| In a step | What it does |
|---|---|
| `Map` | Reads the map's files |
| `Give("Trees", value)` | Hands a value to the game: the build writes it into `Data`, as it does a file in `data` ([Data files](#data-files)), so it is `Data.Trees` |
| `Warn(text)` | Prints a warning; the build goes on |
| `Fail(text)` | Stops the build with that line. Write it about the map: "region Harbor has no buildable ground" |
| `Report("trees.txt", text)` | Writes a file for you to read into `build\reports\`, a text or a `Picture`. Nothing of it reaches the map |

Build code changes nothing in `map.w3x/` or in the built map. To set an object's field from what it works out, give the
value and read it from `Data` in the object's constructor.

**The map's files.** `Map` hands out each file as the War3Net library parsed it, read the first time it is asked for:

| Member | The file |
|---|---|
| `Map.Info` | `war3map.w3i`: the map's name, players, size and playable area |
| `Map.Environment` | `war3map.w3e`: each corner's height, cliff level, water and tile |
| `Map.PathingMap` | `war3map.wpm`: a byte for each 32 by 32 cell, row by row from the bottom left |
| `Map.Regions`, `Map.Region("Spawn")` | `war3map.w3r`: every region, or the one of a name |
| `Map.Cameras`, `Map.Sounds` | `war3map.w3c` and `war3map.w3s` |
| `Map.Doodads` | `war3map.doo`: placed doodads and destructables, trees among them |
| `Map.Units` | `war3mapUnits.doo`: placed units, buildings and items, and the start locations |
| `Map.ImportedFiles`, `Map.TriggerStrings` | `war3map.imp` and `war3map.wts` |
| `Map.ShadowMap`, `Map.PreviewIcons` | `war3map.shd` and `war3map.mmp` |
| `Map.Bytes(name)`, `Map.Has(name)`, `Map.Files` | Any file by its name, as its bytes |
| `Map.HeightAt(x, y)` | The ground's height at a point, as `Terrain.Height` gives it in the game: cliffs, ramps and water's surface counted, worked out from `war3map.w3e` by the rule the build writes the game's terrain with |

- The files are read as World Editor saved them. What the map's `Map` class sets (the name, the slots, the tiles) is
  not in them yet.
- A file in `assets/` stands in for the map's file of that name, as it does in the built map.
- A map with no regions, cameras, sounds, doodads or placed units gives an empty list, not null. The build stops when
  the map has no info, ground or pathing file.
- `Map.Region` with a name the map does not have stops the build and lists the regions it has.
- An id such as a tree's `LTlt` is a number in these files: `"LTlt".FromRawcode()`, with `using War3Net.Common.Extensions`.

**Cells.** `Map.Cells` is every pathing cell of the map, found by world coordinates. Each call gives a new set:

| Call | What it gives |
|---|---|
| `cells.In(region)`, `cells.In(left, bottom, right, top)` | The cells whose centres are inside |
| `cells.Where(cell => cell.CanBuild)` | The cells that pass a test: `CanWalk`, `CanBuild`, `CanFly`, `IsWater`, `IsBlighted`; a cell also has `X`, `Y`, `Column`, `Row` and `Flags` |
| `cells.Count`, `cells.IsEmpty`, `cells.Contains(x, y)` | How many, and whether a point's cell is one |
| `a.And(b)`, `a.Or(b)`, `a.Except(b)` | The cells in both, in either, and in the first only |
| `cells.FloodFrom(x, y)` | The cells joined to a point, stepping left, right, up and down inside the set |
| `cells.FloodFrom(start)` | The cells joined to any cell of another set: every piece of the set that `start` touches, whole |
| `Cells.Empty` | A set of no cells, to add pieces to with `Or` |
| `water.Distances()` | How far every cell of the map is from the set: `toWater.At(x, y)`, `toWater[cell]` |
| `cells.DistanceTo(water)` | The shortest straight line between two sets, centre to centre |
| `cells.LargestRectangle()` | The largest rectangle of cells that fits in the set: `Columns`, `Rows`, and its sides in world coordinates |

- A cell is 32 by 32, so a 128 tile is 16 cells and a building's footprint of 4 by 4 is 128 across.
- The pathing file holds the ground, cliffs, water, doodads and bridges. Trees and other destructables, and placed
  units and buildings, are not in it: the game adds them while it runs. Take them from `Map.Doodads` and `Map.Units`.
- `new Picture(Map).Fill(water, Color.Blue)` draws sets of cells, a pixel a cell, for `Report("water.png", picture)`.
  `new Picture(Map, left, bottom, right, top, scale)` draws only the cells that rectangle reaches into, each `scale`
  pixels across, and its `Left`, `Bottom`, `Right` and `Top` say what it shows. `Outline(cells, Color.White)` draws a
  line a pixel wide round a set, such as a region's `Map.Cells.In(region)`. A picture is at most 4096 pixels a side.

**What can be given.** A value is anything `System.Text.Json` writes: an anonymous object, a record, a list, a
dictionary by name, a number, a text.

- An object's properties and a dictionary's keys become members, so a name can come from the map: a wrong region name
  in the game code is then a compile error. Names are made as a data file's are (`Old Town` is `OldTown`).
- A number keeps its type: an `int` is whole, and a `float` is a `float` even when its value is whole. An empty list
  keeps its items' type, unless it is a list of `object`.
- Give each name once. A give and a file in `data` that make the same name stop the build.
- Give what the game needs, not a grid of every cell: what is given goes into the map's script.

**Build code and game code are kept apart.** Build code uses .NET in full, `Moonwell.BuildTime` and War3Net. It cannot
name the game's classes (`Unit`, `Terrain`, your own, `Placed` and `Data` among them), which are not compiled yet when
it runs, and game code cannot name build code. Either is error MW0058 in the editor and stops the build. The rules
about the game and its Lua do not apply in `buildtime`: a `Random`, the clock and files are fine there. Reload the
project in the editor after making the folder, so that it knows `BuildStep`.

**When it runs.** The build runs the steps when a file under `buildtime`, `map`, `assets` or `data` has changed since
the last run, and otherwise keeps the last run's results and prints its warnings again. `moonwell watch` builds again
on a change to build code as on any other. Write steps so that the same files give the same result: one that reads
the clock or the network gives a map that differs from build to build.

**Testing build code.** A test project compiles the `buildtime` files into itself and references the
`Moonwell.BuildTime` package, not `Moonwell`, so the game's rules stay out of it. Put it in the map project's `tests`
folder, which a new project's `.csproj` leaves out of the map (`<Compile Remove="tests/**" />`; add the line to an
older project), so the tests sit in the map's repository:

```
MyMap\MyMap.csproj                          the map, with <Compile Remove="tests/**" />
MyMap\buildtime\CreepPath.cs                the build code
MyMap\tests\BuildTime\BuildTime.Tests.csproj
MyMap\tests\BuildTime\CreepPathTests.cs
```

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="..\..\buildtime\**\*.cs" LinkBase="buildtime" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Moonwell.BuildTime" Version="0.22.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>

</Project>
```

`BuildSteps.Run` runs a step as the build would and gives back what it left:

```csharp
using Moonwell.BuildTime;
using War3Net.Build.Environment;
using Xunit;

public class CreepPathTests
{
    private static readonly MapReader Map = new MapReader(@"..\..\..\..\..\map.w3x");   // from bin\Debug\net10.0

    [Fact]
    public void TheCreepsReachTheGoal()
    {
        var result = BuildSteps.Run<CreepPath>(Map);

        Assert.False(result.Failed, result.Failure);
        Assert.Empty(result.Warnings);
        Assert.Contains("\"Goal\"", result.GivenJson["Trees"]);
    }

    [Fact]
    public void AGoalBehindTheCliffStopsTheBuild()
    {
        var goal = new Region { Name = "Goal", Left = 2048, Bottom = 2048, Right = 2304, Top = 2304 };
        var result = BuildSteps.Run<CreepPath>(Map.WithRegions(new[] { Map.Region("Spawn"), goal }));

        Assert.Equal("the creeps cannot walk from Spawn to Goal", result.Failure);
    }
}
```

| On the result | What it holds |
|---|---|
| `Given["Trees"]` | A value as the step gave it, to cast to its type |
| `GivenJson["Trees"]` | The same as the JSON the build writes `Data` from |
| `Warnings` | Each warning, in order |
| `Failed`, `Failure` | Whether it stopped the build, and its line; what it gave and warned before is kept |
| `Reports["water.png"]`, `ReportText("trees.txt")` | A report's bytes, or a text report's text |

- `BuildSteps.Run<CreepPath>(mapFolder)` reads a map folder, and `BuildSteps.Run(new CreepPath(), map)` runs a step a
  test made itself.
- `map.WithRegions(regions)` is the same map with a test's own regions in place of its `war3map.w3r`, and
  `map.WithFile(name, bytes)` with one file added or stood in. The reader they come from is left as it was.
- A `Fail`, or any `BuildFailure`, is kept as the result's `Failure`. Any other exception goes up to the test as it was
  thrown, with its stack.
- `dotnet test tests\BuildTime` runs them. `moonwell build` does not.

## The game's tables with your map's

A tool or test of your own can read the game's unit, ability, item and other tables as the game reads them for your map:
the install's tables with the files the map imports over them (`Units\UnitData.slk`, a strings file), and then the map's
object files (`war3map.w3u` and the others, `war3mapSkin.*`) applied. `MapTables` is in the `Moonwell.MapFiles` package.

```csharp
using var map = MapTables.Open(@"C:\maps\MyMap.w3x");          // a map folder, .w3x or .w3m; the install is MOONWELL_WAR3 or the usual folder
var footman = map.Objects(Kind.Unit, null).Single(unit => unit.Id == "h001");
Console.WriteLine(footman.Values["HP"]);                        // the map's value, as the tables spell it
```

- `Objects(kind, set)` gives each object's values by key, as `GameTables.Objects` does for the game alone (`set` is null,
  or `melee_v0`, `custom_v0` or `custom_v1`). A change to a standard unit is in its row; a custom unit is a row of its own, a
  copy of its base unit's with its changes. `Fields` says which key a field is.
- `map.Tables` is the `GameTables` over the game and the map's own files, for the metadata and the labels. A map's file
  replaces the game's wherever the tables look for it, a balance set's and the locale's included, as the game does. A
  custom unit's row copies the base's row with the map's own files over it, without the object files' change to the base.
- A change to a field the tables do not know is kept under its field id and listed by `map.Unknown(kind)`.
- `MapTables.Open(map, gameFolder)` takes the game's folder; `MapTables.OpenExport(map, exportFolder)` takes an export of
  it (a `war3.w3mod` folder). `GameTables.OpenInstall(gameFolder, mapFiles)` is the same with the map's files given as a
  dictionary of their paths in the map.

## Lua libraries

A Lua library from Hive or elsewhere goes in the project's `lua` folder as a `.lua` file. The build links every one
into the script before the map's code, in the order of their paths, and writes C# to call each global function and each
function of a global table, typed from the library's LuaLS comments:

```lua
---Pushes a unit away.
---@param target unit
---@param distance number
---@param angle? number
---@return boolean
function Knockback.push(target, distance, angle) ... end
```

```csharp
Lua.Knockback.push(hero, 300f);   // the class is the table's, or the file's (knock_back.lua is KnockBack) for a global function
```

| Comment | C# |
|---|---|
| `number`, `integer`, `string`, `boolean` | `float`, `int`, `string`, `bool` |
| `unit`, `item`, `destructable`, `player` | Moonwell's `Unit`, `Item`, `Destructable`, `Player`, turned into the game's handle and back |
| another of the game's types (`timer`, `effect`, `rect`) | that handle |
| `fun(u: unit, x: number): boolean` | `Func<Unit, float, bool>`: a lambda, given Moonwell's objects |
| `fun(line: string?)`, `fun(line?: string)` | `Action<string?>`; each argument keeps its `?` (`integer?` is `int?`, `any` is `object?`) |
| `name?`, `type?` or `type\|nil` | optional, `null` for nil |
| anything else, or no comment | `object` |

- A method (`function T:f()`), a local function, a function marked `---@private` and a function's `...` are left out; the
  library can still use them.
- A `null` for a parameter that is not optional, and is a Moonwell object, a game type, a `string` or a callback, throws an
  `ArgumentNullException` naming the function (`Knockback.push was given null (Parameter 'owner')`, the parameter named once) where it is
  called, not an error inside the library. A parameter typed `any` or as a table takes `null`. An optional parameter
  followed by a required one has no default (`Unit? a, Unit b`), as C# allows a default only before other defaults.
- A file whose comments before its first statement hold `---@bindings explicit` gets bindings only for the functions and
  typed globals whose comments hold `---@binding`; a library of thousands of functions, as an imported map has, then
  makes the few the map calls instead of all of them. A file without the line gets every function but the `---@private`
  ones, as above.

  ```lua
  ---@bindings explicit

  ---@binding
  ---@param owner player
  function Knockback.push(owner) ... end

  function Knockback.internal() ... end   -- no binding
  ```
- A global typed with `---@type` on the line above (`---@type integer` above `udg_Gold = 0`) is a property of the file's
  class, `Lua.OldMap.udg_Gold`, read and set; setting it inside `Local.For` is an error, as calling a function is.
- The analyzer cannot see into Lua, so a library function inside `Local.For` is an error (MW0001), unless its comments
  hold `---@localsafe`: add that line to the library when the function changes nothing in the game.
- A library runs only in the game, so the tests' fake world cannot call one.

## Old maps

`moonwell import <map> <name>` makes a project from an existing map, JASS or Lua, a `.w3x`, `.w3m` or a map saved as a
folder, so it plays as it did and its triggers move to C# one at a time:

- The map's files go into `map`, all but its script, and its settings stay World Editor's, as `Map.cs` sets none.
- A `.gitattributes` with `map.w3x/** -text` comes with the project, as with `moonwell new`, so git keeps the map's SLK, txt, fdf and toc files byte for byte.
- Its object data becomes declared classes in `Objects/`, one file per tab: a new object with its `[ObjectId]`, a changed
  standard one `[Replaces]`, each named from its name in the editor, each field set as the standard classes have it, on `Default`, a
  value past World Editor's limits under `[BeyondLimits]`, a buff given a free carrier id. An object with a field the
  classes cannot say (a field Moonwell has no table of) stays whole in the object
  files, which the build keeps beside the classes; `import` lists each with why. An object that names one kept in the
  files, or one of the game's that Moonwell has no class of, names it by its id (`Default.Requires.Add("tec1")`). An emptied
  reference is `Clear()` and an empty choice `None`. Since 0.42.0 a field the typed member cannot say, such as an empty
  text a choice has no member for (`ucs2`), an empty name, a hero's level (`Default.Set("ulev", 5)`, as a hero's fields have no
  `Level`), or a hero's field on a unit that is no hero's, is a raw
  `Default.Set("id", value)` line with a short comment saying why, instead of leaving the object in the files. A list that repeats an entry is built by `Append`, and a list the
  game has for each level (an upgrade's requirements, a spell book's spells) comes across level by level, `At(2)`.
  Each value is held to the limits the build holds a class to, read from the same attributes: one the build takes only
  under `[BeyondLimits]` (a range, a length, a number of entries, a negative where the field allows 0 or more) gets it,
  and one it refuses even then (a choice World Editor does not list) keeps its object in the files, named with why. A list or reference that names an id no object of the map or the game has (an ability listing a buff `B031`
  that nothing defines) cannot be said by a class either: its object stays in the files, and `import` warns with the
  object, the field and the id. A reference of each level, such as a Water Elemental's summoned unit, comes across one
  level at a time, `Default.SummonedUnitType[2].Set<...>()`. A hero's life and mana come across as the totals the build takes
  back to the file's base fields. A name another class took gets the object's id added, its characters that no C# name
  can hold written `_`; a new buff whose
  extended tooltip holds a comma (its own or its base's) gets the text up to the first comma, which is what the game
  shows, since the build refuses a comma there.
- A map saved with its own tables (`Units\UnitData.slk` and the others, an SLK-optimised map) keeps its custom objects in
  them, and its object files hold only what the tables leave out: `import` says so in one note and does not read the
  tables, so the objects whose base is none of the game's stay in the object files (which need the tables, kept in the map
  folder) and the others are read as changes to the game's objects. Not checked against a real map beyond the notes.
- A protected map names few of its files (no `(listfile)`). `import` reads every file it can open, tries each path it
  finds written in them (a model's textures, a table's models, a `.toc`'s frame files) and the names of the game's own
  tables a map replaces, and copies what that names; it says how many files it found names for, and warns with the kinds
  and sizes of the files that stay unnamed, which are not in the project (the map is the only copy). The game's own list
  of file names is not used.
- The script becomes the Lua library `lua/old_map.lua`, a JASS script turned into Lua once. What Moonwell's own script
  makes is taken out: `main`, `config`, the placed units, items, regions, cameras and sounds, and the map's setup.
- `OldScript.cs` starts it when the game starts, as World Editor's `main` did: `InitGlobals`, `InitCustomTriggers`, then
  `RunInitializationTriggers`, so map initialization triggers run at the game's start, not while it loads. Moonwell's
  `main` replaces the old one, so what the old `main` did besides those three does not run: `import` warns when the
  script defines none of the three (a protected script, or a `main` inside an outer `do ... end`) and names the functions
  the old `main` calls that Moonwell's does not, which are to be moved to C# or called from `OldScript.OnGameStart`.
- A JASS name Lua cannot take is renamed, with every use of it, before the script is turned into Lua, and `import` lists
  each: `in` becomes `old_in` (`old2_in` if that name is taken). These are Lua's keywords JASS lacks (`do`, `end`,
  `for`, `in`, `nil`, `while`...), the globals of the game's Lua (`os`, `io`, `string`, `table`, `math`, `print`, `next`,
  `pairs`, `require`, `_G`...) and of Moonwell's compiled script (`System`, `typeof`, `CS`, and every name that begins
  with `Moonwell`), whether a global, a function, a local or a parameter. Strings and comments are left alone, but
  `ExecuteFunc("name")` follows the rename. Any other string that is a renamed name (a name given to a call as text) is
  left as it is and `import` warns of it: change it by hand. In C# the property is `Lua.OldMap.old_os`.
- `old_map.lua` starts with `---@bindings explicit`, so the build writes C# bindings only for what has `---@binding` in
  its comments: the three start functions and the `gg_dest_` destructable globals `OldScript.cs` names. A big JASS map
  would otherwise get bindings for every function and variable, megabytes of C#. The functions and variables of a JASS
  map keep their LuaLS type comments (`---@param`, `---@return`, `---@type`) for the editor, and a trigger's functions,
  and every function of a Lua map but the three above, are `---@private`. To call another function of the old script, or
  read one of its variables, from C# (`Lua.OldMap.udg_Gold`), put `---@binding` in the comments right above it in
  `old_map.lua`; the variable needs a `---@type` comment as well. When C# names one without it, the build fails with a
  `warning:` line saying which line of `old_map.lua` needs it.

To move a trigger, write it in C#, then delete its `Trig_` and `InitTrig_` functions and its line in
`InitCustomTriggers` from `old_map.lua`. A protected map, whose script is obfuscated or hidden, cannot be taken apart;
`import` says so. A map's own `Blizzard.j` or `common.j` does nothing in a Lua map.

### Only another map's terrain

`moonwell import <map> --terrain`, in a project's folder (or with the folder after the options), tells what taking
another map's ground would replace in `map.w3x/`. It changes nothing until you close World Editor and run it again with
`--write`. A protected map works too, as its script is not read. `--doodads` takes its doodads and destructables as
well, in place of the project's. `--stock` (since 0.42.0), with `--doodads`, writes each custom doodad, destructable and
dropped item with the stock object it is based on (see below). The preview does not need the project's Moonwell packages to be this `moonwell`'s
version: it warns and goes on (since 0.41.0).

| File in `map.w3x/` | What it holds | Taken |
|---|---|---|
| `war3map.w3e` | The ground: its size in tiles and where its corner is, its tileset and tiles, heights, cliffs and water | Always |
| `war3map.wpm` | Where units can walk, fly and build, with what the placed doodads and bridges change | Always |
| `war3map.shd` | The shadows, the doodads' among them; the game refuses one of another size than the ground | Always; removed when the other map has none that fits |
| `war3mapMap.blp` or `.tga` | The minimap image; the game cannot start a map without one | Always; kept when the other map has none |
| `war3map.w3i` | The playable size and margins, the camera bounds and the tileset, beside the players, forces and settings | Only those four |
| `war3map.doo` | The doodads and destructables, trees among them | With `--doodads` |

- The other map's fog, weather, light and water colour stay behind: they are settings in `war3map.w3i` too, and the
  project keeps its own.
- What World Editor placed in the project stays, in its file and at its place: units, items, start locations, regions
  and cameras, and the doodads unless `--doodads` replaces them. The command counts them, and names those the new
  playable area leaves outside, for you to move in World Editor. Positions in code (`Slot.Start`, a `Vector2`) are not
  checked. The project's own doodads replaced by `--doodads` take their `Placed.Destructables` members with them, so
  code that names one stops the build.
- Without `--doodads`, the other map's doodads still mark its pathing and shadows. World Editor makes the pathing and
  the minimap image anew when it saves the map, and the shadows when you have it calculate them.
- Doodads saved before 1.32 are written in the layout the project's `war3map.w3i` makes the game read. A destructable
  that drops from one of the other map's item tables drops nothing from it, as the tables stay behind; the command
  names each.
- **`--stock` (since 0.42.0)** makes the doodads and destructables come without the objects they depend on. It needs
  `--doodads`, as the placements are the doodads file's: this import takes no units or items, so there are none of
  those to change. Each placed doodad and destructable that is a custom object of the other map (one in its
  `war3map.w3d` or `war3map.w3b`) is written with the stock object its object data says it is based on, a custom object
  based on another custom one followed down to the stock one. A drop table placed on a doodad or destructable that
  names a custom item gets the item's stock base in the same way. A placement whose base cannot be found (an empty
  base, or custom objects based on each other in a circle) is left out, and a drop whose item has none is removed, with
  its table when that leaves it empty; neither is written with an id nothing has. The item tables of the other map
  itself are not taken, with or without the option (see above). It tells, with or without `--write`:

  ```
  note     --stock doodads: 3 given a stock type, 0 left out
  note     --stock destructables: 2 given a stock type, 0 left out
  note     --stock item drops: 3 given a stock item, 0 removed
  note     --stock doodad D001 -> LRrk (through D000): 2 placements
  note     --stock item I000 -> ratc: 2 drops
  warning  --stock doodad D002 has no base to give (its base is empty); 1 placement left out: D002_0001
  ```

  Only custom objects change: a stock object the other map changed keeps its id, and the report of what the project
  lacks still names it. Stock objects have their own variations and sizes, so check a doodad whose model differed in
  World Editor. Without `--stock` that report names the option.
- The doodads' object data and imported files do not come along. The command names what the project lacks: each new or
  changed doodad, destructable and dropped item, each whose id the project already uses for something else, and the
  models and textures they name. It also names files that replace the game's own, for doodads and, with or without
  `--doodads`, for the ground (a tile's texture in `TerrainArt\`). Import the whole map into a scratch folder
  (`moonwell import <map> Scratch`) to get them: files go into `assets/` at the same paths, and objects are declared
  with the same ids. A protected map may hide a file's name, so one it gives no name may be missing from the list.

### Another size for the ground

`moonwell resize <folder> <width> <height>` (since 0.39.0) makes the map's ground another size. The width and height are
in tiles, each a multiple of 32 from 32 to 480. That is the rule in War3Net's map factory, and 480 by 480 is the largest map
the game's notes here use; the limits are not checked in World Editor.
The folder is the project's, and may be left out in the project's own folder. Close World Editor first: the command
writes the map's files.

The ground's size is in several files, and the command writes them all, so they stay the same size:

| File in `map.w3x/` | What the command does |
|---|---|
| `war3map.w3e` | Keeps the corners that stay, byte for byte, but for the border marks, which follow the size (the old ground's border opened inside the new playable area has them cleared, see below). New corners are flat: height 0, no water, the map's first ground tile, cliff level 2, as War3Net makes a new map's ground |
| `war3map.wpm` | Keeps the cells that stay. The border's cells (not walkable, flyable or buildable) and the open ground's are set again by the new size. New cells are open ground, or border. The old ground's border inside the new playable area is opened by its terrain (see below) |
| `war3map.shd` | Keeps the shadows that stay. New cells have none |
| `war3mapMap.blp` or `.tga` | Draws the old picture over the ground that stays, the picture's average colour over the new ground, and black outside the playable area. It is 256 by 256 as before. The picture is written anew, so a BLP is encoded again |
| `war3map.mmp` | Moves each icon to the place of its start location or gold mine in the new picture, and removes one outside the playable area |
| `war3map.w3i` | Sets the playable area and the camera bounds. Nothing else in it changes |

- **The old ground stays at the bottom left, where it is in the world.** The ground's lower left corner does not move,
  and the new ground grows to the right and up, or is cut from the right and the top. So what is placed in the map
  stays at its place on the ground. A map made at the middle of the world, from 0, 0, is no longer in the middle after
  it grows. `moonwell new --size` centres the ground, as World Editor does for a new map.
- **`--anchor <place>` and `--offset <x>,<y>` (since 0.42.0) say where the old ground sits in the new one.** The
  offset is in tiles across and up (negative for left and down), from the anchor, which is `bottom-left` when not
  given, the placement above. The anchors are `bottom-left`, `bottom`, `bottom-right`, `left`, `center`, `right`,
  `top-left`, `top` and `top-right`: the old ground at that side or corner of the new one, `center` half of the
  difference in size from the corner. The old ground and everything placed on it stay where they are in the world,
  whatever the place, so positions in the map's code and triggers stay right; the new ground's lower left corner moves
  instead, by as many tiles as the old ground sits from it, and the ground, pathing and shadows are copied to their
  new place. `--anchor center` keeps a map centred on 0, 0 centred, where the default grows it to the right and up. The
  offset, with the anchor's share, is a multiple of 32 tiles, as the sides are, and may put the old ground only inside
  the new one: from 0 to the growth of the side, or when a side gets smaller, from the shrink to 0 (cutting from the
  left or the bottom, not from the right and the top). Anything else is refused, naming the allowed range, and
  nothing changes. Things the new ground leaves outside stop the command or are removed as above. The cliff doodads
  are placed by cells from the corner and follow the ground. Seen in the game (12-12, Warcraft III 3.0.1.24371, two
  hidden runs that only printed): the template map (64 by 64 tiles, centred) with marks made in its files first, resized
  to 128 by 128 with `--anchor center` and to 128 by 160 with `--anchor center --offset 32,-16`. The game loaded and
  started both. The world bounds, the playable area and the camera bounds were as the command reported: the 128 by 128
  stayed centred on 0, 0, and the other ran from -12288, -8192 to 4096, 12288. Raised ground corners, unwalkable cells,
  a placed unit, a start location, a region and a camera were each at the world position they had before the resize.
  The new ground was flat and walkable, and its outermost cells were not. Not seen: the minimap's look, the shadows,
  and World Editor opening such a map.
  `moonwell resize map 480 480 --anchor center` for a map of 160 tiles is `--offset 160,160`.
- **The old ground's border is opened (since 0.43.0).** A map's ground has an unplayable border around its playable
  area: its corners are marked as border in `war3map.w3e` (two marks: the edge mark, and the boundary flag of the
  corner's flags) and its pathing cells are blocked in `war3map.wpm`. When the new ground is larger, the old border
  lies inside the new playable area, as a ring that is not walkable, unless the command opens it. By default it
  does, wherever the old border lies inside the new playable area: both marks are cleared on those corners (only the old margins' corners: a boundary the mapper painted inside the
  playable area stays, with its cells), and a
  cell is opened (set to open ground, as new ground's cells are) where the terrain under it is plain land. The new
  ground's own margins stay a border. The terrain tells a cell's pathing only roughly, so a tile of the old border
  stays blocked where its corners lie on more than one cliff level (a cliff), carry a ramp or are water: it keeps
  the border's pathing, and a blighted tile is opened for walking with the blight flag (0x20, from the format, not seen
  in a file), so the living cannot build on it, as Moonwell's `Cliffs` setting also leaves a cliff blocked, and walkable ground
  between a cliff and a ramp has to be opened in World Editor or with the map's own pathing code. The command's report
  says how many cells it opened and how many it left blocked, and why: `note: the old ground's border inside the new
  playable area: border marks cleared on 1392 corners, opened 22272 cells of the old border, left 0 blocked` (the
  template map, 64 by 64 tiles, made 128 by 128 with `--anchor center`). Where the old ground sits at the bottom left
  (the default place), only its top and right border lie inside the new ground, and the left and the bottom stay the
  new border. `--keep-border` (since 0.43.0) leaves the old border as it was, marks and blocked cells, where it lies inside the new
  playable area, for a map that wants the ring. **Placed things in the old border are not touched:** a doodad, a
  destructable or a unit that blocks pathing there (a tree line, a gate, a pathing blocker) still blocks, and a
  region or trigger that holds units in the old border is as it was; move or remove them in World Editor, or run the
  command with `--drop-outside` only for what the new ground leaves outside. Seen in the game (12-13, 3.0.1.24371): the
  template map made 128 by 128 with `--anchor center` read walk, build and fly open at every point sampled across the
  old border, and a footman ordered across it arrived on all four sides; with `--keep-border` the same points read
  blocked through the old margin, and the footmen stopped at it. Not seen: an old border that holds a cliff, a ramp,
  water or blight (the stock map's is plain land), the minimap and the shadows.
- **The margins stay.** The tiles of border at the left, right, bottom and top stay as the map has them (6, 6, 4 and 8
  in World Editor's new map), so the playable area is the new size less them. The camera bounds are the playable area
  less the camera's own margins, as World Editor writes them. A custom camera bound in `war3map.w3i` is written anew
  from the margins. A `CameraBounds` in the map class still replaces the playable area at every build, so check it.
- **Things the new ground leaves outside stop the command.** It lists the start locations, units, items, doodads,
  destructables, cliff doodads, regions and cameras outside the new ground, and changes nothing. Move them in World
  Editor, or run it again with `--drop-outside`: it removes them, and cuts a region the edge crosses to the edge. Those
  inside stay. Positions in code (`Slot.Start`, a `Vector2`) and the start positions in `war3map.w3i` are not checked.
- A map without `war3map.wpm` or `war3map.shd` gets none. A pathing or shadow file that is not the size of the ground
  stops the command, naming it.
- A ground of the same size is left as it is.
- The command makes the files only. A resized map loading, its bounds, the camera, the placed things and the border's
  pathing were seen in the game (above). **Not checked:** the minimap's look, the shadows, and World Editor opening a
  resized map. Open the map in World Editor to see the ground and calculate the shadows again if you want them to
  follow doodads.

## C# the game's Lua cannot run

Moonwell turns your C# into Lua with CSharp.lua, and the game runs the Lua. A few C# forms stop the compiler, write
Lua that does something else, or call a library function the Lua core does not have. The analyzer rejects most of them
as errors with their line, so the map does not build and then fail on the screen. `[SyncUnchecked]` does not silence
them, `decimal` included, because the Lua cannot run them anywhere; a `#pragma warning disable` does, and the map then
fails in the game (the build's list of what is turned off names it; see The build). The list comes from about 770
checks in 60 programs, run on .NET and in Lua with what they printed compared, and from later checks of the compiler
Moonwell builds with.

| Rule | Rejects | Write instead |
|---|---|---|
| MW0005 | `decimal` (`long`, `ulong`, `uint` and `double` are under Multiplayer) | `int` or `float` |
| MW0023 | `static abstract`; one class implementing `IG<int>` and `IG<string>` | a method; an ordinary class |
| MW0025 | a `ref` return, `ref int r = ref First(a)`, a ref reassignment `r = ref other` | a ref local of the element itself (`ref int r = ref a[i]` works), or a new ref local |
| MW0028 | a `char` or an enum (or its nullable) turned into an `object`, `Enum`, `IComparable` and the like: `object o = Color.Green`, a `List<object>` or `object[]` of them, an `object` parameter of a method that is not one of `string`'s, `StringBuilder`'s or `Console`'s text methods, `foreach (object x in colors)`, `Cast<object>()`, `Enum.GetValues(typeof(Color))`, `colors.GetValue(1)` and `colors.GetEnumerator()` on an array of them, `green.Equals(5)`, `green.CompareTo(5)`, a `char?`'s `ToString()`, and a list of enums or of nullable enums or chars given to `string.Join` (all only the number in the game's Lua: `5`, `97`) | `.ToString()` for its text, `(int)` for its number, `Enum.GetValues<Color>()`, `colors[1]`; `"a" + green`, `$"{green}"`, `string.Format`, `string.Join(",", green, red)`, `string.Join(",", Enum.GetValues<Color>())` and `StringBuilder.Append(green)` show the name; `Equals` and `CompareTo` with a `Color`, `HasFlag`, `Enum.IsDefined(typeof(Color), green)` and `Enum.GetName(typeof(Color), green)` are right |
| MW0030 | a library member the Lua core lacks: threads (`Task`/`await`, `Thread`, `Monitor`, `Lock`), what is random on each machine (`Guid`, `Random.Shared`, LINQ `Shuffle`), reflection (`Exception.Source`, `Delegate.Target`, `GetUnderlyingType`), `FormattableString`, `string.Create` and `string.Normalize`, `char.ConvertFromUtf32`, `Enum.ToObject`, the generic `Enum.IsDefined(value)` and `Enum.GetName(value)`, attributes read while the game runs (`GetCustomAttributes`, `IsDefined`, which find none), and the static methods of `int` and `float` but `Parse`, `TryParse` and `int`'s bit counts and rotations (`int.Clamp`, `float.Lerp`), and `DateTime`, `DateTimeOffset` and `TimeSpan`, whose 64-bit ticks the game's integers cannot hold | a `Timer`, `Natives.GetRandomInt`, `Math` (`Math.Clamp`), `RealTime`, a cast (`(Color)5`), `Enum.IsDefined(typeof(Color), value)`, a field or a const for what an attribute would say |
| MW0032 | `Enum.Parse(typeof(Color), text)` (gives the number) | `Enum.Parse<Color>(text)` |
| MW0035 | `data as unit`, `data is unit`, `case unit u` from an `object`, a `widget` or a `T`, a cast to a `T` limited to handles, `widgets.OfType<unit>()` and `widgets.Cast<unit>()`: a game handle fails every check for its type | a cast (`(unit)data` and `foreach (unit u in widgets)` work), a field or variable of the handle's type |
| MW0042 | `float.NaN` and `double.NaN` (1 in the game), `IsNaN` (never true), `PositiveInfinity`, `NegativeInfinity`, `IsInfinity` and `IsFinite` (`1 / 0` is 2^127 there) | a `bool` or a `float?` for no value, `float.MaxValue` for no limit, a test before dividing |
| MW0056 | `new Dictionary<Quest, int>()` or `new OrderedMap<Quest, int>()` where `Quest` is a class of the map's with static setup, a static field given a value that is no constant or a static constructor: the setup runs while the script loads, and the map can stop there with nothing on the screen (see The build) | the static field in another class or set on first use, or another key; a `HashSet` or an `OrderedSet` is fine |
| MW0060 | a struct's field or auto-property given a value where it is declared (`public int X = 5;`), and a struct's constructor without parameters: in the game's Lua every `S` has the value, `default(S)`, a new array's items and an unset field too, where .NET has 0, and `new S()` skips the constructor's body | the values set in a constructor that takes parameters, or a class; a `record struct S(int X, int Y)` is fine |
| MW0061 | a `char` from 0x80 up written as a constant: `'é'`, `'→'`, `(char)233`, a `const char` (the Lua's text is bytes: one from 0x80 to 0xFF is a single byte that is no letter, so made into text it is a wrong byte, and `Split('é')` and `Contains('é')` never match; one from 256 up is made into text as its UTF-8, joined too since the fork's 2.0.4-moonwell.33; `text[i]` and a `foreach` over text give bytes, so `text[i] == 'é'`, a `switch` on such a char and `Count(c => c == '→')` never match either) | a string: `text.Split("é")`, `text.Contains("é")`, `sb.Append("é")`; a letter inside a string, and a `char` read from a string, are fine |
| MW0062 | a `/* */` comment whose first `[` opens a Lua long bracket closed later in it (`/* t[[1]] */`, `/* [=[ a ]=] */`): CSharp.lua writes what stands between the brackets into the script as Lua, so the script stops loading or runs it | a `//` comment, or the brackets parted (`[ [`); a comment between a type's members or inside an expression is left alone; Lua written on purpose (`/*[[ print(1) ]]*/`, which the game runs and .NET skips) under `#pragma warning disable MW0062` around the comment, which the build lists with what is turned off |
| MW0063 | a private static field, property, event or method of a generic type named through the type with other type arguments than its own, inside it: `Pool<int>.count` or `Pool<string>.Take()` in `Pool<T>`: the Lua keeps it only in the code of the type's own, so the read, write or call stops the script | the member `internal`; through its own type parameters (`Pool<T>.count`) it is fine, and so is a constant |
| MW0064 | an enum or `char` given to a type parameter of a generic method or type of the map's own whose code makes it into text (`static string Show<T>(T v) => "v=" + v;` called with `Color.Green` or `'a'`): there it shows its number (`v=5`, `v=97`), and with `where T : Enum` the script stops | the text given: `Show(Color.Green.ToString())`; .NET's own generic types and LINQ show the name |
| MW0065 | an interpolated string given to a `StringBuilder`'s `Append` or `AppendLine` that reads that builder after other text (`sb.Append($"[{sb.Length}]")`): C# has appended the text before the hole when it reads it, the game's Lua makes the whole string first | the builder read into a local before the call; `Insert`, and a first hole, are fine |

MW0044 is about names, and the Lua is why: there a namespace's first name and a type in no namespace are globals, beside
the natives, and each type is a table where the Lua keeps keys of its own. A native is written `_G.Cos(x)`, so a method,
local or parameter called `Cos` takes nothing's place, and `xs.Select(Natives.Cos)` works. A name like one of the Lua's
own keys (`@base`, `@class`, `__index`, ...) is given another name in the Lua, which the code follows, so any member,
nested type, enum member, record property or parameter may have one; only a nested type's `Type.Name` shows the other
name (see below).

| It rejects | In the game | Write instead |
|---|---|---|
| `namespace Rect`: a first name that is a native or a function of Lua | the script stops while it loads | another name; `MyMap.Rect` is fine |
| a type in no namespace named like a native, or like `math`, `string` or another global | the same | a namespace |
| a type with the full name of one of Moonwell's, such as `Moonwell.Hero` | the build's Lua step or the script stops | another name or namespace |

A type in a namespace passes.

The analyzer does not see these, so they build and then go wrong in the game:

| Form | In the game | Write instead |
|---|---|---|
| a struct of your own that can change, copied with its collection (`ToArray()`, `Clone()`, `[.. list]`) and then changed in place (`copy[0].X = 9`), changed by a method called on a `foreach` variable or straight on a List's element or on what a call gives back (`list[0].Move()`, `list.First().Move()`), or changed in a named method the collection calls (`list.ForEach(Move)`) | not copied: both hold the same struct, so a change to one is a change to the other | a `readonly struct`, made new to change it, or a class; a copy in a variable of its own (`var c = list[0];`) and a lambda (`list.ForEach(p => ...)`) are safe |
| a `for` bounded by a collection's `Count` whose body changes that collection's size through an alias (`var l = list; l.Add(x)`), through another method that adds or removes, or through `?.` (`list?.Add(x)`) | the compiler sees a call of `Add`, `Remove`, `RemoveAt`, `Clear`, `Enqueue`, `Dequeue`, `Push`, `Pop` and the like straight on the collection (or a key set on a dictionary) and writes a `while` that reads the bound on every pass, as .NET does; in these three it writes a numeric Lua `for`, which reads the bound once before the first pass: an added element is never visited and a removal without `i--` leaves the loop reading past the end | a `while` that reads the count on each pass, or a loop over a copy (`list.ToList()`) |
| a `null` after a number, `bool` or `char` in a `+` chain: `"a" + true + null` | the build stops at its line: "CSharp.lua cannot compile this code" | leave the `null` out |
| a later value in one `using` throwing while it is made (`using Res a = new Res(), b = Fail();`) | `a` is not disposed | a `using` of its own for each |
| an `abstract` property read by its bare name or through `this.` in the class that declares it (`abstract string Kind { get; }`, then `Kind` in that class) | nil: the class's own override is never asked | a `virtual` property with a body (`virtual string Kind => "";`) |
| an `out` variable declared after the first test of a `||` chain and read by a later test of it (`if (a == null || !map.TryGetValue(k, out var v) || v > 3)`) | the later test reads nil, so the condition is true | the tests before it in a condition of their own |
| `Length`, an index (`text[i]`), `IndexOf`, `Substring`, `ToUpper` or `ToLower` on text holding a letter from 0x80 up (`"café"`, `"ÄÖ"`) | they count and change bytes: `"café".Length` is 5, `"éa".IndexOf('a')` is 2, `"éa"[0]` is half a letter, and `ToUpper` and `ToLower` leave such letters as they are | keep such text whole (show it, join it, compare it whole), or work on ASCII text |
| a `char` from 0x80 to 0xFF made from a number while the game runs (`(char)n`) and then made into text (joined, in a hole, `ToString()`, `StringBuilder.Append`, `string.Join`) | one byte that is no letter | a string; one from 256 up is written as its UTF-8 |
| a `char` from 256 up made while the game runs and compared with one read from text (`text[i] == c`, a `switch` on `text[i]`, a dictionary keyed by the chars of a text), or given to `char.Parse` | never equal, as a char read from text is a byte; `Parse` throws. `char.IsLetter`, `IsUpper`, `IsLower`, `ToUpper` and `ToLower` of a char made from a number are .NET's since Moonwell 0.37.0, and `IsDigit`, `IsNumber`, `IsPunctuation`, `IsSymbol` and `GetNumericValue` since 0.38.0 | compare text with text (`text.Contains("→")`) |
| half a surrogate pair in a string (`"\uD800"`) | the text is UTF-8 bytes, which cannot hold it: the length and the chars differ | whole pairs only (`"😀"` is fine) |
| an anonymous object made into text (`new { X = 1 }.ToString()`, `$"{a}"`) | `System.AnonymousType` | text of your own (`$"{a.X} {a.Y}"`) or a `record` |
| a record's `ToString` where the record has a public field, or a property that is not public or is static | the field is left out, and the other property is shown | properties for what `ToString` shows, or a `ToString` of your own |
| `==` or `!=` on two values held as `object` (`object a = 1, b = 1; a == b`) | compares the values: two equal numbers, bools or strings are equal, where .NET compares the references (`false` for two boxed `1`s) | `Equals`, or the typed values compared |
| `Max` or `Min` with a selector to a nullable (`xs.Max(x => (int?)x.Level)`) of an empty sequence | throws "NoElements" where .NET gives `null` | `xs.Any()` tested first |
| `int.MinValue / -1` | gives a number where .NET throws `OverflowException` | a test for `-1` before dividing |
| an expression tree or `IQueryable` (`Expression<Func<int, int>> e = x => x + 1`, `AsQueryable()`) | the lambda is a plain function, so `e.Compile()` fails, and `Queryable` is missing | a `Func<...>` and `IEnumerable` |
| an enum or a `char` property of a record, shown by the record's `ToString` (`$"{shape}"`) | its number: `R { K = 1, C = 99 }` | a `ToString` of your own, or a `string` property |
| an event with its own `add` and `remove` in a generic type, named by its bare name from a type nested in it (`Moved += ...` inside `G<T>.Inner`) | the script does not load: "syntax error near '='" | the event through the outer type (`G<T>.Moved += ...`), or a method of the outer type that adds the handler |
| a class, struct or record that implements an interface declared inside it (`class Door : Door.IOpen { public interface IOpen { } }`) | the build stops: "CSharp.lua cannot compile this code", with no line | the interface declared beside the type |
| a nested type named like a key of the Lua (`class __index`, `class @base`) | it works, but its `Type.Name`, `GetType().Name` and `FullName` show the Lua's name, `__index_` | another name where the type's name is shown |
| a `float` made into text in exponent form (`1e20f.ToString()`, `3e30f.ToString()`) | a small `e`, and in the Lua the tests run three digits: `1e+020`, `3e+030`, where .NET writes `1E+20`, `3E+30` | `ToString("F2")` and the like, or numbers in range |
| `char.CompareTo` (`'c'.CompareTo('a')`) | -1, 0 or 1, where .NET gives the difference (2) | `c - 'a'` for the difference |
| the `ToString()` of an empty `ReadOnlySpan<char>` (`ReadOnlySpan<char>.Empty`, `default`) | the type's name, where .NET gives `""` | test `IsEmpty` first |
| a nullable enum cast to `object`, or an enum cast to `Enum` or `IComparable`, then joined with `+` or put in a hole (`"x" + (object)maybeColor`) | its number; with a plain enum or `char` cast to `object` there it is the name | the value without the cast, or `.ToString()` |
| a record that also implements `IEquatable<int>` (or another type) with an `Equals` of its own | `Equals` of an equal record through `IEquatable` of the record is `false` | a method of another name for the other comparison |
| the `P` format (`0.256f.ToString("P1", CultureInfo.InvariantCulture)`) | `25.6%`, where .NET gives `25.6 %` | `(x * 100).ToString("F1") + " %"` |

What works is most of the language: classes, structs, records, primary constructors, interfaces and default methods,
generics with constraints, enums as text where MW0028 and MW0064 let them through, delegates, events, `switch` statements and expressions, patterns of every
kind, tuples, ranges and indexes, `??`, `?.`, collection expressions, `foreach` over every collection, `yield`, lambdas
and closures, `ref`/`out`/`in` parameters and ref locals, `params`, `checked`, `lock`, string interpolation, `List`,
`Dictionary`, `HashSet`, `Queue`, `Stack`, arrays and most of LINQ. `float` and `int` arithmetic is the game's, see
MW0005; its floats have no NaN or infinity to rely on (MW0042), and a raw `MathF.Sqrt` is off by up to 2 parts in
100,000 (Maths).

## Assets

A file in `assets/` goes into the map at the same path: `assets\war3mapImported\Fire.mdx` is
`war3mapImported\Fire.mdx` to object data and code. A file at one of the game's own paths replaces the game's.

A folder named `unpacked`, anywhere in `assets/`, stays out of the map: the build does not pack it, name it in the import
list or read it, so downloads and source art can sit beside the files made from them, as
`assets\game\unpacked\FootArcher and Derivatives.zip`. Its files may have any name. A path that object data or code
names in it is warned of as missing, as for a file the map does not have.

- A PNG goes in as a BLP, the game's texture format, at the same path: code and object data name
  `war3mapImported\BTNFire.blp` for `assets\war3mapImported\BTNFire.png`. Each side must be a power of two (64 by 64
  for an icon), and a see-through part stays see-through. A PNG and a BLP of the same name are refused. A name that
  is not ASCII, a PNG the build can't read or whose side is not a power of two, and a second file of one name in the map
  are each a mistake: the build copies on past each one, then stops and names them all.
- An icon whose name starts with `BTN` or `PASBTN`, a PNG or a BLP, gets the grey copy a disabled button shows: the
  game reads it from `ReplaceableTextures\CommandButtonsDisabled\DIS` and the icon's file name, wherever the icon is,
  and without one shows the icon in colour (seen). The build makes it the way the game's HD copies are, unless
  `assets/` or the map has one there. Two icons with one file name in different folders share one copy, and the build
  warns of it.
- Pieces of a texture, colours, a round cut and a bar's steps are copies the build makes, listed in a `.looks.csv`
  beside the texture. The game tints and cuts a texture only in simple frames, a layer of their own that covers a label
  in `Screen.Add` and sits under every frame in `AddOver` (seen), so Moonwell's frames draw copies instead. A row is one
  copy, made at the texture's path with the row's name after it, and code names it through `Looks`, written before the
  compile as `Data` is ([Data files](#data-files)), so a wrong name is a compile error:

  ```
  assets\war3mapImported\UI-TargetingFrame.looks.csv      assets\war3mapImported\UI-StatusBar.looks.csv
  Name,Left,Top,Right,Bottom                              Name,Color,Bar
  PlayerFrame,0.855,0.0625,0.102,0.664                    Life,00ff00,yes
  ```

  ```csharp
  frame.Add(new Image { Texture = Looks.UITargetingFrame.PlayerFrame }, 0, 0, 193, 77);   // Screen.DesignHeight = 768
  frame.Add(new ProgressBar { Texture = Looks.UIStatusBar.Life, Value = 0.5f }, 106, 41, 119, 12);
  ```

  - `Left`, `Top`, `Right` and `Bottom` cut a piece, each a share of the texture from 0 to 1, as WoW's TexCoords; left
    greater than right mirrors it, top greater than bottom turns it over. The piece is stretched to the next power of two
    of its size in pixels, so an image sized as the piece shows it as drawn. With none of them, the copy is the whole
    texture.
  - `Frames` (since 0.35.0) cuts a sprite sheet: a row `Run,7` makes 7 copies of equal columns of the texture, `Looks.Logo.Run0` to
    `Run6`, and `Looks.Logo.Run` is the array of them, for an `AnimatedImage`'s `Frames`. The sheet may have any size
    (1792 by 256 gives 7 frames of 256 by 256) and, being cut and not used as it is, is not packed into the map. The
    row has a `Name`, `Frames` and `Color` or `Round` only; a frame is stretched to the next power of two of its size.
  - `Color` multiplies the copy by a colour, as WoW's `BarColor` does a grey bar: `00ff00` is green.
  - `Round` set to `yes` cuts it round, a circle inside the square with a soft edge one pixel wide, for an icon in a ring.
  - `Bar` set to `yes` also makes 63 copies of its left part, in 64ths: a `ProgressBar` given that look shows the one
    nearest its share, so the texture is cut over the filled share, not squashed. Its path ends in `.Bar.blp`.
  - With no texture of its name in `assets/` or the game, each row is a flat colour, a `Name` and a `Color` only:
    `Flat.looks.csv` with the row `Backing,000000` gives `new Image { Texture = Looks.Flat.Backing, Alpha = 128 }`.
  - A `.looks.csv` at one of the game's icons copies the game's own, from its Classic files:
    `assets\ReplaceableTextures\CommandButtons\BTNFootman.looks.csv`. `Looks.Round(path)` gives the round copy of a
    listed icon, else the path as it is, for an icon read while the game runs, as a selected hero's.
  - `Of` asks for a round copy of many icons in one row, with no texture beside the table, so it can have any name, as
    `assets\Icons.looks.csv`. Its row has a `Name`, `Of` and `Round` only:

    ```
    Name,Of,Round
    Round,objects,yes
    Round,war3mapImported\Wolves,yes
    ```

    `objects` is every icon of the map's object data: of the units, items, abilities, buffs and upgrades declared or
    made in World Editor, and of the standard ones its code names or that are placed on the map. Many standard units
    have another icon in each graphics mode, and each gets its copy. It reads the game's files, so it needs the game
    installed. A folder is one in `assets/`, with those inside it. A standard unit only the game brings in, as one
    trained by a standard building, is in neither: name its class in code or give its icon a table of its own.
    A command button's icon (its name starts with `BTN`) is cut inside its border, 4 pixels of 64, which would show at
    the circle's four sides (seen); any other icon, as a `PASBTN` one, is cut whole. In an icon's own table, the sides
    0.0625, 0.0625, 0.9375 and 0.9375 cut the border off.
  - An icon with a round row in its own table keeps that copy, and each other icon gets one copy, the first row's that
    takes it. `Looks.Round(path)` and a Kit `UnitFrame` with `RoundPortrait` find them all. The copies take room in the
    map: about 15 KB for an icon of 64 by 64, 50 KB for one of 256 by 256, as some Reforged icons are.
  - A column the table does not have, a share outside 0 to 1 or a colour that is not six hex digits is a mistake. As
    for the files in `data`, the build names every mistake of every looks and models table, each with its line and
    column, and then stops. A folder `Of` names that is not there, or the game's files not readable for a row with `Of`
    of `objects`, is one of them too, for each such row. The table itself is not packed, and its
    texture is not listed as unused.
- A `ModelView` shows copies of the game's models, which the build makes as a `.models.csv` anywhere in `assets/` lists
  them. A row is one copy, made beside the table, and code names it through `Models`, written before the compile as
  `Looks` is:

  ```
  assets\Portraits.models.csv
  Name,Model,Facing,Color
  Footman,Units\Human\Footman\Footman.mdx,30,Blue
  ```

  `Models.Portraits.Footman` is that copy.

  - `Model` is the path of one of the game's Classic models (`moonwell game find Units\Human\Footman` lists a unit's
    files). The build reads it from the game, so it needs the game installed. It copies the game's own models
    only: a path where the map has a model of its own, an HD model, or a model with no Stand animation stops the
    build, naming the line.
  - `Facing` is how many degrees the model turns from facing the player, to the right of the screen; a negative number
    turns it to the left, 180 shows its back, and 0 is the default.
  - `Color` is the team colour, a name of `PlayerColor`; red unless set. For another colour or facing, add a row.
  - The copy is the Classic model in Classic and Reforged graphics alike, with no light on it. Its particles, ribbons,
    lights, sounds and footprints are taken out, and a hero's glow is not drawn. Its Stand is put first, as a frame
    plays a model's first animation, which for some models is a walk (seen). Its height is measured as that Stand
    starts, without the glow, so what it carries counts: the Blademaster's banner makes him look smaller.
  - The Footman, Paladin, Knight, Grunt, Blademaster, Archmage and Frost Wyrm stand or fly whole in classic graphics.
    The Town Hall shows whole but looks squished. In Reforged graphics only earlier copies were seen, before the Stand
    was put first: those seven showed well there. The Wisp, seen only in those copies, is a faint glow in both. So
    look at a building, or a unit made mostly of effects, in the game before you rely on it.
  - A copy is about as large as its model, 30 to 310 KB for those before the map is packed.
- A model has to be made for the graphics the map is played in. An HD (Reforged) model draws nothing in Classic
  graphics: the unit keeps its shadow, life bar and icon and has no body, and neither the build nor the game says so
  (seen). A Classic model shows in both. An HD model is told by its textures, a diffuse, a normal and an ORM map for
  each part; the MDX version does not tell them apart. A Classic model's own textures can be `.blp` or `.dds` (seen).
  A map set to Reforged only in World Editor's map options is drawn in Reforged graphics whatever the player has
  chosen (seen).
- A unit's voice comes from its sound set (`UnitSoundSet = "HeroTaurenChieftain"`), and a map cannot add a set: the
  game reads its sound tables from its own files only (seen). For a voice of the map's own, give the unit a set the
  map uses nowhere else and replace that set's files. `moonwell game find Units\Orc\HeroTaurenChieftain` lists them
  (`HeroTaurenChieftainWhat1.ogg` and so on), and a `.flac` of the same name in `assets/` at that path replaces the
  line (seen). Every unit with that set then speaks the new lines, and the set decides how many lines of each kind
  there are.
- The build warns of a path that object data or the map's code names (a texture, model or sound) that neither the game
  nor the map has, naming the class and field (`Sample.Arthas: uico`) or the type whose code has it. As in the game, a file
  under another extension of its kind counts: `.mdl` and `.mdx`; `.blp`, `.dds` and `.tga`; `.wav`, `.flac` and `.ogg`.
- The check splits a text that lists paths at its commas (`"a.mdl,b.mdl"`) and checks each. A destructable's or
  doodad's model counts as there when the game has the path itself or every variation file: the variation's number goes
  before the extension (`RuinsArchway0_.mdl` is read as `RuinsArchway0_0.mdx` up to `_2.mdx`, for the number of
  variations the object sets in `bvar` or `dvar`; one that sets none is checked for variation 0 only; seen in a map,
  not in the game facts). It also checks the objects the map keeps in its object files (`war3map.w3u` and the others)
  that no class declares, naming the file, the object and the field (`war3map.w3u h000: umdl`), and the object data in
  `assets/`: an `.slk` or `.txt` file at one of the game's paths (`assets\Units\HumanUnitFunc.txt`), which replaces the
  game's file, naming the file, the row and the column or key.
- It warns the same way of a texture that an `.mdx` model in the map names and neither the game nor the map has,
  naming the model: a model's textures must be in `assets/` at the exact paths the model has for them.
- The build also lists the textures, models and sounds in `assets/` that nothing in the built map names: not the
  code, object data, a model or a frame file. It leaves them in the map, as a path the code puts together while the
  game runs (`"BTN" + name + ".blp"`) is not seen. A file at one of the game's paths, a grey copy and a model's
  `_portrait` are not listed.
- The build names every file from `assets/`, and each BLP and grey copy it makes, in the built map's `war3map.imp`,
  World Editor's list of imported files, after the entries the map in `map.w3x/` has there. The game does not read the
  list. World Editor does: it shows a green icon for a file the list does not name, and its save drops the file (seen).
  So the built map can be opened in World Editor to look at, with its models and icons. A save there still writes the
  script anew from the triggers, without the map's code. For the map in `map.w3x/`, see `moonwell objects --to-map`
  ([The build](#the-build)).

## The build

`moonwell build` builds the map in the current folder into `build\MyMap.w3x`; `moonwell run` builds it and starts the
game with it. Both make a development build: it checks the values Moonwell receives and keeps the Lua readable.
`--release` makes the release build. `moonwell run --game <exe>` names the game when it is not in its usual place.
`--graphics <classic|reforged|0|2>` (on `run`, and on `watch --run`) starts the game in that graphics mode, as the game's own
`-hd 0` or `-hd 2`; 2 is Reforged, which reads the Definitive Edition art. The game saves the mode to its settings, so it
stays for the next game.
A second build of the same map started while one runs (a `watch` and a `run`, say) waits for the first to end and
says so.

A build shows a checklist of its steps (Compile C#, Read objects, Compile to Lua, Pack the map), with a spinner on the
running one and each one's time. A map with build code has one more step first, Run build code. The build's notes show under the step that made them. Errors and warnings show
once each, with the file and line an editor jumps to, and those from the Lua step read like the C# compiler's. A
failed build's errors go to the error output. `--verbose` adds every line of the build, `dotnet build`'s among them.
Output that is no terminal (CI, a file), or a terminal with `NO_COLOR` set, gets the same checklist as plain text.

Every other line the tool prints has the checklist's look. What a command did follows a green tick (`✓ Deleted
build\`). A `note`, a `warning` or an `error` opens with that word in its colour. A list, such as the one
`moonwell objects` prints, is columns. Outside a terminal the words are the same, without the colours.

`moonwell` alone, in a terminal, lists the commands to pick from. Arguments the tool does not understand (an unknown command or
option, a missing name) get an `error` line saying what is wrong, then the commands and what each takes, and the tool
ends with 2.

| Command | What it does |
|---|---|
| `moonwell new <name> [--namespace <Name>]` | Makes a map project in a new folder of that name; the project file's name and the code's namespace come from the name (`peasant-life-moonwell` gives `PeasantLifeMoonwell`), or `--namespace` gives the namespace (since 0.38.0); prints the folder's full path |
| `moonwell new <name> --size <width> <height>` | The same, with the ground that size in tiles, 32 to 480 in steps of 32, centred (since 0.39.0) |
| `moonwell resize [folder] <width> <height> [--drop-outside] [--anchor <place>] [--offset <x>,<y>] [--keep-border]` | Makes the project's ground another size, in its ground, pathing, shadows, minimap and bounds together; `--drop-outside` removes placed things the new ground leaves outside, where it stops without it (since 0.39.0); `--anchor <place>` and `--offset <x>,<y>` place the old ground in the new one, in tiles from the lower left by default, the old ground staying where it is in the world (since 0.42.0); `--keep-border` leaves the old ground's border as a ring where it lies inside the new ground, where it is opened by default (since 0.43.0; [Another size for the ground](#another-size-for-the-ground)) |
| `moonwell import <map> <name>` | Makes a map project from an existing map ([Old maps](#old-maps)) |
| `moonwell import <map> --terrain` | Tells what another map's ground would replace in `map.w3x/`, and replaces it with `--write`; `--doodads` takes the doodads too, and `--stock` with it gives custom doodads, destructables and drops their stock objects (since 0.42.0) ([Only another map's terrain](#only-another-maps-terrain)) |
| `moonwell watch` | Builds, then builds again each time a file of the project changes (the code, `assets/`, `map.w3x/`), until Ctrl+C; a failed build is shown and the watch goes on |
| `moonwell watch --run` | The same, starting the game with the map after each build, and closing the game it started before the next |
| `moonwell clean` | Deletes `build/` |
| `moonwell migrate objects [folder] [--write]` | Rewrites the map's object classes from the shape 0.42.0 declared them in to `Default` (since 0.43.0): lists each change, and ends with 1 when anything would change; `--write` makes the changes in place, keeping each file's line endings and encoding, and a second run changes nothing; what it cannot change it lists for the hand ([Migrating from 0.42.0](#migrating-from-0420)) |
| `moonwell objects` | Lists the map's classes of object data, a line each: its id, its kind, the class and the standard object it is based on |
| `moonwell objects --to-map` | Builds, showing the checklist, then writes the built object files, the files from `assets/` and the list that names them into `map.w3x/`, so World Editor lists the objects declared in code and shows their models and icons; close World Editor first |
| `moonwell game find <path>` | Says whether the game has a file, by the storage path it is read from (`moonwell game find Textures\HeroFarseer.blp`). A folder, or a path with `*`, lists the files there (`moonwell game find Units\Orc\HeroTaurenChieftain`). A texture named with a tileset's letter in front, as Hive models name a tileset's own textures (`ReplaceableTextures\Splats\N_HumanTownHallUberSplat.blp`), is found last in that tileset's files without the letter (`War3.w3mod:_tilesets/n.w3mod:ReplaceableTextures/Splats/HumanTownHallUberSplat.dds`); `moonwell mdx`, the build's texture warnings and Moonwell Editor's preview find it the same way |
| `moonwell game extract <path>` | Writes the game's file into the current folder, under the name the game stores it by; `--out` names the file or the folder instead. A folder, or a path with `*`, writes every file there at its game path, so `--out assets` puts each where the map would replace it |
| `moonwell game scripts` | Writes the game's `common.j` and `Blizzard.j` into the folder the build keeps them in for this build of the game, and says which. Use it when the build cannot write there (a sandboxed shell that denies renaming a file): it writes each file directly, over one already there. `--out <folder>` writes under that folder instead, a cache root to copy to the other computer or to name in `MOONWELL_SCRIPTS`, which replaces `%LOCALAPPDATA%\Moonwell\scripts` for the build and `moonwell import` |
| `moonwell mdx <model>` | Shows a tree of the files a model names (its textures, the models and effects of its emitters) and what those name in turn, each marked `game`, `custom` (the project's `assets/` or `map.w3x/`, or beside a model outside a project) or in neither. The model is a file, or a path in the project or the game (`moonwell mdx Units\Human\Footman\Footman.mdx`) |

Each takes the project's folder after the command, as `build` does; `new` takes the name, and `import` the map first.
The `game` commands and `mdx` need no project. They take `--mode sd`, `hd` or `de` for the graphics the file is looked
up in (Classic when not given; HD for `mdx`), and `--game <folder>` for an install that is not in its usual place. They
end with 1 when the game has no such file.

The build also rejects `using static Moonwell.Natives` (MW0008; write `Natives.X`), which hides `Player` behind
`Natives.Player`, and a call to what only the code it writes calls (MW0045): `Runtime.Start`, a package's `Install` and
`ObjectTypes`' registrations, which the editor does not offer. `ObjectTypes.FourCC`, `IdOf`, `NameOf` and `IconOf` are a map's to use.

A `new Dictionary` or `new OrderedMap` keyed by a map's own class that has static setup is MW0056. Static setup is a
static field given a value that is no constant (`static readonly List<Quest> All = new()`), or a static constructor.
The game's Lua runs it while the script loads, when the dictionary's type is made, and the map can stop there with
nothing on the screen. Move the field to another class, set it on first use, or key by the handle. A constant
(`static int next = 1`) is no setup, a `HashSet` and an `OrderedSet` are fine, and Moonwell's classes, `Unit` and the
rest, are safe keys. The rule does not see a key class from a library, or a generic class of your own that makes a
dictionary keyed by its type parameter.

The game makes the map class first, as the argument of `Runtime.Start`, and registers the map's object classes only after
that. `ObjectTypes.IdOf<T>()` throws for a class that is not registered yet, so a call that runs while the map is made
stops the script with nothing on the screen (MW0067): `private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();`
in the map class is such a call. What runs before the registration is the map's constructor and field initializers,
what they make, call or read, and the static setup of each class they touch (the game's Lua runs a class's static
field and property initializers and static constructor when the class is first read or made). So the rule follows the
constructor through the map's own code, and rejects the call in a static field, property or constructor of the map
class, of a base class, of a component the constructor adds to `Components`, of a class whose static member it reads,
and in a method it calls. A class first touched later, in `OnGameStart` or a reaction, sets its statics after the
registration and is left alone, and so is a call in a lambda, a method given as a delegate (`Changed = Refresh`, which
runs when the delegate is called), an override, or a call through an interface or a delegate, which the rule does not
follow. Reading a static method as a delegate (`Register(Spawner.Begin)`) still runs its class's static setup in the
game's Lua, so a static field or constructor of that class is checked, though the method's own code is not. A property's
getter counts where the property is read, and its setter where it is written. The message names
the way the constructor reached the call (`new Settings → new Spawner → Ids's static setup`). Ask for the id in
`OnGameStart` or later, or read it lazily: a property that asks for it on first use, or a `Func<int>` such as
`() => ObjectTypes.IdOf<T>()` kept now and called then. `Simulation.Start<Settings>()` throws for the same code, as it makes the map as the game does;
`Simulation.Start(new Settings())` makes it before the call, when an earlier start's classes may still be registered.
The rule does not see `Unit.Create<T>` and the other calls that ask for the id inside Moonwell: they throw the same
way, but need the game to be running.

The build loads the script in Lua without running it, as the game does first, and stops with the C# file and line when
Lua refuses it. Lua allows 200 locals in a function: each parameter, local variable and object or collection
initializer is one, and so are some values the compiler keeps (`?.`, a switch expression), so a method that adds 200
`new Wave { ... }` to a list is too long. Split it into several methods.

The build checks the objects the map declares. A tooltip placeholder that names no object (`<A0O1,DataA1>`; ids are
case-sensitive) fails it, as the game shows 0 there, and so does a level its ability doesn't have (`<A001,DataA4>` of
3 levels), where the game shows 0 or another level's number. The key is checked only for an ability, by a warning:
a standard ability's key in another case than the game's shows 0 (`<Aslo,dur1>`, seen), and the warning says the
right case (`Dur1`); a key an ability's table has no column for (`<A001,Duration1>`) is warned of too. A map's own
ability reads a key in any case (seen), so only the no-column warning applies to it. Three warnings point at mistakes that can
be meant:

- A tooltip placeholder whose key is in the wrong case or has no column, as above.
- On a declared unit's command card, two buttons at one place or with one hotkey, or two abilities taking one order
  (two Storm Bolts: only one of them casts; a Channel's order is its Base Order ID). The card is the unit's abilities
  and what it trains, researches, upgrades to and sells; what a worker builds is checked the same way as its build
  menu. So three classes based on the Grunt in one `Trains` list are warned of once: they share the Grunt's place
  and hotkey until each sets `ButtonPositionX`, `ButtonPositionY` and `Hotkey`. The game shows them all: the first in
  the list keeps the place and the others move to free places, each still marked with the grid key of the place it
  was declared at. A card with more buttons than its 12 places is warned of too; the game's own Move, Stop and Attack
  are not counted. A build menu has 11, as Cancel holds (3, 2), and a building declared there is moved as well.
  Only things with an icon count, and for orders only castable abilities, with a hotkey. Buttons the game itself
  gave the standard unit are left alone among themselves (a Headhunter and its Berserker share a place). `[AllowClash]`
  on the unit keeps it quiet.
- A declared object nothing uses: no other object lists it, no code of another class names it, and the map places
  none. `[AllowUnused]` keeps it quiet, for an object kept for later or used where the build doesn't look (World
  Editor's own objects, item tables). An object an object kept in the map's files lists (a unit World Editor made that
  lists the class's ability) counts as a use. An imported map ([Old maps](#old-maps)) whose old script could not be
  read, a protected one, gets no such warning: what its script uses is unknown.

The build ends by noting how many places turn a Moonwell rule off, and writes each place, as
`Hud.cs:12: [SyncUnchecked] on Hud.Refresh`, to `build\silenced.txt`; `--verbose` prints them too, up to five. A map
that turns nothing off gets no note and no file. What it lists:

- `[SyncUnchecked]` on a method, a lambda or a local function.
- `#pragma warning disable` that names an MW rule, or names no rule at all, which turns every rule off.
- `[SuppressMessage]` for an MW rule.
- `NoWarn` with an MW rule, and `RunAnalyzers` or `RunAnalyzersDuringBuild` set to false, in the project.
- A line of an `.editorconfig` or `.globalconfig` that sets an MW rule, one of Moonwell's categories or every analyzer
  rule to `none`, `silent` or `suggestion`.

The list is of this build: a `#pragma` inside `#if RELEASE` shows only in a release build. Of a library project of
your own it lists the `[SyncUnchecked]` members, by name with no line; the library's own `#pragma`s and project
settings are not read.

An error in a reaction shows on the screen with its C# file and line, and is written in full to
`Documents\Warcraft III\CustomMapData\Moonwell\log.txt`. A release build leaves the message off the screen and keeps
the file and line. An error that repeats shows and goes to the log at its 1st, 10th, 100th time and so on, with its
count ("failed 10 times"); past a hundred different errors, the new ones share one count. The log keeps its last 200
lines. A development build writes it at once on every line, so a crash to the desktop loses none of them; a
release build writes it at most once a second. Each write costs 6.5 to 23 ms, more as the log fills, so a map that
logs many lines a second sets `Game.LogAtOnce = false`, and a release build hunting a crash sets it `true`.

A loop that never ends freezes the game for every player, and nothing in the game stops it. A development build counts
the turns of your loops (`while`, `do`, `for`, `foreach`) and stops one with an error at its line, as any other error
in a reaction, once more than 10,000,000 turns have run in one instant: `more than 10000000 loop turns in one instant;
the loop was stopped`. The code after the loop does not run, and the next reaction does. An empty loop of that many
turns has frozen the game for about a second by then, so honest work that large belongs on a timer, a part at a time.
Only the map project's own code is counted, not Moonwell's packages, a library project or a Lua library. A release
build counts nothing, so there such a loop still freezes the game.

`Game.Log("text")` writes a map's own line to the same file, in order with the errors, inside `Local.For` too. A write
costs the game up to 23 ms, so the file is written at most once a second: the lines of the last second are lost if the
game closes first. A line longer than 253 characters is split.

To place objects declared in code in World Editor, close World Editor, run `moonwell objects --to-map` and open `map.w3x/`
again. The command builds the map and writes the built object files into `map.w3x/`; a build never writes into `map.w3x/`. It
also copies the files from `assets/` there, a PNG as its BLP, and names them in `map.w3x\war3map.imp`, so a placed unit
shows its model and icon in World Editor. Run it again when a new object should be placed or an asset has changed.
`assets/` stays the place to change a file: the build takes a file from `assets/` over its copy in `map.w3x/`. A file
deleted from `assets/` stays in `map.w3x/`, and in the built map, until it is deleted there too or in World Editor's Asset
Manager. World Editor reads a map's objects when it opens
the map, so one left open lists none of the new ones, and its next save puts its own objects back. The objects
Moonwell adds for itself, such as the dummy that casts for `CastOn`, are left out. The next build keeps the placed
units; code wins over any object it also declares. World Editor's own changes to an object get a warning at each
build: kept when no class declares the object, dropped, with the fields named, when one does. An imported map keeps
hundreds this way, so its build counts them in one warning, and `moonwell build --verbose` names each. A map that
declares no class of its own and needs no object written (it only names standard classes, such as
`unit.AddAbility<Invulnerable>()`) gets the source map's object files as they are, with no such warning.

## Debug mode

`moonwell run` builds a map you can look into while you play it. Type `-debug` in chat to turn the debug mode on or
off; a panel at the right edge shows the selected object, and lightning on the map shows its ranges, cells and area
outlines (one colour), its ticking pairs (another) and its waiting or paused pairs (a third).

| Input | Does |
|---|---|
| Ctrl + left click | selects the nearest object within 150; again near the same spot, the next nearest; on empty ground, nothing |
| Ctrl + H | halts Moonwell and holds every unit; again, resumes |
| Ctrl + Shift + H | halts Moonwell only; units go on walking; again, resumes |
| Ctrl + N | while halted, one step (`Interactions.Step`, else 1/32 s); held down, it repeats |
| Ctrl + `-` / Ctrl + `=` | slower / faster: ¼, ½, 1, 2, 4, 8 times |
| `-step 10`, `-speed 4`, `-stats` | in chat: that many steps while halted (1 to 320; `-step` alone, one), a speed (`-speed` alone lists them), the statistics shown or hidden |
| `-leaks`, `-profile`, `-scopes`, `-timers`, `-help` | in the panel: the scopes holding the most, the time the map's code takes, the scope tree from the selected object, the next timers, every command; the same command again hides it |
| `-find Footman` | counts the units of a class and selects the next |
| `-gold 500`, `-lumber 500`, `-time 12` | gives you gold or lumber; sets the time of day |
| `-spawn Footman 5`, `-spawn hfoo` | units of a map's class or a type id for you (at most 100), at the selected object or your start |
| `-level 10` | sets the selected hero's level |
| `-kill`, `-hurt 100`, `-heal`, `-god` | on the unit Ctrl + click selected, else on the units you have selected: kills; takes that much life off, with no damage event; fills life and mana; makes it unhurtable, again to undo |
| `-nocd`, `-reveal` | for you: cooldowns end after each cast; the whole map seen; again to undo |

Either Ctrl works. A halt and the speed change Moonwell's time only: its timers, interactions and areas. The game's
own attacks, buffs, cooldowns and timers made with the raw natives do not halt (Ctrl + H holds units, nothing more),
and the speed does not make units faster or slower. With units held, a step lets them go for one step, but they come
back to their orders slowly and move only about a quarter of a step. Units are always selectable; items, destructables and gizmos only
once the interactions grid tracks their kind. `-debug` off resumes at speed 1 and clears the selection.

The chat commands past `-debug` answer only while the mode is on; a map's own command of the same name wins and the
built-in one steps aside, with a plain note once at the start of a development build (not a red failure line, since 0.38.0). `-kill` and the rest see the units you select in the game from the first `-debug` on, so
select them after it. `DebugMode.Command("wave", "starts the next wave", (player, rest) => ...)` adds a command of the
map's own, heard all game whether the mode is on or not, and listed by `-help`; a release build leaves it out.

A map writes nothing to have it. Two optional things: its own lines in the panel for a class or component that
implements `IDebugShown`, and `DebugMode` for code that speaks only about the selected object, or halts like a breakpoint.

```csharp
public sealed class Well : Gizmo, IDebugShown
{
    public int Healed;
    public void ShowDebug(DebugLines lines) { lines.Add("healed " + Healed); } // while a Well is selected
}

public override void OnTick(Pair pair) // in an interaction
{
    if (DebugMode.IsSelected(Holder)) { Game.Print("burns at " + pair.Distance); }
    if (pair.Distance < 32f) { DebugMode.Halt(); } // closer than it should get: stop here and look
}
```

- `DebugMode.Halt()` turns the mode on if it is off, then halts as Ctrl + H does; the code after the call still runs and
  what is due after it waits for a step or a resume. A breakpoint whose condition still holds halts again after a
  resume; `-debug` off escapes it, and `Halt()` does nothing until `-debug` turns the mode on again.
- `IsOn`, `Selected` and `IsSelected(actor)` read the mode; an object that has ended reads as not selected.
  `Select(actor)` selects as a click does while the mode is on, and does nothing while it is off.
- Development builds only. A release build leaves the mode out: `IsOn` and `IsSelected` read false, `Selected` is
  null, and the compiler takes out the calls to `Select` and `Halt`. An error in a `ShowDebug` shows as
  `Class.ShowDebug` and the panel goes on.

### The leak check

A development build watches for two kinds of leak and reports each as `Moonwell.Leak` or `<Class>.Leak` on the screen
and in the log; a release build has neither.

- A scope that holds 500 things it has not ended is reported, and again at each doubling. The 500 is the map's
  `ScopeLeakBudget` ([the map's settings](#the-maps-settings)): a map that makes more on purpose raises it, and the report is
  then at the new number and at each doubling of it. The report names what it
  holds by class. Timers Moonwell makes for its own work (a buff's tick, an area's first sweep)
  are not counted: they come and go on their own. When the scope's timers were made by the map's own `After` and
  `Every`, the report also names the line that made the most of them (`Spells/Rage.cs:12`), not the line that made the
  newest.
- A unit, item, destructable or component that ended more than a minute ago and is still held by code is reported at
  100 and at each doubling. In the game the report names the tables that hold them, found by a walk from the globals
  (`Map.Pages 300`). A reference the walk cannot see, a local or a closure's captured variable, shows as `untraced`:
  the game's Lua has no `debug` library to read them with (a Lua that has one, as the tests' host does, is walked through closures' upvalues too). A list a lambda holds, such as a `List<Unit>` captured by a
  timer's action, is such a place; look for a collection of units that is not cleared when they are removed.

Moonwell holds nothing of an ended unit itself: a unit made with an owner (`Unit.Create(..., this, ...)`) is taken out
of the owner's list of children when it ends, and a timer that ended lets go of its action and its scope at once, not at
the time it was due.

The simulation has no walk of holders; a test finds a held unit with a `WeakReference` as the
[testing section](#fast-simulation) describes.

## The analyzer's rules

Every rule, by number, with a line it rejects and what to write instead. Each title leads to the part of this guide
that tells more. All are errors but the one marked warning. In the lines `p` is a player and `u` a unit, and a file has
`using Moonwell;` and `using Moonwell.Objects;`. A test builds each line with the analyzer: the rejected one must get
its rule, and the one to write instead, where it is code, must build and get no rule.

| Rule | Title | Rejected | Write instead |
|---|---|---|---|
| MW0001 | [Changes the game inside Local.For](#multiplayer) | `Local.For(p, () => u.Kill());` | `u.Kill();`, outside the block |
| MW0002 | [Machine-local value outside Local.For](#multiplayer) | `var me = Natives.GetLocalPlayer();` | `Local.For(p, () => Game.Print(u.Name));`, reading it inside the block |
| MW0003 | [GetHandleId](#multiplayer) | `var id = Natives.GetHandleId(u.Handle);` | `var hits = new OrderedMap<Unit, int>();`, keyed by the object itself |
| MW0004 | [Loop over a Dictionary or HashSet](#multiplayer) | `foreach (var pair in new Dictionary<Unit, int>()) { }` | `foreach (var pair in new OrderedMap<Unit, int>()) { }` |
| MW0005 | [Number type the game cannot carry](#multiplayer) | `long total = 0;` | `int total = 0;` |
| MW0006 | [Desyncs wherever it runs](#multiplayer) | `Natives.SelectGroupForPlayerBJ(Natives.CreateGroup(), p.Handle);` | `p.Select(u);` |
| MW0008 | [using static Moonwell.Natives](#the-build) | `using static Moonwell.Natives;` | `var x = Natives.GetUnitX(u.Handle);` |
| MW0009 | [Value World Editor does not allow](#objects) | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { public Giant() { Default.MaxLife = 600000; } }` | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { public Giant() { Default.MaxLife = 6000; } }` |
| MW0010 | [Name of a Moonwell.Objects enum](#objects) | `var text = ArmorType.Metal.ToString();` | `var text = ((int)ArmorType.Metal).ToString();` |
| MW0011 | [Choice enum moved to namespace Moonwell](#objects) | `var type = Moonwell.Objects.AttackType.Magic;` | `var type = AttackType.Magic;` |
| MW0012 | [The game in a declared class's constructor](#objects) | `[ObjectId("H001")] public sealed class Champion : Human.Units.Paladin { public Champion() { MaxLife += 200; } }` | `[ObjectId("H001")] public sealed class Champion : Human.Units.Paladin { public Champion() { Default.MaxLife += 200; } }` |
| MW0013 | [A declared object without its id](#objects) | `public sealed class Giant : Human.Units.Footman { }` | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { }` |
| MW0014 | [An object id the game cannot take](#objects) | `[ObjectId("H001")] public sealed class Giant : Human.Units.Footman { }` | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { }`: a hero's id starts with an upper-case letter, another unit's with a lower-case one |
| MW0023 | [Declaration CSharp.lua writes wrong](#c-the-games-lua-cannot-run) | `public interface IKind { static abstract int Size { get; } }` | `public interface IKind { int Size { get; } }` |
| MW0025 | [ref return, ref local of a call, or ref reassignment](#c-the-games-lua-cannot-run) | `int x = 1, y = 2; ref int r = ref x; r = ref y;` | `int x = 1, y = 2; ref int r = ref x; ref int s = ref y;`, a new ref local |
| MW0028 | [char or enum turned into an object](#c-the-games-lua-cannot-run) | `object day = DayOfWeek.Monday;` | `string day = DayOfWeek.Monday.ToString();` |
| MW0030 | [Library member the game's Lua does not have](#c-the-games-lua-cannot-run) | `var n = int.Clamp(5, 0, 3);` | `var n = Math.Clamp(5, 0, 3);` |
| MW0032 | [Enum shown as text](#c-the-games-lua-cannot-run) | `var day = Enum.Parse(typeof(DayOfWeek), "Monday");` | `var day = Enum.Parse<DayOfWeek>("Monday");` |
| MW0035 | [Type check of a handle](#c-the-games-lua-cannot-run) | `object data = u.Handle; var known = data is unit;` | `object data = u.Handle; var handle = (unit)data;` |
| MW0036 | [Reaction a package never calls](#damage) | `public class Guard : Unit, IDamageTarget { void OnTaken(Hit hit) { } }` | `public class Guard : Unit, IDamageTarget { public void OnTaken(Hit hit) { } }` |
| MW0038 | [Random without a seed](#random-numbers) | `var roll = new Random().Next(1, 7);` | `var roll = Game.Random.Int(1, 6);` |
| MW0039 | [Code inside Local.For the analyzer cannot follow](#multiplayer) | `var draws = new List<Action>(); Local.For(p, draws[0]);` | `Local.For(p, () => Game.Print(u.Name));`, the lambda in place |
| MW0040 | [Code of one machine where it runs on every machine](#multiplayer) | `public sealed class Hud : GameComponent { [MachineLocal] public override void OnGameStart() { } }` | `public sealed class Hud : GameComponent { public override void OnGameStart() { } }`, with the machine-local code in `Local.For` |
| MW0041 | [Reaction that never runs](#components-and-reactions) | `public class Rules : GameComponent { public void OnGameStart() { } }` | `public class Rules : GameComponent { public override void OnGameStart() { } }` |
| MW0042 | [NaN or infinity, which the game's Lua does not have](#c-the-games-lua-cannot-run) | `var limit = float.PositiveInfinity;` | `var limit = float.MaxValue;` |
| MW0043 | [A player where a scope goes](#components-and-reactions) | `Screen.Add(new Panel(), p);` | `Screen.Add(new Panel(), Game.Instance, shownTo: p);` |
| MW0044 | [A name the game's Lua takes for another](#c-the-games-lua-cannot-run) | `namespace Rect { public static class Code { } }` | `namespace MyMap.Rect { public static class Code { } }` |
| MW0045 | [A member only the build's code calls](#the-build) | `DamageSystem.Install();` | nothing: the code the build writes makes these calls |
| MW0046 | [new of a class whose objects the game has](#objects) | `var guard = new Unit();` | `[ObjectId("h001")] public class Guard : Human.Units.Footman { } public static class Code { public static Unit Run(Player p) => Unit.Create<Guard>(p, 0f, 0f, Game.Instance); }` |
| MW0047 | [Reaction called by hand](#components-and-reactions) | `public sealed class Rules : GameComponent { public override void OnGameStart() { } public void Again() { OnGameStart(); } }` | `public sealed class Rules : GameComponent { public override void OnGameStart() { Begin(); } public void Again() { Begin(); } private void Begin() { } }` |
| MW0048 | [Shared value changed inside Local.For](#multiplayer) | `var seen = new List<Unit>(); Local.For(p, () => seen.Add(u));` | `var seen = new List<Unit>(); seen.Add(u);`, outside the block |
| MW0049 | [Set with a value its field does not hold](#objects) | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { public Giant() { Default.Set("ua1b", 1.5f); } }` | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { public Giant() { Default.Set("ua1b", 15); } }` |
| MW0050 | [Damage without this in a unit class](#damage) | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { public void Hit(Unit target) { Damage(target, 10f); } }` | `[ObjectId("h001")] public sealed class Giant : Human.Units.Footman { public void Hit(Unit target) { this.Damage(target, 10f); } }` |
| MW0051 | [A buff a spell lists](#components-and-reactions) | `[ObjectId("A010")] public sealed class FrostBolt : Human.Abilities.StormBolt { public FrostBolt() { Default.Buffs.Set<Frozen>(); } } [ObjectId("B010", Carrier = "A011")] public sealed class Frozen : Other.Buffs.StunnedBPSE { public Frozen() { Duration = 5f; } }` | `[ObjectId("A010")] public sealed class FrostBolt : Human.Abilities.StormBolt { public FrostBolt() { Default.Buffs.Set<Frozen>(); } } [ObjectId("B010", Carrier = "A011")] public sealed class Frozen : Other.Buffs.StunnedBPSE { }` |
| MW0052 | [A save the build cannot write](#saves) | `public sealed class RpgSave : SaveGame { [Saved(1)] public int Gold; [Saved(1)] public int Level; }` | `public sealed class RpgSave : SaveGame { [Saved(1)] public int Gold; [Saved(2)] public int Level; }` |
| MW0054 | [A set on a default outside a constructor](#the-default-object-and-the-name) | `[ObjectId("h001")] public class Guard : Human.Units.Footman { } public static class Code { public static void Run() { StandardUnit.DefaultOf<Guard>().MaxLife = 500; } }` | `[ObjectId("h001")] public class Guard : Human.Units.Footman { public Guard() { Default.MaxLife = 500; } }` |
| MW0055 (warning) | [Remove\<T>() when an item is dropped](#components-and-reactions) | `public sealed class Haste : UnitComponent { } public sealed class Boots : Item { public override void OnPickedUp(Unit carrierUnit) { carrierUnit.Add(new Haste()); } public override void OnDropped(Unit carrierUnit) { carrierUnit.Remove<Haste>(); } }` | `public sealed class Haste : UnitComponent { } public sealed class Boots : Item { public override void OnPickedUp(Unit carrierUnit) { carrierUnit.Add(new Haste(), heldBy: Carry); } }` |
| MW0056 | [A dictionary keyed by a class with static setup](#the-build) | `public sealed class Wave { public static readonly List<Wave> All = new(); } public static class Code { public static readonly Dictionary<Wave, int> Spawned = new(); }` | `public sealed class Wave { public static readonly List<Wave> All = new(); } public static class Code { public static readonly OrderedSet<Wave> Spawned = new(); }` |
| MW0057 | [A native the game crashes on, given one of its Strings or Textures](#frames) | `Natives.BlzFrameSetVisible(Natives.BlzGetFrameByName("SimpleNameValue", 0), false);` | `var name = Natives.BlzGetFrameByName("SimpleNameValue", 0); Natives.BlzFrameClearAllPoints(name); Natives.BlzFrameSetAbsPoint(name, Natives.FRAMEPOINT_CENTER, -1f, -1f);`, moved off the screen |
| MW0058 | [Build code and game code named across the line between them](#code-that-runs-while-the-map-builds) | `public static class Start { public static Moonwell.BuildTime.MapReader? Map; }` | a value build code gives with `Give("Trees", value)`, which game code reads as `Data.Trees` |
| MW0060 | [A struct's value set where its field is declared, or its constructor without parameters](#c-the-games-lua-cannot-run) | `public struct Spot { public int X = 5; public Spot(int x) { X = x; } }` | `public struct Spot { public int X; public Spot(int x) { X = x; } }` |
| MW0061 | [A char from 0x80 up](#c-the-games-lua-cannot-run) | `var parts = "a→b".Split('→');` | `var parts = "a→b".Split("→");` |
| MW0062 | [A block comment CSharp.lua writes as Lua](#c-the-games-lua-cannot-run) | `/* t[[1]] */ var n = 1;` | `/* t[ [1] ] */ var n = 1;` |
| MW0063 | [A generic type's private static member named through other type arguments](#c-the-games-lua-cannot-run) | `public class Pool<T> { static int count; public static int Shared() => Pool<int>.count; }` | `public class Pool<T> { internal static int count; public static int Shared() => Pool<int>.count; }` |
| MW0064 | [An enum or char made into text through a generic type parameter](#c-the-games-lua-cannot-run) | `public static class Shown { public static string Show<T>(T v) => "v=" + v; public static string Day() => Show(DayOfWeek.Monday); }` | `public static class Shown { public static string Show<T>(T v) => "v=" + v; public static string Day() => Show(DayOfWeek.Monday.ToString()); }` |
| MW0065 | [An interpolated string that reads the StringBuilder it is appended to](#c-the-games-lua-cannot-run) | `var sb = new System.Text.StringBuilder("ab"); sb.Append($"[{sb.Length}]");` | `var sb = new System.Text.StringBuilder("ab"); var length = sb.Length; sb.Append($"[{length}]");` |
| MW0067 | [ObjectTypes.IdOf\<T>() while the game makes the map](#the-build) | `public sealed class Blink : Ability { } public sealed class Settings : Moonwell.Map { static readonly int BlinkId = ObjectTypes.IdOf<Blink>(); }` | `public sealed class Blink : Ability { } public sealed class Settings : Moonwell.Map { public static int BlinkId => ObjectTypes.IdOf<Blink>(); }`, read in `OnGameStart` or later |
| MW0068 (warning) | [Return to Game in the F10 menu disabled](#frames) | `p.GameUi().Menu.Return.Enabled = false;` | `p.GameUi().Menu.Return.Visible = false;`, which leaves Esc working |
| MW0069 | [A static written and read in declared classes' constructors](#objects) | `[ObjectId("h001")] public sealed class Blink : Human.Units.Footman { public static int Count; public Blink() { Count++; Default.Name = "Blink " + Count; } }` | `[ObjectId("h001")] public sealed class Blink : Human.Units.Footman { public static int Count; public Blink() { Default.Name = "Blink"; } protected override void OnCreated() { Count++; } }`, in the game |
| MW0070 | [A declared class's constructor that reaches the game](#objects) | `[ObjectId("h001")] public sealed class Blink : Human.Units.Footman { public Blink() { Natives.CreateTimer(); } }` | `[ObjectId("h001")] public sealed class Blink : Human.Units.Footman { protected override void OnCreated() { Natives.CreateTimer(); } }`, in the game |
