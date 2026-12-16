# Recipes

[Guide](../guide.md)

Each recipe is a whole file or a few, short enough to read at once, that you can copy into a map made with `moonwell
new MyMap`. The line above a block says which file it goes in. The blocks of this page are compiled together, as one map,
whenever the guide's tests run; the files of `data\` are the ones the build turns into `Data` before it compiles. The
recipes use the ids `H001` and `A001`, as the template's `Heroes\` folder does: delete that folder and the template's
`Start.cs` and `Map.cs`, and these take their places.

Each recipe names the page that explains it in full. A recipe shows one way; the page tells what else is possible.

## A hero with an ability whose damage differs by level

The ability is a Storm Bolt of the map's own. `Levels(75f, 150f, 225f)` is its damage at level 1, 2 and 3, so the ability
has three levels. The hero is a Paladin with Smite in place of Holy Light. More in [Objects](objects.md#objects).

Goes in `Heroes\Smite.cs`:

```csharp compile
using Moonwell;
using Moonwell.Objects;

namespace MyMap.Heroes;

[ObjectId("A001")]
public sealed class Smite : Human.Abilities.StormBolt
{
    public Smite()
    {
        Default.Name = "Smite";
        Default.Damage = Levels(75f, 150f, 225f);
        Default.Describe("Smite", tip => $"Deals {tip[Default.Damage]} damage and stuns the target.");
    }

    // Runs when the spell takes effect; cast.Level is the level the caster has.
    public override void OnCast(Cast cast)
    {
        cast.Caster.Owner.Print("Smite, level " + cast.Level);
    }
}
```

Goes in `Heroes\Champion.cs`:

```csharp compile
using Moonwell;
using Moonwell.Objects;

namespace MyMap.Heroes;

[ObjectId("H001")]
public sealed class Champion : Human.Units.Paladin
{
    public Champion()
    {
        Default.Name = "Champion";
        Default.MaxLife += 200;
        Default.HeroAbilities.Replace<Human.Abilities.HolyLight, Smite>();
    }
}
```

Goes in `Start.cs`, which makes the hero for the first player when the game starts:

```csharp compile
using Moonwell;
using MyMap.Heroes;

namespace MyMap;

public sealed class Start : GameComponent
{
    public override void OnGameStart()
    {
        Unit.Create<Champion>(Player.One, Player.One.StartX, Player.One.StartY, Game.Instance);
    }
}
```

The damage in the tooltip and in the game is the stock Storm Bolt's field, set by the class. `OnCast` is for what
the map adds on top; it does not need to deal the damage.

## An item that does something when it is used

The game refuses a healing item at full life, so the item's ability is Item Permanent Life Gain with a gain of 0: the
use is taken at any life, and `OnCast` runs. The ability and the item are two classes, and the item lists the ability. The
item's standard class is named through an alias, as `Moonwell.Objects.Items` is also the name of a folder of your own if
you call it `Items`. More in [An item that only runs your code](objects.md#an-item-that-only-runs-your-code).

Goes in `Loot\Tonic.cs`:

```csharp compile
using Moonwell;
using Moonwell.Objects;
using Std = Moonwell.Objects.Items;

namespace MyMap.Loot;

[ObjectId("A002")]
public sealed class TonicAbility : Other.Abilities.ItemPermanentLifeGain
{
    public TonicAbility()
    {
        Default.Name = "Tonic";
        Default.MaxLifeGained = Levels(0);   // the game's gain is 0: the code heals
        Default.Caster = "";                 // and shows nothing on the unit
        Default.Cooldown = Levels(10f);
    }

    public override void OnCast(Cast cast)
    {
        cast.Caster.Life += 200f;
    }
}

[ObjectId("I001")]
public sealed class Tonic : Std.PotionOfHealing
{
    public Tonic()
    {
        Default.Name = "Tonic";
        Default.Abilities.Set<TonicAbility>();   // in place of the potion's own ability
        Default.Charges = 3;
        Default.Perishable = true;               // the last charge uses the item up
    }
}
```

Something in the map has to make the item, or the build warns that the class is unused. This line, in `OnGameStart` of
`Start.cs`, puts one at the first player's start location, where the hero picks it up and uses it as any item:

```csharp compile
Item.Create<MyMap.Loot.Tonic>(Player.One.StartX, Player.One.StartY, Game.Instance);
```

## Waves of enemies from a data file, walking to a point

Two files in `data\` give the waves and the units. `moonwell build` turns them into `Data.Waves` and `Data.Units`
([Data files](multiplayer.md#data-files)). Each row of `units.csv` becomes a class of the map, made from `WaveUnit` with the row's
numbers: the id in the `Id:WaveUnit` column is the new unit's, and its `Name` is the text a wave names it by. A Veteran
is a Footman with more life, and the Knight's model. The class has to be written by hand.

Goes in `data\units.csv`:

```
Name,Id:WaveUnit,Life,Model
Footman,h001,420,Units\Human\Footman\Footman.mdl
Veteran,h002,835,Units\Human\Knight\Knight.mdl
```

Goes in `data\waves.json`:

```
[
  { "Wave": 1, "Unit": "Footman", "Count": 6, "Seconds": 30 },
  { "Wave": 2, "Unit": "Veteran", "Count": 4, "Seconds": 40 }
]
```

Goes in `Raids\WaveUnit.cs`:

```csharp compile
using Moonwell;
using Moonwell.Objects;

namespace MyMap.Raids;

public abstract class WaveUnit : Human.Units.Footman
{
    protected WaveUnit(Data.Units.Row row)
    {
        Default.Name = row.Name;
        Default.MaxLife = row.Life;
        Default.Model = row.Model;
    }
}
```

Goes in `Raids\Raid.cs`. `Run` plays a method that returns `IEnumerable<Wait>`: each `yield return Wait.Seconds(...)` waits
there ([Components and reactions](components.md#scopes-timers-and-waiting)). The enemies belong to the second player,
a computer's slot with a team of its own (the map class below). Each is ordered to attack to the first player's start
location, so that it fights what it meets on the way: a move order walks past a hero. The game's own unit AI, which
a computer's slot has with no AI script, makes a unit hit an enemy that comes within its range and hit back, and, seen in
the game, sends a unit that has finished an attack order back toward where it started. A wave that wins therefore walks
home again. A neutral unit would not do: it walks home after a move of 1,500, and one made at night may sleep through the
order.

```csharp compile
using System.Collections.Generic;
using System.Linq;
using Moonwell;

namespace MyMap.Raids;

public sealed class Raid : GameComponent
{
    public override void OnGameStart()
    {
        Game.Instance.Run(Waves());
    }

    private static IEnumerable<Wait> Waves()
    {
        var home = Player.One;
        foreach (var wave in Data.Waves.All)
        {
            yield return Wait.Seconds(wave.Seconds);
            var type = Data.Units.All.First(row => row.Name == wave.Unit).TypeId;
            Game.Print("Wave " + wave.Wave);
            for (var i = 0; i < wave.Count; i++)
            {
                var enemy = Unit.Create(type, Player.Two, home.StartX + 2000f, home.StartY + i * 60f, Game.Instance);
                enemy.OrderAt(Orders.Attack, home.StartX, home.StartY);
            }
        }
    }
}
```

A `data\` file is read when the map is built: change a number, run `moonwell build`, and play. `Game.Instance.Run` has
no end of its own; the loop ends when the rows do.

## Gold for a kill

A game component hears every unit that dies, and the map pays what it likes. The enemies of the waves are a player's units,
and a unit of a player's slot gives no gold of its own unless `player.GivesBounty` is set ([Players](players.md#players)),
so the 25 is all the hero's player gets:

Goes in `Bounty.cs`:

```csharp compile
using Moonwell;

namespace MyMap;

public sealed class Bounty : GameComponent
{
    public override void OnUnitDied(Unit dying, Unit? killer)
    {
        if (killer != null && killer.Owner == Player.One && dying.Owner == Player.Two)
        {
            killer.Owner.Gold += 25;
        }
    }
}
```

## A label on the screen

A line of text for all players is `Game.Print("Wave 2")`, and one for a player `player.Print("Kills: 3")`. A label that stays
is a frame, from the `Moonwell.Frames` package: take the comment off its line in `MyMap.csproj`. More in
[Frames](frames.md#frames).

Goes in `Hud.cs`:

```csharp compile
using Moonwell;

namespace MyMap;

public sealed class Hud : GameComponent
{
    private Label? label;
    private int kills;

    public override void OnGameStart()
    {
        label = Screen.Add(new Label { Text = "Kills: 0", Anchor = FramePoint.Top, Offset = new Vector2(0f, -0.05f) }, this);
    }

    public override void OnUnitDied(Unit dying, Unit? killer)
    {
        if (label != null && dying.Owner == Player.Two)
        {
            kills++;
            label.Text = "Kills: " + kills;
        }
    }
}
```

## A win and a loss

`player.Win()` and `player.Lose(message)` take one player out of the game and show the player the victory or defeat box
([Victory and defeat](players.md#victory-and-defeat)). Here the first player wins at the tenth kill, the last of the 6 and 4 of the waves, and loses when the
hero dies:

Goes in `Outcome.cs`:

```csharp compile
using Moonwell;

namespace MyMap;

public sealed class Outcome : GameComponent
{
    private int kills;

    public override void OnUnitDied(Unit dying, Unit? killer)
    {
        if (dying is Hero && dying.Owner == Player.One)
        {
            Player.One.Lose("Your hero has fallen.");
        }
        else if (dying.Owner == Player.Two && ++kills == 10)
        {
            Player.One.Win();
        }
    }
}
```

## Something after a while, and every so many seconds

`After(seconds, action)` runs the action once and `Every(seconds, action)` again and again. They are made on a scope, and end
with it: the game's scope (`Game.Instance`) lasts the whole game, a unit's ends with the unit. More in
[Scopes, timers and waiting](components.md#scopes-timers-and-waiting).

Goes in `Reminders.cs`:

```csharp compile
using Moonwell;

namespace MyMap;

public sealed class Reminders : GameComponent
{
    public override void OnGameStart()
    {
        Game.Instance.After(30f, () => Game.Print("Thirty seconds have gone."));
        Game.Instance.Every(60f, () => Game.Print("A minute more."));
    }
}
```

## The map class, with these components

`Map.cs` lists the components the game starts with, and the slots: the hero's player, and the raiders' as a computer's on a team of its own ([Map settings](settings.md#the-maps-settings)). This one is the template's, with the components of this page:

```csharp compile
using Moonwell;
using MyMap.Raids;

namespace MyMap;

public sealed class Settings : Map
{
    public static readonly Team Defenders = new("Defenders");
    public static readonly Team Raiders = new("Raiders");

    public Settings()
    {
        Name = "MyMap";
        Slots.Add(
            new Slot(0, Defenders, Controller.User),
            new Slot(1, Raiders, Controller.Computer, Race.Orc) { Name = "The Raiders" });
        Components.Add(new Start());
        Components.Add(new Bounty());
        Components.Add(new Outcome());
        Components.Add(new Reminders());
        Components.Add(new Hud());
        Components.Add(new Raid());
    }
}
```

## A test of the ability that cannot pass for the wrong reason

A test of a spell fails to test it in three ways, and the one below leaves out each:

- The hero's own attack lowers the target's life too, so a test of "life went down" passes with no spell cast. This test
  looks at a line only `OnCast` prints.
- `OnCast` does not run in a simulation unless `sim.World.PlaySpellEvents` is on. With it off, the cast spends mana and
  starts the cooldown and nothing else: the printed line never comes, and a test that does not look for it passes. A
  cast with it off is also kept in `sim.Errors`, and `ExpectNone()` at the end of the test fails on it.
- A simulation does not play a stock ability's own effect: Storm Bolt's damage and stun happen in the game, not here. What
  the test can check is what the map's code did and what the class says. The damage at each level is data, which the test reads
  from the class: `Default.Damage[level]`.

The line lands in `sim.World.PrintedTexts`, as `player.Print` is a line to one player; `Game.Print` lands in
`sim.World.Printed` ([Fast simulation](simulation.md#fast-simulation)).

Goes in `MyMap.Tests\SmiteTests.cs`, in a test project made as [Fast simulation](simulation.md#fast-simulation) says:

```csharp compile
using Moonwell;
using Moonwell.Objects;
using MyMap;
using MyMap.Heroes;
using Xunit;

public class SmiteTests
{
    [Fact]
    public void SmiteAtLevelTwoRunsOnCastAndSpendsMana()
    {
        var sim = Simulation.Start<Settings>();
        sim.World.PlaySpellEvents = true;                        // without it OnCast does not run
        var hero = (Hero)Unit.Create<Champion>(Player.One, 0f, 0f, Game.Instance);
        var target = Unit.Create<Human.Units.Footman>(Player.Two, 300f, 0f, Game.Instance);
        hero.SetLevel(3);
        hero.Learn<Smite>();
        hero.Learn<Smite>();                                     // level 2
        var mana = hero.Mana;

        Assert.True(hero.OrderOn<Smite>(target));
        sim.Run(3f);

        Assert.Contains("Smite, level 2", sim.World.PrintedTexts);   // only OnCast prints it
        Assert.True(hero.Mana < mana);
        Assert.Equal(150f, hero.AbilityOf<Smite>().Default.Damage[2]);
        sim.Errors.ExpectNone();                                 // nothing the map reported
    }
}
```
