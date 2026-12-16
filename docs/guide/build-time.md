# Code that runs at build time

[Guide](../guide.md)

## Code that runs while the map builds

C# files in the project's `buildtime` folder are build code. `moonwell build` compiles and runs them on .NET before it
compiles the game code. Build code reads the map's files, works something out, and hands the result to the game by
name, or stops the build. None of it reaches the game.

A step is a class that inherits `BuildStep`. Every step runs once a build, in the order of their names.

```csharp compile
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
| `Give("Trees", value)` | Hands a value to the game: the build writes it into `Data`, as it does a file in `data` ([Data files](multiplayer.md#data-files)), so it is `Data.Trees` |
| `Warn(text)` | Prints a warning; the build goes on |
| `Fail(text)` | Stops the build with that line. Write it about the map: "region Harbor has no buildable ground" |
| `Reads("Chapters/**/*.cs")` | Says the step also reads these files, from the project's folder, so the build runs it again when one changes (since 0.61.0; `*`, `?` and `**` for any folders) |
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
| `Map.Doodads` | `war3map.doo`: placed doodads and destructables, trees among them; each has the lights of World Editor 3.0's doodad window (since 0.46.0) in `DoodadLights`: index, casts shadows, colour, intensity, shadow start and end, and the quadratic falloff, linear falloff and damping as stored (the window shows them times 10,000, 100 and 1,000,000) |
| `Map.Units` | `war3mapUnits.doo`: placed units, buildings and items, and the start locations |
| `Map.ImportedFiles`, `Map.TriggerStrings` | `war3map.imp` and `war3map.wts` |
| `Map.ShadowMap`, `Map.PreviewIcons` | `war3map.shd` and `war3map.mmp` |
| `Map.Bytes(name)`, `Map.Has(name)`, `Map.Files` | Any file by its name, as its bytes |
| `Map.Settings` | What the map's `Map` class sets, in a `BuildCheck` only (since 0.61.0): `Name`, `Author`, `Description`, `RecommendedPlayers`, `CameraBounds` (null when the class sets none) and `Tiles` |
| `Map.CellsWithTrees` | The cells of the next section with the placed trees' cells closed (since 0.61.0) |
| `Map.HeightAt(x, y)` | The ground's height at a point, as `Terrain.Height` gives it in the game: cliffs, ramps and water's surface counted, worked out from `war3map.w3e` by the rule the build writes the game's terrain with |

- The files are read as World Editor saved them. What the map's `Map` class sets is not in them: a step runs before
  the game's code is compiled, so it cannot read the class. A check can (below).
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
| `cells.ForUnit(collision)` | The cells a ground unit of that collision size can stand on: those whose square of cells is wholly in the set (since 0.61.0) |
| `cells.WalkingFrom(x, y)` | How far it is to walk from a point to each cell of the set, a corner cut only where both cells beside it are free: `.At(goalX, goalY)`, infinite when not joined (since 0.61.0) |
| `cells.LargestRectangle()` | The largest rectangle of cells that fits in the set: `Columns`, `Rows`, and its sides in world coordinates |

- A cell is 32 by 32, so a 128 tile is 16 cells and a building's footprint of 4 by 4 is 128 across.
- The pathing file holds the ground, cliffs, water, doodads and bridges. Trees and other destructables, and placed
  units and buildings, are not in it: the game adds them while it runs. Take them from `Map.Doodads` and `Map.Units`,
  or take `Map.CellsWithTrees` (since 0.61.0), which closes the cells of the placed standard trees to walking and
  building: each takes the cells of the pathing texture the game's tree rows name, 4 by 4 for most (`4x4Default`)
  and 2 by 2 for six, centred on the place the game makes it at (the grid of 64, as `CreateDestructable` puts it). A
  tree of a type of the map's own is not closed, and nor is a barrel, a gate or any other destructable.
- A unit does not walk where its collision does not fit: `ground.ForUnit(31)` keeps the cells a footman fits in, and
  `ground.ForUnit(48).FloodFrom(x, y)` is where an abomination can go from a point. The square is 32 for each 16 of
  collision (one cell at least), the rule the game moves a unit off a footprint by; how the game's pathfinder
  treats a gap between two footprints is not measured.
- `WalkingFrom(x, y)` is a length along cells, not the game's own path (not measured). To compare the starts of a
  melee map, take `Map.CellsWithTrees.Where(cell => cell.CanWalk).ForUnit(31)` and, from each start, `WalkingFrom`
  and `.At(x, y)` of the place.
- `new Picture(Map).Fill(water, Color.Blue)` draws sets of cells, a pixel a cell, for `Report("water.png", picture)`.
  `new Picture(Map, left, bottom, right, top, scale)` draws only the cells that rectangle reaches into, each `scale`
  pixels across, and its `Left`, `Bottom`, `Right` and `Top` say what it shows. `Outline(cells, Color.White)` draws a
  line a pixel wide round a set, such as a region's `Map.Cells.In(region)`. A picture is at most 4096 pixels a side.

**Checks.** A step runs before the game's code is compiled, so it cannot read what the map's `Map` class sets. A class
that derives from `BuildCheck` instead runs once the code has compiled, after the steps, and reads it from
`Map.Settings` (since 0.61.0). It can `Warn`, `Fail`, `Report` and `Reads`, but not `Give`: the game is built by
then.
`Map.Environment` in a check lists the tiles the class adds with `Tiles.Add` after those of `war3map.w3e`, as the
built map does. A step that reads `Map.Settings` stops the build and says to derive from `BuildCheck`.

```csharp
public sealed class BoardsFit : BuildCheck
{
    public override void Run()
    {
        var area = Map.Settings.CameraBounds ?? throw new BuildFailure("the map class sets no CameraBounds");
        var board = Map.Region("Board");
        if (board.Left < area.Left || board.Right > area.Right) Fail("the Board is outside CameraBounds");
    }
}
```

A check is kept as a step is: it runs again when a file it could read has changed, or what the class sets has. A
test runs one with `BuildSteps.Run(check, map.WithSettings(settings))`, where `settings` is a `MapClassSettings` of
its own: `new MapClassSettings { CameraBounds = new MapBounds(-2048, -2048, 2048, 2048) }`.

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
the last run, and otherwise keeps the last run's results and prints its warnings again. A step that reads other files,
such as the game's own source, calls `Reads("Chapters/**/*.cs")` in `Run` for each place (since 0.61.0), and the steps
run again when one of those files changes too; a pattern that names no file gets a warning. `moonwell watch` builds
again on a change anywhere in the project, so a `Reads` is all it needs. Write steps so that the same files give the
same result: one that reads the clock or the network gives a map that differs from build to build.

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
    <PackageReference Include="Moonwell.BuildTime" Version="0.60.0" />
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
| `GivenJson["Trees"]` | The same as the JSON the build writes `Data` from, indented: read a value with `JsonDocument.Parse`, not by a piece of the text |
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
