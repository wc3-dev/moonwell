using Spectre.Console;

namespace Moonwell.Tool
{
    /// <summary>What <c>moonwell --help</c> and <c>moonwell &lt;command&gt; --help</c> print.</summary>
    internal static class Help
    {
        private sealed record Entry(string Name, string Summary, string Takes, (string Option, string Text)[] Options, string Example, string More);

        private static readonly Entry[] Entries =
        {
            new("build", "Builds the map in the folder into build\\<name>.w3x.", "[folder]",
                new[]
                {
                    ("--release", "Make the release build, which skips the checks of a development build."),
                    ("--verbose", "Show every line of the build, dotnet build's too."),
                    ("--out <path>", "Write the built map to this path."),
                    ("--check-unused", "Warn for each class of the map that nothing uses."),
                },
                "moonwell build --release",
                "The folder is the map's project, the current folder when not given."),
            new("run", "Builds the map and starts Warcraft III with it.", "[folder]",
                new[]
                {
                    ("--release", "Make the release build."),
                    ("--verbose", "Show every line of the build."),
                    ("--out <path>", "Write the built map to this path."),
                    ("--game <folder>", "The game's folder, when it is not in its usual place: the build reads the game's data from it and the game starts from it, over MOONWELL_WAR3."),
                    ("--exe <path>", "The game's exe, when it is not the one in the game's folder."),
                    ("--graphics <classic|reforged>", "Start the game in this graphics mode. The game keeps it as its setting."),
                },
                "moonwell run --graphics reforged",
                "The game folder can also be set with the environment variable MOONWELL_WAR3."),
            new("watch", "Builds the map, then builds again each time a file of the project changes, until Ctrl+C.", "[folder]",
                new[]
                {
                    ("--run", "Start the game with the map after each build, closing the one it started before."),
                    ("--release", "Make the release build."),
                    ("--verbose", "Show every line of the build."),
                    ("--out <path>", "Write the built map to this path."),
                    ("--game <folder>", "The game's folder, with --run: the build reads the game's data from it and the game starts from it, over MOONWELL_WAR3."),
                    ("--exe <path>", "The game's exe, with --run."),
                    ("--graphics <classic|reforged>", "The graphics mode, with --run."),
                },
                "moonwell watch --run",
                string.Empty),
            new("new", "Makes a map project in a new folder.", "<name>",
                new[]
                {
                    ("--namespace <Name>", "The namespace of the code, when the one made from the name is not the one you want."),
                    ("--size <width> <height>", "The ground's size in tiles, 32 to 480 in steps of 32."),
                    ("--packages <names|all>", "Turn on these packages of Moonwell, such as AI,Kit, or all."),
                    ("--melee", "Make a melee map: four starts, each with a gold mine and trees."),
                },
                "moonwell new MyMap",
                "The name takes letters A to Z, digits, _, - . and spaces."),
            new("resize", "Gives the map's ground another size.", "[folder] <width> <height>",
                new[]
                {
                    ("--drop-outside", "Remove placed things the new ground leaves outside; without it the command stops."),
                    ("--anchor <place>", "Where the old ground sits in the new one."),
                    ("--offset <x>,<y>", "Move the old ground by this many tiles across and up."),
                    ("--keep-border", "Keep the old ground's border as a ring where it lies inside the new ground."),
                },
                "moonwell resize 128 128",
                "Width and height are in tiles, 32 to 480 in steps of 32."),
            new("import", "Makes a map project from an old map, or shows and writes another map's ground into this one.", "<map> <name>  |  <map> --terrain [folder]",
                new[]
                {
                    ("--terrain", "Take only the ground of <map> into the project in [folder], and say what it replaces."),
                    ("--write", "With --terrain: make the change. Without it nothing is written."),
                    ("--doodads", "With --terrain: take the doodads too."),
                    ("--stock", "With --doodads: custom doodads and destructables become their stock objects."),
                },
                "moonwell import Old.w3x MyMap",
                string.Empty),
            new("migrate", "Rewrites the map's object classes from the shape of 0.42.0 to the one Default declares.", "objects [folder]",
                new[] { ("--write", "Make the changes in place. Without it the command lists them and ends with 1.") },
                "moonwell migrate objects --write",
                string.Empty),
            new("clean", "Deletes the project's build folder.", "[folder]", Array.Empty<(string, string)>(), "moonwell clean", "Run moonwell build before moonwell objects again."),
            new("objects", "Lists the objects the map declares: id, kind, class and the standard object it is based on.", "[folder]",
                new[] { ("--to-map", "Build, then write the objects and assets into map.w3x so World Editor lists them. Close World Editor first.") },
                "moonwell objects",
                string.Empty),
            new("mdx", "Shows the files a model uses: textures, and the models and effects of its emitters.", "<model>",
                new[]
                {
                    ("--graphics classic|hd|reforged", "The graphics the files are looked up in; hd when not given."),
                    ("--game <folder>", "The game's folder, when it is not in its usual place."),
                },
                @"moonwell mdx Units\Human\Footman\Footman.mdx",
                "The model is a file, or a path in the project or the game."),
            new("game find", "Says whether the game has a file, or lists the files in a folder or matching a path with *.", "<path>",
                new[]
                {
                    ("--graphics classic|hd|reforged", "The graphics the file is looked up in; classic when not given."),
                    ("--strict", "Do not fall back to another graphics mode's file."),
                    ("--game <folder>", "The game's folder, when it is not in its usual place."),
                },
                @"moonwell game find Units\Human\*.mdx",
                string.Empty),
            new("game extract", "Copies a file, or every file under a folder, out of the game's storage.", "<path>",
                new[]
                {
                    ("--out <path>", "The file or folder to write to; the current folder when not given."),
                    ("--graphics classic|hd|reforged", "The graphics the file is looked up in; classic when not given."),
                    ("--strict", "Do not fall back to another graphics mode's file."),
                    ("--game <folder>", "The game's folder, when it is not in its usual place."),
                },
                @"moonwell game extract Textures\HeroFarseer.blp --out assets",
                string.Empty),
            new("game scripts", "Writes the game's common.j and Blizzard.j into the folder the build reads them from.", string.Empty,
                new[]
                {
                    ("--out <folder>", "Write under this folder instead."),
                    ("--game <folder>", "The game's folder, when it is not in its usual place."),
                },
                "moonwell game scripts",
                "Use it when the build cannot write there itself."),
        };

        /// <summary>The words that ask for help where a command goes.</summary>
        /// <param name="argument">An argument.</param>
        public static bool Asks(string argument) => argument is "--help" or "-h";

        /// <summary>Prints the title, the version and a line for each command.</summary>
        /// <param name="say">Where it goes.</param>
        /// <param name="version">The tool's version.</param>
        public static void All(Say say, string version)
        {
            say.Line($"[bold]moonwell[/] {version.EscapeMarkup()}");
            say.Line("Builds Warcraft III maps from C#.");
            say.Line();
            say.Line("Usage: moonwell <command> [options]".EscapeMarkup());
            say.Line();
            var width = Entries.Max(entry => entry.Name.Length);
            foreach (var entry in Entries)
            {
                say.Line($"  [bold]{entry.Name.PadRight(width)}[/]  {entry.Summary.EscapeMarkup()}");
            }

            say.Line();
            say.Line("moonwell <command> --help tells what a command does and takes. moonwell --version prints the version.".EscapeMarkup());
        }

        /// <summary>Prints what one command does, takes and how it is used.</summary>
        /// <param name="say">Where it goes.</param>
        /// <param name="name">The command's name, <c>game find</c> for a command of two words.</param>
        /// <returns>False when there is no such command.</returns>
        public static bool One(Say say, string name)
        {
            if (name == "game")
            {
                foreach (var part in Entries.Where(entry => entry.Name.StartsWith("game ", StringComparison.Ordinal)))
                {
                    One(say, part.Name);
                    say.Line();
                }

                return true;
            }

            if (Entries.FirstOrDefault(entry => entry.Name == name) is not { } found)
            {
                return false;
            }

            say.Line($"[bold]moonwell {found.Name}[/] {found.Takes.EscapeMarkup()}".TrimEnd());
            say.Line();
            say.Line(found.Summary.EscapeMarkup());
            if (found.More.Length > 0)
            {
                say.Line(found.More.EscapeMarkup());
            }

            if (found.Options.Length > 0)
            {
                say.Line();
                say.Line("Options:");
                var width = found.Options.Max(option => option.Option.Length);
                foreach (var (option, text) in found.Options)
                {
                    say.Line($"  [bold]{option.PadRight(width).EscapeMarkup()}[/]  {text.EscapeMarkup()}");
                }
            }

            say.Line();
            say.Line("Example:");
            say.Line($"  {found.Example.EscapeMarkup()}");
            return true;
        }

        /// <summary>The command a help request names: <c>game find</c> for two words, the first word otherwise.</summary>
        /// <param name="words">The arguments after <c>help</c>, or the arguments before <c>--help</c>.</param>
        public static string Name(IEnumerable<string> words)
        {
            var list = words.Where(word => !word.StartsWith('-')).Take(2).ToList();
            return list.Count > 1 && list[0] == "game" ? $"game {list[1]}" : list.Count > 0 ? list[0] : string.Empty;
        }
    }
}
