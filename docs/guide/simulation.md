# Simulation, physics and areas

[Guide](../guide.md)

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
    <PackageReference Include="Moonwell.Simulation" Version="0.66.0" />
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

A test of an ability's cast, with what makes it pass for the right reason, is in the
[recipes](recipes.md#a-test-of-the-ability-that-cannot-pass-for-the-wrong-reason).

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
- A start gets what the map's last `moonwell build` worked out, from `build/generated/SimulatedStart.g.cs`, which the
  test project compiles with the map: the casting dummy's type and each spell's order, requirements and targets
  (`ObjectTypes.DummyType`, `CastOrder`, `Requires`, `StandardTargets`, `TargetsAllowed`), the Channel abilities and
  the orders of `Order<T>`, what each type trains (`ObjectTypes.TrainsOf`), and the hero experience table, the
  constants of a kill's experience (below) and the day's hours of the map's gameplay constants, so `CastOn` and
  `CastAt` reach their effect once the test gives the spell one with
  `sim.World.Dummies.Spell(abilityId, "thunderbolt", SpellKind.Target, (caster, target, x, y) => ...)`,
  a hero levels past 10 when the map's constants allow it (`Hero.MaxLevel` and `Hero.ExperienceFor(level)` read the
  top level and the table, since 0.57.0), and dawn and dusk are the map's. The file is written after
  the build's compile, so a simulation is one build behind: build the map with `moonwell build`, then compile the
  tests again, whenever the object data, the spells or the constants change; a hero given a level past the top says
  so once in a development build, as that is the sign of a build behind. A map never built, or built before
  0.49.0, has none of it; in a development build a cast with no dummy type registered stops the next `sim.Run` with a
  message that says to build and compile again, and a release build returns false from the cast as before. It still
  gets none of the registrations that name a class (`WatchedBuff<T>`, `ListsBuff`, `BuffIcon<T>`), and none of what
  the build installs from the map's files: its ground, regions, bridges, cameras and the round icons.
- A kill gives the heroes in range its experience, since 0.58.0, where a simulation gave none before. The base is the
  dead unit's level in the map's gameplay constants (`GrantNormalXP` and its formula: 25, 40, 60, 85, 115, 150, 190
  for levels 1 to 7; `GrantHeroXP` by the hero level for a killed hero: 100, 120, 160, 220, 300), split equally among
  the living heroes of the killer's player within `HeroExpRange` (1200) of the dead unit, or among all of them
  wherever they are when none is within it (heroes 1,500 and 2,500 away got 16 each). For a unit of Neutral
  Aggressive, Neutral Victim or Neutral Extra each share is then cut to the percent of `HeroFactorXP` for the hero's
  level (80, 70, 60, 50 and 0), and a share that takes a hero over a level is cut by the old level's percent up to
  that level's experience and the rest of the base by the new level's; a unit of a player, also one a neutral gave it
  before it died, gives the whole share at any level below the top one (a Footman of Player Two gave 40 at hero levels
  1, 3 and 5, a level 3 hero 160, and Neutral Passive's units none). The sum is rounded once, at the end, inside the
  kill, before the death reactions run. Seen on 3.0.1.24371: units of level 2 and 3 by hero level (Neutral Aggressive,
  32 to 20 and 48 to 30, none from level 5), two heroes splitting (levels 5 and 4 got 0 and 10), `MaxHeroLevel` 20
  changing nothing, and one hero killing units of level 1 to 7 and 9 to 11 and then heroes of level 2, 3 and 4 from
  level 1 (20, 32, 20, 32, 48, 66, 81, 105, 128, 171, 203, 200, then 60, 60, 80, 94, all of Neutral Aggressive's); a
  barracks gave nothing, as `BuildingKillsGiveExp` says. The constants are the map's own (`war3mapMisc.txt` in the map
  or its assets, else the data set's), written by the last build like the hero table, so a test sees a changed
  `HeroFactorXP` after a build and a compile. A unit with a timed life or a summon gives half, the half cut to a whole
  number (85 gave 42, 40 gave 20), a hero of an ally within the same range shares the base when the killer's player
  gives that ally Shared Experience (a `Team` does) and gets none otherwise, and a unit killed with `Kill()` or by its
  timed life gives none, nor does a hero killed so, all seen (a killed hero's Stats - Level
  changes nothing). Not measured: units of level 8, the kill of a unit that is the killer's own, and a hero whose
  experience is suspended (`SuspendHeroXP` is not played). Setting `sim.World.KillsGiveExperience = false` turns it
  off for a map whose tests give the experience of a kill by hand; the map's own code that does so now sees the game's
  experience on top of its own.
- A start registers the map's save classes itself (since 0.49.0), as the build's `SaveData.g.cs` is compiled only for
  the game: every class deriving from `SaveGame` in the map's assembly and the libraries of its own, by the same rules
  as the build's, so `SaveGame.Save`, `FromCode`, `Typed` and `scope.Load` work in a test and make the code the game
  makes for the same values, for the same player start name: a person's slot is `Player 1` in a simulation and `Local
  Player` in a single-player game, so player one's code from a default start is not the one a single-player game
  makes, while player two (`Player 2` in both) makes the same code and loads the other's. To load a code saved in a
  single-player game, or to make the code it would, start the simulation with the slot named: `Simulation.Start(map,
  names: new Dictionary<int, string> { [0] = "Local Player" })` (since 0.50.0; the key is the slot, 0 for player one).
  The name is there from the first `OnGameStart` on, and is the one the seal takes: `sim.World.Rename` after the start
  changes what `Player.Name` reads and not the start name. With the same name the game's code and the simulation's
  were seen equal character for character, in a run of 12-14 (a game code is not pinned by a test here, as no class of
  the repository's made it). A saved member of a type the build refuses stops `Simulation.Start` with the build's
  message. A test that registers a class by hand with `SaveGame.Register` after the start replaces the one made here,
  and needs none. The classes are found from the assembly of the map's class, as the build finds them, so a save class
  that lives only in the test project is not found.
- A map whose assembly names `RealTime` has the date shared before its start (since 0.49.0), as the built map's start
  has it, so `RealTime.Now` reads in the first `OnGameStart` and the start does not wait. The date is `0` (1970-01-01)
  unless the test gives one: `Simulation.Start(map, realSeconds: 1793664000)`, seconds since 1970, which is there from
  the first `OnGameStart` on, with no report. `sim.World.RealSeconds = ...` after the start sets the date from then
  on; it goes on with the game's time (`sim.Run(10)` adds ten seconds). The map's own assembly is read, not its
  libraries': a map that names `RealTime` only in a library of its own reads 1970 with the report, as before. A map
  that names none shares nothing, and `RealTime.Now` still reports and reads 1970. `RealTime.LocalNow` reads
  `RealSeconds` plus `sim.World.RealOffset` inside `Local.For`, as before.
- A start does not run the build's generated `ObjectRegistry`, which also registers the casting dummy's type and each
  spell's order (`ObjectTypes.DummyType` and `ObjectTypes.CastOrder`, which the build works out from the object data), so
  `CastOn` and `CastAt` make no dummy and no effect in a simulation until a test registers them with the values written
  in the map's `Generated/ObjectRegistry.g.cs`, and gives the spell an effect:
  `ObjectTypes.DummyType(ObjectTypes.FourCC("hMWd"))`, `ObjectTypes.CastOrder(abilityId, "thunderbolt", false)` and
  `sim.World.Dummies.Spell(abilityId, "thunderbolt", SpellKind.Target, (caster, target, x, y) => ...)`. In a development
  build a cast made without them stops the next `sim.Run` with a message that says so; a release build returns false
  from the cast as before.
- Using an item with `unit.UseItem(item)`, with no place and no target, leaves the unit with no order, as the game's
  does (seen 11-30): `CurrentOrder` reads idle at once and `Nodes.UseItem` succeeds in its first pass. A use at a
  place or on a target by a played unit is a cast over time (since 0.50.0): the order (852008 plus the slot) is kept
  while the unit walks into the range of the item's ability (the range `SetItemAbilityData` gave, else on .NET the
  ability's in the object data; with neither the unit walks up to its target and no spell event comes), and the cast
  comes no sooner than 0.12 s after the order (6 steps, seen 12-14), the step after the unit stands in range if that
  is later: the ability's channel, effect and finish events, then the use event, with the charge taken in the use
  event (the events read the charge the item had, the use event one less), and the unit idle. Another order before the
  cast drops the use with nothing taken. Not simulated: the ability's own cooldown and mana cost, which a use takes in
  the game, its end-cast event (not seen), the turn and the cast point inside the 0.12 s, and the 0.12 s after a walk
  (the game's 0.96 s for 900 was seen as a whole). A unit the simulation does not play keeps the order until a test
  clears it and spends no charge. `AddAbility` on a unit that carries an item giving the same ability answers false
  and keeps no copy, so the unit has the ability only while it holds the item, as the game's `UnitAddAbility` does.
- An item made in a simulation (`Item.Create<T>`, a purchase, a placed item) starts with the charges its type
  declares, as the game's `CreateItem` does: `Default.Charges = 3` of a class reads 3, a Wand of Negation 3, a Potion
  of Healing 1 and Claws of Attack 0; a type with no object data reads 1 until set. A use with no place and no target
  takes one charge off before `OnItemUsed`, so a wand of 3 reads 2 in it (seen 12-09); a use at a place or on a target
  takes it when the cast happens, as the game does (0.12 s after the order when near, 0.96 s after a walk of 900, seen
  12-14), by a played unit and none by one that is not played. A perishable item whose last charge a use takes is
  removed after the use event's reactions have run, as the game does (seen 12-14): inside `OnItemUsed` its type still
  reads and its `Charges` read 0, `IsGone` false; after the `UseItem` call (no target) it reads gone, and after a cast
  a tick later, when its `OnLeave` runs (since 0.50.0). Whether the game fires a drop for it is not seen; the
  simulation fires none that a reaction hears.
- An item is refused when everything its abilities restore is full (since 0.57.0), as the game refuses it:
  `unit.UseItem(item)` answers false, with no order, no use event and the charge kept. A Potion of Healing is refused
  at full life, a Potion of Mana at full mana, and an item of Item Heal/Mana Regain, or of an Item Healing and an Item
  Mana Regain ability in its list, only when life and mana are both full: at full life with mana missing it is taken,
  as in the game (seen 3.0.1.24371). A map's own item based on those abilities is refused the same way; one based on
  another ability is not, as in the game.
- A use with no place and no target is an order of the slot's own, as the game gives it (since 0.57.0): 852008 plus
  the slot, nameless, `Order.Kind` None, at the unit's place, heard by `OnOrdered` before the use event. It is
  measured with potions and an item of a heal and a mana ability, not with other kinds of item, and a use at a place
  or on a target gives no order event here. Only the first ability of an item acts in the game (an item of a heal and
  a mana ability heals life and gives no mana, though the use is taken at full life), and a simulation takes the
  charge and runs the use event but restores nothing at all.
- Not refused, because not measured: an item with an ability beside those that restore life or mana, one whose
  abilities the test gave by `SetItemAbilityData`, and a unit with no life numbers.
- A smart order on a tree by a unit with none of the harvest abilities (a hero) answers false with no order event, and
  an attack order on it is an order to the tree's place with no target (since 0.57.0, seen with a Paladin; other units
  that cannot harvest are assumed to be treated alike). A unit counts as harvesting when one of its abilities derives
  from a standard harvest ability (Harvest, Harvest Ahr3, Harvest Ahar or Gather), so a worker of the map's own built
  on one is not refused. A unit whose abilities the simulation does not know (a type with no object data, and every
  unit in Lua) takes the order as before. A Peasant's smart order, and a smart order on a gate, are target orders,
  `Order.Target` the destructable. This holds for the types in `sim.World.TreeTypes`. Where the game gives a plain
  `Destructable` in `Order.Target`, a simulation gives the class the map registered for the type or Moonwell's
  standard one, so `order.Target is SummerTreeWall` is true there and false in the game, where a destructable made
  with `Destructable.Create(typeId, ...)` has no class of its own.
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
- A simulation installs neither the [Terrain](terrain.md#terrain) nor the [Pathing](terrain.md#pathing) package by
  itself, except for a map that references the physics package (the Spells package does, through its missiles and
  pushes), whose start installs the ground as `sim.InstallPathing()` does (since 0.59.0): a `Bolt`, `Wave`, `Dash` or
  `Leap` flies and moves its caster in a test of such a map with no call. For any other map, code that calls
  `Paths.FindPathFor`, `Paths.CanStand`, `Terrain.IsWalkable` and the like throws until the test installs them: `var
  ground = sim.InstallPathing();` (after the start, before the code that asks). The ground is flat at height 0 over
  the whole world (the map's own size, below) and, since 0.58.0, has the map's own pathing (below); where a map has
  none it is open: walkable, flyable and buildable everywhere and with no water. Shape it with `ground.Block(minX,
  minY, maxX, maxY, GroundKinds.Walk | GroundKinds.Build)` (`GroundKinds.Fly` and `Float` too), `ground.Water(...)`
  and `ground.Clear(...)` (open ground, also where the map's pathing is a wall), each by the 32 by 32 cells the rect
  touches; and give the types the code asks of with `ground.UnitType("hfoo", 31f, Movement.Ground)`. A game started
  with a map whose last `moonwell build` used the pathing package has its unit types already (since 0.57.0, whether or
  not its code asks a type's size) and its building types when its code asks where a building fits (since 0.49.0):
  `sim.InstallPathing()` applies them from the map's assembly, so `Paths.CollisionOf`, `FindPathFor`, `CanBuild<T>`,
  `BuildPlace<T>` and `BuildSpots<T>` answer for the map's types with no hand table, and what the test gives by
  `UnitType` and `Building` comes on top: the same id replaces the build's row, the others stay. Without a build (an
  empty `Simulation.Start()`, or a map not built since 0.49.0) they know only the types given, and the three building
  calls throw for a type with no row. Give a building with `ground.Building("hhou", 4, 4)`: its id, its cells across
  and up (cells of 32: a Farm is 4 by 4, a Town Hall 16 by 16), then the ground none of its cells may have (`avoid`,
  by default `BuildingGround.Unbuildable`, which `Block` makes), the ground each must have (`need`, as
  `BuildingGround.Blighted` for an Undead building) and its `kind` (`BuildingKind.TakesGold` for a hall, refused
  within 768 of a gold mine; `GoldMine`). A footprint of only some cells of its rectangle cannot be given by hand.
  Units stand in the way as the package sees them in the game: a living, shown unit on the ground, a building too,
  takes the square its collision size gives, and a unit's own square does not count against it; paths, as in the game,
  see the ground and what is set on it, destructables and buildings, not units. Left out: a unit's movement reads as
  `Ground` unless it flies and deformations are not kept; what the pathing file does not hold (trees, buildings and
  the starting blight) is what the map's code or the test makes. The answers are the packages' own code on a fake
  ground, not the game's: not checked in the game, so check a route's exact points there.
- With the [Frames](frames.md#frames) package in the map, the simulation installs a fake frames world before any `OnGameStart`,
  so a component that adds a frame at its start, or a test that adds one before it, works. `sim.Of(frame)` reads what
  the map set on the frame (`Text`, `Value`, `Alpha`, `Scale`, `Shown` on this machine, and the rest; a
  `ProgressBar`'s `Value`, `Min` and `Max` as the bar reads them, since 0.62.0), and
  `sim.ShownTo(frame, player)` whether that player sees it: it and every frame it is in have not ended, are `Visible`
  (honouring `Visible` set inside `Local.For` on `sim.World.LocalSlot`), and none is
  another player's. `sim.Click(button, player)` raises the click as that player, so `Clicked` runs with them, and throws
  when the player could not click: the frame is hidden to them or does not take the mouse, or nothing listens to it. It also works on a `Panel` with `Clicked`, `Dropped` or `Draggable`, which listens on its own catcher (since 0.47.0).
  A frame set inside `Local.For` is one machine's alone: `sim.Of(frame).Shown` reads this game's local machine
  (`sim.World.LocalSlot`), and `sim.ShownTo` and `sim.Click` follow it for that slot. `sim.Frames` is the fake world itself, for the rest (the frames made, the TOC files loaded).
  `sim.TypeInChat(player, "-hi")` types in a person's chat box (its text becomes that, which runs `TextChanged` with it),
  `sim.PressEnterInChat(player)` sends the line as the game does (the chat line reaches `Chat` and `Command` first, then
  `TextChanged` with nothing and `Submitted` with the line; an empty line sends no chat line) and `sim.PressEscInChat(player)`
  closes the box and clears it, sending nothing. They throw `ExpectationFailed` for a slot no person plays.
- `sim.RectOf(frame, aspect)` (since 0.62.0) gives where a frame lies as a `ScreenRect` (`Left`, `Bottom`, `Right`,
  `Top`, `Width`, `Height`, `Overlaps(other)` and `Contains(other)`), in the game's units, for a window whose width
  over height is `aspect` (4:3 unless given: `16f / 9f`). It follows what the map set: the anchor and offset on the
  parent, a `Fill`, `Attach` ties, the size and the frame's own `Scale` (it grows about its anchor), up to the screen
  root, which spans the whole window, or under `Screen.AddOver` the 4:3 middle, so a frame anchored to the right
  follows the window's edge. A test checks that two frames do not overlap, or that one clears the console:
  `sim.RectOf(window, 16f / 9f).Overlaps(ScreenRect.Console())`. `ScreenRect.TopBar(aspect)` is the top 0.022 of
  the whole width and `ScreenRect.Console()` the bottom of the 4:3 middle up to 0.16, the box the art lies in (0.13
  above the unit's panel, 0.10 clear in the middle over it); both are about, seen in Classic graphics, and the
  parts of the HUD that the game moves are not given. It throws, and gives no rectangle, for a frame with no size of
  its own here (a label's height, which its lines give, a frame the game sizes, a template's size that the test gave
  the fake no word of), a tie to a piece of the game's HUD, a frame under one of the game's frames, a frame in a
  parent whose `Scale` is not 1 (what a parent's scale does to a child's place is the game's own rule, not
  measured), and one not added or ended. Compared with the game's own picture at 1600 by 900 (6 frames: anchors on
  four sides, a tie, a scale of 0.5, `AddOver`), every frame's edges were the same to the pixel.
- With the [Input](frames.md#mouse-keyboard-and-camera) package in the map, the simulation installs a fake input world
  before any `OnGameStart` (since 0.57.0), so `player.Camera()`, `cine.Camera()`, `player.Keyboard()` and
  `player.Mouse()` work in a test, and a test can press a key, click the ground and read each player's camera: see
  [Input and cameras](#input-and-cameras).
- No destructable type is a tree in a simulation until a test adds it to `sim.World.TreeTypes`: `IsTree()` reads false.
- `unit.Damage(destructable, amount)` takes the destructable's life as the game does (since 0.62.0): by the amount, as
  it is, whatever the attack type and damage type (a destructable has no armor), a fraction too; 0 and a negative
  amount take nothing. A life left at 0.405 or less is its death, run inside the call with `OnDeath` and the
  components' reactions, life 0 after and no killer. A dead destructable, a removed one and an invulnerable one take
  nothing. No damage event runs for a destructable, in the game as here. A unit's own swing and a spell's area do
  not reach destructables in a simulation: call `Damage` for it, or `Kill()`.
- With a map, a player's files go in the folder the build would pick: the map's `SaveFolder`, else its name, else the
  map project's name, in letters and digits (and hyphens and underscores in a `SaveFolder`), so `sim.World.Files` holds `MyRpg\settings.txt`. An empty game writes
  under `Map`. A computer's slot has its `Slot`'s `Name`, as in the game; a person's slot stays `Player 1`, where the
  game shows the person's own name.
- With a map, each slot the map does not list is seated as the game has it: slots 0 to 23 are `Empty` with
  `Controller.None`, and slots 24 to 27 `Playing` as `Controller.Creep`; a listed slot has the controller its `Slot`
  gives (a `Controller.None` one is `Empty`). Every person the map lists plays unless `People` cuts them. A
  `Controller.Neutral` slot reads `Neutral` and `Empty` (since 0.57.0, seen in the game), also when `Slots` lists it,
  and a person `People` leaves out reads `User` and `Empty`: neither is in `Player.Playing` or `Player.Users`. A test
  that seats a slot itself, `sim.World.SetSlot(5, SlotState.Playing, Controller.User)`, wins over this. A game started
  with no map seats nothing.
- A test chooses who plays on the map class it tests, without reflection (since 0.57.0):
  `Simulation.Start<Settings>(options: new StartOptions { People = 3 })` seats the first three persons the map lists,
  keeps its computers and leaves its other person slots empty; asking for more than the map lists throws
  `ArgumentException`, and `Slots = new List<Slot> { ... }` gives slots of the test's own in place of the map's
  (`People` cuts those too). A map that lists no slots gets its persons in slots 0 up, each alone on a team of its
  own: what the game does for the teams of such a map is not measured. A map of `Slots.Open(count)` (since 0.63.0)
  starts `count` persons the same way: each on a team of their own, so each is the others' enemy, and Human, with the
  start places the map gave. A test says what the lobby's players picked with `Slots`, one `Slot` for each with its
  team, race and `Controller.Computer` for a computer: `new Slot(0, allies, Controller.User, Race.Orc)`.
- Components in front of the map's own: `StartOptions.ComponentsBefore = map => new List<GameComponent> { new Probe()
  }` makes them after the map's constructor and starts them before the map's components, which stay. The rule for a
  static `Current`: of the components of one class made in a start, the last made owns it. `components:` are made
  before the map, so a map's constructor that makes one of the same class leaves `Current` on the map's discarded one
  (no error, and the seats stay empty): put it in `ComponentsBefore`, or make the map first (`Start(new Settings(),
  components: ...)`).
- `sim.Leave(player)` makes a person leave in one call: their slot turns `Left` (the input package lets go of their
  keys and camera), then the game's leave event runs `OnLeave` of the game's components and of the leaver's own, with
  the slot reading `Left` there, so `Player.Users` no longer holds them; a sharing request still waiting on them
  (`Load`, `ReadFile`) answers null. `sim.World.SetSlot(slot, SlotState.Left, ...)` alone does the slot and the input
  world and no event. Not measured: a person's leave in an online game. The order (state, then event) is assumed, and
  units, alliances and resources stay as they were, as the game left them for a computer taken out with
  `RemovePlayer`; what happens to the leaver's units is the map's own code.
- Files before the first instant, one set for each person: `StartOptions.Files = new Dictionary<int,
  Dictionary<string, string>> { [1] = new() { ["save.txt"] = text } }` puts the file in front of the person in slot 1
  as `PlayerFile.Write` would have written it (the path is under the map's save folder). Each person's `Load` and
  `ReadFile` reads their own, as their machine does in the game: for a person other than `sim.World.LocalSlot` the
  read runs with that slot as the local one and its answer arrives as that person's sync messages a step later. A
  person's own `PlayerFile.Write` writes only on their machine, so for another person than the local one it writes
  nothing here: `sim.WriteFile(player, path, text)` puts the file there, `sim.ReadFile(player, path)` gives the text
  of a written file as the map wrote it (unescaped and joined; an encrypted file reads as its letters), and the raw
  pieces are `sim.World.FilesOf(slot)` (`sim.World.Files` is the local player's). Only one person's machine was seen
  in the game; that each person's file is read by that person's machine and shared with everyone is how Moonwell
  shares it, and was not seen with more than one person.
  A simulation reads a path once a game, as the game's `Preloader` does (`sim.World.PreloaderReadsOnce`, true
  unless set false): a file put in place with `sim.WriteFile` or `sim.World.Files` after the map read that path is
  not seen by a later read, and what the map writes itself with `PlayerFile.Write`, `WriteAs` or `Save` reads back
  as last written, as in the game since 0.58.0.
- `sim.Errors` keeps every error and refusal the map's game reported (since 0.57.0), in order and whole, in every
  build: the red line on the screen shows each at its first time and every power of ten, and a release build's leaves
  the message out, where `sim.Errors[i]` has the `Label`, `Message`, the `Exception`, `Where` it came from,
  `IsRefusal` for a call Moonwell refused and the `Time`. `sim.Errors.ExpectNone()` at a test's end throws
  `ExpectationFailed` with every line, `sim.Errors.From("Label.")` picks those of a label, and `Clear()` forgets them.
  `new StartOptions { FailOnError = true }` makes the start, `Run` or `RunUntil` that an error came in throw at once;
  it is off by default, as a map's tests may pass over errors they never looked at. The checks only a development
  build makes (`Dev.Report`) do not run in a release build, so a release run keeps none of those.
- A removed unit's handle stays queued in `FakeWorld` until the next clock advance and is forgotten by the 0.25 s sweep
  (and development builds track ended objects weakly for leak checks), so `WeakReference` collection tests after `Remove()`
  should advance time (such as `sim.Run(1f)` or `sim.Run(5f)`) inside a non-inlined helper before triggering GC.
- To find out whether your own code still holds a unit it removed, keep a `WeakReference` to it, as the
  [leak check](build.md#the-leak-check) does in the game, and look after a collection:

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
- What the map printed is in two lists of `sim.World`. `Game.Print(text)` is a line for everyone, in `Printed`.
  `player.Print(text)` is a line for one player, in `PrintedTexts`, with the slot it went to in `PrintedSlots` and its
  seconds on the screen in `PrintedSeconds`; `player.Error(text)` is there too, as "error: " and the text. A test that
  looks for a line in `Printed` finds none of a player's.
- `sim.World.StartCasting(unit, abilityId, target, x, y)` and `TakeEffect(unit, abilityId)` run a cast's events: the
  effect event has the target and place `StartCasting` was given, unless `TakeEffect` is given its own. An order to a
  played unit does not reach them unless `sim.World.PlaySpellEvents` is set (see the cast's bullet below); a played
  unit's use of an item on a target or at a place runs its ability's events itself.
- `sim.World.StartResearch(building, upgradeId)`, `CancelResearch` and `FinishResearch` run a building's research as
  the game's events do, as `StartTraining`, `CancelTraining` and `FinishTraining` run its training
  (`StartConstruction` and `StartUpgrade` are the same for them): `Unit.OnResearchStarted`, `OnResearchCancelled` and
  `OnResearchFinished`, those of its components, and the game's. `FinishResearch` first takes the building's owner one
  level up (the game's finish event reads the new level, seen 11-08), then runs `Upgrade.OnResearched` for that level
  once, then the building's reactions. `sim.World.Research(player, upgradeId, level)` sets a level with no event, as
  `SetPlayerTechResearched` does; `player.SetLevel<T>()` runs `OnResearched` for each level gained, with no building's
  reaction. The three take no cost and give no refusal: they tell only the events, and a finish is not held to the
  upgrade's top level.
- `sim.World.RunProduction = true` (since 0.62.0) makes a simulation carry out the orders to train, research, build
  and upgrade a building that a map or its computer player gives, by its clock; it is off unless set, and then nothing
  below changes. It needs a `Simulation`, since the clock is its step, and it takes what the game takes, in the order
  the game does:

  ```csharp
  var sim = Simulation.Start<MyMap>();
  sim.World.RunProduction = true;
  var player = Player.One;
  player.Gold = 1000; player.Lumber = 200; player.FoodCap = 20;   // mining is not played: a test gives the gold
  var barracks = Unit.Create<Human.Units.Barracks>(player, 0f, 0f, Game.Instance);
  barracks.Train<Human.Units.Footman>();       // true: 135 gold taken now, the start reaction has run
  barracks.Research<Human.Upgrades.Defend>();  // true: waits behind the Footman in the same queue
  sim.Run(20f);                                 // the Footman is made at the barracks' place, OnTrained ran
  ```

  - A training or a research is refused (answers false, takes nothing, fires no event) for a building that is still
    rising or upgrading, a queue that holds seven, a type or upgrade the building does not list, a requirement the
    player does not meet, too little gold or lumber, an idle building with too little food (the food used plus the
    unit's above the cap), and a type at the player's tech limit (`SetTechMax`). A requirement is met by a standing
    unit of the type, or of a type listed in its Dependency Equivalents, or by the upgrade at level 1 or more; a
    building still rising counts for none. A research refuses a level past the upgrade's last, and an upgrade already
    in a queue. A hero takes a hero token (`player.HeroTokens`) in place of its gold and lumber when the player has
    one.
  - A taken order fires the order event, takes the whole cost (gold, then lumber), then, when the building was idle,
    the start reaction (`OnTrainStarted`, `OnResearchStarted`), all inside the call. An order that waits starts when
    the one before is done, with no cost, and takes its unit's food as it starts: it waits at the front, even when
    ordered with the food full, until the cap has room (seen at 2 of 2: the second Footman began when the cap rose,
    and took its 20 s from then). The queue runs one at a time, each for the type's build time (the upgrade's time at
    the level it gains) counted in the play's 0.02 s steps, so `Run` in one large step and in many small ones give the
    same.
  - A trained unit is made for the owner at the building's place and the reactions run in the game's order: the unit's
    own, the map's `OnUnitCreated`, then the building's `OnTrained` and its components'. A research puts the owner a
    level up first, runs `Upgrade.OnResearched`, then the building's `OnResearchFinished`. The building's
    `CurrentOrder` reads "" meanwhile.
  - `unit.Cancel()` takes the last entry of the queue, fires its cancel reaction, then gives back all of its gold and
    lumber, and its food (a hero's token when it took one). A building that dies gives back everything in its queue
    before its death reaction, with no cancel reaction; one that is removed gives it back inside the call, and the
    spent totals of `player.GoldSpent` and `LumberSpent` hold the cost while it waits and not after a refund (a
    removal's refund is not taken off them).
  - `Build<T>(x, y)` is refused for a type the worker does not list (`Builds`) and for a requirement the player lacks,
    and the same building asked again of a worker that is raising it. A taken order fires the order event and takes
    the gold, then the lumber, inside the call; with too little of either it is taken all the same and the worker
    reads no order and never goes. The worker needs numbers (`sim.SetNumbers`, for its move speed) and walks until it
    is 60 from the site, which starts the building: it is made with a tenth of its life, `OnConstructionStarted` runs,
    and its life grows to the most over the build time. At the end the player's food cap grows by what the type gives
    and `OnConstructionFinished` runs.
  - What the worker does while the building rises is its race's: a Peasant is given the repair order on the building
    (an order event outside any call) and the building rises only while a worker of any player is on that order with
    the building as its target, so a move or a stop of its Peasant pauses it and `OrderOn(Orders.Repair, building)` by
    that Peasant or another takes it up again (a building whose Peasant died waits for another); one worker or several
    give the same speed, and a second worker's help is not played. A Peon or a Wisp is hidden inside and comes out
    reading no order when the building is done. An Acolyte reads the building's type for a second, is free (it may lay
    down another of the type then), and the building rises alone.
  - A worker that gets another order, is killed or is removed before it starts gives the whole cost back first, inside
    the call. `building.Cancel()` on a rising building gives 75 % of the cost back, rounded down, then the building
    dies, then `OnConstructionCancelled` runs. A rising building that is killed gives nothing back.
  - An order by a hall's type id to a type its `UpgradesTo` lists is an upgrade: it takes the new type's cost, runs
    `OnUpgradeStarted`, keeps the type until the new type's build time is up, refuses training meanwhile, and
    `Cancel()` gives back 75 % of the cost before `OnUpgradeCancelled`; a hall killed meanwhile gives nothing back.
    Training in a hall that is upgrading, and an upgrade ordered while it trains, are refused here; the game's answer
    was not measured.
  - Not played in building: whether the site can be built on (ask `Paths.CanBuild` first), the grid the site is moved
    onto, the worker's walk back to a building it is put on again by `repair`, a second worker helping, repair of a
    finished building, the night elf Ancients that take their Wisp with them, and orders to a hidden worker. Whether a
    building under construction counts for a requirement was not measured; here it does not.
  - The food follows the units (seen 12-16): a unit made, by training or by `Unit.Create`, adds its type's food to
    `player.FoodUsed`, and a Farm that stands adds its food to `FoodCap`, on top of what a test set by hand; a death
    takes it off at once and a removal within the frame (here at once), also a hero's, which holds none when dead; a
    change of owner moves both; a Farm that rises gives no cap until it stands, and none is lost when a rising one
    dies. A trained unit's food is counted once, as it started, before any reaction to the unit runs, so a reaction
    that makes or kills a unit leaves the food right. Setting `FoodUsed` or `FoodCap` by hand changes the number the
    rest builds on. Setting `RunProduction` to true counts the food and the cap of every unit that stands then, once
    (a map's own start makes its hall and workers before a test can set it), so give the numbers (`SetProduction`; on
    .NET the object data has them) before setting it. Setting it false stops the counting and the play and leaves what
    was counted as it is; setting it true again counts only the units not counted before. A type whose food the
    numbers do not give counts none.
  - Where the numbers come from: a unit type's cost, build time, food, requirements, what it trains and researches and
    an upgrade's levels are read from the object data on .NET, for the map's own types and for the standard ones.
    There is no object data in Lua, so there a test gives them: `sim.SetProduction(typeId, new ProductionNumbers {
    GoldCost = 135, LumberCost = 0, BuildTime = 20, Food = 2 })` for a type, with `Trains`, `Researches`,
    `UpgradesTo`, `Requires`, `Equivalents` and `FoodMade` for a building, `Builds` and `Race` for a worker, and
    `sim.SetUpgrade(id, new UpgradeNumbers { ... })` for an upgrade; what a test gives replaces the object data on
    .NET too. A number that is not there is not taken as 0: the order throws an `InvalidOperationException` that names
    the type and what to give.
  - Not part of it, and not simulated: mining and chopping (a test gives the gold), a rally point, where beside the
    building the unit stands (it is made at the building's place; the game put two Footmen of a Barracks made at (0,
    0) at (-176, -208) and (-112, -208), and the rule was not separated), what a paused building does, a building that
    changes owner while it works, a hero limit and a hero type the player already has (not measured), what a click on
    an entry that is not the last does, and the order event of a refused order (none is fired here; not measured).
    Whether an idle building refuses an order for want of food was not measured for training (a hire is refused at a
    full cap). A food cap past `FoodCapCeiling` is not held to it. `Advance` plays no production, only `Run` does.
    `StartTraining`, `FinishTraining` and their like stay, and may be mixed with it.
- `unit.Cancel()` (since 0.50.0) reaches the simulation as the order 851976 and, unless `RunProduction` is set (above),
  cancels nothing: the fake does not know what a building is training, upgrading, researching or building, so it
  answers as it answers any order (`OrderAnswer`), runs the order reactions, and leaves the building on the order it
  had, as the game's reads 0 there. The game answers true for an idle building and does nothing, false for a unit that
  is no building, and takes the last entry of a queue of units, which the simulation does not (seen 12-14).
  A test that wants the cancel's reactions calls `CancelTraining`, `CancelUpgrade`, `CancelResearch` or
  `CancelConstruction`; nothing is given back to the player either.
  The string "cancel" is no order of the game's, so `Order("cancel")` answers false there too and issues nothing
  (since 0.50.0).
- With the [Areas](#areas) package in the map, an `Area` hears units enter and leave in a simulation: a unit that walks
  or is moved by code (`Teleport`) across its edge fires `OnUnitLeft` and then `OnUnitEntered` inside the step or call; a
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
- A hero made in a simulation has 1 skill point, as a new Paladin has in the game (seen 10-21), and each level it
  gains by `SetLevel` or experience gives one more, before the level event, which reads the final points. A Paladin
  read 5 points at level 5 and 10 at level 10 with none spent (seen 11-02 and in the talents probe), so
  `hero.SetLevel(12)` then `hero.Learn<Spell>()` learns, as it does in the game. Experience gives them the same way (a
  hero at level 5 by `AddExperience` alone read 5, seen 12-14). The points a hero is granted stop at the levels its
  spells have in all (since 0.50.0, seen 12-14): a Paladin, with four spells of 3, 3, 3 and 1 levels, reads 10 at
  level 10 and at every level to 15, a hero with five spells of 13 levels 13 from level 13, and one with no hero
  spells 0. Taking levels away (`SetLevel` to a lower level) unlearns first, as the game does from ten readings: each
  learned spell is cut to the level the new hero level allows (its required level, plus its level skip for each level
  after the first), then, while the learned levels exceed the new hero level, a level is taken from the first-listed
  spell that has one; the points read the new level (capped as above) less the learned levels, not below 0. The cap
  and the unlearning need the hero's spells and their levels, which only the object data gives, on .NET while a
  `Simulation` plays a hero of a type with data: a hero in a plain `FakeWorld`, or of a type with no data, is not
  capped (a point for each level), and a strip takes one point per level lost and leaves its learned levels as they
  are. Points set by a test (`SetSkillPoints`, or assigning `hero.SkillPoints`) are what they are then, and the levels
  it raises afterwards add to them.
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
  unless a test hides the unit: `sim.World.Dummies.Hide(player.Handle, unit.Handle)`. `player.Sees(x, y)` is true
  unless a `player.Hide(...)` of that player's covers the place (the newest vision over it says, as in the game), so a
  test hides ground with `Hide` and reveals it with `Reveal`. In the game a `Hide` over a place where the player's own
  unit stands leaves it seen (seen 12-16), while a simulation's `Sees` goes by the `Hide` alone. `player.IsObserver`
  is false and `player.Difficulty` is `Normal` for a computer's slot until a test sets them:
  `sim.World.SetObserver(slot, true)` and `sim.World.SetDifficulty(slot, AIDifficulty.Insane)`. A `Hint` or `Warning`
  is shown on the machine of the local player, `sim.World.LocalSlot`; the seconds it was given are in
  `sim.World.QuestMessageSeconds` (negative for the game's own time).
- A unit whose type has Spell Immunity (`Amim`, `NightElf.Abilities.SpellImmunity`: a Dryad, or a map's class that
  lists it) starts spell immune (since 0.49.0): `IsSpellImmune` reads true and a magic hit does nothing to it, as the
  game's did (seen 0.46.0). The simulation reads the ability each time it is asked, so `AddAbility` makes a unit
  immune and `RemoveAbility` ends it, as the game does for an ability added or taken away in play (a 50 magic hit did
  0 after the add and 50 after the remove, seen 12-14). A unit in `sim.World.SpellImmune` stays immune whatever
  abilities it has.
- `World.UnitsInWorld()`, which `GrowingWorld` and the debug tools ask, lists every unit in the world (since 0.49.0):
  those in `PlacedUnits` first, then each one `Unit.Create` or `SpawnUnit` made, in the order made, dead, hidden and
  Locust ones too, and none that was removed, as the game's enumeration over every player slot does (seen 10-17 for
  hidden and Locust units and corpses). A unit loaded in a transport is listed too, as the simulation lists it (seen
  12-14). A unit already in `PlacedUnits` is listed once, so the old `PlacedUnits.Add(unit.Handle)` is no longer
  needed.
- `World.DestructablesInWorld()` and `World.ItemsInWorld()`, which `Moonwell.Interactions` asks before its first find,
  list what a map made at run time as well as the placed ones (since 0.55.0): those in `PlacedDestructables` or
  `PlacedItems` first, then each `Destructable.Create` or `Item.Create` made, in the order made, each once. A dead or
  a hidden destructable is listed, as the game's enumeration lists a dead tree, and a removed one is not. An item
  a unit carries (its slots or bag) is not listed, nor one given straight into a slot, and an item the carrier drops
  only once it lies on the ground, as the game's did not (seen 11-02 and 12-15); a hidden item is listed, as the
  game's was (the simulation has no hidden items). A removed item never. Items in `PlacedItems` are listed as the
  test gave them, carried or not, bar a removed one.
- A hit on an invulnerable unit loses no life (since 0.55.0): `source.Damage(target, 50f, DamageKind.Universal)`
  answers a hit of 0 after its before-armor stage: the damaging event reads the amount asked, the damaged event 0,
  and the life stays, for hits from code, an area, a missile and a swing alike, whatever amount a reaction sets in
  either event, as the game's did (seen by a map on 0.48.0, 10-31 and 12-15). A kill by code and a set life still
  apply. An arrow in the air at a target made invulnerable reads its roll in the damaging event too. A target made
  invulnerable before the attacker's launch or damage point gets no event, and the attack is dropped, as in the game.
- A unit whose type flies (movement type Fly, a Gryphon Rider) starts flying at its object data's fly height (since
  0.49.0): `IsFlying` reads true, `IsGround` false, `FlyHeight` and `DefaultFlyHeight` the data's 240, and it takes
  the air hits and none of the ground ones, where it read as a ground unit before. `sim.World.MakeFlying(unit.Handle,
  height)` still makes any other unit fly. A hover type (a Death Revenant, a Banshee) walks as a foot unit does, and
  the game's `IsUnitType` agrees: ground true, flying false (seen 12-14). An amphibious type (an Ancient Hydra, a
  Dragon Turtle) reads `IsGround` false and `IsFlying` false in a simulation, as the game's `IsUnitType` does (since
  0.50.0, seen 12-14), yet is still targeted as ground: a ground-only attack or spell (`CanAttack`, `CanTarget`) takes
  it, as the game's did for a Footman's attack and Entangling Roots, and it walks in a `Paths` simulation as a ground
  unit does. Only the `IsGround` reading changed. `sim.World.MakeAmphibious(unit.Handle)` makes any other unit so.
- A hero's life counts its strength as the build counts it: `Start(map)` reads the hero bonus (life a point of strength,
  mana a point of intelligence) that the map's last `moonwell build` wrote, so a hero class's constructor reads `Default.MaxLife`
  as the total there too (700 for the Mountain King). Build the map before its tests; a map never built, and `Start()`
  with no map, read the base field (100).
- Every order holds the unit 0.16 s (8 steps) before it starts, a repeat of the same order too, as the game holds a
  unit up at each order. Then a move walks straight at the move speed and ends on the point; a speed set on the way is
  the speed of the steps after it (the walk is planned again from where the unit stands). An attack on a unit chases
  until the centres are as far apart as its attack range and both collision sizes, and swings at each cooldown, until
  the target is dead or gone. `smart` attacks an enemy and walks to
  anything else. An attack to a point fights the nearest enemy it acquires (below) on the way, then walks on. Hold
  position never moves and starts a swing at an enemy whose centre is within its attack range plus both collision
  sizes (since 0.52.0, as an attack's swing starts), its `CurrentOrder` reading "" as in the game.
  `stop` leaves
  the unit idle, patrol stands, and any other order that is no cast (`attackground`, `harvest`) ends after its hold.
- The fake knows the game's id of every order string in its ability data and of its base orders, in any case of the
  string. A string the game has no order for, such as a misspelled `"mvoe"`, answers false (since 0.59.0) and changes
  nothing: no event, the unit goes on with what it was doing, as the game's `Issue*Order` does. The order string of an
  ability the unit has is a string the game has an order for even where the table has no id for it (a map's own); it
  is taken, with the id 0, and leaves the unit idle at once, neither counted nor held.
- The simulation always listens for orders, so `unit.LastOrder` (name, kind, place, target, `Previous`) is kept for every
  order worth giving again that the test or the map gives, whether or not the map's code reads it, as in a built map. A
  harvest, a build or a repair is not one: `LastOrder` stays what it was, though the order is given
  (`unit.CurrentOrder` reads it).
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
- A paused or dead unit refuses an immediate order (since 0.55.0): `Order`, `OrderAt`, `OrderOn` and the same by id,
  and a build order, answer false with no order given and no event, and the unit goes on as it was (seen 12-15). A
  paused unit takes `stop`, by name and by id: true, with its event, and its current order stays what it was. A dead
  unit refuses that too. A stunned unit (a `BPSE` or `BSTN` buff) takes every order with its event and does nothing
  until the stun ends, then carries out the last order given (seen 12-15); a build order to it is refused. Where the
  simulation differs from the game: a stunned or paused unit's `CurrentOrder` reads its last order, not 851973; a
  stunned unit that was last given `holdposition` holds its position afterwards, where the game's stands idle; and
  `smart` at a place answers true here, where the game answers false though the order is taken and its event fires
  (seen 12-15, an ordinary unit; a building's rally `smart` is another case).
- A spell's order casts the unit's ability whose order string it is, read from the ability's object data on .NET (a Channel class's is its Base Order ID, the one the build gives it when it sets none; a
  test can give one with `sim.World.SetAbilityOrder(abilityId, "thunderbolt")`). The cast is taken, with its order
  event, and held as any order; then it goes off: the ability's cooldown starts and its mana cost is spent, those of
  the unit's level, and the unit is left idle, as the game leaves it at a cast's end. The cooldown and cost are the
  unit's own (`LiveCooldown`, `LiveManaCost`), from the object data unless code changed them. While the cooldown runs, or
  with less mana than the cost, the order is refused as the game refuses it: false, no order event, and the unit's
  attack goes on. A spell order at a unit (since 0.59.0) is refused too when the ability's Targets Allowed does not
  take the unit, or the unit is immune to spells. A spell's order of an ability the unit lacks is taken as a name the
  fake does not know.
- An ability's `LiveRange` reads the cast range its object data declares at the ability's level (`Default.Range` of a
  class, a stock ability's), on .NET, as `LiveCooldown` and `LiveManaCost` do, unless code or `SetAbilityData` gave
  another; so `Stat.CastRange` of 50 takes a declared 800 to 1200 with no range set by hand. It read 0 before 0.49.0.
  The area (`AbilityAreas`), the cast time and the durations are not read from the object data: they read what a test
  set, else 0; a Channel class's Follow Through Time is (see the cast below).
- A cast goes off where the unit stands, whatever its range, at the end of its hold: by default it fires no spell
  events, deals no damage and gives no buff. So `unit.Order<SomeSpell>(...)` then `sim.Run()` starts the cooldown and
  spends the mana, but a `SpellTemplate`'s `OnCast`, an ability class's `OnCasting`, `OnCast` and `OnFinished`, and
  the map's spell reactions do not run: an order does not reach `StartCasting` and `TakeEffect`. The game gives the
  channel event inside the order's call, the effect event the caster's cast point later (0.30 s for an Archmage, 0.40
  for a Mountain King) and the finish and end-cast events together a backswing after that, or the spell's casting time
  in its place (seen 11-19), and spends the mana and starts the cooldown with the effect: a new order before the
  effect spends nothing. Set `sim.World.PlaySpellEvents = true` to have a played unit's cast play these (since
  0.50.0): at the end of the hold the channel event (a `cast.Refuse` in `OnCasting` stops the cast with nothing
  spent), then the unit stands on the spell's order for its cast point, `sim.World.CastPointOf(unit)`: the unit type's
  own, which a simulation reads from the object data's Animation - Cast Point on .NET and `SetCastPoint` and the Stats
  package's `CastSpeed` change, as they changed the game's (seen 11-21). Then the mana is spent and the cooldown
  started, the effect event comes, and the finish and the end-cast event come the ability's casting time later when it
  has one (`SetAbilityCastTime`, not read from the object data), the Follow Through Time of a Channel class (its
  object data's on .NET, else the `SetAbilityChannel` or `SetAbilityFollowThrough` of a test), else the unit's
  backswing (`CastBackswingOf`); the order reads idle from the finish on. The events have the order's target and place
  (a unit target's own place, a point order's point, 0 and 0 for a spell with no target). A new order inside the cast
  point ends the cast with its end-cast event, no effect and nothing spent; one inside the backswing with its end-cast
  event and no finish. The caster's death ends a cast so, inside the kill, before the death event: a channel's pulses
  stop with it. A cast point of 0 puts the effect in the step of the channel event, and a backswing of 0 the
  finish in the effect's: `SetCastPoint(unit, 0)` and `SetCastBackswing(unit, 0)` give the earlier all-in-one-step
  play, and so does a unit type with numbers a test gave. The cast still starts at the end of the order's 8-step hold
  wherever the unit stands, where the game walks it into the cast range first and gives the channel event in the
  order's call when it is in range; a stun in the cast point does not interrupt the cast (the unit waits and goes on).
  In the channel of a Channel class with Disable Other Abilities on, which is the default, a played unit does what the
  game's does: its stop is answered true and changes nothing, every other order is refused (a move, hold position,
  attack, smart and another ability's), and the channel runs its Follow Through Time to the finish (`RanToEnd` true);
  with the field off any order, and a stun, ends it with no finish (the game's Storm Bolt ended a Blizzard and such a
  Channel class at the bolt's landing, and a locked one ran its 6 s; seen 12-16). The game's unit took its last order
  up again when the stun was over, which a simulated one does not. The cast point of a locked channel is not held.
  Call `StartCasting` and `TakeEffect` yourself when a test depends on other timing.
- Units a test places fight each other: an enemy pair with weapons acquires and swings at the next step, so a spell's
  damage reads too high by what they dealt. `AcquireRange = 0` on each (`unit.AcquireRange`) keeps them idle.
- A swing is an attack of damage type normal, its damage and dice plus the green damage bonus the unit has at that
  swing (`Stat.Damage`), and the next one comes a cooldown later: the base cooldown over 1 plus the unit's attack speed
  bonus then (`Stat.AttackSpeed`), held between a fifth and five times the base. The attack range is a number of the
  unit's own that starts as its type's. An idle unit with an acquisition range and a damage attacks the enemy
  it acquires, never Neutral Passive or Moonwell's dummies, with no order event, not counted or held. It acquires an
  enemy whose centre is at most its acquisition range plus its own collision size plus the enemy's away (edge to edge
  within the range), and only one its owner sees (below). Of several it takes the best tier (below), the one with the
  nearest centre within a tier, the one made first among equals, whatever their sizes. A swing starts, and a chase
  ends, where the centres are at most the attack range plus both collision sizes apart, a ranged unit's as a melee
  one's: it does not stand still first, it walks until it is that near and swings there. The sizes are the object
  data's Collision Size on .NET (a peasant 16, a footman 31, a knight, a rifleman and a huntress 32, a tauren 48, a
  dragonhawk rider 8, a farm 72);
  `sim.World.CollisionSizes[unit.Handle]` gives a unit another, and a unit with numbers from `SetNumbers` has 31
  unless it is given one. Seen 12-14 (3.0.1.24371, hidden runs, scans 3 apart in both directions): a footman of range
  500 acquired a peasant up to 547.00 and not at
  550.01, a footman up to 562.01 and a tauren up to 579.01, a tauren (48) 564, 579 and 596, a rifleman (32) 648, 663
  and 680, a dragonhawk rider (8) 624, 639 and 656, with no exception in 216 cases; a footman of attack range 90 began
  its swing at 137, 152, 169 and 193 against a peasant, a footman, a tauren and a farm, a rifleman of 400 at 448, 463,
  480 and 504, a dragonhawk rider of 300 at 324, 339, 356 and 380. Seen 12-14 too (since 0.52.0): a held unit started
  a swing at a target that stood still iff the centres were at most its attack range plus both sizes apart, in all 12
  pairs (a footman against a footman 152 and not 155, a rifleman against a footman 463 and not 466, a dragonhawk rider
  against a tauren 356 and not 359, a footman against a farm 193 and not 196), for its first swing and for each later
  one, and never moved. The range buffer plays no part in starting a swing, and a held melee unit neither swung at nor
  walked toward a target beyond that though inside its acquisition range. A structure as the acquirer, seen 12-14
  (since 0.52.0): a tower acquired and attacked at a centre distance of at most the less of its acquisition range and
  its attack range, plus both sizes, its own (72) counting: a Guard Tower (700 and 700) took a footman at 803 and not
  806, a peasant at 788 and not 791, a tauren at 820 and not 823; a Cannon Tower (800) at 903 and 906, 888 and 891,
  920 and 923; with the Guard Tower's acquisition range set to 500 the edge was 603 and 606, and set to 1000 it stayed
  803, so nothing was acquired beyond the attack range (a Cannon Tower with its acquisition range set to 1200
  took a footman at 901 and not 910). A tower took a building too (a farm, at 844 and 944), and a
  Scout Tower, with no attack, never acquired. An Orc Burrow with peons inside acted as a Guard Tower. The simulation
  plays a structure as one by the object data's building flag (`UnitKind.Structure`, which `MakeKind` gives a unit of
  numbers a test made) and takes its range as the less of the two; a unit that is no structure keeps its acquisition
  range whatever its speed. An Orc Burrow with no peons neither acquired nor attacked (seen 12-15); the simulation has
  no cargo and plays it as a Guard Tower, as its object data reads its attack enabled.
  Not measured: the exact edge at night. A unit under a brain's full control
  is put on hold position at that moment instead, as in the game.
- A unit takes only what its attack may attack, since 0.53.0 (seen 12-15, 3.0.1.24371, hidden runs). A unit acquires
  an enemy only if a weapon that is enabled (the object data's attacks enabled, `AttackEnabledOf`) has the enemy's
  kind in its allowed targets (`AttackTargetsOf`): ground, air, structure or ward, as the enemy is targeted as
  (`TargetedAsOf`). A footman and a knight never acquired a gryphon rider or a dragonhawk rider in range, a cannon
  tower no flyer, a siege engine (structures and debris) ignored a footman 156 away and took a farm and a guard
  tower, a flying machine (its first weapon, flyers only, is the only one on) ignored a footman and a farm and took a
  gryphon rider, and a rifleman, an archer, a guard tower and a dragonhawk rider took all four kinds. A candidate it
  may not attack is skipped and does not block: a footman with a gryphon rider at 200 and a footman at 400 took the
  footman. Attack-move ignores such an enemy entirely, and arrives when it would on an empty road. Hold position
  swings only at what the unit may attack. Never acquired by an idle unit: an invulnerable enemy, an ally, a neutral
  passive unit, and a hostile creep (a unit of Neutral Aggressive) by a unit of a player, awake or asleep; an
  attack-move takes a creep near its road by day (seen 12-15, at about 500) and a held unit swings at one in range at
  once, awake or asleep; a creep takes an idle unit of a player at 300 and 500, not at 700 (day and night). The
  simulation plays all of it, the creep rule since 0.53.0 (an idle unit took a creep before), and has no night. A
  unit with numbers a test made (`SetNumbers`) takes every kind, as before; a test sets what a unit may attack with
  `sim.World.SetWeapon` (a weapon's allowed targets as the object data
  writes them), `SetAttackEnabled` and `DisableWeapon`, and what an enemy is with `SetTargetedAs` and `MakeFlying`.
  - Which of several allowed enemies is taken, since 0.53.0 (seen 12-15, a rifleman as acquirer with a 24 by 23
    matrix of pairs both ways round, near at 100 and far at 500; a footman and a Guard Tower for the informative
    pairs): a ladder of tiers. An enemy of a better tier in range is taken over a nearer one of a worse tier, and
    within a tier the nearest wins. The object data's priority plays no part (footman types of priority 0 to 9: the
    nearest every time; a gnoll of priority 1 at 100 beat a footman of priority 6 at 500). The game's tiers, best
    first: a unit that can move, is armed with a weapon that may hit the acquirer and is no worker (footman, rifleman,
    archer, knight, paladin, gryphon rider, a gnoll and the rest tie; flying, summoned, hero and mechanical change
    nothing); a worker, or an armed unit whose weapon cannot hit the acquirer (a hippogryph for a ground acquirer); an
    armed unit that cannot move (a Guard Tower; a footman with speed 0 ties it); the Siege Engine; the Cannon Tower;
    an unarmed unit that can move (a sheep, a zeppelin, a footman with its attacks off); the Scout Tower; the farm;
    an armed ward (Serpent Ward); the unarmed wards. Whether the candidate fought the acquirer or its ally made no
    difference.
  - The simulation plays idle acquisition and attack-move by six tiers: 1 can move, armed (an enabled weapon and a
    damage), with a weapon that may hit the acquirer, and no worker; 2 a worker, or one no enabled weapon of which may
    hit the acquirer; 3 armed and cannot move (speed 0); 4 unarmed and can move; 5 unarmed and cannot move; 6 targeted
    as a ward, armed before unarmed. A unit with numbers a test made is armed by its damage and its first weapon, so
    it counts as the first tier when it can move. It lumps what the game splits: the Siege Engine (below the Guard
    Tower in the game; tier 2 here, with the Guard Tower), the Cannon Tower (below the Guard Tower; the same tier
    here), the Scout Tower (above the farm; the same tier here), and an armed mobile ward above an immobile one are
    not told apart, and no unit type is special-cased. Hold position picks by the same tiers (seen 12-15, a
    rifleman and an archer on hold with candidates at 150 and 400, both ways round: footman over a nearer peasant or
    farm, peasant over a nearer farm, the nearest among equals), still never moving; a Mortar Team on hold always took
    the far one, not explained. Not explained: with 10 units between two candidates of one tier the farther was
    taken twice; from 30 apart the nearest always.
  - Orders on what a unit may not attack, since 0.53.0 (seen 12-15): an attack order on it answers true for a unit
    that can walk, which walks all the way to it (to within 8 of its centre, following it), reads idle there, and
    never swings: a footman on a gryphon rider, a siege engine or a flying machine on a footman, a peasant on a
    gryphon rider. A unit that cannot walk answers false (a cannon tower ordered at a gryphon rider). A smart order on
    such an enemy answers false and gives no order. An attack order on an ally answers true and the unit attacks it,
    and one on an invulnerable enemy answers true and the unit walks up and does no damage; both as the simulation
    played them before.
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
  cooldowns, 1.35, 1.50 and 1.40 s. Not measured: other weapon types than normal, instant and missile.
  - A swing that has not reached its damage point is dropped, nothing dealt, when its attacker is given any order (a
    stop, a move, an attack again), is paused, dies or is removed. The cooldown it began is given back for an order and
    a pause (the next swing begins when the unit next acts: 0.16 s after an order, a step after the unit is freed),
    which the game showed for a stop, a move, a pause and a storm bolt's stun. A stun is a game buff, since 0.47.0: a unit
    holding `BPSE` or `BSTN` (given with `world.GameBuffs.Give`, or by a dummy spell's effect with `world.GameBuffs.Hit`) does
    nothing while it holds it: no swing, no walking, no acquiring, and its swing under way is dropped, with no hit and the
    cooldown not spent. The next swing begins 5 steps, 0.1 s, after the buff is gone (the game's stun at 0.25 s and 0.45 s
    into a footman's swing, at 0.15 s and 0.81 s into an archer's did so, and its next swing began 0.1 s after the stun's
    end, 0.18 s after a pause's; seen 12-13, 3.0.1.24371). Not known: which buff Storm Bolt gives (it is not `BSTN`, so
    `BPSE` is the one seen), and what a stun does to an order queued during it; the simulation does not
    stun by a spell's own data. A hidden attacker's swing lands: the game's did.
  - At the damage point the swing, or at the launch the missile, is dropped, with nothing dealt and the cooldown given back,
    when the target is dead, hidden, loaded, invulnerable, or farther than the attack range plus the buffer
    (`AttackRangeBuffer`, the object data's Range Motion Buffer, 250 for a footman and 300 for a knight) plus both units'
    collision sizes (the object data's, 31 each for numbers a test gives), centre to centre:
    402 for a footman against a footman, 463
    for a knight. The game's footman hit a target put 400 away and not 425, and its knight one put 450 away and not 475,
    whether the target was put there 0.1 s or 0.4 s into the swing (seen 12-13, 17 distances from 150 to 550 for each); not
    checked for ranged units except an archer's target put 900 away. The attack order then ends, as it does against a hidden unit, unless the target is only out of reach: the attacker chases.
  - A missile in the air is not its attacker's any more: it lands whatever the attacker is then given, a stop, a move,
    a pause, a hiding, a death or a removal. A dead attacker's arrow lands with the dead unit as the source and the
    killer; a removed attacker's lands with no source and no killer. Its target hidden, loaded or dead in the air makes it
    fly on to nothing. Its target invulnerable in the air takes it as a hit of 0 (its damaging event reads the roll).
    A missile that follows is the only kind played:
    an artillery shell (which the game sends to where the target stood) follows here too;
    not checked in the game: a target put away while the missile flies. A stun or a pause of the archer in the air
    changes nothing, as in the game: the arrow landed 1.09 and 1.10 s after the swing with the archer as its source
    (seen 12-13).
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
  an attacker that walked away acquires its enemy again within its acquisition range and not beyond it (seen 12-13:
  footmen, range 500, resumed at 190 and 541 apart and not at 787; archers, range 800, at 733 and not at 1,122; each of the two
  acquired 0.06 to 0.48 s after the show).
  Not checked in the game, and played as for a shown unit: hold position and the other orders against a hidden target.
  Not played as the game's: a hidden attacker's next swings come at the cooldown, where the game's came 1.5 s to 1.9 s apart
  for a footman, and it chases at its speed to any distance, where the game's followed to 800 and not to 1200; an
  ordered attacker's give-up on a hidden target (a footman's went on for 12 s, an archer's gave up after 3 s) is the
  order ending in range; idle Elven Archers of enemy players did not fight in the game at 250 or 400 apart with the fog off, on, or on with the
  black mask, where the simulation's do (seen 12-13: neither acquired, attacked or hit in 9 s; the same two footmen types
  at 400 apart fought, and so did the archers once their players shared vision both ways, or were ordered to attack).
  The game read each archer as not visible to the other's owner; the simulation has no vision or invisibility of its
  own, only what a test sets (`sim.World.Dummies.Hide(player.Handle, unit.Handle)`, `Invisible`, and the vision
  patches `player.Sees` reads), so an idle unit acquires every enemy its owner is not told to miss. The Elven Archer
  carries
  Shadow Meld (`Ashm`), which is the likely cause; not separated. A map's test of idle archers (or any unit that can
  hide) fights in the simulation where the game's may not. Acquiring needs the enemy visible to the acquirer's owner
  as the game does (since 0.51.0, seen 12-14: a footman of acquisition range 1200 acquired at every distance by day
  and at night only where the enemy read visible to its owner, to 875 and not at 900), so an enemy a test hid from the
  owner (`Dummies.Hide`) or made invisible is not acquired, while an ordered attack still goes at it.
- An idle unit that an attack's hit lands on answers it (since 0.52.0, seen 12-14: a Glaive Thrower and a Mortar Team,
  range 1150, hit idle units 700 to 1100 away, outside their acquisition range). Nothing happens before the hit. At
  the hit a played unit with no order, not on hold position, not casting and no structure, that can walk and attack,
  takes the attacker as its target as an acquired attack does (silently, with no order event): it walks straight to it
  at its own speed, with no leash, and attacks it. The game's footman, knight and tauren did so up to 1100. A worker
  (the classification the object data gives a peasant or a peon, `UnitKind.Worker`, which `MakeKind` gives a unit of
  numbers a test made) moves directly away from the attacker by 285 and stops there with a move order, never attacking
  back: a peasant 700, 800, 1000 and 1100 away ended 986, 1085, 1285 and 1385 away. A unit already fighting or walking
  goes on; a hit from spell damage or `Damage(...)` answers only by running (below); a worker that
  stopped and is hit again moves another 285. A hit by a missile answers when it lands, as a melee hit does.
  - The chase that answers a hit ends a time after the hit that depends on the unit's move speed (seen 12-15 for
    0.54.0, a footman with its speed set, hit once from 1,100, three runs each: 11.0 s at 150; 9.0 s at 180, 210, 240,
    270 and 300; 7.0 s at 350, 400 and 500; 0.53.0 played 9.0 s for every speed). The simulation plays below 180 as
    11.0 s, from 180 and below 350 as 9.0 s, and 350 and above as 7.0 s; the edges between 150 and 180 and between 300
    and 350 are not measured. The unit gives up even in melee with the attacker and walks back to where it stood (its
    order reads move, then idle). It has no leash by distance (hits from up to 1,500 were chased to the same
    window, and one walked 2,329 toward an attacker that was moved away), and a neutral hostile creep does the
    same. A fight a unit acquired itself has no such limit (16 s seen).
  - A later hit by the attacker being chased does not restart the window, it pushes the end to at least 5.0 s after
    that hit: the end is the later of the first hit plus the window and the latest hit plus 5.0 s (hits at 0.98 and
    4.20 s with an 11.0 s window left the end at 12.0). With a hit at least every 5 s the unit never gives up (24 s
    seen). A hit during the walk home is ignored; the first hit after the unit stands idle again starts a new chase
    with a new window. An attacker 700 or nearer at the first hit has no limit (500, 650 and 700, 24 s, 9 of 9 runs;
    the window held at 800); the edge between is not measured, and the simulation takes 750, the middle. An attacker
    removed from the game at the hit moves the unit not at all (18 of 18). Not settled, and not built: a hit by a
    second attacker during the chase turned the unit to it when the first attacker was quiet and did not when the
    first kept hitting; the simulation ignores such a hit.
  - Hold position is left standing (measured 12-15, a footman and a peasant hit from outside their range: no move, no
    turn, no event; the simulation did so already).
  - An attacker the unit may not attack (since 0.53.0, seen 12-15): an idle footman hit by a gryphon rider from 459
    or a dragonhawk rider from 309 did not acquire it but ran about 292 straight away from it, its order reading
    attack during the run, and stood idle there; once for each hit. A peasant runs about 285 with a move order
    whoever hit it. The simulation does so for any unit that is no worker and may not attack the attacker, and a unit
    that may attack it takes it as its target as above.
  - A hit by code (`Damage(...)`, spell damage) answers by running from an attacker the unit may not attack (since
    0.58.0) and by walking to one it may attack (since 0.62.0): a played unit with no order, not on hold position,
    not casting, no structure, that has damage and can walk, hit by an enemy it may not attack, or by one with
    Locust (Moonwell's dummies count), runs about 292 straight away and stops, once for each hit, its order
    reading attack during the run. A hit while it runs changes nothing, and the first hit after it stops starts
    another run. The game did so for a footman with its attacks off, and for one with them on hit by a Locust unit,
    290 for each hit, hits every 0.5 s (seen 12-15, 3.0.1.24371). A footman with its attacks on, hit by code from
    700 away by an enemy it may attack whose own attacks were off, walked straight to it at once (seen 12-16: 550
    in 2.8 s), as it does after a swing's hit; the simulation does the same. A farm and a unit whose `Life` was
    lowered stayed. A unit with no damage and one that cannot walk answer nothing, and so does one whose hit did
    not land (an invulnerable unit, an amount of 0 left; not measured). Not measured with damage by code: hold
    position, a pause, a speed of 0 (the simulation leaves them standing), and a worker.
  - Not played (since 0.62.0): an enemy whose attacks are off, that the footman then hits with its swings, runs
    from each hit as above and stays where it stops. In the game the units of a computer player's slot came back
    to the footman after each run and stood beside it (about 50 apart), so the two stayed together and the enemy
    ran again at the next hit, about every 3 s; a neutral hostile unit's way was not measured. In a simulation the
    enemy stays where it stopped and the footman follows it away, hit after hit, so a fight of such a pair over
    many seconds ends far from where it began.
- An attack a unit took on its own, by acquiring its target, ends when the target stops being an enemy: after
  `MakeAllies` the two idle enemies that were fighting go idle and hit no more (a swing past its damage point still
  lands). An attack that was ordered goes on against a target that became an ally, as the game's did. Not measured in the
  game for an acquired attack: it is the simulation's choice.
- The [Damage](spells.md#damage) package runs on the simulation, as in a map that uses it: every swing and every
  `source.Damage(...)` from code goes through the before-armor stage, the armor, the after-armor stage, the lethal stage
  (`Spare` works), and landing and the burst 0 s later, with core's `OnDamaged` family as the package runs it. A miss
  takes no life, and `healer.Heal(target, amount)` runs its two stages. The armor is the game's: it cuts only damage
  type normal, so a before-armor reaction that changes `hit.Armor` or `hit.DamageKind` changes the hit. Attack types,
  defense types and weapon types are carried through the reactions and change no amount, and a hit lands at its damage
  point or when its missile arrives (since 0.43.0). A death runs `OnDeath` and `OnKill` with the attacker as the killer. A map with no
  reaction to damage plays as it did before, apart from damage from code: a hit of damage type normal now loses armor,
  where magic, the default, never did.
- Where a simulation still differs from the game in a fight, since 0.52.0: no day or night (so no sleeping creeps:
  at night the game's attack-moving unit walks past one) and no sight range, so a unit acquires every enemy within
  its acquisition range whose owner is not told to miss it. The game's acquisition at
  night (seen 12-14) happened exactly where `IsUnitVisible(target, owner)` was true, an edge that did not depend on
  the target's size and fell at multiples of 128 (896 for a night sight of 800, 1024 for 900), not at the sight field
  itself; why the fog's edge is where it is is not known, and nothing of it is built. Also not played as the game's:
  the pick among several enemies (the tiers above) lumps the Siege Engine, the Cannon Tower and the Scout Tower with
  their neighbours; a Burrow with no peons, which the game's
  attack did not use, is played as a Guard Tower, as the simulation has no cargo; an item's use walks to the item's
  range from the aim's centre, with no collision sizes. Not measured in the game: an attack-move's own range,
  which was seen to acquire as an idle unit does (the largest distance 638
  for an edge of 639), as the simulation plays it. The range buffer's edge was measured 12-15 at +250 beyond the
  swing's edge, a hit there and a miss at +252, for a footman and a rifleman alike, by a scan 2 apart.
- Left to the game: pathing round blocked ground, trees and other units; collision and crowding (units here pass
  through each other, where in the game 300 footmen ordered at once started 0.56 s after the order on average,
  3.0.1.24371); turning, vision, buffs, and what spells do; a backswing, the second weapon's attacks, a missile that does
  not follow (an artillery shell), and a stun that a spell gives by its own data (a test gives the buff); what heroes' attributes add to damage, armor and attack speed; the game's own miss, crit and
  evasion; units placed in World Editor; and the Terrain system, and what the Physics package takes from the game's own world (see Physics and missiles). A simulation shows how the
  map's own logic decides, not exactly how a fight goes in the game.
- A raw native (`Natives.X`) is the game's own and has no body on .NET: a call throws there, so the map's code must not
  reach one in a simulation. `Start`, `Run` and `RunUntil` throw it again as an `InvalidOperationException` naming the
  native and the reaction it failed in. Keep each raw native inside `#if MOONWELL_LUA`, which the map's build defines,
  with what the simulation should do in `#else`, best in one class of the map's:

  ```csharp compile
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

  A Moonwell package the map names only inside that block (`Terrain.Blight(...)`) is installed all the same: the build
  reads what the script's code names as well as what the assembly references.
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
- Two things that each hold the same interaction and are in range of each other make two pairs, one from each end:
  `a`'s aura with `b` as `Other` and `b`'s with `a`, each with its own `OnMeet`, `OnTick` and `OnPart`. What should
  happen once for the two (a bolt drawn between them, a link) is done by one end only, the one with the lower serial:
  `if (Holder.Serial < pair.Other.Serial) { ... }` in `OnMeet`. A pair whose other holds none has no twin, so such a
  rule is for holders of one kind that all hold it.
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

- A simulation does not play what a stock ability does itself. A class built on Storm Bolt has its damage and stun
  from the game's own ability, so a simulated cast of it spends the mana, starts the cooldown and, with
  `PlaySpellEvents` on, runs the class's `OnCasting`, `OnCast` and `OnFinished`; the target's life is not lowered by
  the bolt (a test that saw it fall saw the caster's own attack). Test the numbers in the class (`ability.Default.Damage[level]`),
  and what the map's own code does in the events; give the spell an effect of the test's with `sim.World.Dummies.Spell(...)` to
  play it. What the stock ability does is checked in the game.
- A played unit's cast of an ability class of the map spends the mana and starts the cooldown and runs none of
  `OnCasting`, `OnCast` and `OnFinished` while `sim.World.PlaySpellEvents` is off, which it is unless the test turns
  it on. Since 0.57.0 a line on the screen and in the log names the switch, once for each ability, and `sim.Errors`
  keeps it too, so a test that ends with `sim.Errors.ExpectNone()`, or starts with `FailOnError = true`, fails on a
  cast that ran nothing. A test that casts with the switch off on purpose, to count mana and cooldown, calls
  `sim.Errors.Clear()` before it ends, or leaves `ExpectNone` out; with `FailOnError` it turns the switch on. With it on, a
  `cast.Refuse` in `OnCasting` stops the cast and spends nothing, as in the game, for a class on Channel with a
  Follow Through Time and `DisableOtherAbilities` on as well (which a stop order does not end). A spell whose effect
  a test gave through `sim.World.Dummies.Spell` runs its events as that call sets them; `cast.Refuse` with it is not
  measured.
- A missile, `Push` or `Knockback` where nothing installed the ground (a game started with no map, or a map that does
  not reference the physics package and gets its missiles from a component of the test) reports "Moonwell.Terrain is
  not installed" on every step, and `sim.Errors` keeps each; since 0.57.0 the message names the call.
  `Terrain.IsInstalled` tells in code that makes ground at its start whether the package is there.
- `PlaySpellEvents` is off by default: on, it moves each cast's effect to its cast point and changes when mana and
  cooldown are taken. `InstallPathing()` is off for a map that does not reference the physics package, as it takes
  memory and time for the ground (see the cost below).
- `unit.FindPath`, `CanStand` and `NearestSpot` throw for a unit whose type has no pathing row, as
  `Paths.CollisionOf(typeId)` and the building calls do. A built map has a row for each of its unit types without a
  call of those in its code (the build writes them for the simulation alone); the throw names `ground.UnitType(id,
  size)` for a type the map's files do not hold.
- The world is the map's own size, since 0.57.0, when the map references `Moonwell.Terrain` and has been built: the
  build writes the map's corners into the map's assembly, and `Game.WorldBounds`, the keyboard's and mouse's limits,
  the interactions', the physics' and `sim.InstallPathing()`'s ground run on them, where they ran on -4096 to 4096.
  The build writes them for the next compile, as it does the rest of `SimulatedStart`: build, then compile the tests.
  A map with no terrain data, or one not built since, keeps -4096 to 4096.
- `new StartOptions { TilesAcross = 96, TilesUp = 64 }` gives a size of tiles of 128 either way, from half of it below
  0 to half above. Both are given, and 1 or more, or `Start` throws `ArgumentException`. A query of the ground outside
  it prints one line with the edges.
- `Terrain.Tile`, `SetTile`, `Blight` and `IsBlighted` are kept on the simulated ground: blight in squares of 64,
  tiles painted corner by corner from the map's file. A round `Blight` and `Cleanse` take whole tiles of 128, as the
  game does (3.0.1.24371, radii 16 to 1,000, at a centre on a corner, on a tile's middle and off both): with
  `k` the radius over 128 rounded, at least 1, each tile corner (i, j) from the one nearest the centre (a half rounds
  away from 0) with `i * i + j * j` up to a limit takes the four tiles round it. The limit is 0 for `k` 1 (radius
  16 to 190: the 256 square), 4 for 2 (192 to 319) with the corner (2, 0) left out, the one two tiles to the right,
  and 11, 19, 29, 40, 54 and 70 for 3 to 8 (4, 22, 52, 80, 120, 156, 208 and 256 tiles from 1 to 8 as the radius
  grows). From 9 (a radius of 1,088) the limit is an assumption that goes on the same way. The centre does not matter
  beyond its nearest corner.
  Tiles painted near a blight read rough dirt in the game on some corners under the blight and on some beside it, and
  some read the painted tile again after it ends; a simulation keeps what was painted
  (see [Terrain](terrain.md#terrain)).
  `Terrain.Playable` is the map's playable area (the ground less the margins of its info) as the game's start reads
  it.
- `Terrain.Height`, `Normal`, `Slope`, `Raycast`, `IsCliff` and `CliffLevel` read the map's own corners. `IsWalkable`,
  `IsFlyable`, `IsBuildable`, `IsWater` and the pathing of units read the simulated ground, and `LocalHeight` is 0,
  so a unit's height is flat where `Terrain.Height` reads the hills. Since 0.58.0 the ground is the map's own
  pathing: the cells of `war3map.wpm` as the build has them (after the map class's `Cliffs`, and a `moonwell resize`),
  each 32 by 32 walkable, flyable, buildable and water as the file says, so the border of a stock map is not
  walkable, deep water is not walkable or buildable, and a point past the edge reads the edge's cell (what the game
  reads there is not measured). A unit placed where the real map is unwalkable cannot stand there and a route goes
  round it. The build writes the cells for the next compile, as the rest of the terrain data (build, then compile
  the tests); a map with no terrain data or no `war3map.wpm`, or one not built since 0.58.0, has open ground, which
  `new StartOptions { OpenGround = true }` gives any map. Not applied: the file's blight flag (the starting blight),
  a tile's variation and deformations.
- Cost, measured in a Release build: a world of 480 by 480 with `InstallPathing()` starts about as fast as one of 64
  by 64 and holds about 2 MB more. The call itself took 0.2 ms for a world of 128 by 128 tiles and 2.3 ms for 480 by
  480 (the average of 10), and 0.1 ms and 0.0 ms for a map's own ground of those sizes with its pathing, which is read
  in cells when asked, so the start of a map that references the physics package takes no more than that to start
  (measured 0.59.0). The map's pathing is packed small in the generated file and read once for a test run, not for
  each start; a large map's own file was not measured.
- **In a simulation**: the package runs on the fake's own units, on the ground the package reads (flat at 0, as the
  pathing chapter says; no cliffs or hills), which the start of a map that references the package installs (since
  0.59.0; before it, `sim.InstallPathing()` had to be called first, and it is still the call for a game started with
  no map). Missiles, `Push`, `Knockback`, walls and `Body` then move, fall, land and meet as in the game, a step at a
  time (`Interactions.Step`, 1/32 second). Left out: placed bridges are not read, so no deck is ground; shadows and
  looping sounds are drawn and heard nowhere; a unit that walks while a push moves it gets both moves, with no pathing
  round the push.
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
- **A toss that lands on its mark.** An arc with `GroundContact = Bounce` keeps its sideways speed through the first
  bounce and loses only `Friction` a second along the ground, so it comes to rest well past the mark it was fired at
  (a thrown orb 180 past it). Set `VX = 0f; VY = 0f;` in `OnImpact` at the first ground contact (`impact.Kind ==
  ImpactKind.Ground`, once: a field `landed` set there) and it bounces on the spot and rests on the mark.
- **A push slows by `Body.Friction` in the air too.** `unit.Push(250f, 0f, 700f)` on a unit with `Friction = 400`
  carries it 78 along (250 squared over twice 400) though it is up for 1.75 s, as it would on the ground. A long throw
  wants a fast push or a low `Friction` (600 unless the unit's `Body` sets it); a longer time up does not lengthen it.
- **`Slide` and `Bounce` look the same at speed.** Against a wall, `Slide` bounces with its `Bounciness` of the speed
  into the wall (0.5 unless set) until it meets the wall slower than 5, and only then loses that speed and slides
  along. A missile that should slide along a wall from the first touch has `Bounciness = 0`.
- **The missile that struck** is `impact.Striker`, also in a unit's `OnStruck` (a component's or a buff's): its
  `Source`, owner and class say whose it is and what it is, so a defender that turns missiles aside can let an ally's
  pass.
  Where two missiles meet, each reads itself as `Striker` and the other as `Missile`.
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
| `Summon<T>` | summons units of class `T` in front of the caster ([Summons](spells.md#summons)) | `Count`, `Lifetime`, `Limit`, `DiesWithSummoner` |

- Every template but `Summon<T>` deals `Damage` (by the cast's level, magic unless `DamageKind` says otherwise) to
  each unit it hits, from the caster, with the ability as the hit's tag, then gives it `Heal` (since 0.59.0), then
  runs `OnHit`. With the `Moonwell.Damage` package started the heal is `caster.Heal(unit, amount, tag: ability)`,
  through that package's stages; without it the life is added, never past the most. A hit with neither number is
  `OnHit` alone.
- `Affects` (since 0.59.0) says whose units the default `CanHit` takes: `Affected.Enemies` unless set, `Allies` (the
  caster's player's units, the caster among them, and those of players allied to it, not Neutral Passive's) or
  `Everyone`. `Heal = 40f; Affects = Affected.Allies;` is a heal. `CanHit(cast, target)` otherwise takes living units
  that are not invulnerable and have no Locust (since 0.56.0), and the unit the cast is ordered at (since 0.59.0):
  Neutral Passive's units are no enemy and no ally, so an area and a jump leave them out, as the game's Chain
  Lightning does, and a bolt or a chain ordered at one hits it, as the game's Storm Bolt does. A bolt flies on past a
  unit it cannot hit. Which templates take the caster when the side does (since 0.59.0): a `Bolt`, `Wave`, `Dash` and
  `Leap` leave the caster out, as what travels away from it or carries it hits what it passes or lands on, unless the
  cast is ordered at the caster; a `Blast`, `PulseChannel` and a `Chain`'s jump take it.
- A template cast at a unit (`Bolt`, `Chain`) writes `Affects` to the ability's Targets Allowed (since 0.59.0):
  ground, air and structures that are not invulnerable, of that side, Neutral Passive's units on the enemy side. The
  game then refuses an order at a unit of the other side, or an invulnerable one, when it is given, before the spell
  costs any mana (seen 12-16 for a `Bolt` and a `Chain` ordered at an enemy, an ally, the caster's own unit, the
  caster, Neutral Passive's and Neutral Hostile's units, a building, and an invulnerable, a spell-immune and a dead
  unit: the order answers false and spends nothing); the list is a build's, so it follows `Affects`, not `CanHit`. A
  `CanHit` of the map's own that refuses the unit the cast is ordered at does not refuse the order: the game took it,
  the mana goes at the cast, and nothing is hit. A stop at the start of a cast was seen to cost nothing for Storm
  Bolt, and not seen for a Channel ability, so the package does not try one. A point-cast bolt (the map sets
  `TargetType`) takes the list too, and cast at open ground or at a place with a unit on it it flew and hit as a
  unit-cast one does (seen 12-16). The game refused a spell-immune unit with every list for a Storm Bolt copy and for
  `Bolt` and `Chain` classes; an ultimate, or a stock spell the game lets through spell immunity, was not measured,
  and a simulation refuses a spell-immune unit for all of them. A class that sets `Default.TargetsAllowed` itself sets
  it after `Affects`, which writes over it.
- A template's numbers (`Radius`, `Distance`, `Speed`, `Count`, `Jumps`, `Falloff` and the rest of the table) are
  `PerLevel` like `Damage` (since 0.59.0): `Radius = new PerLevel(200f, 300f, 400f)`, or one number for every level as
  before. A whole number is one too (`Count = 3`) and is read as `(int)Count.At(level)`. The tooltip takes them as it
  takes a field, `Default.Describe("Mend", tip => $"Heals {tip[Heal]} within {tip[Radius]}.")`, so a number is written
  once. A map that read one (`Radius * 2f`) reads `Radius.At(cast.Level)`. Inside an ability class `PerLevel` is also
  the object data's method `PerLevel(level => ...)` ([Objects](objects.md#objects)): `new PerLevel(...)` is this type,
  the call with a lambda is that method.
- A template class has Channel's 3 levels. One whose levels hold one value (`Default.Cooldown = Levels(7f)`) fails the
  build, as another count does (the object has 3 levels): it sets `Default.LevelCount = 1` first in its constructor.
  The template's own numbers need nothing: a level past the last number's takes the last.
- A class that derives from a template and does its own work in `OnCast` reaches the template's hit with
  `Hit(cast, target)` (since 0.59.0): the damage and heal at the cast's level, then `OnHit`. It takes a `scale`, a
  share of both (1 by default), and `area: true` for a hit of a spread, which reactions read as an area's. In a
  `Chain`'s `OnHit`, `JumpNumber` is 0 for the unit the cast is ordered at, 1 for the first jump and so on, so the
  falloff is not worked out again by hand.
- The map's class adds what the game needs, as fields on `Default` (`Default.Name`): its name, icon, hotkey and levels, an Area of Effect for the targeting
  circle, and, if the unit has two Channel abilities, nothing for their orders: the build gives each a Base Order ID of its own unless the class sets one (`unit.OrderAt<T>(x, y)` orders it). A channel's length is its Follow
  Through Time: 0 for every template but `PulseChannel`, so the cast ends at once. Each template's button sits at
  (0, 2), the bottom row's left: two on one unit need a Button Position of their own.
- What a template sends out (a missile, a jump, the next link of a chain) belongs to the ability, so it goes on after
  an instant cast has ended; `PulseChannel`'s pulses belong to the cast, and stop with the channel.
- `PulseChannel` locks its caster while it channels. It is a Channel ability, and the game's Channel has
  `DisableOtherAbilities` on, so for the cast point and the Follow Through Time (5 s unless set) the game refuses the
  unit's orders to cast any other ability, and `unit.CanCast<T>()` still answers true, as it asks only about learning,
  cooldown and mana. No order stops the channel either: `unit.Order(Orders.Stop)` is answered true and changes
  nothing, every other order is refused (answers false: a move, hold position, attack, smart and another channel's),
  the order stays the spell's, and the channel runs its whole time and finishes (`RanToEnd` true). Seen in the game on
  3.0.1.24371 for a Channel class with a Follow Through Time of 4 s, with no target, a point and a unit target. Seen
  on 0.46.0, in both graphics modes: a `PulseChannel` with a Follow Through Time of 1.6 s on a Paladin-based hero
  refused `Order<OtherChannel>()` at 1.0 s and 1.8 s and took it at 2.6 s. A pulse that need not lock, or that a
  player should be able to break off, sets `Default.DisableOtherAbilities = Levels(false, false, false)` in its
  constructor, and a stop then ends it at once, with no finish and no more pulses; otherwise a map waits out the cast
  point and the follow through before ordering another spell. The other templates have a Follow Through Time of 0, and
  whether the lock matters for them was not seen.
- `Dash` and `Leap` move the caster as a knockback does, so trees, buildings, cliffs and walls stop them short, and
  they land where Physics leaves the caster, with no search for a free spot.
- A template's numbers are read inside `Local.For` (`Speed.At(level)`, `Damage.At(level)`); setting one changes
  every cast after, and `OnCast`, `CanHit` and `OnHit` are not for `Local.For` (MW0001).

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

## Input and cameras

With [`Moonwell.Input`](frames.md#mouse-keyboard-and-camera) in the map, a test sends keys and clicks to the map's
reactions and reads each player's camera, since 0.57.0. Before it, `player.Camera()`, `cine.Camera()`,
`player.Keyboard()` and `player.Mouse()` threw "not installed" in a simulation, so one camera call at a map's start
ended its `OnGameStart` and a cinematic whose scene moved the camera ended there.

```csharp compile
using Xunit;

public sealed class Dash : PlayerComponent, IKeyWatch // the map's reaction to Shift + Q
{
    public int Dashes;
    public void OnKeyPressed(Keyboard keyboard, Key key) { if (key == Key.Q && keyboard.Shift) Dashes++; }
}

public sealed class Aim : GameComponent, IMouseWatch // and to a click on the ground
{
    public Vector2 Last;
    public void OnMousePressed(Mouse mouse, MouseButton button) { Last = mouse.Position; }
}

public sealed class FarCamera : GameComponent // a map that sets its camera at its start
{
    public override void OnGameStart() { Player.One.Camera().SetDistance(2400f); }
}

public sealed class ArenaMap : Map
{
    public ArenaMap()
    {
        Slots.Add(new Slot(0, new Team("Blue"), Controller.User));
        Components.Add(new Aim());
        Components.Add(new FarCamera());
        PlayerComponents.Add(() => new Dash());
    }
}

public static class ArenaTests // each a [Fact] in the test project
{
    public static void KeyClickAndCamera()
    {
        var sim = Simulation.Start(new ArenaMap());      // the input world is in place before OnGameStart
        sim.Press(Player.One, Key.Q, shift: true);       // Shift down, Q down and up, Shift up
        sim.ClickGround(Player.One, 640f, -320f);        // a move, a press and a release at that place
        Assert.Equal(1, Player.One.Get<Dash>()!.Dashes);
        Assert.Equal(new Vector2(640f, -320f), Game.Instance.Get<Aim>()!.Last);
        Assert.Equal(2400f, sim.CameraOf(Player.One).Distance);

        Player.One.Camera().PanTo(1000f, 0f, 2f);        // a pan of two seconds glides
        sim.Run(1f);
        Assert.InRange(sim.CameraOf(Player.One).TargetX, 400f, 600f);
    }
}
```

- The simulation installs the input world by itself for a map whose assembly, or a library of its own, references
  `Moonwell.Input` (directly or through a package that does), on .NET: before any `OnGameStart`, as the map's `Main`
  installs the package in the game. It reads the map's code as the build does (`InputUse`, the same file): the
  keyboard is installed only when the code names `Keyboard` or `IKeyWatch` (the build registers every key then, so a
  key reaches the keyboard whether or not a component writes a reaction for it, and none without it), the mouse
  listens only when it names `Mouse` or `IMouseWatch`, and the mouse's moves only when it reads a mouse's `X`, `Y`,
  `Position` or `HasPosition` or writes `OnMouseMoved` in an assembly that calls no `TrackMoves` (one that does has
  `sim.MoveMouse` work while that player's tracker is held and throw when none is). A key, a click or a move the game
  would not send for that map throws `ExpectationFailed` and says why. A game started with no map, a map that does
  not reference the package, and Lua (which cannot read the map's code) install nothing by themselves:
  `sim.InstallInput()` installs it all, or `sim.InstallInput(keyboard: false, moves: false)` as chosen; calling it
  again starts afresh. An empty game's slots are not seated, so seat the people first
  (`sim.World.SetSlot(0, SlotState.Playing, Controller.User)`).
- It costs a test that does not use it a few objects: the keyboard's check, a timer every 0.25 s, only where the map's
  code names the keyboard, and nothing for a map that does not reference the package. A map's tests that reached the
  input package by hand (a component that installed a fake world by reflection) can drop that.
- Keys. `sim.Press(player, Key.E)` taps a key: its press and its release come in one instant, and the key reads as not
  held at its press, as the game's does for a quick tap. `shift: true`, `ctrl: true` and `alt: true` hold the left key
  first, with its own press event (meta 1, 2, 4 as the game gives them), and let it go after. `sim.KeyDown(player,
  key)` holds a key: its press, then as time passes the game's repeats (the first 0.5 s after the press, about 30 a
  second after, until another key is pressed), which the package ignores as in the game; `sim.KeyUp` lets it go. The
  reactions run as the game runs them, since it is the package's own code: the game's components in add order, then
  the player's own; a key held when the game loses the keyboard (`sim.LoseFocus(player)`, as Alt+Tab does) is let go
  with no release event, and the package's check finds it after two quarter seconds, 0.1 s of sync delay later;
  nothing arrives until `sim.RegainFocus(player)`. Enter opens the chat box (its press arrives, its release does not)
  and while it is open no key arrives; the Enter that closes it sends only a release (`sim.IsChatOpen`).
  `sim.Leave(player)` makes a person leave (`sim.World.SetSlot(slot, SlotState.Left, ...)` does the same without the
  leave event): they hold no key from then on. A computer, an empty slot and a person who left have no keys
  (`ExpectationFailed`), as the game sends none. A number that is no key (the plain Shift, Ctrl and Alt, codes 16 to
  18) is not one the build registers; the game sends the left and right ones.
- The mouse. `sim.ClickGround(player, x, y)` clicks a button (`MouseButton.Right` too) on the ground at a place: a
  move event (when the build registers moves), the press and the release, as a click with the mouse still does in the
  game. `sim.PressMouse`, `sim.ReleaseMouse` and `sim.MoveMouse` send them alone. The mouse's `Position` is the place
  unless it is exactly (0, 0) or the world's top-right corner less 32, which the package keeps out. It is not
  `sim.Click(frame, player)`, which clicks a frame. `sim.PlaceCursor(player, x, y)` and `sim.Hover(player, unit)` set
  what `mouse.ScreenX`, `ScreenY` and `FocusUnit` read, which are this machine's own, so read inside `Local.For` for
  the local player; `IsHeldNow` is the held button of the same machine. Not simulated: a press over the interface
  (command card, minimap), where on the screen a place on the ground is, and the network delay.
- Cameras. `sim.CameraOf(player)` is that player's camera as the map set it, now: `TargetX`, `TargetY`, `Distance`,
  `AngleOfAttack`, `Rotation`, `Roll`, `FieldOfView`, `FarZ`, `ZOffset`, `Eye`, the unit it `Following` and its
  `FollowOffset`, `Bounds`, whether the player's input still zooms, turns or tilts it, the hotkey lock, a
  `ShakeStrength` and a camera `Model`. A change with seconds glides linearly over them, so a test reads a cinematic's
  move half way after half the time. A read inside `Local.For`, which is what the map's code does, gives the game's
  own: a field set with no seconds is new in the same call, the target's place is the old one until the next frame,
  and it is the local player's camera whichever player's `Camera()` it is read from (`sim.World.LocalSlot`, 0 unless
  set). Each player has a camera of their own here, so `cine.Camera()` moves each watcher's.
- A camera starts looking at its slot's `Start` location (the middle for a slot with none). Its bounds are the ones
  the map's script sets, which the build writes for the simulation (a map built before 0.57.0 has none), else the
  world less 512 at the sides and 256 above and below. A pan with seconds goes towards the place it was given and is
  held inside the bounds at each read, so `PanTo(4000, 0, 4)` against a bound at 2816 is there after 2.8 s, not 4.
  `Reset` glides every field back to the start numbers, ends a lock on a unit and leaves the target where it was.
  `Apply` of a setup glides the fields it names and gives each one it does not name the number a new setup has (angle
  of attack 304, rotation 90, roll 0, field of view 70, far clip 5400, height offset 0), the distance excepted, which
  stays. The numbers are the Reforged ones: the target's height and the height offset are 10 and the far clip 5300 at
  the start; in classic graphics they are 0 and 5000 (and a setup's far clip 5000), which a simulation does not know.
- A machine-local read outside `Local.For` (a camera's distance, the cursor, a key held now), which the analyzer
  refuses (MW0002), is reported in a simulation, in every build, and gives the local player's value as the game does.
- Measured in the game (3.0.1.24371): a held key's repeats and their start (10-01), that a quick tap's press and
  release come in one instant and the key reads not held (11-03), the modifier bits in a key's meta (11-03), that no
  release comes for a key let go while the game takes no keyboard input, and the chat box's Enter (11-03), a click's
  move, press and release (10-25), a sync message's 0.105 s (11-03), that a camera's target reads the old place until
  the next frame and a field set with no seconds the new one at once (10-25, 12-15), the camera numbers at the start
  (distance 2000, angle of attack 304, rotation 90, roll 0, field of view 70, far Z 5300, near Z 16, Z offset 10, the
  target on the start location; 10-25, 12-15), the bounds' margins (512 and 256; 12-03), that the lock keeps the
  target's z at the Z offset (11-09), that a pan at the camera's own target ends a lock (10-26), the arcs of the eye
  (11-09 and 11-11), that fields, a pan and a setup glide linearly (12-15), that a pan with seconds is held in the
  bounds at each frame (12-15), that `Reset` ends a lock and leaves the target (12-15) and what a setup gives the
  fields it does not name (12-15).
- Assumed, not measured: that a pan with no seconds takes no time (the game's target is new by the next frame, within
  1/32 s); the eye's z and its read in the same call; that Esc does not close the chat box; that the second repeat of
  a held key comes every 1/30 s where the game sends them in batches of two to six; a camera setup's type.
- Left out: World Editor's cameras (`CameraSetup.Named` finds none; make one with `CameraSetup.Create`), a press over
  the interface, the screen place of a ground place, the camera's field of view on what is seen, the game's own camera
  keys (the arrows, Ctrl+C), the Windows key's Start menu, the language switch (Alt+Shift) that makes the game forget
  the keys held, and online delay, loss and order of the events.
