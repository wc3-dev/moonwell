using System.Text;

namespace Moonwell.Build
{
    /// <summary>Writes the C# file that registers the map's object classes with their object ids when the runtime starts.</summary>
    public static class RegistryWriter
    {
        private const string CarrierSuffix = "#carrier";
        private const string Types = "global::Moonwell.ObjectTypes";

        /// <summary>The most registrations in one of <c>Register()</c>'s parts.</summary>
        public const int PartSize = 50;

        /// <summary>
        /// Writes <c>ObjectRegistry.g.cs</c> into the project's generated folder: <c>Moonwell.Generated.ObjectRegistry.Register()</c>
        /// gives each used class that has an object its id (a declared class its own, a standard class its standard id), then
        /// registers how units, items, destructables, abilities and upgrades of each are made, and each declared buff's display. A
        /// <c>[Replaces]</c> class is made at the standard id instead of the standard class, which keeps the id only.
        /// </summary>
        /// <param name="project">The map project.</param>
        /// <param name="used">The used classes.</param>
        /// <param name="declared">The declared objects.</param>
        /// <param name="ids">The object id of each declared class, and of each buff's carrier as <c>&lt;class&gt;#carrier</c>.</param>
        /// <returns>The path of the written file.</returns>
        /// <param name="watch">The registrations written after the rest: the buffs the runtime watches for (<see cref="BuffWatch"/>) and the dummy's casts (<see cref="DummyType"/>); none when null.</param>
        /// <exception cref="BuildException">A declared class or a buff's carrier has no id.</exception>
        public static string Write(MapProject project, IReadOnlyList<UsedClass> used, IReadOnlyList<DeclaredObject> declared, IReadOnlyDictionary<string, string> ids, IReadOnlyList<string>? watch = null)
        {
            var objects = declared.ToDictionary(one => one.ClassName, StringComparer.Ordinal);
            var replaced = new HashSet<string>(StringComparer.Ordinal);
            foreach (var one in used)
            {
                if (objects.TryGetValue(one.FullName, out var replacing) && replacing.Replaces)
                {
                    replaced.Add(one.BaseFullName);
                }
            }

            // The ids come first: a constructor that a registration below runs may ask for the id of any class.
            var idLines = new List<string>();
            var makerLines = new List<string>();
            foreach (var one in used.OrderBy(one => one.FullName, StringComparer.Ordinal))
            {
                string id;
                if (objects.ContainsKey(one.FullName))
                {
                    id = IdOf(ids, one.FullName);
                }
                else if (one.StandardId != null)
                {
                    id = one.StandardId;
                }
                else
                {
                    continue;
                }

                var type = "global::" + one.FullName;
                idLines.Add($"{Types}.Id<{type}>({FourCC(id)});");
                var maker = MakerOf(one.Kind);
                if (maker != null && !replaced.Contains(one.FullName))
                {
                    makerLines.Add($"{Types}.{maker}<{type}>({FourCC(id)}, () => new {type}());");
                }

                if (one.Pooled)
                {
                    if (one.Kind != "unit")
                    {
                        throw new BuildException(one.FullName + " is [Pooled], which is for unit classes; a hero, an item or another kind is never kept (decision 220)");
                    }

                    makerLines.Add($"{Types}.Pooled({FourCC(id)});");
                }

                if (one.Kind == "buff" && objects.ContainsKey(one.FullName) && ids.ContainsKey(one.FullName + CarrierSuffix))
                {
                    makerLines.Add($"{Types}.BuffDisplay<{type}>({FourCC(id)}, {FourCC(IdOf(ids, one.FullName + CarrierSuffix))});");
                }
            }

            Directory.CreateDirectory(project.GeneratedFolder);
            var path = Path.Combine(project.GeneratedFolder, "ObjectRegistry.g.cs");
            GeneratedFile.Write(path, Text(idLines.Concat(makerLines).Concat(watch ?? Array.Empty<string>()).ToList()));
            return path;
        }

        /// <summary>
        /// The text of <c>ObjectRegistry.g.cs</c> for the registrations in their order: <c>Register()</c> calls <c>Part0()</c>,
        /// <c>Part1()</c> and on, each with at most <see cref="PartSize"/> of them. CSharp.lua's time on a method grows with the
        /// square of its length, and a map with thousands of object classes in one method waited minutes for it (J271).
        /// </summary>
        /// <param name="lines">The registrations, one statement each.</param>
        /// <returns>The file's text.</returns>
        public static string Text(IReadOnlyList<string> lines)
        {
            var parts = (lines.Count + PartSize - 1) / PartSize;
            var text = new StringBuilder();
            text.Append("// Generated by Moonwell's build. Do not edit; every build writes it anew.\n");
            text.Append("namespace Moonwell.Generated\n");
            text.Append("{\n");
            text.Append("    /// <summary>Registers the object classes the map uses with their object ids.</summary>\n");
            text.Append("    public static class ObjectRegistry\n");
            text.Append("    {\n");
            text.Append("        /// <summary>Runs first when the runtime starts, before the map's components are added.</summary>\n");
            text.Append("        public static void Register()\n");
            text.Append("        {\n");
            for (var part = 0; part < parts; part++)
            {
                text.Append("            Part").Append(part).Append("();\n");
            }

            text.Append("        }\n");
            for (var part = 0; part < parts; part++)
            {
                text.Append('\n');
                text.Append("        private static void Part").Append(part).Append("()\n");
                text.Append("        {\n");
                foreach (var line in lines.Skip(part * PartSize).Take(PartSize))
                {
                    text.Append("            ").Append(line).Append('\n');
                }

                text.Append("        }\n");
            }

            text.Append("    }\n");
            text.Append("}\n");
            return text.ToString();
        }

        private static string? MakerOf(string kind)
        {
            switch (kind)
            {
                case "unit":
                case "hero":
                    return "Unit";
                case "item":
                    return "Item";
                case "destructable":
                    return "Destructable";
                case "ability":
                    return "Ability";
                case "upgrade":
                    return "Upgrade";
                default:
                    return null;
            }
        }

        private static string IdOf(IReadOnlyDictionary<string, string> ids, string name)
        {
            return ids.TryGetValue(name, out var id) ? id : throw new BuildException($"{name} has no object id");
        }

        private static string FourCC(string id)
        {
            return $"{Types}.FourCC({ObjectLua.Quote(id)})";
        }
    }
}
