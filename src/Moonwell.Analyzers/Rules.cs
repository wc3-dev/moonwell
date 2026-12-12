using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Moonwell.Analyzers;

/// <summary>
/// The multiplayer mistakes the analyzer rejects (decision 13); <c>[SyncUnchecked]</c> on a method turns them off in its
/// own body, except <c>decimal</c>, and Local.For still follows the method. Then the C# CSharp.lua cannot compile, which
/// nothing turns off.
/// </summary>
public static class Rules
{
    private const string Category = "Multiplayer";

    private const string Silence = " [SyncUnchecked] on the method (or the lambda or local function) turns this check off in its own body; Local.For still follows a method so marked.";

    public static readonly DiagnosticDescriptor StateInLocal = new(
        "MW0001",
        "Changes the game inside Local.For",
        "{0}; inside Local.For it runs on one machine only, which desyncs the game",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Code inside Local.For, and the first lambda given to a scope's Share, runs on one player's machine. It may change only what that player sees or hears; creating handles or changing the game there desyncs the other machines." + Silence);

    public static readonly DiagnosticDescriptor LocalOutside = new(
        "MW0002",
        "Machine-local value outside Local.For",
        "'{0}' gives a different answer on each machine; use it only inside Local.For(player, ...) or a [MachineLocal] method{1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A machine-local value (the local player, the camera, the mouse, frame text, localised names) differs between machines, so game logic that uses it desyncs. So do .NET's clock (DateTime.Now, UtcNow and Today, Environment.TickCount, a Stopwatch's reading) and an object's address in the game's Lua: GetHashCode of a handle or of a class without its own, RuntimeHelpers.GetHashCode, and a handle turned into text." + Silence);

    public static readonly DiagnosticDescriptor HandleId = new(
        "MW0003",
        "GetHandleId",
        "Handle ids differ between machines; key by the handle itself, or by a number the map assigns",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Each machine frees handle ids on its own, so the same object can have different ids." + Silence);

    public static readonly DiagnosticDescriptor HashLoop = new(
        "MW0004",
        "Loop over a Dictionary or HashSet",
        "{0} loops in no fixed order, which can differ between machines; use OrderedMap or OrderedSet",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "In the game's Lua a Dictionary or HashSet gives its items in no fixed order. Lookups are fine; loops are not: foreach, LINQ, CopyTo, a copy into a list, a spread into a collection expression ([.. set]), and a Dictionary or HashSet held as an IEnumerable, ICollection or IReadOnlyCollection. A parameter of a method of the map that takes the interface may only call Contains, Count, Add, Remove, Clear or IsReadOnly on it; the message names the other use. A foreach or LINQ through IDictionary, IReadOnlyDictionary, ISet or IReadOnlySet (or their Keys and Values) is one too, since in a map only a Dictionary or a HashSet implements them." + Silence);

    public static readonly DiagnosticDescriptor NumberType = new(
        "MW0005",
        "Number type the game cannot carry",
        "'{0}' {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The game's Lua has 32-bit integers and single-precision floats. The rule rejects long, ulong, uint, double and decimal where the code writes them (a declaration, a literal, a cast) and where a member of .NET or a library gives one (Math.PI, Math.Sin(x), long.Parse(s), double.MaxValue, decimal.Parse(s), Average()); a double cast straight to float or int ((float)Math.Sqrt(x)) is rounded the same in both, and is allowed. [SyncUnchecked] on the method turns this check off in its own body, except for decimal, which is wrong in the game's Lua wherever it runs.");

    public static readonly DiagnosticDescriptor Desyncs = new(
        "MW0006",
        "Desyncs wherever it runs",
        "'{0}' changes the game inside its own GetLocalPlayer() block, so it desyncs wherever it runs",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A blizzard.j function that compares GetLocalPlayer() and then changes the game, such as SelectGroupForPlayerBJ, desyncs on every call. Do its local part inside Local.For with what the analyzer allows there." + Silence);

    public static readonly DiagnosticDescriptor UnseededRandom = new(
        "MW0038",
        "Random without a seed",
        "'{0}' seeds itself from this machine's clock and reseeds the game's random generator with it, which desyncs every random number after it, inside Local.For too; use Game.Random, or new Dice(seed) with a seed every machine shares",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "CSharp.lua's Random without a seed calls math.randomseed(os.time()) and then math.random. In the game math.random is the game's own synced generator (seen 2026-10-26), so each machine reseeds it with its own clock, and every GetRandomInt after it differs between machines, wherever the Random was made. new Random(seed) is computed in Lua alone, so it gives the same numbers on every machine when the seed is the same (one from Game.Random is); new Dice(seed) gives the same numbers in .NET too. A class of Random's whose constructor calls base() or leaves the base call out has no seed either." + Silence);

    public static readonly DiagnosticDescriptor Unfollowed = new(
        "MW0039",
        "Code inside Local.For the analyzer cannot follow",
        "{0}; inside Local.For, {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The analyzer follows what Local.For runs: a lambda written in place, a method of the map, a delegate parameter whose callers' arguments it checks, and the delegates given to a variable, field, property or event of the map. A delegate from anywhere else (a list's element, a library's result, a lambda's parameter) runs code it cannot see, which may change the game on one machine only. So does a method, property, constructor or operator of a library (a library project of the map's own or a NuGet package; not Moonwell's or .NET's own), unless the library marks it [LocalSafe] or [MachineLocal]." + Silence);

    public static readonly DiagnosticDescriptor OneMachineCode = new(
        "MW0040",
        "Code of one machine where it runs on every machine",
        "'{0}' {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Code the analyzer checks as code of one machine must not also run on every machine, where its machine-local reads desync the game: a delegate parameter given to Local.For (whose callers' lambdas are checked as blocks) called outside it, and [MachineLocal] on an override or an interface implementation (Moonwell calls OnGameStart on every machine) or on a lambda given to a method or event that runs it (a scope's Every). [MachineLocal] on an override of a map method that has it too is right." + Silence);

    public static readonly DiagnosticDescriptor SharedWrite = new(
        "MW0048",
        "Shared value changed inside Local.For",
        "{0}; inside Local.For that happens on one machine only, so code every machine runs would see a different value, which desyncs the game; {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Code inside Local.For or a [MachineLocal] method, and the map's methods it calls, runs on one player's machine, so what it changes that lasts after it differs from the other machines. The rule rejects a write (=, +=, ??=, ++, ref, out, a tuple's assignment) to a field or auto-property of the map or to a local or parameter from outside the block, adding to an event of the map, subscribing to one of Moonwell's (a frame's Wheel), and a call that changes one's value: an element set, and Add, Remove, Clear and the like on .NET's collections, an array, a StringBuilder, a Random, an OrderedMap or an OrderedSet, and an array a library call fills (Array.Sort, CopyTo, a Random's Shuffle). [MachineLocal] on a field or auto-property makes it one machine's: code of one machine writes it, and any read elsewhere is MW0002, though a plain = is allowed there. A local or an event cannot be marked. What is made in the block is free: a constructor writing its own object (and an object it makes for one of its fields), a static constructor its own class, an object initializer, a local holding only a new from the block, and a struct in a local of the block. A method called on a new object is still checked, since a method is checked once and not for each object. A collection assigned to a local later, given as a parameter, or returned by a method or a property with a body is not seen." + Silence);

    public static ImmutableArray<DiagnosticDescriptor> All { get; } =
        ImmutableArray.Create(StateInLocal, LocalOutside, HandleId, HashLoop, NumberType, Desyncs, UnseededRandom, Unfollowed, OneMachineCode, SharedWrite);

    private const string LuaCategory = "Lua";

    public static readonly DiagnosticDescriptor StaticNatives = new(
        "MW0008",
        "using static Moonwell.Natives",
        "using static Moonwell.Natives hides Moonwell.Player behind Natives.Player; write Natives.X",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Player.Get(0) fails with CS0119 because Natives.Player(int), imported by using static, wins over the type Moonwell.Player.");

    public static readonly DiagnosticDescriptor ChoiceNames = new(
        "MW0010",
        "Name of a Moonwell.Objects enum",
        "'{0}' needs the names of {1}, which the game's Lua does not have: there a choice is only its number (ArmorType.Metal shows as 1) and Enum.GetValues stops; compare with its members, or show (int) of it",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The enums of Moonwell.Objects (ArmorType, Targets, ...) are ignored by CSharp.lua: the game's Lua has their numbers only. ToString (also x?.ToString()), a string joined (+ or +=) or interpolated with one, a list or array of them given to string.Join or string.Concat, one given to an object parameter (string.Format, string.Concat, StringBuilder.Append; Equals and a declared object's Set are left alone), and Enum methods given one (GetValues, GetNames, GetName, IsDefined, Parse, TryParse, Format, ToObject) give the number where .NET gives the name, or stop. Comparing, |, & and HasFlag work.");

    public static readonly DiagnosticDescriptor HandleCheck = new(
        "MW0035",
        "Type check of a handle",
        "'{0}' checks that a value is a {1}, which the game's Lua cannot: there is, as or a pattern gives false or null, even for a {1}; cast it, or keep the handle in a field or variable of type {1}",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "CSharp.lua checks is, as or a type pattern against the value's CSharp.lua class. A game handle is the game's own value (userdata), which has no such class, so a check for a handle type (unit, lightning, or a type parameter limited to one) never passes in the game: is, as and patterns give false or null. A cast to a handle type checks nothing since the fork's 2.0.4-moonwell.15, also the one in foreach (unit u in widgets). The same checks hide in OfType<unit>(), which tests each item with is, and in Cast<unit>() unless the items already are units. The Lua cases do not show it: there the fake world's handles are CSharp.lua objects.");

    public static readonly DiagnosticDescriptor LoadStop = new(
        "MW0056",
        "A dictionary keyed by a class with static setup",
        "'{0}' is keyed by {1}, and {2} is static setup, which the game's Lua runs when this type is made: while the script loads, before the map's code is ready, so the map can stop loading with nothing on the screen; move it to another class, do it on first use, or key by something else",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "CSharp.lua runs a class's static setup the first time the class is read: a static field, auto-property or event given a value that is no constant, a static field or auto-property of a struct of the map's or Moonwell's with no value (it gets its default there), and a static constructor's statements. The Lua of Dictionary<TKey, TValue> reads its key class when the type is made, and so does Moonwell's OrderedMap, which holds one; CSharp.lua makes every type a file names while the script loads, wherever in the file the new is. So the key class's setup runs then, when the names its own file uses may not be filled in yet, and reading one stops the script with nothing on the screen (seen 2026-11-11 in the tests' Lua, also for a setup in a base class of the key). Whether it stops depends on the order of the files' names and on what the setup reads, so the rule rejects every new of such a type, also as a type argument (new List<Dictionary<Quest, int>>()). A constant (static int next = 1) is no setup. HashSet, OrderedSet, List, and the class as a dictionary's value, do not read the class, and Moonwell's own classes have no setup. Not seen: a key class of a library, a generic class of the map's own that makes a dictionary keyed by its type parameter, a type named without new (typeof, a cast), and EqualityComparer<T>.Default or Comparer<T>.Default of such a class, which read it the same way.");

    public static readonly DiagnosticDescriptor StructDefault = new(
        "MW0060",
        "A struct's value set where its field is declared, or its constructor without parameters",
        "'{0}' {1}",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "C# 10 lets a struct give a field or auto-property a value where it is declared (public int X = 5;) and declare a constructor without parameters. In .NET the value is set when a constructor runs, and default(S), a new array's items and a field of type S left unset have 0 or null. CSharp.lua puts the value in the struct's defaults, so every S has it in the game's Lua, and new S() and this() skip the body of S() (seen 2026-12-01: default(S).X is 5 there; a record struct's S() : this(5) loops until the stack runs out). A static field and a constant are left alone, and so are a record struct's positional parameters and a readonly struct made by a constructor with parameters, which behave as in .NET.");

    public static readonly DiagnosticDescriptor LuaComment = new(
        "MW0062",
        "A block comment CSharp.lua writes as Lua",
        "'{0}' {1}",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "CSharp.lua writes the text of a /* */ comment between [[ and ]] (or [=[ and ]=]) into the script as Lua: a comment whose first [ starts such a pair puts what stands between the brackets in the script as code, so /* read t[[1]] here */ stops the script from loading (seen 2026-12-01: \"unexpected symbol near '1'\") and Lua that happens to be valid runs in the game and not in .NET. It does so for a comment before or after a statement, at a block's brace or a switch section's label, and outside every type (seen 2026-12-01); one between a type's members, inside an expression or in an expression-bodied member is not written, and the rule leaves it alone. A // comment, a /** */ documentation comment and a comment whose first [ is not followed by [ or [= are left as comments. Inline Lua written on purpose (/*[[ print(1) ]]*/, which the script runs and .NET skips) is a supported form under #pragma warning disable MW0062 around the comment: the build lists the pragma among what is turned off.");

    public static readonly DiagnosticDescriptor SelfNamedStatic = new(
        "MW0063",
        "A generic type's private static member named through other type arguments",
        "'{0}' {1}",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "CSharp.lua keeps a type's private static methods, fields, auto-properties, properties and events in locals of the code it writes the type in, which for a generic type is the code of one instantiation. Inside a generic type, such a member named through the type with other type arguments than its own (Pool<int>.count or Pool<string>.Take() in Pool<T>, Pool<U>.count in a nested Inner<U>, Pool<List<T>>.count) is looked for in the other instantiation's table, where it is not: the read, write or call stops the script (seen 2026-12-02 with 2.0.4-moonwell.33 and .34: \"attempt to index a nil value\", also for swapped arguments, and the memory running out for Pool<List<T>>). Through its own type parameters (Pool<T>.count, also from a nested type) it is right since 2.0.4-moonwell.33, and so is a constant, and a member that is internal, protected or public, through any type arguments.");

    /// <summary>The rules of C# that CSharp.lua cannot compile.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Lua { get; } = ImmutableArray.Create(StaticNatives, ChoiceNames, HandleCheck, LoadStop, StructDefault, LuaComment, SelfNamedStatic);

    private const string ObjectsCategory = "Objects";

    public static readonly DiagnosticDescriptor FieldRule = new(
        "MW0009",
        "Value World Editor does not allow",
        "{0}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A constant a class puts on a field of a standard object (an assignment, an argument of Levels, a Set by field id) is outside what World Editor allows: a number outside its range, a negative where none is allowed, an empty required name, a text or list that is too long, a choice that is no value of its enum, or a number list with a part that is no number. The message is the one the build gives. [BeyondLimits(nameof(Property))] on the class goes past a range, a length or a negative; it never allows an empty name set by its member (Name = \"\"), a wrong choice or a part that is no number. Set(\"unam\", \"\") puts an empty name, as the class says in so many words that the field is empty (since 0.42.0). It also reports a [BeyondLimits] name that is no property, which lifts nothing.");

    public static readonly DiagnosticDescriptor SetById = new(
        "MW0049",
        "Set with a value its field does not hold",
        "{0}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Set(\"id\", value) takes any object, so the compiler lets through a value of another type than the field holds, and an id the class does not have; the build then stops on it. The message is the one the build gives. A value holds exactly the field's type: a whole number is no float, and a choice is its enum, never its number. A choice may be given as the game's text (Set(\"ucs2\", \"\") puts the empty text, since 0.42.0). A unit class may put any field of a unit, a hero's too (since 0.42.0). A computed id, and a value typed object, are left to the build.");

    /// <summary>The rules for the values a map's classes put on object fields.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Objects { get; } = ImmutableArray.Create(FieldRule, SetById);

    public static readonly DiagnosticDescriptor MovedChoice = new(
        "MW0011",
        "Choice enum moved to namespace Moonwell",
        "{0} is Moonwell.{1} since Moonwell 0.2.1, which the damage package uses too: write Moonwell.{1}, or {1} with using Moonwell",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "AttackType and DefenseType left Moonwell.Objects for core Moonwell in 0.2.1, so that object data and the damage package share one of each. The compiler's own error does not name the new enum: CS0234 for Moonwell.Objects.AttackType, CS0103 for AttackType without using Moonwell, and CS0176 for AttackType.Magic in a standard class without using Moonwell, where AttackType is the property.");

    /// <summary>The rules for names that moved between Moonwell's namespaces.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Moved { get; } = ImmutableArray.Create(MovedChoice);

    public static readonly DiagnosticDescriptor BareDamage = new(
        "MW0050",
        "Damage without this in a unit class",
        "'Damage' here is the unit's field, attack 1's base damage: write this.Damage(...) to deal damage",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Damage(target, 10f) in a unit class does not compile: the declared field Damage is the name that binds, and C# finds an extension method only after a dot, so the compiler's error (CS1955) says only that the field is no method. this.Damage(target, 10f) deals the damage.");

    /// <summary>The rule for a bare Damage(...) in a unit class.</summary>
    public static ImmutableArray<DiagnosticDescriptor> BareDamages { get; } = ImmutableArray.Create(BareDamage);

    public static readonly DiagnosticDescriptor ItemRemove = new(
        "MW0055",
        "Remove<T>() when an item is dropped",
        "'{0}' in {1} takes the first {2} on the unit, whichever item added it: give it in OnPickedUp with heldBy: Item.Carry, and it ends with this item's carry",
        "Reactions",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Remove<T>() takes the first component of a class on an actor, whoever added it (the two auras trap). An item that gives its carrier a component in OnPickedUp and removes it in OnDropped or OnUnequipped takes another item's when two items give the same class. A component given with heldBy: Item.Carry ends with this item's own carry, so nothing needs removing (decisions 166 and 216).");

    /// <summary>The rule for Remove&lt;T&gt;() in an item's drop or unequip.</summary>
    public static ImmutableArray<DiagnosticDescriptor> ItemRemoves { get; } = ImmutableArray.Create(ItemRemove);

    public static readonly DiagnosticDescriptor IdBeforeRegistration = new(
        "MW0067",
        "ObjectTypes.IdOf<T>() while the game makes the map",
        "'{0}' in {1} runs while the game makes the map (reached through {2}), before it registers the object classes: it throws, and the map never starts, with no error shown; read the id lazily, on first use in OnGameStart or later (a property that asks for it, or a Func<int> called then), or write it as ObjectTypes.FourCC(\"...\")",
        "Setup",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The game makes the map as the argument of Runtime.Start, and registers the map's object classes (their ids and makers) only after that, in the register step Start runs. ObjectTypes.IdOf<T>() throws for a class that is not registered yet, so a call that runs while the map is made stops the script: nothing is shown, and the map never reaches its first moment. What runs then is the map class's constructor and field initializers, anything they make, call or read, and the static setup of each class they touch: CSharp.lua runs a class's static field and property initializers and static constructor when the class is first read or made, which for these classes is before the register step. So private static readonly int Id = ObjectTypes.IdOf<Blink>() is rejected in the map class and in each class its constructor reaches (a component it adds to Components, a helper it calls, a class whose static member it reads), and so is a call in the constructor itself or in a method it calls. A class first touched later (in OnGameStart, a reaction, a lambda given to PlayerComponents) sets its statics after the registration, and is left alone; so are a call inside a lambda, a method given as a delegate (Changed = Refresh), which runs when the delegate is called, and a call through an override, an interface or a delegate, which the rule does not follow. A property's getter is followed where the property is read and its setter where it is written. The message names the way the constructor reached the call. The simulation makes the map as the game does with Simulation.Start<Settings>() and throws too, which Simulation.Start(new Settings()) cannot do as the map is made before the call. Not seen: a method that calls IdOf through another of Moonwell's methods that takes the type (Unit.Create<T>, Player.CastOn<T>), which throws the same but needs the game to be running.");

    /// <summary>The rule for an object id asked for while the game makes the map.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Registrations { get; } = ImmutableArray.Create(IdBeforeRegistration);

    public static readonly DiagnosticDescriptor FramePart = new(
        "MW0057",
        "A native the game crashes on, given one of its Strings or Textures",
        "'{0}' crashes the game to the desktop: '{1}' is a {2} of one of the game's simple frames, not a frame of its own; {3}",
        "Frames",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The game's .fdf files declare some of its HUD's parts as a String or a Texture of a simple frame (SimpleNameValue, SimpleClassValue, InventoryCoverTexture, the info panel's texts). BlzGetFrameByName finds them, but the game crashes to the desktop given one of them by BlzFrameSetVisible, BlzFrameIsVisible, BlzFrameSetAlpha, BlzFrameSetLevel, BlzFrameSetEnable, BlzFrameSetScale, BlzFrameSetParent or BlzDestroyFrame (Tasyen's \"UI - Simpleframes\"; BlzFrameSetAlpha and BlzFrameIsVisible seen crashing) and by BlzFrameGetParent (seen). Clearing its points, absolute points, a size and its text were seen with no crash. The rule knows a frame found by BlzGetFrameByName with the name written as text, given straight to the native or kept in a local or field first; a name built while the game runs, or a frame passed through a parameter, is not seen. Screen.AddTo given one by name is refused too, as it reads whether the game frame shows (J28). The list of names is made from the game's .fdf files by Moonwell.Generator (J17).",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    /// <summary>The rule for a native the game crashes on, given one of its Strings or Textures.</summary>
    public static ImmutableArray<DiagnosticDescriptor> FrameParts { get; } = ImmutableArray.Create(FramePart);

    public static readonly DiagnosticDescriptor MenuReturnDisabled = new(
        "MW0068",
        "Return to Game in the F10 menu disabled",
        "Disabling Return also takes Esc: in single player the F10 menu can no longer be left and the game stays paused (seen); hide it with Visible = false to keep Esc, or give the player a way back (a click event on another menu button that enables Return and clicks it) and suppress this warning there",
        "Frames",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The game's Return to Game button holds Esc as well as R. With player.GameUi().Menu.Return.Enabled set to false, neither R nor Esc closed the F10 menu in single player, and the game stayed paused for good (seen 12-04, twice). Hiding it with Return.Visible = false left Esc working: R did nothing and Esc closed the menu (seen). A way back that was seen to work: a FRAMEEVENT_CONTROL_CLICK event on another of the menu's buttons (Help, say) whose handler sets Return.Enabled to true and calls BlzFrameClick on Return's Handle closed the menu, as click events run while the menu pauses the game and key events do not. The rule reports Enabled set on GameMenu.Return to anything but the constant true; where a way back is given, suppress it.");

    /// <summary>The rule for the F10 menu's Return button disabled.</summary>
    public static ImmutableArray<DiagnosticDescriptor> MenuReturnDisableds { get; } = ImmutableArray.Create(MenuReturnDisabled);

    public static readonly DiagnosticDescriptor SpellBuff = new(
        "MW0051",
        "A buff a spell lists",
        "{0}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A buff class an ability lists (Buffs.Set, Add or Replace in an ability class, or a [Replaces] class of a standard buff) is the game's to put on: Moonwell watches for its game buff and runs its code when a spell, an aura or an attack puts it on, and the game decides when it ends (decision 152). An applied buff's carrier puts the same game buff on the unit, and a unit holds one game buff of an id, so the two could not be told apart: such a class cannot go through Apply (decision 154), and a map that wants both writes two classes, sharing the code through a base class. Its Duration, Stacking and EndsOnDeath are the game's, so it does not set them; its Tick works. Moonwell makes it, so it has a public constructor with no parameters. Which classes a spell lists is known once every file is seen, so the rule reports when the build's analysis ends.",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    /// <summary>The rule for a buff a spell lists.</summary>
    public static ImmutableArray<DiagnosticDescriptor> SpellBuffs { get; } = ImmutableArray.Create(SpellBuff);

    public static readonly DiagnosticDescriptor SavedField = new(
        "MW0052",
        "A save the build cannot write",
        "{0}",
        "Saves",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The build writes the code that writes and reads each save class (decision 180), so a save keeps to what that code can do: a [Saved] number is from 1 to 9999 and used once in a class and the classes it derives from; a saved member is a public field, not readonly, or a property with a public get and set; its type is an int, float, bool, string, enum, RealTime, a List or array of those, or a part, a class of the map's own with [Saved] fields that derives from nothing; [Saved] sits in a save class or a part one reaches; a save and a part have a public constructor without parameters. Every save's check covers its class's [SaveId] (decision 183), so one save class at most goes without one, and no two share one. Which classes are parts is known once every file is seen, so the rule reports when the build's analysis ends.",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    /// <summary>The rule for a save the build cannot write.</summary>
    public static ImmutableArray<DiagnosticDescriptor> SavedFields { get; } = ImmutableArray.Create(SavedField);
    public static readonly DiagnosticDescriptor PlayerScope = new(
        "MW0043",
        "A player where a scope goes",
        "'{0}' is a player, which lasts the whole game, so it is no scope to make things in: write Game.Instance for what should last the game, or pass the player as the owner where the call takes one",
        "Scopes",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "What code makes belongs to the scope named where it is made (decision 81). A player is a scope, as every actor is, but it never ends during a game, so Game.Instance does the same, and a player there is most often meant as the owner: Gizmo.Create(gizmo, x, y, scope, owner) and Missile.Create(missile, x, y, z, scope, owner) take the owning player after the scope, and the compiler cannot tell the two apart. The rule checks the scope and heldBy arguments of Moonwell's methods (Create, Fire, Interact, Add, Apply) and what a scope's own methods (After, Every, ReadFile, Share, Command and Load) are called on; a player held in a variable typed Scope is not seen.");

    /// <summary>The rules for the scopes code makes things in.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Scopes { get; } = ImmutableArray.Create(PlayerScope);

    public static readonly DiagnosticDescriptor LuaName = new(
        "MW0044",
        "A name the game's Lua takes for another",
        "'{0}' {1}",
        LuaCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "CSharp.lua keeps a map's names in Lua's own scopes, where the game's natives are globals of the same names. A namespace's first name is a global, so one named like a native or a function of Lua stops the script while it loads, and so does a type in no namespace named like any global of the game's Lua. The script holds one type of a full name, so a type with the full name of one of Moonwell's stops the Lua step or the script. A type in a namespace passes. A native is written _G.Cos(x), so a method, local or parameter called Cos takes nothing's place. CSharp.lua's runtime keeps its own keys in each type's table (@base, @static, @class, __index, __name__ and the rest); since the fork's 2.0.4-moonwell.33 the compiler gives every name of the map's that is one of them another name and follows it (a member, a nested type, an enum member, a record's property and a primary constructor's parameter; seen 2026-12-02), so the rule leaves them alone. Only a nested type's Type.Name shows the other name (__index_).");

    /// <summary>The rule for a map's names in the game's Lua.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Names { get; } = ImmutableArray.Create(LuaName);

    public static readonly DiagnosticDescriptor UnseenReaction = new(
        "MW0036",
        "Reaction a package never calls",
        "'{0}' {1}",
        "Reactions",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The damage, input and physics packages' interfaces give every reaction an empty body, so the compiler accepts a class that only seems to write one. A package calls a reaction that is a public, non-static method of the interface's name and parameters: on a unit's class or its components (buffs too) for IDamageSource, IDamageTarget, IHealSource, IHealTarget, IPushTarget and IMissileTarget, and on the game's and players' components for IDamageWatch, IHealWatch, IMouseWatch and IKeyWatch. The rule rejects a method named like a reaction that is not one (not public, static, other parameters, an explicit implementation, or a reaction of an interface the class does not implement), a name renamed in Moonwell 0.3 (or IPushTarget's OnLanded, which is OnGrounded), a public method shaped like a reaction (a Hit, a Burst, a Heal, an Impact or a Slam, or the parameter a physics reaction takes; a Mouse and a button, a Keyboard and a key) whose name is a letter off a reaction (one added, removed, changed, or two swapped), or another engine's name for one (OnKeyDown, OnKeyPress, OnKeyUp, OnMouseDown, OnMousePress, OnMouseUp), in a class with reactions, a reaction in a class that lacks its interface (an abstract class is left alone: its subclasses may list the interface), and an interface on a class the package never calls. For IMouseWatch and IKeyWatch an explicit implementation and a method with other parameters run in the game's Lua, which calls them by name, and not on .NET, so the two disagree. #pragma warning disable MW0036 keeps a helper's name.");

    public static readonly DiagnosticDescriptor HiddenReaction = new(
        "MW0041",
        "Reaction that never runs",
        "'{0}' {1}",
        "Reactions",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A reaction of a Moonwell class (a unit's OnDamaged, a component's OnKill, a game component's OnGameStart, a buff's OnTick, an area's OnUnitEntered) is a virtual method the map overrides. One written without override, or with new, hides it: the compiler only warns (CS0114), and Moonwell never calls it. A method named On... like a reaction but with other parameters never runs as the reaction either, and on .NET Moonwell's lookup of reactions by name fails on it when the class is added, while the game's Lua takes it.");

    public static readonly DiagnosticDescriptor CalledReaction = new(
        "MW0047",
        "Reaction called by hand",
        "'{0}' is a reaction, which Moonwell calls when its event happens, so calling it runs the code with no event behind it; move what both need into a method of your own",
        "Reactions",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A reaction (an On... method of a Moonwell class or of a package's interface, public or protected) belongs to Moonwell: a map overrides it, and Moonwell calls it. A call to one, or a method group of one (Every(1f, OnTick)), runs it with no event behind it, and ties the map to how Moonwell calls it. base.OnDeath(killerUnit) inside an override of OnDeath is right, and the only call allowed.");

    /// <summary>The rules for reactions: the packages' interfaces (damage, mouse, physics) and Moonwell's virtual methods.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Reactions { get; } = ImmutableArray.Create(UnseenReaction, HiddenReaction, CalledReaction);

    public static readonly DiagnosticDescriptor BuildOnlyMember = new(
        "MW0045",
        "A member only the build's code calls",
        "'{0}' is for the code Moonwell's build writes, and may change in any version, so a map does not call it",
        "Build",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The build writes code into a map that registers its classes and starts the game, and that code compiles as part of the map, so what it calls has to be public. Moonwell hides those members from the editor (ObjectTypes.Unit, Item, Destructable, Ability, Id, BuffDisplay, WatchedBuff, ListsBuff, DummyType, CastOrder and Requires, Runtime.Start, each package's Install, a declared class's Declare and DeclaredValue). The rule rejects a call to one, or a method group of one, anywhere but the namespace Moonwell.Generated, which is the build's. ObjectTypes.FourCC and IdOf are a map's to call.");

    public static readonly DiagnosticDescriptor NewOfGameObject = new(
        "MW0046",
        "new of a class whose objects the game has",
        "'{0}' makes an object with nothing in the game behind it: {1}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A class of a unit, an item, a destructable or an ability describes objects the game has, and a doodad's or an upgrade's only data for the build. Their constructors are public because the code the build writes needs them, so C# accepts new Footman(), which gives an object no game object stands behind: some of its members read the class's declared values and the rest reach the game with nothing to act on. Unit.Create<T> and Item.Create<T> make one in the game, and Unit.Default<T>() and Item.Default<T>() give a class's declared values. The namespace Moonwell.Generated, which is the build's, is left alone.");

    /// <summary>The rules for what only the build's code does.</summary>
    public static ImmutableArray<DiagnosticDescriptor> BuildOnly { get; } = ImmutableArray.Create(BuildOnlyMember, NewOfGameObject);

    public static readonly DiagnosticDescriptor BuildTimeLine = new(
        "MW0058",
        "Build code and game code named across the line between them",
        "'{0}' is {1}",
        "Build",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The C# files in a map project's buildtime folder are build code: the moonwell tool compiles them on their own and runs them on .NET while the map builds, before the game code is compiled, and they never reach the game's Lua. So build code cannot name game code (Moonwell's game classes and the map's own, Placed and Data among them), which is not compiled yet when it runs, and game code cannot name build code (a class in buildtime, BuildStep, the map reader, War3Net's types), which is not in the game. Build code hands its results over with Give, and game code reads them from Data. The build's own two compiles stop on a crossing either way; the rule shows it in the editor, where both are one project.");

    /// <summary>The rule for the line between a map's build code and its game code.</summary>
    public static ImmutableArray<DiagnosticDescriptor> BuildTime { get; } = ImmutableArray.Create(BuildTimeLine);

    public static readonly DiagnosticDescriptor LiveInDeclaration = new(
        "MW0012",
        "The game in a declared class's constructor",
        "'{0}' {1}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The build runs the constructor of a class that inherits a standard unit, hero, item or destructable to read its fields, before there is a game. A live value or action of Unit, Hero, Item or Destructable there (Life, X, Kill, Add) fails the build with only an exception's message. The live values a declared field shares (MaxLife, MaxMana, Mana, Level, Scale, FlyHeight, Name, Icon; a hero's Strength, Agility and Intelligence; an item's Charges and Name; a destructable's MaxLife) are the class's declared values there, except a hero's Level (and Set(\"ulev\", ...)): a hero starts at level 1, so its level is not declared. A unit or destructable starts with full life, so Life has no declared value: set MaxLife. A component goes to Components.Add(...). The class's own default object (Default, or Unit.Default<T>() of the class) is what the constructor is making: read the field itself. Code in a lambda or a local function is left alone, since it may run later in the game.");

    public static readonly DiagnosticDescriptor LevelOutsideConstructor = new(
        "MW0015",
        "A unit's level set outside its declared class's constructor",
        "a unit's level is set only in its declared class's constructor",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The game has no setter for a unit's level, so Level is a unit's declared value: it is set in the constructor of the class that declares the unit (and in a local function there), and only read anywhere else; a lambda there may run later in the game, where the set does nothing. A hero's level is set with SetLevel; a hero's constructor does not declare it. The build rejects the same set.");

    public static readonly DiagnosticDescriptor DefaultKind = new(
        "MW0037",
        "Default<T>() of a class of another kind",
        "{0}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Default<T>() is declared on Widget, so C# accepts any widget class through Unit, Hero or Item: Item.Default<Guard>() compiles for a unit class, and a destructable class compiles and throws in the game. The rule rejects a class that is not of the kind the call is written on (a unit class through Item or Hero, an item class through Unit), and a destructable class anywhere, which has no default object.");

    public static readonly DiagnosticDescriptor DefaultSet = new(
        "MW0054",
        "A set on a default object",
        "'{0}' sets a member of a default object, which never changes: in the game the set does nothing, and in the build it changes the one shared object, so the two differ; declare the value in the class's constructor, or set it on the unit or item",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A default object (unit.Default, Unit.Default<T>(), Item.Default<T>()) is the class's declared values, and the guide says it never changes. In the game a set on it does nothing. On .NET, where the build runs a map's code, it is one object shared by every read of the default, so a set changes what later reads of it give there, and the build and the game can differ. In the class's own constructor its default is MW0012 instead.");

    public static readonly DiagnosticDescriptor StaticInDeclaration = new(
        "MW0069",
        "A static written and read in declared classes' constructors",
        "'{0}' is a static written in the constructor of declared class '{1}' and read in a declared class's constructor: the build runs these constructors with no game, in construction order, so what they bake into the map depends on the build's run; keep the value in the class's own declared fields, or set it in the map's code that runs in the game",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The build runs the constructor of a class that inherits a standard unit, hero, item or destructable to read its fields, before there is a game, and in construction order. A static field or static property it writes (an assignment, a compound assignment, ++ or --, a ref or out argument) keeps the build's value, and one that another declared constructor (or the same one) reads makes the fields baked into the map depend on that run: a count or a last object the build made. In the game the static starts fresh, so the two differ. A static only written, such as a hook a test reads after the game made the object, is left alone, as are a static written in a static constructor, a constant, a local, an instance member, and code in a lambda or a local function.",
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    public static readonly DiagnosticDescriptor GameInDeclaration = new(
        "MW0070",
        "A declared class's constructor that reaches the game",
        "'{0}' {1}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The build runs the constructor of a class that inherits a standard unit, hero, item or destructable to read its fields, on .NET and before there is a game, so a call that needs the game fails the build there. The rule follows the constructor's body, its base constructor call, and the methods, accessors and constructors of the map's own code it calls (a component it makes included, but no lambda or local function, which may run later in the game), and refuses a call of a native, and a call of a member of Moonwell marked [CreatesHandle], [ChangesState] or [Desyncs], which makes a handle or changes the game. A member marked [BuildSafe] does nothing with the game where there is none (a Stat made in a declared class's constructor), and is accepted. A live member of Unit, Hero, Item or Destructable is MW0012. Work that needs the game goes in the class's OnCreated, OnLearned, OnResearched or OnApply, or a component's OnAdded.");

    /// <summary>The rules for the constructor of a declared object class, and for a class's default object.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Declared { get; } = ImmutableArray.Create(LiveInDeclaration, LevelOutsideConstructor, DefaultKind, DefaultSet, StaticInDeclaration, GameInDeclaration);

    public static readonly DiagnosticDescriptor NoId = new(
        "MW0013",
        "A declared object without its id",
        "{0} has {1}; moonwell build names a free one",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Every class that declares an object of the map's own needs its id, as World Editor shows it, in [ObjectId(\"h001\")]; a [Replaces] class has its standard object's. A new buff also gives the id of its carrier, the hidden ability the build makes to show its icon, so no class of the map declares that id: [ObjectId(\"B001\", Carrier = \"A001\")]. A [Replaces] buff needs none, and has one only when it names it. The build fails without them and names a free id to use.");

    public static readonly DiagnosticDescriptor BadId = new(
        "MW0014",
        "An object id the game cannot take",
        "{0} {1}",
        ObjectsCategory,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "An object id is four ASCII letters, digits or signs, but not a comma, which splits a list field that names the object. The game makes a unit whose id starts with an upper-case letter a hero, and only such a unit: a hero's id starts with one, another unit's does not.");

    /// <summary>The rules for a declared object's id.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Ids { get; } = ImmutableArray.Create(NoId, BadId);

    private static DiagnosticDescriptor Syntax(string id, string title, string message, string description) =>
        new(id, title, message, LuaCategory, DiagnosticSeverity.Error, isEnabledByDefault: true, description: description);

    public static readonly DiagnosticDescriptor FormWrong = Syntax(
        "MW0023",
        "Declaration CSharp.lua writes wrong",
        "{0}",
        "A static abstract or static virtual member of an interface, and a class that implements two constructions of one generic interface (IG<int> and IG<string>). A user-defined ++, --, operator true and operator false, a record that derives from a record, and with on an anonymous type work since the fork's 2.0.4-moonwell.15.");

    public static readonly DiagnosticDescriptor RefForm = Syntax(
        "MW0025",
        "ref return, ref local of a call, or ref reassignment",
        "{0}",
        "A ref return and ref int r = ref First(arr) give a copy, so writes through r are lost; a ref reassignment (r = ref other) writes other's value into what r named. ref parameters, out, in, and a ref local of a local, a field or an element of an array or Span work.");

    public static readonly DiagnosticDescriptor BoxedValue = Syntax(
        "MW0028",
        "char or enum turned into an object",
        "'{0}' {1}",
        "In the game's Lua a char or an enum turned into an object (also System.Enum, ValueType, IComparable, IFormattable or IConvertible) is only its number (seen 2026-12-01): ToString gives 5 for Color.Green and 97 for 'a', a List<object> or object[] prints numbers, Equals(5) is true and a Dictionary<object, int> takes it for the number. So the rule rejects every such conversion of one, or of its nullable, in an assignment, an argument (params too), a return, an element, a cast, foreach (object x in colors), Cast<object>() and OfType<object>(), an array or list of them given as an IEnumerable or Array, Enum.GetValues(typeof(Color)) (use Enum.GetValues<Color>()), green.Equals(5), a.Equals(97) and green.CompareTo(5) (which .NET throws on), a char?'s ToString, and a list of enums or of nullable enums or chars given to string.Join or Concat (but Enum.GetValues<Color>() itself, which is joined by the names; a copy of it, a Select of it, and an array or list made in code are joined by the numbers, seen 2026-12-02). Given straight to string's Format, Concat and Join, StringBuilder's Append, AppendFormat, AppendJoin and Insert, or Console's Write and WriteLine, joined to a string with + or put in an interpolation hole, it is shown by its name (also when cast to object there, since the fork's 2.0.4-moonwell.33; not seen by the rule: a nullable one cast to object, or one cast to Enum or IComparable there, still shows its number, seen 2026-12-02), and so are an enum's own ToString, a Color? and a List<Color>; Equals and CompareTo with a value of the same type, HasFlag, and Enum.IsDefined(typeof(Color), value) and Enum.GetName(typeof(Color), value) match .NET too. Not seen: a generic method's T given an enum or a char, whose ToString and + give the number too. Enums of Moonwell.Objects are MW0010.");

    public static readonly DiagnosticDescriptor LuaMember = Syntax(
        "MW0030",
        "Library member the game's Lua does not have",
        "'{0}' {1}",
        "The Lua core behind CSharp.lua has no such type or member; the call fails when it runs, not when the map is built. The list, since the fork's CoreSystem 2.0.3-moonwell.9: Monitor, Lock, Thread, Task, async/await and pointers (the game has no threads); Guid, Random.Shared and LINQ Shuffle (random on each machine, so a desync); Exception.Source, Delegate.Target/Method and Enum/Nullable.GetUnderlyingType (reflection); FormattableString, string.Create and string.Normalize; .NET's static methods of int and float but Parse, TryParse and int's bit counts and rotations (int.Clamp, float.Lerp: use Math); and DateTime, DateTimeOffset and TimeSpan, which the core has but which count 64-bit ticks the game's 32-bit integers cannot hold (use RealTime).");

    public static readonly DiagnosticDescriptor EnumText = Syntax(
        "MW0032",
        "Enum shown as text",
        "{0}",
        "Enum.Parse(typeof(Color), text) gives an object, which in the game's Lua is the bare number. Enum.Parse<Color>, a [Flags] combination as text, the order of GetValues and GetNames, ToString(\"D\") and (\"X\"), and a constant cast joined to text work since the fork's 2.0.4-moonwell.15.");

    public static readonly DiagnosticDescriptor NotANumber = Syntax(
        "MW0042",
        "NaN or infinity, which the game's Lua does not have",
        "'{0}' {1}",
        "The game's own Lua has floats of its own (the 0.3 gate, 10-27): dividing makes no NaN and no infinity, and a product past the float's range gives 0 or nonsense. float.NaN and double.NaN, which CSharp.lua writes 0 / 0, are 1 there; 1 / 0 is 2^127 (1.7e38), and inf - inf and 0 * inf are 0. So float.IsNaN is never true, IsInfinity, IsPositiveInfinity, IsNegativeInfinity and IsFinite test for what never happens, and PositiveInfinity and NegativeInfinity turn into plain numbers in arithmetic. Mark no value with a bool or a float?, use float.MaxValue for no limit, and test what could go wrong before it does (a length of 0 before dividing by it).");

    public static readonly DiagnosticDescriptor WideChar = Syntax(
        "MW0061",
        "A char from 0x80 up",
        "'{0}' {1}",
        "The game's Lua holds text as bytes: a string's \"é\" is two bytes there, and text[i] is a byte, so a char read from a string and added to text again is right. A char written in C# as a letter from 0x80 up is one number. From 0x80 to 0xFF, made into text it is one byte that is no letter ('é'.ToString() is not \"é\"), and text.Split('é'), text.Contains('é'), text.IndexOf('é') and sb.Append('é') never find or write it (seen 2026-12-01; \"a\" + Accent with a const char Accent happened to be right). From 256 up it is made into text as its UTF-8 since the fork's CoreSystem 2.0.3-moonwell.14 ('→'.ToString() is \"→\"; before, the call stopped the script), and joined with +, in a hole or by string.Join since CoreSystem 2.0.3-moonwell.16. Either way a char read from text (text[i], foreach, Count(c => ...)) is a byte, so text[i] == 'é' never matches, and a switch on it never takes the case (seen 2026-12-02 for 0x100, 0x20AC, 0x2192 and 0x4E2D). So the rule rejects a char literal, a const char and any constant char expression ((char)233) from 0x80 up, also as a case label, and where a const char is used. A letter inside a string is right.");

    public static readonly DiagnosticDescriptor GenericText = Syntax(
        "MW0064",
        "An enum or char made into text through a generic type parameter",
        "'{0}' {1}",
        "In the game's Lua an enum or a char is only its number, and the compiler writes its name or letter only where the code names its type: string + green, $\"{green}\" and green.ToString() show Green. In a generic method or type the code has only the type parameter, so there they show the number (seen 2026-12-01: Show<T>(T v) => \"v=\" + v gives v=5 for Color.Green and v=97 for 'a', and with where T : Enum it stops the script). So the rule rejects an enum or a char (or its nullable) given to a type parameter of a generic method or type of the map's own whose code makes a value of that type parameter into text: an interpolation hole, + with a string, ToString(), or the value or a collection of them given to string's, StringBuilder's or Console's text methods. It looks where the method is called or the type is made or named for a static call. Not seen: a value the generic code gives on to another generic method of the map's own that makes it into text. .NET's own generic types (List<Color>, a LINQ Select) show the name.");

    public static readonly DiagnosticDescriptor BuilderInHole = Syntax(
        "MW0065",
        "An interpolated string that reads the StringBuilder it is appended to",
        "'{0}' {1}",
        "C# gives an interpolated string to StringBuilder's Append and AppendLine through a handler, which appends each literal and hole to the builder in turn, so a hole that reads the builder (sb.Length, sb.ToString()) sees what was appended before it. The game's Lua makes the whole string and then appends it, so the hole sees the builder as it was before the call (seen 2026-12-01: sb.Append($\"[{sb.Length}]{sb.Length}\") on \"ab\" gives ab[3]5 in .NET, ab[2]2 there). The rule rejects such a hole after other text of the string; a first hole that reads it is read before anything is appended in both. Insert, and an interpolated string given to a string, are made whole in both.");

    public static readonly DiagnosticDescriptor NumericForResize = Syntax(
        "MW0071",
        "A for loop that changes the size of the collection it is bounded by",
        "'{0}' changes the size of '{1}', which this for loop reads once before its first pass in the game, where .NET reads it on every pass; write a while loop that reads {1}.Count on each pass, or loop over a copy (a ToList() or ToArray() of it)",
        "CSharp.lua writes a C# for as a numeric Lua for when the condition is one comparison of the loop variable with the Count or Length of a collection that the loop does not assign, the loop variable is not changed in the body (i--, i = 3, a ref argument) and no lambda or local function in the body uses it. A numeric Lua for reads its bound once, before the first pass, so an Add, Insert or Enqueue in the body adds elements the loop never visits there (it does visit them on .NET), and a Remove, RemoveAt, RemoveAll, RemoveRange, Clear, Dequeue or Pop that is not matched by a change of the loop variable leaves the loop reading past the end of the collection. The rule reports a call of one of those methods in such a loop's body on the collection the bound reads (the same local, parameter, field or property, read the same way), and not one in a lambda or a local function, which may run later. It does not follow calls into other methods, so a method that changes the collection is not seen; and a call straight before a break, return or throw in its block is left alone, since the bound is not read again. A loop CSharp.lua keeps as a while, which reads the bound on every pass (a condition of more than one comparison, a bound that is a method call, the loop variable changed in the body or caught by a lambda, the collection assigned in the loop), is not reported. A while loop that reads the count on each pass is right on both, as is a loop over a copy.");

    /// <summary>The rules for syntax and library CSharp.lua or its Lua core cannot do.</summary>
    public static ImmutableArray<DiagnosticDescriptor> Syntaxes { get; } = ImmutableArray.Create(
        FormWrong, RefForm, BoxedValue, LuaMember, EnumText, NotANumber, WideChar, GenericText, BuilderInHole, NumericForResize);
}
