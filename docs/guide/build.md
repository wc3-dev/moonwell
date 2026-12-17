# Assets, the build and debug mode

[Guide](../guide.md)

## Assets

A file in `assets/` goes into the map at the same path: `assets\war3mapImported\Fire.mdx` is
`war3mapImported\Fire.mdx` to object data and code. A file at one of the game's own paths replaces the game's.

A folder named `unpacked`, anywhere in `assets/`, stays out of the map: the build does not pack it, name it in the import
list or read it, so downloads and source art can sit beside the files made from them, as
`assets\game\unpacked\FootArcher and Derivatives.zip`. Its files may have any name. A path that object data or code
names in it is warned of as missing, as for a file the map does not have.

- A PNG goes in as a BLP, the game's texture format, at the same path: code and object data name
  `war3mapImported\BTNFire.blp` for `assets\war3mapImported\BTNFire.png`. Each side must be a power of two (64 by 64
  for an icon), and a see-through part stays see-through. A PNG and a BLP of the same name are refused. A name that
  is not ASCII, a PNG the build can't read or whose side is not a power of two, and a second file of one name in the map
  are each a mistake: the build copies on past each one, then stops and names them all.
- An icon whose name starts with `BTN` or `PASBTN`, a PNG or a BLP, gets the grey copy a disabled button shows: the
  game reads it from `ReplaceableTextures\CommandButtonsDisabled\DIS` and the icon's file name, wherever the icon is,
  and without one shows the icon in colour (seen). The build makes it the way the game's HD copies are, unless
  `assets/` or the map has one there. Two icons with one file name in different folders share one copy, and the build
  warns of it.
- Pieces of a texture, colours, a round cut and a bar's steps are copies the build makes, listed in a `.looks.csv`
  beside the texture. The game tints and cuts a texture only in simple frames, a layer of their own that covers a label
  in `Screen.Add` and sits under every frame in `AddOver` (seen), so Moonwell's frames draw copies instead. A row is one
  copy, made at the texture's path with the row's name after it, and code names it through `Looks`, written before the
  compile as `Data` is ([Data files](multiplayer.md#data-files)), so a wrong name is a compile error:

  ```
  assets\war3mapImported\UI-TargetingFrame.looks.csv      assets\war3mapImported\UI-StatusBar.looks.csv
  Name,Left,Top,Right,Bottom                              Name,Color,Bar
  PlayerFrame,0.855,0.0625,0.102,0.664                    Life,00ff00,yes
  ```

  ```csharp
  frame.Add(new Image { Texture = Looks.UITargetingFrame.PlayerFrame }, 0, 0, 193, 77);   // Screen.DesignHeight = 768
  frame.Add(new ProgressBar { Texture = Looks.UIStatusBar.Life, Value = 0.5f }, 106, 41, 119, 12);
  ```

  - `Left`, `Top`, `Right` and `Bottom` cut a piece, each a share of the texture from 0 to 1, as WoW's TexCoords; left
    greater than right mirrors it, top greater than bottom turns it over. The piece is stretched to the next power of two
    of its size in pixels, so an image sized as the piece shows it as drawn. With none of them, the copy is the whole
    texture.
  - `Frames` (since 0.35.0) cuts a sprite sheet: a row `Run,7` makes 7 copies of equal columns of the texture, `Looks.Logo.Run0` to
    `Run6`, and `Looks.Logo.Run` is the array of them, for an `AnimatedImage`'s `Frames`. The sheet may have any size
    (1792 by 256 gives 7 frames of 256 by 256) and, being cut and not used as it is, is not packed into the map. The
    row has a `Name`, `Frames` and `Color` or `Round` only; a frame is stretched to the next power of two of its size.
  - `Color` multiplies the copy by a colour, as WoW's `BarColor` does a grey bar: `00ff00` is green.
  - `Round` set to `yes` cuts it round, a circle inside the square with a soft edge one pixel wide, for an icon in a ring.
  - `Bar` set to `yes` also makes 63 copies of its left part, in 64ths: a `ProgressBar` given that look shows the one
    nearest its share, so the texture is cut over the filled share, not squashed. Its path ends in `.Bar.blp`.
  - With no texture of its name in `assets/` or the game, each row is a flat colour, a `Name` and a `Color` only:
    `Flat.looks.csv` with the row `Backing,000000` gives `new Image { Texture = Looks.Flat.Backing, Alpha = 128 }`.
  - A `.looks.csv` at one of the game's icons copies the game's own, from its Classic files:
    `assets\ReplaceableTextures\CommandButtons\BTNFootman.looks.csv`. `Looks.Round(path)` gives the round copy of a
    listed icon, else the path as it is, for an icon read while the game runs, as a selected hero's.
  - `Of` asks for a round copy of many icons in one row, with no texture beside the table, so it can have any name, as
    `assets\Icons.looks.csv`. Its row has a `Name`, `Of` and `Round` only:

    ```
    Name,Of,Round
    Round,objects,yes
    Round,war3mapImported\Wolves,yes
    ```

    `objects` is every icon of the map's object data: of the units, items, abilities, buffs and upgrades declared or
    made in World Editor, and of the standard ones its code names or that are placed on the map. Many standard units
    have another icon in each graphics mode, and each gets its copy. It reads the game's files, so it needs the game
    installed. A folder is one in `assets/`, with those inside it. A standard unit only the game brings in, as one
    trained by a standard building, is in neither: name its class in code or give its icon a table of its own.
    A command button's icon (its name starts with `BTN`) is cut inside its border, 4 pixels of 64, which would show at
    the circle's four sides (seen); any other icon, as a `PASBTN` one, is cut whole. In an icon's own table, the sides
    0.0625, 0.0625, 0.9375 and 0.9375 cut the border off.
  - An icon with a round row in its own table keeps that copy, and each other icon gets one copy, the first row's that
    takes it. `Looks.Round(path)` and a Kit `UnitFrame` with `RoundPortrait` find them all. The copies take room in the
    map: about 15 KB for an icon of 64 by 64, 50 KB for one of 256 by 256, as some Reforged icons are.
  - A column the table does not have, a share outside 0 to 1 or a colour that is not six hex digits is a mistake. As
    for the files in `data`, the build names every mistake of every looks and models table, each with its line and
    column, and then stops. A folder `Of` names that is not there, or the game's files not readable for a row with `Of`
    of `objects`, is one of them too, for each such row. The table itself is not packed, and its
    texture is not listed as unused.
- A `ModelView` shows copies of the game's models, which the build makes as a `.models.csv` anywhere in `assets/` lists
  them. A row is one copy, made beside the table, and code names it through `Models`, written before the compile as
  `Looks` is:

  ```
  assets\Portraits.models.csv
  Name,Model,Facing,Color
  Footman,Units\Human\Footman\Footman.mdx,30,Blue
  ```

  `Models.Portraits.Footman` is that copy.

  - `Model` is the path of one of the game's Classic models (`moonwell game find Units\Human\Footman` lists a unit's
    files). The build reads it from the game, so it needs the game installed. It copies the game's own models
    only: a path where the map has a model of its own, an HD model, or a model with no Stand animation stops the
    build, naming the line.
  - `Facing` is how many degrees the model turns from facing the player, to the right of the screen; a negative number
    turns it to the left, 180 shows its back, and 0 is the default.
  - `Color` is the team colour, a name of `PlayerColor`; red unless set. For another colour or facing, add a row.
  - The copy is the Classic model in Classic and Reforged graphics alike, with no light on it. Its particles, ribbons,
    lights, sounds and footprints are taken out, and a hero's glow is not drawn. Its Stand is put first, as a frame
    plays a model's first animation, which for some models is a walk (seen). Its height is measured as that Stand
    starts, without the glow, so what it carries counts: the Blademaster's banner makes him look smaller.
  - The Footman, Paladin, Knight, Grunt, Blademaster, Archmage and Frost Wyrm stand or fly whole in classic graphics.
    The Town Hall shows whole but looks squished. In Reforged graphics only earlier copies were seen, before the Stand
    was put first: those seven showed well there. The Wisp, seen only in those copies, is a faint glow in both. So
    look at a building, or a unit made mostly of effects, in the game before you rely on it.
  - A copy is about as large as its model, 30 to 310 KB for those before the map is packed.
- A model has to be made for the graphics the map is played in. An HD (Reforged) model draws nothing in Classic
  graphics: the unit keeps its shadow, life bar and icon and has no body, and neither the build nor the game says so
  (seen). A Classic model shows in both. An HD model is told by its textures, a diffuse, a normal and an ORM map for
  each part; the MDX version does not tell them apart. A Classic model's own textures can be `.blp` or `.dds` (seen).
  A map set to Reforged only in World Editor's map options is drawn in Reforged graphics whatever the player has
  chosen (seen).
- A unit's voice comes from its sound set (`UnitSoundSet = "HeroTaurenChieftain"`), and a map cannot add a set: the
  game reads its sound tables from its own files only (seen). For a voice of the map's own, give the unit a set the
  map uses nowhere else and replace that set's files. `moonwell game find Units\Orc\HeroTaurenChieftain` lists them
  (`HeroTaurenChieftainWhat1.ogg` and so on), and a `.flac` of the same name in `assets/` at that path replaces the
  line (seen). Every unit with that set then speaks the new lines, and the set decides how many lines of each kind
  there are.
- The build warns of a path that object data or the map's code names (a texture, model or sound) that neither the game
  nor the map has, naming the class and field (`Sample.Arthas: uico`) or the type whose code has it. As in the game, a file
  under another extension of its kind counts: `.mdl` and `.mdx`; `.blp`, `.dds` and `.tga`; `.wav`, `.flac` and `.ogg`.
- The check splits a text that lists paths at its commas (`"a.mdl,b.mdl"`) and checks each. A destructable's or
  doodad's model counts as there when the game has the path itself or every variation file: the variation's number goes
  before the extension (`RuinsArchway0_.mdl` is read as `RuinsArchway0_0.mdx` up to `_2.mdx`, for the number of
  variations the object sets in `bvar` or `dvar`; one that sets none is checked for variation 0 only; seen in a map,
  not in the game facts). It also checks the objects the map keeps in its object files (`war3map.w3u` and the others)
  that no class declares, naming the file, the object and the field (`war3map.w3u h000: umdl`), and the object data in
  `assets/`: an `.slk` or `.txt` file at one of the game's paths (`assets\Units\HumanUnitFunc.txt`), which replaces the
  game's file, naming the file, the row and the column or key.
- It warns the same way of a texture that an `.mdx` model in the map names and neither the game nor the map has,
  naming the model: a model's textures must be in `assets/` at the exact paths the model has for them.
- The build also lists the textures, models and sounds in `assets/` that nothing in the built map names: not the
  code, object data, a model or a frame file. It leaves them in the map, as a path the code puts together while the
  game runs (`"BTN" + name + ".blp"`) is not seen. A file at one of the game's paths, a grey copy and a model's
  `_portrait` are not listed.
- The build names every file from `assets/`, and each BLP and grey copy it makes, in the built map's `war3map.imp`,
  World Editor's list of imported files, after the entries the map in `map.w3x/` has there. The game does not read the
  list. World Editor does: it shows a green icon for a file the list does not name, and its save drops the file (seen).
  So the built map can be opened in World Editor to look at, with its models and icons. A save there still writes the
  script anew from the triggers, without the map's code. For the map in `map.w3x/`, see `moonwell objects --to-map`
  ([The build](#the-build)).

## The build

`moonwell build` builds the map in the current folder into `build\MyMap.w3x`; `moonwell run` builds it and starts the
game with it. Both make a development build: it checks the values Moonwell receives and keeps the Lua readable.
`--release` makes the release build. `moonwell run --game <folder>` names the game's install folder when it is not in its
usual place (the build of that command reads the game's data from it too, and it wins over `MOONWELL_WAR3` when that is set; a folder with no `.build.info` stops the command before the build), and `--exe <path>` its exe when that is not the one in the folder (`--exe` wins when both are given); `--game`
given an exe stops with an error that names `--exe` (before 0.67.0, `--game` was the exe on these two commands).
`--graphics <classic|reforged>` (on `run`, and on `watch --run`) starts the game in that graphics mode, as the game's own
`-hd 0` or `-hd 2`; `reforged` reads the Definitive Edition art. The game saves the mode to its settings, so it
stays for the next game.
A second build of the same map started while one runs (a `watch` and a `run`, say) waits for the first to end and
says so.

A build shows a checklist of its steps (Compile C#, Read objects, Compile to Lua, Pack the map), with a spinner on the
running one and each one's time. A map with build code has one more step first, Run build code. The build's notes show under the step that made them. Errors and warnings show
once each, with the file and line an editor jumps to, and those from the Lua step read like the C# compiler's. A
failed build's errors go to the error output. `--verbose` adds every line of the build, `dotnet build`'s among them.
Output that is no terminal (CI, a file), or a terminal with `NO_COLOR` set, gets the same checklist as plain text.

Every other line the tool prints has the checklist's look. What a command did follows a green tick (`✓ Deleted
build\`). A `note`, a `warning` or an `error` opens with that word in its colour. A list, such as the one
`moonwell objects` prints, is columns. Outside a terminal the words are the same, without the colours.

`moonwell` alone, in a terminal, lists the commands to pick from. Where there is no terminal to ask in, and for `moonwell
--help`, `-h` and `moonwell help`, it prints its title, its version and a line for each command, and ends with 0.
`moonwell <command> --help` (or `moonwell help <command>`) tells what the command does, what each of its options does, and
shows an example. Arguments the tool does not understand (an unknown command or option, a missing name) get an `error`
line saying what is wrong, then the commands and what each takes, and the tool ends with 2. `moonwell new` ends with the
commands to type next.

| Command | What it does |
|---|---|
| `moonwell new <name> [--namespace <Name>]` | Makes a map project in a new folder of that name; the project file's name and the code's namespace come from the name (`peasant-life-moonwell` gives `PeasantLifeMoonwell`), or `--namespace` gives the namespace (since 0.38.0); prints the folder's full path |
| `moonwell new <name> --packages <names>` | The same, with those packages turned on in the project: `--packages AI,Kit`, or `--packages all` for every one the template lists (with or without `Moonwell.` in front, in any case; Objects is always on); a name that is no package of the template stops it before a file is written (since 0.61.0) |
| `moonwell new <name> --melee` | The same, for a melee map (since 0.63.0): 96 by 96 tiles of ground (`--size` changes it) with four starts, each with a gold mine and trees in reach, the same for each, and the class `Slots.Open(4)`, `Melee = true` and the melee package's two components, with `Moonwell.Melee` turned on; the template's champion is left out. With `--packages` the packages asked for are turned on besides |
| `moonwell new <name> --size <width> <height>` | The same, with the ground that size in tiles, 32 to 480 in steps of 32, centred (since 0.39.0) |
| `moonwell resize [folder] <width> <height> [--drop-outside] [--anchor <place>] [--offset <x>,<y>] [--keep-border]` | Makes the project's ground another size, in its ground, pathing, shadows, minimap and bounds together; `--drop-outside` removes placed things the new ground leaves outside, where it stops without it (since 0.39.0); `--anchor <place>` and `--offset <x>,<y>` place the old ground in the new one, in tiles from the lower left by default, the old ground staying where it is in the world (since 0.42.0); `--keep-border` leaves the old ground's border as a ring where it lies inside the new ground, where it is opened by default (since 0.43.0; [Another size for the ground](old-maps.md#another-size-for-the-ground)) |
| `moonwell import <map> <name>` | Makes a map project from an existing map ([Old maps](old-maps.md#old-maps)) |
| `moonwell import <map> --terrain` | Tells what another map's ground would replace in `map.w3x/`, and replaces it with `--write`; `--doodads` takes the doodads too, and `--stock` with it gives custom doodads, destructables and drops their stock objects (since 0.42.0) ([Only another map's terrain](old-maps.md#only-another-maps-terrain)) |
| `moonwell watch` | Builds, then builds again each time a file of the project changes (the code, `assets/`, `map.w3x/`), until Ctrl+C; a failed build is shown and the watch goes on |
| `moonwell watch --run` | The same, starting the game with the map after each build, and closing the game it started before the next |
| `moonwell clean` | Deletes `build/` |
| `moonwell migrate objects [folder] [--write]` | Rewrites the map's object classes from the shape 0.42.0 declared them in to `Default` (since 0.43.0): lists each change, and ends with 1 when anything would change; `--write` makes the changes in place, keeping each file's line endings and encoding, and a second run changes nothing; what it cannot change it lists for the hand ([Migrating from 0.42.0](objects.md#migrating-from-0420)) |
| `moonwell objects` | Lists the map's classes of object data, a line each: its id, its kind, the class and the standard object it is based on |
| `moonwell objects --to-map` | Builds, showing the checklist, then writes the built object files, the files from `assets/` and the list that names them into `map.w3x/`, so World Editor lists the objects declared in code and shows their models and icons; close World Editor first |
| `moonwell game find <path>` | Says whether the game has a file, by the storage path it is read from (`moonwell game find Textures\HeroFarseer.blp`). A folder, or a path with `*`, lists the files there, those under its folders too (`moonwell game find Units\Orc\HeroTaurenChieftain`; `moonwell game find Units\Human\*.mdx` is every model of the Human units), and so is how to find a stock model by name: there is no separate list command. A texture named with a tileset's letter in front, as Hive models name a tileset's own textures (`ReplaceableTextures\Splats\N_HumanTownHallUberSplat.blp`), is found last in that tileset's files without the letter (`War3.w3mod:_tilesets/n.w3mod:ReplaceableTextures/Splats/HumanTownHallUberSplat.dds`); `moonwell mdx`, the build's texture warnings and Moonwell Editor's preview find it the same way |
| `moonwell game extract <path>` | Writes the game's file into the current folder, under the name the game stores it by; `--out` names the file or the folder instead. A folder, or a path with `*`, writes every file there at its game path, so `--out assets` puts each where the map would replace it |
| `moonwell game scripts` | Writes the game's `common.j` and `Blizzard.j` into the folder the build keeps them in for this build of the game, and says which. Use it when the build cannot write there (a sandboxed shell that denies renaming a file): it writes each file directly, over one already there. `--out <folder>` writes under that folder instead, a cache root to copy to the other computer or to name in `MOONWELL_SCRIPTS`, which replaces `%LOCALAPPDATA%\Moonwell\scripts` for the build and `moonwell import` |
| `moonwell mdx <model>` | Shows a tree of the files a model names (its textures, the models and effects of its emitters) and what those name in turn, each marked `game`, `custom` (the project's `assets/` or `map.w3x/`, or beside a model outside a project) or in neither. The model is a file, or a path in the project or the game (`moonwell mdx Units\Human\Footman\Footman.mdx`). Under the tree it says the box the model's points fit in (`extents  x -42 to 42, y -37 to 37, z 0 to 112`) and its animations by name and length (`animations  Stand 2.0 s, Walk 1.0 s`), so a stock model can be picked for what it plays (since 0.61.0). For a model of the game's it also notes when its Classic and Reforged files differ much in shape, and along which axis the Reforged one is the Classic one turned the other way round |

Each takes the project's folder after the command, as `build` does; `new` takes the name, and `import` the map first.
The `game` commands and `mdx` need no project. They take `--graphics classic`, `hd` or `reforged` for the art the file is
looked up in (`classic` when not given; `hd` for `mdx`), and `--game <folder>` for an install that is not in its usual
place. `classic` is the Classic files (`sd`), `hd` the files of `_HD.w3mod`, and `reforged` the Definitive Edition files
of `_DE.w3mod`, which the game reads in the mode `run --graphics reforged` starts it in; `sd`, `de`, `0` and `2` are accepted
for `classic`, `reforged`, `classic` and `reforged`, and the same words work on `run` and `watch`, except `hd`, which the
game has no mode to start in. They end with 1 when the game has no such file.

The build also rejects `using static Moonwell.Natives` (MW0008; write `Natives.X`), which hides `Player` behind
`Natives.Player`, and a call to what only the code it writes calls (MW0045): `Runtime.Start`, a package's `Install` and
`ObjectTypes`' registrations, which the editor does not offer. `ObjectTypes.FourCC`, `IdText`, `IdOf`, `NameOf` and
`IconOf` are a map's to use. `ObjectTypes.IdText(id)` (since 0.60.0) is `FourCC`'s reverse:
`IdText(ObjectTypes.FourCC("hfoo"))` is `"hfoo"`, for a log line or a test message.

A `new Dictionary` or `new OrderedMap` keyed by a map's own class that has static setup is MW0056. Static setup is a
static field given a value that is no constant (`static readonly List<Quest> All = new()`), or a static constructor.
The game's Lua runs it while the script loads, when the dictionary's type is made, and the map can stop there with
nothing on the screen. Move the field to another class, set it on first use, or key by the handle. A constant
(`static int next = 1`) is no setup, a `HashSet` and an `OrderedSet` are fine, and Moonwell's classes, `Unit` and the
rest, are safe keys. The rule does not see a key class from a library, or a generic class of your own that makes a
dictionary keyed by its type parameter.

The game makes the map class first, as the argument of `Runtime.Start`, and registers the map's object classes only after
that. `ObjectTypes.IdOf<T>()` throws for a class that is not registered yet, so a call that runs while the map is made
stops the script with nothing on the screen (MW0067): `private static readonly int BlinkId = ObjectTypes.IdOf<Blink>();`
in the map class is such a call. What runs before the registration is the map's constructor and field initializers,
what they make, call or read, and the static setup of each class they touch (the game's Lua runs a class's static
field and property initializers and static constructor when the class is first read or made). So the rule follows the
constructor through the map's own code, and rejects the call in a static field, property or constructor of the map
class, of a base class, of a component the constructor adds to `Components`, of a class whose static member it reads,
and in a method it calls. A class first touched later, in `OnGameStart` or a reaction, sets its statics after the
registration and is left alone, and so is a call in a lambda, a method given as a delegate (`Changed = Refresh`, which
runs when the delegate is called), an override, or a call through an interface or a delegate, which the rule does not
follow. Reading a static method as a delegate (`Register(Spawner.Begin)`) still runs its class's static setup in the
game's Lua, so a static field or constructor of that class is checked, though the method's own code is not. A property's
getter counts where the property is read, and its setter where it is written. The message names
the way the constructor reached the call (`new Settings → new Spawner → Ids's static setup`). Ask for the id in
`OnGameStart` or later, or read it lazily: a property that asks for it on first use, or a `Func<int>` such as
`() => ObjectTypes.IdOf<T>()` kept now and called then. `Simulation.Start<Settings>()` throws for the same code, as it makes the map as the game does;
`Simulation.Start(new Settings())` makes it before the call, when an earlier start's classes may still be registered.
The rule does not see `Unit.Create<T>` and the other calls that ask for the id inside Moonwell: they throw the same
way, but need the game to be running.

The build loads the script in Lua without running it, as the game does first, and stops with the C# file and line when
Lua refuses it. Lua allows 200 locals in a function: each parameter, local variable and object or collection
initializer is one, and so are some values the compiler keeps (`?.`, a switch expression), so a method that adds 200
`new Wave { ... }` to a list is too long. Split it into several methods.

The build checks the objects the map declares. A tooltip placeholder that names no object (`<A0O1,DataA1>`; ids are
case-sensitive) fails it, as the game shows 0 there, and so does a level its ability doesn't have (`<A001,DataA4>` of
3 levels), where the game shows 0 or another level's number. The key is checked only for an ability, by a warning:
a standard ability's key in another case than the game's shows 0 (`<Aslo,dur1>`, seen), and the warning says the
right case (`Dur1`); a key an ability's table has no column for (`<A001,Duration1>`) is warned of too. A map's own
ability reads a key in any case (seen), so only the no-column warning applies to it. Three warnings point at mistakes that can
be meant:

- A tooltip placeholder whose key is in the wrong case or has no column, as above.
- On a declared unit's command card, two buttons at one place or with one hotkey, or two abilities taking one order
  (two Storm Bolts: only one of them casts; a Channel's order is its Base Order ID). The card is the unit's abilities
  and what it trains, researches, upgrades to and sells; what a worker builds is checked the same way as its build
  menu. So three classes based on the Grunt in one `Trains` list are warned of once: they share the Grunt's place
  and hotkey until each sets `ButtonPositionX`, `ButtonPositionY` and `Hotkey`. The game shows them all: the first in
  the list keeps the place and the others move to free places, each still marked with the grid key of the place it
  was declared at. A card with more buttons than its 12 places is warned of too. The game's own commands count for a
  unit that has them (since 0.58.0): Move (0, 0), Stop (1, 0), Hold Position (2, 0) and Patrol (0, 1) for one that
  moves, Attack (3, 0) for one that also attacks, and Learn Skills (3, 1) for a hero, so a declared button at one of
  those places is warned of, as the bag's button is at (0, 0); only a button the map declares or adds is warned of,
  never the overlaps of the game's own units. A building's own Stop, Attack and Rally and a queue's Cancel are not
  counted. A build menu has 11, as Cancel holds (3, 2), and a building declared there is moved as well.
  Only things with an icon count, but for Sell Items and Sell Units, which have an icon and draw no button (so a shop
  given Sell Items for `AddStock` is not warned of Select Hero's place), and for orders only castable abilities, with
  a hotkey. Buttons the game itself gave the standard unit are left alone among themselves (a Headhunter and its
  Berserker share a place). A unit that sells things gets its card as the game laid out a Goblin Merchant's, as seen
  (12-14): what it sells in order, items then units, each in its own `ButtonPositionX` and `ButtonPositionY` if it
  has one (a thing with none, or at (0, 0), has none) and that place is free, else in a free place, the unplaced ones
  taking the first free place from (0, 0); then its abilities the same way. A shop with Select Hero draws it at
  (3, 2) whatever its data says, so it has 11 places for the rest. What finds no place is not drawn, and the game
  says nothing of it: a merchant given one ability, or a twelfth item, loses it. The check warns of what is not
  drawn, of an ability at a place a sold thing holds, and of a sold thing with a place whose place an earlier one
  holds (the game draws each in another free place). Unplaced stock among itself is the normal layout, so no
  warning. Not known: where a thing whose place is taken is drawn (so no place is named), and a sold unit with a
  place of its own (a sold unit at (0, 0) was laid out like an unplaced item, after the items).
  `[AllowClash]` on the unit keeps it quiet.
- A declared object nothing uses: no other object lists it, no code of another class names it, and the map places
  none. `[AllowUnused]` keeps it quiet, for an object kept for later or used where the build doesn't look (World
  Editor's own objects, item tables, classes made for the rows of a data table). On a base class or an interface
  (since 0.61.0) it counts for every class that derives from it or implements it: one marked interface keeps a
  whole table's classes quiet. Nothing marks a namespace. An object an object kept in the map's files lists (a unit
  World Editor made that lists the class's ability) counts as a use. An imported map
  ([Old maps](old-maps.md#old-maps)) whose old script could not be read, a protected one, gets no such warning: what
  its script uses is unknown.

The build ends by noting how many places turn a Moonwell rule off, and writes each place, as
`Hud.cs:12: [SyncUnchecked] on Hud.Refresh`, to `build\silenced.txt`; `--verbose` prints them too, up to five. A map
that turns nothing off gets no note and no file. What it lists:

- `[SyncUnchecked]` on a method, a lambda or a local function.
- `#pragma warning disable` that names an MW rule, or names no rule at all, which turns every rule off.
- `[SuppressMessage]` for an MW rule.
- `NoWarn` with an MW rule, and `RunAnalyzers` or `RunAnalyzersDuringBuild` set to false, in the project.
- A line of an `.editorconfig` or `.globalconfig` that sets an MW rule, one of Moonwell's categories or every analyzer
  rule to `none`, `silent` or `suggestion`.

The list is of this build: a `#pragma` inside `#if RELEASE` shows only in a release build. Of a library project of
your own it lists the `[SyncUnchecked]` members, by name with no line; the library's own `#pragma`s and project
settings are not read.

An error in a reaction shows on the screen with its C# file and line, and is written in full to
`Documents\Warcraft III\CustomMapData\Moonwell\log.txt`. A release build leaves the message off the screen and keeps
the file and line. An error that repeats shows and goes to the log at its 1st, 10th, 100th time and so on, with its
count ("failed 10 times"); past a hundred different errors, the new ones share one count. The log keeps its last 200
lines. A development build writes it at once on every line, so a crash to the desktop loses none of them; a
release build writes it at most once a second. Each write costs 6.5 to 23 ms, more as the log fills, so a map that
logs many lines a second sets `Game.LogAtOnce = false`, and a release build hunting a crash sets it `true`.

An error that stops the map class from being made (its constructor, its static constructor, a field's initializer, or
a component's constructor run there) is caught in the map's generated `Main`: the runtime starts, the error goes to
the log at once as `Moonwell: Moonwell.Map failed: ...` with its C# lines, and to the screen at the game's first
moment (a release build's line has the file and line but not the error's text, as for every error), and no map
starts. A game run (`Moonwell.GameRun`) that finds no run file names such an error from the log. What leaves no
trace: a Lua error in the script's top level (a Lua library of the map's own) or in what `Main` does before the
start, such as registering keys, and a crash to the desktop.

A loop that never ends freezes the game for every player, and nothing in the game stops it. A development build counts
the turns of your loops (`while`, `do`, `for`, `foreach`) and stops one with an error at its line, as any other error
in a reaction, once more than 10,000,000 turns have run in one instant: `more than 10000000 loop turns in one instant;
the loop was stopped`. The code after the loop does not run, and the next reaction does. An empty loop of that many
turns has frozen the game for about a second by then, so honest work that large belongs on a timer, a part at a time.
Only the map project's own code is counted, not Moonwell's packages, a library project or a Lua library. A release
build counts nothing, so there such a loop still freezes the game.

`Game.Log("text")` writes a map's own line to the same file, in order with the errors, inside `Local.For` too. A write
costs the game up to 23 ms, so the file is written at most once a second: the lines of the last second are lost if the
game closes first. A line longer than 253 characters is split.

To place objects declared in code in World Editor, close World Editor, run `moonwell objects --to-map` and open `map.w3x/`
again. The command builds the map and writes the built object files into `map.w3x/`; a build never writes into `map.w3x/`. It
also copies the files from `assets/` there, a PNG as its BLP, and names them in `map.w3x\war3map.imp`, so a placed unit
shows its model and icon in World Editor. Run it again when a new object should be placed or an asset has changed.
`assets/` stays the place to change a file: the build takes a file from `assets/` over its copy in `map.w3x/`. A file
deleted from `assets/` stays in `map.w3x/`, and in the built map, until it is deleted there too or in World Editor's Asset
Manager. World Editor reads a map's objects when it opens
the map, so one left open lists none of the new ones, and its next save puts its own objects back. The objects
Moonwell adds for itself, such as the dummy that casts for `CastOn`, are left out. The next build keeps the placed
units; code wins over any object it also declares. World Editor's own changes to an object get a warning at each
build: kept when no class declares the object, dropped, with the fields named, when one does. An imported map keeps
hundreds this way, so its build counts them in one warning, and `moonwell build --verbose` names each. A map that
declares no class of its own and needs no object written (it only names standard classes, such as
`unit.AddAbility<Invulnerable>()`) gets the source map's object files as they are, with no such warning.

## Debug mode

`moonwell run` builds a map you can look into while you play it. Type `-debug` in chat to turn the debug mode on or
off; a panel at the right edge shows the selected object, and lightning on the map shows its ranges, cells and area
outlines (one colour), its ticking pairs (another) and its waiting or paused pairs (a third).

| Input | Does |
|---|---|
| Ctrl + left click | selects the nearest object within 150; again near the same spot, the next nearest; on empty ground, nothing |
| Ctrl + H | halts Moonwell and holds every unit; again, resumes |
| Ctrl + Shift + H | halts Moonwell only; units go on walking; again, resumes |
| Ctrl + N | while halted, one step (`Interactions.Step`, else 1/32 s); held down, it repeats |
| Ctrl + `-` / Ctrl + `=` | slower / faster: ¼, ½, 1, 2, 4, 8 times |
| `-step 10`, `-speed 4`, `-stats` | in chat: that many steps while halted (1 to 320; `-step` alone, one), a speed (`-speed` alone lists them), the statistics shown or hidden |
| `-leaks`, `-profile`, `-scopes`, `-timers`, `-help` | in the panel: the scopes holding the most, the time the map's code takes, the scope tree from the selected object, the next timers, every command; the same command again hides it |
| `-find Footman` | counts the units of a class and selects the next |
| `-gold 500`, `-lumber 500`, `-time 12` | gives you gold or lumber; sets the time of day |
| `-spawn Footman 5`, `-spawn hfoo` | units of a map's class or a type id for you (at most 100), at the selected object or your start |
| `-level 10` | sets the selected hero's level |
| `-kill`, `-hurt 100`, `-heal`, `-god` | on the unit Ctrl + click selected, else on the units you have selected: kills; takes that much life off, with no damage event; fills life and mana; makes it unhurtable, again to undo |
| `-nocd`, `-reveal` | for you: cooldowns end after each cast; the whole map seen; again to undo |

Either Ctrl works. A halt and the speed change Moonwell's time only: its timers, interactions and areas. The game's
own attacks, buffs, cooldowns and timers made with the raw natives do not halt (Ctrl + H holds units, nothing more),
and the speed does not make units faster or slower. With units held, a step lets them go for one step, but they come
back to their orders slowly and move only about a quarter of a step. Units are always selectable; items, destructables and gizmos only
once the interactions grid tracks their kind. `-debug` off resumes at speed 1 and clears the selection.

The chat commands past `-debug` answer only while the mode is on; a map's own command of the same name wins and the
built-in one steps aside, with a plain note once at the start of a development build (not a red failure line, since 0.38.0). `-kill` and the rest see the units you select in the game from the first `-debug` on, so
select them after it. `DebugMode.Command("wave", "starts the next wave", (player, rest) => ...)` adds a command of the
map's own, heard all game whether the mode is on or not, and listed by `-help`; a release build leaves it out. A
scope as a fourth argument (since 0.60.0) limits it as a scope's `Command` does: heard, and listed, until that scope
ends. In a
simulation the command is heard from `sim.World.Chat(player, "-wave")` when the map is compiled as a development build
(since 0.57.0; with the package's release library it was not heard, and is now, though `-help` does not list it
there); a test project built in Release leaves the call out, as the game's release build does.

A map writes nothing to have it. Two optional things: its own lines in the panel for a class or component that
implements `IDebugShown`, and `DebugMode` for code that speaks only about the selected object, or halts like a breakpoint.

```csharp
public sealed class Well : Gizmo, IDebugShown
{
    public int Healed;
    public void ShowDebug(DebugLines lines) { lines.Add("healed " + Healed); } // while a Well is selected
}

public override void OnTick(Pair pair) // in an interaction
{
    if (DebugMode.IsSelected(Holder)) { Game.Print("burns at " + pair.Distance); }
    if (pair.Distance < 32f) { DebugMode.Halt(); } // closer than it should get: stop here and look
}
```

- `DebugMode.Halt()` turns the mode on if it is off, then halts as Ctrl + H does; the code after the call still runs and
  what is due after it waits for a step or a resume. A breakpoint whose condition still holds halts again after a
  resume; `-debug` off escapes it, and `Halt()` does nothing until `-debug` turns the mode on again.
- `IsOn`, `Selected` and `IsSelected(actor)` read the mode; an object that has ended reads as not selected.
  `Select(actor)` selects as a click does while the mode is on, and does nothing while it is off.
- Development builds only. A release build leaves the mode out: `IsOn` and `IsSelected` read false, `Selected` is
  null, and the compiler takes out the calls to `Select` and `Halt`. An error in a `ShowDebug` shows as
  `Class.ShowDebug` and the panel goes on.

### The leak check

A development build watches for two kinds of leak and reports each as `Moonwell.Leak` or `<Class>.Leak` on the screen
and in the log; a release build has neither.

- A scope that holds 500 things it has not ended is reported, and again at each doubling. The 500 is the map's
  `ScopeLeakBudget` ([the map's settings](settings.md#the-maps-settings)): a map that makes more on purpose raises it, and the report is
  then at the new number and at each doubling of it. The report names what it
  holds by class. Timers Moonwell makes for its own work (a buff's tick, an area's first sweep)
  are not counted: they come and go on their own. When the scope's timers were made by the map's own `After` and
  `Every`, the report also names the line that made the most of them (`Spells/Rage.cs:12`), not the line that made the
  newest.
- A unit, item, destructable or component that ended more than a minute ago and is still held by code is reported at
  100 and at each doubling. An object counts only after the game's collector has had two full turns since it
  ended, so one the game had still to collect is not counted: a real leak is reported some seconds later, not
  missed. In the game the report names the tables that hold them, found by a walk from the globals
  (`held by Map.Pages 300`). What hangs from a counted object, as the components a unit's field holds, is named
  under the table that holds the object (`Roster.units 24 with 78 held through them`). A reference the walk cannot
  see, a local, a closure's captured variable or a `private static` field (the compiler makes it a Lua local), is
  said to be one that `may be held` (`7 may be held where the walk cannot see`); making that field `internal` for
  a run puts it in its class, where the walk names it.
  The game's Lua has no `debug` library to read them with (a Lua that has one, as the tests' host does, is walked
  through closures' upvalues too). A list a lambda holds, such as a `List<Unit>` captured by a timer's action, is such
  a place; look for a collection of units that is not cleared when they are removed.

Moonwell holds nothing of an ended unit itself: a unit made with an owner (`Unit.Create(..., this, ...)`) is taken out
of the owner's list of children when it ends, and a timer that ended lets go of its action and its scope at once, not at
the time it was due.

The simulation has no walk of holders; a test finds a held unit with a `WeakReference` as the
[testing section](simulation.md#fast-simulation) describes.
