# Old maps and C# the Lua cannot run

[Guide](../guide.md)

## Old maps

`moonwell import <map> <name>` makes a project from an existing map, JASS or Lua, a `.w3x`, `.w3m` or a map saved as a
folder, so it plays as it did and its triggers move to C# one at a time:

- The map's files go into `map`, all but its script, and its settings stay World Editor's, as `Map.cs` sets none.
- A `.gitattributes` with `map.w3x/** -text` comes with the project, as with `moonwell new`, so git keeps the map's SLK, txt, fdf and toc files byte for byte.
- Its object data becomes declared classes in `Objects/`, one file per tab (the objects Moonwell's build adds to a map it
  built, the pathing helpers, the file store, the stat bonuses and the caster dummy, are left out, and `import` says how
  many; so is a buff's carrier ability, known by its shape, and its id becomes the `Carrier` of the buff's class): a new object with its `[ObjectId]`, a changed
  standard one `[Replaces]`, each named from its name in the editor, each field set as the standard classes have it, on `Default`, a
  value past World Editor's limits under `[BeyondLimits]`, a buff given a free carrier id. An object with a field the
  classes cannot say (a field Moonwell has no table of) stays whole in the object
  files, which the build keeps beside the classes; `import` lists each with why. An object that names one kept in the
  files, or one of the game's that Moonwell has no class of, names it by its id (`Default.Requires.Add("tec1")`). An emptied
  reference is `Clear()` and an empty choice `None`. Since 0.42.0 a field the typed member cannot say, such as an empty
  text a choice has no member for (`ucs2`), an empty name, a hero's level (`Default.Set("ulev", 5)`, as a hero's fields have no
  `Level`), or a hero's field on a unit that is no hero's, is a raw
  `Default.Set("id", value)` line with a short comment saying why, instead of leaving the object in the files. A list that repeats an entry is built by `Append`, and a list the
  game has for each level (an upgrade's requirements, a spell book's spells) comes across level by level, `At(2)`.
  Each value is held to the limits the build holds a class to, read from the same attributes: one the build takes only
  under `[BeyondLimits]` (a range, a length, a number of entries, a negative where the field allows 0 or more) gets it,
  and one it refuses even then (a choice World Editor does not list) keeps its object in the files, named with why. A list or reference that names an id no object of the map or the game has (an ability listing a buff `B031`
  that nothing defines) cannot be said by a class either: its object stays in the files, and `import` warns with the
  object, the field and the id. A reference of each level, such as a Water Elemental's summoned unit, comes across one
  level at a time, `Default.SummonedUnitType[2].Set<...>()`. A hero's life and mana come across as the totals the build takes
  back to the file's base fields. A name another class took gets the object's id added, its characters that no C# name
  can hold written `_`; a new buff whose
  extended tooltip holds a comma (its own or its base's) gets the text up to the first comma, which is what the game
  shows, since the build refuses a comma there.
- A map saved with its own tables (`Units\UnitData.slk` and the others, an SLK-optimised map) keeps its custom objects in
  them, and its object files hold only what the tables leave out: `import` says so in one note and does not read the
  tables, so the objects whose base is none of the game's stay in the object files (which need the tables, kept in the map
  folder) and the others are read as changes to the game's objects. Not checked against a real map beyond the notes.
- A protected map names few of its files (no `(listfile)`). `import` reads every file it can open, tries each path it
  finds written in them (a model's textures, a table's models, a `.toc`'s frame files) and the names of the game's own
  tables a map replaces, and copies what that names; it says how many files it found names for, and warns with the kinds
  and sizes of the files that stay unnamed, which are not in the project (the map is the only copy). The game's own list
  of file names is not used.
- The script becomes the Lua library `lua/old_map.lua`, a JASS script turned into Lua once. What Moonwell's own script
  makes is taken out: `main`, `config`, the placed units, items, regions, cameras and sounds, and the map's setup.
- `OldScript.cs` starts it when the game starts, as World Editor's `main` did: `InitGlobals`, `InitCustomTriggers`, then
  `RunInitializationTriggers`, so map initialization triggers run at the game's start, not while it loads. Moonwell's
  `main` replaces the old one, so what the old `main` did besides those three does not run: `import` warns when the
  script defines none of the three (a protected script, or a `main` inside an outer `do ... end`) and names the functions
  the old `main` calls that Moonwell's does not, which are to be moved to C# or called from `OldScript.OnGameStart`.
- A JASS name Lua cannot take is renamed, with every use of it, before the script is turned into Lua, and `import` lists
  each: `in` becomes `old_in` (`old2_in` if that name is taken). These are Lua's keywords JASS lacks (`do`, `end`,
  `for`, `in`, `nil`, `while`...), the globals of the game's Lua (`os`, `io`, `string`, `table`, `math`, `print`, `next`,
  `pairs`, `require`, `_G`...) and of Moonwell's compiled script (`System`, `typeof`, `CS`, and every name that begins
  with `Moonwell`), whether a global, a function, a local or a parameter. Strings and comments are left alone, but
  `ExecuteFunc("name")` follows the rename. Any other string that is a renamed name (a name given to a call as text) is
  left as it is and `import` warns of it: change it by hand. In C# the property is `Lua.OldMap.old_os`.
- `old_map.lua` starts with `---@bindings explicit`, so the build writes C# bindings only for what has `---@binding` in
  its comments: the three start functions and the `gg_dest_` destructable globals `OldScript.cs` names. A big JASS map
  would otherwise get bindings for every function and variable, megabytes of C#. The functions and variables of a JASS
  map keep their LuaLS type comments (`---@param`, `---@return`, `---@type`) for the editor, and a trigger's functions,
  and every function of a Lua map but the three above, are `---@private`. To call another function of the old script, or
  read one of its variables, from C# (`Lua.OldMap.udg_Gold`), put `---@binding` in the comments right above it in
  `old_map.lua`; the variable needs a `---@type` comment as well. When C# names one without it, the build fails with a
  `warning:` line saying which line of `old_map.lua` needs it.

To move a trigger, write it in C#, then delete its `Trig_` and `InitTrig_` functions and its line in
`InitCustomTriggers` from `old_map.lua`. A protected map, whose script is obfuscated or hidden, cannot be taken apart;
`import` says so. A map's own `Blizzard.j` or `common.j` does nothing in a Lua map.

### Only another map's terrain

`moonwell import <map> --terrain`, in a project's folder (or with the folder after the options), tells what taking
another map's ground would replace in `map.w3x/`. It changes nothing until you close World Editor and run it again with
`--write`. A protected map works too, as its script is not read. `--doodads` takes its doodads and destructables as
well, in place of the project's. `--stock` (since 0.42.0), with `--doodads`, writes each custom doodad, destructable and
dropped item with the stock object it is based on (see below). The preview does not need the project's Moonwell packages to be this `moonwell`'s
version: it warns and goes on (since 0.41.0).

| File in `map.w3x/` | What it holds | Taken |
|---|---|---|
| `war3map.w3e` | The ground: its size in tiles and where its corner is, its tileset and tiles, heights, cliffs and water | Always |
| `war3map.wpm` | Where units can walk, fly and build, with what the placed doodads and bridges change | Always |
| `war3map.shd` | The shadows, the doodads' among them; the game refuses one of another size than the ground | Always; removed when the other map has none that fits |
| `war3mapMap.blp` or `.tga` | The minimap image; the game cannot start a map without one | Always; kept when the other map has none |
| `war3map.w3i` | The playable size and margins, the camera bounds and the tileset, beside the players, forces and settings | Only those four |
| `war3map.doo` | The doodads and destructables, trees among them | With `--doodads` |

- The other map's fog, weather, light and water colour stay behind: they are settings in `war3map.w3i` too, and the
  project keeps its own.
- What World Editor placed in the project stays, in its file and at its place: units, items, start locations, regions
  and cameras, and the doodads unless `--doodads` replaces them. The command counts them, and names those the new
  playable area leaves outside, for you to move in World Editor. Positions in code (`Slot.Start`, a `Vector2`) are not
  checked. The project's own doodads replaced by `--doodads` take their `Placed.Destructables` members with them, so
  code that names one stops the build.
- Without `--doodads`, the other map's doodads still mark its pathing and shadows. World Editor makes the pathing and
  the minimap image anew when it saves the map, and the shadows when you have it calculate them.
- Doodads saved before 1.32 are written in the layout the project's `war3map.w3i` makes the game read. A destructable
  that drops from one of the other map's item tables drops nothing from it, as the tables stay behind; the command
  names each.
- **`--stock` (since 0.42.0)** makes the doodads and destructables come without the objects they depend on. It needs
  `--doodads`, as the placements are the doodads file's: this import takes no units or items, so there are none of
  those to change. Each placed doodad and destructable that is a custom object of the other map (one in its
  `war3map.w3d` or `war3map.w3b`) is written with the stock object its object data says it is based on, a custom object
  based on another custom one followed down to the stock one. A drop table placed on a doodad or destructable that
  names a custom item gets the item's stock base in the same way. A placement whose base cannot be found (an empty
  base, or custom objects based on each other in a circle) is left out, and a drop whose item has none is removed, with
  its table when that leaves it empty; neither is written with an id nothing has. The item tables of the other map
  itself are not taken, with or without the option (see above). It tells, with or without `--write`:

  ```
  note     --stock doodads: 3 given a stock type, 0 left out
  note     --stock destructables: 2 given a stock type, 0 left out
  note     --stock item drops: 3 given a stock item, 0 removed
  note     --stock doodad D001 -> LRrk (through D000): 2 placements
  note     --stock item I000 -> ratc: 2 drops
  warning  --stock doodad D002 has no base to give (its base is empty); 1 placement left out: D002_0001
  ```

  Only custom objects change: a stock object the other map changed keeps its id, and the report of what the project
  lacks still names it. Stock objects have their own variations and sizes, so check a doodad whose model differed in
  World Editor. Without `--stock` that report names the option.
- The doodads' object data and imported files do not come along. The command names what the project lacks: each new or
  changed doodad, destructable and dropped item, each whose id the project already uses for something else, and the
  models and textures they name. It also names files that replace the game's own, for doodads and, with or without
  `--doodads`, for the ground (a tile's texture in `TerrainArt\`). Import the whole map into a scratch folder
  (`moonwell import <map> Scratch`) to get them: files go into `assets/` at the same paths, and objects are declared
  with the same ids. A protected map may hide a file's name, so one it gives no name may be missing from the list.

### Another size for the ground

`moonwell resize <folder> <width> <height>` (since 0.39.0) makes the map's ground another size. The width and height are
in tiles, each a multiple of 32 from 32 to 480. That is the rule in War3Net's map factory, and 480 by 480 is the largest map
the game's notes here use; the limits are not checked in World Editor.
The folder is the project's, and may be left out in the project's own folder. Close World Editor first: the command
writes the map's files.

The ground's size is in several files, and the command writes them all, so they stay the same size:

| File in `map.w3x/` | What the command does |
|---|---|
| `war3map.w3e` | Keeps the corners that stay, byte for byte, but for the border marks, which follow the size (the old ground's border opened inside the new playable area has them cleared, see below). New corners are flat: height 0, no water, the map's first ground tile, cliff level 2, as War3Net makes a new map's ground |
| `war3map.wpm` | Keeps the cells that stay. The border's cells (not walkable, flyable or buildable) and the open ground's are set again by the new size. New cells are open ground, or border. The old ground's border inside the new playable area is opened by its terrain (see below) |
| `war3map.shd` | Keeps the shadows that stay. New cells have none |
| `war3mapMap.blp` or `.tga` | Draws the old picture over the ground that stays, the picture's average colour over the new ground, and black outside the playable area. It is 256 by 256 as before. The picture is written anew, so a BLP is encoded again |
| `war3map.mmp` | Moves each icon to the place of its start location or gold mine in the new picture, and removes one outside the playable area |
| `war3map.w3i` | Sets the playable area and the camera bounds. Nothing else in it changes |

- **The old ground stays at the bottom left, where it is in the world.** The ground's lower left corner does not move,
  and the new ground grows to the right and up, or is cut from the right and the top. So what is placed in the map
  stays at its place on the ground. A map made at the middle of the world, from 0, 0, is no longer in the middle after
  it grows. `moonwell new --size` centres the ground, as World Editor does for a new map.
- **`--anchor <place>` and `--offset <x>,<y>` (since 0.42.0) say where the old ground sits in the new one.** The
  offset is in tiles across and up (negative for left and down), from the anchor, which is `bottom-left` when not
  given, the placement above. The anchors are `bottom-left`, `bottom`, `bottom-right`, `left`, `center`, `right`,
  `top-left`, `top` and `top-right`: the old ground at that side or corner of the new one, `center` half of the
  difference in size from the corner. The old ground and everything placed on it stay where they are in the world,
  whatever the place, so positions in the map's code and triggers stay right; the new ground's lower left corner moves
  instead, by as many tiles as the old ground sits from it, and the ground, pathing and shadows are copied to their
  new place. `--anchor center` keeps a map centred on 0, 0 centred, where the default grows it to the right and up. The
  offset, with the anchor's share, is a multiple of 32 tiles, as the sides are, and may put the old ground only inside
  the new one: from 0 to the growth of the side, or when a side gets smaller, from the shrink to 0 (cutting from the
  left or the bottom, not from the right and the top). Anything else is refused, naming the allowed range, and
  nothing changes. Things the new ground leaves outside stop the command or are removed as above. The cliff doodads
  are placed by cells from the corner and follow the ground. Seen in the game (12-12, Warcraft III 3.0.1.24371, two
  hidden runs that only printed): the template map (64 by 64 tiles, centred) with marks made in its files first, resized
  to 128 by 128 with `--anchor center` and to 128 by 160 with `--anchor center --offset 32,-16`. The game loaded and
  started both. The world bounds, the playable area and the camera bounds were as the command reported: the 128 by 128
  stayed centred on 0, 0, and the other ran from -12288, -8192 to 4096, 12288. Raised ground corners, unwalkable cells,
  a placed unit, a start location, a region and a camera were each at the world position they had before the resize.
  The new ground was flat and walkable, and its outermost cells were not. Not seen: the minimap's look, the shadows,
  and World Editor opening such a map.
  `moonwell resize map 480 480 --anchor center` for a map of 160 tiles is `--offset 160,160`.
- **The old ground's border is opened (since 0.43.0).** A map's ground has an unplayable border around its playable
  area: its corners are marked as border in `war3map.w3e` (two marks: the edge mark, and the boundary flag of the
  corner's flags) and its pathing cells are blocked in `war3map.wpm`. When the new ground is larger, the old border
  lies inside the new playable area, as a ring that is not walkable, unless the command opens it. By default it
  does, wherever the old border lies inside the new playable area: both marks are cleared on those corners (only the old margins' corners: a boundary the mapper painted inside the
  playable area stays, with its cells), and a
  cell is opened (set to open ground, as new ground's cells are) where the terrain under it is plain land. The new
  ground's own margins stay a border. The terrain tells a cell's pathing only roughly, so a tile of the old border
  stays blocked where its corners lie on more than one cliff level (a cliff), carry a ramp or are water: it keeps
  the border's pathing, and a blighted tile is opened for walking with the blight flag (0x20, from the format, not seen
  in a file), so the living cannot build on it, as Moonwell's `Cliffs` setting also leaves a cliff blocked, and walkable ground
  between a cliff and a ramp has to be opened in World Editor or with the map's own pathing code. The command's report
  says how many cells it opened and how many it left blocked, and why: `note: the old ground's border inside the new
  playable area: border marks cleared on 1392 corners, opened 22272 cells of the old border, left 0 blocked` (the
  template map, 64 by 64 tiles, made 128 by 128 with `--anchor center`). Where the old ground sits at the bottom left
  (the default place), only its top and right border lie inside the new ground, and the left and the bottom stay the
  new border. `--keep-border` (since 0.43.0) leaves the old border as it was, marks and blocked cells, where it lies inside the new
  playable area, for a map that wants the ring. **Placed things in the old border are not touched:** a doodad, a
  destructable or a unit that blocks pathing there (a tree line, a gate, a pathing blocker) still blocks, and a
  region or trigger that holds units in the old border is as it was; move or remove them in World Editor, or run the
  command with `--drop-outside` only for what the new ground leaves outside. Seen in the game (12-13, 3.0.1.24371): the
  template map made 128 by 128 with `--anchor center` read walk, build and fly open at every point sampled across the
  old border, and a footman ordered across it arrived on all four sides; with `--keep-border` the same points read
  blocked through the old margin, and the footmen stopped at it. Not seen: an old border that holds a cliff, a ramp,
  water or blight (the stock map's is plain land), the minimap and the shadows.
- **The margins stay.** The tiles of border at the left, right, bottom and top stay as the map has them (6, 6, 4 and 8
  in World Editor's new map), so the playable area is the new size less them. The camera bounds are the playable area
  less the camera's own margins, as World Editor writes them. A custom camera bound in `war3map.w3i` is written anew
  from the margins. A `CameraBounds` in the map class still replaces the playable area at every build, so check it.
- **Things the new ground leaves outside stop the command.** It lists the start locations, units, items, doodads,
  destructables, cliff doodads, regions and cameras outside the new ground, and changes nothing. Move them in World
  Editor, or run it again with `--drop-outside`: it removes them, and cuts a region the edge crosses to the edge. Those
  inside stay. Positions in code (`Slot.Start`, a `Vector2`) and the start positions in `war3map.w3i` are not checked.
- A map without `war3map.wpm` or `war3map.shd` gets none. A pathing or shadow file that is not the size of the ground
  stops the command, naming it.
- A ground of the same size is left as it is.
- The command makes the files only. A resized map loading, its bounds, the camera, the placed things and the border's
  pathing were seen in the game (above). **Not checked:** the minimap's look, the shadows, and World Editor opening a
  resized map. Open the map in World Editor to see the ground and calculate the shadows again if you want them to
  follow doodads.

## C# the game's Lua cannot run

Moonwell turns your C# into Lua with CSharp.lua, and the game runs the Lua. A few C# forms stop the compiler, write
Lua that does something else, or call a library function the Lua core does not have. The analyzer rejects most of them
as errors with their line, so the map does not build and then fail on the screen. `[SyncUnchecked]` does not silence
them, `decimal` included, because the Lua cannot run them anywhere; a `#pragma warning disable` does, and the map then
fails in the game (the build's list of what is turned off names it; see The build). The list comes from about 770
checks in 60 programs, run on .NET and in Lua with what they printed compared, and from later checks of the compiler
Moonwell builds with.

| Rule | Rejects | Write instead |
|---|---|---|
| MW0005 | `decimal` (`long`, `ulong`, `uint` and `double` are under Multiplayer) | `int` or `float` |
| MW0023 | `static abstract`; one class implementing `IG<int>` and `IG<string>` | a method; an ordinary class |
| MW0025 | a `ref` return, `ref int r = ref First(a)`, a ref reassignment `r = ref other` | a ref local of the element itself (`ref int r = ref a[i]` works), or a new ref local |
| MW0028 | a `char` or an enum (or its nullable) turned into an `object`, `Enum`, `IComparable` and the like: `object o = Color.Green`, a `List<object>` or `object[]` of them, an `object` parameter of a method that is not one of `string`'s, `StringBuilder`'s or `Console`'s text methods, `foreach (object x in colors)`, `Cast<object>()`, `Enum.GetValues(typeof(Color))`, `colors.GetValue(1)` and `colors.GetEnumerator()` on an array of them, `green.Equals(5)`, `green.CompareTo(5)`, a `char?`'s `ToString()`, and a list of enums or of nullable enums or chars given to `string.Join` (all only the number in the game's Lua: `5`, `97`) | `.ToString()` for its text, `(int)` for its number, `Enum.GetValues<Color>()`, `colors[1]`; `"a" + green`, `$"{green}"`, `string.Format`, `string.Join(",", green, red)`, `string.Join(",", Enum.GetValues<Color>())` and `StringBuilder.Append(green)` show the name; `Equals` and `CompareTo` with a `Color`, `HasFlag`, `Enum.IsDefined(typeof(Color), green)` and `Enum.GetName(typeof(Color), green)` are right |
| MW0030 | a library member the Lua core lacks: threads (`Task`/`await`, `Thread`, `Monitor`, `Lock`), what is random on each machine (`Guid`, `Random.Shared`, LINQ `Shuffle`), reflection (`Exception.Source`, `Delegate.Target`, `GetUnderlyingType`), `FormattableString`, `string.Create` and `string.Normalize`, `char.ConvertFromUtf32`, `Enum.ToObject`, the generic `Enum.IsDefined(value)` and `Enum.GetName(value)`, attributes read while the game runs (`GetCustomAttributes`, `IsDefined`, which find none), and the static methods of `int` and `float` but `Parse`, `TryParse` and `int`'s bit counts and rotations (`int.Clamp`, `float.Lerp`), and `DateTime`, `DateTimeOffset` and `TimeSpan`, whose 64-bit ticks the game's integers cannot hold | a `Timer`, `Natives.GetRandomInt`, `Math` (`Math.Clamp`), `RealTime`, a cast (`(Color)5`), `Enum.IsDefined(typeof(Color), value)`, a field or a const for what an attribute would say |
| MW0032 | `Enum.Parse(typeof(Color), text)` (gives the number) | `Enum.Parse<Color>(text)` |
| MW0035 | `data as unit`, `data is unit`, `case unit u` from an `object`, a `widget` or a `T`, a cast to a `T` limited to handles, `widgets.OfType<unit>()` and `widgets.Cast<unit>()`: a game handle fails every check for its type | a cast (`(unit)data` and `foreach (unit u in widgets)` work), a field or variable of the handle's type |
| MW0042 | `float.NaN` and `double.NaN` (1 in the game), `IsNaN` (never true), `PositiveInfinity`, `NegativeInfinity`, `IsInfinity` and `IsFinite` (`1 / 0` is 2^127 there) | a `bool` or a `float?` for no value, `float.MaxValue` for no limit, a test before dividing |
| MW0056 | `new Dictionary<Quest, int>()` or `new OrderedMap<Quest, int>()` where `Quest` is a class of the map's with static setup, a static field given a value that is no constant or a static constructor: the setup runs while the script loads, and the map can stop there with nothing on the screen (see The build) | the static field in another class or set on first use, or another key; a `HashSet` or an `OrderedSet` is fine |
| MW0060 | a struct's field or auto-property given a value where it is declared (`public int X = 5;`), and a struct's constructor without parameters: in the game's Lua every `S` has the value, `default(S)`, a new array's items and an unset field too, where .NET has 0, and `new S()` skips the constructor's body | the values set in a constructor that takes parameters, or a class; a `record struct S(int X, int Y)` is fine |
| MW0061 | a `char` from 0x80 up written as a constant: `'é'`, `'→'`, `(char)233`, a `const char` (the Lua's text is bytes: one from 0x80 to 0xFF is a single byte that is no letter, so made into text it is a wrong byte, and `Split('é')` and `Contains('é')` never match; one from 256 up is made into text as its UTF-8, joined too since the fork's 2.0.4-moonwell.33; `text[i]` and a `foreach` over text give bytes, so `text[i] == 'é'`, a `switch` on such a char and `Count(c => c == '→')` never match either) | a string: `text.Split("é")`, `text.Contains("é")`, `sb.Append("é")`; a letter inside a string, and a `char` read from a string, are fine |
| MW0062 | a `/* */` comment whose first `[` opens a Lua long bracket closed later in it (`/* t[[1]] */`, `/* [=[ a ]=] */`): CSharp.lua writes what stands between the brackets into the script as Lua, so the script stops loading or runs it | a `//` comment, or the brackets parted (`[ [`); a comment between a type's members or inside an expression is left alone; Lua written on purpose (`/*[[ print(1) ]]*/`, which the game runs and .NET skips) under `#pragma warning disable MW0062` around the comment, which the build lists with what is turned off |
| MW0063 | a private static field, property, event or method of a generic type named through the type with other type arguments than its own, inside it: `Pool<int>.count` or `Pool<string>.Take()` in `Pool<T>`: the Lua keeps it only in the code of the type's own, so the read, write or call stops the script | the member `internal`; through its own type parameters (`Pool<T>.count`) it is fine, and so is a constant |
| MW0064 | an enum or `char` given to a type parameter of a generic method or type of the map's own whose code makes it into text (`static string Show<T>(T v) => "v=" + v;` called with `Color.Green` or `'a'`): there it shows its number (`v=5`, `v=97`), and with `where T : Enum` the script stops | the text given: `Show(Color.Green.ToString())`; .NET's own generic types and LINQ show the name |
| MW0065 | an interpolated string given to a `StringBuilder`'s `Append` or `AppendLine` that reads that builder after other text (`sb.Append($"[{sb.Length}]")`): C# has appended the text before the hole when it reads it, the game's Lua makes the whole string first | the builder read into a local before the call; `Insert`, and a first hole, are fine |

MW0044 is about names, and the Lua is why: there a namespace's first name and a type in no namespace are globals, beside
the natives, and each type is a table where the Lua keeps keys of its own. A native is written `_G.Cos(x)`, so a method,
local or parameter called `Cos` takes nothing's place, and `xs.Select(Natives.Cos)` works. A name like one of the Lua's
own keys (`@base`, `@class`, `__index`, ...) is given another name in the Lua, which the code follows, so any member,
nested type, enum member, record property or parameter may have one; only a nested type's `Type.Name` shows the other
name (see below).

| It rejects | In the game | Write instead |
|---|---|---|
| `namespace Rect`: a first name that is a native or a function of Lua | the script stops while it loads | another name; `MyMap.Rect` is fine |
| a type in no namespace named like a native, or like `math`, `string` or another global | the same | a namespace |
| a type with the full name of one of Moonwell's, such as `Moonwell.Hero` | the build's Lua step or the script stops | another name or namespace |

A type in a namespace passes.

The analyzer does not see these, so they build and then go wrong in the game:

| Form | In the game | Write instead |
|---|---|---|
| a struct of your own that can change, copied with its collection (`ToArray()`, `Clone()`, `[.. list]`) and then changed in place (`copy[0].X = 9`), changed by a method called on a `foreach` variable or straight on a List's element or on what a call gives back (`list[0].Move()`, `list.First().Move()`), or changed in a named method the collection calls (`list.ForEach(Move)`) | not copied: both hold the same struct, so a change to one is a change to the other | a `readonly struct`, made new to change it, or a class; a copy in a variable of its own (`var c = list[0];`) and a lambda (`list.ForEach(p => ...)`) are safe |
| a `for` bounded by a collection's `Count` whose body changes that collection's size through an alias (`var l = list; l.Add(x)`), through another method that adds or removes, or through `?.` (`list?.Add(x)`) | the compiler sees a call of `Add`, `Remove`, `RemoveAt`, `Clear`, `Enqueue`, `Dequeue`, `Push`, `Pop` and the like straight on the collection (or a key set on a dictionary) and writes a `while` that reads the bound on every pass, as .NET does; in these three it writes a numeric Lua `for`, which reads the bound once before the first pass: an added element is never visited and a removal without `i--` leaves the loop reading past the end | a `while` that reads the count on each pass, or a loop over a copy (`list.ToList()`) |
| a `null` after a number, `bool` or `char` in a `+` chain: `"a" + true + null` | the build stops at its line: "CSharp.lua cannot compile this code" | leave the `null` out |
| a later value in one `using` throwing while it is made (`using Res a = new Res(), b = Fail();`) | `a` is not disposed | a `using` of its own for each |
| an `abstract` property read by its bare name or through `this.` in the class that declares it (`abstract string Kind { get; }`, then `Kind` in that class) | nil: the class's own override is never asked | a `virtual` property with a body (`virtual string Kind => "";`) |
| an `out` variable declared after the first test of a `||` chain and read by a later test of it (`if (a == null || !map.TryGetValue(k, out var v) || v > 3)`) | the later test reads nil, so the condition is true | the tests before it in a condition of their own |
| `Length`, an index (`text[i]`), `IndexOf`, `Substring`, `ToUpper`, `ToUpperInvariant`, `ToLower`, `ToLowerInvariant` or a comparison that ignores case (`OrdinalIgnoreCase`, `InvariantCultureIgnoreCase`, `string.Compare(a, b, true)`, `Equals`, `Contains`, `StartsWith`, `EndsWith`, `IndexOf` and `Replace` with such an argument) on text holding a letter from 0x80 up (`"café"`, `"ÄÖ"`) | they count and change bytes: `"café".Length` is 5, `"éa".IndexOf('a')` is 2, `"éa"[0]` is half a letter, and the case changes and comparisons are Lua's `string.upper` and `string.lower`, which change the ASCII letters only: `"ä".ToUpper()` stays `"ä"` where .NET gives `"Ä"`, and `"ä"` and `"Ä"` are different to an ignore-case comparison | keep such text whole (show it, join it, compare it whole), or work on ASCII text |
| a `char` from 0x80 to 0xFF made from a number while the game runs (`(char)n`) and then made into text (joined, in a hole, `ToString()`, `StringBuilder.Append`, `string.Join`) | one byte that is no letter | a string; one from 256 up is written as its UTF-8 |
| a `char` from 256 up made while the game runs and compared with one read from text (`text[i] == c`, a `switch` on `text[i]`, a dictionary keyed by the chars of a text), or given to `char.Parse` | never equal, as a char read from text is a byte; `Parse` throws. `char.IsLetter`, `IsUpper`, `IsLower`, `ToUpper` and `ToLower` of a char made from a number are .NET's since Moonwell 0.37.0, and `IsDigit`, `IsNumber`, `IsPunctuation`, `IsSymbol` and `GetNumericValue` since 0.38.0 | compare text with text (`text.Contains("→")`) |
| half a surrogate pair in a string (`"\uD800"`) | the text is UTF-8 bytes, which cannot hold it: the length and the chars differ | whole pairs only (`"😀"` is fine) |
| an anonymous object made into text (`new { X = 1 }.ToString()`, `$"{a}"`) | `System.AnonymousType` | text of your own (`$"{a.X} {a.Y}"`) or a `record` |
| a record's `ToString` where the record has a public field, or a property that is not public or is static | the field is left out, and the other property is shown | properties for what `ToString` shows, or a `ToString` of your own |
| `==` or `!=` on two values held as `object` (`object a = 1, b = 1; a == b`) | compares the values: two equal numbers, bools or strings are equal, where .NET compares the references (`false` for two boxed `1`s) | `Equals`, or the typed values compared |
| `Max` or `Min` with a selector to a nullable (`xs.Max(x => (int?)x.Level)`) of an empty sequence | throws "NoElements" where .NET gives `null` | `xs.Any()` tested first |
| `int.MinValue / -1` | gives a number where .NET throws `OverflowException` | a test for `-1` before dividing |
| an expression tree or `IQueryable` (`Expression<Func<int, int>> e = x => x + 1`, `AsQueryable()`) | the lambda is a plain function, so `e.Compile()` fails, and `Queryable` is missing | a `Func<...>` and `IEnumerable` |
| an enum or a `char` property of a record, shown by the record's `ToString` (`$"{shape}"`) | its number: `R { K = 1, C = 99 }` | a `ToString` of your own, or a `string` property |
| an event with its own `add` and `remove` in a generic type, named by its bare name from a type nested in it (`Moved += ...` inside `G<T>.Inner`) | the script does not load: "syntax error near '='" | the event through the outer type (`G<T>.Moved += ...`), or a method of the outer type that adds the handler |
| a class, struct or record that implements an interface declared inside it (`class Door : Door.IOpen { public interface IOpen { } }`) | the build stops: "CSharp.lua cannot compile this code", with no line | the interface declared beside the type |
| a nested type named like a key of the Lua (`class __index`, `class @base`) | it works, but its `Type.Name`, `GetType().Name` and `FullName` show the Lua's name, `__index_` | another name where the type's name is shown |
| a `float` made into text in exponent form (`1e20f.ToString()`, `3e30f.ToString()`) | a small `e`, and in the Lua the tests run three digits: `1e+020`, `3e+030`, where .NET writes `1E+20`, `3E+30` | `ToString("F2")` and the like, or numbers in range |
| `char.CompareTo` (`'c'.CompareTo('a')`) | -1, 0 or 1, where .NET gives the difference (2) | `c - 'a'` for the difference |
| the `ToString()` of an empty `ReadOnlySpan<char>` (`ReadOnlySpan<char>.Empty`, `default`) | the type's name, where .NET gives `""` | test `IsEmpty` first |
| a nullable enum cast to `object`, or an enum cast to `Enum` or `IComparable`, then joined with `+` or put in a hole (`"x" + (object)maybeColor`) | its number; with a plain enum or `char` cast to `object` there it is the name | the value without the cast, or `.ToString()` |
| a record that also implements `IEquatable<int>` (or another type) with an `Equals` of its own | `Equals` of an equal record through `IEquatable` of the record is `false` | a method of another name for the other comparison |
| the `P` format (`0.256f.ToString("P1", CultureInfo.InvariantCulture)`) | `25.6%`, where .NET gives `25.6 %` | `(x * 100).ToString("F1") + " %"` |

What works is most of the language: classes, structs, records, primary constructors, interfaces and default methods,
generics with constraints, enums as text where MW0028 and MW0064 let them through, delegates, events, `switch` statements and expressions, patterns of every
kind, tuples, ranges and indexes, `??`, `?.`, collection expressions, `foreach` over every collection, `yield`, lambdas
and closures, `ref`/`out`/`in` parameters and ref locals, `params`, `checked`, `lock`, string interpolation, `List`,
`Dictionary`, `HashSet`, `Queue`, `Stack`, arrays and most of LINQ. `float` and `int` arithmetic is the game's, see
MW0005; its floats have no NaN or infinity to rely on (MW0042), and a raw `MathF.Sqrt` is off by up to 2 parts in
100,000 (Maths).
