# Working on Moonwell

How to build Moonwell, where its code is, how to run its tests and regenerate what it generates from the game. The map
maker's side is in the [guide](guide.md).

## Build

Moonwell needs the .NET 10 SDK. From the repository's root:

```
dotnet build Moonwell.slnx
```

`Directory.Build.props` makes every warning an error, so a build with a warning fails. The projects whose code ends up
inside a map (the runtime, the natives, the standard objects, the packages, and `tests/Moonwell.Testing`) are compiled
to Lua by CSharp.lua, whose Roslyn reads C# 13: they are held to C# 13 and take no implicit usings, so every name they
use is one the map's Lua must carry. `Directory.Build.props` names those projects once, in `MoonwellLuaProjects`: a new
package that a map references, or any other project whose code is compiled to Lua, goes on that list, and the one
project of them that ships no XML docs (`tests/Moonwell.Testing`) is the exception named beside the docs rule. A
project left off the list builds with C# 14 and implicit usings, so `LuaProjectsTests` in `tests/Moonwell.Analyzers.Tests`
fails when a package that ships its source, or a project `tests/Moonwell.Testing` references, is not on it.

On the machine this page was written on, the build took 50 s with some of the projects built before; a build from
nothing was not timed.

## How the code is laid out

A behaviour of Moonwell that needs the game has two sides behind one interface. The world interface says what the code
asks of the game. The game's side, a `Native...World` class, answers with Warcraft III's natives. The fake's side
answers with plain C# in .NET. The runtime and the packages call only the interface, so the same code runs on both.

The cases of `tests/Moonwell.Testing` run on the fake only, on .NET and compiled to Lua. Green tests therefore do not
cover the code that runs in the game: the game's side is checked by the compiler, by `NativeWorldNamesTests`, and by the
game probes and the launch tests (`MOONWELL_LAUNCH=1`).

`IWorld` is split by subject into partial files, `src/Moonwell/Hosting/IWorld*.cs`; its game side is
`src/Moonwell/Engine/NativeWorld*.cs`, in the same subjects. The fake's side is `src/Moonwell.Simulation/FakeWorld*.cs`:
a member declared in `IWorld<Subject>.cs` is in `FakeWorld<Subject>.cs`, and `FakeWorld.cs` holds the members of
`IWorld.cs` itself. The other `FakeWorld*.cs` files hold what the fake adds of its own. A package that needs the game
has a world of its own: an interface in its `Hosting` folder, a native in its `Engine` folder, and a scripted fake for
the cases in `tests/Moonwell.Testing` (named `Fake...World`). Some also have a simulated world in
`src/Moonwell.Simulation`, which `Simulation.Begin` installs (areas, damage, interactions and physics) or a call asks
for (`InstallPathing`, which `Simulation.Start` also calls for a map that references the physics package;
`InstallFrames` is made in every simulation; `InstallInput` is made by `Simulation.Start` for a map that references
the input package, and called by a test for the rest). A world interface is `internal`.


| World | Interface | Native (the game) | Test fake | Simulated side |
|---|---|---|---|---|
| `IWorld` | `src/Moonwell/Hosting/IWorld*.cs` | `NativeWorld*.cs` in `src/Moonwell/Engine` | `FakeWorld` | `FakeWorld`, the same class, in `src/Moonwell.Simulation/FakeWorld*.cs` |
| `IAreaWorld` | `Moonwell.Areas/Hosting/IAreaWorld.cs` | `NativeAreaWorld` | `FakeAreaWorld` | `SimulatedAreaWorld` |
| `IDamageWorld` | `Moonwell.Damage/Hosting/IDamageWorld.cs` | `NativeDamageWorld` | `FakeDamageWorld` | `FakeWorld` (`FakeWorldDamage.cs`) |
| `IFramesWorld` | `Moonwell.Frames/Hosting/IFramesWorld.cs` | `NativeFramesWorld` | `FakeFramesWorld`, which lives in the simulation and has no other fake | `FakeFramesWorld` |
| `IInputWorld` | `Moonwell.Input/Hosting/IInputWorld.cs` | `NativeInputWorld` | `FakeInputWorld` | `SimulatedInputWorld`, which also is the keyboard's |
| `IKeyWorld` | `Moonwell.Input/Hosting/IKeyWorld.cs` | `NativeKeyWorld` | `FakeKeyWorld` | `SimulatedInputWorld` |
| `IInteractionWorld` | `Moonwell.Interactions/Hosting/IInteractionWorld.cs` | `NativeInteractionWorld` | `FakeInteractionWorld` | `SimulatedInteractionWorld` |
| `IPathingWorld` | `Moonwell.Pathing/Hosting/IPathingWorld.cs` | `NativePathingWorld` | `FakePathingWorld` | `SimulatedGround`, which also is the terrain's |
| `IPhysicsWorld` | `Moonwell.Physics/Hosting/IPhysicsWorld.cs` | `NativePhysicsWorld` | `FakePhysicsWorld` | `SimulatedPhysicsWorld` |
| `ITerrainWorld` | `Moonwell.Terrain/Hosting/ITerrainWorld.cs` | `NativeTerrainWorld` | `FakeTerrainWorld` | `SimulatedGround` |
| `IDebugWorld` | `Moonwell/Hosting/IDebugWorld.cs`, in a development build only | `NativeDebugWorld` | `FakeDebugWorld` | none |

The interfaces sit under `src`, the natives in the package's own `Engine` folder, the fakes under
`tests/Moonwell.Testing` (`AreasPackage`, `DamagePackage`, `DebugMode`, `InputPackage`, `InteractionsPackage`,
`PathingPackage`, `PhysicsPackage`, `TerrainPackage`) and the simulated worlds in `src/Moonwell.Simulation`.
`TwinTests.Every_world_is_recorded` fails for a world interface that is not in `GameChanging.AllWorlds`, and
`TwinTests.Every_world_has_a_simulated_side_or_a_reason` fails for one with no simulated class that is not on its list
of worlds without one. Check this table when either changes.

### A member that needs the game

1. The member in the world interface, in the file of its subject (`IWorld*.cs`, or the package's `I...World.cs`).
2. Its game side in the native of the same subject (`NativeWorld*.cs`, or the package's `Native...World.cs`).
3. Its fake side: in the `FakeWorld` file of the same subject (`FakeWorld<Subject>.cs`, or the package's simulated
   world) for the simulation, and in the package's `Fake...World` for the cases of the package.
4. A case that uses it (below), and its place in the guide.

The build stops at a missing part: a class that does not implement its interface does not compile.

### A reaction

Take `OnTransport` as the one to read. A reaction passes through these places:

1. A bit in `src/Moonwell/Reactions/Hook.cs` (`Hook`, or `Hook2` for the second set of bits).
2. The names of the reaction and its bit in the `HookTable` of `Unit.cs`, `UnitComponent.cs` and `MapComponent.cs`.
3. `Events.Need` in `src/Moonwell/Reactions/Events.cs` turns the bit into a `Listen(GameEvent...)`. A new `GameEvent`
   goes in `src/Moonwell/Hosting/GameEvent.cs`, and `Events.EventCount` there is raised to the number of its members.
4. `NativeWorldEvents.Listen` registers the game's event and gives it an action that calls the `Inbound` method inside a
   `try` that reports an error. The `Inbound` methods are in `src/Moonwell/Events/Inbound*.cs`.
5. The fake delivers the same call: `FakeWorld` calls the `Inbound` method when `Listening` holds the event (`Load`).
6. For state that only a listen fills, such as `Unit.Transport`, the map must listen from its start:
   `Runtime.ListenFor...` in `Runtime.cs`, and a row in `src/Moonwell.Build/ListenRules.cs` (the type, the members whose
   read counts, the `Runtime` method). `MapBuild.Installs` emits the call of each row the map's code reads, and
   `Registry.Listen` in the simulation makes the same calls from the same rows; it throws for a row it has no case for,
   so the simulation's tests fail until it has one.

### A case

1. The method, `public static void Name(FakeWorld world)`, in a file named for its subject, not for a release.
2. Its line in `tests/Moonwell.Testing/Cases.cs`:
   `list.Add(new Case { Name = "subject.what", Run = SubjectCases.Name });`. A case with no line never runs. Put it in a
   group method that adds fewer than 100 cases, or start a new group and call it in `Cases.All`. Lua allows 200 locals
   in one function and each `list.Add` becomes one, so `CaseListSizeTests` fails a method that adds more than 100.
3. Its package's install first, as the other cases of that package do: a frames case starts with
   `FrameCases.Installed()`, an areas case with `AreaCases`'s `Fresh()`.

### A new package

Follow one package that has a world, such as `Moonwell.Areas`, through these places. What a test catches is said where
it was read from the test.

- The project under `src`, and its line in `Moonwell.slnx`.
- `MoonwellLuaProjects` in `Directory.Build.props`. `LuaProjectsTests` and `PackageTests` fail when it is left off.
- `InternalsVisibleTo` for it in `src/Moonwell/Properties/AssemblyInfo.cs`, and in
  `src/Moonwell.Natives/Properties/AssemblyInfo.cs` if it uses what Natives keeps internal. A package without it does
  not compile.
- A name constant and an `Install` line in `src/Moonwell.Build/MapBuild.cs`, where the package's `Install` is written
  into the map's `Main`.
- The template's `template/MoonwellMap/MoonwellMap.csproj`, as a commented `PackageReference`, and its note on the
  namespace. `LuaProjectsTests` fails for an offered package that is off the list.
- `tests/Moonwell.Testing/Moonwell.Testing.csproj` takes a project reference, and
  `src/Moonwell.Simulation/Moonwell.Simulation.csproj` one too if it has a simulated world. `LuaProjectsTests` fails for
  a listed project that nothing reaches.
- Lists kept by hand, which no test fails for when the package is left out: `tests/Moonwell.Tests/Packages.cs`,
  the packages of `ClassMethodsShadowingNativesTests`, `BuiltMoonwell.Projects` and the text and path property of
  `PackedMoonwell` in `tests/Moonwell.Build.Tests`, and `tests/Moonwell.Analyzers.Tests`' project references.
- Its status, a `<MoonwellStatus>` in the project (Finished, In development, or Part of Moonwell's tools), and its row in the
  tables of the README and the guide; `PackageStatusTests` fails for a package with no status or a table that differs.
- Its chapter of the guide. `GuideContentsTests` keeps the chapters and the contents in step, but none asks for a
  chapter for a package.

`.github/workflows/release.yml` counts the packable projects of `Moonwell.slnx`, so a new package needs no edit there.

## Tests

Each project under `tests/` runs on its own, as `dotnet test tests/Moonwell.Analyzers.Tests`; `--filter
"FullyQualifiedName~GuideRulesTests"` runs some of it. `Moonwell.Tests` passes in both configurations (`-c Release` runs
it as a map's release build; the one test that needs a development build is skipped there). Every run takes its settings
from `tests/Tests.runsettings`: a run where no test finishes for 10 minutes is stopped and fails with "Test Run
Aborted", as the Build tests' nested builds would otherwise wait forever. With `MOONWELL_LAUNCH=1` (below) the limit is
45 minutes (`tests/Tests.Launch.runsettings`), as a test that starts the game may wait behind another project's game:
one game runs at a time on the machine.

| Project | What it tests | Needs | Time here |
|---|---|---|---|
| `Moonwell.Analyzers.Tests` | The analyzer's rules: C# snippets compiled against Moonwell's projects, with every analyzer run on them. Also the guide's contents and its list of rules, the links of the docs, and the `Type.Member` names the guide uses | nothing | 36 s (874 tests) |
| `Moonwell.Objects.Tests` | The generated standard objects of `Moonwell.Objects` | nothing | 36 s (153) |
| `Moonwell.MapFiles.Tests` | Reading and writing the map's object files and ids, and the game's tables with the map's own files and objects (`Moonwell.MapFiles`), on files in its `Fixtures` and the Generator tests' `MiniExport` | nothing | 10 s (297) |
| `Moonwell.Generator.Tests` | The generator's parts, on files in its `Fixtures` | the game for the tests marked `[InstallFact]`, which are skipped without it | 53 s (457) |
| `Moonwell.Tests` | Every case of `tests/Moonwell.Testing` run on .NET, on the fake world of `src/Moonwell.Simulation`; each case again on two machines, which must stay the same (`TwinTests`); checks of Moonwell's own code | nothing | 61 s (5,005) |
| `Moonwell.Lua.Tests` | The same cases compiled to Lua as a map build compiles a map, and run in Lua (NLua) | the game: the compile reads its `common.j` and `Blizzard.j` (`src/Moonwell.Build/GameScripts.cs`). `LuaInTheGameTests` play the cases in the game, only with `MOONWELL_LAUNCH=1` | 7 min 24 s (4,744) |
| `Moonwell.Build.Tests` | `moonwell` and the build, on the maps in its `Fixtures`, with nested `dotnet build`s | the game: a map's Lua step reads its `common.j` and `Blizzard.j`; the tests marked `[InstallFact]` read the install and are skipped without it; `GameRunTests` start the game, only with `MOONWELL_LAUNCH=1` | 18 min 53 s (1,128) on a nearly idle machine (9% CPU at the start); 17 to 26 min under load (another project's tests running beside it, 44% to 82% CPU at the start). Before its builds ran side by side: 26 min 53 s on a quiet machine, 59 min under load (100% CPU at the start) |

`Moonwell.Analyzers.Tests` also checks Moonwell's own code as the analyzer checks a map's (`OwnCodeTests`): the code of
every member a map may call inside `Local.For` and of every constructor a map may run there, every branch and loop on a
value of one machine, and every call given one, followed into what the call does with it, wherever the code is reached
from (an event or a timer too). It compiles the source of every package, which takes about a minute of the project's time, so `--filter
"Checks!=OwnCode"` leaves it out while working on an unrelated rule. Run it whole before a pull request that touches
anything under `src/`. A place it reports is fixed, or marked `[InStep("...")]` with why every machine still ends up the
same (`src/Moonwell.Natives/Tags.cs`).

`Moonwell.Build.Tests` builds Moonwell's projects once at its start (`BuiltMoonwell.cs`), and the fixtures' builds take
them as built, so they write nothing under `src` and run side by side in five collections, "Builds 1" to "Builds 5",
spread by how long each class takes. "Builds alone" runs after them, one class at a time, for what must not share the
machine: the packing, which rebuilds `src`, fixed waits, and process-wide settings. All are defined in
`tests/Moonwell.Build.Tests/SampleBuilds.cs`. A new class that builds a fixture names one of the five in
`[Collection("...")]`, or "Builds alone" if it writes under `src`, waits a set time, or changes something of the whole
process such as its default cultures; `BuildCollectionsTests` fails for a class that builds a fixture in no collection.

`MOONWELL_SHARD=2/6` makes the project run only the second of six slices of its test classes, as the six Build jobs on
GitHub do (`BuildShards.cs`): the classes are dealt out longest first, each to the slice with the least so far, by the
seconds in `ShardWeights.cs` (summed test durations of a `--logger trx` run of the slices), so the slices are about as
long as each other. A new class counts 20 seconds until it has a weight: `BuildShardsTests` passes and writes the
names of the classes without one to its test output, and fails only for a weight whose class is gone. Without the
variable the whole project runs. `BuildShardsTests` fails when the jobs in `tests.yml` are not all the slices of one
split, or when a test case would run in no slice or in two.

The game is found in `C:\Program Files (x86)\Warcraft III`, or in the folder the `MOONWELL_WAR3` environment variable
names. The build's copy of `common.j` and `Blizzard.j` is under `%LOCALAPPDATA%\Moonwell\scripts`, or in the folder the
`MOONWELL_SCRIPTS` environment variable names; `moonwell game scripts` fills it. A test that starts the game (`MOONWELL_LAUNCH=1`) also needs Windows, and plays a map with nobody at the
keyboard through `tests/Moonwell.GameRun`; it is skipped, and says why, when any of that is missing. Without
`MOONWELL_LAUNCH` no test starts the game.

Such a test shows the game on the screen and gives it the focus for the length of its run. With
`MOONWELL_LAUNCH_HIDDEN=1` as well (or `--hidden` for `tests/Moonwell.GameRun` itself), the game plays on a hidden
Windows desktop instead: nothing shows, and no window on the screen can take its focus. A crash dialog there can't be
seen or answered, so the run fails with the crash, and the game's picture is black inside its frame there (game facts).

`--hd <0|2>` (or `GameRunOptions.Hd`) starts the game in a graphics mode: 0 is classic, 2 is Reforged, which reads the Definitive Edition art (`_DE.w3mod`) in game version 3.0.1.24371. The game saves it, and
`--hidden`'s `windowmode=0`, to `Documents\Warcraft III\War3Preferences.txt`, which is the person's own setting. A run with
either keeps an exact byte copy of that file first, in `%LOCALAPPDATA%\Moonwell\runs` (the runner's own folder, not Documents),
and puts it back once the game has closed, however the run ends: it fails, times out, crashes, or is cut off by Ctrl+C or the
console's closing. A runner that was killed leaves its copy, and the next run puts it back first and says so. The file is never
written while a Warcraft III or its crash dialog is open; the runner waits up to 60 s for them to go, and if they stay it leaves
the copy where it is, fails, and says where it is and the command that puts it back. The run prints what the game changed in
the file (`hd=0 -> hd=2`) as `preferences:` lines before its verdict. A file that did not exist is left as the game made it,
and that is said. `PreferencesTests` fakes the game and the files' states, so none of this starts a game.

`--capture <start>` (or `GameRunOptions.Capture`, repeatable) saves a picture of the game when the run's file gets a line that starts
with it: beside the run's file, as `run.<start>.<ext>` (`run.txt` and `--capture "shot a"` give `run.shot_a.png`), one for each start,
taken on the turn the line is seen. How it is taken is `--capture-by` (`GameRunOptions.CaptureBy`). `window` is a picture of the game's own
window (`PrintWindow`), never of the screen; on a hidden desktop it is the window's frame around a black inside (game facts), so the
default for `--hidden` is `key`: the game's own screenshot key (Print Screen, scan code 0x137) is posted to the game's window by message,
as the runner's other keys are (never pressed on the user's desktop), and the new file the game writes to
`Documents\Warcraft III\ScreenShots` (the `--docs` folder; png, jpg, tga or what appears, found by watching the folder, up to
`--capture-wait` seconds, 10 by default) is moved beside the run's file under the stage's name. Files that were in the folder stay,
and a `ScreenShots` folder the game made for the run is removed again once empty. Without `--hidden` the default stays `window`.
Whether the game's screenshot key works in every graphics mode is not known (seen once, Reforged graphics).

The run prints a `capture:` line for each before its verdict, with the file's size in bytes and in pixels (read from the header: png,
jpg, bmp, tga), and says when no line started with a stage, when no file or window came, when a window picture is black inside the
window's client area (the frame is not judged), and when a picture is the same as an earlier one (the client area's pixels for a window
picture, the file's bytes for a screenshot). A run whose pictures show nothing, that is none saved, all of them blank, or all one picture,
says so plainly and FAILS, as a window size not reached does; `--allow-blank-captures` still says it and passes. A screenshot file's pixels
are not read, so a blank one is found only as being identical to another. Not checked in the game for the window picture;
`GameRunScreenshotTests` covers the key's message, the folder watching, naming, cleanup and report without the game.

Every run that may change `War3Preferences.txt` holds one lock file around it, `%LOCALAPPDATA%\Moonwell\War3Preferences.lock`
(`--lock <file>` or `GameRunOptions.PreferencesLockFile` for another), the same for every project's runs: a run that finds it held
gives up at once, or waits as long as `--wait-free` says, and names the holder (the file's text). A program that is not this
runner takes part by opening the file with no sharing for as long as it works on the settings file; the lock is the open handle, so
a holder that was killed lets go of it, and the file is never deleted.

`tests/Moonwell.GameRun` judges the lines the map writes to its run file. A scenario fails itself by writing a line that
starts with `FAIL` (or `ERROR`; `--fail <start>` adds more starts). A scenario whose lines show a failure only in
numbers, or that never wrote a line it should, is judged with `--expect <start>` (repeatable, or `GameRunOptions.Expect`):
the run passes only if some line starts with each expected start, and the verdict names those no line starts with.

The times are those of `dotnet test --no-build` on the machine this page was written on, with the game installed and
`MOONWELL_LAUNCH` not set, so each project ran all its tests but those that start the game (two in
`Moonwell.Lua.Tests`).

Which to run:

| A change to | Run |
|---|---|
| An analyzer rule (`src/Moonwell.Analyzers`) | `Moonwell.Analyzers.Tests`; a new or renamed rule also needs its row in the guide's [list of rules](guide/rules.md#the-analyzers-rules), which `GuideRulesTests` checks |
| The runtime or a package that runs in the map | a case in `tests/Moonwell.Testing` with its line in `Cases.cs` (a case with no line never runs), then `Moonwell.Tests` and `Moonwell.Lua.Tests`, which run every case on .NET and in Lua |
| The standard objects or the generator | `Moonwell.Objects.Tests` and `Moonwell.Generator.Tests` |
| `Moonwell.MapFiles` | `Moonwell.MapFiles.Tests` |
| The build or the `moonwell` command (`src/Moonwell.Build`, `src/Moonwell.Cli`) | `Moonwell.Build.Tests` |
| The guide's chapters, headings or list of rules, or any link in the docs | `Moonwell.Analyzers.Tests` (`GuideContentsTests`, `GuideRulesTests`, `DocLinksTests`, `GuideNamesTests`, `GuideCompileTests`) |

## Tests on GitHub

`.github/workflows/tests.yml` runs every test project on GitHub's Windows machines, each in its own job, on a push to
`main` or a `release/` branch and on a pull request. A pull request from a branch of this repository that the push
already covers (`main` or `release/`) is not run again: its jobs are skipped, and the push's checks on the same commit
are the ones to look at. A pull request from a fork or from any other branch runs. The tests that need the game skip there: an `[InstallFact]` reads
the game's own storage, and the launch tests start the game (`MOONWELL_LAUNCH=1`). Run those on a machine with the game
before a release.

`Moonwell.Build.Tests` takes over 30 minutes on one machine, so it runs as six jobs, "Build 1/6" to "Build 6/6", each one
slice of its test classes (`MOONWELL_SHARD`, above); the whole run takes as long as the slowest job. Each job builds
Moonwell's projects for itself, as a run on one machine does once. A seventh slice is a seventh `shard:` line in
the matrix with every other line's `/6` changed; `BuildShardsTests` checks that they agree.

`Moonwell.Lua.Tests` and `Moonwell.Build.Tests` there compile with the game's `common.j` and `Blizzard.j`, which the repository cannot carry. They
come from four repository secrets, `GAME_SCRIPTS_1` to `GAME_SCRIPTS_4`: the two files in a `.tar.gz`, as base64, cut
in four (a secret holds at most 48 KB). After a game patch, set them again from a machine with the game:

```
moonwell game scripts --out scripts
tar -czf scripts.tar.gz -C scripts/<the one folder> common.j Blizzard.j
```

then cut the base64 of `scripts.tar.gz` in four and set each part with `gh secret set GAME_SCRIPTS_<n>`. A build on a
machine with no install takes the scripts from `MOONWELL_SCRIPTS` when that folder holds the files of exactly one build
of the game.

`.github/workflows/release.yml` publishes on a pushed tag `v*`, and does not publish a commit whose run of `tests.yml`
did not pass. The tag usually comes while the tests of the squash merge still run, so the release waits for them, up to
45 minutes, and stops at once when the run on that commit failed, was cancelled, or was never made. Run by hand, it
checks the same; its `skip_tests_check` input (off by default) skips the check for an emergency and says so in the log
and the run's summary. It counts the projects of `Moonwell.slnx` whose `IsPackable` is true, and fails when the pack
makes a different number of packages, so a new package needs no edit there.

### The public API against the last release

The last step of the "Moonwell (Release)" job packs every package and runs `.github/scripts/Check-PublicApi.ps1`, which
compares each package's public API with the last release of the same package on nuget.org, using
`Microsoft.DotNet.ApiCompat.Tool` (pinned in `.config/dotnet-tools.json`). From 0.70.0 on, a release that raises only
the third number (0.70.0 to 0.70.1) only fixes: a removed or changed public member fails the job and is named with its
package, and an added member passes. A release that raises the second number (0.70 to 0.71) does not fail: the job
prints, for each package, what was removed or changed, and the step summary counts them, so the entries of
[breaking.md](breaking.md) can be checked against that list. A package with no earlier release has nothing to compare
with and passes. The list of a package is cut at 100 lines in the log, and all of it is in `api-changes.txt` beside
the feed. To try it on two releases that exist, pack the new one and name the old version: `.github/scripts/Check-PublicApi.ps1
-Feed feed -Baseline 0.63.1`.

A member hidden from the editor (`[EditorBrowsable(EditorBrowsableState.Never)]`) is Moonwell's own, whatever its access: the
build's generated code, the registrations and installs of a package and a few other members the build writes calls to
(a map may not call them either: MW0045). The promise above does not cover them, and the tool's report of such a member
is for the reviewer to read, not a failure. A member a map must be able to call is not hidden. A type or member that only
the build and the generator use is `internal` with `InternalsVisibleTo` where it can be (the standard objects' `Declared`
and the attributes of its field rules are), and hidden from the editor with MW0045 where it cannot.

What the tool sees, and what a map can depend on: a removed type, member or enum member (also a `protected` one, which
a map that inherits the class uses), a changed parameter or return type, a changed parameter name (a map calls by name;
the script turns that rule on), an abstract member added to a class a map inherits, and a changed attribute. What it
does not see: a changed default value of a parameter, a changed value of a constant or enum member (both are compiled
into the map's Lua), and a changed behaviour. Those are for [breaking.md](breaking.md) and the reviewer.

It is strict about an optional parameter added to a method (`M(int a)` to `M(int a, int b = 0)`): a map that calls `M(1)` still builds, but the tool reports `M(int)` as removed. A fix version adds an overload instead. A package with no library, such as `Moonwell.Cli` and `Moonwell.Templates`, is reported as having nothing to compare, not as unchanged.

## What is generated from the game

`generator/Moonwell.Generator` writes the files that come from the game's own data. The C# and Lua files it writes
start with a line that names the game version they were read from and says not to edit them. Run it from the repository's root, with the root as its
second argument:

```
dotnet run --project generator/Moonwell.Generator -- natives .
```

| Command | Reads | Writes |
|---|---|---|
| `natives` | `common.j`, `blizzard.j` and `common.ai` | `src/Moonwell.Natives/Generated/`: `Types.g.cs`, `Natives.g.cs` and `types.lua` |
| `objects` | the game's object tables, in English | `src/Moonwell.Objects/Generated/`, deleted and written again |
| `tiles` | `TerrainArt/Terrain.slk` | `src/Moonwell.Terrain/Generated/Tile.g.cs` |
| `frames` | the game's `.fdf` files | `src/Moonwell.Analyzers/Generated/GameFrameParts.g.cs`, the names MW0057 knows |
| `footprints` | the game's pathing textures | `src/Moonwell.GameData/path-textures.txt` |

Each reads the install in `MOONWELL_WAR3`, else the usual folder; `--install <game folder>` names another. `natives`
also takes `--scripts <folder> <game version>`, a folder with the three scripts, and `objects` takes `--export
<war3.w3mod folder> <game version>`, so neither needs an install. `objects` names the classes from the English text
whatever the install's language, and stops if the install has no English; it also reads `Moonwell.dll` from
`src/Moonwell/bin`, so build the solution first.

After a game patch, run the five commands, build, and run the tests. The diff of the generated files shows what the
patch changed.

## The compiler

Moonwell builds maps with its own forks of CSharp.lua and War3Net, through their packages: `Moonwell.CSharpLua` and
`Moonwell.CSharpLua.CoreSystem`, and the `Moonwell.War3Net` packages. [upstream.md](upstream.md) lists what each fork fixes, what Moonwell still works around and when
each workaround can go. When a workaround is added or removed, that list changes in the same commit.

## Conventions

- A release that changes something a map must act on (a renamed or removed member, a new build error, a changed
  default, a behaviour a map's code or tests can depend on) adds its entry to [breaking.md](breaking.md) in the same
  change.
- A deliberate limit in the code is marked with a `shortcut:` comment that says what it does not cover and when to
  revisit it, as in `src/Moonwell.Analyzers/LuaAnalyzer.cs`.
- A C# block of the guide that compiles on its own is marked `csharp compile` after its fence, and
  `GuideCompileTests` compiles it against the packages; a fragment that leans on a map's own variables or classes
  stays plain `csharp`.
- A commit message is one short line in the imperative, with no body: `Add squads that stand in spots and march
  together`.
