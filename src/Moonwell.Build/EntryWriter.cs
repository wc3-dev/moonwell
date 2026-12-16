namespace Moonwell.Build
{
    /// <summary>Writes the C# file that gives the map its <c>Main</c>.</summary>
    public static class EntryWriter
    {
        /// <summary>Writes <c>MapMain.g.cs</c> for a map with no object registry: <c>Main</c> starts the runtime with the map alone.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="settings">The settings read from the map class, which name the class to start.</param>
        /// <returns>The path of the written file.</returns>
        public static string Write(MapProject project, MapSettings settings)
        {
            return Write(project, settings, false);
        }

        /// <summary>Writes <c>MapMain.g.cs</c> into the project's generated folder.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="settings">The settings read from the map class, which name the class to start.</param>
        /// <param name="registry">True starts the runtime with <c>ObjectRegistry.Register</c>, which <see cref="RegistryWriter"/> writes.</param>
        /// <returns>The path of the written file.</returns>
        public static string Write(MapProject project, MapSettings settings, bool registry)
        {
            return Write(project, settings, registry, Array.Empty<string>());
        }

        /// <summary>Writes <c>MapMain.g.cs</c> into the project's generated folder.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="settings">The settings read from the map class, which name the class to start.</param>
        /// <param name="registry">True starts the runtime with <c>ObjectRegistry.Register</c>, which <see cref="RegistryWriter"/> writes.</param>
        /// <param name="installs">C# statements, such as <c>global::Moonwell.DamageSystem.Install();</c>, that run in order in the register step, before anything registers.</param>
        /// <returns>The path of the written file.</returns>
        public static string Write(MapProject project, MapSettings settings, bool registry, IReadOnlyList<string> installs)
        {
            return Write(project, settings, registry, installs, Array.Empty<string>());
        }

        /// <summary>Writes <c>MapMain.g.cs</c> into the project's generated folder.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="settings">The settings read from the map class, which name the class to start.</param>
        /// <param name="registry">True starts the runtime with <c>ObjectRegistry.Register</c>, which <see cref="RegistryWriter"/> writes.</param>
        /// <param name="installs">C# statements that run in order in the register step, before anything registers.</param>
        /// <param name="loading">C# statements, such as <c>global::Moonwell.InputSystem.RegisterKeys();</c>, that run before the runtime starts, while the map loads, so a cost they have is hidden by the loading screen.</param>
        /// <returns>The path of the written file.</returns>
        public static string Write(MapProject project, MapSettings settings, bool registry, IReadOnlyList<string> installs, IReadOnlyList<string> loading)
        {
            return Write(project, settings, registry, installs, loading, null);
        }

        /// <summary>Writes <c>MapMain.g.cs</c> into the project's generated folder.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="settings">The settings read from the map class, which name the class to start.</param>
        /// <param name="registry">True starts the runtime with <c>ObjectRegistry.Register</c>, which <see cref="RegistryWriter"/> writes.</param>
        /// <param name="installs">C# statements that run in order in the register step, before anything registers.</param>
        /// <param name="loading">C# statements that run before the runtime starts, while the map loads.</param>
        /// <param name="cameraBounds">The camera bounds the map's script sets, as the left, bottom, right and top edge separated by commas; a simulation of the map reads them, so a camera is held where the game's is. Null writes none. The Lua compile leaves it out.</param>
        /// <returns>The path of the written file.</returns>
        public static string Write(MapProject project, MapSettings settings, bool registry, IReadOnlyList<string> installs, IReadOnlyList<string> loading, string? cameraBounds)
        {
            Directory.CreateDirectory(project.GeneratedFolder);
            var path = Path.Combine(project.GeneratedFolder, "MapMain.g.cs");
            // The runtime makes the map, so that an error in its constructor, its static constructor or a field's initializer is caught and reported.
            var map = "() => new global::" + settings.TypeName + "()";
            string start;
            if (installs.Count > 0)
            {
                var register = registry ? " global::Moonwell.Generated.ObjectRegistry.Register();" : string.Empty;
                start = "global::Moonwell.Runtime.Start(" + map + ", () => { " + string.Join(" ", installs) + register + " });";
            }
            else
            {
                start = registry
                    ? "global::Moonwell.Runtime.Start(" + map + ", global::Moonwell.Generated.ObjectRegistry.Register);"
                    : "global::Moonwell.Runtime.Start(" + map + ", () => { });";
            }
            var body = new List<string>();
            for (var i = 0; i < loading.Count; i++)
            {
                body.Add("            " + loading[i]);
            }

            body.Add("            " + start);
            var text = string.Join(
                "\n",
                "// Generated by Moonwell's build. Do not edit; every build writes it anew.",
                "namespace Moonwell.Generated",
                "{",
                "    public static class MapMain",
                "    {",
                "        public static void Main()",
                "        {",
                string.Join("\n", body),
                cameraBounds == null
                    ? "        }"
                    : "        }\n\n#if !MOONWELL_LUA\n        /// <summary>The camera bounds the map's script sets, which a simulation reads.</summary>\n        public const string CameraBounds = \"" + cameraBounds + "\";\n#endif",
                "    }",
                "}",
                string.Empty);
            GeneratedFile.Write(path, text);
            return path;
        }
    }
}
