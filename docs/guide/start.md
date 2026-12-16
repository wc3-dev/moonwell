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

The first build of a new map downloads the Moonwell packages and the 30 or so they need, so it takes longer than the later ones.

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

## After the first run

`moonwell new` made these files; read them in this order.

- `Start.cs` runs when the game starts: it prints the Moonwell version, makes the Champion at the first player's start
  location, and puts three Footmen of the enemy nearby. What the map makes when it starts goes here.
- `Heroes/Champion.cs` is the hero, a Paladin of the map's own. `[ObjectId("H001")]` is its object id, and every object
  class of the map has one of its own. The constructor changes the hero's values: its name, 200 more life, and Smite in
  place of Holy Light.
- `Heroes/Smite.cs` is the ability. `Levels(75f, 150f, 225f)` is its damage at level 1, 2 and 3.
- `Heroes/KillCounter.cs` is code that runs for the hero: `OnKill` runs each time the hero kills a unit.
- `Map.cs` is the map's settings, and lists the components the game starts with.

Change a number in `Smite.cs` and run `moonwell run` again: the build takes some 15 seconds, and the ability has the new
damage. `moonwell watch --run` builds and starts the game after each change you save. Then change the hero's
name, give the Footmen another unit type in `Start.cs`, or add a line to `KillCounter.cs`. A change to the C# code
needs a build; a change made in World Editor (terrain, placed units) is saved into `map.w3x/` and needs one too.

The [recipes](recipes.md) are whole files for what a map usually wants next: a hero with an ability that has three levels,
an item that does something when used, waves of enemies from a data file, gold for a kill, a label on the screen, a win
and a loss, a timer, and a test of the ability. The settings that `Map.cs` can hold are on [their own page](settings.md#the-maps-settings).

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
