# Spells, effects and damage

[Guide](../guide.md)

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
  shows no line. Anywhere but `OnCasting` it is too late, and a development build reports it. It stops a spell on
  Storm Bolt and a class on Channel alike, one with a Follow Through Time and `DisableOtherAbilities` on too, as one
  with none: no cast event, no mana spent, no cooldown, the unit idle (seen in the game, 3.0.1.24371).
- A cast stopped before it takes effect ends with no `OnCast`. `OnFinished` runs before the cast ends, when a channel
  ran its whole time or another spell its casting animation; one stopped early, by a stun, an order or a death, ends
  without it.
- A class on Channel with a Follow Through Time takes no stop or move order while its field `DisableOtherAbilities` is
  on, which is the default: `unit.Order(Orders.Stop)` answers true, the order stays the spell's, the channel runs its
  whole time and `OnFinished` runs with `RanToEnd` true, and every other order answers false: a move, hold position,
  attack, smart and the order of another ability (seen in the game, 3.0.1.24371, with no target, a point and a unit
  target). A channel that a stop should end sets `Default.DisableOtherAbilities = Levels(false, false, false)` in its
  constructor: the stop then ends the cast at once, with no finish and `RanToEnd` false. `PulseChannel` keeps the
  default ([Spell templates](simulation.md#spell-templates)), and a simulation with `PlaySpellEvents` on plays both.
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
  spell's own rule beyond its list, such as Holy Light harming only the undead (nor does `CanCast` know that a
  `PulseChannel` locks its caster's other abilities, [Spell templates](simulation.md#spell-templates)):
  `if (unit.AbilityOf<HolyLight>().CanTarget(ally) && unit.CanCast<HolyLight>()) { unit.OrderOn("holybolt", ally); }`. The natives
  read no ability's list, so the build writes them into a map whose code calls `CanTarget`, for the abilities its code
  names, those of its object files and every standard ability, so one a unit has only through `LiveAbilities` answers
  too. The standard ones cost about 9 to 13 KB of the map's script, before the map's compression. Another ability
  answers false, and a development build reports it.
- A spell whose class sets no `TargetsAllowed` gets the game's default list, and that list refuses an invulnerable
  unit: an order on one answers false and fires no event, while an enemy, a friendly unit and the caster itself are
  taken (seen 12-14, a Channel class with no `TargetsAllowed`, and Storm Bolt). Include `Targets.Invulnerable` in
  `TargetsAllowed` and the unit is taken. A Channel of `ChannelType.UnitOrPointTarget` ordered on an invulnerable
  unit takes the order and casts at the unit's point, with no target unit in its events (seen 12-14).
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

**Ordering a spell from code.**

`unit.Order<T>()`, `unit.OrderAt<T>(x, y)` and `unit.OrderOn<T>(target)` give the unit the order of its own ability
`T`, and answer as `Order`, `OrderAt` and `OrderOn` do; they are false, with no order given, when the unit lacks the
ability or no order is known for it (a development build says which). A map needs no order string for its own spells:
a class built on a stock ability (`Heal`) is ordered by its base's order, as the game ignores an Order String the
class sets; a toggle with no such string (Mana Shield) by its Activate string. Of two abilities with the same order on
one unit the one added last casts, so build one of them on Channel with a Base Order ID of its own.

```csharp
hero.OrderAt<Shockwave>(target.X, target.Y);
hero.OrderOn<StormBolt>(enemy);       // a stock ability by its class
```

- The game orders an ability by its Base Order ID, and two Channel abilities of one unit that share one reach only one
  of them from code: a point order to `"channel"` went to the later-added of the unit's abilities that took it, and
  the other never cast (seen 12-13). So a Channel class of the map that sets no `BaseOrderID` gets one of its own from
  the build, one of 157 of the game's order strings that took a point, a unit and an instant order and cast (a name,
  from a hash of the class's name, taken in name order; none that a class of the map sets or a stock ability the code
  names carries, and, while others are left, none that a spell of a unit type the map uses brings: a Sorceress's
  Invisibility, an Archmage's Blizzard, which a unit of that type would share with the class, and the game refused the
  order (seen 12-16 for a Sorceress); the types are those the code names, the map's own classes by their final ability
  lists and the units of its object file, not the units placed in the map). A class that sets one keeps it. If the 157
  run out the build warns which classes share one.
- `OrderAt("channel", x, y)` no longer reaches a template spell of the map; use `OrderAt<T>`, or set `BaseOrderID =
  "channel"` on the one class that is to have it. The standard abilities are ordered by class only when the map's code
  names the class (`Human.Abilities.StormBolt`), as the build registers their orders for it.
- `Nodes.Cast<T>` and the `Spell` factories of the AI packages (`Spell.On<T>()`, `Self<T>()`, `OnSelf<T>()`, `Ally<T>()`,
  `At<T>()`) take the same order, and the build registers it for them as for `Order<T>` (see the AI chapter).
- The call has to fit what the class takes as its target (since 0.58.0): `Order<T>()` for no target,
  `OrderAt<T>(x, y)` for a point, `OrderOn<T>(target)` for a unit, and a unit or a point takes the last two. The game
  refuses a point order for a class with no target or a unit target, and an order on a unit for a class with no
  target, and the call answers false. An order with none for a class that takes a target answers true and casts
  nothing (seen on 3.0.1.24371). A development build says so for a Channel class of the map, a template spell or one
  of its own, once for each class and call, and says which call fits: `Rend takes no target, so the game refuses an
  order at a place: use Order<Rend>()`. It says nothing for an order the game takes, such as an order at a place for
  a class that takes a unit or a point. A class on a stock ability is not checked, and a release build says none of
  it.
- A player's click uses the ability's button, whatever its order.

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
  ```csharp compile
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
two: the pet's orders, owner and life are the map's. Kit's `PetFrame` shows it ([HUD parts](ui.md#hud-parts)).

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
| `Effect` | read and set; a `TextEffect` that moves its colours by itself, null unless set ([Colours and text](ui.md#colours-and-text)) |
| `Unit`, `IsShownTo(player)`, `IsVisibleTo(player)` | read |
| `SetVisible(player, bool)` | hides the text from one player and shows it again |

- `FloatingText.Pop(text, x, y)` and `unit.PopText(text)` play one once: it rises 64 a second, lasts 2 s and fades over
  the last 1. A colour follows the text, and `shownTo:` a player. A unit's starts above its health bar and rises from
  there.
- `FloatingText.Create(text, x, y, scope)` and `unit.AddText(text, scope)` hold one in a scope, which ends it when it
  ends, as `End()` and its `Duration` do. A unit's follows the unit, stays over its corpse after a death, and ends when
  the unit ends, if that comes first. It does not move by its `Speed`.
- A floating text starts at its place and runs to the right of it, and is drawn the same size on the screen at any
  camera distance (seen 12-16: size 11 is about 21 pixels high on a window 900 high, and a text 10 `W` wide was 219
  pixels at both a distance of 1650 and one of 3000). The width is `TextMetrics`' of the game's font at a height of
  about `size * 0.00127`, within a letter. Where its middle is in the world depends on each player's camera, so
  there is no centred text: put the place left of the middle by the width, for the camera your map sets. A text
  wider than about a third of the window's height goes on to a second line, between words or within one (at size 20
  seven `W` of ten stood on the first line, 275 pixels of 900).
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
- A file of the map's own goes in `assets/` ([Assets](build.md#assets)). A path to one of the game's sounds works with `.wav`,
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
- `Lightning.Create(kind, x1, y1, x2, y2, scope)` draws one between points, which `PlaceAt(x1, y1, x2, y2)` moves (since 0.67.0; `MoveTo` before);
  `Lightning.Between(kind, from, to, scope)` one between units, moved every 1/32 s, which also ends when either unit
  ends. Each end is drawn `FromHeight` and `ToHeight` (60 unless set) above the ground, or above a unit's feet and
  its flying height. Of the game's looks, Drain Life, Drain Mana and Aerial Shackles stay drawn; Chain Lightning,
  Healing Wave, Spirit Link, Mana Burn, Mana Flare, Forked Lightning and Finger of Death fade at once by themselves
  (seen), so they are for `Lightning.PlayOnce`, which draws one and removes it 2 s later. `LightningKind` says which
  each is; the rest are not seen yet.
- `WorldImage` (since 0.35.0) is a flat picture the game draws on the ground from a texture: `WorldImage.Create(texture, x, y, width,
  height, scope)` places it by its centre in a scope, which ends it. `PlaceAt(x, y)` moves it (since 0.67.0; `MoveTo` before), `SetColor(red, green, blue,
  alpha)` colours it (0 to 255), `Layer` sets the game's image type (`WorldImageLayer`: selection, indicator, occlusion
  mask, ubersplat; four overlapping images, one of each, drew in that order from the top, seen 12-12), `RenderAlways` (true unless set) draws it out of the camera's sight too, `AboveWater` asks for it to
  be drawn above the water and `Visible` turns it off and on (since 0.67.0; `Shown` before, and the same on `Weather`). `shownTo: player` makes it on every machine and shows it at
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
  others see the bolt as it was). `bolt.Color` (since 0.67.0; `Colour` before) reads the one set for everyone, white until set. The colours are set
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

```csharp compile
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
  are plain amounts, 0 unless a reaction writes them, for a map's texts and bars; nothing in the package reads them,
  and the stats package's block and barriers add to what is there ([Stats](stats.md#ready-made-stats)).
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
