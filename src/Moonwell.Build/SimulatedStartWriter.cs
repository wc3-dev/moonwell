using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// Writes <c>SimulatedStart.g.cs</c>, which gives the map's assembly what the build worked out that a built map's start
    /// applies and a simulation cannot work out: the registrations of <c>ObjectRegistry</c> that name only ids and strings
    /// (the casting dummy's type, each spell's order, requirements and targets, the Channel abilities, the orders of
    /// <c>Order&lt;T&gt;</c>, what each type trains), the hero experience table, the constants of a kill's experience and the day's hours of the map's gameplay constants, and
    /// the pathing package's tables of unit types and building types as strings, which the simulation gives the package (the file
    /// cannot name it: a map may drop the package).
    /// Moonwell.Simulation runs it in its register step. The lines are the strings the registry and the map's Main hold,
    /// filtered, not worked out again. On .NET only (<c>#if !MOONWELL_LUA</c>): everything under <c>build</c> is also compiled to
    /// Lua, which has its own registry. The build writes it after its compile, for the next compile, so it names nothing that can
    /// go away between the two: no class of the map and nothing outside Moonwell's core assembly.
    /// </summary>
    public static class SimulatedStartWriter
    {
        /// <summary>The file's name in the generated folder.</summary>
        public const string FileName = "SimulatedStart.g.cs";

        private const string Types = "global::Moonwell.ObjectTypes.";
        private const string Runtime = "global::Moonwell.Runtime.";

        // The registry's registrations that name no class. WatchedBuff, ListsBuff (which throws until WatchedBuff ran) and BuffIcon name a class or need one.
        private static readonly string[] DataCalls = new[]
        {
            Types + "DummyType(",
            Types + "CastOrder(",
            Types + "Requires(",
            Types + "StandardTargets(",
            Types + "TargetsAllowed(",
            Types + "Channel(",
            Types + "AbilityOrder(",
            Types + "AbilityShape(",
            Types + "RegisterTrains(",
        };

        // The installs of the map's Main that give the pathing package its tables (PathingTypes.TypesInstall and BuildingTypes.Install): each a call with one string.
        private const string UnitTypesCall = "global::Moonwell.Paths.UnitTypes(";
        private const string BuildingsCall = "global::Moonwell.Paths.Buildings(";

        // The installs of the map's Main that give the constants of its gameplay.
        private static readonly string[] ConstantCalls = new[]
        {
            Runtime + "InstallHeroExperience(",
            Runtime + "InstallKillExperience(",
            Runtime + "InstallDay(",
        };

        /// <summary>
        /// Writes the file into the project's generated folder, or deletes the one an earlier build left when the map has no such line.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="installs">The statements of the map's Main that run before anything registers; those that install the experience table and the day are kept, and the tables of <c>Paths.UnitTypes</c> and <c>Paths.Buildings</c>, which are kept as strings.</param>
        /// <param name="registrations">The registry's registrations after its ids and makers; those that name no class are kept, in their order.</param>
        public static void Write(MapProject project, IEnumerable<string> installs, IEnumerable<string> registrations)
        {
            var constants = Filter(installs, ConstantCalls);
            var data = Filter(registrations, DataCalls);
            var unitTypes = TableOf(installs, UnitTypesCall);
            var buildings = TableOf(installs, BuildingsCall);
            if (constants.Count == 0 && data.Count == 0 && unitTypes == null && buildings == null)
            {
                Delete(project);
                return;
            }

            Directory.CreateDirectory(project.GeneratedFolder);
            GeneratedFile.Write(Path.Combine(project.GeneratedFolder, FileName), Text(constants, data, unitTypes, buildings));
        }

        /// <summary>Deletes the file an earlier build left.</summary>
        /// <param name="project">The map project.</param>
        public static void Delete(MapProject project)
        {
            var path = Path.Combine(project.GeneratedFolder, FileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        /// <summary>The text of the file.</summary>
        /// <param name="constants">The statements that install the map's constants, in order.</param>
        /// <param name="data">The registrations, in order.</param>
        /// <param name="unitTypes">The string literal (with its quotes) of the pathing package's unit types' table; null for none.</param>
        /// <param name="buildings">The string literal (with its quotes) of the pathing package's building types' table; null for none.</param>
        public static string Text(IReadOnlyList<string> constants, IReadOnlyList<string> data, string? unitTypes = null, string? buildings = null)
        {
            var text = new StringBuilder();
            text.Append("// Generated by Moonwell's build. Do not edit; every build writes it anew.\n");
            text.Append("#if !MOONWELL_LUA\n");
            text.Append("namespace Moonwell.Generated\n");
            text.Append("{\n");
            text.Append("    /// <summary>What the map's last build worked out that a simulation runs in its register step.</summary>\n");
            text.Append("    public static class SimulatedStart\n");
            text.Append("    {\n");
            Method(text, "The hero experience table, the constants of a kill's experience and the day's hours of the map's gameplay constants, which the game's start applies before anything registers.", SimulatedStartNames.Constants, constants);
            text.Append('\n');
            Method(text, "The registrations of the casting dummy, the spells' orders, requirements and targets, and what each type trains.", SimulatedStartNames.Register, data);
            if (unitTypes != null)
            {
                text.Append('\n');
                Table(text, "The unit types' collision sizes and movements the build read from the map's object data, as the pathing package takes them; the simulation gives them to it, which this file cannot name.", SimulatedStartNames.PathingUnitTypes, unitTypes);
            }

            if (buildings != null)
            {
                text.Append('\n');
                Table(text, "The building types' placement the build read from the map's object data, as the pathing package takes it; the simulation gives it to the package, which this file cannot name.", SimulatedStartNames.PathingBuildings, buildings);
            }

            text.Append("    }\n");
            text.Append("}\n");
            text.Append("#endif\n");
            return text.ToString();
        }

        private static void Method(StringBuilder text, string summary, string name, IReadOnlyList<string> lines)
        {
            text.Append("        /// <summary>").Append(summary).Append("</summary>\n");
            text.Append("        public static void ").Append(name).Append("()\n");
            text.Append("        {\n");
            foreach (var line in lines)
            {
                text.Append("            ").Append(line).Append('\n');
            }

            text.Append("        }\n");
        }

        private static void Table(StringBuilder text, string summary, string name, string literal)
        {
            text.Append("        /// <summary>").Append(summary).Append("</summary>\n");
            text.Append("        public static string ").Append(name).Append("()\n");
            text.Append("        {\n");
            text.Append("            return ").Append(literal).Append(";\n");
            text.Append("        }\n");
        }

        // The string literal an install of the map's Main gives a call, as the build wrote it: the text between the call and its closing parenthesis; null when no line calls it.
        private static string? TableOf(IEnumerable<string> installs, string call)
        {
            foreach (var line in installs)
            {
                if (line.StartsWith(call, StringComparison.Ordinal) && line.EndsWith(");", StringComparison.Ordinal))
                {
                    return line.Substring(call.Length, line.Length - call.Length - 2);
                }
            }

            return null;
        }

        private static List<string> Filter(IEnumerable<string> lines, string[] calls)
        {
            return lines.Where(line => calls.Any(call => line.StartsWith(call, StringComparison.Ordinal))).ToList();
        }
    }
}
