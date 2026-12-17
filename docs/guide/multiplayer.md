# Multiplayer, files and saves

[Guide](../guide.md)

## Multiplayer

Code that differs between players' machines goes in `Local.For(player, () => ...)`, as Smite reads a unit's name,
which is in each player's language. The build rejects, as compile errors:

- A change to the game inside it (MW0001). The analyzer follows what the block runs: your methods and their
  overrides, the classes it makes or first touches (their field initializers and static constructors), operators, a
  `using`'s `Dispose`, a `foreach`'s enumerator, and the delegates it runs. A lambda you hand on through a parameter
  of your own (`ShowTo(p, () => ...)`, where `ShowTo` gives it to `Local.For`) is checked as part of the block; calling
  that parameter outside `Local.For` too is MW0040. A delegate it cannot follow (a list's element, a library's
  result) is MW0039: write the lambda in place.
- A member of Moonwell's inside it that its package does not mark safe (MW0001 too), in every package: a member is
  allowed there only when it reads, or changes only what one player sees or hears, as each section says. A unit's or
  item's `Default` of a class with an `[ObjectId]` runs no constructor; one of a class with none is made at its first
  read by the class's constructor, so inside a block the constructor of each such class of yours the object may be is
  checked, as a `new` is.
- A library's method, property, constructor or operator inside it (MW0039 too): a library project of your own, or a
  NuGet package. The analyzer cannot see a library's code, so the library says what a block may call, with
  `[LocalSafe]` or `[MachineLocal]` (below). .NET's own classes need no mark.
- A machine-local read outside it (MW0002): the local player, the camera, the mouse's screen position, frame text,
  localised names, `RealTime.LocalNow`, `PlayerFile.Read`, and .NET's own clock and addresses (`DateTime.Now`, `Environment.TickCount`, a `Stopwatch`'s
  reading, `GetHashCode` of a handle or of a class without its own, a handle turned into text). A frame's parent and
  children (`BlzFrameGetParent`, `BlzFrameGetChild`, `BlzFrameGetChildrenCount`) are the same on every machine: read
  them outside it, as `BlzGetFrameByName` is. The same goes for a game enum's value turned into text
  (`"" + Natives.GetAIDifficulty(p)`): it is an address too. Write `Natives.GetHandleId(value)` in its place, which is
  the number the enum was made from (`ConvertRace(1)` is 1) and so the same on every machine; MW0003 lets it pass.
- A change inside it to something every machine shares (MW0048), in the block or in what it calls: a field or
  auto-property of your map, a local or parameter from outside the block, an event of your map, or a collection held in
  one of those (`Scores.Add(x)`, `Scores[i] = x`, on .NET's collections, arrays, `StringBuilder`, `Random`, `OrderedMap`,
  `OrderedSet`, `JsonObject` and `JsonArray`). What the block makes is free: a constructor writing its own object,
  `new Panel { Count = 3 }`, a local that only holds a `new` of the block, and a struct in a local. A method called on a new object is still checked.
  A list assigned to a local later, given as a parameter, or returned by a method or a property with a body, is not seen.
- `new Random()` without a seed, anywhere (MW0038): it reseeds the game's own random generator with each machine's
  clock. Use `Game.Random`, or `new Dice(seed)` with a seed every machine shares (see Random numbers).
- `GetHandleId` (MW0003), looping over a `HashSet`, or one held as `ISet` or an `ICollection` (MW0004; use `OrderedSet`),
  and over a `Dictionary` (or one held as `IDictionary`) too when the map class sets `OrderedDictionaries = false;` (since
  0.67.0 a `Dictionary` is ordered by default, and the rule reads the setting from the assignments in your project: any
  value but the constant `true` counts as off; use `OrderedMap` then), and `long`, `ulong`, `uint`, `double` and `decimal`
  (MW0005), written or given by a member of .NET or a library (`Math.PI`, `Math.Sin(x)`, `long.Parse(s)`, `double.MaxValue`,
  `Average()`); use `MathF`, `int.Parse` and `float`. The game's numbers are 32-bit floats, so a `double` computes
  differently there: write `float` and `MathF.Pow`, `MathF.Floor`, and convert the result to `int` at the end. A
  `HashSet` or `Dictionary` given to a method of yours as an `ICollection<T>` or `IReadOnlyCollection<T>` is fine while
  the method only calls `Contains`, `Count`, `Add`, `Remove` or `Clear` on it, which do not depend on the order; the
  error names the other member the method uses (`foreach`, `CopyTo`, passing it on). A `double` cast straight to `float` or `int`
  (`(float)Math.Sqrt(x)`, `(int)Math.Floor(x)`) is fine.
- A blizzard.j function that changes the game inside its own `GetLocalPlayer()` block, such as
  `SelectGroupForPlayerBJ`, which desyncs wherever it runs (MW0006).

`OrderedMap` and `OrderedSet` keep the order things were added in, the same on every machine.
`foreach (var pair in map)` gives each key and its value in that order (`pair.Key` and `pair.Value`, or
`foreach (var (key, value) in map)`), and LINQ works on both. A loop that adds or removes a key or an item throws: to
change one as you go, loop over `set.Snapshot()`, or over a map by index from the end. In the game each pair is a small
table, so code that runs every tick over many keys loops by index with `KeyAt` and `ValueAt`, which makes none.

Some of Moonwell's calls work differently inside `Local.For`. A frame's `Visible` set there shows or hides it on that
machine only, and the value every machine shares stays ([Frames](frames.md#frames)). A `Find` there takes nothing in, so
before any `Find` outside it finds only what Moonwell holds already ([Interactions and finding](simulation.md#interactions-and-finding)).

`[MachineLocal]` on a method of your own makes it code of one machine: its body is checked as a `Local.For` block, and
calling it outside one is MW0002. Where the code runs on every machine anyway, on an override of Moonwell's
(`OnGameStart`) or on a lambda given to a scope's `Every`, the attribute is MW0040.

`[MachineLocal]` on a field or auto-property of your own makes its value one machine's: code of one machine writes it,
and any other read is MW0002, `+=`, `++` and `.Add` included. A plain `=` is allowed anywhere, as it reads nothing: a
reset in a constructor needs no block. A local or an event cannot be marked.

In a library project of your own, the marks also say what a map's `Local.For` may call. `[MachineLocal]` on a method
works as above: its body is checked when the library is built. `[LocalSafe]` goes on a method, a constructor, a
property (its getter only), a property's setter (`[LocalSafe] set { ... }`) or a class (every member), and says it only
reads, or changes only what one player sees or hears. The analyzer takes the library's word, so a wrong `[LocalSafe]` builds with no error.
A development build reports at run time a handle made, the game's state changed, a timer started or a game event first
listened for while a `Local.For` block runs, whoever's code did it, at the line inside the block; the change still happens, as in a release build, which has no check. A simulation reports the timers and events.
A library you cannot mark, such as someone else's package, is called from a block marked `[SyncUnchecked]` (next).

`[SyncUnchecked]` on a method turns the checks off in its own body, except `decimal`; `Local.For` still follows a method
so marked, so a block whose changes are meant is marked itself: `Local.For(p, [SyncUnchecked] () => ...)`. That is the
way for MW0048's false alarms: a lazy `instance ??= new Hud()`, or a cache filled inside a block.
`Natives.BlzSendSyncData` inside `Local.For` sends a machine-local value to every machine.

A `#pragma warning disable`, `[SuppressMessage]`, `NoWarn` or `.editorconfig` on one of these rules removes its
protection. To turn the checks off where you mean it, use `[SyncUnchecked]`. Every build lists each place that turns a
Moonwell rule off, `[SyncUnchecked]` included, so nothing is silenced unseen (see The build).

### Dictionary order

A `Dictionary` of string, number or object keys is, in the game's Lua, the table of those keys, which Lua walks in the order of its
hash: a `foreach` over it, its `Keys` and `Values`, `ToList()`, `First()` and `ToArray()` give an order that changes with the keys
and with what was added and removed, where .NET gives the order the entries were added in (a removed entry's place going to the next
one added). So that a map behaves in the game as its tests do, `OrderedDictionaries` is on by default (since 0.67.0; `OrderedDictionaries
= false;` in the map class turns it off, and a map built before 0.67.0 had it off): the build links `moonwell.ordered.lua` after the core
system, and every `Dictionary` with string, number or object keys is one that keeps its entries in an array as .NET's does, with a table
of key to place beside it. A `HashSet` is not changed by it: its order in the game is still the table's, so a loop over one is still
what MW0004 refuses, and `OrderedSet` is the way. With the setting off, `OrderedMap` is the way for code that depends on the order (a
`foreach` that picks the first fit, a list written out from a `Dictionary`). After
any run of adds, sets, removes and clears it lists as .NET's does (Moonwell's tests check 16,000 random steps against .NET's
`Dictionary`). It throws what the plain one throws, a `foreach` that adds or removes a key included. A `Dictionary` with a comparer, or
with keys that have their own `GetHashCode` (a record, a struct with `GetHashCode`), is ordered either way.

Its cost, measured in a Lua 5.4 on a desktop (not the game's 5.3, so the times compare one `Dictionary` with the other), 300,000 entries
with int keys and with string keys, the faster of seven runs, two sets of runs, in milliseconds:

| for 300,000 entries | int keys, plain | int keys, ordered | string keys, plain | string keys, ordered |
|---|---|---|---|---|
| `Add` into an empty one | 50 to 75 | 57 to 65 | 95 to 103 | 131 to 134 |
| `dict[key]`, found | 15 to 25 | 16 | 40 to 44 | 53 to 54 |
| `dict[key] = value`, key there | 24 to 37 | 19 | 48 to 53 | 58 to 59 |
| `TryGetValue`, key not there | 34 to 56 | 27 | 63 to 69 | 67 |
| `foreach` over all | 98 to 156 | 85 to 153 | 125 to 131 | 84 |
| `Remove` every other | 33 to 35 | 35 to 58 | 51 to 57 | 58 to 59 |
| `Add` those again | 18 | 19 to 34 | 33 to 36 | 40 to 44 |
| memory for the entries | 42 bytes each | 98 bytes each | 42 bytes each | 98 bytes each |

So it is about as fast as the plain table to look up, set and walk, up to a third slower to add and remove, and holds the entries in
twice and a third the memory, which matters for a `Dictionary` of hundreds of thousands of entries and not for one of hundreds. The
runs vary by a fifth either way (`OrderedDictionaryTests`, in `Moonwell.Lua.Tests`, prints them: `dotnet test --logger
"console;verbosity=detailed"`). The linked file, `moonwell.ordered.lua`, adds 11,002 bytes to a map's script. Not checked in the game's own
Lua. A NaN key stops the script with either.

## Files and sharing

`PlayerFile.Write(player, "settings.txt", text)` writes a file on that player's computer, in
`Documents\Warcraft III\CustomMapData\` and the map's save folder, replacing what it held; no other machine writes
anything. The folder is the map's `SaveFolder` (`SaveFolder = "MyRpg";` in `Map.cs`), else its name, in letters and
digits only; a `SaveFolder` keeps hyphens and underscores too, where a folder taken from the name keeps the spelling it has had, so players' saves stay found. A file name has letters, digits, `-`, `_` and `.`, and ends in `.txt` or `.pld`, the files the game reads
back. A file holds about 40,000 bytes of text (a letter from U+0080 up takes 2 to 4), fewer with quotes, tildes, backslashes and line breaks; a name the game cannot use, or a
longer text, writes nothing, and a development build reports it.

A map that has files of its own already, with its own layout, can read and write them. `PlayerFile.WriteTexts(player,
@"my-rpg\save-1.txt", texts)` writes the texts as they are, one `Preload` call each, and `PlayerFile.ReadPieces(path,
"A0P1")` inside `Local.For` reads a file through the tooltips of the map's ability `A0P1`: the file's texts are
`call BlzSetAbilityTooltip('A0P1', "piece", 0)` lines (the extended tooltips take the pieces after the first 100), and the
pieces come back in order. The ability must keep a tooltip for each level, as a multi-level ability such as `AHbz` does: one that keeps only level 0 (`Ahea`) gave the same piece at every level (seen 12-11), so the read returns null there and a development build reports it. The read overwrites that ability's tooltips, so use one no unit shows. A text is kept up to
259 bytes. These paths are under `CustomMapData` itself, not the map's save folder, and may name folders with letters,
digits, `-`, `_` and `.`, joined by `\` or `/`; a path with `..`, an empty part or another ending writes nothing, and a
development build reports it. `PlayerFile.WriteAs(player, path, "A0P1", text)` and `PlayerFile.ReadAs(path, "A0P1")` are
`Write` and `Read` with that path and ability: the same escaping and pieces, in a file and an ability of your own. The
map's `SaveFolder` keeps hyphens and underscores too (read back equal in the game, 12-11), and drops other
characters.

`ReadFile(player, "settings.txt", text => ...)` on a scope reads the file on that player's machine and hands its text to
every machine once it has arrived, a moment later. The text is null when there is no file, when the player leaves first,
or when they are not a person playing. Like a timer, it belongs to its scope: nothing runs if the scope ends first.
Inside `Local.For`, `PlayerFile.Read(path)` reads this machine's file at once.

The game reads a path once a game: a second read of a path gives the text the file held at the first, also after the
map wrote it. Moonwell hides that for what the map writes with `Write` and `WriteAs` (since 0.58.0): `Read`,
`ReadFile` and `Load` of a path read before give the text last written to it in this game on that player's machine,
plain or encrypted, and a path no read has met is read as it is on disk. A path read and then written is kept in
memory from the write on, its text as it is on disk (about 40,000 bytes at most, less when encrypted), until
the game ends; a path read once and never written again, and one written before it is read, keep nothing. Texts
written with `WriteTexts` are not kept, so `ReadPieces` of such a path after a read still gives the first
texts, as the game does: read it once, or write it to another path. A file changed from outside the game after the
game read it is not seen, as before. Not measured: the memory a large file takes in the game, and what a loaded
saved game does to a path read before it.

`Share(player, () => value, value => ...)` on a scope hands every machine what one machine knows, the same way: a text, a
whole number, a float or a bool. The first lambda runs on the player's machine only and is checked as a `Local.For`
block; the second runs on every machine. `Share(p, () => RealTime.LocalNow.Hour, hour => ...)` gives everyone that
player's hour.

A replay runs the map again, but writes no files, so watching one leaves the players' files as they were. A file written
in a game's first moments waits until Moonwell knows it is no replay. `Game.IsReplay` reads that answer: true on the
machine that watches a replay, which has one viewer, and false in a live game on every machine. The game gives no flag
for it: Moonwell finds out when the value each person's machine shares comes back changed, so it reads false until that
answer is in, a moment after the start, and it may differ between machines in that moment. It is read inside
`Local.For`.

The player can open and change a file, so check what you read, or write it encrypted: `PlayerFile.Write(player,
"unlocks.txt", text, encrypted: true)`, read back with `ReadFile(player, "unlocks.txt", text => ..., encrypted: true)` or
`PlayerFile.Read("unlocks.txt", encrypted: true)`. An encrypted file is sealed as a save is ([Saves](#saves)): under the
map's `SaveKey`, which the build then requires and keeps a fingerprint of in `moonwell-saves.txt`, as for saves, for
that player's name and that file name. On disk it is letters that show
nothing of the text, and it holds about 29,000 characters. A file that was changed, copied from another player or
another file, or never encrypted reads as null and writes a line to the log; no file reads as null alone. `ReadFile`
shares it as it is on disk, and every machine opens it, so a player's own machine cannot hand the others a text it made
up. Leave a file plain when the player may edit it, as settings.

`ByteWriter` writes whole numbers, floats, bools and
texts as compact bytes, and `ByteReader` reads them back in the same order; a read past the end throws a
`FormatException`. `ToCode()` gives the bytes as letters easy to type, `X7KQ-M3PA`, and `ByteReader.FromCode(text)` reads
them back, null for a text that is no code; it reads lower case too, and O for 0 and I or L for 1. `ToArray()` gives
the bytes for .NET's `Convert.ToBase64String`.

The game gives a file back through an ability Moonwell adds to the map, with the id `AMWf`, so reading files needs the
`Moonwell.Objects` package, and no object of the map may have that id.

## Game cache and W3MMD

`GameCache` is the game's cache: values kept by a mission and a key, one kind at a time (a whole number, a real number, a
true or false, a text), and optionally written to a file. A map uses it for its own values, or through `W3Mmd` to hand a
match's result to the replay.

```csharp compile
var cache = GameCache.Open("mymap.w3v");           // every call makes a new cache; a game holds at most 255
cache.StoreInteger("wave", "best", 12);            // StoreReal, StoreBoolean, StoreString too
var best = cache.GetInteger("wave", "best");       // 0 (false, "") for a value never stored
cache.Has("wave", "best", CacheKind.Integer);
cache.Flush("wave", "best", CacheKind.Integer);    // FlushMission("wave"), FlushAll()
cache.Save();                                      // SaveGameCache: false when the game could not
cache.Close();                                     // since 0.60.0: empties it, and it does nothing after
```

- Sync rules. The stores, the flushes, `Save` and `Open` change the game on every machine, so the analyzer refuses them
  inside `Local.For` (a cache opened there would be one machine's handle). The reads and `Sync` may be called anywhere.
  `Sync(mission, key, kind)` is SyncStored*: it sends the value this machine holds to every machine, and the replay
  records it. Called on every machine after the same stores, which is how W3MMD uses it, the machines already agree and
  only the record is made. Moonwell has no store for one machine alone (it would be a store inside `Local.For`); to give
  every machine a value only one player knows, see [Files and sharing](#files-and-sharing): a scope's `ReadFile` hands one machine's text to every machine over the sync messages.
- `Close()` (since 0.60.0) lets go of a cache: it flushes it with the game's own `FlushGameCache`, after which the
  game's handle reads and stores nothing (seen), and every call on the cache does nothing, reads give 0, false or `""`,
  and `Save` gives false (`IsClosed` tells). The game has no call that destroys a cache, and a closed one does not
  give back its place (seen 12-16: with a close after each of 300 opens, the 245th cache read back nothing, as
  without; the game's limit is reached at about 245 files opened in a run): open a file's cache once and keep it.
- Units (StoreUnit, RestoreUnit) are not offered.
- Not checked in the game: what a sync of each kind costs, how often it can be called, and what the replay keeps of it.

`W3Mmd` writes the match results of the W3MMD format as the W3MMD library does (w3ts-w3mmd): message N (from 0 in the
order sent) is stored in the cache `MMD.Dat` as a whole number under the mission `val:N` with the message as its key, the
number a check of it (`N × length % 127`), and the first playing person's machine syncs it, so the replay records it once.
The first call starts it with `init version 1 1` and an `init pid` line for each person.

```csharp
W3Mmd.DefineVariable("kills", W3MmdType.Integer, W3MmdGoal.High, W3MmdSuggest.Leaderboard);
W3Mmd.SetVariable(player, "kills", 3);             // VarP 0 kills = 3
W3Mmd.AddToVariable(player, "kills", 2);           // VarP 0 kills += 2
W3Mmd.SetFlag(player, W3MmdFlag.Winner);           // FlagP 0 winner  (Loser, Draw as drawer, Leaver, Practicing)
W3Mmd.DefineEvent("tower down", 1, "Tower {0} fell");
W3Mmd.Event("tower down", "north gate");
W3Mmd.Custom("round", "2 of 3");             // custom round 2\ of\ 3
```

- A name or text is sent as one word: a space and a backslash in it get a backslash before them.
- A test reads what a map reported: `W3Mmd.Messages` lists the lines sent, and the simulation's fake world keeps the cache
  (`world.CacheOf("MMD.Dat")` is a `FakeGameCache` with `Text(mission, key)`, `Synced`, `Saves`, and the stored
  `Integers`, `Reals`, `Booleans` and `Strings`), as it keeps any cache a map opens.
- Not checked with a W3MMD reader or in the game: a replay has to be read with one. The library's queue, which holds
  messages until the map says it is ready, is not copied: a message is sent when it is made.

## Saves

A save keeps a player's progress for a later game: a class deriving from `SaveGame`, with `[Saved(n)]` on each field to
keep. Each field has a number of its own, so renaming and reordering fields is safe. A field an old save lacks keeps the
value the class gives it, and a field the class no longer has is skipped. Never give a removed field's number to another.

```csharp compile
public sealed class RpgSave : SaveGame
{
    [Saved(1)] public int HeroType;
    [Saved(2)] public int Level;
    [Saved(3)] public List<int> Items = new();
    [Saved(4)] public RealTime LastClaim;
}

public sealed class MyMap : Map
{
    public MyMap() { Name = "My RPG"; SaveKey = "a long private text, never changed"; }
}
```

A saved field is an `int`, `float`, `bool`, `string`, an enum of an `int` or smaller, a `RealTime`, a `List` or array of
those, or a part: a class of the map's own with `[Saved]` fields of its own, such as a hero's gear. It is public, and a
property has a public `get` and `set`. A save class and a part have a public constructor without parameters and no `required` member, and are
not private, protected, file-local or generic, as the build's code names them. An override of a saved property is saved
under its base's number. Error MW0052 says when one doesn't hold, or when a number is used twice. A library of the map's
own may hold save classes too; they are public.

A simulation registers the map's save classes itself (since 0.49.0), the ones of its libraries too, so a test of a map
calls `SaveGame.Save`, `FromCode` and `Typed` and loads a save with no setup, and the code it makes is the code the game
makes for the same values. A saved member of a type that cannot be saved stops `Simulation.Start`, with the message the
build gives.

A unit's or a player's stats are kept as a `List<float>` by a `StatSet` ([Saving stats](stats.md#saving)).

`SaveGame.Save(player, save)` runs on every machine: it sets `save.Code`, a code the player can type, such as
`X7KQ-M3PA-...`, and writes it to a file on the player's computer, in the map's save folder. `Load<RpgSave>(player, save
=> ...)` on a scope reads the file back and hands the save to every machine a moment later, null when there is none.
A `Load` of a slot after a `Save` to it in the same game hands back the save last made (since 0.58.0), also when an
earlier `Load` read the slot: the game reads a path once, and Moonwell keeps what the map saved after that read
([Files](#files-and-sharing)).
`SaveGame.FromCode<RpgSave>(player, text)` reads a code at once, null when it is no code. It reads lower case, spaces and
missing dashes, O as 0 and I or L as 1.

```csharp
public sealed class Saving : PlayerComponent
{
    public void SaveHero(Hero hero)
    {
        var save = new RpgSave { HeroType = hero.TypeId, Level = hero.Level };
        SaveGame.Save(Player, save, "paladin");
        Player.Print("Your code: " + save.Code);
    }

    public void LoadHero()
    {
        Load<RpgSave>(Player, "paladin", save =>
        {
            if (save == null) return;
            // make the hero
        });
    }
}
```

Slots keep several saves apart, one file each: `"paladin"` and `"mage"` are letters, digits, `-` and `_`, and with no
slot named a save goes in one default slot. A code holds one save and can be loaded into any slot.

The map hears `-load` with a chat command (under Players): `Command("load", (player, rest) => ...)` gives what was typed
as `rest`. Prefer files: `Load` reads the slot's file and needs no typing. A typed code is for another computer, where the
file is not.

A chat line holds 127 characters, so after `-load ` a code has 121: 67 bytes of save. A code that fits is one line, as
before, and `FromCode(player, rest)` reads it. A longer code is typed in numbered parts, up to 8, which is about 565 bytes
of save. `save.Lines` (since 0.39.0), set by `SaveGame.Save`, holds the lines to show the player, each one to type after
`-load `: one line for a short code, `1/3 ...`, `2/3 ...`, `3/3 ...` for a long one, and none for a save that needs more
than 8 parts, which is too long to type: nothing is reported for it, as the save went to its file and loads from there
as any save does, so a map shows the player a code only when `save.Lines` has lines. A part line is the number and the count,
then letters: 2 for the code's tag, 2 for the part's check and up to 113 of the code. `SaveGame.Typed(player, rest)`
(since 0.39.0) takes each line the player types and says what it made:

```csharp
Command("load", (player, rest) =>
{
    var typed = SaveGame.Typed(player, rest);
    if (typed.Status != TypedStatus.Code) { player.Print(typed.Message); return; }   // waiting, or refused
    var save = SaveGame.FromCode<RpgSave>(player, typed.Code);
    if (save == null) { player.Print("That is no save of yours."); return; }
    // make the hero
});

SaveGame.Save(player, save, "paladin");
foreach (var line in save.Lines) player.Print("-load " + line);                       // what to type
```

`Waiting` says which part comes next, as "Part 1/3 taken: type part 2/3". `Refused` says why: a letter is wrong or the
part is cut off (its own check fails), the part is from another code than the ones before it (its tag differs), it was
already typed, it comes too soon, there is no part 1 yet, or its numbers are no part (a count under 2 or over 8). A refused
part leaves the earlier parts as they were, so the player types it again. A part 1 of another code starts over, also one with the
same tag and count whose letters differ (a tag is 10 bits, so two saves can share one); a later part whose letters differ
from the held part of its number is refused as from another code. When the last part comes, the joined letters must give
the tag, else the parts are refused and forgotten, and the player types them again from part 1. `SaveGame.ForgetTyped(player)` forgets the parts. After the last part the joined code is read as any code: the seal below
checks it whole, so a code of another player, class or key gives null from `FromCode`. Parts are kept for each player.
Typing parts is tested in .NET and in Lua; not checked in the game, nor that the game's chat event gives a 127-character
line whole.

A save is sealed under the map's `SaveKey` for the player's name and the save class: encrypted with ChaCha20, with a
check of 8 bytes from HMAC-SHA256. Without the key a save cannot be read, changed or made, so a code is no use to
another player, and a changed key fails every save made before. Single player names player 1 "Local Player", so a save
made offline does not load online. A simulation names the person's slot "Player 1", so player one's code from a
simulation is not the one a single-player game makes for player one; player two's is the same in both (seen 12-14). A
test that loads a code saved in a single-player game starts the simulation with the slot named "Local Player"
(`Simulation.Start(map, names: new Dictionary<int, string> { [0] = "Local Player" })`, since 0.50.0): with the same
name the codes were seen equal character for character (12-14). A file that fails its check loads as null and writes a
line to the log, so "no file" and "changed" can be told apart. A save made before 0.23, with its older and weaker
check, still loads; saving again writes it the new way.

What the seal cannot stop: the key is in the map's script, which anyone with the map can read, and the game has no
server and gives a map nothing secret, so whoever reads the key there can make any save. Nor can it stop a player
putting back an older save of their own.

One save class may go without an id. Every other one has `[SaveId("settings")]`, never changed, so a code of one class
fails for another.

The build keeps a record of the saves in `moonwell-saves.txt` beside the project file: each class's numbers and types (a
part's or an enum's with its class), each save class's id, a fingerprint of the key and the save folder. Commit it with
the map. The build stops on a change old saves would not survive (a number used again after its field was removed, a
field whose type changed, a part or enum swapped for another, a changed id, a new key or folder), and names the line to
delete when the change is meant. A lost record loses only these checks.

## JSON

Add the `Moonwell.Json` package (the template's `.csproj` has the line, commented) to read and write JSON, as a tree with
the names of .NET's `System.Text.Json.Nodes`. A map that does not reference it carries none of its code.

```csharp
using Moonwell.Json;

var settings = new JsonObject { ["volume"] = 80, ["name"] = "Åsa", ["shown"] = new JsonArray { "gold", "kills" } };
PlayerFile.Write(player, "settings.txt", settings.ToJsonString()); // {"volume":80,"name":"Åsa","shown":["gold","kills"]}

ReadFile(player, "settings.txt", text =>
{
    var read = text == null ? null : JsonNode.Parse(text);
    var volume = read?["volume"] is { } found ? (int)found : 100;
});
```

A number is an `int` when it is whole and within `int`, else a `float`, as the game has no `double`: `(int)node`,
`(float)node`, `(bool)node`, `(string?)node` and `GetValue<T>()` read a value, and `node.AsValue().TryGetValue(out int
gold)` says whether it is one. A missing key reads as null. An object's keys keep the order they were added or read in,
so a loop over one goes the same way on every machine. `ToJsonString()` writes compact JSON with letters outside ASCII as
they are. A node is in one object or array at most, as in .NET.

All of it may be used inside `Local.For` on a tree made there. Changing a tree every machine holds there is MW0048, and
so is taking a node of one into a tree made there, as that sets the node's parent.

`JsonNode.Parse` throws a `JsonException`, whose `Position` says where, for text that is no JSON or nests deeper than 64,
and a file a player edited can be either: catch it where you read one.

## Data files

JSON and CSV files in the project's `data` folder become typed C# the build writes before it compiles, so object
constructors and game code read them by name, and a wrong name is a compile error. The class is `Data`, with a class
for each file (`data\waves.json` is `Data.Waves`), in the `Moonwell` namespace. Run `moonwell build` once after adding
or changing a file, so that the editor and `dotnet build` see it. A plain `dotnet build` of a project whose `data` holds
files stops with one line, not a hundred errors of a missing type, when `build\generated\Data.g.cs` is not there or is
older than one of the files (since 0.61.0).

Choose JSON for data you write in an editor, as a value may be a list or an object. Choose CSV for data you keep in a
spreadsheet. Both make the same classes.

```
data\waves.json
[
  { "Wave": 1, "Unit": "Footman", "Count": 10 },
  { "Wave": 2, "Unit": "Knight", "Count": 4 }
]
```

```csharp
foreach (var wave in Data.Waves.All) { ... }   // in game code: wave.Unit, wave.Count
```

- A JSON file is typed from its shape: an object is a class of its keys (`Data.Quests.Intro.Title`), the objects in a
  list share a class with every key they have (`StepsItem` for `Steps`), and a whole number is an `int`. A number written
  with a point is a `float`, so write `75.0` for a field that takes `float`s, as `Levels(...)` does; one such number in
  a list, or among the entries, makes the whole field `float`. A list at the top of the file is `All`.
- A CSV file is a table: `Wave,Unit,Count` on its first line names the columns, and each line after it is a `Row`, in
  `All` in the file's order. When the first column holds names, each row is also a member named by it, its words run
  together (`Big Bash` is `BigBash`). Values are separated by commas, and a value with a comma is quoted. A first
  column that repeats is written `Scene:unnamed` (since 0.61.0), and the rows are in `All` only. No column is named
  `Row`.
- A CSV column is `int` when every value is a whole number, else `float` when every value is a number, else text. A
  value with a `;` makes a list: `75;150;225`. `Damage:float`, `:int` or `:text` in the header gives the type, as
  `Levels(...)` for a `float` field takes only `float`s. An empty value is 0, or the empty text or list; write
  `Note:text` for a column that is empty in every row.
- A name keeps its letters, digits and `_`, with a capital after each dropped character: `show_music.json` is
  `Data.Show_music`.

A data file can make an object class (an item, unit, ability) for each entry. In JSON (since 0.64.0) the key `$class`
at the top of the file holds a class of the map's, and every other key is an entry: the key is its name, and its object
holds `Id`, the four-character object id, and its fields.

```
data\items.json
{
  "$class": "ItemFromRow",
  "Ashbreaker": { "Id": "I001", "Gold": 450, "Damage": [75, 150, 225] }
}
```

```csharp
public abstract class ItemFromRow : Items.ClawsOfAttack15   // the map's own class, in game code
{
    protected ItemFromRow(Data.Items.Row row)               // takes the row of its own file
    {
        Default.Name = row.Name;                            // the entry's key, as written
        Default.GoldCost = row.Gold;                        // row.Damage is an int[]
    }
}

var ashbreaker = Item.Create(Data.Items.Ashbreaker.TypeId, x, y, scope);   // no switch over the rows
var row = Data.Items.ByTypeId(item.TypeId);                                // null when no row has it
```

- A list gives a value for each level, to read in the constructor of an ability:

  ```
  "Smite": { "Id": "A001", "Damage": [75.0, 150, 225] }
  ```

  ```csharp
  Default.Damage = Levels(row.Damage);   // row.Damage is a float[], as one number has a point
  ```

- The build writes a class for each entry that inherits the base class. The base class decides the kind (a unit,
  ability, buff, upgrade or destructable class works as an item's does) and must be in the map's own project.
- An entry may hold lists and objects: `"Aura": { "Range": 900 }` is `row.Aura.Range`. A key an entry leaves out is 0,
  empty text, an empty list or, for an object, `null`. The entries share one shape. An entry has no key `Name` (its key
  is its name) or `TypeId`.
- A CSV does it with a class after the colon in the header of the column of ids, and names in the first column
  (since 0.61.0): `Name,Id:ItemFromRow,Gold`, then `Ashbreaker,I001,450`.
- The class of a row is in `Moonwell.DataTypes.Items` (the file's name after it), named as the row is. It is a declared
  class with `[ObjectId]`, so `ObjectTypes.IdOf<T>()` and the rules need nothing more. `TypeId` is the id as the number
  `Item.Create` takes.
- The build names, at the file, line and column, an id that is not four letters or digits, one that two rows have, one
  that a class in code has, a class that is not in the map's code or has no constructor that takes the row, and an
  entry with no name or no `Id`. A file that held `$class` as plain data must rename the key: the build says so.

Names are made of the letters a to z, digits and `_`, starting with a letter. A name the build can't make one from, two
that make the same, a CSV line with more values than columns, a value its column's type doesn't take and a list whose
items differ are mistakes. The build reads on past each one, then stops and names every mistake of every file, each with
its line and column, a JSON file's at its key or list item: `data\quests.json:6:5: Rates holds a number in one place
and text in another; a list's items share one shape`. A file it can't read at all is one mistake, and the other files
are still read. It names at most 50 for a file. Only the files directly in `data` are read.
