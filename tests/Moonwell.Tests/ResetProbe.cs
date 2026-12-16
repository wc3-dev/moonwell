using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text;
using Moonwell.Testing;

namespace Moonwell.Tests;

/// <summary>
/// The reset check, which ResetTests runs in a fresh copy of Moonwell's assemblies, where every type here is that copy's.
///
/// It finds every static field of every Moonwell assembly but the tests' own that can hold state: not a const, and not a
/// static readonly of a type that cannot change (a number, a string, a delegate, a struct or sealed class of read-only such
/// fields). A static readonly collection or object counts, as what it holds can change. It resets twice and writes each field
/// down, then runs every case, each on a reset of its own as CaseTests runs them, and after each resets again and compares.
///
/// A field a reset fills with a new object each time passes when the reset replaced the case's object, as nothing the case
/// put in it is left. Any other field passes when it is as the fresh reset left it: a value by value, a collection by its
/// count and first 64 elements, an object by its fields two levels deep, and the same object when two resets kept one.
///
/// The reset is the one a case gets: FakeWorld.Install for the runtime, then for each package with an install of its own,
/// that install as its cases call it (PackageInstalls), as a case that uses a package installs it first and no other case
/// reads it. The fields of those packages are compared after their installs, every other field before them, so a package's
/// install cannot hide a field of the runtime's that Runtime.Reset misses.
/// </summary>
internal static class ResetProbe
{
    /// <summary>
    /// The fields kept across resets on purpose, each with why a value an earlier case left cannot change a later one. A field
    /// only a development build compiles is listed under <c>#if DEBUG</c>, so a release build checks the fields it has.
    /// </summary>
    internal static readonly Dictionary<string, string> Kept = new()
    {
        // Made on first use from what never changes.
        ["Moonwell.Game.random"] = "an unseeded Dice, made on first use: it draws from the world at each call and keeps nothing",
        ["Moonwell.TargetLists.words"] = "the object data's target words, made on first use from constants",
        ["Moonwell.StatSheet.bareReader"] = "a delegate to a static method, made on first use",
        ["Moonwell.StatSheet.noModifiers"] = "an empty array, made on first use and never written",
        ["Moonwell.Raycast.none"] = "the miss's RayHit, made on first use; a RayHit never changes",
        ["Moonwell.Engine.GroundRay.none"] = "the miss's TerrainHit, made on first use; a TerrainHit never changes",
        ["Moonwell.GameOrders.ids"] = "the game's order ids, read on first use from a constant table",
        ["Moonwell.GameOrders.names"] = "the game's order names, read on first use from a constant table",
        ["Moonwell.ObjectNumbers.standards"] = "Moonwell.Objects' standard unit classes by id, found by reflection on first use",
        ["Moonwell.ObjectNumbers.abilityStandards"] = "Moonwell.Objects' standard ability classes by id, found by reflection on first use",
        ["Moonwell.ObjectNumbers.itemStandards"] = "Moonwell.Objects' standard item classes by id, found by reflection on first use",
        ["Moonwell.Registry.standards"] = "Moonwell.Objects' standard classes and their makers, found by reflection on first use",
        ["Moonwell.Objects.Declared.standardPuts"] = "the puts each standard class's constructors make, counted on first use by making the class by itself; the same in every game",
        ["Moonwell.Unit.rangeHandles"] = "the list a units-in-range read reuses: emptied after each read, so it holds nothing a later read could see",
        ["Moonwell.Objects.FieldChecks.propertyFields"] = "the property fields of a class, read by reflection on first use; the same in every game",
#if DEBUG
        ["Moonwell.Engine.AreasView.instance"] = "the areas' debug view, made on first use; it has no fields",
#endif

        // Kept for the process on purpose.
        ["Moonwell.Stat.made"] = "a map's own stats are static fields, made once in a process; forgetting them would lose Stat.Named for them. A case's own stat stays too, until a stat of its name is made again. What a reset leaves on the stats it holds is checked by StatsLeftLinked",
#if DEBUG
        ["Moonwell.AI.BrainTools.facts"] = "facts are static fields, made once in a process; -fact finds them here",
#endif
        ["Moonwell.SaveCodecs.Plans"] = "what reflection found in an assembly, kept per assembly: the assembly cannot change while the process runs, so an old plan is never another's",
        ["Moonwell.SaveCodecs.AddMethod"] = "the reflection handle of one of its own methods, made with the type and never changed",
        ["Moonwell.MapGround.Known"] = "what a map's assembly holds (its ground, tiles and pathing), kept per assembly: the assembly cannot change while the process runs, so an old ground is never another's; a simulation only reads it, and writes go to its own overlay",
        ["Moonwell.AI.Minds.boardsMade"] = "never reused, so a value kept for an old blackboard is never another's",
#if DEBUG
        ["Moonwell.AI.BrainLog.run"] = "counts up at each log start, so a brain's lines are noted anew in a new run",
#endif
#if DEBUG
        ["Moonwell.DebugPanel.generation"] = "counts up at each reset, so a panel line of an earlier run sees it is stale",
#endif
#if DEBUG
        ["Moonwell.DebugSession.stepNumber"] = "counts up at each reset, so a step of an earlier run sees it is stale",
#endif
#if DEBUG
        ["Moonwell.Local.changeReported"] = "set back at the start of each outermost Local.For block, the only place it is read",
#endif
#if DEBUG
        ["Moonwell.Engine.InteractionsView.instance"] = "the interactions' debug view, made on first use: Draw empties its lists and sets LastDrawKept",
#endif

        // Written before every read, so an old value is never read.
        ["Moonwell.Engine.Guard.answer"] = "Accept writes it, and its caller reads it straight after",
        ["Moonwell.FramesSystem.windowWidth"] = "set to 0 whenever a screen root is made, before FitScreen reads it",
        ["Moonwell.FramesSystem.windowHeight"] = "set to 0 whenever a screen root is made, before FitScreen reads it",
        ["Moonwell.Engine.Pass.minX"] = "read again by Run before any use when boundsRead is false, which Pass.Reset sets",
        ["Moonwell.Engine.Pass.minY"] = "read again by Run before any use when boundsRead is false, which Pass.Reset sets",
        ["Moonwell.Engine.Pass.maxX"] = "read again by Run before any use when boundsRead is false, which Pass.Reset sets",
        ["Moonwell.Engine.Pass.maxY"] = "read again by Run before any use when boundsRead is false, which Pass.Reset sets",
        ["Moonwell.Engine.Flight.stepping"] = "set by Step before the shadows read it",
        ["Moonwell.Engine.Contacts.footed"] = "set to false with walkVX, walkVY and walkVZ at each walk, before they are read",
        ["Moonwell.Engine.Contacts.walkVX"] = "set at each walk before it is read",
        ["Moonwell.Engine.Contacts.walkVY"] = "set at each walk before it is read",
        ["Moonwell.Engine.Contacts.walkVZ"] = "set at each walk before it is read",
        ["Moonwell.Engine.Contacts.heldX"] = "scratch normals, made once, written before each read",
        ["Moonwell.Engine.Contacts.heldY"] = "scratch normals, made once, written before each read",
        ["Moonwell.Engine.Pushes.reacted"] = "set to false before each push's step, and read and cleared within it",
#if DEBUG
        ["Moonwell.DebugSession.lastX"] = "read only while clicked, which DebugSession.Reset clears, and written with it",
#endif
#if DEBUG
        ["Moonwell.DebugSession.lastY"] = "read only while clicked, which DebugSession.Reset clears, and written with it",
#endif
#if DEBUG
        ["Moonwell.Profiler.startedAt"] = "set when the profiler starts, before On lets anything read it",
#endif
        ["Moonwell.Engine.AreaTracker.current"] = "Current makes a new one when its game is not Game.Instance or its world not the installed one, and Existing gives none then",
#if !DEBUG
        // A development build's AISystem.Install makes it before the first reset, so a case's value is compared there.
        ["Moonwell.AI.Minds.current"] = "Current makes a new one when its game is not Game.Instance, and Now reads it only while its game is Game.Instance; a release build's install makes none, so a reset leaves the last case's",
#endif

        // Counters only cases read, each setting it to 0 before it counts.
        ["Moonwell.Engine.MouseReactions.Lookups"] = "a count for the cases, which set it to 0 before counting",
        ["Moonwell.Engine.GroundRay.Samples"] = "a count for the cases, which read how much it grew",
        ["Moonwell.Engine.Ground.reads"] = "a count for the cases, which set it to 0 before counting",
    };

    /// <summary>The types whose every field is kept, each with why.</summary>
    internal static readonly Dictionary<string, string> KeptTypes = new()
    {
        ["Moonwell.HookTable"] = "the reactions a base class declares, made on first use from the class itself, which never changes",
    };

    /// <summary>
    /// The types whose fields are forgotten when they are next used in a new game: each keeps the Game it was last used in, in
    /// a static field named game, and starts afresh when that is not Game.Instance, which every reset makes anew. Their
    /// fields are compared only while that game is the current one.
    /// </summary>
    internal static readonly Dictionary<string, string> ForgottenInANewGame = new()
    {
        ["Moonwell.Kit"] = "Theme gives Theme.PlayersRace when the theme was set in another game",
        ["Moonwell.KitTicks"] = "Join starts afresh in a new game; Step runs only on the old game's timer",
        ["Moonwell.WindowGroups"] = "Join and Opened start afresh in a new game, and Escaped is heard from the new game's own Drags",
        ["Moonwell.StatWatch"] = "Join starts afresh in a new game, and the old component is on the old game",
        ["Moonwell.AI.Control"] = "every use calls Fresh first",
        ["Moonwell.AI.Site"] = "Open starts afresh in a new game, and Constructed ignores an old game's",
    };

    /// <summary>The packages with an install of their own, and the install their cases call; run in this order after FakeWorld.Install.</summary>
    private static readonly (Assembly Package, Action<FakeWorld> Install)[] PackageInstalls =
    {
        (typeof(Interactions).Assembly, world => Interactions.Install(new FakeInteractionWorld())),
        (typeof(Physics).Assembly, world => Physics.Install(new FakePhysicsWorld())),
        (typeof(Terrain).Assembly, world => Terrain.Install(new FakeTerrainWorld(), 2, 2, 0f, 0f, FlatTile())),
        (typeof(Paths).Assembly, world =>
        {
            var terrain = new FakeTerrainWorld();
            Terrain.Install(terrain, 2, 2, 0f, 0f, FlatTile());
            Paths.Install(new FakePathingWorld(terrain));
        }),
        (typeof(AreaSystem).Assembly, world => AreaSystem.Install(new FakeAreaWorld(), new string[0], new float[0])),
        (typeof(InputSystem).Assembly, world =>
        {
            InputSystem.Install(new FakeInputWorld(), true, true, new string[0], new float[0]);
            InputSystem.InstallKeyboard(new FakeKeyWorld());
        }),
        (typeof(FramesSystem).Assembly, world => FrameCases.Installed()),
        (typeof(DamageSystem).Assembly, world => DamageSystem.Install(new FakeDamageWorld(world))),
        (typeof(StatsSystem).Assembly, world => StatsSystem.Install()),
        (typeof(AISystem).Assembly, world => AISystem.Install()),
    };

    /// <summary>The public static properties of Stat and Theme of their own type, made on first use and then never replaced: each is read before the fields are written down, so what a case changes in them is compared.</summary>
    private static readonly PropertyInfo[] madeOnFirstUse = new[] { typeof(Stat), typeof(Theme) }
        .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Static).Where(property => property.PropertyType == type))
        .ToArray();

    /// <summary>The fresh reset's shots while the cases run, which a shot of an unchanged collection is taken from; null before.</summary>
    private static Dictionary<FieldInfo, Shot>? freshShots;

    /// <summary>The version field of each framework collection type, which every change counts up; null for a type without one.</summary>
    private static readonly Dictionary<Type, FieldInfo?> versions = new();

    private const string WhatToDo =
        "Reset it where its state is reset: Runtime.Reset, or the package's own install or reset, or FakeWorld.Install for what only tests and simulations change. "
        + "When a value an earlier case left cannot change a later one, add it to ResetProbe.Kept with why.";

    /// <summary>The fields outside the packages with an install of their own; set by StateFields.</summary>
    private static List<FieldInfo> runtimeFields = new();

    /// <summary>Runs every case and gives each field a reset leaves changed, and notes on how many fields the cases changed.</summary>
    internal static (string[] Findings, string Notes) Check()
    {
        return Run(Cases.All(), Kept);
    }

    /// <summary>The check's own check: a case that changes a field no reset puts back, here Minds.boardsMade taken off the kept list, has that field named.</summary>
    internal static (string[] Findings, string Notes) CheckPlanted()
    {
        var kept = new Dictionary<string, string>(Kept);
        kept.Remove("Moonwell.AI.Minds.boardsMade");
        return Run(new List<Case> { new Case { Name = "planted", Run = world => Moonwell.AI.Minds.NextBoard() } }, kept);
    }

    /// <summary>The stats check's own check: a stat linked to another, with no reset after, has both named.</summary>
    internal static (string[] Findings, string Notes) CheckPlantedStat()
    {
        FakeWorld.Install();
        var source = new Stat("Planted source");
        new Stat("Planted reader").From(source, 1.0f);
        return (StatsLeftLinked("a link with no reset after it", new HashSet<string>()).ToArray(), string.Empty);
    }

    /// <summary>
    /// What a reset left on the stats made so far: a map's own stat sits in a static field of the map's, which no reset makes
    /// again and this check cannot see, so each stat is reached through Stat.made, which keeps every one by name. After a reset
    /// a stat holds no object but its name (no link, reader or base), as a start that links it again would otherwise link it
    /// twice. Each stat and field is named once, in seen.
    /// </summary>
    private static IEnumerable<string> StatsLeftLinked(string after, HashSet<string> seen)
    {
        var made = (IDictionary?)typeof(Stat).GetField("made", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null);
        if (made == null)
        {
            yield break;
        }

        var held = typeof(Stat).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(field => !field.FieldType.IsValueType && field.FieldType != typeof(string))
            .ToArray();
        foreach (Stat stat in made.Values)
        {
            foreach (var field in held)
            {
                var value = field.GetValue(stat);
                if (value != null && seen.Add(stat.Name + "." + field.Name))
                {
                    var text = new StringBuilder();
                    Describe(text, value, 1);
                    yield return "The stat \"" + stat.Name + "\" keeps its " + field.Name + " after " + after + ": " + text
                        + ". A stat is kept across resets (a map holds it in a static field), so a reset must put it back as made: Stat.PutBackAsMade.";
                }
            }
        }
    }

    /// <summary>Runs the cases, each on a reset, and compares every field not kept after each one's reset with a fresh reset.</summary>
    private static (string[] Findings, string Notes) Run(List<Case> cases, Dictionary<string, string> kept)
    {
        var watch = Stopwatch.StartNew();
        var fields = StateFields(kept, out var findings);
        var first = ResetAndShoot(fields);
        var fresh = ResetAndShoot(fields);
        var replaced = new HashSet<FieldInfo>();
        var left = new HashSet<FieldInfo>();
        foreach (var field in fields)
        {
            if (first[field].Text != fresh[field].Text)
            {
                findings.Add(Name(field) + " changes at every reset (" + first[field].Text + ", then " + fresh[field].Text + "). " + WhatToDo);
            }
            else if (first[field].Object != null && !ReferenceEquals(first[field].Object, fresh[field].Object))
            {
                replaced.Add(field);
            }
            else
            {
                fresh[field] = fresh[field] with { KeepsObject = fresh[field].Object != null };
            }
        }

        freshShots = fresh;
        var linkedStats = new HashSet<string>();
        var dirtied = new HashSet<FieldInfo>();
        var failed = new List<string>();
        foreach (var testCase in cases)
        {
            try
            {
                testCase.Run(FakeWorld.Install());
            }
            catch (Exception error)
            {
                failed.Add(testCase.Name + ": " + error.Message);
            }

            var before = new Dictionary<FieldInfo, object?>();
            foreach (var field in fields)
            {
                if (replaced.Contains(field))
                {
                    before[field] = field.GetValue(null);
                }

                if (!dirtied.Contains(field) && !fresh[field].SameAs(Shot.Of(field)))
                {
                    dirtied.Add(field);
                }
            }

            var after = Reset(field => !left.Contains(field) && !replaced.Contains(field) && !IsForgotten(field));
            findings.AddRange(StatsLeftLinked("the reset after the case " + testCase.Name, linkedStats));
            foreach (var field in fields)
            {
                if (left.Contains(field) || IsForgotten(field))
                {
                    continue;
                }

                if (replaced.Contains(field))
                {
                    // Only whether the reset replaced it; a field outside the packages is read after their installs here, which never set one of those.
                    if (ReferenceEquals(field.GetValue(null), before[field]))
                    {
                        left.Add(field);
                        findings.Add(Name(field) + " is not replaced by the reset after the case " + testCase.Name + ", though every reset before made it anew.\n  left: " + Shot.Of(field).Text + "\n" + WhatToDo);
                    }

                    continue;
                }

                var now = after.TryGetValue(field, out var shot) ? shot : Shot.Of(field);
                if (!fresh[field].SameAs(now))
                {
                    left.Add(field);
                    findings.Add(Name(field) + " is not back to its reset state after the case " + testCase.Name + ".\n  after a reset: " + fresh[field].Text + "\n  left:          " + now.Text + "\n" + WhatToDo);
                }
            }
        }

        freshShots = null;

        if (failed.Count > 0)
        {
            findings.Add("Cases failed here, each run on the reset after the one before it (an earlier case's leftovers?):\n  " + string.Join("\n  ", failed));
        }

        var notes = new StringBuilder();
        notes.Append(fields.Count).Append(" fields with state (").Append(replaced.Count).Append(" replaced by each reset), ")
            .Append(dirtied.Count).Append(" of them changed by the ").Append(cases.Count).Append(" cases; ")
            .Append(watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)).Append(" s.\nNo case changed:\n  ")
            .Append(string.Join("\n  ", fields.Where(field => !dirtied.Contains(field)).Select(Name).OrderBy(name => name, StringComparer.Ordinal)));
        return (findings.ToArray(), notes.ToString());
    }

    /// <summary>Resets, and writes down every field: those outside the packages with an install before those run, the rest after.</summary>
    private static Dictionary<FieldInfo, Shot> ResetAndShoot(List<FieldInfo> fields)
    {
        var shots = Reset(field => true);
        foreach (var field in fields)
        {
            if (!shots.ContainsKey(field))
            {
                shots[field] = Shot.Of(field);
            }
        }

        return shots;
    }

    /// <summary>Resets as before a case, FakeWorld.Install then each package's install, and gives the wanted fields outside those packages as they were before the installs ran.</summary>
    private static Dictionary<FieldInfo, Shot> Reset(Func<FieldInfo, bool> wanted)
    {
        var world = FakeWorld.Install();
        foreach (var property in madeOnFirstUse)
        {
            property.GetValue(null);
        }

        foreach (DamageKind kind in Enum.GetValues(typeof(DamageKind)))
        {
            Stat.Resistance(kind);
        }

        var shots = new Dictionary<FieldInfo, Shot>();
        foreach (var field in runtimeFields)
        {
            if (wanted(field))
            {
                shots[field] = Shot.Of(field);
            }
        }

        foreach (var (_, install) in PackageInstalls)
        {
            install(world);
        }

        return shots;
    }

    /// <summary>Every field with state but those kept, with a finding for each entry of the lists that names nothing.</summary>
    private static List<FieldInfo> StateFields(Dictionary<string, string> kept, out List<string> findings)
    {
        findings = new List<string>();
        var types = Scanned().SelectMany(assembly => assembly.GetTypes()).ToList();
        var all = types.SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).ToList();
        var fields = new List<FieldInfo>();
        foreach (var field in all)
        {
            var type = field.DeclaringType!;

            // A type the compiler made holds a lambda's cached delegate, made once from what never changes.
            if (field.IsLiteral || type.IsDefined(typeof(CompilerGeneratedAttribute), false) || (field.IsInitOnly && CannotChange(field.FieldType)))
            {
                continue;
            }

            if (kept.ContainsKey(Name(field)) || KeptTypes.ContainsKey(field.FieldType.FullName!))
            {
                continue;
            }

            if (type.ContainsGenericParameters)
            {
                findings.Add(Name(field) + " is a static field of a generic type, which this check cannot read: keep the state in a type that is not generic.");
                continue;
            }

            fields.Add(field);
        }

        var names = all.Select(Name).ToHashSet();
        findings.AddRange(kept.Keys.Where(name => !names.Contains(name)).Select(name => name + " is on ResetProbe.Kept but is no static field: take it off."));
        var typeNames = types.Select(type => type.FullName).ToHashSet();
        findings.AddRange(KeptTypes.Keys.Concat(ForgottenInANewGame.Keys).Where(name => !typeNames.Contains(name)).Select(name => name + " is on a list of ResetProbe but is no type: take it off."));
        var packages = PackageInstalls.Select(entry => entry.Package).ToHashSet();
        runtimeFields = fields.Where(field => !packages.Contains(field.DeclaringType!.Assembly)).ToList();
        return fields;
    }

    /// <summary>The assemblies checked: every Moonwell assembly beside this one, but the tests' own.</summary>
    private static List<Assembly> Scanned()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(ResetProbe).Assembly)!;
        return Directory.GetFiles(Path.GetDirectoryName(typeof(ResetProbe).Assembly.Location)!, "Moonwell*.dll")
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Where(name => name != "Moonwell.Tests" && name != "Moonwell.Testing")
            .Select(name => context.LoadFromAssemblyName(new AssemblyName(name)))
            .ToList();
    }

    /// <summary>Whether the field's type is forgotten in a new game and its game is not the current one.</summary>
    private static bool IsForgotten(FieldInfo field)
    {
        var type = field.DeclaringType!;
        if (!ForgottenInANewGame.ContainsKey(type.FullName!))
        {
            return false;
        }

        var game = type.GetField("game", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new InvalidOperationException(type.FullName + " is on ResetProbe.ForgottenInANewGame but has no static field game.");
        return !ReferenceEquals(game.GetValue(null), Game.Instance);
    }

    /// <summary>Whether a value of the type can never change once made: a number, an enum, a string, a type, a delegate, or a struct or sealed class of read-only fields of such.</summary>
    private static bool CannotChange(Type type)
    {
        return CannotChange(type, new HashSet<Type>());
    }

    private static bool CannotChange(Type type, HashSet<Type> seen)
    {
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) || typeof(Delegate).IsAssignableFrom(type) || typeof(Type).IsAssignableFrom(type))
        {
            return true;
        }

        if (type.IsArray || type.IsInterface || type.IsPointer || type == typeof(object) || (!type.IsValueType && !type.IsSealed))
        {
            return false;
        }

        // A type met again is being checked further up, which sees all it holds.
        return !seen.Add(type) || type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).All(field => field.IsInitOnly && CannotChange(field.FieldType, seen));
    }

    private static string Name(FieldInfo field)
    {
        return field.DeclaringType!.FullName + "." + field.Name;
    }

    private static string FlatTile()
    {
        var flat = GridText.Corner(0f, 2);
        return GridText.Tile(flat, flat, flat, flat);
    }

    /// <summary>A field's value written down: as text, and the object itself when it is one (not a string or a struct).</summary>
    private readonly record struct Shot(string Text, object? Object)
    {
        /// <summary>Whether the object must stay the same one: two resets in a row kept it.</summary>
        public bool KeepsObject { get; init; }

        /// <summary>The collection's count of changes when it is a framework collection; -1 otherwise.</summary>
        public int Version { get; init; } = -1;

        public static Shot Of(FieldInfo field)
        {
            var value = field.GetValue(null);
            var version = VersionOf(value);

            // The fresh reset's own collection, changed by nothing since: the same elements, so the same text, without writing it again.
            if (freshShots != null && freshShots.TryGetValue(field, out var fresh) && fresh.KeepsObject && version >= 0 && fresh.Version == version && ReferenceEquals(value, fresh.Object))
            {
                return fresh;
            }

            var text = new StringBuilder();
            Describe(text, value, 2);
            return new Shot(text.ToString(), value == null || value is string || value.GetType().IsValueType ? null : value) { Version = version };
        }

        private static int VersionOf(object? value)
        {
            if (value == null)
            {
                return -1;
            }

            var type = value.GetType();
            if (!versions.TryGetValue(type, out var version))
            {
                version = type.Namespace == "System.Collections.Generic" ? type.GetField("_version", BindingFlags.Instance | BindingFlags.NonPublic) : null;
                versions[type] = version != null && version.FieldType == typeof(int) ? version : null;
            }

            return version != null ? (int)version.GetValue(value)! : -1;
        }

        /// <summary>Whether another shot agrees with this one, the fresh reset's: as text, and as the same object when this one keeps it.</summary>
        public bool SameAs(Shot other)
        {
            return Text == other.Text && (!KeepsObject || ReferenceEquals(Object, other.Object));
        }
    }

    private static void Describe(StringBuilder text, object? value, int depth)
    {
        if (value == null)
        {
            text.Append("null");
            return;
        }

        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum || value is decimal)
        {
            text.Append(value is IFormattable number ? number.ToString(value is float || value is double ? "R" : null, CultureInfo.InvariantCulture) : value.ToString());
            return;
        }

        if (value is string || value is Type)
        {
            text.Append(value);
            return;
        }

        if (value is Delegate method)
        {
            text.Append("delegate ").Append(method.Method.DeclaringType?.Name).Append('.').Append(method.Method.Name);
            if (method.Target != null)
            {
                text.Append(" on ").Append(method.Target.GetType().Name);
            }

            var count = method.GetInvocationList().Length;
            if (count > 1)
            {
                text.Append(" and ").Append(count - 1).Append(" more");
            }

            return;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>))
        {
            text.Append('[');
            Describe(text, type.GetProperty("Key")!.GetValue(value), 0);
            text.Append("]=");
            Describe(text, type.GetProperty("Value")!.GetValue(value), 0);
            return;
        }

        var size = Count(value);
        if (size >= 0)
        {
            text.Append(type.Name).Append('#').Append(size).Append('(');
            var shown = 0;
            foreach (var element in (IEnumerable)value)
            {
                if (shown == 64)
                {
                    text.Append(", ...");
                    break;
                }

                if (shown > 0)
                {
                    text.Append(", ");
                }

                Describe(text, element, 0);
                shown++;
            }

            text.Append(')');
            return;
        }

        text.Append(type.Name);
        if (depth <= 0)
        {
            return;
        }

        text.Append('{');
        var first = true;
        for (var level = type; level != null && level != typeof(object); level = level.BaseType)
        {
            foreach (var field in level.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!first)
                {
                    text.Append(", ");
                }

                first = false;
                text.Append(field.Name).Append('=');
                Describe(text, field.GetValue(value), depth - 1);
            }
        }

        text.Append('}');
    }

    /// <summary>The number of elements of an array or a framework collection, or -1 for anything else, whose fields are shown instead.</summary>
    private static int Count(object value)
    {
        if (value is ICollection collection)
        {
            return collection.Count;
        }

        var type = value.GetType();
        if (type.Namespace != null && type.Namespace.StartsWith("System.Collections", StringComparison.Ordinal) && value is IEnumerable)
        {
            var count = type.GetProperty("Count");
            if (count != null && count.PropertyType == typeof(int))
            {
                return (int)count.GetValue(value)!;
            }
        }

        return -1;
    }
}
