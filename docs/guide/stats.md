# Stats, formulas and scores

[Guide](../guide.md)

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

`From`, `Formula` and `CappedBy` last all game, so code that runs again each time (a station, a round, a menu) names a
scope (since 0.60.0): `power.From(Stat.Strength, 2, scope)`, `power.Formula(scope, read => ..., Stat.Strength)` and
`energy.CappedBy(maxEnergy, scope)` end with it. The link is gone then, and a holder's total is worked out again at its
next change, as for `Least` and `Most` (a game stat keeps what was put in the game until then).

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

A formula may read a stat that a static class of the map makes (`Stats.Luck`) with `new Stat(...)` in a static field
initializer or static constructor, which the formula's own setup touches on every machine (a class's statics run at its first touch): the analyzer takes that `new Stat` as safe there. The same class first touched inside `Local.For` is still reported, as it may run on one machine only.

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
| `AttackRange` | the first weapon's range, in game units; the game takes a change only as an add, so Moonwell puts the difference between the range wanted and the range read. `unit.Weapon(0).Range` sets the base it works on ([Weapons](components.md#weapons)) |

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

A stat takes six floats, 24 bytes, in the save, and a code the player types holds about 60 bytes ([Saves](multiplayer.md#saves)), so a
save of more than two stats is typed in parts ([Saves](multiplayer.md#saves)), though it loads from its file as any save does. A part class of
Moonwell's own cannot be a saved member in place of the list: the build takes part classes from the map's own assemblies
only.

### Data

The typed rows of the `data` folder ([Data files](multiplayer.md#data-files)) give a map's stats and bases without a new build step or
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
| `CrowdControlReduction` | A crowd control buff put on the unit lasts that percent shorter ([Components and reactions](components.md#components-and-reactions)); it acts in core, with no package | 0 to 100 |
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
a staggered hit's ticks (damage kind `Universal`, which armor does not cut, and attack type chaos, which the game does
not cut on a hero as it cuts spells; since 0.48.0) and life steal's heals, are tagged and get none of the effects, so
nothing feeds itself. A hit that started at 0 gets none either.

`unit.AddBarrier(200f, heldBy: this, seconds: 8f)` gives the unit a barrier, a `Barrier` with `Left` and `End()`. It ends
with the scope that holds it, after its seconds (none, by default), or when nothing is left. A hit's barriers take what is
left after armor and block, the one ending soonest first and one with no end last, and `hit.Absorbed` says how much.
`Stat.Barrier` on the unit reads the total its barriers have left: the package keeps the unit's base of it equal to that,
so `OnStatChanged` and a bar follow. Do not set that base yourself. A holder that has ended gives a barrier that has ended, with
nothing raised and no change reaction, reported in development builds.

A barrier that stands can be refilled and resized (since 0.59.0), so a unit's shield that comes back out of combat and
grows with an upgrade is one barrier, not a new one each time. `barrier.Refill(25f)` gives it up to 25 back, never
past its `Capacity`, and returns what it took in; `Capacity` is the amount it was given until it is set.
`barrier.Capacity = 300f` grows it, leaving what is left (`Refill` fills the room), or shrinks it, taking what is left
down to it, and 0 ends it. `Stat.Barrier` and its change reactions follow each. A barrier that has nothing left has
ended and takes nothing: the shield that comes back from 0 is added again with `AddBarrier`, once for each time it was
used up.

```csharp
if (shield.HasEnded) shield = unit.AddBarrier(cap, heldBy: this); // used up: a new one
else shield.Refill(cap * 0.05f);                                 // a tick out of combat
```

`hit.Blocked` and `hit.Absorbed` are added to, not set: what a map's own reaction wrote to them before the package's
steps stays in the number, and the block and the barriers add theirs. A shield of the map's own that writes `Absorbed`
in a unit's `OnTaken` runs before the package, so it takes its part of the hit before resistance, block and the
barriers. One that should take only what is left goes on a game component added after the package (the order of
`Components` is the order they run in), in `OnUnitTaken`:

```csharp compile
public sealed class Ward : GameComponent, IDamageWatch
{
    public void OnUnitTaken(Hit hit)                     // after the package's resistance, block and barriers
    {
        var taken = hit.Amount < 25f ? hit.Amount : 25f;
        hit.Amount -= taken;
        hit.Absorbed += taken;
    }
}
```

The package shows texts, in the game's red. "miss", "parry" and a crit's landed amount (a whole number with "!", shown
when the hit lands) start over the attacker and low, where the game starts its own miss and crit text: the words a little
right of the unit, the crit's number at its x. A hit with no source shows them over the target. "block", shown when a
block leaves nothing, starts over the target like the words, as the game has no text for it. The place is what a game
check left it at. `StatsSystem.ShowTexts = false` turns all of them off at once; a miss still misses, with no text (`hit.Miss("")`).
That one switch is all there is: a map that wants other words, places or colours turns the texts off and draws its own
from a game component that reads the hit:

```csharp compile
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
keeps ([Saves](multiplayer.md#saves)); stats have `StatSet` for it ([Saving](#saving)). The game's own counts stay on its score screen,
which a map cannot add to.
