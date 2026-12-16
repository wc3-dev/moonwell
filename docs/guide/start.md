# Getting started

[Guide](../guide.md)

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

The project references only `Moonwell.Objects`, and lists the other packages as comments to turn on.
`moonwell new MyMap --packages AI,Kit` (since 0.61.0) turns the ones named on, `--packages all` every one; a name is
a package's with or without `Moonwell.` in front, such as `AI.Combat`.

The template's ground is 64 by 64 tiles. `moonwell new MyMap --size 128 128` (since 0.39.0) makes it that size: the
width and height in tiles, each a multiple of 32 from 32 to 480. To change the size of a map
that exists, see [Another size for the ground](old-maps.md#another-size-for-the-ground).

A map builds with the Moonwell version its `Moonwell.*` package references name. If you update the global `moonwell` and
the map is still on an older version, `moonwell build`, `run`, `watch`, `clean` and `objects` pass the command on to that
version, when this machine has it, and say so. It finds that version in the map's local tool manifest
(`dotnet new tool-manifest`, then `dotnet tool install Moonwell.Cli --version 0.27.0 --local`), or in a folder of its
own, `%USERPROFILE%\.moonwell\0.27.0` (`dotnet tool install Moonwell.Cli --version 0.27.0 --tool-path %USERPROFILE%\.moonwell\0.27.0`).
When it has neither, the build stops and the message names those commands and, when the map's version is the older one
(since 0.41.0), the [page of what a map has to change](../breaking.md) between the two. A map whose package references name
different versions, or one in a property, is built by the installed version as before.

To move a map to a newer version, change its `Moonwell.*` package references to that version, then read
[What a map has to change, by version](../breaking.md): every entry after the map's old version, up to the new one, is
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
| `assets/` | Files packed into the map at the same paths (models, icons, sounds; a PNG becomes a BLP; a `.looks.csv` or `.models.csv` lists copies the build makes), named with ASCII characters only; make it when you need it ([Assets](build.md#assets)) |
| `buildtime/` | Code that runs while the map builds and reads the map's files; make it when you need it ([Code that runs while the map builds](build-time.md#code-that-runs-while-the-map-builds)) |
| `build/` | What the build writes: the staged map and `MyMap.w3x`; do not commit it |

Code can sit in any folder and any namespace not named like a native (MW0044): the build finds objects and the map
class by what they inherit. The template keeps one folder per feature, each with its own namespace (`MyMap.Heroes`).
Don't name one after a group of `Moonwell.Objects` (`Human`, `Items`): with `MyMap.Items` in the project, `Items.X`
finds that namespace and fails with CS0234. A folder called `Items` is the likely one: inside it,
`using Std = Moonwell.Objects.Items;` names the group (`Std.ClawsOfAttack15`).

Most Moonwell packages put their types in the `Moonwell` namespace, so `using Moonwell;` reaches `Frames`, `Input`, `Kit`,
`Damage`, `Stats`, `Maths`, `Terrain`, `Pathing`, `Physics`, `Areas`, `Melee` and `Interactions`, and
`using Moonwell.Frames;` is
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

```csharp compile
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
slots first name them. A team is the object, not its name: two `new Team("West")` are two teams, and their
players are enemies. The build notes it (since 0.61.0), naming the slots of each, so that a map makes the team once
and gives it to every slot that means it. A slot starts at its start location placed in World Editor; one without
starts in the map's middle, and the build notes it. `Start` sets it in code instead,
`new Slot(0, West, Controller.User) { Start = new(64, 5120) }`, and two slots may share one. The game reads only the
code's start then: World Editor's start location for that slot is left in the map but not used, and the build notes a
slot whose two starts are in different places. The lobby's map preview still shows World Editor's markers, as it draws
them from `war3map.mmp`. Fixed settings lock alliance changes: the Allies menu (F11) is greyed out, and only code
changes alliances. A map with no slots keeps World Editor's setup.

A `moonwell run` game seats the computers World Editor's players set up on a map without custom forces, or with custom
forces and fixed player settings, as `Slots` writes them. With custom forces and fixed player settings off, it leaves
them empty and seats a computer in slot 1 instead; the build notes such a map.

### An open lobby

`Slots.Open(count)` (since 0.63.0) gives the lobby of a melee map: `count` people, 1 to 24, in slots 0 up, who pick
their race, team and colour in the lobby and add computers there. It writes no custom forces and no fixed player
settings, so the Allies menu stays open, and in the game each player is on a team of their own until the lobby says
otherwise.

```csharp compile
public sealed class Skirmish : Map
{
    public Skirmish()
    {
        Melee = true;
        Slots.Open(4);
    }
}
```

Each slot starts at its start location placed in World Editor, as a `Slot` does. The first slots can have theirs in
code instead: `Slots.Open(4, new StartLocation(-2432, 2176), new StartLocation(2432, 2176))`. A map made without
World Editor needs nothing else. A slot with neither starts in the map's middle, and the build notes it; a start in
code outside the playable area stops the build. The lobby shuffles which player takes which start. The build writes
the info file as World Editor writes a melee map's, so the lobby needs nothing more: a person with a selectable race
in each slot, one force of everyone, and for each start the starts about as near as its nearest as its teammates'
places, so that a team the lobby makes stands side by side.

The lobby and fixed slots do not mix: `Slots.Open` together with `new Slot(...)` stops the build, which says to write
`Slots.Open(count)` alone for a lobby, or fixed slots alone for the map's own teams, races and computers. More than
24 players is an error in the constructor.

`Melee = true` sets World Editor's melee flag in `war3map.w3i` (since 0.63.0), and `false` clears it; a map that
sets neither keeps World Editor's, and `Melee` reads false then. It is more than a lobby switch: with it the game
reads the data set Default as Melee, with the Melee tables' values, so the build takes the map's object data from
those, and notes that it sets or clears the flag. A map of `Slots.Open` that plays by the melee rules sets it. The
rules themselves, the start and the victory, are the package `Moonwell.Melee`'s, in [Melee rules](melee.md).

A `moonwell run` game has no lobby: it seats you in the first slot, with a random race, and the other slots stay
empty (seen three times in the game, 3.0.1.24371), so a map of `Slots.Open` is a game of one player there. The melee
victory gives one player the win at once, as the game's own does; [Melee rules](melee.md#the-victory) says how a
development build holds that off. What only the lobby shows, the picking of race, team and colour and the placing of
teams, is not seen there.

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
  makes the ground itself another size ([Another size for the ground](old-maps.md#another-size-for-the-ground)).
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
- **A custom light made in World Editor 3.0's Light Editor** (since 0.44.0) is kept by the build. The editor saves it in
  `war3map.w3l`, with its models, `.mdl` files named by long ids, in the map folder. The terrain light and the unit light
  are each kept when its custom light is on: the `main` calls `SetDayNightModels` with the terrain light's model first and
  the unit light's second, as the editor's own script does, and a light that is off keeps the tileset's model for its place.
  A `LightEnvironment` in the map class replaces both, and the build notes the models it replaces. A custom light whose
  model is not in the map folder stops the build: save the map in World Editor again. A `war3map.w3l` of another version
  than 3 is copied and not applied, with a note.
- **Making the two custom lights from code** (since 0.47.0, with `Moonwell.MapFiles`): a tool of your own writes the models
  and the two files into the map folder (`map.w3x/`), and the next build carries them over as above. The terrain and the
  unit light are two models of their own; `LightFile` names them and switches each on (`TerrainCustomLightValue` and
  `UnitCustomLightValue`, 1 for on), and `PostProcessingFile` holds only the values you set. Colours are given as red,
  green, blue with `OfRgb`, `FromRgb` and `SetStaticRgb`. The numbers the API holds are blue, green, red, as MDL text
  and every key track do; an MDX model's two static colour fields are red, green, blue in the file, and Moonwell
  reverses them on reading and writing, so a colour means the same in both forms. Seen in the game 12-14 (MDL and
  MDX, static and track) for the directional and the ambient colour, with Reforged graphics; classic graphics were not looked at.
  So every colour in MDL and every colour track in MDX is blue, green, red, and only MDX's two static fields are red, green, blue.

  ```csharp
  using Moonwell.MapFiles;

  var mapFolder = @"C:\maps\MyMap\map.w3x";

  // The terrain light: static colours.
  var terrain = LightModel.CreateDirectional(LightValueData.OfRgb(0.9f, 0.8f, 0.6f), LightValueData.OfRgb(0.3f, 0.3f, 0.4f));
  terrain.Lights[0].Intensity.SetStatic(1.2f);

  // The unit light: a colour track over the day (times in the model's milliseconds, the day is 333 to 60333).
  var unit = LightModel.CreateDirectional(LightValueData.Of(new LightTrack(LightInterpolation.Linear, null,
  [
      LightKey.FromRgb(333, 1f, 0.6f, 0.3f),
      LightKey.FromRgb(30333, 0.3f, 0.4f, 1f),
      LightKey.FromRgb(60333, 1f, 0.6f, 0.3f),
  ])));
  unit.Lights[0].Color.SetKeyTime(1, 28000);                // moves the middle key

  File.WriteAllBytes(Path.Combine(mapFolder, "dusk-terrain.mdl"), terrain.Write());
  File.WriteAllBytes(Path.Combine(mapFolder, "dusk-unit.mdl"), unit.Write());

  // war3map.w3l: the two models, and the two custom flags.
  var lights = LightFile.Empty();
  lights.TerrainModelPath = "dusk-terrain.mdl";
  lights.TerrainCustomLightValue = 1;
  lights.UnitModelPath = "dusk-unit.mdl";
  lights.UnitCustomLightValue = 1;
  File.WriteAllBytes(Path.Combine(mapFolder, LightFile.FileName), lights.ToBytes());

  // war3mapPostProcessing.txt: bloom and tonemap on, two values changed.
  var post = PostProcessingFile.Empty();
  post.Set(PostProcessingSettings.Bloom.Enabled, true);
  post.Set(PostProcessingSettings.Bloom.BaseIntensity, 0.8);
  post.Set(PostProcessingSettings.Tonemap.Enabled, true);
  post.Set(PostProcessingSettings.Tonemap.Exposure, 1.5);
  File.WriteAllBytes(Path.Combine(mapFolder, PostProcessingFile.FileName), post.ToBytes());
  ```

  The build applies a light only when its flag is on and its path is set, and stops when the model is not in the folder
  (`MapScenery.ApplyCustomLight`); it checks only that the file is there, and the example does not list the models in `war3map.imp`, as the editor's own saves do. `LightModel.Read`
  reads a model back, and `ConvertTo(LightModelFormat.Mdx)` makes the binary form the editor's presets use. The build
  copies `war3mapPostProcessing.txt` unread. The example ran in the game 12-14 as written: at noon the terrain was
  warmer and the units bluer than under the stock lights, and the post processing override visibly brightened the picture.
  A `LightEnvironment` in the map class overrides both custom lights, these too: `ApplyCustomLight` notes the models and
  returns before it keeps them, so `main` calls `SetDayNightModels` with the tileset's two.

  What pictures showed of custom lights (seen 12-14, hidden pictures of 1900 by 1013 with the time of day fixed). Of
  the two models a map gives the game, the terrain model moves the ground and the unit model moves buildings and units
  (in both graphics modes); the unit light does not reach the ground. A model a map supplies is used as it is in both
  modes, while the game's own tileset path resolves to a different file in Reforged graphics: the HD tier's terrain
  model has two lights (a key light with intensity keys 0.56 to 1.22 and a rim light, ambient -0.03 and 0) where the
  classic one has one light (intensity 1.3, ambient 0.2). So a custom pair made from the classic models, as the Light
  Editor's own presets are, draws the ground about 4 % lighter in Reforged graphics than the game's stock lights, and
  exactly as the stock ones in classic graphics; a map that wants Reforged's stock look starts from the HD tier's
  models. Custom lights take effect in classic graphics too (a strong pair: ground blue only, buildings red only).

  What pictures showed of post processing (seen 12-14, Reforged graphics, the same pictures): a
  `war3mapPostProcessing.txt` at the game's defaults changes nothing. Exposure
  (`PostProcessingSettings.Tonemap.Enabled` on and `PostProcessingSettings.Tonemap.Exposure` 1.5) brightens the whole
  picture (the ground's red went from 107 to 155 at dusk); an exposure value without the tonemap enabled changes
  nothing. Bloom at its defaults (`PostProcessingSettings.Bloom.Enabled` on) brightens only lit doodads, slightly;
  strong bloom (`PostProcessingSettings.Bloom.BloomIntensity` 2.5 and `PostProcessingSettings.Bloom.BloomThreshold`
  0.3) also brightens a lit wall by about 12 % and never the ground. Ambient occlusion off
  (`PostProcessingSettings.Assao.Enabled` off) shows no change in an open scene; strong
  (`PostProcessingSettings.Assao.ShadowMultiplier` 3 and `PostProcessingSettings.Assao.Radius` 120) darkens the
  surroundings of objects by 6 to 11 %. In classic graphics the file changes nothing at all.
- **The lights of a doodad and the Post Processing window** (since 0.46.0) are kept by the build. World Editor 3.0's
  doodad window has a Lights tab: each doodad holds its lights in `war3map.doo` (version 13), and the build copies the file
  as it is, writes it back with them when `moonwell resize` or `moonwell import --terrain` with `--doodads` changes it, and
  reads them for build code as `Map.Doodads` (`DoodadLights` of each doodad; [Build-time code](build-time.md)). The window shows
  the quadratic falloff times 10,000, the linear falloff times 100 and the damping times 1,000,000 of the numbers the file
  holds; the other numbers are as stored, and a colour is stored as the bytes blue, green, red, alpha. The Post Processing
  window saves `war3mapPostProcessing.txt` in the map's root, which the build copies unchanged and `moonwell import` takes
  out of an old map's archive; as seen in one map the editor writes only the values that differ from the game's own
  `PostProcessingConfig.txt`. The build reads neither for its own use; how the doodad lights look in the game has not
  been checked, and what the post processing file does is told above. `Moonwell.MapFiles` has `PostProcessingFile` to
  read and write the text file.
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
  ([Objects](objects.md#objects)).
- **`MaskedPartlyVisible`** (since 0.35.0) is World Editor's "Masked areas are partially visible", a flag of the info file: `true`
  draws the black of ground no unit has seen part see-through, `false` solid black. Left out, it keeps World Editor's, and
  a value that replaces a different one is noted. How the game draws it has not been checked in the game.
- **`HudRace`** (since 0.35.0) is the HUD race of World Editor's map properties, written into the info file: `HudRace.Selectable`, the
  default, a race's HUD (`Human`, `Orc`, `NightElf`, `Undead`, `Forsaken`) or `None`. Unlike the other settings it always
  writes, so a map class that sets none gets Selectable, not the race World Editor saved (Moonwell's template map names
  Selectable, no longer Forsaken). The build notes a value that replaces a different one. It is seen to draw the emblem
  over a loading screen ([The loading screen](#the-loading-screen)) and is World Editor's map property. It was seen not to
  change the game's HUD (seen 12-13, game 3.0.1.24371): the HUD a player sees is that of the player's race. On a
  `moonwell new` map `HudRace.Orc` still drew the Night Elf HUD, while slot 0's race set to Orc
  (`new Slot(0, team, Controller.User, Race.Orc)`) drew the Orc one; and a slot whose race is selectable gets a race at the
  start, so three starts of one unchanged map drew the Undead, Night Elf and Orc HUDs. Set the slot's race to fix the HUD.
- **`StartHidden`** (since 0.35.0; `StartHidden = true;`, off by default) starts the map with the game's HUD hidden and a black cover over
  the screen until the map calls `Game.Reveal()` (`yield return Game.Reveal(1.0f)` fades the cover out over a second). The
  runtime puts them up in the script's `main`, as soon as it starts and before it adds the map's components, not in
  `OnGameStart`, which runs after the game has drawn its first picture. A map's own code that hides the HUD with
  `GameUi.Visible = false` does so again after `Reveal`, as `Reveal` shows the game's whole HUD. The HUD reads hidden at
  `OnGameStart` and shown after `Reveal` (seen 12-11); whether the first picture the game draws is already black has not
  been checked in the game.
- **`KeepPathing`** (since 0.36.0; `KeepPathing = true;`, off by default) has the build keep the cells of `war3map.wpm` in the script, for
  `Terrain.StartingPathing` ([Terrain](terrain.md#terrain)): it needs the map to reference the terrain package, and costs two
  characters of the script for every three 32 by 32 cells (about 175,000 for a map of 128 by 128 tiles, 2.5 million for
  the largest; whether the game loads a script that long has not been checked in the game). The build notes a map that
  sets it without the package.
- **`OrderedDictionaries`** (since 0.37.0; `OrderedDictionaries = true;`, off by default) has the build link a `Dictionary` that lists its entries in
  the order they were added, as .NET's does, in place of the game's plain table of the keys, which a `foreach` walks in the table's
  hash order ([Dictionary order](multiplayer.md#dictionary-order) has what it costs).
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
  it has not ended, before a development build reports it as a leak ([The leak check](build.md#the-leak-check)). Raise it for a
  component that makes many things on purpose and keeps them, such as permanent scenery made at the start. A release build
  reports no leaks, so the setting changes nothing there; a value under 1 is reported and the 500 stays.
- **`TerrainDds`** (`TerrainDds = true;`, off by default) has the build write each terrain texture in `assets\`, a `.blp` or a
  `.png` under `TerrainArt\`, also as a `.dds` at the same path: DXT5 with every mipmap down to 1x1, the form the game's own
  terrain sheets have in the install (`TerrainArt\LordaeronSummer\Lords_Dirt.dds` is a 512 by 256 DXT5 of ten levels). The BLP
  stays for Classic. The picture keeps its size, so a sheet made for another size than the game's own needs resizing
  first; a `.dds` of your own at that path is used as it is. Whether Reforged and Definitive Edition draw the converted
  sheet as the game's own has not been checked in a game.
- **`StockAssets`** (since 0.36.0; `StockAssets = Moonwell.StockAssets.Classic;`, `None` by default) has the build
  write the Classic model and icon of the game's own objects: every standard unit, hero, ability, buff, item,
  destructable, doodad and upgrade gets, in the map's object files, each model field (a unit's model, portrait,
  missile, special and target art; an ability's or buff's caster, target, missile, special, effect and area art; an
  item's, destructable's or doodad's model) and, since 0.51.0, each icon field (a unit's `Icon`, `IconScoreScreen`
  and `CasterUpgradeArt`; an ability's `Icon`, `IconTurnOff` and `IconResearch`; a buff's, an item's and an
  upgrade's `Icon`) with `war3.w3mod:` in front of the Classic path, so the Reforged and Definitive Edition modes
  read the Classic file. A list of paths takes the prefix on each, and an upgrade's icon is written for each of its
  levels. The same goes for each object of the map based on a standard one, declared or kept from World Editor's
  files, for each model and icon it does not set; one a class sets, and a value that already has a storage in front
  of it, stay as they are. Where the Definitive Edition's tables name another file than Classic's (337 units, among
  them Cenarius, whose Classic model is the Keeper of the Grove's; 5 units, 4 abilities and 2 items with another
  icon), the Classic name is written. A path the game's Classic storage does not hold is left out, so the asset
  check has nothing false to report; with no game install found the build writes every path and says so. On the
  3.0.1.24371 install that leaves out 13 ability icons, one buff icon, one unit icon, 88 ability models, 34 buff
  models, 25 destructable models, 66 unit models, 329 item models and 211 doodad models (203 of the doodads have no
  Classic file at all, being Reforged only), and writes 4,045 model paths of the kinds of 0.50.0, 3,905 icons and
  494 doodad models, some of them for doodads whose Classic files are numbered (`Obelisk0.mdx`, the data's path has
  no number). The build log says how many paths it wrote. It needs the map to use `Moonwell.Objects`. Seen in the
  game 12-14 (Warcraft III 3.0.1.24371, Reforged graphics, hidden pictures of each prefixed object beside the stock
  one and beside the same object in classic graphics): the prefix in front of the stock path gives the Classic art
  for a unit's icon (the hero bar and the group panel), an ability's icon on the command card, an item's icon in the
  inventory and a doodad's model (a custom doodad type placed in the map); the icons of a prefixed object differed
  from the classic picture by 1.6 to 2.8 (mean absolute difference of the icon's pixels), the stock ones by 11 to
  20. An asset that is one file for both tiers looks the same with the prefix; the torch doodad `TorchHuman` was
  taken for one, but its Classic model holds a light node that Reforged graphics lights the ground with (below).
  Seen 12-14 for doodads with variations (Obelisk Glowing, 3 variations, Cactus, 10, and Rocks, 10; 69 placed, every
  variation drew the Classic model): a custom doodad type whose model is `war3.w3mod:` and the path with no number
  draws the Classic model of each variation, as the game appends the number itself. The build writes the bare path
  for a doodad whose Classic storage lacks it but holds a file for each variation, `0` to the count less one; one
  with more variations than files (5 doodads, among them `ImpaledBody`) is left out. A doodad with one variation is
  written only when the Classic storage holds the bare file, as the game asks for the bare name then: the Ruins Tomb
  doodads `EMt0`, `ET00` and `EW00` (main tower, tower and wall) hold only `...0.mdx` and `...1.mdx` there, and drew
  nothing in either graphics mode when written (seen 12-15), so they stay as Reforged draws them; 0.52.0 and 0.53.0
  wrote them. With more than one variation and only the bare file held, the path is written: seen 12-15, the game
  falls back to the bare file when a numbered one is missing, so such kinds (`NOal`, `NOfl`, `YPtp`,
  `YSw5`, `WD00`) draw the one Classic mesh at every variation in both graphics modes. A destructable with
  variations takes the same rule on its variation count: 21 destructables whose Classic files are numbered (walls,
  the barricade, crates, rock chunks, the clear ice rock, the Dalaran Building, the egg sack and a shroom kind) are
  written, seen right at variation 0 for all 21 and at every variation for two kinds (a wall and crates); 25 have no
  Classic file and stay out. The other 29 of the 50 destructables with numbered files are tree-textured (the 28
  trees and the underground mushroom tree), seen garbled with the model alone. Trees are the exception: a tree takes
  its bark and leaves from the destructable's replaceable texture, and a Classic model with the Reforged texture
  draws garbled. The game ignores a changed texture on a standard destructable's entry (seen 12-14: the field in
  either file, with a changed id, with flags and with every form of the string were tried), but a file in the map
  wins over the game's own. So, since 0.53.0, the build makes the 38 standard destructables that use the tree
  textures (the 28 trees, the 8 tree bridges and the two mushroom trees `DTsh` and `GTsh`; the first 37 have a
  Classic texture with no extension, `DTsh`'s is a `.blp`) Classic by writing the Classic model (`war3.w3mod:` in
  front, as above) and putting the Classic texture into the map under the name Reforged graphics looks for:
  `<name>_Diffuse.dds`, where `<name>` is the texture the Definitive Edition's data names, with the bytes of the
  Classic tier's texture, and, for ground with blight, `<name>Blight_Diffuse.dds` from the Classic `...Blight.dds`
  where the Reforged tier has a blight twin of that name (the tree bridges have none). The Silvermoon, Scorched and
  Icy trees, the underground mushroom tree and the tree bridges are named differently in the two tiers
  (`SilvermoonTree\SilverMoonTree` is the Reforged name of a tree whose Classic texture is
  `LordaeronTree\LordaeronSummerTree`), so one Classic file can go in under more than one name. Seen in the game
  12-15 (Reforged graphics, a picture of each kind beside classic graphics; a map built by the build was pictured
  12-15: all 38 kinds, blight, harvest, own classes, run-time and preplaced trees): 34 kinds drew as in classic
  graphics, 19 wall trees, the Silvermoon, Scorched and Icy trees, both mushroom trees, the Ashenvale and Felwood
  canopies and the 8 tree bridges, also on blighted ground; a stock tree made this way dies, leaves its stump,
  regrows and is harvested as the stock one. The files are copies of the game's own texture files, put into the map
  by the build (not left in your folder; a file of the same name in the map or its assets stays, and the log says
  so), and they make the map larger: 44 files, 3,265,664 bytes (3.1 MiB) on the 3.0.1.24371 install, 22 textures and
  18 blight twins of 87,536 or 22,000 bytes each and 4 model files of 26,368 bytes in all. A texture name that kinds
  share is made Classic for all of them or none (a Reforged mesh with the Classic texture draws broken), so a group
  whose Classic model or texture the storage lacks stays as Reforged and the log names it; on this install no group
  does. The four canopy trees (`BTtc`, `NTtc`, `ZTtc`, `ITtc`) need another route, which the build takes for a tree
  kind whose Classic variation count differs from the Definitive Edition's (`BTtc`: 3 and 0): Reforged graphics asks
  for their model by the bare name, with no variation number, which the Classic tier does not hold (it holds
  `AshenCanopyTree0.mdx` to `2.mdx`), so the prefixed path draws nothing. The build puts those three files into the
  map as `moonwell\classic\AshenCanopyTree0.mdx` to `2.mdx`, with a copy of the first as
  `moonwell\classic\AshenCanopyTree.mdx`, and writes the entry's model as `moonwell\classic\AshenCanopyTree` with no
  storage prefix, and writes the Classic variation count (`bvar`, 3) on the entry beside it, in the same file. Seen
  12-15 in both graphics modes: all four draw the Classic shape and, with their tileset's texture imported, the
  Classic texture. With no count Reforged graphics asks for the bare-named file only, so every variation drew the
  shape of variation 0; with the count the build writes (seen 12-15 on a map built by the build) it asked for
  `...0.mdx` to `2.mdx` and drew the three Classic shapes, and the picture in classic graphics was unchanged. The
  bare-named copy stays as a guard. In classic graphics the picture is the stock one. A canopy left stock is not
  broken by the texture import (its Reforged mesh uses its own texture). That
  makes all 38 kinds Classic. With no game install found, or no readable texture, the trees stay as Reforged. The
  build log counts the kinds, the files and the bytes and names the kinds left. The tree bridges were written with
  the model alone on 0.47.0 to 0.51.0 and drew garbled, and were Reforged on 0.52.0. A map's own class that inherits
  one of them gets both, the model and the texture (`ReplaceableTextureFile`) with `war3.w3mod:` in front (seen
  right for a class derived from Summer Tree Wall and one derived from a tree bridge); its model is left out when
  the Classic storage lacks the texture (none today). A class based on a canopy tree gets the model carried in the
  map (seen 12-15 on a map built by the build: it drew the Classic canopy); it gets the count on its entry too,
  unless the class sets its own variation count, which then wins. The replaceable texture id is never written, as
  any value written draws the object white. A texture with an extension (`Cliff0.blp`: bridges, ramps, gates and
  doors) is never prefixed, as that draws the object white; those get the Classic model with the tileset's Reforged
  cliff texture, which matches the terrain's cliffs and differs from classic graphics (a rock bridge is
  rock-textured where classic graphics shows dirt). The three city gates `YTc1`, `YTc2` and `YTc4` had no texture at
  all in Reforged graphics on 0.47.0 to 0.53.0 (white pillars): their Classic mesh takes the cliff texture from the
  entry's texture id and file, which the Definitive Edition's values leave empty for them. The build now writes the
  Classic texture id (11) and file (`Cliff1.blp`) beside their model, and a class based on one gets both unless it
  sets them, so they draw with the tileset's Reforged cliff texture like the other cliff-textured kinds (seen 12-15
  on a map built by the build, also for a class based on one). This is done for a kind whose
  Definitive Edition texture is empty and whose Classic model is another file than the Definitive Edition's, and no
  file is imported. Two kinds of
  Classic model are left as Reforged, found by reading each written model's Classic file when the build runs (about
  0.8 s on the 3.0.1.24371 install, nothing kept on disk): 22 objects whose model holds a light node, and 50 doodads
  whose model has a replaceable texture other than team colour and team glow. Seen 12-15 in Reforged graphics:
  Reforged lights the ground with a Classic light node, a large yellow-green pool around the torches (`LOth`,
  `LOtz`), the whole ground intensely green around the lantern post `YOlp` and the brazier `LObz`, and a yellow tint
  around `ZOfp` and `YSll`, none of it in classic graphics or with the Reforged models; the 16 doodads are `DRfc`,
  `GPsh`, `GRfc`, `LObz`, `LOth`, `LOtz`, `XOcs`, `YOf1`, `YOf2`, `YOlb`, `YOlp`, `YOr1`, `YOr2`, `YSll`, `ZOfp` and
  `ZZys`, and the 6 destructables `DTs0` to `DTs3`, `ITag` and `ITtg`. A doodad has no field that fills a
  replaceable texture, so the cave and cliff doodads (`LCc0`, `LCc2` and the `YCc1` to `YCx8` series, 50 in all)
  drew white and garbled with the Classic model, where their Reforged models draw right. For a kind with variations
  every file the game may read is checked. A file that cannot be read as a model also leaves its kind out. The build
  log counts the kinds left, and the 72 take the doodad models written from 560 to 494.
  Seen 12-15 on a map built by the build, in Reforged graphics: the lantern post, the
  brazier and both torches light the ground as with the setting off (daylight and night), and eight of the cliff and
  cave doodads draw as with the setting off; the gates, canopies and a wall tree stayed Classic.
  Taken alike and not seen: a buff's and an upgrade's icon, an ability's turn-off
  and research icon and the score-screen icon. Not seen either: the disabled (`DISBTN`) icon, which the game derives
  from the icon's path. Not written: the effect lists of abilities (`EfctID`, which hold effect ids, not paths) and
  the other kinds of art (shadows, pathing textures, sounds). A path a class sets itself, or a value with a storage in
  front of it, keeps exactly the path it was given, so a path of your own wants `war3.w3mod:` written by hand to read
  the Classic file. Whether the game reads `war3.w3mod:` before a model path without an extension (the units' own), or
  before each path of a list, and whether a new object keeps its base's value as a map's own is not checked in the
  game. The prefix is the form a map has used by hand (`war3.w3mod:Abilities\Spells\Human\Brilliance\Brilliance.mdl`).
- The music a map starts with stays `SetMapMusic("Music", true, 0)` in the `main`, as World Editor writes it; change it
  in code with `Music.PlayLabel` or `Music.Play` ([Sounds and music](spells.md#sound-and-music)).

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
  Editor set it; set `HudRace` to `Selectable` or `None` for the picture alone. (It was not seen to pick the game's HUD; see
  `HudRace` above.)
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
