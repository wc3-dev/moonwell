# Maths, terrain and pathing

[Guide](../guide.md)

## Maths

Add the `Moonwell.Maths` package (the template's `.csproj` has the line, commented) for vectors, angles, easing,
bounds, polygons and raycasts. A map that does not reference it carries none of its code.

```csharp
var start = target.Position();
var end = start.Offset(caster.AngleToPoint(target), 300f);
target.PlaceAt(Vector2.Lerp(start, end, Ease.OutQuad(t)));
```

- Angles are degrees, as `Facing`: 0 along +X, 90 along +Y. `MathF.Sin` takes radians; use `Angles.Sin`.
- y grows north, where Godot's grows down the screen: `Vector2.Up` is `(0, 1)` here and `(0, -1)` there, and `Rotated`
  and `Cross` turn the other way on the screen. In a `Vector3`, height is Z, as in the game's natives; Godot's is Y.
- `Vector2`, `Vector3`, `Bounds`, `Ray` and `RayHit` are values that never change once made, so they are shared and
  never copied. Their names follow Godot's where the idea is the same.
- A `Bounds` is made by `FromCorners`, `FromSize` or `FromCenter`. Its edges are inside it: `Contains` counts all four,
  and `Intersects` counts touching. Godot's `Rect2` leaves them out.
- In the game a vector is a table to make: in code that runs every tick on many objects, use the float forms in
  `Maths` (`Maths.Distance`, `Maths.AngleToPoint`, `Maths.Polar`), which make none.
- `unit.Position()` is a method. `PlaceAt` ignores pathing and keeps the unit's order, which a push wants; `Teleport` (since 0.67.0; `MoveTo` before)
  goes through pathing and ends it.
- `unit.OrderAt("move", place)`, `owner.CreateUnit<Footman>(place, scope)` and `player.Start()` take or give a
  `Vector2` where core takes two floats. `CreateUnit` is the owner's method, as a package can add no static method to
  `Unit`.
- `Raycast.Circle`, `Segment`, `Bounds` and `Polygon` give the first hit along a segment in an `out` value, with a
  normal for `Bounce` and `Slide`. After a hit, a step goes on for the rest of its time with the new velocity, as
  below; moved only to `hit.Point`, something pulled into a surface at every step (by gravity) hits at the start of each
  step and stands where it landed. A segment that starts on a surface (within 0.02) hits it only when it goes in, and
  the hit is then put on the surface; one that starts deeper inside hits at once, with the normal against its direction.
- A wall (`Segment`) has no inside, so a point that slides along it, or meets it within 0.01 of where another wall
  joins it, can end up on its far side. Make something solid from a `Polygon` or `Bounds`.
- The game's numbers are not .NET's. These pass on .NET and go wrong only in the game:
  - A float that should be whole can land just under it, and a cast truncates: with `count` at 10, `(int)(count * 0.7f)`
    is 6. Round first: `(int)MathF.Round(count * 0.7f)`.
  - A loop on a float can run once more: `for (var t = 0f; t < 1f; t += 0.1f)` runs 11 times. Count in an `int` and work
    out `t = i * 0.1f`.
  - Added-up floats run low: a clock adding 0.03 each tick is 15 s short after an hour, and an addition drops what is
    below two float steps of its result (0.004 at 20,000). Count ticks in an `int` and multiply, or step by 1/32, which
    stays exact.
  - Compare with `Near`, not `==`: its own tolerance grows with the value, as a float's step does. It sees only the two
    numbers, so a short distance read at 20,000, where points are off by 0.002, needs a tolerance: `Near(a, b, 0.01f)`.
  - `MathF.Sqrt` is up to 2 parts in 100,000 high; `Maths.Sqrt`, `Length` and `DistanceTo` are right to a float's
    rounding. Sines and cosines are off by up to 6 parts in a million.
  - Dividing by 0 gives a number, and which one depends on what is divided (1 gives 2^127, 100 gives 0). A product past
    the float's range gives 0 or nonsense (1e30 times 1e30 is 0). Test first (MW0042).

```csharp
var left = dt;                                     // the step's seconds
for (var hits = 0; hits < 4 && left > 0f; hits++)  // at most 4 hits in a step
{
    var to = pos + vel * left;
    if (!Raycast.Polygon(pos, to, rock, out var hit)) { pos = to; break; }
    pos = hit.Point;
    vel = vel.Slide(hit.Normal);                   // or Bounce
    left *= 1f - hit.Fraction;
}
```

## Terrain

Add the `Moonwell.Terrain` package (the template's `.csproj` has the line, commented) for the ground's height, slope,
pathing and rays. A map that does not reference it carries none of its code and no grid.

```csharp
var z = Terrain.Height(target.X, target.Y);     // or Terrain.Height(target.Position())
if (Terrain.Raycast(from, to, out var hit)) { /* the missile meets the ground at hit.Point */ }
```

- The build writes the height grid from the map's terrain file, so it is the same on every machine. It does not see
  deformations or bridges; `Terrain.LocalHeight`, inside `Local.For` only, reads the live height and sees both.
- A height blends the four corners of each 128 tile, as the game does. It is the game's at the corners, and on Lost
  Temple it fit the game's within 0.05 on 8,536 of the 8,648 sloped tiles away from cliffs, ramps and water. Within 128
  of a cliff or ramp it is rough, up to 96 off, and it can miss at water's edge; over the rest of the ground it was 0.05
  off on average and 77 at worst. `IsCliff` tells a cliff tile, for treating it as a wall, and `CliffLevel(x, y)` the
  cliff level of the corner nearest a point, the number World Editor saved (2 is the ground at height 0, each level 128
  higher). Water reads its surface where that is above the ground. Over the water at the map's outer edge, far outside the playable area, heights can differ
  from the game's.
- `IsWalkable`, `IsFlyable`, `IsBuildable` and `IsWater` are terrain only, as the game's own. After changing pathing with
  natives, call `Terrain.Refresh(area)`, or ask the game at once with `Terrain.IsWalkableNow(x, y)`, which keeps nothing
  and costs one native call; the game's walkable read does not see a building's footprint (seen 10-01), and what it reads
  after a destructable is removed is not checked in the game. `CanStand` also sees trees and buildings and needs walkable ground, but it
  places a hidden item, so it changes game state and is not for `Local.For`.
- `Terrain.StartingPathing` (since 0.36.0; `IsWalkable`, `IsFlyable`, `IsBuildable` and `IsWater`, as the others) reads what the map's
  pathing file allowed before the game started: no tree, building, unit or change made in the game, and no game call, so
  every machine reads the same. The map class sets `KeepPathing = true;` for the build to keep the file's cells (they cost
  script length: see the map settings); a map that keeps none gets an `InvalidOperationException` that says so. It is not
  `Terrain.Pathing`, as `Pathing` is the kinds `Block` and `Allow` take. A cell written walkable under a placed bridge
  reads as the file has it, as `IsWalkable` does.
- Pathing is read from the game a block of 16 by 16 cells of 32 at a time, the first time a cell in it is asked for
  (1,024 reads, about 0.3 ms), and kept: all of the largest map is about 8 MB of Lua's memory in the test host's Lua
  (not measured in the game).
- On a bridge, `Height` reads the water or ground beneath, and `CanStand` reads false. `IsWalkable` reads the map's
  pathing file, which World Editor writes walkable under a placed bridge's deck; under a bridge made at runtime, or in
  a map whose pathing file a tool wrote, it reads the water or ground beneath.
- `Terrain.Raycast(from, to, out hit)` is for a missile against the ground; a ridge narrower than 32 can be stepped over.
- Each query of a point takes `(x, y)` or a `Vector2`. A vector is a table in the game's Lua, so code that runs every
  tick on many points passes the floats.
  As with the maths raycasts, a missile goes on when its step moves on after a hit for the rest of its time. Only the
  part of a ray over the map is cast: past the map's edge it meets nothing, and a long ray reads the ground at most
  about 2,700 times (across the largest map, about 25 ms).
- A `Height` read costs about 9 microseconds in the game, so code that runs every tick on many objects should read it
  sparingly.

### Changing the ground

Every change is held in a scope and taken back when it, or the scope, ends; `Game.Instance` keeps it for the game. Each
returns a `TerrainChange` to `End()` early.

```csharp
Terrain.Raise(x, y, 300f, 200f, Game.Instance);                     // a hill; Lower digs
Terrain.Block(x, y, 128f, Pathing.Walk | Pathing.Build, cast);      // Allow gives pathing
Terrain.SetTile(x, y, Tile.LordaeronSummerGrass, 256f, cast);      // or a Bounds
Terrain.Blight(x, y, 400f, Game.Instance);                          // Cleanse takes it off
Terrain.WaterTint(new Color(120, 255, 120), poison);
Terrain.Ripple(x, y, 400f, 30f, 2f);                                // Wave and Shake too: look only
```

- Where changes of a kind overlap, the newest held wins, and ending one shows what is under it. Raises add up, as the
  game's craters do. `Height`, `Normal`, `Raycast` and physics follow a raise on every machine; ripples, waves and
  shakes are only for the look.
- A raise moves each corner it reaches by its amount rounded to the nearest quarter, with one lasting crater of the
  game's at that corner alone (duration 1, which both graphics modes draw; one of duration 0 reads the same but is often
  drawn flat). The game keeps its ground in quarters, so `Height` and the game's own ground (`LocalHeight`) agree at
  every corner, and ending a raise takes off exactly its own, however often the same ground is raised. A raise costs a
  crater for each corner it moves, and as many again to take back: a round one centred on a corner up to 9 at radius 256,
  25 at 384, 45 at 512, 109 at 768 and 193 at 1024 (fewer where the amount rounds to 0 near the rim).
- The game's `TerrainDeformStop` takes back nothing of such a crater, so a save can't be made without the raised ground,
  and a save reads and asks nothing. A load drops that ground: at the load event the game reads its own ground at every
  raised corner, in classic and Reforged (3.0.1.24371). So at a load Moonwell reads the ground at every corner its
  raises hold, and where a corner reads the game's own ground there (read once, when Moonwell first raised it) with
  none of its raises, it makes them again; a corner reading anything else is left as the game has it (kept by a load,
  or changed by the map's own code, which Moonwell can't tell apart). It reads at the game's pace, the 5,000 corners a
  second it shares with raises, so after a load a player sees raised ground flat until the look has passed it: a few
  thousand corners come back within a second, a whole generated 480 map in about 44 s, while `Height` is right at
  once. What it sets right is each machine's own and changes nothing the machines share. It looks three times, once no
  crater waits and a second apart after. It also paints its tiles again at a load, before `OnGameLoaded`, as a load
  shows the map's own. Pathing, blight and the water's tint last by themselves (the tint was seen in classic graphics
  only). Craters and tiles a map makes with natives are not looked after.
- Pathing changes are per 32 cell, and the reads see them at once. `Block` and `Allow` take the cells whose centre is
  in the rect or circle, so a wall with an edge off a multiple of 32 can leave out the row a grid's `Block(bounds)`
  (every cell it covers) takes: put each edge on a multiple of 32.
  A tile is painted per 128 corner; the game draws only
  the map's own tiles, so a development build reports another. The map class lists the tiles its code paints,
  `Tiles.Add(Tile.LordaeronWinterSnow, Tile.BarrensDesert);`, and the build adds those World Editor's list lacks to its
  end, painted ground unchanged, and marks the list custom as World Editor does when its list is changed: Reforged
  graphics draw a listed tile of another tileset than the map's as the map's own ground without that mark (Winter snow
  on a Summer map as dirt), while classic graphics draw it either way (3.0.1.24371). The game draws up to 64 (16 in a
  map saved before patch 2.0.3); past that the build fails.
  A tile that needs Reforged graphics (its summary says so: 46 of Lordaeron Capital, Lordaeron Capital Ruins,
  Undercity, Cityscape Ruins and Misc) in the list keeps the map from starting in classic graphics: the game opens it,
  runs none of its script and says nothing (3.0.1.24371). The build fails on one in a map that supports classic
  graphics; set `SupportedGraphics = GraphicsModes.Reforged` (World Editor: Supported Modes), or use another tile.
- The core reads and paints tiles with no package and no scope: `GroundTiles.At(x, y)` and `GroundTiles.VariationAt(x, y)`
  read the corner nearest a point, and `GroundTiles.Paint(x, y, tile, variation: -1, area: 1, shape: TileShape.Square)`
  paints it for good. `area` 1 paints the one corner and area n the corners within n - 1 corners of it, `TileShape.Circle`
  or `Square` (area 2 is 5 or 9 corners, area 3 is 13 or 25; area 0 paints nothing). That paint is the game's and nothing
  more: it ends with no scope and Moonwell does not paint it again after a load, so for ground that comes back use
  `Terrain.SetTile`. `Terrain.Tile` reads through `GroundTiles.At`, and `SetTile` paints through `GroundTiles.Paint`, one
  corner each. The tile is a number as `Tile`'s, and the map's tile list still decides what is drawn.
- `GroundTiles.Replace(from, to, scope)` makes every corner of the whole map that holds one tile hold another, and
  `GroundTiles.Replace(from, to, left, bottom, right, top, scope)` those in a rect. It reads each corner and paints the
  ones that match, so a map of 480 by 480 (231,000 corners, 65 by 65 on a 64 map) is not done in one frame: it takes 1,500
  corners every 1/32 s, about 5 s on a 480 map (`cornersPerStep` changes that). It returns a `TileRetile` with
  `Progress` (0 to 1), `IsDone`, `Examined` and `Painted`, and calls the `done` given once, at the end. Ending its scope
  stops it, and what it painted stays. It is the game's paint as `GroundTiles.Paint` is: not held, not painted again
  after a load. How long the game's reads take over a whole map has not been measured: the default step is a guess
  from the 3 µs a paint took (not checked in the game), so set a smaller `cornersPerStep` if a frame stutters.
- `Raise`, `SetTile` and `Block` also take a grid of corners as one change: `Terrain.Raise(x, y, columns, amounts,
  scope)` moves each corner by its own amount, from the map's corner nearest `(x, y)`, row by row from the bottom
  left. An amount or tile of 0, or `Pathing.None`, leaves a corner. A blocked corner takes the 16 cells around it.
- The game makes a corner's crater in 9 to 16 µs, the same with 220,000 made, as long as it is asked for no more than
  about 5,000 a second; at 20,000 a second each cost 11 µs at first and 600 µs past 200,000, with frames of seconds
  (3.0.1.24371, classic graphics). So Moonwell asks at most 5,000 a second, 500 at once: a raise of more corners has
  them asked over the next moments, in order. `Height` has a raise at once; the game's ground and what is drawn follow
  as `Terrain.CratersWaiting` comes down to 0. A raise costs a crater a corner it moves, to make and again to take
  back. `Terrain.Raise(x, y, columns, amounts,
  scope, spacing: 4, radius: 768f)` gives the amounts one every `spacing` corners, each moving the corners within its
  radius by its amount x cos(90 degrees x distance / radius), so a corner moves by the sum of those that reach it; it
  is a shape, not a saving: each corner it moves still takes a crater.
- Blight and cleanse work on the game's 128 tiles: a rect (`Blight(Bounds)`, `Cleanse(Bounds)`) changes every tile it
  touches, so even a rect of 32 changes one tile, or four on a tile corner. The game's own `SetBlightRect` changes only
  the tiles whose centre lies inside the rect, which left a rect under 128 on a corner changing nothing, so Moonwell
  moves the rect's edges out to the tile lines first (seen 12-13). The round form is a block of 2 by 2 tiles at the
  least (a radius of 16 to 160 gave the same 256 square, 3.0.1.24371).
- The game can't take off the blight of a building, and a development build reports a `Cleanse` whose centre stays
  blighted, saying a building near it may hold it (it has not looked). Blight the map was made with goes under an
  ended `Blight` too.
- A corner under blight reads the painted tile for 0.1 s at least and rough dirt (`Ldro`) at 1 s, and keeps it after
  the blight ends (seen with a radius of 100 on Lordaeron Summer, 3.0.1.24371; other tilesets and radii not
  measured). A simulation keeps the painted tile, so a test of what `Tile` reads under blight shows the game's rough
  dirt only in the game.
- Near blight, also just outside it, `Tile` can read another tile than the one painted, and at other corners after a
  load, so don't rely on it there. Seen with two blights of radius 256 on Lordaeron Summer, before a save and after
  each of three loads: rough dirt, at most 572 from a blight's centre, which is what that run saw and not a known
  limit (3.0.1.24371, classic graphics; Reforged not tested). That the game changes these tiles is a conclusion: none
  differed at the load, just after Moonwell painted its tiles again, and some did within half a second, when Moonwell
  painted none.
- The water can't be made, moved or raised at runtime. `WaterTint` multiplies its colour: white leaves it.
- `Terrain.Spread(radius, speed, (r, scope) => ..., scope)` grows a change from nothing to a radius; `Terrain.Trail(unit,
  seconds, (x, y, scope) => ..., scope)` lays one behind a moving unit, each piece ending after its seconds.

## Pathing

Add the `Moonwell.Pathing` package for where a unit fits, the nearest spot it can stand, free spots for a group, and
paths by its size. It brings `Moonwell.Terrain` and `Moonwell.Objects` with it.

```csharp
if (!caster.CanStand(x, y)) { var landing = caster.NearestSpot(x, y); }
var spots = Paths.Spots(31f, x, y, 5);           // five free spots, nearest first, not overlapping
var route = unit.FindPath(x, y);                   // route.Points, route.Length, route.Reaches
var lane = Paths.FindPathFor(kind, x1, y1, x2, y2); // the route a unit of a type would get, with no unit made
var turns = Paths.FindPathFor(kind, new[] { start, corner, hall }); // one route through places, in order
if (unit.CanReach(x, y)) { /* it can walk there and stand */ }
Paths.Wall(x1, y1, x2, y2, cast);                  // walkers and ships can't cross it while the scope holds it
if (Paths.CanBuild<Human.Units.Farm>(x, y, player)) { /* the game would take a Farm there */ }
var sites = Paths.BuildSpots<Human.Units.Barracks>(x, y, 3, player); // three places, nearest first, not overlapping
var stands = Paths.BuildPlace<Human.Units.Farm>(x, y);            // where a Farm asked at (x, y) stands
```

- A unit takes a square of the game's 32 cells by its collision size: below 16 one cell, 16 to 31 two, 32 to 47 three,
  48 and up four. A gap of 64 lets sizes up to 31 through; 128 lets every size through.
- `CanStand`, `NearestSpot` and `Spots` are the game's own answer: a hidden helper of the unit's square is put there,
  about 10 microseconds a try. They see terrain, trees, buildings and the units standing there. A unit's own
  `CanStand` and `NearestSpot` leave the unit itself out, so its own place reads free: it gets Ghost (Visible) for the
  moment of the try, which fires no event and keeps its orders and selection.
- `FindPath` and `CanReach` are Moonwell's own search on the same cells. They see terrain, destructables, buildings and
  pathing set by code, never units. A target that can't be reached gives the route to the reachable spot nearest it,
  where the game's own walker would stop, with `Reaches` false, however far away the target is: a route to a hall ends
  beside it. How far the route's last point is from the target tells a stop beside it from one across a river. The
  game's walkers also go round units that stand in the way when they are ordered, and stop farther from a unit than its
  square needs.
- A route never squeezes between two blocked cells that touch only at a corner, as the game's walkers don't.
- A test that runs on .NET gets the same route as the game: the search decides by whole numbers only, which .NET,
  desktop Lua and the game's 32-bit integers give alike, where the game's floats round differently from both.
- A search costs about the cells that look nearer than the way round what is in it. A target a unit can't stand on,
  such as a hall's middle, is searched for from both ends, which share what they find, and the end that meets what is
  in the way first takes the cells, so buildings round it cost a far search about what they cost a short one from
  beside them, and a hall behind a wall 4,000 long about what the nearer end alone costs, 21,100 cells asked on a
  ground not asked before where a cell each in turn asked 31,400. A map's lane searches to halls past their barracks
  and towers ask at most 940.
- `Paths.FindPathFor(typeId, places)`, or `Paths.FindPath(size, places)`, gives one route from the first place through
  each of the others in order, such as a lane that turns at chosen corners. Where a place can't be reached, the route
  goes to the reachable spot nearest it and on from there. `Reaches` is true only when every place after the first is
  reached. A place whose route stops beside it doesn't count as reached, so a hall among the places makes it false,
  whether it is last or in the middle. The first place is where the route starts, and whether a unit can stand there
  isn't checked. A place listed twice in a row becomes one point. Fewer than two places throw an `ArgumentException`, and
  each place after the first costs a search.
- A `LaneWalker` and `squad.March` walk a route through places as any other. They take it up at the end of the stretch
  (the straight line between two points) nearest them, the later of two equally near, and a `LaneWalker` does so again
  after each fight. So after a fight beside its stretch it still goes to the corner ahead. It can skip the corner when
  the fight ends inside it, nearer the stretch after it or as near, or past it, and it can skip more where the route
  comes back near itself. A lane whose walkers must pass each corner needs a route for each stretch, with the brain's
  `Route` set to the next one when its unit is within 64 of the end.
- `Paths.FindPathFor(typeId, ...)`, `Paths.CollisionOf(typeId)` and `Paths.MovementOf(typeId)` read a unit type's
  collision size and movement from the map's object data (the standard unit, the map's own change of it in World
  Editor, or its declared class), so no unit of the type has to be made to ask. The build writes the table only into a
  map whose code calls one of them. A unit's own collision can change in the game; these give its type's.
- `Paths.Wall` takes walking and floating from the cells along a line through `Terrain.Block`, one cell thick; fliers
  cross it. It ends with its scope.
- Ships take `Movement.Float`, amphibious units `Movement.Amphibious` and fliers `Movement.Fly` (a straight line); a
  unit's own calls take its movement from the unit. Foot, horse and hover units are all `Movement.Ground`.
- A path search keeps what the game said of each cell. Moonwell's own destructable changes, the buildings it sees come
  and go, a building's death, and the death of a destructable next to a cell a search found blocked all drop it. After
  changing destructables or buildings with natives, call `Paths.Refresh(area)`.
- `Paths.CanBuild<T>(x, y)` (or `CanBuild(typeId, x, y)`) answers as the game's placement answers a worker's build
  order, checked against the game at 69,221 places: the building takes every cell of its pathing texture, the
  unbuildable ring of a Town Hall's or a Barracks' texture too, so two such buildings stand 512 or 384 apart, not
  touching; every cell must be in the playable area, on ground its object data allows (buildable for most, every cell
  blighted for a Ziggurat; cells that are only unwalkable don't matter), clear of other buildings' cells, trees and
  other destructables; and a building that takes gold in (a Town Hall or Great Hall, with Return Gold and Lumber) stands
  768 or more from every gold mine. The place is first moved onto the building's grid, as the game moves it:
  `BuildPlace` gives it (a Farm asked at (100, -100) stands at (64, -64), a Burrow at (96, -96)).
- Units count only when a builder's player is given: then every ground unit on the building's cells refuses it,
  but that player's own unpaused units, which the game pushes aside when the building is laid down. Fliers and hidden
  units never count. Without a player, no unit does.
- `Paths.BuildSpots<T>(x, y, count)` is to buildings what `Spots` is to units: up to `count` places nearest the point,
  each one `CanBuild` takes, none on another's cells, out to 1,024 each way. It looks at the units round the area once,
  so ten Farms take about 10 ms in the game and four Town Halls about 30 ms; one `CanBuild` takes 35 microseconds for a
  Farm and 0.3 ms for a Town Hall.
- They don't ask about the player's gold, its tech or whether a worker can reach the place, and they don't check a
  shipyard's water, which their object data asks for in a way not yet measured. The build writes the buildings' cells
  and rules into a map whose code calls one of them, from the game's own pathing textures or the map's own TGA in its
  folder or assets.
- While a worker walks to lay a building down, `unit.CurrentOrder` (and the order reactions' `order.Name`) is the
  building's four-character id, `"hhou"` for a Farm: the game gives that order no name of its own.
- These calls move a hidden helper or item, so they change game state and are not for `Local.For`; `BuildPlace` only
  reads the table, and so do `CollisionOf` and `MovementOf`. `Refresh` and `Wall` change what every machine shares, and
  are not for `Local.For` either.

### Grids and flow fields for mazing (since 0.40.0)

A tower defense map lets players build towers that bend the creeps' way, and refuses a tower that closes it. `Grid2D`
and `FlowField` (`Moonwell.Pathing`) are for that: a grid of open and blocked cells, and the shortest way from every
cell to a goal, through waypoints if the map has them.

```csharp
// Once, at the start: the grid from the game's pathing over the lane's area, 64 wide cells.
var grid = Grid2D.FromPathing(Bounds.FromCorners(new Vector2(-2048f, -2048f), new Vector2(2048f, 2048f)));
var waypoints = new[] { grid.IndexAt(-1800f, 1800f), grid.IndexAt(1800f, 1800f), grid.IndexAt(1800f, -1800f) };
var field = FlowField.Through(grid, waypoints);     // leg 0 to waypoint 1, leg 1 to waypoint 2, leg 2 to the goal
var spawn = grid.IndexAt(-1800f, -1800f);

// A creep: its leg is its own state; every half second it is ordered two cells along the field.
var leg = 0;
Every(0.5f, () =>
{
    var cell = grid.IndexAt(creep.X, creep.Y);
    leg = field.Advance(cell, leg);                 // on waypoint 1's cell, go on to leg 1
    var way = field.Direction(creep.X, creep.Y, leg);   // a vector of length 1; zero in the goal
    if (way.X != 0f || way.Y != 0f) { creep.OrderAt(Orders.Move, creep.X + way.X * 128f, creep.Y + way.Y * 128f); }
});

// A building: refuse it when it would leave the spawn no path, else block its cells and make the field again.
var footprint = Bounds.FromCenter(new Vector2(x, y), new Vector2(128f, 128f));
if (field.WouldBlock(footprint, spawn))
{
    player.Print("That would close the maze.");
}
else
{
    Build(x, y);
    grid.Block(footprint);
    field = FlowField.Through(grid, waypoints);     // the old field says IsStale
}
```

- `Grid2D.Empty(originX, originY, width, height, cellSize)` or `Empty(bounds, cellSize)` is open ground.
  `Grid2D.FromPathing(bounds, cellSize, movement)` reads the game's pathing as `Paths.FindPath` sees it (terrain,
  destructables, buildings and pathing set by code; not units): a grid cell is blocked when any of the game's 32 cells
  in it is, so a creep is never sent through a gap too small for it. It asks the game about every 32 cell once, so make
  it once and keep it. `Paths.Refresh(area)` first if something changed that Moonwell did not see.
- A cell is a column and a row from the lower left corner, or an index, `row * Width + col` (`Index`, `ColOf`,
  `RowOf`, `IndexAt(x, y)`, `CenterOf(index)`). Outside the grid every cell is blocked. `Block` and `Open` take a cell, a
  rectangle of cells (`Block(col, row, cols, rows)`) or a `Bounds` (every cell it covers, not a cell it only touches).
  `IsBlocked` tells; `Version` goes up at each change.
- The default cell size is 64. A building takes 64 steps of the grid (`Paths.BuildPlace`), and a gap of 64 lets units
  of collision size up to 31 through (see above), so one cell is one tower step and one unit width. Use 128 for a
  big map where every lane is wider, which builds four times faster; use 32 only when towers sit on the 32 grid.
- The field is 8 ways, a straight step costs 70 and a diagonal one 99 (the square root of 2 to within 0.01%), as
  `FindPath` counts, and a diagonal step needs both cells beside it open: creeps do not squeeze between two towers
  that touch at a corner. `Distance(cell, leg)` is the length in those units (`Length` in world units), -1 where no
  way leads. The field is the exact shortest way, 8 ways with the diagonal cost, not a 4 way field smoothed after:
  smoothing needs a line check for each cell and cuts corners the rule forbids. It needs a heap, not a plain queue.
- Of equal ways a cell steps to the first of east, north, west, south, north east, north west, south west, south
  east, on every machine. A field is whole numbers and arrays; `Next`, `Step`, `Distance` and `Reaches` allocate
  nothing (`Direction` and `CenterOf` make a vector, which in Lua is a table).
- `FlowField.To(grid, col, row)` is one goal; `To(grid, goalCells)` is several, each cell leading to the nearest;
  `Through(grid, waypointCells)` is one leg for each waypoint, the last the goal, and costs one build each. A unit
  keeps its own `leg` and gives it to `Next`, `Direction` and `Distance`; `Advance(cell, leg)` returns the next leg when
  the cell is the leg's waypoint.
  A goal or waypoint that is blocked or outside the grid reaches nothing: `Reaches` is false from every cell that
  needs it, and no call throws.
- `Reaches(from)` is true when a way leads from the cell through every leg: O(1), it was found when the field was made.
- `WouldBlock(footprint, from)` (or `WouldBlock(col, row, cols, rows, from)`) answers whether blocking the footprint
  would leave no way from the cell through the legs, without changing the grid. It follows the field's own way from
  the cell: when the footprint is not on it, the answer costs a step for each cell of the way and no search. When it
  is, it searches the grid once for each leg with the footprint blocked, stopping at the leg's goal. A footprint on a
  cell, the waypoint or the goal covers it, so that is a block. A map with several spawns asks once for each. A field
  made before the grid changed (`IsStale`) is always searched.
- A field is a picture of the grid when it was made: after `Block` or `Open`, make the field again. Doing it on each
  building is the usual use; for many buildings at once, change the grid first and make one field.
- The package runs in Lua and in .NET alike, and its answers are the same in both (the cases check it). Times, best
  of five, an arena with one cell in eight blocked (a serpentine maze in brackets):

  | | 64 by 64, .NET | 64 by 64, desktop Lua 5.4 | 128 by 128, .NET | 128 by 128, desktop Lua 5.4 |
  |---|---|---|---|---|
  | `To` (build the field) | 1.8 ms (0.9) | 34 ms (10) | 7.8 ms (3.5) | 141 ms (39) |
  | `Through` three waypoints | 6.0 ms (2.0) | 106 ms (30) | 25 ms (8.7) | 444 ms (116) |
  | `WouldBlock` off the way | 3 microseconds | 20 microseconds | 9 microseconds | 50 microseconds |
  | `WouldBlock` on the way, a search | 0.9 ms | 10 ms | 5.2 ms | 43 ms |

  The game's Lua is about 1.5 times slower than desktop Lua: on an open 64 by 64 grid in the game, `FromPathing` took
  123 ms, `To` 49 ms, `Through` three waypoints 153 ms, `WouldBlock` 0.03 ms off the way and 15 ms on it (seen 12-12,
  one run; 128 by 128 is not measured in the game). Build the field when a building is
  placed, not each frame, and for a big grid with many waypoints spread the builds over frames.

## Procedural terrain

Add the `Moonwell.Procgen` package to make ground from a seed while the game runs: hills, the tiles on them, where
units can't walk, and trees. It brings `Moonwell.Terrain` and `Moonwell.Maths` with it.

```csharp
using Moonwell.Procgen;

var hills = new TerrainGenerator(Game.Random.Int(0, 1000000)) { Highest = 400f, FeatureSize = 2048f };
hills.Paint(Tile.LordaeronSummerGrass);
hills.Paint(Tile.LordaeronSummerDirt, fromHeight: 0.5f, cover: 0.6f);   // patches on the upper half
hills.Paint(Tile.LordaeronSummerRock, fromSlope: 25f);                  // later rules paint over earlier ones
hills.Block(Pathing.Walk | Pathing.Build, fromSlope: 35f);
hills.Level(spawn.X, spawn.Y, 512f);                                    // a level place, never blocked
hills.Plan(Terrain.Playable).Apply(Game.Instance);
```

- The same seed, settings and area give the same ground on every machine and in every game. A seed from
  `Game.Random` gives new ground each game; a fixed number gives the same ground each time.
- The ground comes from where each corner is in the world, so an area's hills depend on where it is, and plans of
  one generator meet where their areas touch: plan a world in pieces with `EdgeFade = 0` and the shared edges have
  the same heights, tiles and blocked corners, a `Level` place across an edge too.
- `Plan(area)` only works the ground out: a `TerrainPlan` with a height, a tile and blocked pathing for each 128
  corner. A map may change it (`plan.Heights[column, row]`, `plan.Tiles`, `plan.Blocked`) before `Apply`.
- `Apply(scope)` makes it as terrain changes held in the scope: ending the scope takes the ground back.
- `Make(area, scope)` makes the same ground in steps over frames, for an area that would freeze the game in one go, and
  gives a `TerrainMaking` to draw a bar from (the bar is the map's own):

  ```csharp
  var making = hills.Make(Terrain.Playable, Game.Instance);
  Every(0.1f, () =>
  {
      bar.Value = making.Progress;   // 0 to 1
      label.Text = making.Step;      // "Roads", "Heights", "Tiles", "Blocked", "Trees", "Places"
  });
  making.Done += StartPlay;
  ```

  `Progress` never goes back and is 1 only once the ground is made; `Done` runs once, then. Each step does a fixed
  amount of work counted in corners, never timed, so every machine makes the same corners at the same moment.
  `msPerStep` (4 unless set) is how much: more finishes sooner and costs smooth frames, as suits a loading screen that
  holds play. It takes the settings as they are at the call, so a plan made this way cannot be changed before it is
  made. Ending the scope stops it and takes back what was made so far. A development build reports the first step that
  took over a second of real time, with how many craters the making had asked for by then.
- Heights stay between `Lowest` and `Highest` (150 below to 150 above, unless set), measured from the ground as it
  was; most areas reach close to both, and a few corners sit flat on them. A range all above 0 makes a plateau with
  a steep rim. `EdgeFade` (512 unless set) brings the heights back to the ground at the area's edge, so an area
  inside a hand-made map has no seam; set it to 0 for pieces that meet each other.
- Flat land skips the heights: when every biome the plan reads, at its corners and along its roads, has `Lowest` and
  `Highest` at 0, no hills, fade or craters are worked out, so `Make` goes from the roads to the tiles, with at most a
  short "Heights" step to level its places. A flat biome `Use`d over the whole area hides the generator's own hills, as
  the cells past the area's edge fade to 0 (with an `EdgeFade` of 0 they are read, and hills there bring the heights
  back). A whole 480 by 480 map of flat `SnowyForest` with a road takes 411 steps instead of 986, about 8 s instead of
  20 at 20 ms a step (counted in .NET).
- Every area is raised a crater a corner, each corner once, by its height rounded to the nearest quarter, so the plan's
  heights are the ground's exactly, the game's own too. Big areas are the same ground as the pieces they are made of.
  The game takes about 5,000 corner craters a second (see Terrain), so the heights go at that pace: a whole 480 by
  480 map of `SnowyForest` with a road (219,961 corners) was made at 20 ms a step in 60 s of game time, 67 to 75 s of
  real time, with the longest frame 150 ms in Reforged and 724 ms once in classic, and every corner the plan's height
  in the game (3.0.1.24371). Before
  0.25, raises were single craters the game made slower the more it held, so an area past 20,000 corners was fitted
  with wide craters, smoother hills and 19 s for a whole 480 map; those are gone, and the same seed now gives a big
  area its hills exactly.
- Since 0.15, the same seed gives other ground than in 0.13 and 0.14: the ground follows the world, an area's
  heights are no longer stretched to its own lowest and highest, and a `Level` place is level at the ground as it was.
- A rule's heights are a share of the range (0 lowest, 1 highest) and its slopes are degrees. Slopes are read from the
  heights the plan adds, so the rules fit ground that starts flat.
- The game makes no cliffs, ramps or water while it runs, so the ground is slopes, and tiles come from the map's own
  list: declare the ones `Paint` uses in the map class's `Tiles`. A height changes no pathing by itself: `Block` rules do.
- The minimap keeps the ground World Editor saved (`war3mapMap.blp`): with a whole map made into snowy forest it still
  showed the old tiles and no trees (3.0.1.24371). That nothing redraws it while the game runs is inferred.
- Trees are real destructables: they block, peasants cut them for lumber, they die and `Regrow` brings them back. Three
  rules stand them, each limited by height, slope and tile as `Paint` is:

  ```csharp
  var tree = ObjectTypes.FourCC("LTlt");                              // Summer Tree Wall
  hills.Forest(tree, cover: 0.4f, density: 0.8f, toSlope: 30f);       // patches about 1024 across
  hills.Wall(tree, spacing: 2048f, width: 2f, gaps: 0.15f);           // winding walls, with openings
  hills.Scatter(tree, chance: 0.02f, onTile: Tile.LordaeronSummerGrass); // single trees
  ```

  - `Forest`'s `cover` is as `Paint`'s, and `density` is the share of a patch's corners with a tree. `Wall` stands
    lines through the world about `spacing` apart and `width` trees thick, so they edge open ground and channel
    movement; `gaps` is the share of their length left open, in gaps about 512 across. `Scatter`'s `chance` is the share
    of the corners that get one.
  - A corner has one tree at most, at the corner itself, and a later tree rule takes a corner from an earlier one.
    `onTile` is a tile this generator paints there, so put the `Paint` rules first; 0 (the default) is any corner.
    Trees keep off `Level` places.
  - `variations` is how many models the type has (10 unless set, as the game's tree walls have); each tree takes one
    of them from the seed.
  - The plan holds them as `plan.Trees` (a type for each corner, 0 for none) and `plan.TreeVariations`. `Apply` and
    `Make` stand them after the ground, at its height, so they stand on the hills; `Destructable.Create` with a height
    (`Destructable.Create(type, x, y, Terrain.Height(x, y), scope)`) does the same for a map's own trees, as the game
    draws a destructable made without one at the ground as it was, sunk into a hill. Ending the scope removes every
    tree, cut and dead ones too.
  - Like the ground, the trees follow the world: plans of one generator stand the same trees on a shared edge. To
    make a world in pieces with no tree twice, let each corner belong to one piece (one ends a corner before the next
    starts).
  - Costs (3.0.1.24371): about 45 µs a tree to make and 30 to remove (200 trees in 9 ms and 6 ms). Each tree made and
    removed leaves about 5 KB and a handle id that the game does not give back, and its death registration stays,
    which slows Moonwell's death trigger a little, so a game that makes and takes back forests again and again grows:
    about 20 MB per 10,000 trees. A path search (`FindPath`) round a long wall took about 100 ms.
- Biomes give parts of the world their own hill shape, tiles, trees and blocking. A `Biome` takes the generator's
  settings (`Lowest`, `Highest`, `FeatureSize`, `Layers`, `Roughness`) and rule calls, and the generator's own are the
  ground outside every biome:

  ```csharp
  var snow = new Biome { Lowest = -50f, Highest = 300f };
  snow.Paint(Tile.LordaeronWinterSnow);
  snow.Paint(Tile.LordaeronWinterRock, fromSlope: 22f);
  snow.Forest(ObjectTypes.FourCC("WTst"), cover: 0.5f);

  hills.Use(snow, north);                                       // one kind of land in an area
  hills.Mix(south, 4096f, new Grassland(), new RockyHills());   // several, in patches about 4096 across
  ```

  - `Use` puts one biome in an area. `Mix` puts several in patches about the size across, picked from the seed; a
    biome listed twice covers about twice the ground. Later calls lie over earlier ones.
  - Borders blend over `BiomeBlend` (512 unless set): past the edge of a `Use`'s or `Mix`'s area into what lies under
    it, and across the borders of a `Mix`'s patches. The heights blend smoothly; each corner takes its tiles, trees and
    blocking from one biome, so the border is ragged and each side keeps its own rules. 0 gives sharp borders.
  - A rule's heights are a share of its own biome's range. Level places, roads, `RoadTile` and the edge fade are the
    generator's and work across biomes: a road over a border keeps its easy slope.
  - Borders come from the world, so plans of one generator agree on a border across their edge. A plan reads each
    biome as it is when the plan starts (for `Make`, at the call).
  - Cost, inferred and not measured: a corner reads the hills of every biome with a share of it, and a `Mix` two layers
    of noise for each of its biomes, so a border or a mix of three costs about three times the heights alone.
- Presets are biomes to start from: `Grassland` and `RockyHills` (Lordaeron Summer), `SnowyForest` (Lordaeron Winter)
  and `Desert` (Barrens). Each names its rules, and a map changes them one by one:

  ```csharp
  var north = new SnowyForest();
  north.Highest = 250f;                                       // the hill shape
  north.Trees.Density = 0.4f;                                 // a rule's setting
  north.Trees.Type = ObjectTypes.FourCC("NTtw");
  north.Remove(north.Rock);                                   // drop a rule
  north.Scatter(ObjectTypes.FourCC("NTtw"), chance: 0.02f);   // add one
  hills.Use(north, northArea);
  ```

  - Every rule call (`Paint`, `Block`, `Forest`, `Wall`, `Scatter`), on a biome or the generator, gives its rule, with
    its settings as fields to change later: `FromHeight`, `ToHeight`, `FromSlope`, `ToSlope`, and `Tile` and `Cover`,
    `Kinds`, or `Type`, `OnTile`, `Variations` and the kind's own (`Density`, `Spacing`, `Chance` and so on).
  - The rules each preset names: `Grassland` `Grass`, `DarkGrass`, `Rock`, `Groves`, `Trees`; `RockyHills` `Dirt`,
    `Grass`, `Rock`, `Cliffs` (blocks steep ground), `Trees`; `SnowyForest` `Snow`, `GrassySnow`, `Rock`, `Trees`,
    `Single`; `Desert` `Sand`, `DarkSand`, `Pebbles`, `Rock`, `Trees`.
  - A preset's tiles go in the map's tile list: `Tiles.AddRange(new SnowyForest().Tiles);` in the map class. A map's own
    presets are classes of its own deriving from `Biome`, setting their rules in the constructor as these do.
- Places are level ground for bases, camps, shops and exits: level at the ground as it was, never raised, as the game
  draws buildings and items sunk on raised ground; never blocked, with no trees. A map sets its own with `Level` and has
  the generator pick more from the seed:

  ```csharp
  var home = hills.Level(spawn.X, spawn.Y, 768f);                                  // the map's own spot
  var colony = hills.Level(Bounds.FromCenter(spawn, new Vector2(4096f, 4096f)));   // a clearing 32 by 32 tiles
  var camps = hills.Places("Camp", Terrain.Playable, 20, radius: 320f, spacing: 1500f, from: home, difficulties: 3);
  camps.Add(1, ObjectTypes.FourCC("nkob"), ObjectTypes.FourCC("nkob"));           // a group for difficulty 1
  camps.Add(1, ObjectTypes.FourCC("ngno"), ObjectTypes.FourCC("ngno"));           // another: each camp takes one
  camps.Add(2, ObjectTypes.IdOf<Ogre>(), ObjectTypes.IdOf<Ogre>());               // a class of the map's
  camps.Add(3, ObjectTypes.FourCC("nrdk"));
  var shops = hills.Places("Shop", Terrain.Playable, 2, radius: 384f, owner: Player.NeutralPassive);
  shops.Add(1, ObjectTypes.FourCC("ngme"));                                         // a building goes in the middle
  var gate = hills.Exit("North gate", Terrain.Playable, Side.Top);                  // a spot on the top side
  ```

  - `Places` picks up to the count, each at least `spacing` from every other place and never overlapping one, the whole
    place inside the area; fewer come back when no more fit. With `from`, the nearest share are difficulty 1 and the
    farthest `difficulties`, in even shares; without it, all are 1. The same seed and calls pick the same spots.
  - `Add(difficulty, types...)` adds a group; each place takes one group of its difficulty, picked from the seed, and
    it is made when the place's plan is made: the first type at the centre, the rest in a ring round it facing in,
    owned by Neutral Hostile unless `owner:` says. `place.Units` lists them; ending the scope removes them. A place
    whose difficulty has no group, or one from `Level` or `Exit`, makes nothing.
  - `Exit` puts a place on one side of an area, where it joins the next, at a spot from the seed; the map puts what
    leads on (a gate, a way to the next area) there. Its centre is on the side itself, so on the edge of
    `Terrain.Playable` its outer half is the map's boundary; give a zone's own area for an exit to the next zone.
  - `Level(Bounds)` makes a rectangular place over an area (a region drawn in the editor works too), level, unblocked
    and treeless out to its corners; past its nearest edge it blends back over `blend:`, so the band is as wide all
    round and rounded at its corners. `Places` keeps its spots off it; `Places` and `Exit` themselves stay round.
  - A place reads `Name`, `X`, `Y`, `Radius`, `Width`, `Height`, `IsRectangle`, `Difficulty` and `Units`; a
    rectangle's `Radius` is half its shorter side. It is made by the one plan holding the corner
    nearest its centre (`plan.Places`), so in a world made in pieces each place is made once.
- Roads join places with path data a map can send units along:

  ```csharp
  hills.RoadTile = Tile.LordaeronSummerRoughDirt;
  var top = hills.Road(west, east, through: new Vector2(-6000f, 6000f));     // three lanes between two bases
  var middle = hills.Road(west, east, width: 384f);
  var bottom = hills.Road(west, east, through: new Vector2(6000f, -6000f));
  hills.Join();                                                             // roads until every place is reached
  ```

  - A road runs from one place's centre to the other's, through the points given, bent a little from the seed. Where a
    plan holds it, the ground along it is cut and filled to an easy slope (about 8 degrees), painted with `RoadTile` (0
    leaves the tiles the rules paint), and kept clear of blocked corners and trees; past its edge the ground blends
    back to the hills over 256. It goes over hills, not round them. `Width` is 256 unless set. `Join` adds roads 256
    wide, the shortest gaps first, until every place reaches every other.
  - Roads come from the seed and the calls, not from a plan, so plans of one generator (with `EdgeFade = 0`) agree on a
    road that crosses their edge. They see only the generator's ground: the map's own cliffs, water and buildings are
    not in them, and `unit.CanReach` (`Moonwell.Pathing`) checks the live ground.
  - A road is path data: `Points` from `From` to `To`, a point about every 256 with straight lines down its middle,
    `Length` and `Width`. `road.Toward(place)` gives it as a `Route`, the type `FindPath` gives, ending at that place,
    and `hills.Route(a, b)` the shortest way over the roads (the start alone, with `Reaches` false, when no roads join
    them). Several roads between two places are several lanes; read each one's own.
  - A unit is sent along a route a point at a time, the next order when it is near the point it was sent to:

    ```csharp compile
    public sealed class FollowRoute : UnitComponent   // creep.Add(new FollowRoute(top.Toward(east)))
    {
        private readonly Route route;
        private int next = 1;

        public FollowRoute(Route route) { this.route = route; }

        protected override void OnAdded()
        {
            Unit.OrderAt(Orders.Attack, route.Points[next].X, route.Points[next].Y);   // attack-move: fights on the way
            Every(0.25f, () =>
            {
                if (next == route.Points.Count - 1 || new Vector2(Unit.X, Unit.Y).DistanceTo(route.Points[next]) > 192f) return;
                next++;
                Unit.OrderAt(Orders.Attack, route.Points[next].X, route.Points[next].Y);
            });
        }
    }
    ```

  - `road.Outline(from, to)` is a `Polygon` of a stretch of it, from one length along it to another, as wide as the
    road, for an area that hears units enter and leave that stretch (`Moonwell.Areas`); with no lengths, the whole road:

    ```csharp
    public sealed class LaneSection : Area
    {
        public LaneSection(Polygon stretch) { Shape = AreaShape.Polygon(stretch); }
        public override void OnUnitEntered(Unit enteringUnit) { /* a creep wave reached this stretch */ }
    }

    Game.Instance.Add(new LaneSection(top.Outline(0f, top.Length / 3f)));
    ```

  - Costs, inferred and not yet measured: a road near a plan about 15 µs a point and 1 µs a corner near it, a group
    about 0.3 ms a unit. `Make` works roads out first, as "Roads", and makes the groups last, as "Places".
- A growing world makes the ground only near heroes, a chunk at a time, for a world too big to make at once:

  ```csharp
  var world = hills.Grow(Terrain.Playable, Game.Instance);   // chunks of 16 by 16 corners, 2048 across
  world.Made += chunk => { /* chunk.Area, and chunk.Scope: what the map makes in it goes with it */ };
  world.TakingBack += chunk => { /* just before its ground goes */ };
  ```

  - Every living hero, any player's, makes the chunks within `Near` of it (2048 unless set), nearest first; a made
    chunk is taken back once every hero is farther than `Far` (4096). A dead hero holds none until it lives again.
    `chunkSize:` in `Grow` sets the corners a chunk is across.
  - A chunk's ground is its part of `Plan(area)`: each chunk holds its own corners, so chunks meet in any order, come
    back the same, and the world's own edge fades by `EdgeFade` as a whole plan's does. Set the generator and its
    biomes up before `Grow`: a chunk is made from the settings and rules as they are when it is made.
  - Chunks are made one at a time in steps of 4 ms, as `Make` makes ground, and taken back one a step, so no frame
    does more than one.
  - Once a chunk is made, a unit by one of its new trees or blocked corners is put back through the game's pathing at
    its own place (`Teleport`): the game finds the nearest free spot, and the unit's order ends. Flying, hidden and dead
    units are left as they are. Then `Made` runs. Taking a chunk back traps nobody, and moves nobody.
  - Taking a chunk back removes its heights, tiles, blocked corners and trees, cut and dead ones too, and what the map
    made in `chunk.Scope`. A cut tree stands again when its chunk is made again.
  - A camp is made the first time its chunk is, and is held by the world, not the chunk: it stays while the chunk is
    gone, on level ground that never changes, so a cleared camp stays cleared.
  - Ending the scope the world was grown in takes all of it back, camps too, with no `TakingBack`.
  - Each tree made and taken back leaves about 5 KB and a handle id behind (3.0.1.24371), so a chunk of 50 trees taken
    back and made again 100 times grows the game by about 25 MB. The gap between `Near` and `Far` keeps a hero walking
    along a chunk's edge from making it again and again; keep it at least a chunk wide.
  - Its chunks are raised a crater a corner and taken back with as many again: a chunk of 16 by 16 is about 256 craters
    each way, about 3 ms of the game's work at 12 µs a crater, which stays the same however many were made (3.0.1.24371).
- `Noise` and `Field` are the numbers under it, for a map's own generators: `Noise.At(seed, x, y)` is smooth noise
  from 0 to 1, `Noise.Layered` adds finer layers, and a `Field` is a grid of numbers to fill (`Field.FromNoise`),
  `Normalize`, `FadeEdges` and `Smooth`.
- Inside `Local.For` a generator, a biome and its rules, a plan, a place, a road, a field and `Noise` are read, and
  `Plan` and `Field.FromNoise` make what only the block holds. Setting a number, adding a rule, a place or a road,
  `Make`, `Grow`, `Apply` and a field's `Normalize`, `FadeEdges` and `Smooth` change an object every machine holds or
  the game, and are not for `Local.For` (MW0001).
- A plan of 53 by 53 corners took 62 ms to work out in the game, and its 2,601 craters 14 ms to make (3.0.1.24371).
  Planned and made in one go with tiles and blocked corners it took 132 ms, a frozen frame; made in steps of 1 to
  8 ms no frame was longer than the game's own (about 30 ms), and at 4 ms a step it took 1 s (3.0.1.24371).
