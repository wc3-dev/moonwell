# Objects and their members

[Guide](../guide.md)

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

A CSV file can make a class of each of its rows, from a class of the map's that takes the row (since 0.61.0); see
[Data files](multiplayer.md#data-files).

A class sets a field for every graphics mode, so one value it writes holds in Reforged and in Classic. The game keeps
some unit values one for each mode in its `Units\UnitSkin.txt` (`run:sd`, `run:hd`, `modelScale:hd`, `Art:hd`):
Reforged reads `:de`, else `:hd`, and Classic `:sd`, each else the plain key. A value a class writes replaces all of
them. One value per mode can only come from the map's own copy of `Units\UnitSkin.txt`, and that copy replaces the
game's whole file, so it holds every line, with the changed lines changed.
`moonwell game extract Units\UnitSkin.txt --out assets\Units\UnitSkin.txt` writes the game's file to start from, and
[Assets](build.md#assets) says how a file in `assets/` goes into the map. Moonwell doesn't write or check such a file. The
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
  `PerLevel(level => ...)` to compute each level (a method of the class, not the type `new PerLevel(...)` of the
  [spell templates](simulation.md#spell-templates)), or one value for every level: an upgrade's
  `Default.Name = "Sharpened Blades"`. Raising an ability's `LevelCount` past the game's writes every level you give; a field
  you leave keeps the game's own data there (a Storm Bolt of 6 levels deals 325 at levels 4 to 6, its table's 4th
  level), and reads so.
- A worker's `Race` (`Default.Race = UnitRace.Undead`) sets how it builds, whatever unit it is based on. A Peasant
  ordered to build a Farm, each second for 20 s: with `Human` it kept the order `repair` in view; with `Orc` or
  `NightElf` it was hidden, its order the building's id throughout; with `Undead` it stayed in view with no order from
  the second second on, the building rising by itself. The building's life rose alike in all four, 12.9 a second from
  50 (seen, Reforged; other buildings and the workers of other bases were not tried).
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
  A choice the field does not take is refused with the member as written and its number, and the names it takes
  (since 0.60.0): `Attack1WeaponSound is WeaponSound.ClawMediumSlice (20); ... allows only the values of WeaponSound
  that World Editor lists: AxeMediumChop, MetalHeavyBash, ... and 6 more (14 in all)`. More than eight names give the
  first eight.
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
  as for any unit. `Level` reads the hero level, 1. The experience a kill of the hero gives did not follow it: a
  level-1 Paladin got 100 from a Player Two Paladin of `ulev` 5, 1 and 9 alike, and the 80, 40 and 27 an older run
  read for them are most likely the 100 cut to 80 percent for a Neutral Aggressive kill and split between 1, 2 and 3
  heroes (seen 12-16). A unit's `Level` has no setter, since the game has none: `Default.Level = 3` in its declared
  class's constructor declares it, and `unit.Level = 3` does not compile (error CS0200).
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
  at a level, an item with no cooldown group). The object file holds it as the empty text, as World Editor writes it,
  which overrides the standard object's, and the script reads it as no object. `Is<T>()`, `Is("tec1")` and
  `IsNone()` read it. An item whose `CooldownGroup` is cleared shares no cooldown with one that keeps its base's
  group, either way round; two cleared items share one with each other. Seen in the game for `CooldownGroup` and a
  unit's `DefaultActiveAbility` (3.0.1.24371); the other fields are not checked there. A reference an ability has for each level, such as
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
  The build reports a value an object file cannot hold (this comma, a NUL character or half a surrogate pair in a
  text, a number that is none) in its first step, naming the class and the property: `Frost.TooltipExtended`.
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
  `Default.MaxLife`. A static field or property that a declared class's constructor writes and a declared class's constructor reads (`Count++` in one, `Default.Name = "Mage " + Count` in it or another) is error MW0069: the build runs the constructors in its own order with no game, so the fields baked into the map depend on that run, while the game starts the static fresh; keep the value in the class's declared fields or set it in the code that runs in the game, such as `OnCreated`. A static only written there, for a test to read, is fine, and it counts what runs: a declared class's constructor runs once for the class (when the map starts, in the game and in a test's simulation alike, and once in the build's own run), and once for each object made (a unit, a hero, an item), so two units make three runs; a class under another also runs its base's constructor for each of its own objects. A read of a default runs none, whichever comes first or later: `unit.Default`, `TypeDefault`, `Unit.DefaultOf<T>()`, `StandardUnit.DefaultOf<T>()`, a hero's level, a simulation reading a class's numbers; a default is read from the object made for the class when the map starts (seen in the game). A `Unit.DefaultOf<T>()` of a class that is not registered (no `[ObjectId]`, so not a declared class) runs its constructor once, at the first read.
  A native, or a member of Moonwell that makes a handle or changes the game (marked `[CreatesHandle]`, `[ChangesState]` or `[Desyncs]`), called there is error MW0070 (since 0.37.0), and so is one the constructor reaches through the map's own methods, accessors and constructors (a component it makes included, no lambda): it names the call and the way. A setup call that does nothing with the game is accepted by the mark `[BuildSafe]` (a `Stat` made there has it); a map's library marks its own the same way.
- A class with no `[ObjectId]` is error MW0013, and the build names a free id to use. A new buff also gives the id of
  its carrier, the hidden ability the build makes to show its icon, so no class of the map declares that id:
  `[ObjectId("B001", Carrier = "A002")]`. A `[Replaces]` buff needs no carrier: it is the game's own buff, which its
  standard abilities apply. Only a buff the map applies itself (`unit.Add(new Slowed())`) shows its icon through one,
  as `[ObjectId(Carrier = "A002")]` with `[Replaces]`; without it, that buff has its effect and no icon. An id is four ASCII
  characters, none of them a comma (the game splits a list field that names the object at a comma), and only a hero's
  starts with an upper-case letter (MW0014).
  A buff the map applies itself, with no look of a game buff to keep, inherits one whose data has no model or icon of
  its own: `Other.Buffs.SharedVision` has only a name and a race, so the class sets what its icon shows
  (`Default.Icon`, `Default.Tooltip`, `Default.TooltipExtended`) and nothing else shows. Whether a copy of it shows
  nothing in the game, as its data says, was not seen.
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
  unit given out is as a new one for what a map changes through Moonwell's members (since 0.64.0). Each member either
  is put back by the pool, only when it was used, or its unit is removed when it ends, not kept; in a development
  build a note names the type and the member the first time. What a native call outside Moonwell changes on the
  handle is not undone: undo it in `OnLeave`, or do not pool such a unit.
  - Put back: owner (with its colour, so `SetTeamColor` too), place, facing, life, mana, maximum life and mana, `Scale`
    (to the scale the game gives the type on that machine, which differs by graphics mode), items and buffs;
    `AddAbility`'s abilities are taken off; an ability's `Level` and a started cooldown; `Weapon(i).BaseDamage`,
    `Weapon(0).Range`, `MoveSpeed` (150 to 400), `AcquireRange`, `SetFlyHeight`, `IsPaused`, `IsInvulnerable`;
    stats: every modifier ends and the game's numbers are put back, a base set with `SetBase`, `AddBase` or `Step` is
    written back to the number before, and a base of the type or class is put again.
  - Not kept: `Tint`, `AnimationSpeed`, animation tags, `LiveArmor`, `LiveDefenseType`, `Name`, `Explodes`,
    `Resources`, `CargoCapacity`, `AddKind`, `RemoveKind`, `AddStock`, a weapon's dice, cooldown and `Enabled`, a
    selection by code, `RemoveAbility`, `Disable`, `Permanent` or a number (`LiveCooldown`, `LiveManaCost`,
    `LiveRange`) of an ability of the unit's type, the stats `CastSpeed`, `CooldownReduction`, `ManaCostReduction` and
    `CastRange`, and a number set when a game buff or an item was on the unit (or `MoveSpeed` outside 150 to 400).
  - Never kept: a dead unit, a hero, an illusion, a summoned unit (one made by `Summon`, or given a timed life with
    `Expire`; the game gives no way to take "summoned" or the timed life off a unit), a unit inside a transport and a
    transport carrying units; `[Pooled]` on a hero class fails the build.
- A unit keeps the class it came in as, also when the game changes its type. A morph (Bear Form, Metamorphosis) and a
  building's upgrade change the type of the same unit: a morph when its morph time is up, an upgrade when it finishes.
  `TypeId` reads the type the unit has now, so `hall.TypeId == ObjectTypes.IdOf<Keep>()` tells that a `Hall` has
  become a keep. Everything else stays the first class's: the object, its reactions and components, its declared
  fields and its `Default`. The new type's class runs nothing for it, `OnCreated` neither, but the unit's own
  `OnTypeChanged` does (since 0.43.0; [A unit's type changing](players.md#a-units-type-changing)); its declared values are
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

```csharp compile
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
- A class looks its base's members up before the names around it, so a helper class named like one is the member
  inside a constructor: a static class `Build` is `Unit.Build<T>` in a unit class (CS0119 at `Build.Hall(Default)`).
  Name it otherwise, or write its namespace in front (`MyMap.Build.Hall(Default)`).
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

### An item that only runs your code

The game refuses an item made from a healing or mana ability at full life or mana, with no event and no message, so a
scroll made from one does nothing when clicked at full life. For an item whose use only runs the map's code, such as a
town portal scroll, base its ability on Item Permanent Life Gain (`Other.Abilities.ItemPermanentLifeGain`) with a gain
of 0: used at full life and mana (seen on 3.0.1.24371) the use is taken, the class's `OnCast` runs and then the unit's
`OnItemUsed`, a charge is spent, the cooldown starts, and the unit's life and mana stay as they were. Item Temporary
Speed Bonus with a speed bonus of 0 does the same, if the class should show a speed bonus's tooltip. The class sets
`Default.Name` and `Default.Cooldown`, and its item lists it with `Default.Abilities.Add<TownPortal>()`, with
`Default.Charges` for the uses and `Default.Perishable` for whether the last one uses the item up. A simulation does
the same for a use with no target, and refuses a healing item at full life and mana as the game does.

```csharp compile
[ObjectId("A0F2")]
public sealed class TownPortal : Other.Abilities.ItemPermanentLifeGain
{
    public TownPortal()
    {
        Default.Name = "Town Portal";
        Default.MaxLifeGained = Levels(0);   // gains no life
        Default.Caster = "";                 // and shows nothing on the unit
        Default.Cooldown = Levels(30f);
    }

    public override void OnCast(Cast cast) => cast.Caster.Owner.Print("Back to town");
}
```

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
its id wins over them. A value the game keeps for each graphics mode is the Reforged one there, on every machine: see below.

Seen in the game (12-13, 3.0.1.24371): the game's natives read the declared values of a unit, hero, item and ability class
and of a class derived from one, and of a flyer; `unit.Default`, `Unit.DefaultOf<T>()` and an ability's `Default.Damage[level]`
give them, and a live member (`unit.MaxLife += 50`, `Name`, `Scale`, a hero's `Strength`, an item's `Charges`) changes the
unit and its native and leaves its `Default`, and a second unit of the class, alone. Two defaults of one class are equal, and
a default of another class, of a derived class and of a plain type is not; reading the default of a class no unit of
which exists makes no unit. Not seen: the same in Reforged graphics, a hero's declared `ulev` in effect beyond the
experience above, and gold costs against a native (the game has none).

### What the game keeps for each graphics mode

The game keeps some values of its standard objects once for each graphics mode, and the data a map's `Default` reads holds
one of them: the Reforged value (the Definitive Edition's reading), the same on every machine. A plain type's `Default.Scale`
is 0.8 for a footman where its unit in Classic graphics reads 1.0, and `unit.Default.Scale` reads 0.8 on both machines.
A class that sets a field writes it for every mode, so it is the same everywhere; a class that does not set one reads its
base's Reforged value on `Default` while its unit draws the base's value for the machine's mode. With `StockAssets =
Moonwell.StockAssets.Classic` (since 0.64.0, see [the setting](settings.md#the-maps-settings)) the build writes Classic's value of these fields
beside each Classic model it writes, so the stock unit draws it in every mode, and `Default` and an unset `unit.Scale` outside
`Local.For` read it too (1.0 for a footman): every machine reads what is drawn. A class that sets its own model, or one whose
Classic model is left as Reforged, keeps the Reforged values. A simulation has no such data and reads the Reforged ones.

| What | Properties | Standard types that differ in Classic |
|---|---|---|
| Looks of a unit | `Scale` | 628 unit types (a footman 1.0 against 0.8, a Paladin 1.0 against 0.935) |
| Animation speed | `AnimationRunSpeed`, `AnimationWalkSpeed` | 664 (a footman 210 against 270) |
| Selection | `SelectionScale`, `SelectionCircleHeight` | 268 and 1 |
| Missile art | `ProjectileLaunchZ`, `ProjectileImpactZ`, `Attack1ProjectileArt` | 144, 65 and 9 |
| Tints, models, portraits, sounds | `TintingColor1Red` to `3Blue`, `Model`, `PortraitModelFile`, `UnitSoundSet`, `Attack1WeaponSound` | 4 to 318 |
| Icons | `Icon` | 5 unit types, 2 item types, 4 abilities (one more for its research icon) |
| Text | `Name`, `Tooltip` | 1 unit type (the Centaur Sorceress, "Centaur Sorcerer") |
| Destructables and doodads | models, textures, scales, selection size | 2 to 175 of each |

Nothing in it is a number a synced game computes with: no collision, cast point, backswing, attack, speed or range value is
kept for each mode (read in the game's data tables). What a map reads of them it reads for a look. Inside `Local.For`, `Icon`,
`Name` and `Unit.Scale` read the machine's own value, as the game gives it; `Default` there still reads the data's.

- A number a map sets is the same on every machine, so it is not the same size against the unit's own: `unit.Scale =
  unit.Default.Scale * 1.5f` sets 1.2 for a footman, which a Reforged machine draws 1.5 times its own size (0.8) and a
  Classic machine 1.2 times its own (1.0).
- `unit.Scale` until a map sets it: outside `Local.For` it reads the data (`TypeDefault.Scale`, 0.8 for a footman) on every
  machine and keeps it as the unit's value, so `unit.Scale *= 1.5f` is 1.2 on every machine (a map without `Moonwell.Objects` has no
  such data: it reads 1, and the build says so); inside `Local.For` it reads the
  machine's own value and keeps nothing. Before 0.43.1 the first read outside `Local.For` kept the machine's own value, which
  could differ between two machines.
- No native tells the graphics mode. A map can tell it from a type whose data differs by mode (`BlzGetAbilityIcon` of the item
  ability `AIbd` reads another icon in each mode), and none of this is built in.
- Seen in the game (12-13, 3.0.1.24371, the same map in Classic and in Reforged graphics): the natives for `usca`, `urun`,
  `uwal` and `ussc` read the machine's own, a footman's scale 1.0 and 0.8 and its walk speed 210 and 270, and so did the icon
  natives (`BlzGetAbilityIcon` of a unit, item or ability type, `BlzGetItemIconPath`); `Default.Scale` read 0.8 in both.
  Not seen: launch and impact height and the tints (the game has no native for them).
- Seen in the game (12-13, 3.0.1.24371, Classic and Reforged graphics): an unset `unit.Scale` outside `Local.For` read the
  data's value in both (a footman 0.8, a Paladin 0.935, where Classic's own were 1.0), inside `Local.For` the machine's own
  (1.0 in Classic, 0.8 in Reforged), and `Scale *= 1.5f` gave the same number in both; a set value read back as set in both.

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
never calls it throws, naming the cause. A simulation of a built map has the table the map's last build wrote (the simulation chapter); `ObjectTypes.RegisterTrains` still stands in for it in a test.
Not checked in the game.

### What a member means

A member of a unit, hero, item or destructable is always the live value of that object, and `Default` is always what its
class declares (since 0.43.0). Where the code is written no longer changes which one a name is.

```csharp compile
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
