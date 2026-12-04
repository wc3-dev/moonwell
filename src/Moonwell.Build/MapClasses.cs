using System.Diagnostics;
using System.Reflection;

namespace Moonwell.Build
{
    // What the readers of a built map assembly share: how a class is named, and how a failing constructor is reported.
    internal static class MapClasses
    {
        // Moonwell.Objects is loaded in the map's load context, so its types are known by name.
        private const string FieldRuleExceptionName = "Moonwell.Objects.FieldRuleException";

        public static string Describe(Type type)
        {
            return type.FullName!.Replace('+', '.');
        }

        // Thrown by Moonwell's runtime on .NET when code reaches for the game while there is none (Runtime.World, Game.Instance).
        private const string NoGameExceptionName = "Moonwell.NoGameException";

        /// <summary>The build's error for a class whose construction threw.</summary>
        /// <param name="inner">What the constructor threw.</param>
        /// <param name="name">The class constructed.</param>
        /// <param name="project">The map project; lines in messages are relative to its folder.</param>
        /// <param name="kind">The class's kind as <see cref="Declarations"/> names it (unit, hero, ability, ...), "map" for the map class, or null when not known: it says where game work goes.</param>
        public static BuildException ConstructionError(Exception inner, string name, MapProject project, string? kind = null)
        {
            // A static field or a static constructor that throws surfaces as the type initializer's failure.
            while (inner is TypeInitializationException { InnerException: not null })
            {
                inner = inner.InnerException!;
            }

            var frame = FirstFrameInProject(new StackTrace(inner, true), project);
            if (inner.GetType().FullName == FieldRuleExceptionName)
            {
                // A value its field does not allow: the message names the class and the property. A formula of levels is
                // checked after the constructor, so its line is where the formula was put.
                var putAt = (StackTrace?)inner.GetType().GetProperty("PutAt")!.GetValue(inner);
                frame ??= putAt == null ? null : FirstFrameInProject(putAt, project);
                return new BuildException((frame == null ? string.Empty : LineOf(frame, project) + ": ") + RuleMessage(inner, frame));
            }

            var place = frame == null ? null : LineOf(frame, project);
            var prefix = place == null ? string.Empty : place + ": ";
            if (inner.GetType().FullName == NoGameExceptionName)
            {
                return new BuildException($"{prefix}{name} calls the game while it is declared: {CalledFromProject(inner, project) ?? What(inner)} needs the game, which is not there while the build reads the class; {WorkGoes(kind, frame)}");
            }

            if (inner is BadImageFormatException || IsLiveMemberWithoutGame(inner))
            {
                return new BuildException($"{prefix}{name} calls the game while it is declared; game work starts from a reaction or the game's start");
            }

            return new BuildException($"{prefix}{name}'s constructor threw: {inner.Message}");
        }

        // A unit's, hero's or item's live value or action (Mana = 300, which MW0012 rejects) reaches for the game, which is not
        // there while the class is declared: a NullReferenceException thrown in Moonwell's Unit, Hero or Item itself.
        private static bool IsLiveMemberWithoutGame(Exception inner)
        {
            if (inner is not NullReferenceException)
            {
                return false;
            }

            var thrownIn = new StackTrace(inner, false).GetFrame(0)?.GetMethod()?.DeclaringType?.FullName;
            return thrownIn == "Moonwell.Unit" || thrownIn == "Moonwell.Hero" || thrownIn == "Moonwell.Item";
        }

        // What a NoGameException says was reached for (the game's world, Game.Instance), read across the load context.
        private static string What(Exception inner)
        {
            return (string?)inner.GetType().GetProperty("What")?.GetValue(inner) ?? "it";
        }

        // The member the map's own code called that reached for the game: the frame just inside its first frame in the project,
        // as Game.Print, Player.Gold or Scope.After. Null when the call is the map's own frame (it read Game.Instance itself, or
        // the member was inlined into it), when What names it.
        private static string? CalledFromProject(Exception inner, MapProject project)
        {
            var frames = new StackTrace(inner, true).GetFrames();
            var root = project.Folder + Path.DirectorySeparatorChar;
            for (var i = 1; i < frames.Length; i++)
            {
                var file = frames[i].GetFileName();
                if (file != null && file.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    var method = frames[i - 1].GetMethod();
                    var type = method?.DeclaringType;
                    if (method == null || type == null || type.FullName == "Moonwell.Runtime")
                    {
                        return null;
                    }

                    var member = method.Name.StartsWith("get_", StringComparison.Ordinal) || method.Name.StartsWith("set_", StringComparison.Ordinal)
                        ? method.Name.Substring(4)
                        : method.Name == ".ctor" ? "new" : method.Name;
                    var typeName = type.Name.Split('`')[0];
                    return member == "new" ? "new " + typeName : typeName + "." + member;
                }
            }

            return null;
        }

        // Where the game work of a class goes: a component's own hook when the call is in a component's code, else the kind's.
        // A buff is a component too, so a class of one of the kinds takes its kind's.
        private static string WorkGoes(string? kind, StackFrame? frame)
        {
            var declaring = frame?.GetMethod()?.DeclaringType;
            for (var type = declaring != null && Declarations.KindBaseOf(declaring) == null ? declaring : null; type != null; type = type.BaseType)
            {
                switch (type.FullName)
                {
                    case "Moonwell.GameComponent":
                        return "a game component's game work goes in its OnGameStart";
                    case "Moonwell.Component":
                        return "a component's game work goes in its OnAdded";
                }
            }

            return kind switch
            {
                "unit" => "a unit's game work goes in its class's OnCreated, which runs for each unit in the game",
                "hero" => "a hero's game work goes in its class's OnCreated, which runs for each hero in the game",
                "item" => "an item's game work goes in its class's OnCreated, which runs for each item in the game",
                "destructable" => "a destructable's game work goes in its class's OnCreated, which runs for each destructable in the game",
                "ability" => "an ability's game work goes in its class's OnLearned, or a reaction such as OnCast",
                "upgrade" => "an upgrade's game work goes in its class's OnResearched",
                "buff" => "a buff's game work goes in its class's OnApply",
                "doodad" => "a doodad's class runs nothing in the game: do the work in a game component's OnGameStart",
                "map" => "the map's game work goes in a game component's OnGameStart",
                _ => "game work starts from a reaction or the game's start",
            };
        }

        internal static string? FirstLineInProject(StackTrace trace, MapProject project)
        {
            var frame = FirstFrameInProject(trace, project);
            return frame == null ? null : LineOf(frame, project);
        }

        private static StackFrame? FirstFrameInProject(StackTrace trace, MapProject project)
        {
            var root = project.Folder + Path.DirectorySeparatorChar;
            foreach (var frame in trace.GetFrames())
            {
                var file = frame.GetFileName();
                if (file != null && file.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    return frame;
                }
            }

            return null;
        }

        // The error format names the file with '/' on every system: Heroes/Arthas.cs:12.
        private static string LineOf(StackFrame frame, MapProject project)
        {
            return $"{Path.GetRelativePath(project.Folder, frame.GetFileName()!).Replace('\\', '/')}:{frame.GetFileLineNumber()}";
        }

        // A rule's message names the class whose object was made (Drillmaster.MaxLife); when its line is in a declared class's
        // own code, such as the constructor of the base it inherits (Sentry), it names that class instead, as the line does.
        private static string RuleMessage(Exception rule, StackFrame? frame)
        {
            var property = (string)rule.GetType().GetProperty("Property")!.GetValue(rule)!;
            var type = frame?.GetMethod()?.DeclaringType;
            while (type is { IsNested: true } && type.Name.StartsWith('<'))
            {
                // A class the compiler made for a lambda or an iterator, inside the class whose code it is.
                type = type.DeclaringType;
            }

            if (type == null || Declarations.KindBaseOf(type) == null || !rule.Message.StartsWith(property, StringComparison.Ordinal))
            {
                return rule.Message;
            }

            var name = type.Name;
            for (var outer = type.DeclaringType; outer != null; outer = outer.DeclaringType)
            {
                name = outer.Name + "." + name;
            }

            return name + property.Substring(property.LastIndexOf('.')) + rule.Message.Substring(property.Length);
        }
    }
}
