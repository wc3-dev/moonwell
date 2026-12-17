# What a map has to change, by version

Moonwell changes behaviour in minor versions, and what a map has to change is written only in each release's notes.
This page gathers it, newest version first. To move a map from version A to version B, read every entry after A up to
and including B, and check each bullet against the map's code and tests. A version with no heading has none recorded.
The full notes of every release are on the [releases page](https://github.com/wc3-dev/moonwell/releases); the
[guide](guide.md) marks what a version added with "since x.y.z".

Members hidden from the editor (`[EditorBrowsable(EditorBrowsableState.Never)]`) are Moonwell's own and not covered by the
promise on versions that holds from 0.70.0: a release, a fix release too, may change or remove one without an entry here.
They are what the build's generated code and the packages' installs call, and a map may not call them (MW0045).

A release that changes something a map must act on adds its entry here in the same change. The entries are taken from
the notes of each release and from the guide's "since" remarks.

## 0.67.0

The explicit values of the enums that are cast from the game's numbers or held in a save (`Controller`, `PlayerColor`, `Race`,
`SlotState`, `UnitKind`, `Stacking`, `Keeping`, `DataSet`, `ItemPlace`, `ReplaceState`, `AIDifficulty`, `SoundEnvironment`,
`PingStyle`, `OrderKind`) are written in their source, as the values they had: nothing changes for a map, and a test fails
when a member's value moves.

### Renamed or removed

Search and replace, old to new. The compiler stops at each of these with error CS1061 (`'Unit' does not contain a
definition for 'MoveTo'`) or CS0117, naming the old member, so a build lists what is left.

| Before | Now |
|---|---|
| `unit.MoveTo(x, y)`, `unit.MoveTo(place)` | `unit.Teleport(x, y)`, `unit.Teleport(place)` (it moves the unit at once through pathing and ends its order; to make a unit walk, `unit.OrderAt(Orders.Move, x, y)`) |
| `item.MoveTo(x, y)`, `item.MoveTo(place)` | `item.PlaceAt(x, y)`, `item.PlaceAt(place)` |
| `WorldImage.MoveTo(x, y)` | `WorldImage.PlaceAt(x, y)` |
| `Lightning.MoveTo(x1, y1, x2, y2)` | `Lightning.PlaceAt(x1, y1, x2, y2)` |
| `Lightning.Colour`, `WorldImage.Colour` | `Lightning.Color`, `WorldImage.Color` (`Tint` of an effect and of a unit stays) |
| `FakeWorld.ColourBolt`, `FakeWorld.ColourImage` (a test that reads the simulation's calls) | `FakeWorld.ColorBolt`, `FakeWorld.ColorImage` |
| `Weather.Shown`, `WorldImage.Shown` | `Weather.Visible`, `WorldImage.Visible` (the `shown` parameter of `Weather.Create` is as it was) |
| `unit.RemoveGameBuffs(negative: false, magic: true)` (also `CountGameBuffs`, `HasGameBuffs`) | `unit.RemoveGameBuffs(GameBuffs.Positive \| GameBuffs.Magic)`: one `[Flags] enum GameBuffs` of `Positive`, `Negative`, `Magic`, `Physical`, `TimedLife`, `Aura`, `AutoDispel`, in place of the seven bools; `unit.RemoveGameBuffs()` takes what it took |
| `Components = new() { ... };` (and `PlayerComponents`, `Slots`, `Tiles`, `Cliffs` of a map class) | `Components.Add(...);` the lists of a unit, item, destructable and gizmo class, and of a map class, have no setter; the compiler says CS0200 (`Property or indexer 'Unit.Components' cannot be assigned to -- it is read only`). A list that was assigned dropped what a parent class had listed; now it is added to, and `Components.Clear();` first drops the parent's. |
| `Moonwell.Objects.Declared`, `StandardValues`, `FieldRuleException`, and the attributes `[Field]`, `[GameValue]`, `[Limits]`, `[ListedValues]`, `[MaxEntries]`, `[MaxLength]`, `[NonNegative]`, `[NumberList]`, `[Required]`, `[Standard]` | internal: the build and the generator use them, a map does not. The compiler says CS0122 (inaccessible due to its protection level) for a map that names one. `[ObjectId]`, `[Replaces]`, `[BeyondLimits]`, `[AllowClash]`, `[AllowUnused]`, `Levels<T>`, `ObjectList<T>`, `ObjectRef<T>` and `Tip` stay public. |
| `destructable.IsShown` | `!destructable.IsHidden` |
| `destructable.Show()` | `destructable.IsHidden = false;` |
| `destructable.Hide()` | `destructable.IsHidden = true;` (`IsHidden` reads false once the destructable is gone, as `Unit.IsHidden` does; `IsShown` kept its last value) |

`Unit.PlaceAt` is as it was, and so are the `MoveTo` of a frame (a tween over time) and the `MoveTo` node of a behaviour
tree.

### The `moonwell` command

- **`moonwell`'s options say the same thing on every command.** `--game` is the game's install folder on every command
  that takes it, and on `run` and `watch --run` the build reads the game's data from it too, over `MOONWELL_WAR3`; on `run` and `watch --run` it was the game's exe, which is now `--exe <path>`, and `--game` given an exe
  there stops with an error that names `--exe`. The graphics are `--graphics classic|hd|reforged` on `game find`, `game
  extract` and `mdx`, where it was `--mode sd|hd|de`, and `--mode` stops with an error that names `--graphics`; `sd`, `de`,
  `0` and `2` still work as short forms. A script or editor task that starts the game with `moonwell run --game <exe>` or
  that passes `--mode` has to change ([The build](guide/build.md#the-build)).
- **`ToUpper`, `ToLower` and the comparisons that ignore case map letters from 0x80 up in the game, as .NET does.** In the
  game's Lua `"ä".ToUpper()` stayed `"ä"` and `"ä"` and `"Ä"` were different to `OrdinalIgnoreCase`, `Equals(.., true)`,
  `string.Compare(.., true)` and `StringComparer.OrdinalIgnoreCase`; they now give `"Ä"` and are equal, for Latin, Greek,
  Cyrillic and the rest of the Basic Multilingual Plane. A map that relied on such a letter staying as it was changes. A
  text's length in bytes can change with its case (`"ſ".ToUpper()` is `"S"`); `Length`, the index and `Substring` still
  count bytes ([Old maps](guide/old-maps.md#old-maps)). Needs `Moonwell.CSharpLua` 2.0.4-moonwell.52.
- **The size of a text for `PlayerFile` is said in bytes.** The reports of a text that is too long say "bytes", and
  `WriteTexts` measures a text in the bytes the game keeps (259 at most), also on .NET.

### What the compiler does not say

- **A `Dictionary` lists its entries in the order they were added, as .NET's does, because `Map.OrderedDictionaries` is `true` by
  default.** Before, the game's Lua walked a `Dictionary` of string, number or object keys in the order of its hash, so a
  `foreach`, `Keys`, `Values`, `ToList()` and `First()` over one gave an order that differed from the map's tests; code that
  settled on what it saw in the game now sees another order, and code that matched the tests now matches the game. The
  build links `moonwell.ordered.lua` into every map, which adds 11,002 bytes to its script, and a `Dictionary` costs a
  little more to add to and remove from and holds its entries in about twice the memory
  ([Dictionary order](guide/multiplayer.md#dictionary-order)). A map that wants the old table sets
  `OrderedDictionaries = false;` in its map class. A `HashSet` is not changed: its order in the game is still the table's.
- **Game buff filters: the meaning of what is not named changed.** With the new `GameBuffs` flags (above), naming neither
  `Positive` nor `Negative` takes both polarities for a removal too (`RemoveGameBuffs(positive: false, negative: false)` took
  nothing), and naming `Magic` and `Physical` together takes either kind (it matched nothing). Code that relied on a removal
  that took nothing or a filter that matched nothing now takes buffs.
- **Rule MW0004 no longer reports a loop over a `Dictionary` while `OrderedDictionaries` is on**, which it is by default. It
  still reports a `HashSet`, and a `Dictionary` when the map class sets `OrderedDictionaries` to anything but the constant
  `true`.
- **`ToUpper`, `ToLower` and the comparisons that ignore case map letters from 0x80 up in the game, as .NET does.** In the
  game's Lua `"ä".ToUpper()` stayed `"ä"` and `"ä"` and `"Ä"` were different to `OrdinalIgnoreCase`, `Equals(.., true)`,
  `string.Compare(.., true)` and `StringComparer.OrdinalIgnoreCase`; they now give `"Ä"` and are equal, for Latin, Greek,
  Cyrillic and the rest of the Basic Multilingual Plane. A map that relied on such a letter staying as it was changes. A
  text's length in bytes can change with its case (`"ſ".ToUpper()` is `"S"`); `Length`, the index and `Substring` still
  count bytes ([Old maps](guide/old-maps.md#old-maps)). Needs `Moonwell.CSharpLua` 2.0.4-moonwell.52.
- **The size of a text for `PlayerFile` is said in bytes.** The reports of a text that is too long say "bytes", and
  `WriteTexts` measures a text in the bytes the game keeps (259 at most), also on .NET.

## 0.66.0

- **`System.IO` in the map's game code is error MW0030.** `File`, `Directory`, `Path`, streams and readers are not in the
  game's Lua, so code that used one failed when it ran, and now fails the build, naming `PlayerFile` for a player's own
  file and a file in `data\` for what the map ships with. Build code (`buildtime\`), test projects and tools of your own
  are not checked ([C# the game's Lua cannot run](guide/old-maps.md#c-the-games-lua-cannot-run)).
- **A played unit's cast of a map's ability with `sim.World.PlaySpellEvents` off is kept in `sim.Errors`.** A test that
  casts so on purpose, to count mana and cooldown, and ends with `sim.Errors.ExpectNone()` or starts with
  `FailOnError = true`, now fails: turn the switch on, or call `sim.Errors.Clear()` before the end and leave
  `FailOnError` off ([Fast simulation](guide/simulation.md#fast-simulation)).
- **`double d = 1.5;` is one MW0005, not two.** A build that listed both by line number sees one.
- **Half a surrogate pair no longer builds: MW0030 rejects it at its line.** The game's Lua holds text as UTF-8 bytes,
  so a text with a lone `"\uD83D"` (also `$"{x}\uDE00"`) or the char `'\uD83D'` (also `(char)0xDC00`) was three wrong
  bytes, and `char.ConvertToUtf32`, `char.IsSurrogatePair` and `StringInfo` stopped when they ran. Write the whole pair
  in a string (`"😀"`). The char forms of `IsSurrogate`, `IsHighSurrogate` and `IsLowSurrogate` still build; their forms
  that take a text and an index are rejected too, as they were false for every letter. Code that ran only on .NET, in a
  test project or in build-time code, is not checked
  ([C# the game's Lua cannot run](guide/old-maps.md#c-the-games-lua-cannot-run)).
- **An expression tree and `IQueryable` no longer build: MW0030 rejects the types of `System.Linq.Expressions`,
  `IQueryable`, `Queryable` and `AsQueryable()` at their line.** A lambda given to `Expression<Func<...>>` is a plain
  function in the game's Lua, so `Compile()`, `Body` and `Parameters` stopped when they ran, and `Queryable` is missing.
  Write a `Func<...>` and an `IEnumerable`; LINQ on lists and arrays works
  ([C# the game's Lua cannot run](guide/old-maps.md#c-the-games-lua-cannot-run)).
- **Some values show other text in the game, as they do on .NET.** A record lists its public fields and properties, its
  base record's first, and shows an enum by its name and a `char` as its letter, where it listed others and showed
  numbers; an anonymous object reads `{ X = 1 }`; an enum cast to `object`, `Enum` or `IComparable` gives its name; a
  number with an exponent reads `1E+20`, not `1e+20`. Code that reads such a text back, or a save that holds one, has to
  know both.
- **`CompareTo` of a `char`, `byte`, `sbyte`, `short` or `ushort` gives the difference, as .NET does, not -1, 0 or 1.**
  Compare the result with 0, not with 1 or -1.

## 0.64.0

- **With `StockAssets = Moonwell.StockAssets.Classic`, a stock unit, item, destructable or doodad is drawn with its
  Classic scale, animation speeds, tints and the like in every graphics mode, and a stock type's `Default.Scale` reads
  the Classic value.** The build writes these values beside each Classic model it writes (a footman is 1.0, not 0.8,
  and walks at 210, not 270), so a stock unit looks as it does in Classic graphics, and the object files are about 55 KB
  larger. An unset `unit.Scale` and `Default.Scale` of such a type read 1.0 for a footman where they read 0.8, so a map
  that scales from them (`Scale *= 1.5f`) gets another number. A class that sets a value itself, or its own model, keeps
  it; a map that wants the Reforged values sets them in the class, or leaves `StockAssets` at `None`
  ([What the game keeps for each graphics mode](guide/objects.md#what-the-game-keeps-for-each-graphics-mode)).
- **A JSON data file with the key `$class` at its top makes object classes from its entries, so a file that held that
  key as plain data no longer builds as it did.** The build stops with an error at the key: rename it
  ([Data files](guide/multiplayer.md#data-files)).
- **A number written with a decimal point or an exponent in a JSON data file is a `float`, so a field that held `75.0`
  in every place changes from `int` to `float`.** Code that reads it as an `int` stops compiling: use the `float`, or
  write the number without the point ([Data files](guide/multiplayer.md#data-files)).
- **A unit of a `[Pooled]` class is given out again as a new one for what a map changes through Moonwell, and a unit
  whose change the pool cannot put back is removed when it ends, not kept.** What was left on the unit before (an
  added ability, a weapon's damage, a speed) is now put back, so an `OnLeave` that undid it can go. A pooled unit that
  uses `Tint`, `LiveArmor`, `Name`, a weapon's dice and the like is no longer kept, so its next `Unit.Create` makes a
  new unit: a map that counted on the same handle coming back, or on such a change lasting into the next life, finds
  neither. A unit whose `Scale` was set now has the scale the game gives its type in the machine's graphics mode,
  so it is drawn as an untouched one in Classic graphics too. A development build names the type and the member once.
  The lists are in [Objects](guide/objects.md).

## 0.63.0

- **A game or player component has a new reaction, `OnUnitSold(soldUnit, sellingShop, buyingUnit)`, so a component
  class that declares a method of that name with those parameters hides it.** The compiler gives CS0114 (an error
  where the project turns warnings into errors): add `override`, or rename it ([Shops](guide/players.md#shops)).
- **A map whose World Editor file has the melee flag and plays the data set Default takes its object data from the
  Melee tables.** The game reads it so (Default reads as Melee when the flag is set), but the build took the Default
  tables' values, so a standard object's field a map changed or read from them could differ by a few values. A map
  that depends on the old numbers sets `Melee = false`, which clears the flag, so the game reads Default as Default
  again ([An open lobby](guide/settings.md#an-open-lobby)).
- **`Map` has a new member, `Melee`, so a class of the map that derives from `Map` and declares the same name hides
  it.** The compiler gives CS0108 (an error where the project turns warnings into errors): add `new` to it, or
  rename it ([An open lobby](guide/settings.md#an-open-lobby)).

## 0.62.0

- **`unit.Damage(destructable, amount)` takes the destructable's life in a simulation, as the game does.** It was
  written down and took none. A test that called it and then read the life at its start, or killed the destructable
  itself, now finds it hurt or dead, with its `OnDeath` run inside the call; one that hit a destructable for more
  than its life now sees it die, where it saw it live ([Simulation](guide/simulation.md#fast-simulation)).
- **A played unit hit by `Damage(...)` from an enemy it may attack now walks to it in a simulation, as it does after a
  swing's hit.** It stood where it was. A test that damaged a footman by code from an enemy and then expected it idle
  there, or its place unchanged, finds it on its way to the enemy or fighting it
  ([Simulation](guide/simulation.md#fast-simulation)).
- **`sim.Of(progressBar).Value` reads what the map set, within `Min` and `Max`, where it read 0.** A test that
  expected 0 there, or read the value from the bar itself to get round it, is still right but can read the frame
  ([Simulation](guide/simulation.md#fast-simulation)).

## 0.61.0

- **A plain `dotnet build` or `dotnet test` of a map whose `data` holds files stops with one message when
  `build\generated\Data.g.cs` is not there or is older than a file of `data`.** It was a hundred errors of a missing
  type, or old values and types read without a word. Run `moonwell build` after a fresh checkout and after a change to
  `data`, as before; a build server that only runs `dotnet test` runs it once first
  ([Data files](guide/multiplayer.md#data-files)).

## 0.60.0

- **The kit's windows have new members, so a class of the map that derives from one and declares the same name hides
  it.** `Window` has `Group` and `ClosesOnEscape`, `TalentWindow` has `Owner`, `Learn` and `Needed`, `Talent` has
  `Key`, `Player` and `NeedsRank`, `ShopWindow` has `TooltipFor` and `Setting<T>` has `Set`. A map's window or talent
  class with a member of one of these names gets the compiler's CS0108 (a warning, an error where the project turns
  warnings into errors) and calls the map's own as before: add `new` to it, or rename it
  ([UI kit](guide/ui.md#the-ui-kit)).
- **A buff's `Source` is null once that unit has ended.** `buff.Source` gave the unit that applied the buff until
  the buff ended, which kept a removed unit alive in the game's memory for as long as the buff stayed on. It gives
  null from the end of the source, so a map that reads `Source` of a buff whose source may have been removed checks
  for null. A source that is dead but still in the game is still given.
- **In a simulation a played unit's cast ends with its caster's death.** The end-cast event comes inside the kill,
  with no finish, as the game's does, so a channel's pulses stop with the caster. A stun from a buff (a Storm Bolt)
  ends the channel of a Channel class with Disable Other Abilities off the same way; one with it on runs its whole
  time, as in the game. A test that counted on the pulses of a dead or stunned caster no longer sees them.
- **An extension method of the map's with the name of a new member is no longer called.** An instance member wins
  over an extension method with the same parameters, so a map's own `Pick(list, weight)` on `Dice`, `Keep(scope)` on
  `Camera`, `Click(player, index)` on `Dialog`, or `Close()` on `GameCache` is not reached any more, and the call runs
  Moonwell's. Rename the map's, or delete it and call Moonwell's ([Random numbers](guide/players.md#random-numbers),
  [Cameras](guide/frames.md), [Dialogs](guide/ui.md), [Game cache](guide/multiplayer.md#game-cache-and-w3mmd)).

## 0.59.0

- **A simulation of a map that references the physics package has the ground from its start.** Of Moonwell's packages
  only Spells references it (Damage, Interactions, Areas, AI, Input and Stats do not); a map's own reference counts
  too, also through a library of the map's own. `Simulation.Start` now calls `sim.InstallPathing()` before the first
  `OnGameStart`, so `Terrain.IsInstalled` is true there, code that asks the terrain or the paths
  (`Terrain.IsWalkable`, `Paths.CanStand` and the rest) answers where it threw, and a missile, a `Push` or a
  `Knockback`, so a `Bolt`, a `Wave`, a `Dash` and a `Leap`, moves where it only reported "Moonwell.Terrain is not
  installed" into `sim.Errors`. The map's own pathing holds from the start, so a unit cannot stand or walk through
  what the real map forbids; `new StartOptions { OpenGround = true }` keeps the ground open. A test that calls
  `sim.InstallPathing()` after the start gets a fresh ground: what the map or the test shaped on the one before
  (`Block`, `Water`, a building given) is gone, and `sim.Ground` is the new one. A test that expected
  `Terrain.IsInstalled` to be false after `Simulation.Start` of such a map, or counted on the missiles to do nothing,
  needs a change.
- **An order by a string the game has no order for answers false in a simulation.** `unit.Order("mvoe")`, `OrderAt`
  and `OrderOn` with a string that is not one of the game's orders and not the order string of an ability the unit
  has answered true and left the unit idle; they answer false now, with no order event, and the unit goes on with
  what it was doing, as the game's do. A test that used a made-up string for an order that ends at once gives an
  ability of the unit's that string, or a real order ([Simulation](guide/simulation.md)).
- **A spell template's numbers are `PerLevel`, so reading one needs `.At(level)`.** `Speed`, `Arc`, `TurnRate`,
  `Distance`, `Seconds`, `Radius`, `Interval`, `Jumps`, `JumpRange`, `Falloff`, `Delay`, `Count`, `Lifetime` and
  `Limit` were a `float` or an `int` and are `PerLevel` now, as `Damage` was, so one number for every level is set as
  before (`Radius = 300f`, `Count = 3`) and a different number for each level is `new PerLevel(200f, 300f, 400f)`. A
  map that reads one (`Radius * 2f`, `if (Count > 1)`) reads `Radius.At(cast.Level)` or `(int)Count.At(cast.Level)`; a
  map that had one array for each number and set the property from `cast.Level` at the top of `OnCast` can drop both
  ([Spell templates](guide/simulation.md#spell-templates)).
- **A `Bolt` or `Chain` writes its side to the ability's Targets Allowed, so the game refuses an order at the other
  side.** The side is the enemies', as the template's default `CanHit` always was, but the game took an order at an
  ally, or at any unit, and the spell took the mana and hit nothing. The game refuses such an order now, as it does
  for its own spells. A class that overrides `CanHit` to hit allies (a heal made by hand) also sets `Affects`, to
  `Affected.Allies` or `Affected.Everyone`, or its orders at allies are refused.
- **The unit a `Bolt` or `Chain` is ordered at is hit by the default `CanHit`, Neutral Passive's too.** A bolt ordered
  at a Neutral Passive unit flew to it and hit nothing, and hits it now, as the game's Storm Bolt does; an area, a
  jump and a bolt that passes a unit on its way to another still leave Neutral Passive's units out. A class that
  overrides `CanHit` and refuses the ordered unit still hits nothing, with the mana taken.
- **A scope has a `Run` method, so a class of the map that derives from one and declares its own `Run` hides it.** A
  game, player, map, unit or other component class with a member `Run` gets the compiler's CS0108 (a warning, an error
  where the project turns warnings into errors) and calls the map's own as before: add `new` to it, or rename it
  ([Components and reactions](guide/components.md#components-and-reactions)).
- **A simulation refuses a spell order at a unit the spell's Targets Allowed does not take.** A played unit's order at
  a unit of the wrong side, a dead or invulnerable one, or one immune to spells answers false and spends no mana, as
  the game refuses it. A test that ordered a spell at such a unit and counted on the cast needs a target the spell
  takes.
- **A kill of a player's unit gives a hero its whole share in a simulation, and only a creep's is cut by the hero's
  level.** `HeroFactorXP` (80, 70, 60, 50 and 0 percent) cut every kill on 0.58.0; the game cuts only the kill of a
  unit of Neutral Aggressive, Neutral Victim or Neutral Extra, and a unit of a player gives the same share at any
  level (a Footman 40 to a hero of level 1, 3 and 5), Neutral Passive's none. A test that read the cut from a kill of
  a player's unit, or of a unit made for a test with `Player.Two`, sees the whole share now, and a hero of level 5 and
  up gets experience from it. The build's note for a raised `MaxHeroLevel` says creeps now.
- **A kill with no hero of the player within range is split among all its heroes in a simulation.** The experience
  went to none when no hero stood within `HeroExpRange` (1200) of the dying unit; it is split equally among all the
  heroes that may share it, wherever they stand, as the game does, so a test with a hero far from a kill sees it gain.
- **`Unit` has `Stun`, `Root`, `IsStunned` and `IsRooted`, so a map's own member of those names changes meaning.** A
  call `unit.Stun(2f)` that meant the map's own extension method now calls Moonwell's, with no warning, because an
  instance method wins over an extension method whose parameters fit; the same goes for `Root`. Rename the extension
  method, or call it as a plain static method of its class. A member of one of those names in a map's own unit or
  hero class hides Moonwell's and the compiler warns (CS0108): rename it, or add `new` if it is to hide it
  ([Components](guide/components.md)).
- **A unit brain does not think while its unit's current order is the game's stunned one.** A brain went on thinking
  while its unit was paused by the map or stunned (a Storm Bolt, `Stun`), and sent orders the unit held until the
  stun ended. It forgets its last order and thinks again when the stun ends, so a brain whose thinks were what
  unpaused its unit, or counted a stun's time, needs another component to do that ([AI](guide/ai.md)).
- **In a simulation a paused or stunned unit's current order reads 851973, and an item used with no target casts its
  ability.** `CurrentOrderId` of a paused unit, a unit under a Storm Bolt buff and a unit held by `Stun` reads the
  game's stunned order, not the order it had, which it takes up again when the stun ends. A use of an item with no
  target now runs its ability's `OnCast` before the unit's `OnItemUsed`, and starts the ability's cooldown, as the
  game does; a test that counted casts or read the cooldown after such a use sees one more cast and the cooldown
  ([Simulation](guide/simulation.md)).

## 0.58.0

- **The stats package adds to `hit.Blocked` and `hit.Absorbed` where it set them.** A map's own reaction that wrote
  either before the package's steps (a shield in a unit's `OnTaken`) had its amount lost from the number as soon as a
  block or a barrier took a part; the number is the sum now, so a text or a bar that read it sees the shield's part
  too, and a map that added the shield's part back by hand counts it twice. A shield that should take only what the
  package's resistance, block and barriers leave goes on a game component added after the package, in `OnUnitTaken`
  ([Stats](guide/stats.md#ready-made-stats)).
- **A frame keeps its place when its `Scale` changes, whatever its kind.** The game multiplies a frame's offset by its
  scale, and only a label had it given divided; a panel, image, button or any other frame added with an `Offset` or an
  `Attach` offset and a `Scale` stood that much nearer its anchor. They are divided now, again at each new `Scale`
  (and at each step of `ScaleTo`), so a frame that was scaled and placed against it moves: a map that divides a
  frame's offset by its `Scale` itself should stop. `Offset` still reads as set, and the size is still scaled.
- **A development build says when an order by class is of the wrong kind.** `hero.OrderAt<T>(x, y)` for a Channel
  class with no target or a unit target, and `hero.OrderOn<T>(target)` for one with no target, are refused by the
  game and answer false, as before; `hero.Order<T>()` for one that takes a target answers true and casts nothing. A
  development build now reports each of these once for each class and call, naming the call that fits, so a test
  that counts a simulation's reported errors sees them. A simulation answers false to the refused ones as well, where
  it answered true. A map that gave such an order on purpose, to see it refused, changes the call.
- **A file read twice in one game gives what the map last wrote to it.** `Load`, `ReadFile` and `PlayerFile.Read`
  of a path the game had read before gave the text it held at the first read, also after the map wrote it with
  `PlayerFile.Write`, `WriteAs` or `SaveGame.Save`; they give the last write now, plain or encrypted, and the answer
  to a `Load` or `ReadFile` still comes through the sync messages at the same time. A map that kept its own copy of
  each save it wrote, or read each file at the start only, to get round it can stop. Not changed: `ReadPieces` of a
  path written with `WriteTexts`, which still gives the first texts after a read.
- **A simulation reads a path once a game.** `sim.World.PreloaderReadsOnce` is true unless set, so a file a test puts
  in place with `sim.WriteFile` or `sim.World.Files` after the map read that path is not seen by a later read, as in
  the game; a test that changes a file between two reads of it puts it under another path, or sets the property false.
- **A dummy casts a class on a stock ability by its base's order, and a simulation casts the ability added last.** The
  game ignores the Order String a class sets, so `CastOn` and `CastAt` of such a class gave an order the game refused;
  they use the base's now. Where a unit has two abilities with one order, a simulation's order casts the one added
  last, as the game does, where it took the first.
- **The build counts the game's own commands against a declared unit's buttons.** Move, Stop, Hold Position, Patrol,
  Attack and a hero's Learn Skills hold their places, so a button the map declares at one (the bag's `AIni` at (0, 0))
  and a card the commands fill past 12 places are warned of, where neither was. A map that builds with warnings as
  errors, or reads them, sees new ones; `[AllowClash]` keeps one quiet.
- **An order's `Target` is null once its target has ended.** `unit.LastOrder.Target` and the `Target` of the orders
  before it gave the unit, item or destructable until the unit got another order, which kept an ended unit alive
  in the game's memory. They give null from the end of the target, so a map that reads `LastOrder.Target` of a unit
  whose target was removed checks for null; `Reissue()` is false then, as it was for a dead target. A dead target
  that is still in the game is still given.
- **The leak check counts later, and says `may be held`.** A development build counts an ended object as held only
  after two canaries made one after the other have been collected, so the `Moonwell.Leak` report of a real leak
  comes some seconds later than before and no longer names objects the game had still to collect. What the walk
  cannot see is worded `N may be held where the walk cannot see` where it said `held by N untraced`, and the
  components that hang from a held object are named with it
  (`held by Roster.units 24 with 78 held through them`). A test that matches the old words changes them.
- **A simulation plays a Channel class's channel to its Follow Through Time, and no stop or move ends it while its
  field `DisableOtherAbilities` is on.** With `sim.World.PlaySpellEvents` on, a played cast of a class on Channel
  with a Follow Through Time finished a backswing after its effect and now finishes that time after it (read from
  the class on .NET; `sim.World.SetAbilityChannel(abilityId, levelIndex, followThrough, disablesOtherAbilities)`
  gives it where there is no object data). While it runs and the field is on, which is the default,
  `Order(Orders.Stop)` is answered true and changes nothing, every other order is false (a move, hold position,
  attack, smart, another ability's), the order stays the spell's, and the cast ends with `OnFinished` and `RanToEnd`
  true, as the game's does. A test that stopped such a channel to end the cast sees it run on; the class sets
  `Default.DisableOtherAbilities = Levels(false, false, false)` for a stop to end it, which is the same in the game.
- **A kill gives the heroes in range experience in a simulation.** It gave none before; it follows the map's gameplay
  constants now, as the game does (`HeroFactorXP`: a hero of level 5 and up gets nothing from a kill, also
  with a higher `MaxHeroLevel`), and the heroes of a teammate share it, as a `Team` gives Shared Experience. A test
  that kills a unit near a hero and checks the hero's experience or
  level sees the game's gain, and a map that gives the experience of a kill itself (`AddExperience` in a death
  reaction) has both in its tests, as it has in the game. `sim.World.KillsGiveExperience = false` gives the old
  result; a map that wants the game's experience for its higher levels sets `HeroFactorXP` in `war3mapMisc.txt`,
  which the build now says once when the file raises `MaxHeroLevel` and leaves it
  ([Heroes](guide/components.md#units-heroes-and-items)). The simulation takes the constants from the map's last
  build, as it does the experience table.
- **A unit that cannot fight back walks away when code hurts it, in a simulation.** An idle unit with its attacks off,
  or any idle unit hit by a source with Locust (a Moonwell dummy counts), runs about 292 straight away from the source
  for each hit that lands on it with `Damage(...)`, as the game's did, where it stood still. A test that damages such
  a unit and then checks its place or its order sees the move: a target dummy that must stay is a building, or has
  its `Life` lowered instead of damaged
  ([Units](guide/components.md#a-unit-that-walks-away-when-it-is-hurt)).
- **A simulation answers false to a smart order at a place, as the game does.** `OrderAt(Orders.Smart, x, y)` gave
  true and the unit walked; the unit still takes the order and walks, and the answer is false, so a test that
  checked the answer changes it (the guide said the game's answer differs).
- **A simulation's ground is the map's own pathing.** `sim.InstallPathing()` gave open ground everywhere a test did
  not block, past the map's edge too. For a map that references `Moonwell.Terrain` and has been built with 0.58.0, it
  reads `war3map.wpm` as the build has it (after `Cliffs` and a `moonwell resize`), as the game does: the border of a
  stock map is not walkable, flyable or buildable, deep water is not walkable or buildable, and a point past the
  edge reads the edge's cell. A map whose tests put units, buildings or routes in what the real map calls unwalkable
  ground sees `Terrain.IsWalkable`, `Paths.CanStand` and `Paths.CanBuild` say no there, and a route go round. A test
  that needs the open ground sets `new StartOptions { OpenGround = true }`, or opens one place with
  `ground.Clear(...)`, which now makes its cells open also where the map has a wall (it took them back to the open
  start before).
  Trees, buildings and the starting blight are not in the file, and a map not built since still has open ground.
- **A round blight of any radius is whole tiles in a simulation.** `Terrain.Blight` and `Cleanse` of a radius over 190
  took the squares of 64 whose centres lie in the circle; they take the game's figure of 128 tiles round the nearest
  tile corner now (22 tiles from radius 192, 52 from 320, 80 from 448, up to 256 tiles at 1,000), and a half in the
  centre rounds away from 0, where a negative one rounded up. A test that read `IsBlighted` near the edge of a
  large blight sees other ground ([Simulation](guide/simulation.md)).

## 0.57.0

- **A simulation gives a player the start location their slot sets.** `Player.StartX`, `Player.StartY` and the native
  `GetPlayerStartLocationX` and `Y` read 0 for every player before; they read the `Start` of the player's `Slot` now,
  and 0 for a slot that sets none. A test that expected 0 for a slot with a `Start` changes.
- **A simulation's world is the map's own size when the map has terrain data from a build.** `Game.WorldBounds`, the
  keyboard's and mouse's limits, the interactions' and physics' bounds and the simulated ground ran on -4096 to 4096
  for every map before; they run on the map's corners now (a map of 96 by 64 tiles from -6144 to 6144 by -4096 to
  4096), so a test that clicked, moved or built outside the map's own edge sees it refused or clamped, and a query of
  the ground outside prints one line naming the edges. `Terrain.Playable` is the map's playable area, the ground less
  its margins, where it was the whole world. A test that relied on the old size gives it back with `StartOptions {
  TilesAcross = 64, TilesUp = 64 }`. The size is written by the build, so a map built before 0.57.0 keeps the old one
  until it is built again and the tests compiled.
- **A simulation of a map that uses `Moonwell.Input` installs a fake input world before any `OnGameStart`.**
  `player.Camera()`, `cine.Camera()`, `player.Keyboard()` and `player.Mouse()` no longer throw "Moonwell.Input is not
  installed" there: a camera call at a map's start works, and a cinematic whose scene moves the camera plays to its
  end. A test that caught that throw, or expected it, changes; a component that installed a fake world by hand
  (`InputSystem.Install` by reflection) can go, and one that does so after the start replaces the simulation's. Where
  the map's code names `Keyboard` or `IKeyWatch` the keyboard's check runs as in the game, a timer every 0.25 s, so a
  test that counts a game's timers sees one more. A key that no code of the map hears throws `ExpectationFailed` from
  `sim.Press`, as a click does from `sim.ClickGround`, and says why. `Moonwell.Simulation` now depends on
  `Moonwell.Input`, so a test project gets it with the package. See
  [Input and cameras](guide/simulation.md#input-and-cameras).
- **In a simulation, `sim.World.Files` and `RawFiles` are the local player's machine, and the other people have their
  own.** A test that put files in `sim.World.Files` and then set `sim.World.LocalSlot` to another slot to read them as
  that person sees none there: put them in
  `sim.World.FilesOf(slot)`, or in `StartOptions.Files`. `Load` and `ReadFile` for a person other than the local one
  now answer from that person's files, a step later, where they never answered before, so a map that waited for every
  person's save no longer waits for ever. `sim.World.SetSlot(slot, SlotState.Left, ...)` still fires no leave event:
  `sim.Leave(player)` does the slot, the input world and `OnLeave`. See
  [Fast simulation](guide/simulation.md#fast-simulation).
- **An order on a destructable reaches `OnOrdered` with it as `Order.Target` in a simulation.** `unit.OrderOn(order,
  destructable)` and a player's order (`sim.World.PlayerOrdersOn`) delivered a null target there, as the unit and the
  item were the only ones passed on; a test that called the component's own method in place of such an order can order
  the destructable now, and one that expected a null target changes.
- **A healing item is refused at full life in a simulation, a mana potion at full mana.** `unit.UseItem(potion)` of a
  Potion of Healing, of a Potion of Mana, or of a map's item based on `ItemHealing`, `ItemManaRegain` or
  `ItemHealManaRegain` (or with one of each in its list), answers false when everything it restores is full (life for
  the first, mana for the second, both for the others), with no `OnItemUsed` and no charge taken, as the game does. A
  test that used one with the hero at full life or mana now lowers it first (`hero.Life = hero.MaxLife / 2`). A fake
  unit given no life numbers is not refused.
- **A use of an item with no place and no target is an order event in a simulation.** `OnOrdered` and the map's
  `OnUnitOrdered` hear it before `OnItemUsed`: order 852008 plus the slot, nameless, `Order.Kind` None, at the unit's
  place, as the game gives it. A test that counted a unit's order events, or kept the last order, sees one more.
- **A smart order on a tree by a unit that cannot harvest is refused in a simulation.** For the types in
  `sim.World.TreeTypes`, `hero.OrderOn(Orders.Smart, tree)` answers false with no order event, and an attack order on
  the tree is an order to its place (`Order.Kind` Place, no `Target`), as the game gives them; a Peasant's smart order
  is a target order as before. A test that ordered a hero to a tree and expected a target order changes.
- **A round blight is a square of tiles in a simulation.** `Terrain.Blight` of a radius from 16 to 160 blights the
  2 by 2 tiles of 128 round the nearest tile corner (256 square), not the squares of 64 whose centres lie in the
  circle: `IsBlighted` reads true over more ground than before.
- **Empty slots keep their controller in a simulation.** A `Controller.Neutral` slot the map lists reads `Neutral` and
  `Empty` (it read `Neutral` and `Playing`), and a person `People` leaves out reads `User` and `Empty` (it read
  `None`). Neither is in `Player.Playing` or `Player.Users`; a test that waited on or counted a neutral slot as
  playing changes, and one that seats it itself with `sim.World.SetSlot` is as before.
- **`unit.FindPath`, `CanStand` and `NearestSpot` throw in a simulation for a unit whose type has no pathing row.**
  They read a size of 0 before and gave a one point route that `Reaches` nothing; they throw
  `InvalidOperationException` naming `ground.UnitType(...)` now, as `Paths.CollisionOf(typeId)` and the building calls
  do. A built map has a row for each of its unit types, written by the build for the simulation alone (build and
  compile the tests again to get them); a type the map's files do not hold takes `ground.UnitType("hfoo", 31f)` after
  `sim.InstallPathing()`.
- A played cast of an ability class of the map with `PlaySpellEvents` off prints a line once for each ability in a
  simulation; a test that counts the printed lines sees one more.

## 0.56.0

- **A tile that needs Reforged graphics stops the build of a map that supports classic graphics.** The game opens
  such a map in classic graphics and runs none of its script, with no message, so the map never worked there. The
  build now fails in its first step and names the tile (`Tile.LordaeronCapitalBlueMarble`, or its id when it comes
  from `war3map.w3e`). The 46 are the ones whose summary says so. Set `SupportedGraphics = GraphicsModes.Reforged`
  in the map class (World Editor: turn off SD in Supported Modes), or use another tile.
- **A simulation starts the neutral players' alliances as the game has them, and a spell template leaves out more.**
  `Player.One.IsEnemy(Player.NeutralPassive)` is false in a simulation, as in the game: Neutral Passive and each
  player give each other the passive alliance. Neutral Victim is an ally of the players but is given none by them. A
  test that counted Neutral Passive's units as enemies (a fighter that met them, a unit that acquired them or answered
  their hit) sees none of that now. The default `CanHit` of a spell template (`Bolt`, `Blast`, `Chain`, `Dash`,
  `Wave`, the others) no longer counts an invulnerable unit or one with Locust, in the game and in a simulation, and
  in a simulation no longer one of Neutral Passive's (the game left them out already), so an area leaves them out
  and a bolt flies on past them. A `CanHit` a map wrote only to leave these out can go.
- **An index or an object in a compound assignment runs once.** `counts[NextKey()]++`, `Get().N += 2` and
  `a[i++] += 1` ran the call or the `i++` twice in the game, once to read and once to write, so a key was drawn and
  another was written; they run once now, as in .NET. A map that put the index in a local first may drop that, and
  a test that counted the extra call in the game changes.
- **A `string` member with a starting text can be null.** `public string? Label = "none";` (a field, or an
  auto-property with `= "none"`) set to null left the starting text in the game, so `x.Label == null` was false there
  and true in .NET; it is true now. The text is set on each object when the member can be set to null, which costs
  one table write for each such member and object; a static, a constant, and a private member that is readonly or that
  nothing writes keep the text on the class and cost nothing. A map that used a word for "none" (`""`, `"-"`) because
  null did not hold may drop it.
- **Three forms that stopped the game or did nothing now work as in .NET.** `vec == null` and `vec != null` call a
  struct's own `==(Vec a, string b)` with the null where they gave false before; a get-only auto-property that
  overrides an abstract one is set in its constructor (`public override string Name { get; }`, `Name = name;`) where
  the game stopped with a nil method; and a call to a `partial void` method that nobody implements is dropped with its
  arguments, where the game stopped. A map may drop its empty bodies for partial methods and a private field behind
  a getter that overrides an abstract property.
- **A level set on an ability the unit has not learned is reported in every build.** `hero.AbilityOf<T>().Level = 2`
  on a hero without the ability did nothing and said nothing in a release build, and a map's tests on the release
  package saw nothing; it still does nothing, as the game's `SetUnitAbilityLevel` adds nothing, and now shows a red
  line on the screen in a release build and in a simulation too. A release build's line names only the call
  ("Moonwell: Ability.Level failed") and its file and line; the reason, "the unit does not have the ability", is in
  `log.txt` (a development build shows it on the screen as well). Call `AddAbility<T>()` first when `HasAbility<T>()`
  is false, as a map that restores levels from a save should.
- **`Order<T>`, `OrderAt<T>` and `OrderOn<T>` of a class built on a stock ability give the order.** A declared class
  on `Human.Abilities.Heal` and the like answered false, in the game and in a simulation, with "no order is known"; it
  is now ordered by its base's order, as the game ignores an Order String the class sets. Of two abilities with the
  same order on one unit the one added last casts, so build one of them on Channel with a Base Order ID of its own. A
  map that worked round it (an order string by hand, a wait for the autocast) may drop that, and a test that expected
  false changes.
- **An error in the map class's constructor starts the game with no map and a red line.** The error (also one in its
  static constructor, a field's initializer or a component it makes) went unseen and the game went on in silence; now
  it is written to the log with its C# lines and shown on the screen. A release build's screen line names only
  "Moonwell: Moonwell.Map failed" and the file and line; the error's text is in `log.txt` (a development build shows
  it on the screen as well). Read `log.txt` when a built map does nothing, and fix the constructor.

## 0.55.0

- **A paused or dead unit refuses an immediate order in a simulation.** `unit.Order`, `OrderAt`, `OrderOn` (by string
  or id) and a build order answer false for a paused or a dead unit, with no order given and no event, as `Queue`
  does and as the game answers; a paused unit still takes `stop`, true with its event and its order unchanged. A
  build order to a stunned unit is refused too. A test that paused or killed a unit and then ordered it, and read
  true or an order event, now reads false; unpause it first.
  A squad test that paused a member to make it a non-walker should give it `MoveSpeed = 0` instead, as the squad now
  sees the refused order and counts the member as stuck.
- **A hit on an invulnerable unit loses no life in a simulation.** `attacker.Damage(unit, 50f, ...)`, an area hit and
  a missile on a unit with `IsInvulnerable` set took the life before; they leave it whole now, with the damaged event
  reading 0 and the call answering a hit of 0 (the game's `UnitDamageTarget` answers true and DAMAGED reads 0).
  The damaging event of an arrow in the air at a target made invulnerable reads the arrow's roll, as the game's does,
  where it read 0. A test that expected the loss, or a kill by damage, of an invulnerable unit changes; `Kill()` and
  a set `Life` still apply.
- **A declared hero ability's levels and reactions come from its object data in a simulation, on .NET.** An ability
  with `Default.HeroAbility = true` and `Default.LevelCount = 3` reads `LiveLevelCount` 3 with no `SetLevelCount`,
  is a hero skill with no `MarkHeroAbility`, runs `OnLearned` at each level that `AddAbility` and `Level = 3` give,
  and runs `OnLost` on `RemoveAbility`, where it read 1 and ran neither. A standard ability reads its own count and
  flag as well, and `Level` is kept to that count (a test that set a higher level on a one-level ability reads the
  last level now).
  A count or a flag a test gives by hand still wins.
- **`DestructablesInWorld()` and `ItemsInWorld()` list what the map made at run time.** The placed ones came first
  and alone before; now each `Destructable.Create` and `Item.Create` follows in the order made (a dead or hidden
  destructable too, and a dropped item; not a removed one, nor a made item a unit carries), so `Moonwell.Interactions`
  tracks a destructable or item made before its first `Find` or missile contact, as it does in the game. A test that
  counted only the placed ones from the world's lists, or that never found a thing made early, changes.
- **A float of -0.0 formats as it does on .NET, and an angle of 0 is `0`.** `$"{x:F1}"` and `N2` of a negative zero
  stopped the map with a nil `frac` before; they print `-0.0` now, as .NET does (`P` and the other formats printed).
  `Maths.Wrap`, `Angles.Normalize` and `Maths.AngleToPoint` gave `-0.0` in Lua for a plain 0 too (a point due east),
  so `$"{angle:F1}"` of an angle of exactly 0 stopped the map; they give `0` now and print `0.0`. A map that wrote
  `+ 0f` around such angles may drop it.

## 0.54.0

- **The chase that answers a hit ends by the unit's speed, and later hits push it out.** A simulated idle unit hit
  from afar gives up after 11 s below speed 180, 9 s up to 349 and 7 s from 350 (0.53.0's 9.0 s was right for 180 to
  300 only), a later hit by its attacker moves the end to at least 5 s after it, and an attacker within 750 has no
  limit.
- **A simulated unit on hold position picks a fighter over a nearer worker or building.** It ranks the enemies in
  range by the tiers an idle unit uses, then the nearest, where it took the nearest; it still never moves.
- **A Classic canopy tree draws its three variations in Reforged graphics.** A map that sets `StockAssets.Classic`
  gets `BTtc`, `NTtc`, `ZTtc` and `ITtc` (and a class of its own based on one) with their variation count on the
  entry, so Reforged graphics draws the three Classic shapes instead of the first one three times.
- **`StockAssets.Classic` no longer writes three doodads that drew nothing.** The Ruins Tomb exterior main tower,
  tower and wall (`EMt0`, `ET00`, `EW00`) have one variation and a Classic model held only numbered, so the game
  found no file for the prefixed path and drew nothing in either graphics mode on 0.52.0 and 0.53.0. They are left
  as Reforged draws them, and a map gets 494 doodad models in all (563 on 0.53.0), as the rule below leaves 72 kinds
  out too.
- **The three city gates draw textured under `StockAssets.Classic`.** `YTc1`, `YTc2` and `YTc4` were white pillars in
  Reforged graphics on 0.47.0 to 0.53.0; the build now writes their Classic texture id and file beside the model, so
  they draw with the tileset's Reforged cliff texture.
- **72 kinds go back to their Reforged look under `StockAssets.Classic`.** The 22 whose Classic model holds a light
  (the torches `LOth` and `LOtz`, the lantern post `YOlp`, the brazier `LObz` and others) lit the ground in Reforged
  graphics, and the 50 cave and cliff doodads (`YCc1` to `YCx8` and two more) drew white; a map now gets the Reforged
  model of each, and 66 fewer doodad models and 6 fewer destructable models.

## 0.53.0

- **`StockAssets.Classic` makes all 38 standard tree kinds Classic, and the map grows by about 3.1 MiB.**
  A map that sets it now gets the Classic model of all 38 standard destructables that use the tree textures (trees,
  tree bridges, canopies and shroom trees), with the Classic texture files, their blight twins and the four canopy
  trees' model files put into the map by the build (44 files, 3,265,664 bytes on the 3.0.1.24371 install); none is
  left as Reforged, as they were on 0.52.0. In Reforged graphics the three variations of a canopy all draw the shape
  of variation 0.
- **A simulated unit acquires only what its weapons may attack.** An idle unit, an attack-move and a held unit now
  skip an enemy that no enabled weapon of the unit's type allows, as the game's did in a run of 12-15: a footman no
  longer takes a gryphon rider or a dragonhawk rider in range, a cannon tower no flyer, a siege engine no footman, a
  flying machine no footman or farm. A skipped enemy does not block a farther one it may attack. A test that had such
  a pair fight now sees the pair stand, and attack-move pass: give the unit a weapon that allows the kind
  (`sim.World.SetWeapon`), or use a pair that may fight. A unit with numbers from `SetNumbers` takes every kind, as
  before.
- **An order to attack what a unit may not attack walks up and ends idle.** In a simulation an attack order on an
  enemy that no enabled weapon of the unit allows (a footman on a gryphon rider) is taken by a unit that can walk,
  which walks to it and ends idle with no swing, where it fought; a unit that cannot walk (a tower) gets `false`. A
  smart order on such an enemy gets `false` and gives no order. A test that ordered such an attack and waited for
  damage must use a pair that may fight.
- **An idle unit hit by an attacker it may not attack runs away.** In a simulation an idle unit that is no worker and
  is hit by an attacker none of its enabled weapons may attack (a footman hit by a gryphon rider) no longer walks to
  it to attack: it runs 292 straight away from it, its order reading `attack`, and stands idle, once for each hit. A
  test that expected such a unit to close in on its attacker now sees it run.
- **The chase that answers a hit ends after 9.0 s.** In a simulation an idle unit that took its attacker as its target
  at a hit (a footman hit from outside its acquisition range, a creep too) gives up 9.0 s after the hit, even in
  melee, and walks back to where it stood (order `move`, then idle), where it fought on. A fight the unit acquired
  itself has no limit. A test that let such a fight run past 9 s now sees the unit go home.
- **An idle or attack-moving simulated unit picks a fighter over a nearer worker, building or ward.** Of several
  enemies in range it takes the best tier (a fighter that can move and may hit it, then a worker or an enemy that
  cannot hit it, then a tower, an unarmed unit, a building, a ward) and the nearest within a tier, where it took the
  nearest. A test that put a peasant, a farm or a tower nearer than the enemy it expected to be fought must move
  them or expect the fighter. Hold position still takes the nearest.
- **An idle unit of a player no longer acquires a hostile creep.** A unit of Neutral Aggressive is skipped by an idle
  unit of a player, as the game's was, awake or asleep; the creep still acquires the player's unit, and an attack-move
  or a held unit still takes it. A test that waited for an idle unit to start a fight with a creep must order the
  attack.

## 0.52.0

- **`StockAssets.Classic` also writes the Classic models of doodads with variations.** A map that sets it gets 133
  more doodad models (563 in all), those whose Classic files are numbered by variation (`Obelisk0.mdx`).
- **`StockAssets.Classic` also writes the Classic models of destructables with variations, and leaves the standard
  trees as Reforged.** A map that sets it gets 21 more destructable models (walls, the barricade, crates, rock
  chunks, the clear ice rock and the rest, numbered by variation) and 8 fewer, the tree bridges: 342 written
  on 0.51.0, 355 now. The 37 standard destructables with a tree texture (the 28 trees, the 8 tree bridges, the
  underground mushroom tree) get no model: the game ignores a changed
  texture on a standard entry, so a Classic tree mesh drew garbled. The tree bridges, written on 0.47.0 to 0.51.0,
  are Reforged again. A map's own class that inherits a tree gets the Classic model and texture.
- **A held unit starts its swings from as far as an attacking one does.** Hold position now starts a swing at an
  enemy whose centre is at most the attack range plus both collision sizes away (a held footman against a footman at
  152, where 90 reached before), as the game's did in a run of 12-14, and still never moves. A test that put an
  enemy just outside a held unit's bare range, or counted the hits it took, now sees the swing begin that much
  farther away: move the units, or give them `sim.World.CollisionSizes[unit.Handle] = 0f`.
- **A structure acquires by the less of its two ranges.** A structure that attacks (a tower) now acquires an enemy
  whose centre is at most the less of its acquisition range and its attack range, plus both collision sizes, away,
  as the game's did in a run of 12-14, where it took its acquisition range alone and so, with that above its attack
  range, took a target it could not hit. A test that gave a tower an acquisition range above its attack range
  (`AcquireRange`) and expected it to acquire farther now sees it acquire at the attack range.
- **An idle unit answers an attack's hit.** In a simulation an idle unit with no order that an attack's hit lands on
  from an attacker it was not fighting (one outside its acquisition range, as a Glaive Thrower's or a Mortar Team's)
  now takes that attacker as its target, walks to it and attacks it, as the game's footman, knight and tauren did in a
  run of 12-14; a worker (`UnitKind.Worker`, a peasant or a peon) moves 285 directly away and stops. It stood where
  it was before. A test whose unit stood idle under such fire and expected it to stay or to die where it stood now
  sees it move: give it hold position (`Order("holdposition")`, which is left standing) to keep it.

## 0.51.0

- **`StockAssets.Classic` also writes the Classic icons and the doodad models.** On 0.50.0 it wrote the model fields
  of units, abilities, buffs, items and destructables. It now writes `war3.w3mod:` in front of the icons too (a
  unit's, ability's, buff's, item's and upgrade's, and the score-screen icon) and in front of the models of doodads,
  so a map that set `StockAssets = Moonwell.StockAssets.Classic` for models gets Classic icons and doodads in Reforged
  graphics as well, with 3,905 more paths in its object files (`war3map.w3d` and `war3map.w3q` appear). There is no
  setting for the models alone; an icon or a doodad's model a class sets itself stays as the class gives it.
- **A `GameButton` hides the game's own hotkey letter and charges number while Kit shows its own.** On 0.50.0 the
  game's letter and charges drew beside Kit's `Hotkey` and count (the game's "Z" next to Kit's "Q", two charge
  numbers). On the player's machine the game's hotkey letter is now hidden while `Hotkey` is set, and an item
  button's charges while Kit's count shows, and they are hidden again each time the game shows them (0.3 s after the
  unit is selected again). A map that wants the game's own beside Kit's sets `KeepGameLabels = true`. The game's
  cooldown sweep is hidden only with the new `HideGameSweep = true`, which hides the button's children that have no
  size at every read, and the cooldown's number cannot be hidden. The children are found by their size and looked up
  again when their number changes, as the game makes a command button's children one by one in no fixed order.
- **A simulated fight starts where the game's does: edge to edge.** A unit now acquires an enemy whose centre is at
  most its acquisition range plus its own collision size plus the enemy's away, begins its swing (and ends its chase)
  at its attack range plus both sizes, melee and ranged alike, and acquires only an enemy its owner sees
  (`Dummies.Hide`, `Invisible`). The sizes are the object data's on .NET (a peasant 16, a footman 31, a tauren 48) and
  31 for numbers a test gives. A test that relied on an enemy just outside a range by centre distance now sees the
  unit acquire or swing, and a chase stops that much farther away: give the units
  `sim.World.CollisionSizes[unit.Handle] = 0f` to count centre to centre again, or move the positions. Hold position
  is unchanged.
- **Kerned text is a pixel narrower or wider at some sizes.** The game's kerning was read at the eight text sizes
  (31, 41, 54, 55, 58, 59, 62 and 65 pixels) it had been fitted for without a reading. The 352 ASCII pairs now take
  the font's own value by one rule at every size, and `11` keeps its measured values. At those eight sizes a text
  with such a pair (`11`, `Ta`, `Po`, `y.` and others) measures a pixel more or less per pair than on 0.50.0; at every
  other size from 6 to 64 nothing changes. A test that pins a `Measure` width to the pixel at those sizes can change.
- **A text with a colour code inside a kerned pair measures a few pixels narrower.** The game keeps a pair's kerning
  across a colour code (`A|cffff0000V|r` is as wide as `AV`), and `Measure`, `MeasureWidest`, `Overflow` and
  `FitText` now do: 3 pixels for `AV` and `To` and 5 for `11` at 40 pixels, 3, 4 and 9 at 64. A test that pins such a
  text's width, or a wrap that sat on its edge, can change.
- **Text with characters beyond ASCII measures differently.** `Label.Measure`, `MeasureWidest`, `Overflow`,
  `LineCount` and `FitText` took every character above `~` as 0.55 of the text's height (and, in the game's Lua, each
  UTF-8 byte of it as one). They now measure the game's own font: the Windows-1252 characters (`å`, `É`, `ß`, `£`,
  `…`, `–` and the others of U+00A0 to U+00FF, ten of U+0100 to U+017F and fourteen marks) have the width the game
  draws them at, an accented letter that of its base letter, and a character the font has no glyph for (Cyrillic, CJK,
  the euro sign, emoji) takes no width, as the game draws nothing for it. The same text now measures the same in a
  test and in the game. A map with such text, or a test that pins its width or its line count, sees other numbers; a
  map that shows text in a script the font lacks needs a font of its own (`TextMetrics.Register`).
- **Pairs with an accented letter kern as the game's font has them, and a tab or any control character measures no
  width.** The game's font kerns `ÒT`, `ÅV` and `àv` and not `ÔW`, `ÝA`, `ôv` or `Tö`, pair by pair, and it keeps a
  pair's kerning across a character it has no glyph for (`A`, U+0085, `V` is as wide as `AV`). `Measure`,
  `MeasureWidest`, `Overflow`, `LineCount` and `FitText` now take 532 pairs with a letter beyond ASCII from the font's
  own kern table, checked against the game's widths of 35 texts with such a pair, a tab or U+0085 at 40 and 64 pixels,
  and skip a character with no glyph when they look for the letter a letter kerns with. A tab, which took 0.55 of the
  text's height before, and the other control characters 0 to 31 and 127, which took it too (the tab, U+0001, U+0007,
  U+000B, U+001F, U+007F and a carriage return were measured; the rest are taken alike), now take no width. The values
  act alone at every size, as the game's per-size readings are not known for these pairs. A text with such pairs, a
  tab or a control character measures differently, a test that pins its width or its wrap can change, and
  `Smörgåsbord` at 40 pixels is 0.9 pixel narrower. The font's table now gives the ASCII kerning too, the same at
  every size from 6 to 100 pixels read or checked here; at 1 to 5 pixels, which were never read, a few pairs (`11`,
  `ke`, `ko`) can measure a pixel differently.

## 0.50.0

- **A perishable item whose last charge a use takes reads gone right after the use, not up to 0.25 s later.** On
  0.49.0 the item read `IsGone` false and a stale `Charges` until the sweep found it, up to 0.25 s after the game had
  removed it. The game removes it after the use event's handlers have run, still inside the use: in `OnItemUsed` (a
  unit's, a component's, the map's) the item is still there, its `Charges` 0 and its type id set (seen 12-14), and so
  it reads now, `IsGone` false. It reads gone right after the use: after the `unit.UseItem(item)` call for a use with
  no target, and a tick after the use event for one on a target or at a place, which comes when the unit casts. Its
  `OnLeave` and its components' end run then, where they ran with the sweep before. A map that told a last use by
  `Charges == 0` in `OnItemUsed` reads the same there, and one that tested `IsGone` there reads false there still; a
  non-perishable item with its last charge used stays, with 0 charges. A simulation test sees the same, and the item
  gets no `OnDropped`.
- **A played unit's use of an item on a target or at a place is a cast over time, and a played spell's effect waits
  for the cast point.** On 0.49.0 `unit.UseItemOn` and `UseItemAt` kept the order and nothing came of it: no charge
  was taken, no ability event fired, no use event came. A unit the simulation plays now walks into the item ability's
  range (what `SetItemAbilityData` gave, else the object data's) and casts no sooner than 0.12 s after the order: the
  ability's channel, effect and finish events, then `OnItemUsed` with the charge taken (a wand of 3 reads 3 in the
  ability's events and 2 in the use event), a perishable item's last charge ending it a tick after, and the order
  idle. A test that asserted the charge or `OnItemUsed` right after the call now finds them a few steps on
  (`sim.Run(0.2f)` reads 2), and one that cleared the kept order by hand sees it clear itself. With `PlaySpellEvents`
  set a unit's cast now takes its effect the unit type's cast point after the channel event (an Archmage's 0.30 s,
  read from the object data on .NET), spends the mana and starts the cooldown with the effect, and finishes a
  backswing after it, where all of it came in one step: a test that read the mana at the channel event now reads the
  unspent mana, and one that expects the effect in the cast's first step sets `SetCastPoint(unit, 0)` and
  `SetCastBackswing(unit, 0)`. Without `PlaySpellEvents` nothing changed.
- **An amphibious type reads `IsGround` false in a simulation.** On 0.49.0 a `Unit.Create<T>()` of a type with
  movement type Amphibious (an Ancient Hydra, a Dragon Turtle) read `IsGround` true, where the game reads it neither
  ground nor flying (seen 12-14). It now reads false, with `IsFlying` false as before. A test or map that read
  `IsGround` to tell such a unit from a flying one now sees it in neither group. Attacks and spells that take ground
  units still take it (a Footman's attack and Entangling Roots landed on both in the game, seen 12-14), and it still
  walks as a ground unit.
- **A simulated order by the name "cancel" answers false.** On 0.49.0 `unit.Order("cancel")` (also at a place or on a
  target) answered true in a simulation and made the unit's order 851976, where the game's `OrderId("cancel")` is 0
  and the order is refused (seen 12-14). It now answers false and issues nothing. A test that ordered "cancel" by name
  to cancel a building's work calls `Cancel()` (the order by its id, 851976, as before) instead.
- **A simulated hero's skill points stop at what its spells can be learned to, and a lower level unlearns.** On 0.49.0
  every level gave a point with no end (a level-12 Paladin read 12) and a lower level took one point per level, with
  the learned spells left as they were. A hero made from a type's object data (a standard hero, or a map's class) is
  now granted `min(level, the levels its hero spells have in all)`: a Paladin reads 10 from level 10 to 15, a hero
  with no hero spells 0 (a new one too), and the points held are that less the levels learned. `SetLevel` to a lower
  level cuts each learned spell to what the new level allows, then takes levels from the first spell, so
  `AbilityLevel` of a spell drops, and the points read the new level less the learned levels, not below 0 (ten
  readings in the game, seen 12-14). A test that raised a hero past its spells and learned from the extra points now
  finds none; one that set the points by hand and then stripped levels now reads the rule's points, not the hand-set
  ones less a point a level. A hero in a plain `FakeWorld` or of a type with no data is as before.
- **A shop whose sold things and abilities outnumber the places of its command card gets a build warning.** On 0.49.0
  the check named such a shop only for a clash of places. It now warns that the game draws nothing for what finds no
  place (a Goblin Merchant given one ability, or a twelfth item), and when an ability or a placed sold thing is drawn
  elsewhere because a sold thing holds its place. `[AllowClash]` on the unit keeps it quiet.

## 0.49.0

- **A unit whose type has Spell Immunity is spell immune in a simulation.** On 0.48.0 a `Unit.Create<T>()` of a type
  with `Amim` in its abilities was not in `sim.World.SpellImmune`, so `IsSpellImmune` read false and a magic hit
  landed, where the game blocks it. A simulation test that expected such a hit to land now sees it do nothing; one
  that added the unit to `SpellImmune` by hand is unchanged. The game does the same for `AddAbility` and
  `RemoveAbility` of `Amim` in play (seen 12-14).
- **`UnitsInWorld()` lists the units a map created, not only the placed ones.** On 0.48.0 a unit made by
  `Unit.Create<T>()` was not in the list, so what asks for every unit (`GrowingWorld` looking for heroes, the debug
  tools, `TakeInEveryUnit`) saw none of them in a simulation, where the game sees all. A simulation test that added a
  created unit to `sim.World.PlacedUnits` by hand still works (it is listed once); one that relied on the created
  units being missing, say a `GrowingWorld` that grew no chunk round a created hero, now sees them.
- **A unit whose type flies is flying in a simulation.** On 0.48.0 a `Unit.Create<T>()` of a type with movement type
  Fly (a Gryphon Rider, a Gargoyle) read `IsFlying` false and `IsGround` true, took a hit meant for ground units only,
  and walked as a ground unit in a `Paths` simulation, unless the test called `sim.World.MakeFlying`. It now flies at
  its data's fly height from the start; a test that called `MakeFlying` for it is unchanged, and one that counted on
  the unit being on the ground now sees it in the air. A hover type is ground, as the game reads it; an amphibious
  type is read as ground, where the game reads it neither ground nor flying (seen 12-14).
- **A simulation of a map that reads `Unit.IsUnderConstruction` listens for constructions from its start.** On 0.48.0
  the build had the map's start listen for them, and a simulation did not: the first read began the listen, so a
  building whose construction began before it read false. A test of such a map that relied on that, or that called
  `Runtime.ListenForConstruction()` by hand, now sees the building true while it is built, and needs no call.
- **A simulation of a built map starts with the registrations and constants of the map's last `moonwell build`.** The
  build now writes `build/generated/SimulatedStart.g.cs`, which the map's compile (and so a test project's) takes in,
  and `Simulation.Start(map)` runs it in its register step. A simulation then has the casting dummy's type, each spell's
  order, requirements and targets, what each type trains, and the hero experience table and the day of the map's
  gameplay constants; on 0.48.0 it had none of them, so a hero stopped at level 10, dawn and dusk were 6 and 18, and
  `TrainsOf` threw. A test that registered them by hand keeps working, except that `ObjectTypes.Requires` called after
  the start now adds a second requirement; one that relied on a hero capping at 10 or on the standard day, in a map
  whose constants differ, sees the map's. The file is written after the build's compile, so a simulation is one build
  behind: build the map, then compile the tests again. The message of a cast with no dummy type or order registered now
  says to do that, not to call `ObjectTypes.DummyType` by hand.
- **A simulation registers the map's `SaveGame` classes itself.** On 0.48.0 `SaveGame.Save` in a simulation gave an
  empty `Code` and no `Lines` and said nothing, until a test called the hidden `SaveGame.Register<T>(...)` by hand. A
  test that does so still works (its registration replaces the one made at the start), and can drop it. A test that
  relied on a save doing nothing, or on `FromCode` giving null for want of a registration, sees a real code and a real
  load instead. The code is the game's for the same player start name: a person's slot is `Player 1` in a simulation
  and `Local Player` in a single-player game, so player one's code differs, and player two's is the same (seen 12-14).
  A map whose save class has a member of a type the build refuses now fails at `Simulation.Start` with the build's
  message, where it saved nothing before.
- **A simulated item starts with the charges its type declares, and a use takes one off.** On 0.48.0 every item made
  in a simulation read 1 charge and `UseItem` left it at 1; it now reads the type's (`Default.Charges` of a class, a
  stock item's own: a Wand of Negation 3, Claws of Attack 0) and a use with no place and no target takes one off
  before `OnItemUsed`, as the game does. A test that expected 1 charge of a charged type, or that a use left the
  charges as they were, stops expecting it; a type with no object data still reads 1. A perishable item whose last
  charge a use takes is removed in the same call (seen 12-14); a test that kept using it afterwards stops doing so. A
  use on a target or at a place still takes no charge, where the game takes one when the cast happens (seen 12-14).
- **A simulated hero starts with 1 skill point and gains one for each level.** On 0.48.0 a new hero had 0 and
  `SetLevel` or experience gave none, so `hero.Learn<Spell>()` answered false after `hero.SetLevel(12)`, where the
  game learns it. A test that expected a new hero to refuse `Learn`, or that set `SkillPoints` and then raised the
  hero's level and expected the points to stay, sets the points to what it wants after the level change. A level taken
  away takes one point per level, not below 0 (seen 12-14). Past level 10 the game's rule was not known on 0.49.0
  (see 0.50.0).
- **A simulated ability reads the cast range its object data declares.** `Ability.LiveRange` read 0 in a simulation
  until a test set it (`world.SetAbilityRange`, `SetAbilityData`), though the cooldown and mana cost read the declared
  numbers; it now reads `Default.Range` of the class, or the stock ability's, at the ability's level, and
  `Stat.CastRange` scales it. A test that expected 0, or set the range by hand to make `Stat.CastRange` work, can drop
  the setting; one that set it still gets its number.
- **A simulation of a map that names `RealTime` shares the start date.** On 0.48.0 `RealTime.Now` read 1970-01-01 and
  reported "the shared date has not arrived" in a simulation, whatever `sim.World.RealSeconds` was, where the game
  gave the real date. It now reads `RealSeconds` (0 unless `Simulation.Start(map, realSeconds: ...)` or a later
  assignment gives one), goes on with the game's time, and reports nothing, for a map whose assembly names `RealTime`.
  A test that expected the report or 1970 from such a map, or that read `RealTime.Now` to see the date as not shared,
  now sees the date; a map that names no `RealTime` is unchanged.
- **`sim.InstallPathing()` of a built map gives the map's unit types and building types.** On 0.48.0 a simulation knew
  only the types a test gave with `ground.UnitType(...)`, so `Paths.CanBuild<T>`, `BuildPlace<T>` and `BuildSpots<T>`
  threw ("the map's object data has no building type") and `Paths.CollisionOf` threw for a type not given. A map whose
  last `moonwell build` wrote the tables (its code calls them) now has them from `sim.InstallPathing()` on, with the
  collision sizes and movements of its object data; a test that expected the throw, or that gave a type by hand with a
  size that differs from the data's, now sees the build's types, the hand type still replacing the one of its id. A
  map not built since 0.49.0 is unchanged.

## 0.48.0

- **A summoned unit of a `[Pooled]` class is removed when it ends, not kept.** On 0.47.0 a `Summon<T>` (or a unit given
  `Expire`) that ended went back to the pool, and the next `Unit.Create<T>()` gave it out still reading `IsSummoned`
  with its old timed life, which killed it. A map that relied on a summon being reused sees it made new instead; nothing
  else changes.
- **A kept unit of a `[Pooled]` class comes out with its type's maximum life and maximum mana, and its scale when code
  set it.** On 0.47.0 a `MaxLife`, `MaxMana` or `Scale` set on a unit stayed on it when it went back to the pool, so
  the next `Unit.Create<T>()` had the old maximum (with its life cut to it) or the old size. The maximums are put back
  with the life and mana, and a unit whose `Scale` code set gets a scale put back. On 0.48.0 to 0.63.1 that was the
  data's value, which drew the unit right in Reforged graphics and 22 % smaller than an untouched one in classic graphics
  (the body measured without its shadow); since 0.64.0 it is the scale the game gives the type on that machine. A map that set one of these on a pooled unit to carry it into the next
  one must set it again after `Unit.Create`; one that undid it in `OnLeave` is unchanged. Abilities, weapon numbers,
  stats, colour and a scale changed by a native are still not reset.
- **A staggered hit's ticks are of attack type chaos, not spells.** The game cuts spell damage on a hero by 30 %, so a
  tick of a stagger on a hero landed 70 % of what was put off (seen in the game: 200 chaos, half staggered, 100 at
  once and about 68 to 70 over the next second, where a simulation gave 200). The ticks, still `DamageKind.Universal`
  and tagged `StatsSystem.Own`, now read `hit.AttackType` chaos and `hit.IsSpell` false in a map's reaction; a
  reaction that counted them as spells by either stops doing so, and one that matched on the tag is unchanged.

## 0.47.0

- **An MDX light's static `Color` and `AmbColor` are read and written blue, green, red.** The file's two static colour
  fields hold red, green, blue (seen in the game 12-14), and on 0.46.0 `Static` of an MDX model's `Color` or `AmbColor`
  returned those numbers as the file has them, red first, while MDL and every key track are blue first. It now returns
  them blue first, as in MDL. A map tool that read one on 0.46.0 reverses what it took; one that wrote one with
  `SetStatic` or `Create` into an MDX model reverses what it passes (or uses `OfRgb` or `SetStaticRgb`, which are right
  for both forms). `ConvertTo` between the forms now keeps the colour. The bytes of a file that is read and written
  without a change are the same, and tracks are untouched.
- **A simulated unit holding the game buff `BPSE` or `BSTN` is stunned.** It makes no swing, does not walk or acquire, and
  a swing under way is dropped with no hit; its next swing comes 0.1 s after the buff is gone. A test that gave one of
  these buffs to an attacker (`GameBuffs.Give` or `Hit`) and expected it to go on fighting stops expecting it.
- **`Nodes.Cast<T>` reads the order registered for the class, and the build registers it.** It threw "no order is
  known for the ability" for a Channel class that sets no `BaseOrderID`, and for a stock ability such as
  `Human.Abilities.StormBolt`. A map that gave `Nodes.Cast` the order string for these may use the class instead; one
  that kept the string is unchanged. `Spell.On<T>()`, `Self<T>()`, `OnSelf<T>()`, `Ally<T>()` and `At<T>()` are new
  overloads with no order string (the ones that take it stay). A map whose code only called `Nodes.Cast<T>` or these
  now has the standard abilities it names registered for ordering, as one that called `Unit.Order<T>` does.
- **A simulated unit that used an item with no place and no target has no order.** `unit.UseItem(item)` left the order
  852008 plus the slot for ever in a simulation, so `Nodes.UseItem` never succeeded; it now reads idle as the game's does,
  and the node succeeds at once. A test that read `CurrentOrder` after such a use, or waited for the order to end,
  stops expecting it. A use at a place or on a target keeps its order as before.
- **`AddAbility` on a simulated unit that carries an item giving that ability answers false** and keeps no copy on the unit,
  as `UnitAddAbility` does in the game: the unit loses the ability with the item. A test that added the ability and
  expected it to stay after the item was dropped adds it after the drop.
- **A simulated attack taken on its own ends when its target becomes an ally.** Idle enemies that were fighting stop at
  `MakeAllies`; an attack that was ordered goes on. A test that cleared the attack orders at the alliance change can drop it.
- **A cast through the dummy in a simulation with no dummy type or order registered stops the next `sim.Run` in a
  development build,** with a message that names `ObjectTypes.DummyType` and `ObjectTypes.CastOrder`; before it, the
  cast returned false and said nothing a test saw. See the [simulation chapter](guide/simulation.md).
- **A kept `[Pooled]` unit has its 3.0 equipment and bag items removed**, as its six slots already were. A map that
  relied on a pooled unit coming back wearing its last life's items gives them again. Abilities added to the unit and
  weapon edits are still not reset; the guide says so.
- **`Unit.Replace` carries a unit's 3.0 equipped and bag items to the new unit** (to the ground when the new type has
  no equipment slots or no bag), where they were destroyed with the old one. A map that moved them out before and equipped them
  after can drop that, and an item's `OnEquipped` and `OnUnequipped` now run for the move.
- **A `Moonwell.Physics` call in a simulation runs, where it threw an `InvalidOperationException`.** Missiles, `Push`,
  `Knockback`, walls and `Body` move on the fake's own units, a step at a time. A test that expected the exception
  (`Assert.Throws<InvalidOperationException>` around a `Fire` or a push) now sees the call run: it drops that
  expectation, and calls `sim.InstallPathing()` first, as the package reads the ground through the terrain package
  (without it the call throws the terrain package's "not installed" error). Limits: the ground is flat at 0, placed
  bridges are not read so no deck is ground, and shadow images and looping sounds are drawn and heard nowhere. A call
  with no simulation behind it still throws, naming the package. See the [simulation chapter](guide/simulation.md).

## 0.45.0

- **A value set before its bound is kept.** `ProgressBar.Value`, `Slider.Value`, `Label.ScrollLine`,
  `AnimatedImage.Index` and `ScrollList<T>.First` keep the number the map set and read it within the bound, where they
  stored the clamped number: `new ProgressBar { Value = 50f, Min = 0f, Max = 100f }` reads 50 where it read 1, and a
  bound widened later gives the asked value back where the clamped one stayed. A map that set a value past its bound
  and relied on it staying at the bound after the bound grew sets the value again.
- **A `Row`, `Column` or `Grid` whose `Width` or `Height` the map did not set now takes it from the frames in it.**
  Each read 0 and had no size; they are now the frames' widths, heights, `Gap`s and `Padding` (a grid: `Columns` cells
  across by its lines), and follow frames added, ended or resized. A frame anchored or filled to one of them, or
  centred on it, can move or grow where it sat on a container of no size; set the `Width` and `Height` the map means,
  which still win, to keep the old place.
- **`Map.LightEnvironment` and `Map.SoundEnvironment` are no longer nullable.** `LightEnvironment = LightEnvironment.Dungeon;`
  now compiles in a `Map` class (it was CS1061 on the nullable type). A map that assigned `null` (CS0037) leaves the
  line out, which keeps World Editor's value as before; one that read either as nullable (`LightEnvironment?`, `.HasValue`,
  `.Value`) reads the value itself: an unset `SoundEnvironment` reads `Default` and an unset `LightEnvironment` reads
  `LordaeronSummer`, while the build still keeps World Editor's for either.
- **A Channel class of the map that sets no `BaseOrderID` has an order of its own, so `OrderAt("channel", ...)` no longer reaches it.**
  Each such class used to share `"channel"`, so two Channel spells on one unit could not both be ordered from code (the
  order went to one of them). The build now gives each a different order string. A map that ordered a spell by `"channel"` orders it with
  `unit.OrderAt<T>(x, y)` (also `Order<T>()` and `OrderOn<T>(target)`), or sets `BaseOrderID = "channel"` on that class.
  Spell templates (`Wave`, `Dash`, `Leap`, `Blast`, `PulseChannel`, `Bolt`) are Channel classes, and so are affected. A class that
  already sets a `BaseOrderID` is unchanged.
- **A replaced hero's life and mana are set after its experience and items.** `Unit.Replace` set them first, so after the
  level-up a hero's share had drifted (0.55 for 0.50 at level 2, as `ReplaceUnitBJ` does) and an `Absolute` life was
  held to the level 1 most. A hero now ends at the state asked for: `Relative` keeps the share, `Absolute` the old
  numbers up to the new most. A map that set life and mana again after `Replace` to correct this can drop it; a map
  that relied on the drifted numbers reads different ones. A unit that is not a hero is unchanged.
- **`Terrain.Blight(Bounds)` and `Cleanse(Bounds)` change every 128 tile the rect touches.** A rect that covers no tile's
  centre (one under 128 wide on a tile corner, say) changed nothing in the game, and one of 128 there changed one tile of the four; it now changes the
  tiles it touches, so a map that used a small rect as a no-op, or one that counted on a rect changing only the tiles
  whose centre it covered, sees more ground blighted or cleansed. The round form is unchanged.

## 0.44.0

- **A map saved by World Editor 3.0 with a custom light switched on in the Light Editor builds with that light.** The
  light's models go to `SetDayNightModels` in place of the tileset's (the terrain light's first, the unit light's second;
  a light that is off, or names no model, keeps the tileset's); earlier builds lit such a map with the tileset's stock
  lights. To keep the stock lights, set the map class's `LightEnvironment` (the build then notes the models it replaces)
  or switch the custom light off in the editor. A switched-on light whose model file is missing from the map folder now
  stops the build: save the map in World Editor again.

## 0.43.1

- **A unit's first `unit.Scale` read in synced code gives the data's value on every machine.** On a machine in Classic
  graphics it was the classic value the game holds (a footman's 1.0) and stayed in Moonwell's own state, so it differed
  between machines; it is now the type's value in Moonwell's data (0.8), as `unit.Default.Scale` reads it, so
  `Scale *= 1.5` there draws 1.2 where it drew 1.5. Reforged machines and any map that sets a scale before reading it are
  unchanged. A map without `Moonwell.Objects` has no data of a type's scale: its unset scale reads 1 on every machine (a
  Reforged machine read the footman's 0.8), and the build warns. Inside `Local.For` the read is still the machine's own. In the simulation an unset scale was 1.0 and is now the
  type's declared one (`world.SetTypeValue(id, "usca", ...)`), 1.0 for a type with none, so a test that read an unset scale
  of a type with a declared one reads that.
- **A declared class's constructor runs the same times on .NET and in the game.** It runs once for the class when the
  map starts and once for each object made, and no read of a default runs it. On .NET a test, the simulation and the
  build's check used to run it once more for the first `StandardUnit.DefaultOf<T>()` of a class and once more for a
  simulation's first unit of a class, and in the game once more for the first `Unit.DefaultOf<T>()`, `unit.Default` or
  `TypeDefault` of a plain `Unit`, `Hero` or `Item`. A map whose constructor counts something (a static, a list it
  adds to, a print) reads a smaller count: expect `1 + units` for a class where a test asserted `2 + units`, or the
  game printed one extra line. MW0069 stands: the build's own run still bakes a static into the map.
- **A simulated melee hit reaches farther.** A swing's hit lands while the target stands within the attack range plus the
  range buffer plus both collision sizes (a footman's: 402; before, the range plus the buffer, 340), as the game's did.
  A map's simulation test that moves a melee unit's target 340 to 402 away during the swing, and expects no hit, now gets
  one.
- **Text widths are the game's to the sixty-fourth of a pixel, and some are a pixel or two different.** `Label.Measure`,
  `MeasureWidest`, `Overflow`, `LineCount` and a tooltip's `FitText` now use the game's pixel exactly (0.6 over
  `TextMetrics.ScreenHeight`, without 0.99974), a text height that lands on an exact half pixel size goes down or up as the game's own
  single-precision sum does, the last letter of a text takes its width to a sixty-fourth of a pixel, and the kerning of 349 pairs is
  the game's at 53 sizes from 6 to 66 pixels (0.43.0 had 225 pairs fitted at five). A text keeps its width within 0.03%, or moves by a
  whole pixel or two (on a tooltip line of 400 pixels at 1080, up to 2) where a kerned pair, a digit 1 or 7 or a size at which a pair did
  not kern before is in it: a test that pins a `Measure` width to a few thousandths, or a line that sat exactly at a wrap or an `Overflow`
  edge, can change. Pin with a margin of a pixel, or recompute the pin.

## 0.43.0

- **Declared values are on `Default`.** A class of `Moonwell.Objects` no longer has its fields as members. Its
  constructor sets them on `Default` (`Default.Name = "Champion"`, `Default.MaxLife += 200`,
  `Default.Abilities.Add<Smite>()`, `Default.Set("Htb1", 2, 250f)`, `Default.Describe(...)`), and code reads them there
  (`Default.Damage[cast.Level]`, `unit.Default.GoldCost`). A member of a unit, hero, item or destructable is always the
  object's live value, in a constructor too. What a map sees, and the line that fixes it:
  - CS0103 on a field's bare name (`GoldCost = 100;`, `Damage[cast.Level]`, `Set(...)`, `Describe(...)`,
    `Abilities.Add<T>()`), in a constructor or anywhere in a declared class: write `Default.GoldCost = 100;`.
  - MW0012 on `MaxLife`, `MaxMana`, `Mana`, `Level`, `Scale`, `FlyHeight`, `Name`, `Icon`, `Strength`, `Agility`,
    `Intelligence` and `Charges` without `Default.` in a constructor: they were the declared value there and are the
    object's own now; write `Default.MaxLife`. A hero's `Level = 5` is `Default.Set("ulev", 5)`.
  - CS0200 on a unit's `Level` or `Icon` set (`Level = 3`, `unit.Level = 3`): `Default.Level = 3` in the class's
    constructor. The game has no setter for either, and a destructable's `Name` has none now either: its class sets
    `Default.Name`.
  - CS0307 on `Unit.Default<T>()`, `Hero.Default<T>()`, `Item.Default<T>()` (`Widget.Default<T>()` is gone):
    `Unit.DefaultOf<T>()`; where it is read for a field the live object has not, `StandardUnit.DefaultOf<T>()`
    (`StandardHero`, `StandardItem`).
  - CS1061 and CS1503 where a default was used as a unit: `unit.Default` is a `UnitDefault` (`HeroDefault`,
    `ItemDefault`), values only, and on a standard class its `Fields`; it has no `Damage(...)`. Two reads of a class's
    default are equal (`==`, `Equals`, a dictionary key), so a comparison needs no change.
  - CS1061 on `unit.GoldCost` of a `StandardUnit`: `unit.Default.GoldCost`. A setup helper that took the object
    (`Look(StandardUnit unit)`) takes its fields (`Look(StandardUnit.Fields fields)`) and is called with `Default`.
  - `[BeyondLimits(nameof(GoldCost))]` is `[BeyondLimits(nameof(Fields.GoldCost))]`.
  - MW0054 now means a set on a default outside a declared class's constructor (`unit.Default.MaxLife = 5` in an event,
    a `Default.Damage = ...` in `OnCast`). It was every set on a default object. A `#pragma warning disable MW0054` of
    the old meaning has nothing left to hide.

  `moonwell migrate objects` lists these changes in a map project and `--write` makes them, whether the project has the
  new packages yet or not; what it cannot change it lists, with what to do ([Migrating from
  0.42.0](guide/objects.md#migrating-from-0420)). Unchanged: `Levels(...)`, `PerLevel(...)` and `Components` stay members, the
  constructor still runs in the build and for each unit, and the build writes the same object files. An ability, buff,
  upgrade, destructable and doodad class has a `Default` of its own now (`Default.Damage` in `OnCast`).
- **`Label.Measure` and wrapping follow the game's own drawing.** Since 0.42.0 the built-in widths were a table of one
  width per letter. They are now the game's rule: the text height is a whole number of the player's screen pixels (`0.6`
  over the window's height, `TextMetrics.ScreenHeight`, 1080 unless a map sets it), each letter advances by the font's
  width rounded up to a whole pixel, with the game's kerning, so a text's width differs from the old table's by a few
  percent, a kerned pair such as `AV` or `To` is narrower, and a width depends on the window height (a text measured for
  1080 is up to 6% off on another, by the model). A text measured or wrapped at a width close to a line's width can now
  wrap at another word, a line that starts with spaces breaks at them, and a test that pins a measured width, a line
  count or a clipped text changes to the new number. What `Label` cuts and fits itself (`Overflow` Clip and Scroll,
  `LineCount`, a tooltip's `FitText`) uses the new `Label.MeasureWidest`, the widest over the common window heights, so
  a cut text may be a line longer than `Measure`'s on 1080. A font given to `TextMetrics.Register` keeps its widths, as
  advances, with no kerning, no rounding and no window.
- **A simulated attack lands a damage point after the swing, and an arrow flies.** A swing dealt its damage in the step
  the attacked event came in; the game's lands it a damage point later for a melee unit (a footman's 0.50 s) and, for a
  ranged one, when the missile arrives (an archer's 0.72 s, then the way less its launch over 900 a second: 1.00 s at
  300 away). A simulation now plays a unit type by its object data's damage point, weapon type, missile speed and launch
  Y, and `UnitNumbers` has `AttackDamagePoint`, `AttackMissileSpeed`, `AttackLaunchY` and `AttackRangeBuffer` for
  numbers a test gives. There is no switch for the whole simulation. For a map's own simulation tests this changes: a
  hit lands later by the damage point or the flight, so a test that waits a fixed time for it may find none yet, and a
  count of hits over a fixed time may be one less; a unit that dies, is removed, is paused or is given another order (a
  stop, a move, an attack again) before its damage point deals no hit; a target that is hidden, loaded, dead or
  invulnerable before the hit takes none; an arrow in the air lands whatever its archer is then given, with the archer
  as the killer even if it died. To wait for a hit, run until its effect shows (`sim.RunUntil(() => target.Life <
  before, 3.0f)`) or the reaction hears it (`OnDamaged`), rather than a number of steps after the swing (`OnAttacking`).
  A type given numbers with `AttackDamagePoint` left at 0 (the default) lands its hit in the swing's own step as before,
  with no flight.
- **MW0015 and MW0037 are gone.** The compiler refuses what each refused: a unit's `Level` has no setter, and
  `Unit.DefaultOf<T>()` takes only a unit class. A `#pragma warning disable` of them can be deleted. The build's own
  check of the built assembly for a `Level` set outside a constructor is gone with MW0015.
- **`SharedFieldAttribute` is deleted,** and the `protected virtual DeclaredValue<T>` and `Declare` of `Unit`, `Item`
  and `Destructable` with it. Only the generated classes used them; a map that named either of them stops compiling, and
  has nothing to put in their place.
- **`moonwell resize` opens the old ground's border.** A ground made larger put the old ground's border inside the new
  playable area. Resize cleared only the corners' first border mark there and set the cells open without looking at the
  terrain; the second boundary mark of a corner stayed, and so did the border where the terrain made it a cliff or
  water. Now both marks are cleared and the cells opened where the old border lies inside the new playable area and the
  terrain there is plain land; a cliff, a ramp and water stay blocked, blight is opened for walking and stays
  unbuildable, and the report counts what was opened and what was left. The old border's pathing cells are no longer all
  set open: a tile that is not plain land keeps its blocked cells. To keep the old border whole where it lies inside the
  new ground (its marks and its cells, which the earlier version did not do either), run the command with
  `--keep-border`. A map resized with an earlier version keeps what that wrote; resize its earlier files again, or open
  the ring in World Editor.
- **`moonwell resize` leaves a boundary inside the old playable area alone.** 0.42.0 cleared the corner's first border
  mark on every corner outside the new margins, also a boundary the mapper painted inside the playable area; now only
  the old ground's own margins lose their marks, and a painted boundary (either mark) stays, as its pathing cells do.

## 0.42.0

- **MW0071 is gone.** A `for` loop bounded by a collection's `Count` whose body changes that collection's size is now written as a `while` by the compiler, so it runs in the game as it does in a test, and a `#pragma warning disable MW0071` can be deleted. A change through an alias, through another method or through `?.` is still not seen: write a `while` there.
- **Text wrap:** `Label.Measure(text, maxWidth)`, `LineCount`, `Overflow` (`Clip` and `Scroll`) and `FitText` wrap as the
  game does at spaces. A text that ends in spaces past the width gets its extra line again, as in the game (0.41.0 left
  it off): `"aaaaa "` in the width of `"aaaaa"` is two lines. A space that passes the width where the line has no earlier
  space starts a new line, also in the middle of a text (`"aaaaa aaaaa"` in the width of one word is three lines, the
  second a space and the first letters), and the spaces after a break at a space are left off the next line, so
  `"aaaaa  "` in the width of `"aaaaa "` is one line. A width made exactly as wide as a word now breaks before the
  space after it: give a label or tooltip that wraps a space of room, and update a test that reads a line count or a
  clipped text at such a width.
- A raw `Set(id, "text")` on a choice field is no longer refused when the constructor runs, with "holds X, not
  string". It is accepted there and the build refuses a text that is none of the choice's values, naming the field. A
  test of the map's own that expected that `ArgumentException` from the constructor now gets it from the build. A
  number or another enum given to a choice is refused at the constructor as before.

## 0.41.0

- **Build error:** **MW0071** is a new error. A `for` loop bounded by a collection's `Count` or `Length` whose body
  changes that collection's size (`Add`, `RemoveAt`, `Clear`, `Enqueue` and the like) is refused, because the game's
  Lua reads the bound once, before the first pass, where .NET reads it on every pass. Write a `while` that reads the
  count on each pass, or loop over a copy (`list.ToList()`); `#pragma warning disable MW0071` around one loop turns it
  off there. A call directly before `break`, `return` or `throw` is not reported.
- A component added during the game's start is now started in the same start.
- `unit.Apply(buff)` with a buff object that is on another unit is refused and reported.
- `player.Select(unit)` on a dead, hidden or Locust unit no longer clears the selection.
- `SaveGame.Typed` starts over on a part 1 with other letters, refuses a later part with other letters, and refuses
  parts that do not join to one code.
- `SummonedUnitType.Set<T>()` with no level sets every level again, as before 0.31.0, whether `LevelCount` is put
  before or after it. The per-level form `SummonedUnitType[2].Set<T>()` still works.
- `Grid2D.Empty(bounds)` always covers its bounds: a thin strip gets its own cell, and a very thin area gives one cell
  where it threw.
- A `StatusBar` on a dead unit's mana or a dead hero's experience reads 0.
- `moonwell new --namespace` refuses a reserved C# keyword, and an option that needs a value refuses another option as
  that value.
- In a simulation:
  - Hidden and loaded units no longer fight.
  - A walking unit takes a new move speed at once.
  - A player file is found in any letter case and holds what was written last.
  - `ReadAs` through `Ahea` gives null.

## 0.38.0

- `char.IsDigit`, `IsNumber`, `IsPunctuation`, `IsSymbol` and `GetNumericValue` follow .NET's data for chars from 128
  up. Until now they were Latin-1 lists and false from 256 up. This adds about 5.6 KB to every script.

## 0.37.0

- **MW0070** is a new error: an object class's constructor (a unit, ability, upgrade and so on) that reaches the game
  through Moonwell. The build already refused this; the analyzer now names it in the editor. A setup call Moonwell
  marks `[BuildSafe]` is allowed.
- The build runs each object class's constructor in Lua. A constructor that runs in .NET but stops in Lua (a library
  call the compiler gets wrong, say) now fails the build at its C# line, where it used to stop the map in the game.
- `char.IsLetter`, `IsUpper`, `IsLower`, `ToUpper` and `ToLower` of a char from 128 up follow .NET's data:
  `IsLetter` of é is true and a final sigma has its capital. This adds about 9 KB to every script.

## 0.36.0

- A map class that sets neither `DataSet` nor `DataVersion` now keeps the ones World Editor saved in the map, where the
  build used to write its own defaults. Set them in the map class to choose.

## 0.35.0

- A map's `HudRace` is now always written, `Selectable` unless set. A map whose class sets none, and whose World Editor
  HUD race is another, gets the selectable HUD; set `HudRace` to keep the old one.

## 0.34.0

- A map's `SaveFolder` may now hold hyphens and underscores, which it used to drop. A map whose `SaveFolder` holds one
  writes its player files in another folder than before; set `SaveFolder` to the old spelling (letters and digits
  only) to keep players' saves. A folder taken from the map's name is unchanged.
- `PlayerFile.ReadAs` and `ReadPieces` through an ability that keeps one tooltip for every level (a standard `Ahea`)
  returned the first piece again and again. Such a read now gives null, and a development build says why. The ability
  must keep a tooltip per level (`AHbz` does).
- **MW0069** comes back, narrowed: it refuses a static that declared classes' constructors both write and read, as its
  value baked into the map then depends on the build's order. A static only written in a constructor is fine.
- `Unit.Replace` hides the old unit before it makes the new one, as `ReplaceUnitBJ` does, so the new unit stands in
  the old one's place.

## 0.33.0

- A type's base set with `SetBase(typeId, value)` or `SetBases` now follows the unit's type. A unit that morphs or is
  upgraded into another type takes the new type's row, worked out again, put in the game for a game stat and
  announced to `OnStatChanged`, within a quarter of a second of the game's change. A unit's own base still outranks
  its type's.
- A nested type's method named like an outer type's no longer hides it: `owner.Accepts(unit)` in the nested type ran
  the nested type's own `Accepts`.

## 0.32.0

- An Ankh of Reincarnation's revive now runs `Hero.OnRevived`, `UnitComponent.OnRevived` and
  `MapComponent.OnHeroRevived`: the game fires no revive event for it, so Moonwell watches a hero that used one until
  it is alive again (up to 12 s). A map's handlers run where they did not before.
- `moonwell build`, `run`, `watch`, `clean`, `objects` and `import --terrain` pass the command on to the Moonwell
  version the map is pinned to, from a local tool manifest or a side-by-side install, or name the command that
  installs it.

## 0.31.0

- **Build error:** every per-level object reference of an ability (43 properties, such as
  `SummonWaterElemental.SummonedUnitType`) is now `Levels<ObjectRef<T>>`. Write `SummonedUnitType[2].Set<Voidwalker>()`
  per level where a map wrote `SummonedUnitType.Set<Voidwalker>()`. (0.41.0 sets every level again for the form with no
  level.)
- Timers due in the same millisecond run in the order they were started, a periodic timer keeping the place of its
  start, as the game does. A periodic timer is moved on to its next run just before its action runs, so `Remaining`
  inside it is the interval, and its next run is `start + n × interval`, with no drift.
- `Game.Time` inside a timer's run is never less than the time the timer was due.
- Undefend (852056) reaches `OnUnitOrdered` when the unit stays (alive, not paused, not in a transport), such as when
  a player ends Defend.
- `CanCast` reads false for an ability the map disabled with `Disable`.
- `[BeyondLimits]` also lifts a negative on a field the game never lets go below 0 (a duration of -1).
- `MW0004` no longer refuses a `HashSet` or `Dictionary` passed as a collection interface to a map method that only
  calls `Contains`, `Count`, `Add`, `Remove`, `Clear` or `IsReadOnly`.
- In a simulation: `Run` adds up exactly (27 × `Run(0.25f)` equals `Run(6.75f)`); `player.Select` raises the selection
  reactions 0.1 s later, as the game does; using a simulation after a later `Simulation.Start` throws; `IsStructure`
  on a unit of a type with no class, standard object or numbers throws naming the id.

## 0.30.0

- Default `TimerWindow` colours stay unset until the map specifies them. `TimerWindow.Open` no longer overwrites
  them with `Color.White`.
- `Unit.Apply<T>` calls `AddComponent` directly.
- `MW0004` also checks `Dictionary.Keys` and `Dictionary.Values` and names `OrderedMap` as the ordered replacement.
- `WeaponSound.None` writes `"Nothing"` instead of an empty string.
- `Cast.Finish` clears `Caster.ActiveCast` and `Caster.Starting`.
- The debug commands `-debug`, `-step`, `-speed` and `-stats` step aside when the map registers those commands with
  `ChatCommand`.

## 0.29.0

Some tests of a map may give different results.

- A timer window's `Handle` changes when the window at the right end of the row goes, as it is made anew.
- `Item.Place`, `Item.Carry` and `Unit.Unequip` no longer ask the game `IsItemEquipped` or `IsItemInBag` for an item a
  dying unit is dropping. In a simulation those two calls throw for such an item, as the game crashes there.
- The stats package scales a worn or bagged item's ability once. It read a 6 s cooldown as 3.6 instead of 4.8 before.
- In a simulation:
  - `Queue`, `QueueAt` and `QueueOn` are false, with nothing queued and no event, for the order id 0, a paused or dead
    unit, a spell's order to a played unit that has no ability for it, and a spell the unit has on cooldown or lacks
    the mana for.
  - A consumable in the bag keeps its ability instances (`FakeWorld.ConsumableTypes`), a worn item has its ability
    instance, and `DropItem` drops a bagged item too.

## 0.28.0

Some code that built on 0.27.0 may stop building, and some calls give different results.

- **Build error:** a custom ability under a standard id that the map's data set leaves out fails the build when the
  game reads one of its data slots by other fields than its base's. The message names the slot, the fields and a free
  id. Give the ability an id of its own.
- **MW0067** also reports a static method given as a delegate (`Register(Spawner.Begin)`) when its class has a static
  field or a static constructor that calls `ObjectTypes.IdOf<T>()`.
- A map that sets `Commands.Build.Art` or `Commands.BuildHuman.Art` gets a build warning. The game keeps its own build
  pictures there, while Move and Cancel take the map's.
- The build no longer writes a value only because the base tables read it differently by graphics mode when the map's
  balance set reads it alike (the Ice Troll's missile art). 0.27.0 wrote it.
- `TimerWindow.Handle` is null while the window is hidden. Hiding a window with `Visible = false` now ends the game's
  window, and showing it again makes a new one at the left end of the row.
- The stats package scales an item's ability only while the item is carried. While a unit carries an item that gives
  an ability, `ability.LiveCooldown`, `LiveManaCost` and `LiveRange` read and set the instance of the item carried
  last.
- `unit.MoveSpeed` reads the game's speed, with the part Moonwell's `Stats` put on, and reads 0 once the unit is gone.
  Setting it calls `SetUnitMoveSpeed`.
- A queued order from code goes in front, and the order the unit was on comes back after it. Of orders queued one
  after another, the last runs first.
- A map that names `GoldSpent` or `LumberSpent` now also has the game tell every unit order, not only point orders.
- `unit.Explodes` changes only the death of a unit that leaves a corpse.
- `Text.ToReal` reads long numbers as the game's `S2R` does.
- `unit.LastOrder` is no longer null in a simulation whose map's code never read it.
- A unit's melee and ranged kinds come from the union of its enabled attacks: a Gargoyle is both.

## 0.27.0

Some code that built on 0.26.0 may stop building, and some calls give different results.

- **Build error:** `ItemBlueDrakeSummon` and `ItemBlueDragonspawnOverseerSummon` are now `ItemRedDrakeSummon` (`AIfd`)
  and `ItemFurbolgSummon` (`AIff`). Code that names the old classes stops building.
- **Build error:** an ability based on Item Dark Commander's Aura (`ADCa`) that sets `Cac1` (`AttackDamageIncrease`)
  fails the build, as the game ignores that field there. Base the class on Command Aura (`ACac`).
- **Build error:** a class that puts a field the game's metadata lacks on its kind (`Fields.Put("Oac1", ...)`) fails
  with an error naming the field and the class. On the command card: a `Column` without a `Row` or the other way
  round, a place off the card, a button the game's file has no section for, and different art on the four cancel
  buttons.
- **MW0068** (a warning): code that sets `Enabled` on `GameMenu.Return` to anything but the constant `true`. Use
  `Visible = false`, which keeps Esc.
- **MW0067** no longer follows a method given as a delegate (`Changed = Refresh`). A call is still followed.
- Inside `Local.For`, `Frame.SetEnabledFor` and setting a `Menu` button are MW0001.
- `CommandOptions.Exact` matches the name in any case, as the game's chat event does. In 0.26.0 it matched the case
  typed. `ChatCommand.Name` is lower case for every command.
- A route may take other cells of the same cost than in 0.26.0, so it can turn at other points.
- The build writes a class's value when the game reads the standard object differently from its base's, not only when
  it differs from the base tables.
- An imported map's `lua/old_map.lua` starts with `---@bindings explicit` and carries `---@binding` only on the start
  functions and the `gg_dest_` destructable globals. Put `---@binding` above any other function that C# should call.
  Run `moonwell import` again on a map to get this; a map already imported keeps its `old_map.lua`.
- A build reports every wrong row of a looks or models table's copy step in one list, and a mistake in a `data` file
  names its column as well as its line.
- In a simulation: a unit's `Explodes`, a by-id order and `Kill(true)` are recorded by the test world;
  `sim.Click(frame, player)` throws for a frame turned off for that player; `Text.ToReal` and `Text.ToInt` follow what
  the game was seen to do; a shop sells to the first-made unit with an inventory; a hired unit takes its food at once
  and a hire past the cap is refused; a second `Unit.Expire` no longer restarts the time.
- `Game.PauseOnResult = false` does not keep a single-player game running behind the person's own victory or defeat
  box. Show the map's own result and then call `Win`.

## 0.26.0

Some code that built on 0.25.0 may stop building, and some calls give different results.

- **MW0005** also reports a read of a member of .NET or a library whose own type is `long`, `ulong`, `uint`, `double`
  or `decimal`: `Math.Sin(x)`, `Math.PI`, `long.Parse(s)`. The message names the member that gives the same in a type
  the game carries (`MathF.Sin`, `int.Parse`, `float.MaxValue`).
- **MW0067** is new: `ObjectTypes.IdOf<T>()` in a static field, property or static constructor that runs while the
  game makes the map. The game threw, and the map never started with no error shown.
- Inside `Local.For`, members of Spells, Procgen, Json, Pathing and Objects are refused unless marked as safe on one
  machine. Reading `unit.Default` or `item.Default` checks the constructors of the map's classes the object may be.
- The build stops for a loading screen picture that is missing, too small, not a PNG, JPG or DDS, or a DDS the game
  doesn't show, and for a camera edge that is not a whole number of tiles from the ground's edge.
- **MW0066** is gone. **MW0044** keeps only its checks of namespaces, types in no namespace and Moonwell's own names.
  **MW0063** keeps one form: a generic type's private static member named through other type arguments than its own.
  Make the member internal.
- An ability that leaves a unit and comes back starts from its object data's cooldown, mana cost and range, times the
  unit's ability stats. `LiveCooldown`, `LiveManaCost` and `LiveRange` set before the removal no longer come back.
  Set them again after the return, in `OnLearned` or after `AddAbility`.
- `Player.Win` and `Player.Lose` now take a computer that the map seats in an empty slot.
- A powerup starts no carry and runs no `OnEquipped`. `Item.Carry` gives an ended scope for it, and `Item.Place` reads
  `Ground`.
- A frame's walk over a scope's children no longer visits a child added during that walk.
- A `null` for a required Moonwell object, game handle, `string` or callback in a map's own Lua library throws an
  `ArgumentNullException` that names the function. A rebuilt binding gives `= null` to an optional parameter only
  when every parameter after it is optional.
- A JSON data file's mistakes are named at their line, and one build names every missing `Of` folder and every file
  the copy refuses. A map imported with `moonwell import` gets one warning that counts the objects its object files
  keep. Run `moonwell import` again on a map to get the import fixes; a map already imported keeps its `old_map.lua`.
- `Moonwell.CSharpLua` 2.0.4-moonwell.35 and `CoreSystem` 2.0.3-moonwell.18: `float.Parse`, `double.Parse`,
  `TryParse` and `Convert` keep the sign of a negative zero; a char from 256 up joined to text is its UTF-8; an enum or
  char cast to `object` and joined to text shows its name or letter; an invalid `StringComparison` throws
  `ArgumentException`; `Trim`, `Split` and `IsNullOrWhiteSpace` take U+0085 and U+00A0 as white space.
- In a simulation:
  - `Simulation.Start(map)` seats every slot the map doesn't list as the game has it: slots 0 to 23 are `Empty` with
    `Controller.None`, and slots 24 to 27 are `Playing` with `Controller.Creep`. They read `Controller.User` before.
  - `World.Chat` throws `ExpectationFailed` for a slot no person plays. Seat the slot with `SetSlot`.
  - `player.MaxAllowed` reads a negative limit back as `Player.NoLimit` (`int.MaxValue`), as the game does.
  - `Simulation.Start<TMap>()` makes the map before its classes are registered, so `ObjectTypes.IdOf<T>()` in a static
    field throws in a test too.
  - Each `Simulation.Start` clears the links, readers and bases of every stat made so far, the map's own too. An AI
    `Choice` kept in a static field reads `Current` as null in a new game.
  - A project that linked the checkout's fake frame files into an assembly named `Moonwell.Testing` has two copies of
    `FakeFramesWorld` now. Remove its own and use `sim.Frames`.

## 0.25.0

Some code that built on 0.24.0 may stop building, and some calls give different results. The guide's table "The
analyzer's rules" shows a rejected line and what to write instead for every rule.

- New errors: **MW0060** (a struct's field or auto-property given a value where it's declared, or a struct
  constructor without parameters), **MW0061** (a constant `char` from 0x80 up), **MW0062** (a block comment that the
  compiler would write into the script as Lua), **MW0063**, **MW0064**, **MW0065** and **MW0066**.
- **MW0028** now covers almost every way an enum or `char` can become an `object`. **MW0030** also covers
  `char.ConvertFromUtf32`, `Enum.ToObject`, the generic `Enum.IsDefined(value)` and `Enum.GetName(value)`.
- Inside `Local.For`, making a brain, an `IconSlot`, a `SlotGrid` or a `Stat` is refused, and so are Kit members not
  marked as safe there. A delegate given to `Stat.Formula` must follow the same rules as code inside `Local.For`.
- Comparing or sorting strings without `Ordinal` now gives `a, A, b, B`. It gave `A, B, a, b` before.
- `Split(',', ';')` and longer lists of chars split at every char, not only the first. `LastIndexOf` finds overlapping
  matches. `Replace` throws if the old text is empty. `string.Join` keeps null items.
- `Type.Name` is a nested type's short name. An int's `<<` takes its count mod 32. Named arguments run in the order
  they're written.
- Raised ground: each corner moves by its amount, rounded to the nearest quarter. At most 500 changes are sent to the
  game at once, then 5,000 per second of game time, so the game's ground catches up after `Height` is right.
  `Terrain.CratersWaiting` says how many changes are waiting. In `ITerrainWorld`, `RaiseCorner` and `SetRightCorner`
  replace `Crater` and `StopCrater`.
- Only a map whose code reads `GoldSpent` or `LumberSpent` listens for spending. Reads the build can't see, such as
  reads in hand-written Lua, throw an error that says why.
- In a simulation, each `Simulation.Start` resets the ready-made stats and `StatsSystem.ShowTexts`. Set up
  ready-made stats in the map's start code. `Stat.Named` looks for a ready-made stat first.
- 12 more core library files are left out of a script that uses none of them. A type name that a map builds from
  pieces at run time isn't seen.

## 0.24.0

- A route ends at the reachable spot nearest the target, however far away it is. `Reaches` is still false.
- Lane walkers, route followers, pull-backs and squad marches go by the nearest stretch of a route, so a unit that had
  passed halfway to a corner no longer skips it.
- After a letterbox cinematic, frames over the minimap appear about half a second later. Use `Screen.Add` or
  `Screen.AddOver` for a frame that must show right away.
- A minimap scaled in its own place is now drawn, growing up and right from its bottom left corner.
- Talent windows are bigger by default.
- `TreeExtensions` is gone: `destructable.IsTree()` compiles as before, but `TreeExtensions.IsTree(d)` doesn't.
- `unit.CurrentOrder` and `order.Name` read the building's id (such as `"hhou"`) while a worker goes to build it. They
  read `""` before.
- An existing `unpacked` folder in a map's `assets/` is no longer packed into the map.

## 0.23.0

- A save is encrypted with ChaCha20 and carries an 8-byte HMAC-SHA256 check under the map's `SaveKey`, the player's
  name and the save's id. Saves from before 0.23 still load, and saving again writes the new form. A chat code now
  holds 67 bytes of save (70 before).
- A map that encrypts a player file needs a `SaveKey`, and the build keeps its fingerprint in `moonwell-saves.txt`.
- `moonwell run` and `watch --run` refuse a map path over 173 characters, which the game never loads.

## 0.22.0

- **Build error or warning:** `IconSlot.Grid` is null for a lone slot. Code that reads it on any slot should check. A
  map brain with its own member named `Log` now hides `UnitBrain.Log`, with warning CS0108.
- A fighter no longer meets Neutral Passive's units unless its `Fights` says so. Its `Fights` filter starts as
  `unit => unit.Owner != Player.NeutralPassive`; set it to null to fight every unit.
- The game rules (MW0004 and the rest) stay silent in a test project.

## 0.21.6

- `transport.Load(unit)` called for several units in one instant boarded only one. `Load` now orders the unit to
  board the transport, so every unit asked for goes in, a zeppelin fetching them one after another and a burrow taking
  them as they arrive.

## 0.21.5

- Natives are called through `_G` (`_G.Cos(x)`). **MW0053** and MW0044's check of native names are gone, so a
  suppression of either does nothing.
- The debug mode's `-kill`, `-heal` and `-god` act on the units you have selected when no unit is Ctrl + clicked.
- A unit's held text is hidden while the unit is inside a transport.

## 0.21.0

- **MW0052** refuses a saved enum wider than an int (`long`, `ulong`, `uint`), which was written as an int and could
  come back wrong.

## 0.20.5

- `Destructable.Named` gives null for a destructable that was removed, where it could give a neighbour of its type.
  A map that uses `Destructable.Named` or `Placed.Destructables` makes one pass over its destructables when the game
  starts.

## 0.20.1

- The map folder is `map.w3x`, and the build takes the map from `map` when there is no `map.w3x`. World Editor saves
  in place only into `map.w3x`. `moonwell new`, the template and `moonwell import` make `map.w3x`.
- A map saved inside the map folder stops the build, which names the folder.

## 0.15.0

- Plans of one seed meet at their edges. Ground now follows the world, an area's ground depends on where it is, and
  heights stay between `Lowest` and `Highest`. The same seed gives other ground than in 0.13.

## 0.7.1

- `Music.Play` plays a list one file at a time on Moonwell's clock, in order from the first (or shuffled once), and
  loops. It played the list through the game's own playlist before.

## 0.6.1

- **MW0053:** a native used as a method group (`xs.Select(Natives.Cos)`) is an error. Write a lambda:
  `x => Natives.Cos(x)`. (0.21.5 lifts this.)
- **MW0054:** setting a field on a default object (`unit.Default.MaxLife = 5`) is an error.
- Frames refuse and report misuse: adding a frame twice, `Attach` or `Fill` to an ended frame, a `Fill` loop,
  `MaxLength = 0` once the game has a limit, and `Child` on an ended part.
- A component added while its actor ends is ended at once.
- A weapon sound of `None` is allowed, and written as an empty value.

## 0.6.0

- The multiplayer analyzer sees more. Code it missed before may now be error MW0001, MW0002, MW0039, MW0040 or
  MW0048. Each error says what to change.
- An item's carry lasts through a slot move: a drop the player makes ends the carry a moment later, if the unit has
  let go of the item by then.
- A watcher added to a player during a key or mouse event hears from the next event.
- A grid's `Columns`, `CellWidth`, `CellHeight`, `Gap` and `Padding` set after its frames were added now lay them out.
- A `Share` read runs as one machine's code, as `Local.For` does.
- A nullable number's arithmetic compared with `null` and `&&` and `||` mixed with comparisons now give .NET's answer.
- A failed map build keeps the old map; it deleted it before writing the new one.

## 0.5.0

Change all of Moonwell's packages and the `moonwell` tool to 0.5.0 together, then fix what the compiler reports.

- **Renamed maths names:** `AngleTo` is `AngleToPoint` (on units, items, destructables and `Vector2`),
  `Maths.AngleBetween` is `Maths.AngleToPoint`, `new Bounds(a, b)` is `Bounds.FromCorners(a, b)` (or
  `Bounds.FromSize`), and `Expanded` is `Grown`.
- **Renamed object data:** `Attack2DamageBase` is `Attack2Damage`, `Attack2DamageNumberOfDice` is `Attack2DamageDice`,
  `Attack2DamageSidesPerDie` is `Attack2DamageSides`, `Attack2CooldownTime` is `Attack2Cooldown` and
  `Attack2AttackType` is `Attack2Type`. 63 enum members that were game codes take World Editor's name, such as
  `WeaponType.Msplash` to `MissileSplash`, `AttributeType.STR` to `Strength` and `UnitClass.Peon` to `Worker`.
  `CombatSound` is gone: a unit's weapon sound fields hold `WeaponSound`. A destructable's `HitPoints` is `MaxLife`.
- **Closed to a map:** the world interfaces, `GameEvent` and `PlayerState` are internal. Build-only members
  (`ObjectTypes`, each package's `Install`, `Declare`, `DeclaredValue`) are error MW0045 outside the build's code.
  `new` of a unit, item, destructable, ability, doodad or upgrade class is error MW0046: use `Unit.Create<T>`,
  `Item.Create<T>` and the like. `new Game()` no longer compiles. `Scoped`, `Scope`, `Actor`, `Widget` and
  `MapComponent` can't be inherited directly: a scope the map ends itself is a `GameComponent`.
- **New rules:** MW0047 (calling a reaction, such as `unit.OnDeath()`, except `base.OnX(...)`), MW0048 (changing
  inside `Local.For` what every machine shares; mark a field that is one machine's own `[MachineLocal]`), MW0049, MW0009
  for a part of a number list that is no number, and MW0025 for a ref reassignment. MW0030 rejects `DateTime`,
  `DateTimeOffset` and `TimeSpan`: use `RealTime`.
- An object class is declared in the map's own project. One in a library project now fails the build. An abstract base
  in a library still works.
- A script Lua won't load stops the build, with the C# file and line.
- The build reads `common.j` and `Blizzard.j` from the game's install. If the game isn't in
  `C:\Program Files (x86)\Warcraft III`, set `MOONWELL_WAR3` to its folder.
- While a unit holds an item, its `X` and `Y` are the unit's. An item belongs to whoever carries it. A unit with no
  weapon sound reads `WeaponSound.None` (it read 0, which was `AxeMediumChop`).
- The compiler's fixes change what some code does: an `int`'s `>>` keeps its sign, a struct set field by field in a
  nested block or a `switch` section keeps its values, and an initializer's values convert to their member's type.
- A buff class's own member named `Strength` now hides `Buff.Strength` (warning CS0108): rename it.

## 0.4.1

- **MW0044** is new: a name the game's Lua takes for another. It rejects a namespace's first name, or a type in no
  namespace, named like a global of the game's (`namespace Rect`); a type with the full name of one of Moonwell's; and
  a native called where a method, local, parameter or local function has its name.
- **MW0036** follows a map's own interface.
- A type's name in a pattern (`case Box when x:`, `Box =>`) checks the type. It was an equality with the class, which
  is never true, so the code behind it did not run. It runs now.
- Several values in one `using` are disposed last first, as C# does. MW0034 is gone.
- `Unit.Damage` gives null for a dead or removed target.
- `Spare` and the lethal check read the life as it is now.
- A package used only from a library project of the map is now installed, so its reactions run.

## 0.4.0

Change all of Moonwell's packages and the `moonwell` tool to 0.4.0 together, then fix what the compiler reports.

| In 0.3.3 | In 0.4.0 |
|---|---|
| `Timer.After(2f, Puff)` in a class | `After(2f, Puff)`, the class's own |
| `Timer.Every(0.5f, Pulse, owner: cast)` | `cast.Every(0.5f, Pulse)` |
| `Timer.After(30f, Respawn)` in a unit's own `OnDeath` | `Game.Instance.After(30f, Respawn)` |
| `Game.Instance.Run(...)` in an area's reaction | `Game.Instance.After(...)` |
| `unit.Player` | `unit.Owner` |
| `Unit.Create<T>(player, x, y)` | `Unit.Create<T>(owner, x, y, scope)` |
| `caster.Fire(missile, target)` | `caster.Fire(missile, target, scope)` |
| `unit.Interact(aura)` | `unit.Interact(aura, scope)` |

- `Owner` is `Scope`, `Owned` is `Scoped`, its `Owner` is `Parent`, and `OwnedCount` is `ChildCount`. `Owner.Current`
  and `Owner.Run` are gone. `Item.Create`, `Gizmo.Create`, `Missile.Create`, `Wall.Create` and `Fire` take a required
  scope.
- The compiler may not report one change: in 0.3.3, `Owner` on a unit, item or gizmo was the scope it was in, and is
  now the player it belongs to. A line such as `unit.Owner.End()` may still compile; write `Parent`.
- **MW0043:** a player where a scope goes is an error. Write `Game.Instance`, or pass the player as the owner.
- A comma in a map's own buff's extended tooltip fails the build. Write `‚` (U+201A) for a comma.

## 0.3.3

- A comma is no longer allowed in an id (MW0014 and the build).
- A suggested id starts at `000`, as World Editor's do. When a class has no `[ObjectId]`, the build used to suggest
  from `001`.

## 0.3.0

- Damage reactions are renamed: `IDamageTarget.OnLethal` is `OnDying`; the map-wide `IDamageWatch` reactions are
  `OnUnitTaking` (was `OnBeforeArmor`), `OnUnitTaken` (was `OnAfterArmor`), `OnUnitDying` (was `OnLethal`),
  `OnUnitHurt` (was `OnLanded`) and `OnUnitBurst` (was `OnBurst`).
- What an ability's `OnCast` starts belongs to the ability. What a unit's own `OnDeath` starts belongs to the game.
- A buff refreshed by a second apply takes the new buff's duration.
- An illusion is a plain `Unit`, not its hero's class: it gets no starting components and no `OnCreated`.
- Adding a component to a second actor, applying a buff that is already on its unit, adopting something by a second
  owner and `Timer.Every` of 0 or less are refused and reported in every build.
- MW0017 to MW0042 reject more C# at build time, with its line.
- Moonwell's packages and the `moonwell` tool must be the same version.

## 0.2.5

- The Lua your map compiles to is different: whole-number floats are written with a point (4.0) and integers stay
  integers. Rebuild the map. **MW0007** and **MW0016** are gone, so a suppression of either does nothing.

## 0.2.4

- A destructable removed with `Remove()` reacts to no death. `HasEnded` is false inside `OnRemoved`, `OnLeave` and
  `OnEnd`.

## 0.2.3

- The declared fields named apart in 0.2.1 take the live names: `HitPoints` is `MaxLife`, `ManaPoints` `MaxMana`,
  `ManaInitialAmount` `Mana`, `UnitLevel` `Level`, `ScalingValue` `Scale`, `Height` `FlyHeight`,
  `StartingStrength`, `StartingAgility` and `StartingIntelligence` `Strength`, `Agility` and `Intelligence`,
  `NumberOfCharges` `Charges`. `[BeyondLimits(nameof(HitPoints))]` becomes `[BeyondLimits(nameof(MaxLife))]`.
- Outside a constructor the old names read the declared value and the new ones read this object. Write
  `Default.MaxLife` for the declared value.
- A hero's `MaxLife`, `MaxMana` and `Mana` are totals: a hero class that set `HitPoints = 800` started with 800 plus
  what its strength gives; `MaxLife = 800` starts it at 800.
- New errors: MW0015, MW0016.

## 0.2.2

- `OnUnitEnter` is `OnUnitCreated(Unit createdUnit)`, and a unit's, item's or destructable's `OnEnter()` is
  `OnCreated()`.
- Reaction parameters are named by role: `carrierUnit`, `dyingUnit`, `killerUnit`, `killedUnit`, `pickedItem`,
  `droppedItem`, `leavingPlayer`. A call that passes them by name needs the new ones.
- With the damage package, `source.Damage(...)` returns core's `Damage`, which is the package's `Hit`.
- 361 standard item classes lose the colour codes in their names: `Cff6295E3SharpenedCleaverR` is `SharpenedCleaver`.
- New errors: MW0013, MW0014.

## 0.2.1

- New errors: MW0011, MW0012.

## 0.2.0

- About 258 fields that held a string or a number now hold an enum. `Targets` is `TargetsAllowed`, the detection-type
  fields are `Detects` and `StackFlags` is `StackingType`.
- A value outside World Editor's limits stops the build until it is fixed or marked `[BeyondLimits]`.

## 0.1.4

- Standard classes are grouped by race, then kind, as nested classes (`Human.Units.Paladin`). Object ids are
  written on the class (`[ObjectId("H001")]`); a class without an id fails the build, and `ids.json` is no longer
  read. Tooltip fields follow World Editor's order: `TooltipExtended`, `TooltipLearn` and `TooltipLearnExtended`.
  `IWorld` has six new members.

## 0.1.2

- `BlzSetTerrainFogStyleBJ` takes an `int` instead of a `fogstyle`, and `bj_destroyEffectAsyncEffect` and `Time` are
  now `bj_destroyOrRemoveEffectAsyncEffect` and `Time`.
- Standard object classes follow the game's names. `AIs2` is now `ItemAttackSpeedBonus`, and `AIsx` is
  `ItemAttackSpeedBonusAIsx`, so a map that used `ItemAttackSpeedBonus` still compiles but now means `AIs2`. Also
  renamed: `ItemBash10252` to `ItemBash10`, `ItemBash15251` to `ItemBash15`, `ItemAuraCommand8` to
  `ItemAuraCommand5`, `ItemHugeFlailWS` to `ItemHugeFlailTC`; the doodad properties `IsADecal`, `DecalSortPriority`
  and `IsWater` gain an `HD` at the end; the doodad `ArchwayNSra` is now `ArchwayNSr0`.
