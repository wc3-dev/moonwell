# Components, units and placed things

[Guide](../guide.md)

## Components and reactions

A reaction is a method on the thing involved: `OnDamaged`, `OnDeath` and `OnKill` on a unit, `OnCast` on an ability,
`OnPickedUp` on an item, `OnDeath` and `OnRestored` on a destructable. A component is a class that carries reactions and state, and is added to a unit, item,
destructable, player or the game: it inherits `UnitComponent`, `ItemComponent`, `DestructableComponent`,
`PlayerComponent` or `GameComponent`.

```csharp compile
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
  its constructor, a development build reports it. `OnAdded` and `OnRemoved` are `protected`, unlike the reactions
  (`protected override void OnAdded()`; `public override` is CS0507).
- Reactions to the whole map (`OnGameStart`, `OnUnitCreated`, `OnUnitDamaged`, `OnUnitDied`, `OnUnitCast`,
  `OnHeroLevelUp`, `OnHeroSkillLearned`, `OnLeave`, `OnAllianceChanged`) go on a game or player component. A game
  component hears them for every unit; a player's components only for its own player's units: the unit's owner (the
  caster's for `OnUnitCast`, which runs when the spell takes effect, as `OnCast` does), for `OnUnitDamaged` the damaged
  unit's owner, then the source's, and for `OnUnitDied` the dying unit's owner, then the killer's. A reaction to every unit goes on a game component.
  `OnUnitSelected` and `OnUnitDeselected` go there too, and run for the selecting player's components ([Players](players.md#players)),
  and so do a building's construction reactions and `OnDelivered` ([Construction, training and deliveries](players.md#construction-training-and-deliveries))
  and `OnUnitPetChanged` ([Pets](spells.md#pets)). `OnUnitAttacked(attacker, target)`, `OnItemUsed(unit, item)`,
  `OnUnitCasting(cast)`, `OnUnitOwnerChanged(unit, previous)`, `OnHeroRevived(hero)` and `OnUnitTypeChanged(unit, previous)`
  (since 0.43.0) go there too, with the unit's
  own versions below, and so do a building's `OnTrainStarted`, `OnTrainCancelled` and `OnTrained`
  ([Construction, training and deliveries](players.md#construction-training-and-deliveries)).
  `OnItemPickedUp(Unit, Item)`, `OnItemDropped(Unit, Item)` and `OnItemSold(Item, Unit shop, Unit buyer)` run for any
  unit and item (and `OnUnitSold(Unit sold, Unit shop, Unit buyer)`, since 0.63.0, for a mercenary or tavern hero
  hired), with or without a class of your own (a map whose items are imported objects needs no component on every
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
  run nothing. `OnHeroLevelUp` on a game or player component does the same: to act once for a jump, compare
  `reachedLevel` with `hero.Level`, which is the last level of the jump; a test sees the game's one event in
  `sim.World.LevelEvents`. An ability's `OnLearned` runs first when a hero learns it or raises its level. Inside these
  the skill point is not spent yet: `SkillPoints` reads one more than after. A hero skill given in code, by
  `AddAbility` or a higher `Level`, runs them too, once for each level gained, and `RemoveAbility` runs the ability's
  `OnLost`, where a passive undoes what `OnLearned` set up. Code spends no skill point that way, and taking a skill
  gives none back; `hero.Learn<Smite>()` (or `Learn(id)`) is what spends one, as a click on the learn button does
  (`SelectHeroSkill`): the skill is added at level 1 or goes up one level, the reactions above run inside the call,
  and the answer is true when the skill's level went up, false for no skill point, a skill the hero cannot learn or
  one at its last level.
- A unit's own reactions to what happens to it, each on the unit's class, then its components, then the game's
  components, then the players' (the unit's player; for an attack the attacker's, then the attacked unit's):
  `OnAttacking(Unit target)` when it starts an attack, and `OnAttacked(Unit attacker)` when another unit starts one on
  it, both from the game's attacked event, which comes at the start of the attack, before the damage; the map's
  `OnUnitAttacked(attacker, target)` runs after both. `OnItemUsed(Item item)` when it uses an item, and the map's
  `OnItemUsed(unit, item)`; a powerup used up on pick-up is a pick-up, not a use. A perishable item whose last charge
  the use takes is removed by the game after the use event's handlers, so in `OnItemUsed` it is still there with
  `Charges` 0 (seen 12-14), and it reads gone right after the use (since 0.50.0): after the `UseItem` call for a use
  with no target, a tick after the event for one that comes with the cast. Its `OnLeave` runs then, not up to 0.25 s
  later with the sweep. `OnCasting(Cast cast)` when it starts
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
- A map throws .NET's own exception for its own error: `InvalidOperationException` for a state that is wrong,
  `ArgumentException` for an argument that is. `MoonwellException` is Moonwell's, and a map cannot make one. Whatever
  type escapes a reaction, a timer or a chat command is caught and reported in a line that reads `failed: message`,
  with the class and the reaction before it (a development build shows the message; a release build shows only the
  first words, and the log file has the message either way). The type is not part of the report, so the message
  should say what went wrong. The code after the throw in that reaction does not run, and the others and the game
  go on. A report shows at its first time and at each power of ten after, and `sim.Errors` keeps every one in a test.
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
- `unit.Apply(new Burn(), source, seconds: 2f)` (since 0.59.0) gives the buff its length at the apply: it lasts those
  seconds from then, whatever its class's `Duration` is, and 0 lasts until it is removed. A refresh takes the seconds
  of the apply that refreshes it, as it takes that apply's `Duration`, and each apply of a `Stacking.Strongest` buff
  has its own. So a class with no `Duration` of its own (`Duration` is set in the constructor only) lasts as long as
  whoever applies it says.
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
- `unit.Stun(seconds)` and `unit.Root(seconds)` hold a unit from code, since 0.59.0, each with a source and a scope
  as `Apply` takes them: `unit.Stun(2f, caster, heldBy: this)` lasts 2 s or until `this` ends, whichever is first, and
  with only a scope, until it ends; with no seconds and no scope nothing is done. A stun and a root are each one buff
  of the unit (`Stacking.Strongest`): a second one adds no time, the unit is held until the last ends, and a death
  ends them. `CrowdControlReduction` shortens them, and a `BuffRow` shows them. `unit.IsStunned` and `unit.IsRooted`
  read these two, not a stun or an ensnare the game gave.
  - A stun holds the unit with the game's own hold, not the map's pause: it stands, shows the stun's stars over
    its head, and its current order reads as the game's stunned order. `IsPaused` is left as the map set it, so a
    stun, the map's pause and a Storm Bolt each hold the unit until its own end, and one ending does not free the
    unit of the others. An order the unit is given meanwhile is taken, and waits: at the end the last of them is
    carried out, and with none the unit goes on with the order it had. No hit lands while it lasts (the next comes
    within a second of its end), a channel under way ends, and cooldowns, buffs and timed life run on.
  - A root leaves the unit its attacks and casts: it walks no more. A walking order is taken and stays its current
    order, though the unit does not go, and it is not walked to a target out of reach; it turns to attack and
    casts at a target in range. A place the map gives it (`PlaceAt`, `Teleport`) or a push is kept, and the
    ensnare's net shows at its feet. The root ends with its time or scope, and the unit walks on with the order it
    had. The game's own ensnare is not used.
- The game's dispels (Dispel Magic, Abolish Magic, Purge) and spell immunity do not reach a buff put on by `Apply`: it
  goes on and its icon stays, on a spell-immune unit too. A dispel of the map's own removes it, with `unit.Remove<Burn>()`, which takes
  the first of a class, whoever added it.
- `unit.HasGameBuff(id)` asks the game whether the unit has a buff of its own by the buff's id, with no class of the map
  for it: `unit.HasGameBuff(ObjectTypes.FourCC("Bclf"))`. `unit.HasGameBuff<Frozen>()` (since 0.47.0) asks for the id of a
  buff class instead. It is false once the unit is gone.
- `unit.HasGameBuffs(...)` asks whether `CountGameBuffs(...)` with the same filters is above 0: `unit.HasGameBuffs(GameBuffs.Negative)`
  is whether any harmful buff is on, and `HasGameBuffs(GameBuffs.Positive | GameBuffs.Magic)` whether a positive magic buff is, the
  ones `RemoveGameBuffs(GameBuffs.Positive | GameBuffs.Magic)` dispels.
- `unit.RemoveGameBuffs(...)` and `unit.CountGameBuffs(...)` take one `[Flags] enum GameBuffs` (since 0.67.0; seven `bool`s
  named `positive`, `negative`, `magic`, `physical`, `timedLife`, `aura` and `autoDispel` before, the seven of `UnitRemoveBuffsEx`
  and `UnitCountBuffsEx`): `Positive`, `Negative`, `Magic`, `Physical`, `TimedLife`, `Aura` and `AutoDispel`, joined with `|`.
  The same meaning in all three. Naming neither `Positive` nor `Negative` takes both polarities (it took none for a removal
  with both bools false before). Naming neither `Magic` nor `Physical` takes every kind, a stun or Frost Armor's slow, which are
  neither, included; naming one narrows to it, and naming both takes either (the game's native matches nothing for both, so Moonwell
  asks twice, and counts add up: the game has been seen to give no buff that is both). `AutoDispel` narrows to the buffs the game
  can dispel by itself. `Aura` and `TimedLife` add the auras' buffs and a summon's timed life (removing it kills the summon);
  the timed life of `UnitApplyTimedLife` with `'BTLF'` is not reached. Nothing named, `unit.RemoveGameBuffs()`, takes what it took
  before. A dispel of a positive magic buff only reads `unit.RemoveGameBuffs(GameBuffs.Positive | GameBuffs.Magic)`. They reach the
  game's buffs only, not one put on by `Apply`. A test says a buff's kind with the flags of `Give` on `world.GameBuffs` (negative and magic
  unless given). A gone unit counts 0 and takes no removal. `unit.RemoveBuffs(positive, negative)` is the game's smaller native
  (`UnitRemoveBuffs`), which also reaches what the filters do not say; it stays.
- A buff class a spell lists (`Default.Buffs.Set<Frozen>()` in an ability class, or a `[Replaces]` class of a standard buff)
  runs its code when the game puts its buff on, from a spell, an aura or an attack. Moonwell sees it in the same instant
  after a hit, a cast or an aura, and within a second otherwise; its `Source` is the caster, the attacker or the
  strongest aura holder in reach, and its `Level` that ability's level (null and 0 when nothing matched). `Source` of
  any buff is null once that unit has ended (since 0.60.0). A second cast, a hit or a stronger aura gives it again:
  the new `Source` and `Level`, and `OnApply` again. The game decides when it ends (the spell's duration, a dispel,
  death), and `Remove<Frozen>()` takes the game's buff off too, which ends its slow or stun.
  Such a class is not applied with `Apply`, does not set `Duration`, `Stacking` or `EndsOnDeath`, and has a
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

### Scopes, timers and waiting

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

A component undoes in `OnRemoved`, which runs at a removal, at `End()` and when its actor ends, with `HasEnded`
still false. `OnEnd` is sealed (CS0239). What a scope holds (`heldBy: this`) is let go by itself; a plain change is
put back:

```csharp compile
public sealed class Giant : UnitComponent
{
    protected override void OnAdded() => Unit.Scale += 0.5f;

    protected override void OnRemoved() => Unit.Scale -= 0.5f;
}
```

- A scope has these members, so a member of the same name in a component, buff or other scope class of the map hides
  one (CS0108; write `new` or use another name): `After`, `Every`, `Run`, `Share`, `Load`, `Command`, `Chat`,
  `ReadFile`, `End`, `HasEnded`, `Parent` and `ChildCount`; a component also has `Actor`, `OnAdded` and `OnRemoved`,
  and a unit, item or destructable component its `Unit`, `Item` or `Destructable`. A constant called `Share` is one.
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
  Only the map's own timers count: those Moonwell makes for its work (a tween's, the kit's, a frame's, a spell
  template's) are left out, as a buff's tick is.

- `scope.Run(Steps())` (since 0.59.0) plays a method that returns `IEnumerable<Wait>`, outside a cinematic: each
  `yield return Wait.Seconds(3f)` waits, as does a `Game.FadeOut(1f)`, a `Transmission.Play(...)` or any other `Wait`
  ([Cinematics](ui.md#cinematics)), and a `yield return null` waits the instant. It starts in the instant after the
  call and gives a `Sequence`, a scope of its own: `End()` stops it at the wait it is at and runs the method's
  `finally` blocks, what it makes (`sequence.After(...)`) ends with it, and it ends with the scope that runs it and at
  the method's end. An error in the method is reported as one in a timer is, and ends the sequence. A scope that has
  ended runs none.
- `Run` beside `After` and `Every`: `After` runs one action later and `Every` the same action again and again, and an
  action that has to know which step it is at keeps that in fields; `Run` keeps it in the method's own variables, so
  it suits steps that follow each other (a boss's phases, a wave's events, a check that goes on after a fade). Each
  wait is a timer of the sequence, one at a time, so a step costs what an `After` does, and a map that does not call
  `Run` makes no timer and no object for it.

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

```csharp compile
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
| `MoveSpeed` | read and set; the game's speed now, with what Moonwell's [stats](stats.md#the-games-stats-and-owning-one) put on it, held to the map's least and most speed (150 to 400 under standard gameplay constants, configurable in map constants and in tests via `sim.World.MinMoveSpeed` and `sim.World.MaxMoveSpeed`); 0 once the unit is gone; in a declared class's constructor it is error MW0012, set `Default.Speed` |
| `Owner` | read and set; the player the unit belongs to; setting gives the unit the new owner's colour |
| `X`, `Y` | read; `Teleport(x, y)` (since 0.67.0; `MoveTo` before) through the game's pathing, which ends the unit's order and is not a walk (`OrderAt(Orders.Move, x, y)` is), `PlaceAt(x, y)` with no pathing, not even the map's edge |
| `Facing` | read and set (the unit turns over time, [as its type's fields say](objects.md#turning), so a read at once gives the old one); `FaceNow(degrees)` turns at once, a walking unit turns back |
| `Level` | read; a hero's hero level; a unit's level is declared with `Default.Level` in its class's constructor |
| `IsAlive`, `Kill()` | whether it lives; kills it, with `OnDeath` run |
| `Kill(explode)`, `Explodes` | `Kill(true)` sets `Explodes` and then kills, as `ExplodeUnitBJ` does. `Explodes` sets whether the unit bursts apart as it dies (`SetUnitExploded`), say at training. The game can't be asked, so it reads what the map last set, false until then. It changes only the death of a unit that leaves a corpse: one that leaves none (a Water Elemental, a Flying Machine, a Wisp) goes when its death time ends either way. Once the unit is gone it reads the last value and setting does nothing |
| `IsIllusion` | an illusion (Mirror Image, a Wand of Illusion) has its hero's type but is a plain unit, not the hero's class: no starting components, no `OnCreated`; map-wide reactions still see it, and `IsIllusion` is already true in their `OnUnitCreated` (seen for Mirror Image's images and for a Wand of Illusion's) |
| `IsStructure`, `IsWorker`, `IsTownHall`, `IsSummoned` | read; the kinds the game gives the unit's type (a building; a classification of worker, town hall or summoned); a unit summoned in play (`Summon`, a timed life) is summoned too. `IsMechanical`, `IsUndead`, `IsAncient`, `IsGiant`, `IsTauren` and `IsSuicidal` read the other classifications. A hero is `unit is Hero` |
| `FoodUsed`, `LiveAttackCooldown`, `AcquireRange`, `IsRanged`, `IsMelee`, `AttacksGround`, `AttacksAir` | read from the game now: `IsMelee` is the melee attacker kind (UNIT_TYPE_MELEE_ATTACKER), `AttacksGround` and `AttacksAir` the kinds for an attack that reaches ground or air (UNIT_TYPE_ATTACKS_GROUND, UNIT_TYPE_ATTACKS_FLYING); the food the unit uses; the seconds between its first weapon's attacks, which attack speed bonuses do not shorten; how far it looks for an enemy when idle (`AcquireRange` is also set, [below](#weapons)); whether it attacks from range. A standard class's `AttackCooldown` and `AcquisitionRange` are its type's, as an ability's `Cooldown` stands beside its `LiveCooldown`. The attack range is `Get(Stat.AttackRange)` |
| `IsSpellImmune`, `LiveCollisionSize`, `IsSelectable` | read from the game now: spell immunity (`UNIT_TYPE_MAGIC_IMMUNE`: Spell Immunity, Avatar, a Serpent Ward), the size of the collision circle (`BlzGetUnitCollisionSize`, 31 on a footman; a standard class's `CollisionSize` is its type's, as `AttackCooldown` stands beside `LiveAttackCooldown`), and whether a player can select it (`BlzIsUnitSelectable`; what it reads for a Locust or hidden unit is not checked in the game). All false or 0 once the unit is gone |
| `Serial` | the number Moonwell gave the unit as it took it in: 1 for the first, 2 for the next, never given twice in a game and the same on every machine, kept after the unit is gone; for ordering and keys where a handle will not do |
| `RallyUnit` | the unit a building's rally point is set on (`GetUnitRallyUnit`); null when it is on the ground, not set, or the unit has gone. Set it with `OrderOn(Orders.SetRally, target)`. Not for `Local.For` |
| `IsUnderConstruction` | whether a building is being built, from the game's construction events: true from the start of the construction until it finishes or is cancelled. The game has no read for it, so Moonwell keeps it from the events: the build sees a read in the map's code and listens for constructions from the map's start, so the first building reads true too. It reads false inside `OnUnitCreated` and the building's `OnCreated`, as the game's enter event for a worker's building comes before its construction start (seen on 0.45.0): read it from `OnConstructionStarted` on. Not for `Local.For`; a direct read is not checked in the game |
| `AddKind(kind)`, `RemoveKind(kind)` | add or take off a classification (`UnitAddType`, `UnitRemoveType`), as `UnitKind.Summoned` for a summon; a timed life's effect on a removed kind is not checked in the game |
| `Replace(typeId, scope, state)`, `Replace<T>(scope, state)` | puts a unit of another type in this one's place as `ReplaceUnitBJ` does: a new unit for the same owner, place and facing; a mine's gold, and for two heroes the experience (no effect) and the items, in slot order, go across; any unit's 3.0 equipped and bag items go across too (since 0.47.0): equipped by the new unit, and the bag items put in its bag, when it has both the equipment slots (`AEqu`) and the bag (`AIni`; a unit wears nothing with one alone, seen 12-14), and left on the ground at the old unit's feet when it has not (a bag item goes in by being equipped and unequipped, so the equip and unequip reactions run; not seen in the game); then life and mana by `ReplaceState` (`Relative`, the same share of the most, is the default; `Absolute`, the old numbers held to the new most; `Defaults`, as the new type is made; `Maximum`). For a hero the state is set after the experience and items, where `ReplaceUnitBJ` sets it before, so its share drifts there (0.55 for 0.50 at level 2) and an absolute life is held to the level 1 most (seen 12-13); the old unit is removed. Returns the new unit, or null when this one is gone. Abilities, damage, armor and move speed are the new type's (seen 12-06). The blighted gold mine special case and a hidden old unit (the BJ kills it first) are not made or checked |
| `Unit.Preload(typeId)`, `Unit.Preload<T>()` | has the game load a unit type by making a unit of it at (0, 0) for Neutral Passive and removing it in the same instant; Moonwell takes none of it in, so no `OnCreated` or `OnUnitCreated` runs. False when the game makes none. Do it while the map loads. In one game of 15 minutes a worker's first `Build` of a type the game had not seen took 58 ms at the start and 382 ms at about 10 minutes; with the race's 28 unit, hero and building types preloaded, the longest `Build` took 13 ms, and the loading took about 4 s longer (Reforged graphics, one game each, not repeated). Preload what `Build`, `Train` and the template's race of units will make |
| `Resources` | read and set; the gold a gold mine holds; a mine made in play starts with its Gold Mine ability's Max Gold |
| `CanCast<StormBolt>()`, `CanCast(id)` | whether the unit could cast the ability now: it has it, it is not disabled with `Disable`, its cooldown is over and its mana is at least the cost, all read from the game; a stun, a silence and the range to a target are not asked |
| `CanAttack(target)` | whether an attack ordered at the target would start, as the game decides it: an enabled weapon's Targets Allowed takes the kind the target is targeted as (ground, air, a structure, a ward), invulnerable or not, a hero, a machine, a sapper, an ancient, each read live. An ordered attack takes a unit of any owner, the unit's own too, whatever the list names, and never a corpse. An ethereal unit attacks nothing, an ethereal target takes only a magic attack, and a spell-immune one any but a magic attack. False for a unit with no attack and for itself; range, sight and a stun are not asked |
| `IsHidden`, `IsInvulnerable` | read and set; `IsHidden` is `ShowUnit` (a hidden unit is not drawn or selectable and blocks no unit; region events do not fire for hiding or showing, and a unit in a transport stays aboard; Moonwell's speech, pushes and interactions skip it), `IsInvulnerable` is `SetUnitInvulnerable` (`Kill()` and `Life` still kill) |
| `HasCollision` | read and set, true unless set: `SetUnitPathing`. The game has no read for it, so the unit's object keeps the last value set; a unit taken from a pool has it on again |
| `IsFlying`, `IsGround` | read from the game now: `IsUnitType` flying and ground |
| `LiveDefenseType` | the unit's defense type as a `DefenseType`, read from the game now and set for good (`UNIT_IF_DEFENSE_TYPE`), not for one hit as a damage reaction's `hit.DefenseType` is; a standard class's `DefenseType` is its type's, as its `AttackCooldown` stands beside `LiveAttackCooldown` |
| `LiveArmor` | the unit's armor as the game reads it now (`BlzGetUnitArmor`), items, auras and stats included, and set as the unit's own base armor (`BlzSetUnitArmor`); a standard class's `Armor` is its type's. See [the game's stats](stats.md#the-games-stats-and-owning-one) for how it sits with `Stat.Armor`; in a simulation it reads the armor the world gives the unit |
| `Bounty`, `LumberBounty` | read: what the unit awards for its death as the game holds it now, each a value with `Base`, `Dice` and `Sides` (the award is the base plus that many dice of that many sides); 0 once the unit is gone. In a simulation they read the unit type's object data on .NET, else 0 |
| `ResetCooldowns()` | ends the cooldown of every ability the unit has, and of its items' (`UnitResetCooldown`); the game leaves 0.01 s on an ability that was cooling (seen 11-21) |
| `Expire(seconds)` | the game's timed life and its bar (`UnitApplyTimedLife`, `BTLF`) on any unit, as a summon has: when it runs out the unit dies with no killer, so `OnDeath` and the death reactions run. The unit reads `IsSummoned` from then on; a second call does not restart the time, as the unit dies at the earlier of the two ends; 0 or less does nothing |
| `IsPaused`, `Scale`, `FlyHeight` | read and set; a paused unit takes no orders but still animates; `Scale` reads its type's scale until set (outside `Local.For` the data's, the same on every machine: a footman's 0.8, also in Classic graphics, and 1.0 with `StockAssets.Classic`; inside it the machine's own, see [what the game keeps for each graphics mode](objects.md#what-the-game-keeps-for-each-graphics-mode)); `FlyHeight` also lifts a ground unit |
| `Name` | read inside `Local.For` only (each player's language), set anywhere outside it |
| `GivenName` | the last name the map set, empty when none; the same on every machine, read anywhere (since 0.38.0) |
| `Icon` | its type's icon path, read inside `Local.For` only, as the game picks a type's icon by each player's graphics mode (the game's Phoenix names one icon for Reforged and another for the other modes); declared with `Default.Icon` in its class's constructor, as the game has no icon per unit |
| `Tint(red, green, blue, alpha)` | colours the model, each value clamped to 0-255; an alpha of 0 makes the unit's portrait black too, where a `Scale` of 0.01 hides the model and keeps the portrait |
| `SetTeamColor(PlayerColor.Blue)` | draws the model's team-coloured parts in that colour, whoever owns the unit; nothing to read back; a new `Owner`, or a set of the owner's `Color`, gives it that player's colour again |
| `PlayAnimation(name)`, `QueueAnimation(name)` | as an effect's ([below](spells.md#special-effects)); it plays once, then an idle unit stands; a walking unit keeps walking and only stutters; a name the model lacks plays its stand, and a name picks no variant (`"attack 2"` is any attack) |
| `PlayAnimation(index)` | by the animation's index in the model, from 0: the one way to pick a variant; indices differ between models |
| `AnimationSpeed` | read and set, 1 unless set; 0.5 plays at half speed, 0 holds the unit still mid-animation |
| `AddAnimationTag(tag)`, `RemoveAnimationTag(tag)` | `AnimationTag.Defend`, `Alternate`, `Gold`, `Lumber`, `Slam` (since 0.48.0), `Work`, or any tag the game takes (`"upgrade first"`): the unit's animations play with it until it is removed |
| `Order(order)`, `OrderAt(order, x, y)`, `OrderOn(order, target)`, `Stop()` | orders by the game's order string, `Orders.Move` and the other constants, or a spell's (`"holybolt"`). In the game, `OrderAt("smart", ...)` / `OrderAt(Orders.Smart, ...)` returns false even though the unit takes the order, in a simulation too (seen 12-15, an idle footman) |
| `Order(id)`, `OrderAt(id, x, y)`, `OrderOn(id, target)` | the same by the game's order id (`unit.OrderOn(852004, item)` moves a carried item to slot 3), for an order that has no order string. `Orders.NameOf(id)` gives the string of an id that has one, "" when the game has none |
| `Order<T>()`, `OrderAt<T>(x, y)`, `OrderOn<T>(target)` | orders the unit to cast its own ability class `T` by the order registered for it ([Ordering a spell from code](spells.md#spells)); false when the unit lacks the ability or no order is known |
| `Queue(order)`, `QueueAt(order, x, y)`, `QueueOn(order, target)`, each also by id | queue an order (`BlzQueue...OrderById`), giving the game's answer; false, with no call to the game, once the unit or the target is gone, and for an order string the game has no id for (the game's calls take ids only). **From code the game puts it in front**, not behind as a Shift-click does: it starts at once, and the order the unit was on comes back after it, each with its order event. To walk points 1, 2 and 3: `OrderAt` 3, then `QueueAt` 2, then 1. A queued attack on a living unit drops the orders behind it; an attack queued on a dead unit goes to its place. The order that comes back runs `OnOrdered` again (the game fires its event), and counts as given by code when it was, so full control does not take it for a player's |
| `ClearOrders(queuedOnly = false)` | clears the unit's orders (`BlzUnitClearOrders`), with no order event: `ClearOrders(true)` those waiting only, the order it carries out going on; `ClearOrders()` that one too. Nothing once the unit is gone |
| `Build<T>(x, y)`, `Train<T>()`, each also by type id | order a worker to build and a building to train (the first of a type the game has not loaded can take a moment: `Unit.Preload` below), giving the game's answer: no for a place where the building can't stand, a type it can't build or train, and, for a training, too little gold or a queue of seven. A build with too little gold is answered yes, but the worker doesn't go: its `CurrentOrder` reads "" just after. Each `Train` is one more unit. `Research<T>()` (since 0.47.0, `T` an upgrade class) orders a building to research an upgrade by its id, as `Train` does a unit; the answer for too little gold or an upgrade the building lacks has not been checked in the game. `Cancel()` (since 0.50.0) orders a building to cancel what it is doing, the game's order 851976 (the string "cancel" is no order, so `Order("cancel")` answers false): seen answering true for an upgrade of the building's own (75 % of the cost back), a research in progress (all back), a unit in training (all back) and a construction (75 % back, the building gone); with several units queued each cancel takes the last entry of the queue (a Footman, a Rifleman and a Knight queued in that order: 245 back, then 205) and the first-queued unit is the one trained; an idle building answers true and nothing happens, and a unit that is no building (a walking Footman) answers false and keeps walking (all seen 12-14); what it cancels when a building does several kinds of these at once was not seen |
| `UseItem(item)`, `UseItemAt(item, x, y)`, `UseItemOn(item, target)` | use an item the unit carries, as a click on it does, giving the game's answer; false once the unit, the item or the target is gone. The game's answer for `UseItemAt` can be false although the use follows (seen once, wards at a place, 12-14) |
| `CurrentOrder`, `LastOrder`, `Reissue()` | the name of what the game says the unit does now, "" when idle, a building's id (`"hhou"`) while a worker goes to lay it down; the last order worth giving again (below); gives it again |
| `InventorySize`, `ItemIn(slot)`, `Give(item)`, `Give(item, slot)`, `Drop(item)` | the inventory, slots from 0; `Give` and `Drop` run the pick-up and drop reactions inside the call; `Give` answers false, with no reaction, for a full inventory; giving an item the unit holds runs a drop and then a pick-up, but giving it into a slot only moves it, swapping with the item there |
| `AddAbility<T>()`, `RemoveAbility<T>()`, `HasAbility<T>()` | give an ability at level 1, kept through a morph (`AddAbility<T>(permanent: false)` leaves it unkept, and a morph takes it away), and return its object; take one, its type's own too; whether the unit has it, a carried item's included. Each takes an id too |
| `CastOn<T>(target, scope)`, `CastAt<T>(x, y, scope)` | cast a real spell for the unit through a hidden dummy ([below](spells.md#casting-real-spells)) |

A tag stays until it is removed, so one that picks an attack variant is armed before the swing and taken off after it:
on a hero whose model has `Attack Slam` animations, `unit.AddAnimationTag(AnimationTag.Slam)` in the reaction to a
landed hit makes the next attack play the slam (seen 0.46.0), and `unit.RemoveAnimationTag(AnimationTag.Slam)` in the
reaction to the next hit, and on death, puts the normal attack back.

`unit.AddAbility<Smite>().Level = 3` gives an ability and sets its level. A level the ability doesn't have is kept
between 1 and its last, as the game does, and a development build reports that. A level set on an ability the unit
lacks does nothing, as the game's `SetUnitAbilityLevel` adds nothing, and every build reports it (a release build's
screen line names the call and leaves the reason to `log.txt`): `AbilityOf<T>()` is the object of an ability the
unit may not have learned, and `AddAbility<T>()` gives it, so a map that restores levels from a save calls
`AddAbility` first when `HasAbility<T>()` is false. `ability.LiveLevelCount` is how many levels the ability has on
the unit, read from the game (0 when the unit lacks it), so `ability.Level = ability.LiveLevelCount` is the last
level; a declared ability's `LevelCount` is its type's. Removing an ability ends a cast of it that is
running, and adding it back clears its cooldown.
`ability.Disable()` greys the ability's button and stops it being cast until `Enable()` (`BlzUnitDisableAbility`);
`Disable(hideButton: true)` hides the button too, and `ability.Disabled` reads what was last set, as the game has no
getter. `Ability.SetButtonPosition(abilityId, column, row)` (or `SetButtonPosition<T>(column, row)`) moves the ability's button
on the command card for every unit that has it (`BlzSetAbilityPosX` and `PosY`), and `ability.ButtonColumn` and `ButtonRow`
read it; whether a button already on a card moves at once, and whether the change shows on every machine or must be made
inside `Local.For` for one player, are not checked in the game. Nothing of the ability is lost while it is disabled, and `CanCast` reads false. The game forgets the disable when
the ability leaves the unit (seen 12-09): `RemoveAbility` sets `Disabled` back to false, but a native that takes the ability
away leaves it reading true. In a simulation `LiveLevelCount` reads the count the world was
given (`SetLevelCount`), else, on .NET, the ability's object data (a declared `LevelCount`, a standard ability's own),
else the level the ability has, and a disabled spell is not played. An ability whose object data has `HeroAbility`
is a hero skill there with nothing marked (since 0.55.0), so `hero.AddAbility<T>()` and `Level = 3` run `OnLearned`
at levels 1, 2 and 3, and `RemoveAbility` runs `OnLost`, as the game does.

`OnOrdered(Order order)` on a unit's class and its components, and `OnUnitOrdered(Order order)` on game and player
components, hear each order a player or code gives (code's inside the call), before the unit carries it out:

```csharp compile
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
  pause begins and when a unit is loaded; those run nothing. The end of a pause made through `Unit.IsPaused` is not heard
  either: the game gives that undefend about 0.01 s later (seen 12-09), when the unit reads as it does for a player's,
  so Moonwell drops an undefend within 0.05 s of its own un-pause (a player's undefend that close to one is lost too). A
  raw `PauseUnit` in map code, bypassing Moonwell, can't be tracked, and its undefend is heard. A unit given to another player also gets it, after
  its owner change, and that one is heard.
- `LastOrder` keeps the last three orders worth giving again (moves, attacks, right-clicks, patrols, holding position,
  spells; not stops, harvests, builds, repairs, toggles or items), each reaching the one before with `Previous`; an
  order that repeats the last takes its place. An order's `Target` is null once its target has ended, so a unit's last
  orders keep no ended unit alive. `Reissue()` gives the last again, after a knockback say; a spell already cast is
  not cast again. A map listens for orders only when its code writes an order reaction or reads `LastOrder` or
  `Reissue`; a [fast simulation](simulation.md#fast-simulation) always does.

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
to 5400 for level 10. The build gives the map's own to the runtime, and `Hero.MaxLevel` and
`Hero.ExperienceFor(level)` read them (since 0.57.0). In a simulation they are what the map's last build wrote
(see [Fast simulation](simulation.md#fast-simulation)), so `SetLevel(14)` stops at 10 in a test until the map has
been built and the tests compiled again after `MaxHeroLevel` changed, and a development build says so.

A kill of a creep gives a hero less experience the higher its level. The game's `HeroFactorXP` is 80, 70, 60, 50 and 0
percent for a hero of level 1, 2, 3, 4 and 5 and up, and it cuts the experience of a kill of a unit of Neutral
Aggressive, Neutral Victim or Neutral Extra, a unit or a hero alike (seen on 3.0.1.24371): a Forest Troll, a unit
worth 40, gave a hero of level 1 32 and one of level 4 20, and a hero of level 5 or more got nothing. A kill of a unit
of a player gives the whole share at any hero level below the top one: a Footman of Player Two gave a hero of level 1,
3 and 5 the full 40, a level 3 hero of Player Two 160, and a unit of Neutral Passive gave none. The owner when the
unit dies decides: a Footman given from Neutral Aggressive to Player Two before it died gave 40 to a hero of level 1,
3 and 5, and one given the other way the cut 32, 24 and none. A hero at the top level (10 as standard) gets nothing
more. The experience of a kill is split equally among the heroes within 1200 of the dead unit first, and for a creep
each share is cut by its hero's percent after, so a hero of level 5 beside one of level 4 takes a share and gets none
of it, where beside a player's Footman heroes of levels 5 and 1 got 20 each. A share that takes a hero up a level is
cut by the old level's percent up to that level and by the new level's for the rest when the unit was a creep's (190
and a troll's 40 made 219), and comes whole when it was a player's (190 and a Footman's 40 made 230). A higher
`MaxHeroLevel` changes none of it: with 20 a hero of level 5 still got nothing from a troll, so a map whose heroes go
on to level 20 on what they kill sets `HeroFactorXP` too, in the same `war3mapMisc.txt` under `[Misc]`:
`HeroFactorXP=100` gives every level its whole share (a list gives one percent for each level, and the last holds for
the rest; the game's own melee constants use the single 100, not measured here). The build says so once when the file
raises `MaxHeroLevel` and leaves `HeroFactorXP`; a map that gives all its experience with `AddExperience` can leave
it. A kill of a summoned unit, or of one with a timed life, gives half, a creep's or a player's (a footman's 40 gave
20, a water elemental's 85 gave 42). A unit killed with `Kill()` or by its timed life gave no hero anything, and nor
did a hero killed so, whoever it belonged to and wherever the heroes stood. A hero of an ally within the same range
shares the base as the killer's own heroes do when the killer's player gives that ally Shared Experience
(`Alliance.SharedXp`, which a `Team` gives): a level 1 hero and an ally's beside it got 16 each from the troll, where
the hero alone got 32, and an ally's hero beside a footman got the 32. Only when the ally gives it, or neither does,
the ally's hero gets none and takes no share, and nor does a dead hero. When none of those heroes is within the range,
the base is split among all of them wherever they are (two heroes 1,500 and 2,500 away got 16 each, one alone 2,500
away got 32). A killed level 1 hero of a player gave a level 1 hero 100, whatever its Stats - Level
(`ulev` 5, 1 and 9 alike). A [simulation](simulation.md#fast-simulation) plays all of this.

| Item | |
|---|---|
| `Charges`, `Owner` | read and set; 0 charges leaves the item in place; `Owner` is the player the item belongs to: each pick-up makes it the carrier's player, and a drop leaves it |
| `Name` | its type's name until set; read inside `Local.For` only (each player's language), set anywhere outside it: it renames this item only; the name every item of the class starts with is `Default.Name`, set in its class's constructor |
| `TooltipText`, `TooltipExtendedText` | the text of its button and the text its inventory slot shows, since 0.59.0; its type's until set (a shop's "Purchase ..." for the button); read inside `Local.For` only, set anywhere outside it for this item only: a piece with rolled bonuses shows its own, another item of the type keeps the type's. A set lasts through a pick-up, a drop and a change of charges; a save is not measured |
| `Item.InRange(x, y, radius)`, `Item.InRect(left, bottom, right, top)` | the items lying on the ground there, as a new list, or into a list you keep as `Unit.InRange` does, with the same last argument, a filter; an item counts by its place; one a unit carries is not in it; not for `Local.For`. For where a unit can stand, `Terrain.CanStand` (Moonwell.Terrain) is the walkability check |
| `X`, `Y` | read; `PlaceAt(x, y)` (since 0.67.0; `MoveTo` before) goes to a pathable spot; while a unit holds the item, in its inventory, bag or equipment slots, they read the unit's place |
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
| `IsHidden` | read and set, as on a unit (since 0.67.0; `Show()`, `Hide()` and `IsShown` before): a hidden destructable keeps its life and is still found |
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

### A unit that walks away when it is hurt

A unit that cannot fight back walks away when it is hurt by code. A unit hit by `source.Damage(...)` (the game's
UnitDamageTarget) from an enemy it does not fight back against walks straight away from the source, 290 for each
hit: that is a unit with its attacks off (`weapon.Enabled = false`, or `Default.AttacksEnabled = AttackBits.None` in
its class), or any unit hit by a source with Locust, as Moonwell's dummies have. Hits while it runs do not lengthen
the run, and a hit after it has stopped starts another (seen on 3.0.1.24371, a footman with its attacks off hit
every 0.5 s: it ran 290, stopped, and ran again at the next hit). A footman with its attacks on went towards the
enemy hurting it, and a farm stayed where it was.

So a target dummy that stays under fire is a building, or a unit whose `Life` is lowered in place of `Damage`
(`unit.Life -= 4` moved a unit with its attacks off not at all in eleven hits; it runs no damage reactions and no
armor). A unit of `Default.Speed = 0`, one on hold position (`unit.Order("holdposition")`) and a paused one
(`IsPaused`) stayed where they were and idle, and so did one hit for 0. An invulnerable unit hit for more than 0
runs, its life unchanged. A worker (a peasant) hit by code walks about 285 away from the source whether its attacks
are on or off, and does not fight back, nor attack the source when it stands idle again.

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

```csharp compile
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
