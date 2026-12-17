using System.Text.RegularExpressions;
using War3Net.Build.Script;

namespace Moonwell.Build
{
    // War3Net's file flags, not the Moonwell.MapFiles namespace the name would otherwise find first.
    using MapFiles = War3Net.Build.MapFiles;

    /// <summary>
    /// Finds what World Editor saved in the map that does not run: the game runs only the script the build makes from the C#,
    /// which replaces the one World Editor saved, so the GUI and custom-script triggers, the map's custom script and a function
    /// added to the saved script are left out without a word. The build says so in one warning.
    /// </summary>
    internal static class EditorTriggers
    {
        // How many triggers and functions the warning names before it says how many more.
        private const int Named = 3;

        // The functions World Editor writes into the script itself, JASS or Lua, beside a trigger's own (Trig_, InitTrig_) and the
        // placed things'. War3Net's script builder writes the same names.
        private static readonly Regex EditorFunction = new Regex(
            @"^(?:main|config|RunInitializationTriggers"
            + @"|Init(?:Globals|CustomPlayerSlots|CustomTeams|AllyPriorities|Sounds|RandomGroups|TechTree|Upgrades|CustomTriggers|GenericPlayerSlots)"
            + @"|Create(?:AllUnits|AllItems|AllDestructables|Cameras|Regions|NeutralHostile|NeutralHostileBuildings|NeutralPassive|NeutralPassiveBuildings|NeutralUnits|PlayerBuildings|PlayerUnits|BuildingsForPlayer\d+|UnitsForPlayer\d+)"
            + @"|Init(?:TechTree|Upgrades)_\w+|InitTrig_\w+|Trig_\w+|Unit\d+_DropItems|ItemTable\d+_DropItems)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        // A function at a line's start, in JASS or in Lua (a table's, LH.color, and a method, T:f, among them).
        private static readonly Regex JassFunction = new Regex(@"^[ \t]*(?:constant[ \t]+)?function[ \t]+(\w+)[ \t]+takes\b", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.CultureInvariant);

        private static readonly Regex LuaFunction = new Regex(@"^function[ \t]+([\w.:]+)[ \t]*\(", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.CultureInvariant);

        // What a melee map's untouched 'Melee Initialization' calls: the game's own melee setup, which Moonwell's map class sets with Melee.
        private const string MeleeEvent = "MapInitializationEvent";

        /// <summary>Warns when the World Editor map holds triggers, a custom script or script functions that do not run.</summary>
        /// <param name="project">The map project; one made by <c>moonwell import</c> runs its old script, so it gets no warning.</param>
        /// <param name="log">The build log.</param>
        public static void Warn(MapProject project, TextWriter log)
        {
            if (Message(project) is { } message)
            {
                log.WriteLine(message);
            }
        }

        /// <summary>Makes the warning for a project.</summary>
        /// <param name="project">The map project.</param>
        /// <returns>The warning, or null when nothing is left out or the files cannot be read.</returns>
        internal static string? Message(MapProject project)
        {
            if (OldMapImport.IsImported(project))
            {
                return null;
            }

            var triggers = new List<string>();
            var customScript = false;
            var codeFunctions = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                Read(project, triggers, out customScript, codeFunctions);
            }
            catch (Exception failure) when (failure is not OutOfMemoryException)
            {
                // A file War3Net cannot read must not stop a build that works without this note; the script's functions are still looked at.
                triggers.Clear();
                customScript = false;
            }

            var functions = new List<string>();
            foreach (var file in new[] { "war3map.lua", "war3map.j" })
            {
                var path = Path.Combine(project.MapFolder, file);
                if (!File.Exists(path))
                {
                    continue;
                }

                try
                {
                    var text = File.ReadAllText(path);
                    foreach (Match match in (file.EndsWith(".j", StringComparison.Ordinal) ? JassFunction : LuaFunction).Matches(text))
                    {
                        var name = match.Groups[1].Value;
                        if (!EditorFunction.IsMatch(name) && !codeFunctions.Contains(name) && !functions.Contains(name))
                        {
                            functions.Add(name);
                        }
                    }
                }
                catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                {
                    // Held by another program: the build reads this map's files soon enough to say so.
                }
            }

            if (triggers.Count == 0 && !customScript && functions.Count == 0)
            {
                return null;
            }

            var parts = new List<string>();
            if (triggers.Count > 0)
            {
                parts.Add($"{triggers.Count} {(triggers.Count == 1 ? "trigger" : "triggers")} ({List(triggers)})");
            }

            if (customScript)
            {
                parts.Add("the map's custom script");
            }

            if (functions.Count > 0)
            {
                parts.Add($"{(functions.Count == 1 ? "a function" : $"{functions.Count} functions")} of the saved script ({List(functions)})");
            }

            return $"warning: the World Editor map in {project.MapName} has {string.Join(", ", parts)} that will not run: the game runs the script the build makes from the C#, which replaces the one World Editor saved; "
                + "write them in C#, or make the project from the old map with moonwell import, which keeps its script as a library the map starts (the guide's page on old maps)";
        }

        private static string List(List<string> names)
        {
            var shown = string.Join(", ", names.Take(Named));
            return names.Count > Named ? $"{shown} and {names.Count - Named} more" : shown;
        }

        private static void Read(MapProject project, List<string> triggers, out bool customScript, HashSet<string> codeFunctions)
        {
            customScript = false;
            var map = War3Net.Build.Map.Open(project.MapFolder, MapFiles.Triggers | MapFiles.CustomTextTriggers);
            var texts = map.CustomTextTriggers?.CustomTextTriggers;
            if (map.CustomTextTriggers?.GlobalCustomScriptCode?.Code is { } global && HasCode(global))
            {
                customScript = true;
                Collect(global, codeFunctions);
            }

            var script = 0;
            foreach (var item in map.Triggers?.TriggerItems ?? new List<TriggerItem>())
            {
                if (item is not TriggerDefinition trigger)
                {
                    continue;
                }

                // A trigger written as text keeps its code in the .wct file, in the order the triggers come.
                string? code = null;
                if (trigger.IsCustomTextTrigger)
                {
                    code = texts != null && script < texts.Count ? texts[script].Code : null;
                    script++;
                }

                if (trigger.IsComment || !trigger.IsEnabled || IsEmpty(trigger, code) || IsUntouchedMelee(trigger))
                {
                    continue;
                }

                triggers.Add(trigger.Name);
                if (code != null)
                {
                    Collect(code, codeFunctions);
                }
            }
        }

        private static void Collect(string code, HashSet<string> names)
        {
            foreach (Match match in LuaFunction.Matches(code))
            {
                names.Add(match.Groups[1].Value);
            }

            foreach (Match match in JassFunction.Matches(code))
            {
                names.Add(match.Groups[1].Value);
            }
        }

        // Whether a script has more than comments: World Editor writes "--" for the custom script of a Lua map that has none.
        private static bool HasCode(string? code)
        {
            return code != null && code.Split('\n').Any(line => line.Trim() is { Length: > 0 } text && !text.StartsWith("--", StringComparison.Ordinal) && !text.StartsWith("//", StringComparison.Ordinal));
        }

        // A trigger with no action and no condition, or a text with nothing in it, does nothing when it runs.
        private static bool IsEmpty(TriggerDefinition trigger, string? code)
        {
            return trigger.IsCustomTextTrigger
                ? !HasCode(code)
                : !trigger.Functions.Any(function => function.IsEnabled && function.Type is TriggerFunctionType.Action or TriggerFunctionType.Condition);
        }

        // World Editor's 'Melee Initialization' as a new map has it: one map initialization event and the game's own Melee... actions (the name is in the editor's language, so the calls say it).
        private static bool IsUntouchedMelee(TriggerDefinition trigger)
        {
            return !trigger.IsCustomTextTrigger
                && trigger.Functions.Count > 0
                && trigger.Functions.All(function => function.Name == MeleeEvent || function.Name.StartsWith("Melee", StringComparison.Ordinal));
        }
    }
}
