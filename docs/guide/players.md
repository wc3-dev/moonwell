# Random numbers and players

[Guide](../guide.md)

## Random numbers

`Game.Random` draws from the game's own random generator, the one every machine shares: `Game.Random.Int(1, 6)` (both
ends included), `Real(0f, 1f)`, `Chance(0.25f)` (true one time in four), `Angle()` in degrees, `Pick(list)` and
`Shuffle(list)`. `Real` draws through `GetRandomInt`; `Game.Random.NativeReal(low, high)` draws through the game's `GetRandomReal` instead, for a port that must replay the game's own real draws (on a `new Dice(seed)` it is `Real`). `Pick(list)` draws once (`Int(0, list.Count - 1)`), unlike Blizzard's `ForcePickRandomPlayer`, which draws once per force member and consumes more RNG calls on the same seed. `new Dice(seed)` is a generator of its own with the same methods: the same seed gives the same numbers
in every game and in .NET tests, for a level built from a seed. Neither may be used inside `Local.For`, where only one
machine would draw (MW0001), and `new Random()` without a seed is refused everywhere (MW0038).

`Pick(list, item => item.Weight)` (since 0.60.0) picks as likely as an item's whole-number weight is a share of all the
weights, with one draw (`Int(1, sum)`); the same seed gives the same item on every machine. An item of weight 0 is
never picked. A weight below 0, a list where no item has a weight above 0, and weights that add up to more than
2147483646 throw an `ArgumentException`, as an empty list does. The function is called for each item as the pick is
made, so it should give the same number each time. Weights in fractions are not taken: scale them to whole numbers.

```csharp
var spawn = Game.Random.Pick(spawnPoints);
var drop = Game.Random.Pick(loot, entry => entry.Weight);
if (Game.Random.Chance(0.1f)) Game.Print("A rare creep appears.");

var level = new Dice(seed: 1234);
var rooms = level.Int(5, 9);
```

## Players

`Player.One` to `Player.TwentyFour` are the player slots, as the lobby numbers them; `Player.Get(slot)` takes the
slot from 0, so `Player.Get(0)` is `Player.One`. A slot is not a colour: a map can recolour its players. `Player.Red`
to `Player.Peanut` are whoever in the game has that colour, and `Player.ByColor(color)` the same for a colour in a
variable: the first in slot order, or null when nobody in the game has it, so check before using one.
`Player.NeutralAggressive`, `NeutralPassive`, `NeutralVictim` and `NeutralExtra` are the neutral players, and
`StartX` and `StartY` a player's start location.

`player.Print("Kills: 3")` shows a line to one player and `Game.Print("Wave 2")` to everyone; both take a time on
screen, `seconds: 10f`. The game's own kinds of message have their sounds: `player.Hint("Press F to open the shop")`
and `player.Warning("The boss wakes")` show as the game's hints and warnings, for the game's own time or for the
`seconds` they are given (`player.Hint("Press F", seconds: 5f)`), and `player.Error("Not enough mana.")`
like its errors: the same letters and colour, with the error sound, one line above the game's own error line (as low
as a message goes), and kept in the message log (F12). It is not allowed inside `Local.For`, as the sound is made on
every machine. `player.ClearMessages()` clears the player's screen. A team has `Print`, `Hint`, `Warning`, `Error` and
`ClearMessages` too, for each of its players. `Game.Log("wave 2 started")` writes a line to the log file instead (under The build). `Package.Version` is the version of Moonwell the map is built with. `Gold`, `Lumber`, `FoodUsed`, `FoodCap`, `FoodCapCeiling`, `GoldGathered`, `LumberGathered`,
`GoldUpkeepRate` and `LumberUpkeepRate` are the player's own: `player.Gold += 25`. `HeroTokens` (the free heroes an
altar still gives) and `MaxHeroes` (how many heroes the player may have, `Player.NoLimit` unless set) are read and set
too. `GivesBounty` (since 0.47.0) is whether the player's units give their killer the gold of their bounty: a unit of a
player slot gave 0 gold when killed in the game while the experience came, and only Neutral Aggressive gave it (seen on
0.45.0), so `player.GivesBounty = true` is what a map that wants a slot's units to pay sets; that setting it does this has
not been checked in the game.

`player.GoldSpent` and `player.LumberSpent` are what the player spent in the game, for a run's stats or an AI that
weighs them against `GoldGathered` and `LumberGathered`; they are only read. A map pays for them only when its code
names one of them: then the build has the game tell every change of each player's gold and lumber from the start, and
every unit order, unit death, construction start and cancel, and a map that names neither has none of that. How they
count:

- The game tells each change of a player's gold and lumber but not why, so every fall counts: buildings (paid when the
  build is ordered, before the builder walks there), training (a queued unit too), research, upgrades, a hero's
  revival, hired units, bought items, and repairs, also a second builder's. A fall made by setting `player.Gold` or
  `player.Lumber` does not count. One made by the natives or `AdjustPlayerStateBJ` does, and gold sent to an ally would
  too.
- Refunds are taken off: those of a cancelled building, upgrade, training, research or altar revival, and those of the
  training, research or revival in a building that dies. The game gives no reason for these rises either: Moonwell
  takes a rise for a refund when it comes in the same instant as a cancel event of the player's, or before the death of
  one of its buildings in the same instant. Until that instant ends a total may still hold what was refunded, and a
  bounty or other income that comes then may be taken for one. What workers gather is not.
- A build that never starts is refunded in full, with no event: its builder is stopped, sent elsewhere, given another
  build, killed or removed, or its site is taken. So Moonwell remembers what each build order cost until construction
  starts, and takes a rise of exactly that gold, then exactly that lumber, for its refund. It forgets the cost within
  0.25 seconds once the builder is dead, removed or another player's, or its player has left. Income of exactly the same
  amounts in between is taken for the refund, and the real one is then missed. A refund names no builder, so it takes
  the oldest build of its cost; but the game gives the builder's own event right after the refund, in the same instant
  (its stop, move or pause order, the stop it gets when given to another player, or its death), and when that event
  names the builder of another waiting build of the same cost, that build is the one refunded and the oldest waits
  again. A builder that is removed gives no event: then the oldest stays taken, and if that was another builder's, its
  own refund is missed. Of two refunds of one cost that come before their builders' events, only the second is
  matched to its builder. A player that cannot pay for
  a build and spends in the same instant may have that spending taken for the build's cost.
- A cancel event claims its own refund, so a cancelled unit's, research's or revive's refund (which comes after the
  event) or a building's or upgrade's (which comes before it) that is exactly the cost of a build that never started
  leaves that build waiting, and the build's own refund is found. A hero trained with a token costs no gold and its
  cancel gives the token back, so a rise of the player's hero tokens is that cancel's refund, before the event or
  after it, and a build's refund in the same instant is the build's. Of two builds with the same cost that wait, a
  refund takes the oldest off. The refunds of the queued units and research of a building that dies (no cancel event
  follows) come before its death: a build they took off the list is put back when the death comes, and so is a build
  whose own refund came in the instant of any building's death. What is still missed: a token's rise that comes after
  a build's refund in the instant of the cancel, which leaves that build waiting.
- Refunds with no such event are not taken off: those of a building that is removed or changes owner with something in
  its queue, and of a hero that `hero.Revive` revives while an altar does.
- Other income takes nothing off: items sold back, gold and lumber items, bounties, Pillage and Unsummon. Upkeep is no
  spending: the gold it takes never reaches the player, and `GoldGathered` leaves it out too.
- Each total starts at 0 as the map loads, and never goes below 0.
- The totals are not checked in the game for upkeep, Pillage, items from the player's own Arcane Vault, a second builder
  helping, `hero.Revive` while an altar revives the hero, gold sent to an ally, builds queued with Shift, builds ordered
  on a target instead of a place, a builder that changes owner or whose player leaves, buildings killed in combat (the
  check killed them by code), buildings killed with a hero in training or several kinds of work queued, other income
  that matches a refund or comes in the same instant as one, or Reforged graphics.

`player.Units` is a new list at each read of the player's living units, in the game's order: hidden ones too (inside a
transport), Moonwell's dummies left out. It takes in a unit Moonwell has not met yet, so it is not for `Local.For`.
`Unit.InRange(x, y, radius)` is the units near a place, in core with no package: it asks the game (the game's
`GroupEnumUnitsInRange`) at each call, so it is always current, and takes in a unit Moonwell has not met, as `Unit.Of`
does (not for `Local.For`). `Unit.InRange(x, y, radius, list)` fills a list you keep, cleared first, and gives the count;
both take a last argument, a filter, `u => u.IsAlive && player.IsEnemy(u.Owner)`. A unit counts by its origin, not its
size (`IsUnitInRangeXY` is the one that adds the size). Corpses that are not yet gone are in it, so filter with
`IsAlive`; a unit inside a transport, a Locust dummy and a unit hidden with `ShowUnit` are not (seen 12-04). Use it for a one-off query or a few at long intervals
(a cast, a click, a timer that ticks each second), and for a map that uses no `Find` or `Interact`. Use `Find.InRange<Unit>`
(Interactions package) for many reads a tick, for a Vector2 or other shapes (`InRect`, `InPolygon`, `Closest`), and
where every unit is tracked anyway; it keeps living, shown units in a grid and gives them in the grid's order, and the
first ask takes in every unit of the game. `player.Units` lists one player's units instead.
`player.Sees(unit)` says whether the player sees the unit now, so that its units may target it: no fog, black mask or
invisibility hides it from the player. `player.Sees(x, y)` says the same of a place on the ground (no fog or black
mask over it), for a cast the map refuses on ground the player cannot see. `player.IsObserver` is true for an
observer, and `player.Difficulty` is how hard the game's AI plays a computer's slot (`AIDifficulty.Easy`, `Normal` or
`Insane`), null for a slot no computer controls.

`viewer.ShowChat(from, line, channel)` shows the viewer a chat line as if the player `from` had sent it, with that
player's name and colour and the channel's tag (`ChatChannel.All`, `Allies`, `Observers` or `Private`, `All` unless
given), through the game's `BlzDisplayChatMessage`. The line is the text as given. It shows on the viewer's machine only,
reaches no chat listener and changes nothing in the game, so it is safe anywhere, as `Print` is; `Print` shows no sender.

`Player.Playing` is every player in the game, people and computers, and `Player.Users` the people:
`foreach (var player in Player.Users)`. `player.SlotState` is `Empty`, `Playing` or `Left`, and `player.Controller`
says who plays it. A slot nobody plays reads `Empty` with no controller; a computer's slot read `Playing` in every
map built to try it, melee or not, with one team or many. A computer the game did not seat is not in `Playing`, so
count the computers the map seats with `Player.Playing`, not with the slots of its info.
`OnLeave(Player leavingPlayer)` runs on the game's components, then the leaving player's.

`Name` and `Color` are read and set, and `Race` read; setting `Color` also recolours the player's units. `Team` is the
player's team: the map's own (under The map's settings), or, in a map without `Slots`, one named after the game's team
number ("Team 1"). `player.Team == Arena.West` compares, and `team.Players` is the team's players in the game. Setting
`Team` moves the player: it becomes an ally of the new team's players, with the team's shared vision and control, and an
enemy of the old team's, both ways. A team no slot names is refused. `player.SetTeamNumber(number)` is the game's own
`SetPlayerTeam`: it changes the number and no alliance (seen 11-06), for a map that sets its alliances itself.
`player.SetController(controller)` is `SetPlayerController`: only the controller changes, and what the game does with a slot
that was a person's or an empty one is not checked in the game. A neutral end of the game for one player is `player.Draw()`,
and for everyone `Game.Draw()`.

**Victory and defeat.** `player.Win()` and `player.Lose("Your hero has fallen.")` take one player out, as World Editor's
Victory and Defeat do, and the others play on. A person sees the victory or defeat box, which pauses a single-player
game. The victory box's Continue ends their game with the score screen: `Win(scores: false)` leaves the scores out, and
`Win(dialog: false)` ends it at once. The defeat box shows the message, or the game's own words without one, and offers
Restart in single player. A loser's slot turns `Left` and a winner's stays `Playing`; the units of both stay, and
neither runs `OnLeave`, which is for a player who quits. `Game.Over(Arena.West)` ends the game: the team's players in
the game win and everyone else in it loses, the losers first; `Game.Over(player)` has one winner. A player who has won
or lost already is left as they are, and a second `Win` or `Lose`, or one for a player not in the game, is refused.
A slot the map seats a computer in without a player is played by the map and takes a result as any player does (its
victory or defeat event fires, and the person sees "was victorious" or "was defeated", seen 12-04); a slot nobody plays
is refused. `player.Draw()` ends one player's game as neither winner nor loser (as `RemovePlayerPreserveUnitsBJ` with a
neutral result does): the slot turns `Left`, the units stay, and `OnLeave` does not run. The person who drew sees a
"Game over." box with OK and the line that they left, and the game runs on behind it (seen 12-04). It is also the call to end one person's game and keep their units. `Game.Draw()` does it for everyone in
the game who has no result yet, and `player.HasDrawn` reads it. In a game with one person the victory and defeat boxes
pause the game, as the game's own do. `Game.PauseOnResult = false` has the game's functions act as in a game of several
people, so the "was victorious" or "was defeated" line shows too, but it does not stop that pause: a shown dialog pauses a
single-player game (seen 11-07), and the result boxes are dialogs, so the person's own box still stops it (seen 12-04). The person's
own `Lose` box is unseen with `PauseOnResult = false`, and is expected to stop the game the same way. To keep the game
running, let the map show its own result with frames and call `Win` later; `Win(dialog: false)` shows no box but ends
the person's game at once. `player.Draw()` keeps the game running behind its box.
`player.HasWon` and `player.HasLost` read the result a player took through Moonwell; the game has no read of a result,
so a victory it gives by itself is not seen. The game and the players are not scopes to end: `Game.Instance.End()` is
refused.

`Command("zoom", (player, rest) => ...)` on a scope hears a chat command: a line a person types that starts with `-zoom`,
in any case. `rest` is what follows, trimmed, so `-zoom 2000` gives `"2000"`. It runs on every machine, as chat reaches
them all, and ends with its scope, or when the `ChatCommand` it gives back ends. A chat line holds 127 characters. A
name that is empty, holds a space or starts with the dash is reported and refused in every build, and a development
build notes `debug`, `step`, `speed` and `stats`, the debug mode's own commands, since both would run there. The note is
one plain line, shown once ("Moonwell: -help is the map's command; the debug -help steps aside in this development build"),
not a failure: the map's command runs and the debug one steps aside (since 0.38.0; before it the line was a red failure).

A command hears the whole word after the dash. `Command("rr", (player, rest) => ..., new CommandOptions { Prefix = true })`
hears every word that starts with its name: `-rr`, `-rr1` and `-rr 5` give `rest` as `""`, `"1"` and `"5"`, and
`-pg3` for `Command("pg", ..., prefix)` gives `"3"`. The name still matches in any case, and `rest` is what follows the
name, trimmed, in the case typed, so a word that holds its own arguments (`-ud1-ur-na-it7`) arrives whole after the name.

`new CommandOptions { Exact = true }` makes a command keep what was typed, for a map that cuts the line as an older
script did. The name still matches in any case (`Command("zoom", ..., exact)` hears `-zoom` and `-ZOOM`), and
`rest` is everything after the name, untrimmed: `-zoom  2000` gives `"  2000"`, `-zoom 2000` gives
`" 2000"` (the space is kept) and `-zoom` gives `""`. It combines with `Prefix`: `Command("rr", ..., exact + prefix)` hears
`-rr`, `-rr1` and `-rr 5` and `-RR1`, giving `""`, `"1"`, `" 5"` and `"1"`. Without `Exact` the rest is trimmed, so `-ZOOM 2000` and
`-zoom  2000` both give `"2000"`. The name matches in any case either way, as the game's own chat event minds no case:
a script's event for `-Abc` with an exact match heard `-abc`, and one for `-abc` without heard `-ABC rest` and
`xx-abcxx` (seen 12-04).

`Chat((player, text) => ...)` on a scope reacts to every chat line, a command or plain text, from any person, on every
machine, and ends with its scope or when the `ChatListener` it gives back ends. `text` is the line as the game gives it,
untrimmed. A line that starts with a dash reaches both kinds: the commands run first, the oldest first, then the chat
listeners, the oldest first; plain text reaches only the listeners. A handler made during a line hears from the next
line, and one that throws is reported while the rest still run. The game tells nothing of whether a line went to allies
or to all, so the listener gets no such flag: a line sent with Shift+Enter fires the same chat event (seen 12-04). The game's own chat box, its typed text and Enter, is
`player.GameUi().ChatBox` ([Frames](frames.md#frames)).
In the simulation, `world.Chat(player, text)` sends a line of either kind. The first command or chat reaction listens in all 24 slots, seated or not, so a slot seated later is heard in the simulation as in the game.

`a.MakeAllies(b)` and `a.MakeEnemies(b)` go both ways and replace what the two gave each other: `MakeEnemies` leaves
nothing between them, and `a.MakeAllies(b, sharedVision: true)` lets each see what the other sees. `a.ShowVisionTo(b)`
lets `b` see what `a` sees, `a.HideVisionFrom(b)` stops it and `a.ShowsVisionTo(b)` reads it: these go one way and leave
the alliance as it is. `a.ShareControlWith(b)` lets `b` control `a`'s units and buildings (it gives shared control and
advanced control), `a.StopSharingControlWith(b)` ends both and `a.SharesControlWith(b)` reads whether both are given;
they go one way and leave the alliance as it is. For anything finer, `a.SetAlliance(b, Alliance.Allied | Alliance.SharedControl)` sets what `a`
gives `b`, one way as the game keeps it, and `a.AllianceWith(b)`, `a.IsAlly(b)` and `a.IsEnemy(b)` read it.
The neutral players start as the game has them, in a simulation too (since 0.56.0): Neutral Passive and every player
are allies both ways, so `player.IsEnemy(Player.NeutralPassive)` is false; Neutral Victim is an ally of each
player but is given no alliance by them, so a player is its enemy; Neutral Victim and Neutral Hostile are allies;
Neutral Hostile and Neutral Extra are enemies of the players, and Neutral Extra of Neutral Hostile.

`OnAllianceChanged(Player givingPlayer, Player receivingPlayer, Alliance before)` runs on the game's components, then
the giving player's, then the receiving player's, inside the change, once for each pair whose alliance changed, made by
code, a native or the game. `before` is what was given until then, and `givingPlayer.AllianceWith(receivingPlayer)` reads
what is given now. `MakeAllies` runs it once for each way that changed, and a team move for each pair it changes. A raw
native that sets the alliance one type at a time runs it once for each type.

**Selection.** `player.Select(unit)` selects only that unit for the player, as a click does; `AddToSelection(unit)`,
`Deselect(unit)` and `ClearSelection()` do the rest. `player.Selection` is the units the player has selected, in the
order selected, the same on every machine, so it is read anywhere, `Local.For` included:

```csharp
Command("kill", (player, rest) =>
{
    foreach (var unit in player.Selection)
    {
        unit.Kill();
    }
});

public sealed class Tavern : UnitComponent
{
    public override void OnSelected(Player selectingPlayer) => selectingPlayer.Print("Pick a hero.");
}
```

- `OnSelected(Player selectingPlayer)` and `OnDeselected(Player deselectingPlayer)` on a unit's class and its components,
  then `OnUnitSelected(Unit selectedUnit, Player selectingPlayer)` and `OnUnitDeselected` on the game's components and
  the selecting player's (whoever owns the unit), run as the game's events come. Inside them `Selection` already holds
  the unit, or no longer does.
- The events reach every machine a moment after a click or a `Select` (0.1 to 0.2 s in single player, the network's
  delay online), and `Selection` follows them, so it does not hold a unit in the instant `Select` is called.
- They run as the game fires them: a click on another unit, a drag or a control group deselects every unit, then
  selects the new ones, a unit already selected among them; a click on a selected unit selects it again; a double-click
  selects each unit of its type on screen.
- The game drops a unit from a selection with no event when it dies, is removed, hidden, gets Locust, or changes hands to
  a player who does not share control: `Selection` leaves it out and no `OnDeselected` runs, so what `OnSelected` set up
  is also undone in `OnDeath` or `OnLeave`. A unit hidden and shown again in one instant stays in `Selection`, though the
  game dropped it.
- `Select` and the rest change the selection on the player's own machine only, unit by unit, as the game takes it; they
  are changes, not for `Local.For`. A dead, hidden or Locust unit is not selected. Seen in single player; with two
  players it is not checked yet.
- `OnSelectionChanged(Player player)` on the game's components and that player's runs once when a player's selection
  has changed: after the instant's events are all in, so a drag over twelve units is one change, not 24, and only when
  the units or their order differ from the last time; read `player.Selection` inside. A unit the game drops with no
  event shows at the next change.
- A map listens for selections only when its code writes a selection reaction or reads `Selection`.

`LevelOf<T>()`, `SetLevel<T>(2)` and `AddLevel<T>()` take an upgrade class;
`SetMaxAllowed<T>(1)` a unit or upgrade class, where 0 forbids it and `Player.NoLimit` lifts a unit's limit; and
`SetAvailable<T>(false)` an ability class. For an object id known only from data (an imported unit), `MaxAllowed(id)` and `SetMaxAllowed(id, max)` take the raw id and work the same way; a negative maximum reads back as `Player.NoLimit`.

### Research

An upgrade class can run code for each level a player gains, and a building hears its own research:

```csharp compile
[ObjectId("R000")]
public sealed class SharpBlades : Human.Upgrades.IronForgedSwords
{
    public override void OnResearched(Player player, int level) => player.Print("Blades " + level);
}

[ObjectId("h000")]
public sealed class Smithy : Human.Units.Blacksmith
{
    public override void OnResearchStarted(Upgrade upgrade) { }
    public override void OnResearchCancelled(Upgrade upgrade) { }
    public override void OnResearchFinished(Upgrade upgrade) { }  // after the upgrade's OnResearched
}
```

- `OnResearched` runs on every machine, once per level, in order: when the game's research finishes, and inside
  `SetLevel` and `AddLevel` for each level they raise. Lowering a level runs nothing, nor does a level set with the
  natives. `AddLevel` stops at the top level (`MaxAllowed`).
- The building's three reactions run on it and on its components; `upgrade` is the upgrade class's object, or a plain
  `Upgrade` with its `TypeId` for an upgrade with no class.
- A requirement of the map's own ("needs 10 kills") is `SetMaxAllowed<T>`: 0 hides the button, the level count shows it.

### Construction, training and deliveries

A building hears its own construction, the units it trains and the gold and lumber workers bring to it, and the map's
components hear every construction and delivery:

```csharp compile
[ObjectId("h000")]
public sealed class Mill : Human.Units.LumberMill
{
    public override void OnConstructionStarted() { }
    public override void OnConstructionCancelled() { }  // the game removes it right after
    public override void OnConstructionFinished() { }
    public override void OnTrained(Unit trainedUnit) { }
    public override void OnDelivered(Unit worker, int gold, int lumber) => Owner.Print("+" + lumber);
}

public sealed class Tally : GameComponent
{
    public override void OnConstructionFinished(Unit building) { }
    public override void OnDelivered(Unit worker, Unit building, int gold, int lumber) { }
}
```

- Each runs on the building's class, then its components, then the game's components, then a player's: the building's
  owner's for a construction, the worker's player's for a delivery. `OnTrained(trainedUnit)` runs on the building and
  its components. The game's and the owner's components hear training with `OnTrainStarted(building, unitTypeId)`,
  `OnTrainCancelled(building, unitTypeId)` and `OnTrained(building, trainedUnit)`, for any building, with or without a
  class, after the building's own. The unit type of a start and a cancel is the type being trained; the unit comes
  into the game at the finish.
- A building a worker starts comes into the game before its construction start (the game's enter event comes first;
  seen on 0.45.0), so the building's `OnCreated` and the map's `OnUnitCreated` run first, and `IsUnderConstruction` reads
  false there and true from `OnConstructionStarted` on (read a tick later or in `OnConstructionStarted`, not in
  `OnCreated`). How long the two events are apart was not measured; a game probe would log the game time and
  `IsUnderConstruction` in `OnUnitCreated`, in `OnConstructionStarted` and every 0.1 s after. A cancel runs after the building's
  death (its `OnDeath` and `OnUnitDied` come first), with the refund already given, and the game removes it at once.
  Upgrading a Town Hall to a Keep is no construction and runs none of the three; it has its own reactions (below).
- `OnTrained`'s unit has come into the game: its `OnCreated` and the map's `OnUnitCreated` have run.
- The game has no delivery event, so Moonwell reads one from two that come in the same instant: the player's gathered
  gold or lumber rises, then the game orders the worker back to its mine or tree. The building is the one the worker's
  way back went to (or that a player right-clicked it on), else the player's nearest building within 400. `gold` is the
  rise of the player's gathered gold, which upkeep may make less than the load. Gold or lumber that comes in with no
  trip (a wisp's lumber, an acolyte's or an entangled mine's gold) and gold set by code run none: read the player's
  `GoldGathered` and `LumberGathered` for those. A map with `OnDelivered` listens for every unit's orders.

### A building's upgrade

A building's own upgrade (a Town Hall to a Keep, a Keep to a Castle) runs three reactions on the building, its
components and the map's components, the same way a construction does:

```csharp compile
[ObjectId("h000")]
public sealed class Hall : Human.Units.TownHall
{
    public override void OnUpgradeStarted() { }
    public override void OnUpgradeCancelled() { }
    public override void OnUpgradeFinished(int previousTypeId) { }
}

public sealed class Tiers : GameComponent
{
    public override void OnUpgradeFinished(Unit building, int previousTypeId) { }
}
```

- Each runs on the building's class, then its components, then the game's components, then the building's owner's. The
  game's own start, cancel and finish events for an upgrade are what runs them. Research is a different thing and has
  its own reactions (above); a construction's reactions run for neither.
- The type id changes when the upgrade finishes, not when it starts, on the same unit. A start and a cancel see the old
  `TypeId`; the finish sees the new one, and `previousTypeId` is the type the building had before: the one it had at
  the start when Moonwell saw it, else the last one Moonwell had read, and 0 when it knows none (a building it first
  met at its finish).
- The unit keeps its object. A building that was a map's `Hall` is still that object, of that class with that class's
  components, fields and `Default`, after it is a Keep: no object of the map's class for the new type is made or
  swapped in, so `OnUpgradeFinished` runs on the class the building came in as. A class for the Keep's type is for
  buildings that are placed or built as Keeps. To know the new type, read `TypeId` or compare it with `previousTypeId`;
  a map that only reads `TypeId` each tick can use these instead.
- A building Moonwell does not hold yet is taken in at its upgrade, without the map's `OnUnitCreated` (it did not come
  into the game now).
- A building destroyed during its upgrade fires no cancel and no finish event, only its death, and in its death event
  and after it the building's type reads the upgrade's new type: a Town Hall killed mid-upgrade gave no refund and died
  as a Keep (seen 12-04). Moonwell runs none of the three for a building that dies mid-upgrade; its death runs
  `OnDeath` on the class it came in as, a `Hall`'s and not the Keep's class's, with `TypeId` already the new type and
  `Default` the first type's, and the map's `OnUnitDied` gets the same object (seen 12-04). Not seen in the game: what the
  game gives as the new type at the start, so the start has no new type to give.

### A unit's type changing

A unit whose type the game changes (Bear Form and back, Metamorphosis, Burrow, Stone Form, Robo-Goblin, a tech that
swaps a type such as the Berserker, a building's upgrade) runs a reaction on the same unit (since 0.43.0):

```csharp compile
public sealed class Druid : Unit
{
    public override void OnTypeChanged(int previousTypeId) { }
}

public sealed class Shapes : UnitComponent
{
    public override void OnTypeChanged(int previousTypeId) { }
}

public sealed class Forms : GameComponent
{
    public override void OnUnitTypeChanged(Unit unit, int previousTypeId) { }
}
```

- It runs on the unit's class, then its components, then the game's components, then the owner's (a player component
  hears it for its own player's units). The new type is `unit.TypeId`; the old one is the argument. It runs after the
  unit's per-type stat bases (`Stat.SetBase` and `SetBases` by type id) are the new type's, so `GetBase` reads the new
  row inside it.
- The unit keeps its object, its class, its components, its declared fields and its stats: no object of a class for the
  new type is made or swapped in, as for an upgrade ([A building's upgrade](#a-buildings-upgrade)).
- It runs once for each change. A building's upgrade finish runs `OnUpgradeFinished` on all of them first, then this.
  A change back (Bear Form ending) is a change of its own.
- A unit the game has removed reads type 0, which is no change: nothing runs. A skin change (`BlzSetUnitSkin`) and a
  cancelled upgrade change no type and run nothing (seen 12-12).
- When it runs: at once at the game's event where the type already reads the new one (a spell's finish and its end
  for Bear Form, Storm Crow, Burrow, Stone Form, Robo-Goblin and Metamorphosis; an upgrade's finish), and for every
  other way (a Chaos ability added by code, a tech set by `SetPlayerTechResearched`, Metamorphosis ending) within a
  quarter of a second, when Moonwell reads every unit's type. A map that declares none of these reactions listens for
  nothing more and reads nothing more.
- Seen in the game (12-12 and 12-13, 3.0.1.24371): Bear Form, Burrow and Metamorphosis through the reaction itself, and
  with the game's own events Storm Crow, Stone Form and Robo-Goblin, each reading the new type at its spell's finish; a
  Town Hall to Keep and a Scout Tower to Guard Tower upgrade ran `OnUpgradeFinished` first, then the type reactions, once
  each. The two that only the sweep reaches are Metamorphosis ending (the game changes the type with no event) and a type
  changed by code (Chaos by an added ability, Berserker by a tech): the game gave no event that already read the new
  type for either, and the reaction for Metamorphosis ending ran at the sweep. A Headhunter's type changed within 0.01 s
  of `SetPlayerTechResearched` of the Berserker upgrade, with the spell events of its Berserk ability (read at the old type)
  around it and no research event, and Moonwell's reaction came 0.23 s later, at the sweep (seen 12-13); a Headhunter
  of a player without the tech did not change. Militia: a Keep's Call to Arms (`townbellon`, 852082) turned the Peasants
  300 away into Militia 0.06 to 0.12 s after the order, a Peasant's own `militia` (852072) turned it after it walked to the
  nearest Keep, 0.4 s to 9 s on, and the Militia went back when its time was up or at `militiaoff` (852073, instantly) or
  the hall's `townbelloff` (852083, 0.02 s); a Town Hall has no Call to Arms until `Amic` is added, and a target order of
  `militia` on the hall returned false. Each of these changed the type with no event reading it, so Moonwell's reaction
  came at the next sweep, 0.08 to 0.25 s after the change. Orders for Destroyer Form, and Ethereal and Corporeal form
  were not triggered, and an upgrade cancelled, a skin change and a removed unit ran nothing. A Chaos ability added
  without the tech changed nothing.

### The 3.0 bag and equipment slots

A hero given the equipment slots (`AEqu`) and the bag (`AIni`) has nine equipment slots (head, chest, gloves, boots, two
rings, primary, offhand, trinket, in that order) and a bag of 30, with the game's own panel:

```csharp
hero.Equip(ring);               // from the ground, the six slots or the bag; false when its slots are full (it goes to the bag), and for a unit that lacks `AEqu` or `AIni`
hero.Unequip(ring);             // into the bag
var worn = hero.Equipped;       // a new list each read, in slot order
var bagged = hero.Bag;

[ObjectId("I000")]
public sealed class Helm : Items.AncientBronzeHelmet
{
    public override void OnEquipped(Unit carrierUnit) { }    // after OnPickedUp, then the unit's OnItemEquipped
    public override void OnUnequipped(Unit carrierUnit) { }  // after OnDropped, then the unit's OnItemUnequipped
}
```

- Equipping and unequipping are a drop and a pick-up in the game; `OnEquipped` runs after the pick-up into the slots,
  `OnUnequipped` after the drop of an item Moonwell saw equipped. A player's own move in the game's panel fires neither,
  so Moonwell runs the same drop, pick-up and equip reactions for it, just after the move: there `Place` already reads
  where the item went, in `OnDropped` too. `Item.Carry` runs in the equipment slots, so a gift
  `heldBy: Item.Carry` holds while the item is worn and ends when it goes to the bag, where an item's abilities do
  nothing.
- Equipping needs both abilities, at the unit's type or added in play (`AddAbility`): with `AEqu` alone, with `AIni`
  alone, or with one added to a unit that lacks the other, the game's `UnitEquipItem` answers false and the item stays
  where it was (seen 12-14), so `Equip` answers false, with no call and no reaction. The simulation does the same.
- Picking an equipment-type item up needs the bag too: on a hero with `AEqu` and not `AIni` the game's `UnitAddItem`
  answers false and the item stays on the ground, so `Give` answers false (seen 12-14). With `AIni` alone the item
  goes into the bag and cannot be worn; with both it lands in the bag and `Equip` wears it. A plain item goes into the
  six slots on a hero with `AEqu` alone (seen 12-14).
- The bag's button (`AIni`) is declared at (0, 0), where Move stands, so the game moves it to a free place and leaves
  the grid key of (0, 0) on it, beside Move's own. Give the hero's class another place for it
  (`ButtonPositionX` and `ButtonPositionY` of a `[Replaces]` class of `AIni`, or of the ability the map declares); the
  build warns of it at (0, 0) and of any button at a place the game's own commands hold.
- `Equipped` and `Bag` take in items Moonwell has not seen, so they are not for `Local.For`. Items do not stack: the game
  never stacked any in the probes, the Max Stacks field set or not.

### Shops

A shop of the game's (a unit that sells items) runs reactions on itself and its components (a game or player component's `OnItemSold(item, shop, buyer)` hears a sale at any shop; see the reactions to the whole map):

```csharp
[ObjectId("n000")]
public sealed class Goblin : Other.Units.GoblinMerchant
{
    public override void OnItemSold(Item item, Unit buyer) { }    // before the buyer's pick-up; the gold is already taken
    public override void OnItemPawned(Item item, Unit seller) { } // a unit sold it an item: before its drop and its gold
    public override void OnUnitSold(Unit soldUnit, Unit buyer) { }
}

market.AddStock<Items.PotionOfMana>(count: 2, max: 3);           // a shop with Sell Items (Asid), as the Marketplace has
market.RemoveStock<Items.PotionOfMana>();

bool taken = market.Sell<Items.PotionOfMana>(player);  // as a click on the shop's button: the game's answer
bool hired = camp.SellUnit<Units.Footman>(player);     // a mercenary, from a shop whose data lists the unit
bool byId = market.Sell(ObjectTypes.FourCC("pman"), player); // an object known only from data
```

- `Sell` buys for a player as a click does (`IssueNeutralImmediateOrderById`): the gold and lumber are taken, the shop's
  `OnItemSold` (or `OnUnitSold`) runs inside the call, then the buyer picks the item up. It answers whether the game took
  the order; false takes nothing and runs nothing. The game needs a unit of the player's beside the shop (sold to at
  300, refused at 350), with a free slot for an item, the gold and lumber, and the good on sale with some in stock, after
  its stock start delay and the shop's first 2 s. With several units near, the item went to the same one whatever was
  selected, and not to the nearest: a Paladin 292 away made before an Archmage 180 away took it each time (seen 12-04).
  A hired unit takes its food at once, a hire past the food cap is refused with nothing paid, and the unit stands beside
  the shop (seen 12-04). A simulation sells as the game does for what it knows: set a shop's
  own goods with `world.SetSold(shop, typeId, stock)` (`isUnit: true` for a mercenary) and prices with
  `world.SetCost(typeId, gold, lumber)`; it ignores the start delay and the first 2 s. With several units of the buyer near, a simulation gives the good to the first made in reach; the game follows no simple rule there (of 1,260 pairs measured, the order was refused 451 times and where the units stood decided most, seen 12-11), so a test should keep one unit near.

- The reactions run for a shop Moonwell knows: one of a class of the map's, or one with components.
- `AddStock` works only on a shop with Sell Items, and only on goods it added: a good of the shop's own data (Items
  Sold) can't be changed at runtime. A development build reports a shop without Sell Items. A neutral passive shop takes
  a good sold out of its stock (Blizzard.j does, in every map), so an added good there does not restock.
- A good is not for sale before its stock start delay, counted from the start of the game, and a shop sells nothing in
  its first moment. Units can't be put on sale by code: the game sold none in the probes.
- For prices and stock of the map's own, or a shop window of its own look, use the kit's `ShopWindow`.

The `Natives` class has every native of the game for what Moonwell does not cover yet.
