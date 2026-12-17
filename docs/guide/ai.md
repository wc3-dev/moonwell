# AI

[Guide](../guide.md)

## AI: brains and blackboards

Add the `Moonwell.AI` package for units, players and the game that think on their own: brains that think on a tick or
when woken, and blackboards of facts they read.

```csharp
using Moonwell.AI;

public sealed class Guard : UnitBrain
{
    public static readonly Fact<Unit?> Alarm = new Fact<Unit?>("alarm");          // written by the map
    static readonly Fact<bool> Hurt = new Fact<bool>("hurt", keep: 0.5f,          // worked out when read
        read: board => board.Unit!.Life < board.Unit!.MaxLife / 2f);

    public float HomeX, HomeY;

    protected override void OnAdded() => ThinkEvery = 0.25f;

    public override void OnDamaged(Damage damage) => Wake();    // think now, not at the next tick

    protected override void Think()
    {
        var raider = Read(Alarm);
        if (Read(Hurt))
        {
            OrderAt(Orders.Move, HomeX, HomeY);
        }
        else if (raider != null)
        {
            OrderOn(Orders.Attack, raider);                       // reaches the game once, not every think
        }
    }
}

unit.Add(new Guard { HomeX = unit.X, HomeY = unit.Y });
player.Blackboard().Set(Guard.Alarm, raider);                    // every guard of the player reads it
```

- A brain is a component, a `UnitBrain`, `PlayerBrain` or `GameBrain`: it is added like any other, hears its actor's
  reactions, and ends with it. Its `Think` runs every `ThinkEvery` seconds, when woken, or both. `ThinkEvery` is
  rounded to whole milliseconds, as timers are, then to whole steps of 0.02 s, a half step up (0.25 s is 13 steps,
  0.03 s is 2), and is at least one step; 0, the default, thinks only when woken. Set it in `OnAdded` or at any time:
  a change thinks within the new tick from then.
- `Wake()` has the brain think at the next step: once, however many wakes come and with a tick due then too. A wake from
  inside a `Think` goes to the step after, unless the woken brain still waits to think from a wake in this one: then that
  think answers it.
- A unit brain does not think while its unit's current order is the game's stunned one, which a `unit.Stun` (see
  [Components](components.md)), a Storm Bolt and a pause by the map all give, since 0.59.0: it forgets its last order,
  so the unit is ordered anew when the stun ends, and a brain with no `ThinkEvery` looks again at each step. A rooted
  unit's brain is refused an order to a place (`MoveTo`, `FollowRoute`, an attack-move), and a fight with a target out
  of the unit's reach goes on, as the unit stays.
- One loop runs every brain: a timer of 0.02 s steps, on while any brain is. Brains spread their first thinks over
  their tick, each on a phase of its own among the step numbers, so 1,000 brains started at once at 0.25 s think about
  77 a step, not 1,000 in one, and neither do brains started at a steady rate land on one step. Within a step, brains
  think in the order they became due. A `Think` that fails is reported, and the other brains still think. The time is
  read once a step, and facts written and aged in a `Think` use it.
- A fact is a typed key made once, as a static readonly field. A written fact is set with `blackboard.Set(fact, value)`,
  and `Remove` takes it off. `Read` gives `default` (0, false, null) when nothing holds it, and `Age` the seconds since
  the value found was written, `float.MaxValue` when there is none.
- A worked-out fact has a `read` function instead, run for the blackboard the read starts on: its value is kept there
  and given again until it is older than `keep` seconds (0 works it out once an instant). It never looks up the chain.
  `Set` on one is reported and refused, in a release build too, and a `keep` below 0 throws.
- Each brain has a blackboard of its own, which ends with it; each player has one (`player.Blackboard()`), and so has the
  game (`Game.Instance.Blackboard()`). A read goes up a chain, and the first blackboard holding the fact wins: a unit
  brain's, then its unit's owner's, then the game's; a player brain's, then its player's, then the game's; a game
  brain's, then the game's; a player's, then the game's. A blackboard's `Unit` and `Player` say whose it is, for a read
  function: a unit brain's `Player` is the unit's owner now.
- A unit given to another player (`unit.Owner = other`) has its brain read the new owner's blackboard from then on,
  with its own facts kept. The brain is not woken.
- A unit brain's `Order`, `OrderAt` and `OrderOn` reach the game only when the order is new. A repeat, the same order
  on the same target or to a place within 32 of the last, gives true and is dropped while the unit still carries out
  the order its `CurrentOrder` read just after the last one was sent, or while the unit is idle and has done it:
  within 64 of the place asked for, its target dead or gone, or neither. It is sent again once another order took
  over, when the unit is idle with its target alive, and after its owner changed, as the game stops a unit it gives
  away. A unit idle short of the place gets it once more; idle again within 32 of where it stood then, as in a crowd
  jammed at one place, it has done it, and only an idle stop elsewhere, an order that is no repeat or a new owner sends
  it again. An order the game refused is not kept, so the next is sent. The unit's own `Order`, `OrderAt` and
  `OrderOn` send every time.
- `Build<T>(x, y)` and `Train<T>()` (or with a type id) build and train: see [below](#building-and-training).
- Brains and blackboards are the same on every machine: think, read and write outside `Local.For`.

### Full control

A unit brain leans on the game by default: between its orders the game's own unit AI acts, as for any unit. An idle
unit picks enemies near it and fights them, hits back, answers a call for help, a creep goes home, and a computer's
unit is sent back after its attack-move ends. Set `FullControl = true`, in `OnAdded` or at any time, and the unit does
only what code orders:

```csharp
protected override void OnAdded()
{
    ThinkEvery = 0.25f;
    FullControl = true;                                           // the unit no longer fights or walks by itself
}
```

- A target the unit picks by itself while it carries no order, idle or on Moonwell's hold, is answered at once with
  hold position, and the unit's brains are woken to think at the next step, so a unit that killed its target is
  ordered on within 0.02 s. A unit that code put on hold position already holds, and gets nothing.
- Every order not from code, the game's own, an AI script's or a person's click, is answered with hold position at the
  loop's next step, within 0.02 s. The unit's brains forget the order they last sent, so their next one reaches the
  game, and are woken to think in that step. It is not answered inside its event: there hold position doesn't hold,
  and for a computer's unit sent back after an attack-move it closes the game. Several in one step get one answer, an
  order from code before the step drops it, and so does a reaction that refuses it. The unit's `OnOrdered` and the
  map's `OnUnitOrdered` still hear them. An item's use, a toggle or an autocast change nothing the unit does and get
  no answer.
- An order from code always goes through: the brain's own, the unit's `Order`, `OrderAt`, `OrderOn`, `Build` and
  `Train`, and the stop that `Teleport` or a change of owner gives. The order that comes back after a queued one from
  code (`Queue`, `QueueAt`, `QueueOn`) counts as from code when it was, so a unit given a move and then a queued
  order in front of it goes on with the move; one that was a player's is answered as before. The repair the game
  orders a human's worker to do on the building its `Build` just laid down counts as from code too; a build given with the natives does not. On the brain's attack-move the unit fights what it meets, as an attack-move
  does. An order the unit already carries when control begins goes on until the brain orders it.
- An enemy right beside the unit is still hit, as on hold position. The unit doesn't sleep at night.
- The unit is under full control while any of its brains has it. Setting it false, or the last such brain ending,
  gives the unit back: it sleeps again if it could, and one left on Moonwell's hold gets a stop, so the game picks up
  at once. A hold from code is left as it is, and a dead or removed unit gets no stop.

### Building and training

A unit brain gives build and train orders by class or type id. They count as from code, so a worker or a hall under
full control isn't put on hold for them:

```csharp compile
public sealed class Mason : UnitBrain
{
    public float SiteX, SiteY;                                    // from Paths.BuildSpots

    protected override void OnAdded() { ThinkEvery = 0.5f; FullControl = true; }
    protected override void Think() => Build<Human.Units.Farm>(SiteX, SiteY);  // builds it, and again if it is destroyed
}

public sealed class HallBrain : UnitBrain
{
    public int Wanted;

    protected override void OnAdded() => ThinkEvery = 1f;

    protected override void Think()
    {
        if (Wanted > 0 && Train<Human.Units.Peasant>())           // false with too little gold or a full queue
        {
            Wanted--;
        }
    }
}
```

- `Build` can be called at every think. A repeat, the same type at a place within 32, sends nothing and gives true
  while the worker goes there, while its building is raised, and once it is finished, until the building is cancelled
  or destroyed. With nothing laid down the order is sent again, so a worker that had too little gold goes once there
  is enough. The brain knows its building by its type, place and player, and by the worker that still carries the order.
- A human's worker that left its unfinished building, put on hold or sent elsewhere, is sent back to it with
  `Orders.Repair` at the next `Build`. The other races' buildings don't need it: an orc's or a night elf's worker is
  inside its building, reading the building's id as its order, and an acolyte is free about a second after it starts.
- A place the game refuses gives false, and leaves the worker on the order it had. Ask `Paths.CanBuild` or
  `Paths.BuildSpots` for a place first; another worker may still take it on the way.
- `Train` reaches the game at every call, as each is one more unit, so count what you ask for. `OnTrained` tells when
  one is done.
- In a tree, the `Build` node builds one building and ends with it ([behaviour trees](#ai-behaviour-trees)).

The melee and campaign AI scripts are the game's natives: `Natives.StartMeleeAI(p, "human.ai")` runs from a Moonwell
map, as do `StartCampaignAI`, `PauseCompAI` and `CommandAI`. A full-control brain on a unit of such a player undoes
the script's orders to it.

## AI: choosing by scores

A brain with several things it could do can score each one at every think and run the best, which is called utility
AI. An option's score comes from facts on the blackboard, each put through a curve.

```csharp
using Moonwell.AI;

public sealed class Grunt : UnitBrain
{
    static readonly Fact<float> Life = new Fact<float>("life", keep: 0.25f,
        read: board => board.Unit!.Life / board.Unit!.MaxLife);
    static readonly Fact<int> EnemiesNear = new Fact<int>("enemies near", keep: 0.5f, read: board =>
        Find.InRange<Unit>(board.Unit!.X, board.Unit!.Y, 600f, u => board.Player!.IsEnemy(u.Owner)).Count);

    public float HomeX, HomeY, GoalX, GoalY;
    readonly Choice choice;

    public Grunt()
    {
        choice = new Choice
        {
            new Option("flee", Flee)
            {
                { Life, Curve.Falling },                     // life is 0..1 already
                { EnemiesNear, 0, 6, Curve.Rising },         // 0 to 6 enemies, scaled to 0..1
            },
            new Option("fight", Fight) { { Life, Curve.S(0.3f, 10f) } },
            new Option("rest", Rest, weight: 0.2f),          // no inputs: scores its weight
        };
    }

    protected override void OnAdded() => ThinkEvery = 0.25f;

    protected override void Think() => choice.Run(Blackboard);   // scores the options and runs the best

    void Flee() => OrderAt(Orders.Move, HomeX, HomeY);
    void Fight() => OrderAt(Orders.Attack, GoalX, GoalY);       // attacks what it meets on the way
    void Rest() => Order(Orders.Stop);
}

unit.Add(new Grunt { HomeX = unit.X, HomeY = unit.Y, GoalX = camp.X, GoalY = camp.Y });
```

- An option is a name, the method it runs and a `weight`, 1 unless given; a weight below 0 throws `ArgumentException`,
  in the constructor or when `Weight` is set. Its inputs go in braces after it, each a fact and a curve.
- An input reads its fact as `Read` does: up the chain, and worked out when the fact is. A `float` fact with no range is
  taken as 0..1 already. With a range, the value is scaled from min..max to 0..1, as (value - min) / (max - min), and
  clamped: 4 enemies of 0 to 6 is 0.67, and 9 is 1. A max below the min turns the range round, and a min equal to the
  max throws `ArgumentException` when the input is added. An `int` fact always has a range, and a `bool` fact none:
  false is 0, true is 1.
- An option's score is its inputs' scores multiplied, evened out over how many there are (the n-th root: the square
  root for two), times its weight. With life at 0.2 and 4 enemies near, flee's inputs give 0.8 (0.2 through `Falling`)
  and 0.67 (4 of 0 to 6 through `Rising`): 0.8 × 0.67 = 0.53, evened over two inputs 0.73. Fight scores 0.27 and rest
  0.2, so the grunt flees. One input's score is taken as it is, and an option with no inputs scores its weight.
- Inputs are read in the order added, and once one scores 0 the option scores 0 and the facts after it are not read:
  put a fact that rules an option out first, and a costly worked-out one last.
- `choice.Run(board)` scores every option once and runs the best, on a tie the one added first. The option it picked
  stays `Current` until another scores more than its score times 1 + `Keep`; then the best of those wins. `Keep` is
  0.1, so 10% (below 0 throws `ArgumentException`): flee at 0.73 stays against fight at 0.80 and gives way to 0.81.
  This stops a unit flipping between two options that score about the same: a brain's orders drop only a repeat of
  the same order, and every new one holds the unit up.
- An option scoring 0 never wins: a current one at 0 gives way to anything above 0, and when every option scores 0, or
  there are none, nothing runs and `Current` is null.
- `Pick(board)` gives the winner, or null, without running it, and `Current` is what the last `Pick` gave; `Run` is a
  `Pick`, then the winner's `Run()`. `option.Score(board)` gives one option's score. A `Choice` belongs to one brain,
  as it keeps `Current`: make it in the brain's constructor, where the options' methods are the brain's own.
- A curve turns an input of 0..1 into a score of 0..1, and `curve.Of(x)` gives it. The input is clamped to 0..1 first,
  and so is the result.

| Curve | Gives |
|---|---|
| `Curve.Rising` | x |
| `Curve.Falling` | 1 - x |
| `Curve.Line(from, to)` | from + (to - from) × x: `from` at 0, `to` at 1, a straight line between |
| `Curve.Power(exponent)` | x to the power `exponent`: above 1 it rises late, below 1 early; 0 or less throws `ArgumentException` |
| `Curve.S(middle, steepness)` | 1 / (1 + e^(-steepness × (x - middle))): 0.5 at `middle`, sharper the higher `steepness`; a negative one falls |
| `Curve.Step(at)` | 0 below `at`, 1 from `at` on |
| `Curve.Points(x, y, x, y, ...)` | straight lines between the points |

- `Points` takes x, y pairs, x never going down: below the first x it gives the first y, past the last x the last y,
  and two points at the same x make a jump, the later y at exactly that x. No points, an odd count or an x below the
  one before throws `ArgumentException`. A map makes no curve of its own: `Points` draws any shape.
- Weights, ranges and whole curves can come from a CSV in `data` ([Data files](multiplayer.md#data-files)), a curve as its `Points`
  in one list column. With `data\grunt.csv` holding the header `Id,Weight,Enemies,Curve:float` and the row
  `Flee,1,6,0;1;0.5;0.6;1;0`, the constructor reads `var flee = Data.Grunt.Flee;` and gives `weight: flee.Weight`,
  `{ Life, Curve.Points(flee.Curve) }` and `{ EnemiesNear, 0, flee.Enemies, Curve.Rising }`. The `:float` keeps a
  curve of whole numbers, such as `0;1;1;0`, a list of `float`s, as `Points` takes. `Keep` can be set from data too.
- An option's action is a plain method, so it can run anything, a behavior tree included.

### Scoring a list

A brain choosing among things it is given at each think, a colony worker among the jobs a planner posts or a gatherer
among the trees near its mill, uses a `Choice<T>`: each option is scored for each thing, with inputs that read the
thing, and the best option wins with its thing.

```csharp
public sealed class Worker : UnitBrain
{
    public Planner Planner = null!;                        // the map's own: posts Job objects
    readonly Choice<Job> work;

    public Worker()
    {
        work = new Choice<Job>
        {
            new Option<Job>("build", Build)
            {
                { "urgency", job => job.Urgency, Curve.Rising },                              // 0..1 already
                { "distance", job => Maths.Distance(Unit.X, Unit.Y, job.X, job.Y), 0, 4096, Curve.Falling },
            },
            new Option<Job>("repair", Repair, weight: 0.3f) { { Tired, Curve.Falling } },     // a fact, as on an Option
        };
    }

    protected override void OnAdded() => ThinkEvery = 0.5f;

    protected override void Think() => work.Run(Blackboard, Planner.Jobs);   // scores every pair and runs the best

    void Build(Job job) => OrderAt(Orders.Move, job.X, job.Y);
    void Repair(Job job) => OrderOn(Orders.Repair, job.Building);
}
```

- `Choice<T>` takes things of a class (a unit, a destructable, a job of the map's own), told apart by reference, and
  `Option<T>`'s action takes the thing it won with. The list is the brain's to give at each think, as it changes:
  any `IReadOnlyList<T>`, a `List<T>` or an array.
- An input is a function of the thing and a curve, `{ job => value, curve }` for a value of 0..1, or with a range,
  `{ job => value, min, max, curve }`, scaled and clamped as a fact's is; a name in front (`"urgency"`) is what the
  brain view shows, and one with none shows as `input 1`, `input 2`. A fact input, as on an `Option`, reads the
  blackboard and scores the same for every thing. The inputs are multiplied, evened out and weighted as an `Option`'s.
- `Run(board, list)` scores every option for every thing, the options in the order added and for each the things in
  the list's order, and runs the best pair: on a tie the option added first, then the thing first in the list. The
  pair it picked stays, `Current` and `CurrentItem`, until another scores more than its score times 1 + `Keep`, as a
  `Choice`'s option does. A current thing gone from the list scores 0, so the best above 0 takes over. An empty list,
  or every pair at 0, runs nothing, and `Current` and `CurrentItem` are null.
- `Pick(board, list)` gives the winning option without running it, its thing in `CurrentItem`, and
  `option.Score(board, thing)` one pair's score. Scoring reads every input for every thing at every think: with 3
  options and 40 trees that is 120 scores, so a long list wants a longer `ThinkEvery` or a shorter list.
- The brain view and the log show it as a `Choice`: each option with its best score over the list, `>` on the current
  one with its thing (a Moonwell object by its panel name, anything else by its `ToString()`) and its inputs' values
  for that thing. `-force` has an option win with the thing it scored best for, and the log keeps a line when the
  option or the thing changes: `choice 1: build Farm 2 0.92 (was build Farm 1 0.82)`.

## AI: behaviour trees

A brain can think with a behaviour tree: nodes built once, run from the root at each think, going on where the last
pass left off.

```csharp
using Moonwell.AI;
using static Moonwell.AI.Nodes;

public sealed class Guard : UnitBrain
{
    public static readonly Fact<Unit?> Alarm = new Fact<Unit?>("alarm");
    static readonly Fact<bool> Hurt = new Fact<bool>("hurt", keep: 0.5f,
        read: board => board.Unit!.Life < board.Unit!.MaxLife * Data.Guards.Gate.FleeBelow);

    public float HomeX, HomeY;
    public Route? Out, Back;
    readonly Tree tree;

    public Guard()
    {
        tree = new Tree(this,
            Select(
                When(Hurt, MoveTo(() => HomeX, () => HomeY)),   // cuts in when Hurt turns true
                When(Alarm, Attack(Alarm)),
                Repeat(Sequence(FollowRoute(() => Out), FollowRoute(() => Back)))));
    }

    protected override void OnAdded() => ThinkEvery = 0.25f;
    protected override void Think() => tree.Run();
}
```

- A brain makes its tree in its constructor, `new Tree(this, root)`, from the helpers of `Nodes`, and runs it in
  `Think`: each `tree.Run()` is one pass from the root, giving `Status.Running`, `Succeeded` or `Failed`. A node that
  gives Running goes on at the next pass, and a root that ended starts again. A node is in one tree, at one place, so
  each brain builds its own: a node put in a second place throws. `tree.Stop()` cuts off every running node; called
  from a node during a pass, it waits for the pass to end. A `Run` from inside a `Run` of the same tree is reported
  and refused.
- Control: `Sequence` runs its children in order until one fails, `Select` until one succeeds; `Parallel` runs every
  child at each pass, failing as soon as one fails; `Repeat(child, times)` starts the child anew each time it
  succeeds, forever without `times`; `Invert` swaps success and failure, and `Succeed` succeeds however its child ends.
- Checks and waits: `If(condition)` checks once, as a sequence's guard, and `When(condition, child)` runs the child
  while the condition holds, checked at every pass; both also take a fact, a `Fact<bool>` holding when true and a fact
  of a class when not null. `Wait(seconds)` waits; `Cooldown(seconds, child)` fails without starting the child until
  that long after it ended; `Timeout(seconds, child)` halts a child that has run that long and fails. `Do(() => ...)`
  is a leaf of your own function.
- Unit actions order the unit through its brain, so a repeat it carries out never reaches the game. Each fails for a
  dead or removed unit and a refused order, and on a player or game brain's tree is reported and fails.
  - `MoveTo(() => x, () => y)` succeeds within 64 of the place, read at every pass so a moving place is followed.
  - `Attack(target)`, a function or a `Fact<Unit?>`, follows a new target, succeeds once it dies, and fails when the
    unit stands idle with it alive, as one that can't see or reach it.
  - `Cast(order)`, at a place or on a target, runs while the unit carries the order out and succeeds once it stops: a
    stun reads the same as a spell that went off. A second cast of the same spell is sent, and so is one on another
    target; a cast the unit still carries out as its brain last gave it is only watched. `Cast<Human.Abilities.Thunderclap>()`,
    with the same forms, takes the order from the ability's class: the one the build registered for it, or for Life Drain
    (`ANdr`, `ACdr`) and Firebolt (`ANfb`, `ACfb`, `Awfb`), whose game data gives no order, the engine's `"drain"` and
    `"firebolt"`. A Channel class of the map without a `BaseOrderID` and a stock ability the map's code names have one
    too, as for `unit.Order<T>()` ([Ordering a spell from code](spells.md)). A class with no order
    known throws; give `Cast` the string then.
  - `FollowRoute(() => route)` walks a `Route`'s points from the end of the stretch between two points nearest the
    unit; `FollowRoute(() => route, Orders.Attack)` attack-moves. A route has no loop, so a patrol is a way out and a
    way back, repeated. A map gets a `Route` from `unit.FindPath(x, y)` (Moonwell.Pathing) or a procgen road's
    `road.Toward(place)`.
  - `UseItem(() => item)`, at a place or on a target, watches the use as `Cast` does, and a use of the item the unit
    still carries out is only watched. A potion leaves no order to watch, so it succeeds at once.
  - `Nodes.Build<Human.Units.Farm>(() => x, () => y)`, or with a type id, reads the place at its start, runs while the
    worker goes there and the building is raised, and succeeds once it is finished. It sends a human's worker back to
    its unfinished building. It fails when the game refuses the place, when the unit is idle just after the order, as
    with too little gold, when it is found idle a second time with nothing laid down, and when the building is cancelled
    or destroyed. Write `Nodes.Build` in a brain's class, where `Build` alone is the brain's own order. A night elf's
    ancient uses up its wisp as it is finished, and the wisp's brain ends soon after.
  - `MoveTo` and `FollowRoute` also fail when the unit is idle short of the place just after the order, as one jammed in
    a crowd after its one more try.
- Utility AI: `Pick(Scored(() => score, child), ...)` runs the option with the best score, re-scored at each pass; 0 or
  less is never picked. A running option is kept unless another beats it by more than a tenth or its own score drops
  to 0 or less, and with none above 0 it fails.
- Interrupts: a `When` directly in a `Select` is watched. While a child below it runs on, the first `When` above it
  whose condition holds and whose child does not fail at once cuts in: its branch takes over, then the child that ran
  is stopped, so that child's `Stop` runs after the new branch has started. A `When` whose child fails at once, as an
  attack on a dead target, leaves the running child alone. A running `When` whose condition no longer holds fails, and
  the select goes on to the next child in the same pass. Nothing outside the select is watched, and an `If` never is.
  Any other child is not asked again while a later one runs on: `Select(Do(TrySkill), Fight(fighter))` tries the skill
  once and never again while `Fight` runs, so a skill that should cut in is `When(canCast, Do(TrySkill))`.
- Thresholds and timings are numbers to tune: keep them in a `data` file and read them through `Data`, as
  `Data.Guards.Gate.FleeBelow` above comes from `data\guards.csv` ([Data files](multiplayer.md#data-files)).

A map's own node derives from `Node`:

```csharp
public sealed class Chop : Node
{
    protected override void Start() => OrderOn(Orders.Harvest, Read(TreeNear)!);
    protected override Status Run() => Read(TreeNear)!.IsAlive ? Status.Running : Status.Succeeded; // until it falls
    protected override void Stop() { }   // cut off by an interrupt
}
```

- `Start` runs when the node starts, at the first pass that reaches it and again after it ended; `Run` gives its status
  at each pass; `Stop` runs only when it is cut off while running, by an interrupt, its parent ending or `tree.Stop()`,
  never when it ends by itself.
- It reads `Unit`, `Blackboard` and `Read(fact)` (here `TreeNear`, a map's `Fact<Destructable?>`) and orders the unit
  through the brain with `Order`, `OrderAt` and `OrderOn`, so repeats are dropped as the actions' are.

## AI: combat

Add the `Moonwell.AI.Combat` package, on `Moonwell.AI`, for units that walk a lane and fight what they meet: a ready
`LaneWalker` brain, and the fighter and tree nodes it is built of, for a map's own brain. It also has
[squads](#squads), units that stand and march together.

```csharp
using Moonwell.AI.Combat;

unit.Add(new LaneWalker(road.Toward(camp))                // a Route: a procgen road, or unit.FindPath(x, y)
{
    MeetRange = 600f,                                     // 0, the default: the unit's acquisition range
    Targets = { Target.Nearest, Target.Weakest.Weight(2f), Target.By(u => u is Hero ? 1f : 0.3f) },
    Spells =
    {
        Spell.On(StormBolt, "thunderbolt", when: t => t is Hero),               // on its target
        Spell.Self(ThunderClap, "thunderclap", when: f => f.EnemiesNear >= 3),  // no target
        Spell.OnSelf(FrostArmor, "frostarmor", when: f => f.EnemiesNear >= 2),  // on itself
        Spell.Ally(HolyLight, "holybolt", when: a => a.Life < a.MaxLife / 2),   // a hurt ally, itself counted
        Spell.At(Blizzard, "blizzard"),                                         // at its target's place
    },
    PullBack = { Below = 0.25f },                         // the rest stay at their defaults
});
```

- `StormBolt` and the others are ability ids, `ObjectTypes.FourCC("AHtb")`; `Spell.On<StormBolt>("thunderbolt")`
  takes a registered ability class instead. The order string is the one the game casts the ability with. A class
  needs none: `Spell.On<StormBolt>()`, `Self<T>()`, `OnSelf<T>()`, `Ally<T>()` and `At<T>()` read the order the build
  registered for it, the same one `unit.Order<T>()` gives (a Channel class's own, a stock ability's); one with no order
  known throws when the spell is made.
- A condition that needs the fighter as well as the unit it is asked of is added with `When((f, unit) => ...)`,
  since 0.59.0: `Spell.On<StormBolt>().When((f, t) => f.Unit.Mana > 100f && t.Life > 300f)`. It is given the target
  for `On` and `At`, the ally weighed for `Ally`, and the fighter's own unit for `Self` and `OnSelf`. It must hold
  as well as the condition the spell was made with and any `When` added before. `f.Unit` is the unit the fighter
  fights for.
- A lane walker thinks every 0.25 s with full control ([Full control](#full-control)), both set in its `OnAdded`; a
  map's own `OnAdded` changes them after `base.OnAdded()`. Its tree, built at its first think, pulls back while it
  should, else fights while it meets an enemy, else walks its route.
- It meets, at each think, a living enemy unit its owner sees (an order at an unseen unit is refused), structures too,
  within its meet range, and one that damaged it in the last 3 s however far. It keeps the spot where it stood at the
  first think with a target, and an enemy farther than `Leash` from it is not fought: 2,100, the default, about the
  game's own chase limit. That limit ends only a chase of a target the unit picked itself; an `attack` from code chased
  3,960 in 15 s (3.0.1.24371), so the leash is the walker's only one. A fleeing enemy that crosses it is dropped and the
  walker goes back. Once back on its route, within 64 of it anywhere along it, with no target, it forgets the spot.
- An enemy it can't attack is set aside for 3 s, and the next best is fought at once: one whose attack the game
  refuses, or one still alive when the unit is found idle after its attack on it, as it can't reach or see it. It
  still counts near.
- `Fights = u => ...` keeps it to a set of units: asked at each think for every unit it finds, enemy or ally, an
  attacker too, a unit it says false for is neither met nor counted in `EnemiesNear`, `AlliesNear` or the outnumbering,
  so an arena's walkers leave out units of the same players outside their battle. The default leaves out Neutral
  Passive's units (a gold mine, critters, a shop), which are no enemies but would count in `AlliesNear`; a
  map's own filter replaces it, so one that should still leave them out says so
  (`u => u.Owner != Player.NeutralPassive && ...`). Set to null, every unit.
- It walks its route with `move`, which never fights on the way, taking it up at the end of the stretch between two
  points nearest it, as `FollowRoute` does, so after a fight it goes on from where it is. With no route it stands and
  fights where it is, and walks back to where its fight started.
- `ByAttackMove = true` makes it march instead and leave the fighting to the game, as a Castle Fight map's units do:
  at its first think it has the unit attack-move (`attack`) to the next point ahead on its route, taken up as above, and
  then to each later point (it orders the last point and queues the earlier ones, as the game runs queued orders newest
  first), so the game carries the unit along the route and picks its targets on the way: a unit with an attack before a
  building, and one that runs is followed however far off the route. The brain gives no order after that: a think only watches the unit, which is
  done once it stands within 64 of the last point. It has no full control, which would answer the game's own picks with
  hold position, and `Targets`, `Spells`, `PullBack`, `MeetRange` and `Leash` do not apply. Set it before the brain is
  added. A unit that goes idle on the way, as when something cleared its orders, stands until it is ordered again,
  unless `Resend` is set.
- `Resend = new IdleResend { Period = 0.25f, BatchSize = 10, Throttle = 1f }` (those are the defaults) sends units
  that stand idle (`CurrentOrder == ""`) on again, as the first orders did, from the next point ahead. Walkers given the same `IdleResend` share its one timer and its one batch: at each `Period` it
  goes round them, taking up where the last period left off so that every idle unit has its turn, and sends on at most
  `BatchSize` of them (0 sets no limit), none that was sent on in the last `Throttle` seconds. The timer runs while a
  walker uses it; a walker whose unit has died or whose brain ended is forgotten. A unit at the last point is not sent.

```csharp
var resend = new IdleResend();                            // one for all the walkers of a lane
unit.Add(new LaneWalker(lane) { ByAttackMove = true, Resend = resend });
```

The target is picked by rules, each scoring every enemy met from 0 to 1 against the others met at the same think, so
the best of them scores 1 and none scores 0:

| Rule | Scores an enemy |
|---|---|
| `Target.Nearest` | the nearest distance over its distance, a distance below 16 counted as 16 |
| `Target.Weakest` | the least life left over its life left, as amounts, not shares of the most |
| `Target.MostDangerous` | its damage a second over the most: the middle of its white damage over its attack cooldown, below 1 counted as 1 |
| `Target.Attacker` | 1 when it damaged the walker in the last 3 s, else 0.5 |
| `Target.By(u => ...)` | the function's value, clamped to 0..1; 0 rules the enemy out |
| `Target.By((f, u) => ...)` | the same, given the fighter too (since 0.59.0): `u == f.Target ? 1f : 0.5f` |

- An enemy's score is its rules' scores, each to the power of its weight, multiplied, then to 1 over the sum of the
  weights: (s1^w1 × s2^w2)^(1 / (w1 + w2)). `Weight(2f)` counts a rule twice, and 0 leaves its score out but still
  rules out at 0; a weight below 0 throws `ArgumentException`. With no rules, `Nearest`.
- With `Nearest` and `Weakest`, an enemy 200 away at full life and one 400 away at half life both score
  (1 × 0.5)^(1/2) = 0.71, and the first in the game's list of units in range wins. With `Weakest.Weight(2f)` the far
  one scores (0.5 × 1²)^(1/3) = 0.79 against (1 × 0.5²)^(1/3) = 0.63.
- The best wins, among equals the first in the game's list of units in range (an attacker met from beyond it comes
  after them), and stays the target until another scores more than its score times 1.1, 10% more, so a walker does
  not flip between two enemies. A target that died, can't be seen or is no longer met is dropped.
- Casting: at each think in a fight, the first spell in `Spells` whose aim has someone, whose condition holds and that
  is ready is cast through the brain: ready as `unit.CanCast(id)` says, the unit has the ability, its cooldown is over
  and its mana is at least the ability's mana cost now, all read from the game. The walker watches the cast as `Cast` does, while the unit's
  order id is the one read just after it, then goes back to the attack. At a cast's end the game leaves the unit idle,
  so the brain is woken once the unit's order id changes and attacks again within 0.04 s, not at its next think. A cast
  on a target out of range walks up to it first. The brain forgets its last order before a cast, as `Cast` does, so
  the same spell cast again once the last is over reaches the game.
- A spell the game refuses gives way to the next, and then the attack, in the same pass. A refused cast leaves the
  attack the unit carries out alone (3.0.1.24371), so that attack is not sent again.
- `On` and `At` take a condition on the target, `Self` and `OnSelf` (a spell on a unit, cast at the walker itself)
  one on the fighter, and `Ally` one on each ally in meet range, its own unit counted, checked from the most hurt (the
  least share of its most life) until it holds. With no condition, `Ally` takes the most hurt whose life is below its
  most, and the others always cast when ready.
- Pulling back: below 30% of its life (`Below`), or outnumbered, with at least 2 (`Outnumbered`) enemies in its meet
  range to each allied unit there, its own counted, structures on neither side and attackers beyond its meet range not
  counted. It walks back with `move` along its route to the start, from the start of the stretch between two points
  nearest it (the earlier of two equally near), or to `To`, and stands there on hold position, or as near as it gets in
  a crowd. Only there does it judge again, and it comes back when its own reason is gone: pulled back hurt, at or above
  70% of its life (`ComeBackAt`); outnumbered, once no longer outnumbered in its meet range where it stands, at any
  life. Then it is judged afresh. A `Below` and an `Outnumbered` of 0 never pull back. The settings are read at each
  think, so a `Below` set to 0 while it walks back for its life, or an `Outnumbered` set to 0 while it walks back
  outnumbered, lets it go at once, wherever it is.

A map's own brain makes a `Fighter` and builds a tree of its own from the same nodes:

```csharp compile
using Moonwell.AI;
using Moonwell.AI.Combat;
using static Moonwell.AI.Nodes;
using static Moonwell.AI.Combat.CombatNodes;

public sealed class CampGuard : UnitBrain
{
    public float HomeX, HomeY;
    readonly Fighter fighter;
    readonly Tree tree;

    public CampGuard()
    {
        fighter = new Fighter(this) { MeetRange = 800f, Targets = { Target.MostDangerous } };
        tree = new Tree(this,
            Select(
                When(fighter.ShouldPullBack, PullBack(fighter)),
                When(fighter.Meets, Fight(fighter)),
                MoveTo(() => HomeX, () => HomeY)));
    }

    protected override void OnAdded() => ThinkEvery = 0.25f;
    public override void OnDamaged(Damage damage) => fighter.Hurt(damage);   // notes the attacker
    protected override void Think() => tree.Run();
}
```

- `fighter.Meets()` and `fighter.ShouldPullBack()` check once an instant, whichever comes first: they find the enemies
  met and pick the target. `Target`, `EnemiesNear`, `AlliesNear` and `PullingBack` read what the last check found.
  Once it pulls back, `ShouldPullBack` holds until the unit is within 64 of where `PullBack` takes it.
- `Leash` counts from where the fight started. In a tree with no `WalkLane`, as this one, the fighter forgets that spot
  when the fight is over: at a check with no target and no enemy its owner sees in its meet range, nor one that
  damaged it in the last 3 s, the leash not counted. So each fight has its own leash, wherever the tree has moved the
  unit since. An enemy dropped at the leash keeps the spot while it stays in meet range, so it is not chased again
  from where the unit stands. While the fighter pulls back, the spot is kept.
- `Targets` and `Spells` are lists every machine shares: change them outside `Local.For` (MW0001).
- `fighter.Hurt(damage)` in `OnDamaged` notes the attacker and wakes the brain when it is new; a lane walker does it.
- `Fight(fighter)` casts or attacks the target and fails with none; `PullBack(fighter)` walks back and stands;
  `WalkLane(fighter)` walks the fighter's `Route`, and its fighter keeps the spot where a fight started until it is
  back on its route, or at the spot with no route, as a lane walker does. `AttackMoveRoute(fighter)`, or over a
  `Func<Route?>`, is the march of `ByAttackMove`: it gives its orders once, at its start, and is Running while the unit
  lives, Succeeded at the last point, Failed with no route, for a dead unit and for a refused first order. A class that
  inherits `LaneWalker` overrides `Root()` for its own tree.
- In a fast simulation a walker meets, walks, fights, casts and pulls back. A cast is held as any order, then its
  cooldown starts and its mana is spent, and the walker attacks again; what the spell does stays the game's (see
  [Fast simulation](simulation.md#fast-simulation)).

### Squads

A `Squad` is units that stand and march together: each gets a spot of its own around a place, and on a march they keep
together on the way.

```csharp
var squad = new Squad(footman, knight, priest) { Fits = Terrain.IsWalkable };   // Moonwell.Terrain
squad.Stand(x, y);                        // each straight to its own spot around (x, y)
squad.March(x, y);                        // together, straight there
squad.March(knight.FindPath(x, y));       // together, along a route (Moonwell.Pathing, or a procgen road)
Every(0.25f, () => squad.Order());        // gives the orders that are due; Order(Orders.Attack) attack-moves
if (squad.Arrived) { /* all in their spots */ }
```

- A squad gives no orders by itself. Use one of three: call `squad.Order()` about every 0.25 s, put `Lead(squad)` in
  the tree of a brain that commands them all, or put `KeepPlace(squad)` in the tree of each member's own brain. A
  member whose own brain orders it takes `KeepPlace`, so that the two don't order it by turns.
- The spots are the place itself, then rings around it, `Spacing` apart (176, the default). Standing, a member less than
  half of that from a spot keeps it, so one at the place stays there. The others get theirs by where they are among
  each other, so their ways don't cross. `squad.SpotOf(unit)` gives a member's.
- On a march the faster members have the spots in front, so none stands waiting in a slower one's way, and the spots
  turn with the way. Move speeds are read as the march is given its place, and those within 1 count as the same.
- `Fits` says where a unit can walk. It is asked at most each 32 from the place to each spot, so no spot is beyond a
  wall or a cliff. On a march, a member's spot on the way is moved in toward the route where it doesn't fit, as in a
  narrow pass. With none, every spot is taken. Members with no spot left, past 16 rings, get the place itself.
- On a march each member walks to its spot around a point ahead of the squad. The point moves on by `Step` (400, the
  default) once the member farthest from its spot is within half of it, so the fast wait for the slow. Move speeds are
  not changed. A longer step gives fewer orders and lets the squad spread more.
- A squad never waits for good: once the farthest member has come no nearer for 3 s, as one jammed or in a fight, the
  point moves on all the same. `Remove(unit)` leaves one behind at once. The dead, and those in a transport, are not
  waited for. `Add(unit)` gives a new member the first free spot.
- In the game (3.0.1.24371), squads of footmen and knights, every third unit slowed to 200, marched about 3,100. Ten
  came to their spots within 1.3 s of each other, the last after 16 to 18 s, and thirty within 2.4 s, the last after
  21 s, with 7 to 8 orders each. Round a wall with a gap 256 wide, 3,500 along the route, thirty came within 2.7 s, the
  last after 38 to 41 s, up to 1,900 apart on the way. Ten sent by one plain `move` each to the same place came
  within 400 of it 6.3 s apart.
- A straight march goes to its place as if nothing were in the way, so give it a route round walls and cliffs. A
  march along a route goes first to the end of the stretch between two points nearest the squad's centre.
- `Stand` and `March` to a place within 32 of the one they have change nothing, nor does `March` along the same route,
  so a brain can call them at every think.

In a tree, `Lead` works in any brain's, a player's too, and `KeepPlace` in a member's own:

```csharp
// A commander: a player brain whose members have no brains of their own.
tree = new Tree(this, Lead(squad, Orders.Attack));   // Running on the way, Succeeded once the squad has arrived

// A soldier: each member's own brain, with a fighter; it fights what it meets, else keeps its place.
tree = new Tree(this, Select(When(fighter.Meets, Fight(fighter)), KeepPlace(squad)));
```

- `Lead` fails with no place, or with no living member outside a transport. `KeepPlace` succeeds at the member's spot
  around the squad's place, and fails for a unit that is no member and one that can't get nearer, as `MoveTo` does. Put
  it in every member's brain: one that doesn't walk holds the march up, 3 s at each step.
- A fast simulation shows the spots, the pace and the orders, but not crowding, as its units have no collision.

## AI: tools

In a development build, the [debug mode](build.md#debug-mode) shows what a brain thinks and lets you push it from chat. Select
a unit, a player or the game holding a brain (Ctrl + click, or `-brain Guard`), and the panel shows each of its brains:

```
Guard  every 0.25 s  logged
1 > Select
2   When hurt false
3     MoveTo
4 >   Repeat
5 >     Sequence
6 >       FollowRoute
7         FollowRoute
choice 1
8 > flee 0.73  life 0.20, enemies near 4.00
9   fight 0.27
facts
  hurt false 0.1 s
  food (Player 1) 12 3.0 s
```

- The head line: the brain's class, how it thinks (every so many seconds, or on wake), and `logged` while the log
  follows it.
- Its trees, in the order made, a line a node: indented by depth, `>` on a running node, the fact a `When`, `If` or
  `Attack` was made with, a `When`'s or `If`'s last value, and `forced`.
- Its choices, each one picked on the brain's blackboard: the options with their last scores, `>` on `Current`, and the
  current one's inputs with their last values.
- Its facts: every fact held on its blackboard and up its chain, with its value and age; one from up the chain says
  whose. An enum shows as its number, as the game's Lua keeps it.
- Nodes and options are numbered for `-force`, through the object's brains in the order added: each brain's trees
  depth first, then its choices' options. A brain whose lines don't fit shows each subtree that isn't running as one
  line ending in `+n`, the nodes it folds, and the numbers skip them.

| Chat | Does |
|---|---|
| `-brain Guard` | counts the brains of a class (in any case) and selects the next object holding one |
| `-brainlog` | logs the selected object's brains; `-brainlog Guard` every brain of a class, those made later too; either again stops the log and writes it to `CustomMapData\Moonwell\brains.txt` |
| `-force 3` | forces line 3: a `Select`'s or `Pick`'s child runs, the parent trying no other; a `When`'s condition reads true; a choice's option wins whatever the scores. `-force` alone lets go of every force on the selected object |
| `-fact hurt true` | sets a written fact for the selected object's brains where each one's read finds it, up its chain (its own blackboard, its player's, the game's), or on its own when none holds it: the value is the last word, read as the fact's `int`, `float`, `bool` (`true`, `false`, `1`, `0`) or `string` |
| `-fact game food 0` | sets it on the game's blackboard; `-fact player food 0` on the selected brain's player's, or with nothing selected yours |
| `-wake` | wakes the selected object's brains |

- The log keeps a line only when what won changes: a choice's `Current`, a `Select` or `Pick` running another child, or
  a `When` cutting in or ending. A line has the game time, the brain's object (and its class when the object holds
  more than one brain), the change, and up to 8 facts the brain read in that think, with their values and ages:

  ```
  12.25 Footman 3  choice 1: flee 0.61 (was fight 0.40)  life 0.31 0.2s, enemies near 4 0.1s
  12.40 Footman 3  tree: line 2 When hurt cut in  hurt true 0.0s
  ```

  One log runs at a time. It keeps the newest 2,000 lines, and the panel shows the last 5 while it runs.
- A brain adds lines of its own reasoning with `Log(text)`, for a rule-based brain whose decisions are no choice or
  tree: written in a think, a line is kept at the think's end, before its choices' and trees' changes, with the facts
  read in that think; written anywhere else, at once with none. Nothing while the log doesn't follow the brain, and a
  release build leaves the call out, text and all.

  ```csharp
  if (Read(FarmsMake) < Read(ColonyEats))
  {
      Log("farms short: " + Read(FarmsMake) + " for " + Read(ColonyEats));
      PostFarm();
  }
  ```

- A force holds until `-force` alone, with the mode off too. A `When` forced in a `Select` is both: the select runs it,
  and its condition reads true.
- `-fact` finds the fact by its name, in any case, among the facts made so far. It refuses a worked-out fact, a name
  two facts share, and a fact of another type. A fact whose own name starts with `game` or `player` is still found by
  its whole name. Up the chain, `-fact food 0` on a unit whose player holds `food` changes it for every brain of that
  player, as their reads find it there; a brain holding its own copy reads that first.
- The commands answer only while the mode is on and are listed by `-help`; a map's own command of the same name wins,
  with a plain note once, not a failure (since 0.38.0).
  Everything they read and change is the same on every machine. A release build has none of it.
