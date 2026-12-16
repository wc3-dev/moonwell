# Melee rules

[Guide](../guide.md)

## Melee

A melee game is the one the game's own melee maps play: each player starts with a hall and workers by its race, builds
and fights, a team with no building left loses, and the last players standing win. A map of your own gets the same
rules from the `Moonwell.Melee` package (since 0.63.0), two game components and one class of data, with a race of the
map's own where it has one. The template's `.csproj` has the line, commented:

```xml
<PackageReference Include="Moonwell.Melee" Version="0.65.0" />
```

Its types are in the `Moonwell` namespace, and a map that does not reference it carries none of its code.

### The shortest map

An open lobby for four, in which the players pick race, team and computers, with a gold mine by each start place that
the map's editor placed (`Slots.Open` and `Melee` are in [An open lobby](settings.md#an-open-lobby)):

```csharp compile
public sealed class Skirmish : Map
{
    public Skirmish()
    {
        Name = "Skirmish";
        Melee = true;
        Slots.Open(4);
        Components.Add(new MeleeStart(), new MeleeVictory());
    }
}
```

`moonwell new Skirmish --melee` makes this map, with four starts and a mine and trees by each. Each player has the
race the lobby gives it. Add the two components in the map's constructor, as above, so that they hear `OnGameStart`
with the others.

### The start

`MeleeStart` makes the game's melee start, in the order the game's own makes it, once, when the game starts, on every
machine alike. Each step has a property that changes it, and turns it off when it is set to `null`, `0` or `false`:

| Step | Property | Unless set |
|---|---|---|
| The time of day | `TimeOfDay` | 8 |
| How many heroes a player may have | `HeroLimit` | 3 |
| How many of each type of hero | `HeroTypeLimit` | 1, for the 16 heroes of the four races and the nine of a tavern |
| Scrolls of Town Portal for the first heroes trained or hired at a tavern | `TownPortals` | 1 |
| Gold and lumber | `Gold`, `Lumber` | 500 and 150 |
| Creeps and critters cleared round each start place | `ClearRadius` | 1500 |
| Each player's hall, workers and hero token, and the camera | `Units` | true |
| The game's script for each computer, and shared vision and control with the computers allied to it | `Computers` | true |

The gold, lumber and portal numbers are those of The Frozen Throne, which Reforged plays; Reign of Chaos gave 750 and
200, and three scrolls. A race's hero limit does not raise a limit the map has set lower already.

What a player gets by its race, with a gold mine within 2000 of its start place and with none:

- **Humans**: a Town Hall (with the Call to Arms) and five Peasants. **Orcs**: a Great Hall and five Peons.
  **Undead**: a Necropolis, three Acolytes and a Ghoul. **Night Elves**: a Tree of Life and five Wisps.
- With a mine, the workers stand 320 from it on the line toward the start place, and the hall at the start place;
  the Night Elves' Tree of Life stands beside the mine instead and entangles it, and its Wisps stand by the mine.
  The Undead's mine is replaced with a haunted one with the same gold, the ground round their workers is blighted
  (768), and the Ghoul stands 288 from the Necropolis toward the mine.
- With no mine, the hall is at the start place, the workers stand in a row 224 south of it, and the Undead blight the
  start place.
- Each player starts with one free hero token, and a player of a race the game's start knows no hall for (a Demon or
  other race) gets nothing.

A computer starts the script of its race (`human.ai`, `orc.ai`, `undead.ai`, `elf.ai`). Its Ghoul is let go from the
guard post the game gives a new unit, so the script can use it.

### The victory

`MeleeVictory` is the game's melee victory and defeat. Its rules:

- A team with no building left loses: every player of it who has not a result is lost by `player.Lose()`. A building
  still being built or upgraded counts, and so does one a lost ally left on the map. The units that remain pass to the
  neutral victim, or, when a living ally remains, stay with their owner and are shared with the team.
- When the players still in the game have no enemy among them, each wins by `player.Win()`. Two players are not
  enemies when each is passive toward the other and each has allied victory set (a `Team` has
  `AlliedVictory`, which the lobby keeps as World Editor's setting does). A player who left, or has a result
  already, is out of the game.
- A player with buildings and no hall is crippled. It is warned, a timer window of 120 seconds is shown to it, and
  when the time is up the game shows it to its enemies, as its own calls do: they see its buildings for
  about half a second, and the buildings then stay on their map as the fog's last sight, so what the enemy sees is
  the player's place at that moment, not its buildings as they go on (measured, 0.5 s reads). Starting a hall, or any
  building that is one, ends the exposure.
- A check runs when a building dies, is cancelled, starts, changes hands or changes type, when an alliance changes,
  when a player leaves, and once two seconds into the game. It never runs on a timer of its own. A game of one player
  wins when the first check runs, as the game's own does; a development build, which is how a map is started alone,
  holds the check off and says so in its log, and a release build gives the victory.
- An observer gets no start, no defeat and no say in who is left.

Results are read as the game's own are, in `Player.HasWon` and `Player.HasLost`.

The two rules a map may want to differ in are two methods to override, `IsStanding(Player)` (whether a player
holds its team up: the default is a living building) and `HasHall(Player)` (whether it has a hall: the default
is a living building that is a town hall). A map whose win is something else leaves `MeleeVictory` out and keeps
`MeleeStart`.

### Halls and their class

A hall that upgrades (a Town Hall to a Keep) stays the same C# object of the class it was made as (the unit keeps its
object and its class when its type changes; [A unit's type changing](players.md#a-units-type-changing)), so
`unit is Keep` is false afterwards and `unit.TypeId` is what tells. Ask `unit.IsTownHall` for a hall, which reads
the unit type's classification, or compare `TypeId` with the id of the type you mean. `MeleeVictory` and
`MeleeRace` read the classification and the type, never the class, and a map's own check of its halls should
do the same.

### A race of the map's own

A race is one `MeleeRace`: its hall, its worker and how many, others that start beside them, its heroes, its computer
script, and what it does to the mine it starts by. `MeleeRace.Human`, `.Orc`, `.Undead` and `.NightElf` are the game's
four, made new at each read. A map overrides `RaceOf` in a `MeleeStart` of its own:

```csharp compile
public sealed class SpiderStart : MeleeStart
{
    protected override MeleeRace? RaceOf(Player player)
    {
        if (player.Race == Race.Undead)
        {
            return new Spiders();
        }

        return base.RaceOf(player);
    }
}

public sealed class Spiders : MeleeRace
{
    public Spiders()
    {
        Hall = ObjectTypes.FourCC("h000");
        Worker = ObjectTypes.FourCC("h001");
        Workers = 4;
        Heroes = new[] { ObjectTypes.FourCC("H000") };
        CrippledWarning = "Spin a nest within two minutes or be seen.";
    }

    public override Unit? OnStart(Player player, Unit hall, Unit? mine, float startX, float startY)
    {
        mine?.AddAbility(ObjectTypes.FourCC("A000"));
        return mine;
    }
}
```

The lobby has no fifth race to pick, so the sample gives its race to the place of a stock one: an Undead player starts
as Spiders. A map with fixed slots can name any race in a `Slot` and read it the same way. The map uses it with
`Components.Add(new SpiderStart(), new MeleeVictory());`. `OnStart` runs once the player's
hall stands and before its workers do, with the nearest gold mine or `null`, and may change or replace the
mine. A race's workers stand where `MineSpots` says by a mine (pairs of x and y in units of 64, from the point
320 from the mine) or in a row, its hall by the mine when `HallDistance` is set, as the Night Elves' is. Put
the types of its heroes in `Heroes` so that `HeroTypeLimit` limits them.

### What the package does not do

- Random heroes (the map flag) and the tournament's early finish; the game's own start has both.
- The camera's quick-position hotkey, the start's preload files, and a start for a race of the game that no stock
  race stands for (the game's own gives such a player a flock of sheep).
- A result for an observer when the game ends.
