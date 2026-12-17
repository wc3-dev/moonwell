using System.Globalization;
using System.IO.Enumeration;
using System.Reflection;
using Moonwell.Build;
using Moonwell.GameData;
using Spectre.Console;

namespace Moonwell.Tool
{
    /// <summary>The <c>moonwell</c> command: parses its arguments and runs the build or another command.</summary>
    internal static class Cli
    {
        private static readonly (string Command, string Takes)[] Commands =
        {
            ("build", "[folder] [--release] [--verbose] [--out <path>] [--check-unused]"),
            ("run", "[folder] [--release] [--verbose] [--out <path>] [--game <folder>] [--exe <path>] [--graphics <classic|reforged>]"),
            ("watch", "[folder] [--release] [--verbose] [--out <path>] [--run] [--game <folder>] [--exe <path>] [--graphics <classic|reforged>]"),
            ("new", "<name> [--namespace <Name>] [--size <width> <height>] [--packages <names|all>] [--melee]"),
            ("resize", "[folder] <width> <height> [--drop-outside] [--anchor <place>] [--offset <x>,<y>] [--keep-border]"),
            ("import", "<map> <name>"),
            ("import", "<map> --terrain [folder] [--doodads [--stock]] [--write]"),
            ("migrate", "objects [folder] [--write]"),
            ("clean", "[folder]"),
            ("objects", "[folder] [--to-map]"),
            ("mdx", "<model> [--graphics classic|hd|reforged] [--game <folder>]"),
            ("game find", "<path> [--graphics classic|hd|reforged] [--strict] [--game <folder>]"),
            ("game extract", "<path> [--out <path>] [--graphics classic|hd|reforged] [--strict] [--game <folder>]"),
            ("game scripts", "[--out <folder>] [--game <folder>]"),
        };

        // Folders of the project a change in which is no reason to build again: what the builds write, and the tools'.
        private static readonly string[] Unwatched = { "build", "bin", "obj", ".git", ".vs", ".idea" };

        /// <summary>Runs the command.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where progress and the build's output go.</param>
        /// <param name="error">Where errors and the usage go.</param>
        /// <param name="start">Starts a process, given the program and its arguments.</param>
        /// <param name="stop">Closes the game <paramref name="start"/> started last, if it still runs: <c>watch --run</c> does before each build.</param>
        /// <param name="cancel">Ends <c>watch</c>.</param>
        /// <returns>0 when it worked, 1 for an error, 2 for arguments it does not understand.</returns>
        public static int Run(string[] args, TextWriter output, TextWriter error, Action<string, string> start, Action? stop = null, CancellationToken cancel = default)
        {
            // moonwell alone, in a terminal, asks which command to run.
            if (args.Length == 0 && CommandPicker.Ask(output) is { } picked)
            {
                args = picked;
            }

            if (AsksForHelp(args, out var helpFor))
            {
                var help = new Say(output);
                if (helpFor.Length == 0)
                {
                    Help.All(help, Version());
                    return 0;
                }

                if (Help.One(help, helpFor))
                {
                    return 0;
                }

                return Usage(error, $"unknown command '{helpFor}'");
            }

            if (args.Length == 1 && args[0] == "--version")
            {
                new Say(output).Line(Version());
                return 0;
            }

            if (args.Length > 0 && args[0] == "mdx")
            {
                if (!TryParseGame(args, out var model, out var problem))
                {
                    return Usage(error, problem);
                }

                return Report(error, () => ModelView.Show(model.Path, model.Mode, model.Install, output));
            }

            if (args.Length > 0 && args[0] == "game")
            {
                if (!TryParseGame(args, out var game, out var problem))
                {
                    return Usage(error, problem);
                }

                return Report(error, () =>
                {
                    if (game.Scripts)
                    {
                        Scripts(game, output);
                    }
                    else
                    {
                        Game(game, output);
                    }
                });
            }

            if (!TryParse(args, out var options, out var wrong))
            {
                return Usage(error, wrong);
            }

            var say = new Say(output);
            return Report(error, () =>
            {
                // A map pinned to another Moonwell version than this one's is built by that version, when the machine has it (J484).
                if (PassOn(options, args, say) is { } passedOn)
                {
                    if (passedOn != 0)
                    {
                        throw new ReportedException();
                    }

                    return;
                }

                if (options.Command is "build" or "run" or "watch" && NewerNote(options.Folder) is { } newer)
                {
                    say.Message("note", newer);
                }

                switch (options.Command)
                {
                    case "new":
                        var folder = NewMap.Write(options.Name, ".", Version(), options.Namespace, options.Width > 0 ? (options.Width, options.Height) : null, options.Packages, options.Melee);
                        say.Result($"Made {folder}");
                        say.Line();
                        say.Line("Next:");
                        say.Line($"  cd {(options.Name.Contains(' ', StringComparison.Ordinal) ? $"\"{options.Name}\"" : options.Name)}".EscapeMarkup());
                        say.Line("  moonwell run      build the map and start the game with it");
                        say.Line("  moonwell watch    build again after each change");
                        say.Line("  moonwell --help   every command");
                        break;
                    case "resize":
                        Resize(options, say);
                        break;
                    case "import" when options.Terrain:
                        Terrain(options, say);
                        break;
                    case "import":
                        var imported = NewMap.Write(options.Name, ".", Version());
                        using (var log = say.Log())
                        {
                            OldMapImport.Run(options.Source, imported, log);
                            try
                            {
                                ObjectImport.Run(imported, log);
                            }
                            catch (BuildException failure)
                            {
                                say.Message("note", $"the object data stays in the map's object files, which the build keeps: {failure.Message}");
                            }
                        }

                        say.Result($"Made {imported}");
                        break;
                    case "migrate":
                        MigrateObjects(options, say);
                        break;
                    case "clean":
                        Clean(options.Folder, say);
                        break;
                    case "objects" when options.ToMap:
                        IReadOnlyList<string> written = Array.Empty<string>();
                        var mapName = "map";
                        _ = BuildView.Show(output, error, false, (log, step) =>
                        {
                            written = MapObjects.WriteToMap(options.Folder, log, step);
                            mapName = MapProject.Find(options.Folder).MapName;
                            return string.Empty;
                        }) ?? throw new ReportedException();
                        if (written.Count > 0)
                        {
                            say.Result($@"Wrote {string.Join(", ", written.Take(8))}{(written.Count > 8 ? $" and {written.Count - 8} more" : string.Empty)} into {mapName}\");
                        }
                        else
                        {
                            say.Message("note", $@"{mapName}\ already holds the built objects and assets");
                        }

                        break;
                    case "objects":
                        Objects(options.Folder, say);
                        break;
                    case "watch":
                        InGameFolder(options, () => Watch(options, output, error, start, stop ?? (() => { }), cancel));
                        break;
                    default:
                        InGameFolder(options, () => Build(options, output, error, start));
                        break;
                }
            });
        }

        // The note for a map whose packages are older than this tool, if the folder has a project to read; the build says what is wrong with one that has not.
        private static string? NewerNote(string folder)
        {
            try
            {
                return PinnedVersion.NewerNote(MapProject.Find(folder).ProjectFile, Version());
            }
            catch (BuildException)
            {
                return null;
            }
        }

        // The exit code of the command run by the Moonwell version the map is pinned to; null when this one runs it: the command
        // is no map's, or the map is pinned to this version or to none, or this is the version a command was passed to.
        private static int? PassOn(Options options, string[] args, Say say)
        {
            // migrate runs here: a map that has taken a newer version no longer builds in the shape it migrates from.
            if (options.Command is "new" or "import" or "resize" && !options.Terrain
                || options.Command == "migrate"
                || Environment.GetEnvironmentVariable(PinnedVersion.PassedOn) != null)
            {
                return null;
            }

            PinnedVersion.Target? target;
            try
            {
                target = PinnedVersion.Find(MapProject.Find(options.Folder).ProjectFile, Version(), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            }
            catch (BuildException)
            {
                // No project to read: the command says so itself.
                return null;
            }

            if (target == null)
            {
                return null;
            }

            if (target.Program == null)
            {
                // import --terrain without --write only reads the ground files, which no package's version changes: it goes on here.
                if (options is { Command: "import", Terrain: true, Write: false })
                {
                    say.Message("warning", $"the map's Moonwell packages are {target.Version} and this moonwell is {Version()}; the preview only reads the ground files, so it goes on; --write and every build need one version"
                        + (PinnedVersion.BreakingLine(target.Version, Version()) is { } breaking ? "\n" + breaking : string.Empty));
                    return null;
                }

                throw new BuildException(target.Missing);
            }

            say.Message("note", $"the map's Moonwell packages are {target.Version}, so {target.Version} runs this command");
            return PinnedVersion.Run(target, args, Directory.GetCurrentDirectory());
        }

        // moonwell alone with no one to ask, help, --help and -h, and a command followed by --help or -h: the command to describe, or none for all.
        private static bool AsksForHelp(string[] args, out string command)
        {
            command = string.Empty;
            if (args.Length == 0 || args[0] == "help")
            {
                command = Help.Name(args.Skip(1));
                return true;
            }

            if (Help.Asks(args[0]))
            {
                command = Help.Name(args.Skip(1));
                return true;
            }

            if (args.Skip(1).Any(Help.Asks))
            {
                command = Help.Name(args.TakeWhile(argument => !Help.Asks(argument)));
                return command.Length > 0;
            }

            return false;
        }

        // What is wrong with the arguments, when anything is, then the commands and what each takes.
        private static int Usage(TextWriter error, string problem)
        {
            var say = new Say(error);
            if (problem.Length > 0)
            {
                say.Message("error", problem);
                say.Line();
            }

            var width = Commands.Max(command => command.Command.Length);
            foreach (var (command, takes) in Commands)
            {
                say.Line($"[bold]moonwell {command.PadRight(width)}[/]  [dim]{takes.EscapeMarkup()}[/]");
            }

            return 2;
        }

        // Runs a command, reporting what fails: 0, or 1 with the message.
        private static int Report(TextWriter error, Action command)
        {
            var say = new Say(error);
            try
            {
                command();
                return 0;
            }
            catch (ReportedException)
            {
                return 1;
            }
            catch (BuildException failure)
            {
                say.Message("error", failure.Message);
                return 1;
            }
            catch (Exception failure)
            {
                say.Message("error", $"unexpected error: {failure.GetType().Name}: {failure.Message}");
                say.Line($"[dim]{(failure.StackTrace ?? string.Empty).EscapeMarkup()}[/]");
                return 1;
            }
        }

        /// <summary>
        /// The longest full path of a map the game loads with <c>-loadfile</c>: a longer one waits at "Opening map" and never
        /// runs its <c>main</c> (3.0.1.24371, 11-08).
        /// </summary>
        public const int LongestMapPath = 173;

        /// <summary>What the game is started with: the map to load, no pause, a window, and <c>-hd</c> when a graphics mode is asked for.</summary>
        /// <param name="archive">The built map.</param>
        /// <param name="graphics">The graphics mode (0 or 2), or null to leave it to the game's own setting.</param>
        internal static string LaunchArguments(string archive, int? graphics)
        {
            var mode = graphics is { } number ? $" -hd {number.ToString(CultureInfo.InvariantCulture)}" : string.Empty;
            return $"-launch -nowfpause -windowmode windowedfullscreen{mode} -loadfile \"{archive}\"";
        }

        /// <summary>
        /// Reads the graphics mode the game is started in: <c>classic</c> (<c>sd</c>, <c>0</c>) or <c>reforged</c> (<c>de</c>,
        /// <c>2</c>), whose art is the Definitive Edition's (game facts: mode 2 reads the <c>_DE.w3mod</c> files).
        /// </summary>
        /// <param name="text">The option's value, in any case.</param>
        /// <param name="mode">The game's <c>-hd</c> number.</param>
        /// <returns>False for any other text, <c>hd</c> too: the game has no mode to start in for it.</returns>
        internal static bool TryGraphicsMode(string? text, out int mode)
        {
            switch (text?.Trim().ToLowerInvariant())
            {
                case "classic":
                case "sd":
                case "0":
                    mode = 0;
                    return true;
                case "reforged":
                case "de":
                case "2":
                    mode = 2;
                    return true;
                default:
                    mode = 0;
                    return false;
            }
        }

        /// <summary>
        /// Reads the graphics a file is looked up in, by the name the game's tables use: <c>classic</c> (<c>sd</c>, <c>0</c>) is
        /// <c>sd</c>, <c>hd</c> is the art of <c>_HD.w3mod</c>, and <c>reforged</c> (<c>de</c>, <c>2</c>) is <c>de</c>, the art
        /// of <c>_DE.w3mod</c> that the game reads in the mode <c>run --graphics reforged</c> starts it in.
        /// </summary>
        /// <param name="text">The option's value, in any case.</param>
        /// <param name="mode"><c>sd</c>, <c>hd</c> or <c>de</c>.</param>
        /// <returns>False for any other text.</returns>
        internal static bool TryGraphics(string? text, out string mode)
        {
            if (text?.Trim().ToLowerInvariant() == "hd")
            {
                mode = "hd";
                return true;
            }

            var found = TryGraphicsMode(text, out var number);
            mode = number == 2 ? "de" : "sd";
            return found;
        }

        private const string RunGraphics = "--graphics takes classic or reforged (sd, de, 0 and 2 also work; hd is for the game commands and mdx)";

        private const string FileGraphics = "--graphics takes classic, hd or reforged (sd, de, 0 and 2 also work)";

        private const string ModeIsGraphics = "--mode is now --graphics";

        // The game's exe: what --game, which takes the install's folder, was not given.
        private static bool IsExe(string path) => path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || File.Exists(path);

        // run and watch --run with --game: the install the build reads the game's data from is that folder too, whatever
        // MOONWELL_WAR3 says, for the build and for what it starts. A folder with no install stops before the build.
        private static void InGameFolder(Options options, Action work)
        {
            if (options.Game == null)
            {
                work();
                return;
            }

            if (!GameInstall.IsInstall(options.Game))
            {
                throw new BuildException($"{options.Game} holds no Warcraft III install: it has no .build.info");
            }

            var before = Environment.GetEnvironmentVariable(GameInstall.Variable);
            Environment.SetEnvironmentVariable(GameInstall.Variable, options.Game);
            try
            {
                work();
            }
            finally
            {
                Environment.SetEnvironmentVariable(GameInstall.Variable, before);
            }
        }

        // What the game needs before a build that starts it: the game, and a map path it loads (J185).
        private static void CheckLaunch(Options options, MapProject project)
        {
            if (!File.Exists(options.GameExe))
            {
                throw new BuildException($"the game is not at {options.GameExe}");
            }

            var archivePath = string.IsNullOrWhiteSpace(options.Out) ? project.ArchivePath : Path.GetFullPath(options.Out);
            if (archivePath.Length > LongestMapPath)
            {
                throw new BuildException($"the built map's path is {archivePath.Length} characters ({archivePath}), and the game never loads one over {LongestMapPath}: build from a shorter folder");
            }
        }

        private static void Build(Options options, TextWriter output, TextWriter error, Action<string, string> start, bool watching = false)
        {
            if (options.Launch)
            {
                CheckLaunch(options, MapProject.Find(options.Folder));
            }

            var archive = BuildView.Show(output, error, options.Verbose, (log, step) => MapBuild.Run(options.Folder, new BuildOptions { Release = options.Release, Step = step, Output = options.Out, CheckUnused = options.CheckUnused, SayGameVersionOnce = watching }, log))
                ?? throw new ReportedException();
            if (options.Launch)
            {
                start(options.GameExe, LaunchArguments(archive, options.Graphics));
            }
        }

        /// <summary>Whether a Ctrl+C waits: the first in a watch cancels it and waits for its build, a second ends the run at once.</summary>
        public static bool WaitsOnCtrlC(string[] args, CancellationTokenSource cancel)
        {
            if (args.Length == 0 || args[0] != "watch" || cancel.IsCancellationRequested)
            {
                return false;
            }

            cancel.Cancel();
            return true;
        }

        /// <summary>Ends the game and what it started (its BlizzardBrowser processes outlive it otherwise), if it still runs.</summary>
        public static void EndGame(System.Diagnostics.Process? game)
        {
            if (game is { HasExited: false })
            {
                game.Kill(entireProcessTree: true);
                game.WaitForExit();
            }
        }

        /// <summary>
        /// Watches a project's files: <paramref name="changed"/> runs for a change outside <see cref="Unwatched"/>, and when the
        /// watcher loses events, but not for a folder made or touched with no file in it changing, nor for a file that
        /// <paramref name="isOwn"/> says the build itself writes (the output and its temporary file).
        /// </summary>
        public static FileSystemWatcher WatchFiles(string folder, Action changed, Func<string, bool>? isOwn = null)
        {
            var watcher = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size,
                InternalBufferSize = 64 * 1024,
            };
            void OnChange(object sender, FileSystemEventArgs change)
            {
                // A folder removed or renamed may take files with it, so only one that was made or written to is left out.
                if (change.ChangeType is WatcherChangeTypes.Changed or WatcherChangeTypes.Created && Directory.Exists(change.FullPath))
                {
                    return;
                }

                var first = Path.GetRelativePath(folder, change.FullPath).Split(Path.DirectorySeparatorChar)[0];
                if (!Unwatched.Contains(first, StringComparer.OrdinalIgnoreCase) && isOwn?.Invoke(change.FullPath) != true)
                {
                    changed();
                }
            }

            watcher.Changed += OnChange;
            watcher.Created += OnChange;
            watcher.Deleted += OnChange;
            watcher.Renamed += OnChange;
            watcher.Error += (_, _) => changed();
            watcher.EnableRaisingEvents = true;
            return watcher;
        }

        /// <summary>Whether <paramref name="path"/> is the map archive a build writes, or the temporary file it writes it through.</summary>
        public static bool IsOutputFile(string archivePath, string path) =>
            string.Equals(Path.GetFullPath(path), Path.GetFullPath(archivePath), StringComparison.OrdinalIgnoreCase) || Archive.IsTemporaryOf(archivePath, path);

        // Builds now and again after each change to the project, until cancelled; a failed build is reported and the watch goes on.
        private static void Watch(Options options, TextWriter output, TextWriter error, Action<string, string> start, Action stop, CancellationToken cancel)
        {
            var project = MapProject.Find(options.Folder);
            if (options.Launch)
            {
                CheckLaunch(options, project);
            }

            using var changed = new SemaphoreSlim(0);

            // The build writes the output wherever --out points, and that may be inside the project: it is not an edit.
            var archivePath = string.IsNullOrWhiteSpace(options.Out) ? project.ArchivePath : Path.GetFullPath(options.Out);
            using var watcher = WatchFiles(
                project.Folder,
                () => changed.Release(),
                path => IsOutputFile(archivePath, path));
            while (true)
            {
                Report(error, () => Build(options, output, error, start, watching: true));
                var say = new Say(output);
                say.Line();
                say.Line("[dim]Watching for changes; Ctrl+C stops[/]");
                try
                {
                    changed.Wait(cancel);

                    // A save touches several files: build once they have been quiet for a moment.
                    while (changed.Wait(300, cancel))
                    {
                    }
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                // The game holds the map open, so it is closed before the build writes it again.
                if (options.Launch)
                {
                    stop();
                }
            }
        }

        private static void Clean(string folder, Say say)
        {
            var project = MapProject.Find(folder);
            if (!Directory.Exists(project.BuildFolder))
            {
                say.Message("note", @"no build\ to delete");
                return;
            }

            try
            {
                Directory.Delete(project.BuildFolder, true);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                throw new BuildException($@"cannot delete build\ (is the game or World Editor using the map?): {failure.Message}");
            }

            say.Result(@"Deleted build\");
        }

        // import --terrain: tells what another map's ground replaces, and replaces it with --write.
        private static void Terrain(Options options, Say say)
        {
            IReadOnlyList<string> changed;
            using (var log = say.Log())
            {
                changed = TerrainImport.Run(options.Source, options.Folder, options.Doodads, options.Stock, options.Write, log);
            }

            var mapName = MapProject.Find(options.Folder).MapName;
            if (changed.Count == 0)
            {
                say.Message("note", $@"{mapName}\ already has this ground");
            }
            else if (options.Write)
            {
                say.Result($@"Wrote {string.Join(", ", changed)} in {mapName}\");
            }
            else
            {
                say.Message("note", $@"nothing is written yet; to change {mapName}\, close World Editor and run the command again with --write");
            }
        }

        private static void Resize(Options options, Say say)
        {
            IReadOnlyList<string> changed;
            using (var log = say.Log())
            {
                changed = MapResize.Run(options.Folder, options.Width, options.Height, options.DropOutside, options.Anchor, options.OffsetX, options.OffsetY, options.KeepBorder, log);
            }

            if (changed.Count > 0)
            {
                say.Result($@"Wrote {string.Join(", ", changed)} in {MapProject.Find(options.Folder).MapName}\");
            }
        }

        // migrate objects: lists what changes in the map's C# when its object classes move to the shape of 0.43.0, and with --write changes it.
        private static void MigrateObjects(Options options, Say say)
        {
            ObjectMigration.Outcome outcome;
            using (var log = say.Log())
            {
                outcome = ObjectMigration.Run(options.Folder, options.Write, log);
            }

            foreach (var change in outcome.Changes)
            {
                say.Line($"{change.File}({change.Line}): {change.Old} → {change.New}".EscapeMarkup());
            }

            foreach (var skipped in outcome.Unreadable)
            {
                say.Message("warning", $"{skipped.File}({skipped.Line}) {skipped.What}");
            }

            foreach (var place in outcome.LeftForHand)
            {
                say.Message("warning", $"{place.File}({place.Line}): {place.What}");
            }

            var files = outcome.Texts.Count;
            var kinds = string.Join(", ", outcome.ByKind.Select(kind => $"{kind.Count} {kind.Kind}"));
            var summary = $"{outcome.Changes.Count} rewrites in {files} {(files == 1 ? "file" : "files")}{(kinds.Length > 0 ? $" ({kinds})" : string.Empty)}; {outcome.LeftForHand.Count} {(outcome.LeftForHand.Count == 1 ? "place" : "places")} left for the hand";
            if (outcome.Changes.Count == 0)
            {
                say.Message("note", $"the object classes need no change; {outcome.LeftForHand.Count} {(outcome.LeftForHand.Count == 1 ? "place" : "places")} left for the hand");
            }
            else if (options.Write)
            {
                say.Result("Wrote " + summary);
            }
            else
            {
                say.Message("note", summary + "; nothing is written yet, run the command again with --write");
                throw new ReportedException();
            }
        }

        private static void Objects(string folder, Say say)
        {
            var objects = MapObjects.List(folder, TextWriter.Null);
            if (objects.Count == 0)
            {
                say.Message("note", "the map declares no objects");
                return;
            }

            var kind = objects.Max(entry => entry.Kind.Length);
            var name = objects.Max(entry => entry.ClassName.Length);
            foreach (var (className, kindName, id, root) in objects)
            {
                say.Line($"[bold]{id}[/]  [dim]{kindName.PadRight(kind)}[/]  {className.PadRight(name).EscapeMarkup()}  [dim]{root}[/]");
            }
        }

        // game find and game extract: one file as the game finds it, or every file under a folder or matching a pattern with *.
        private static void Game(GameOptions options, TextWriter output)
        {
            var say = new Say(output);
            GameFiles files;
            try
            {
                files = GameFiles.Open(GameInstall.Require(InstallOf(options.Install)));
            }
            catch (IOException failure)
            {
                throw new BuildException(failure.Message);
            }

            using (files)
            {
                var path = GameFiles.Normalized(options.Path);
                var star = path.IndexOf('*', StringComparison.Ordinal);
                if (star < 0 && !path.EndsWith('/') && files.Find(path, options.Mode, options.Strict) is { } found)
                {
                    if (!options.Extract)
                    {
                        say.Line(found.EscapeMarkup());
                        return;
                    }

                    // The name as the game stores it: a .blp asked for is written as the .dds it is.
                    var name = found[(found.LastIndexOfAny(new[] { '/', ':' }) + 1)..];
                    var target = options.Out == null ? name
                        : Directory.Exists(options.Out) || options.Out.EndsWith('/') || options.Out.EndsWith('\\') ? Path.Combine(options.Out, name)
                        : options.Out;
                    Write(target, files.Read(path, options.Mode, options.Strict));
                    say.Result($"Wrote {target}");
                    return;
                }

                var folder = star < 0 ? path.TrimEnd('/') + "/" : path[..(path.LastIndexOf('/', star) + 1)];
                var pattern = star < 0 ? folder + "*" : path;
                var listed = files.List(folder, options.Mode, string.Empty)
                    .Where(file => FileSystemName.MatchesSimpleExpression(pattern, file))
                    .ToList();
                if (listed.Count == 0)
                {
                    throw new BuildException($"the game has no file {options.Path}");
                }

                foreach (var file in listed)
                {
                    if (options.Extract)
                    {
                        Write(Path.Combine(options.Out ?? ".", file), files.Read(file, options.Mode, options.Strict));
                    }
                    else
                    {
                        say.Line(file.EscapeMarkup());
                    }
                }

                if (options.Extract)
                {
                    say.Result($"Wrote {listed.Count} files into {options.Out ?? "."}");
                }
            }
        }

        // game scripts: the install's common.j and Blizzard.j into the folder the build reads them from, or under --out.
        private static void Scripts(GameOptions options, TextWriter output)
        {
            var folder = GameScripts.Seed(InstallOf(options.Install), options.Out ?? GameScripts.CacheRoot);
            new Say(output).Result($"Wrote common.j and Blizzard.j into {folder}");
        }

        private static void Write(string target, byte[]? bytes)
        {
            if (Path.GetDirectoryName(Path.GetFullPath(target)) is { } folder)
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllBytes(target, bytes ?? throw new BuildException($"the game's storage does not hold {target}"));
        }

        // --game takes the install's folder or anything inside it, such as the game's exe.
        private static string? InstallOf(string? given)
        {
            for (var folder = given; !string.IsNullOrEmpty(folder); folder = Path.GetDirectoryName(folder))
            {
                if (GameInstall.IsInstall(folder))
                {
                    return folder;
                }
            }

            return given;
        }

        private static bool TryParseGame(string[] args, out GameOptions options, out string problem)
        {
            // mdx takes its model and the same options as game find, its paths looked for in HD art unless told.
            var model = args.Length > 0 && args[0] == "mdx";
            options = new GameOptions { Mode = model ? "hd" : "sd" };
            if (!model && (args.Length < 2 || args[1] is not ("find" or "extract" or "scripts")))
            {
                problem = args.Length < 2 ? "game needs find, extract or scripts" : $"unknown command 'game {args[1]}'";
                return false;
            }

            var command = model ? "mdx" : $"game {args[1]}";
            options.Extract = !model && args[1] == "extract";
            options.Scripts = !model && args[1] == "scripts";
            for (var i = model ? 1 : 2; i < args.Length; i++)
            {
                var argument = args[i];
                var next = i + 1 < args.Length && IsValue(args[i + 1]) ? args[i + 1] : null;
                if (argument == "--graphics" && !options.Scripts && next != null && TryGraphics(next, out var graphics))
                {
                    options.Mode = graphics;
                    i++;
                }
                else if (argument == "--strict" && !model && !options.Scripts)
                {
                    options.Strict = true;
                }
                else if (argument == "--game" && next != null)
                {
                    options.Install = args[++i];
                }
                else if (argument == "--out" && (options.Extract || options.Scripts) && next != null)
                {
                    options.Out = args[++i];
                }
                else if (argument.StartsWith("--", StringComparison.Ordinal) || options.Path.Length > 0 || options.Scripts)
                {
                    problem = argument switch
                    {
                        "--graphics" when !options.Scripts => FileGraphics,
                        "--mode" when !options.Scripts => $"{ModeIsGraphics}: {FileGraphics}",
                        "--game" => "--game needs the game's folder",
                        "--out" when options.Extract || options.Scripts => "--out needs a path",
                        _ => Unexpected(argument, command),
                    };
                    return false;
                }
                else
                {
                    options.Path = argument;
                }
            }

            problem = options.Scripts || options.Path.Length > 0 ? string.Empty : $"{command} needs a {(model ? "model" : "path")}";
            return problem.Length == 0;
        }

        // A value is not another option: shortcut: a path that starts with -- is not taken as a value.
        private static bool IsValue(string argument) => !argument.StartsWith("--", StringComparison.Ordinal);

        private static bool HasValue(string[] args, int i) => i + 1 < args.Length && IsValue(args[i + 1]);

        private static string Unexpected(string argument, string command) =>
            argument.StartsWith("--", StringComparison.Ordinal) ? $"unknown option '{argument}' for {command}" : $"unexpected argument '{argument}'";

        // The tool's version without the source revision the SDK appends after a plus sign.
        private static string Version()
        {
            var assembly = typeof(Cli).Assembly;
            var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? assembly.GetName().Version?.ToString(3)
                ?? "unknown";
            var plus = version.IndexOf('+', StringComparison.Ordinal);
            return plus < 0 ? version : version.Substring(0, plus);
        }

        private static bool TryParse(string[] args, out Options options, out string problem)
        {
            options = new Options();
            if (args.Length == 0 || !new[] { "build", "run", "watch", "new", "resize", "import", "clean", "objects", "migrate" }.Contains(args[0]))
            {
                // moonwell alone, or asked for help, is no mistake: it gets the usage with no error.
                problem = args.Length == 0 || args[0] is "--help" or "-h" ? string.Empty : $"unknown command '{args[0]}'";
                return false;
            }

            options.Command = args[0];
            options.Launch = args[0] == "run";
            var builds = args[0] is "build" or "run" or "watch";
            string? gameGiven = null;
            var positionals = new List<string>();
            for (var i = 1; i < args.Length; i++)
            {
                var argument = args[i];
                if (argument == "--release" && builds)
                {
                    options.Release = true;
                }
                else if (argument == "--verbose" && builds)
                {
                    options.Verbose = true;
                }
                else if (argument == "--out" && builds && HasValue(args, i))
                {
                    options.Out = args[++i];
                }
                else if (argument == "--check-unused" && options.Command == "build")
                {
                    options.CheckUnused = true;
                }
                else if (argument == "--run" && options.Command == "watch")
                {
                    options.Launch = true;
                }
                else if (argument == "--to-map" && options.Command == "objects")
                {
                    options.ToMap = true;
                }
                else if (argument == "--terrain" && options.Command == "import")
                {
                    options.Terrain = true;
                }
                else if (argument == "--doodads" && options.Command == "import")
                {
                    options.Doodads = true;
                }
                else if (argument == "--stock" && options.Command == "import")
                {
                    options.Stock = true;
                }
                else if (argument == "--write" && options.Command is "import" or "migrate")
                {
                    options.Write = true;
                }
                else if (argument == "--namespace" && options.Command == "new" && HasValue(args, i))
                {
                    options.Namespace = args[++i];
                }
                else if (argument == "--packages" && options.Command == "new" && HasValue(args, i))
                {
                    options.Packages = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                }
                else if (argument == "--melee" && options.Command == "new")
                {
                    options.Melee = true;
                }
                else if (argument == "--drop-outside" && options.Command == "resize")
                {
                    options.DropOutside = true;
                }
                else if (argument == "--keep-border" && options.Command == "resize")
                {
                    options.KeepBorder = true;
                }
                else if (argument == "--anchor" && options.Command == "resize" && HasValue(args, i) && MapResize.AnchorNamed(args[i + 1]) is { } place)
                {
                    options.Anchor = place;
                    i++;
                }
                else if (argument == "--offset" && options.Command == "resize" && i + 1 < args.Length && TryOffset(args[i + 1], out var offsetX, out var offsetY))
                {
                    options.OffsetX = offsetX;
                    options.OffsetY = offsetY;
                    i++;
                }
                else if (argument == "--size" && options.Command == "new" && i + 2 < args.Length && TryTiles(args[i + 1], out var across) && TryTiles(args[i + 2], out var up))
                {
                    options.Width = across;
                    options.Height = up;
                    i += 2;
                }
                else if (argument == "--game" && options.Command is "run" or "watch" && HasValue(args, i) && !IsExe(args[i + 1]))
                {
                    options.Game = args[++i];
                    gameGiven ??= "--game";
                }
                else if (argument == "--exe" && options.Command is "run" or "watch" && HasValue(args, i))
                {
                    options.Exe = args[++i];
                    gameGiven = "--exe";
                }
                else if (argument == "--graphics" && options.Command is "run" or "watch" && i + 1 < args.Length && TryGraphicsMode(args[i + 1], out var graphics))
                {
                    options.Graphics = graphics;
                    i++;
                }
                else if (argument.StartsWith("--", StringComparison.Ordinal) || positionals.Count == (options.Command is "import" or "migrate" ? 2 : options.Command == "resize" ? 3 : 1))
                {
                    problem = argument == "--namespace" && options.Command == "new" ? "--namespace needs a name"
                        : argument == "--packages" && options.Command == "new" ? "--packages needs the packages' names, such as --packages AI,Kit, or all"
                        : argument == "--anchor" && options.Command == "resize" ? $"--anchor takes {string.Join(", ", MapResize.Anchors)}"
                        : argument == "--offset" && options.Command == "resize" ? "--offset needs a number of tiles across and up, such as --offset 160,0 or --offset -32,64"
                        : argument == "--size" && options.Command == "new" ? "--size needs a width and a height in tiles, such as --size 128 128"
                        : argument == "--game" && options.Command is "run" or "watch" ? (HasValue(args, i) ? $"--game takes the game's folder, not its exe: write --exe {args[i + 1]}" : "--game needs the game's folder")
                        : argument == "--exe" && options.Command is "run" or "watch" ? "--exe needs the game's exe"
                        : argument == "--graphics" && options.Command is "run" or "watch" ? RunGraphics
                        : argument == "--mode" && options.Command is "run" or "watch" ? $"{ModeIsGraphics}: {RunGraphics}"
                        : argument == "--out" && builds ? "--out needs a path"
                        : Unexpected(argument, options.Command);
                    return false;
                }
                else
                {
                    positionals.Add(argument);
                }
            }

            // import takes the map, then the name, or with --terrain the project's folder; the others take one folder or name.
            if (options.Terrain)
            {
                options.Source = positionals.Count > 0 ? positionals[0] : string.Empty;
                options.Folder = positionals.Count > 1 ? positionals[1] : ".";
            }
            else if (options.Command == "import")
            {
                options.Source = positionals.Count == 2 ? positionals[0] : string.Empty;
                options.Name = positionals.Count == 2 ? positionals[1] : string.Empty;
            }
            else if (options.Command == "resize")
            {
                // The folder, when given, comes first; the width and the height are the last two.
                if (positionals.Count is 2 or 3 && TryTiles(positionals[^2], out var width) && TryTiles(positionals[^1], out var height))
                {
                    options.Width = width;
                    options.Height = height;
                    options.Folder = positionals.Count == 3 ? positionals[0] : ".";
                }
            }
            else if (options.Command == "migrate")
            {
                // migrate objects, then the folder.
                options.Folder = positionals.Count > 1 ? positionals[1] : ".";
            }
            else if (positionals.Count == 1)
            {
                options.Folder = positionals[0];
                options.Name = positionals[0];
            }

            // A game is named only for a command that starts one; new needs its name, import its map and name.
            problem = gameGiven != null && !options.Launch ? $"{gameGiven} needs --run"
                : options.Graphics != null && !options.Launch ? "--graphics needs --run"
                : options.Command == "new" && positionals.Count != 1 ? "new needs a name"
                : options.Command == "resize" && options.Width == 0 ? "resize needs a width and a height in tiles, after the folder when there is one"
                : options.Doodads && !options.Terrain ? "--doodads needs --terrain"
                : options.Stock && !options.Terrain ? "--stock needs --terrain"
                : options.Stock && !options.Doodads ? "--stock needs --doodads"
                : options.Command == "migrate" && (positionals.Count == 0 || positionals[0] != "objects") ? "migrate needs what to migrate: objects"
                : options.Write && options.Command == "import" && !options.Terrain ? "--write needs --terrain"
                : options.Terrain && positionals.Count == 0 ? "import --terrain needs a map"
                : options.Command == "import" && !options.Terrain && positionals.Count != 2 ? "import needs a map and a name"
                : string.Empty;
            return problem.Length == 0;
        }

        // Tiles across and up, as 32,64 or -32,0; whether the old ground can sit there is the command's to say.
        private static bool TryOffset(string text, out int across, out int up)
        {
            across = 0;
            up = 0;
            var parts = text.Split(',');
            return parts.Length == 2
                && int.TryParse(parts[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out across)
                && int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out up);
        }

        // A whole number of tiles; whether World Editor allows it is the command's to say.
        private static bool TryTiles(string text, out int tiles)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out tiles) && tiles > 0;
        }

        // A build failure the build view has shown already.
        private sealed class ReportedException : Exception
        {
        }

        private sealed class GameOptions
        {
            public bool Extract { get; set; }

            // game scripts: no path; --out names a cache root.
            public bool Scripts { get; set; }

            public string Path { get; set; } = string.Empty;

            public string Mode { get; set; } = "sd";

            // --game: the install's folder, or a path inside it; the usual place when not given.
            public string? Install { get; set; }

            // extract --out: the file to write, or the folder to write into; the current folder when not given.
            public string? Out { get; set; }

            public bool Strict { get; set; }
        }

        private sealed class Options
        {
            public string Command { get; set; } = "build";

            public string Folder { get; set; } = ".";

            public string Name { get; set; } = string.Empty;

            // new --namespace: the code's namespace, when it is not the one the name gives.
            public string? Namespace { get; set; }

            // new --packages: the packages to reference besides Moonwell.Objects.
            public string[]? Packages { get; set; }

            // new --melee: an open melee lobby of four starts, with the melee package.
            public bool Melee { get; set; }

            // import: the map the project is made from, or whose ground it takes.
            public string Source { get; set; } = string.Empty;

            // import --terrain: take only the map's ground, into the project in Folder.
            public bool Terrain { get; set; }

            // import --terrain --doodads: its doodads and destructables too.
            public bool Doodads { get; set; }

            // import --terrain --doodads --stock: the custom doodads, destructables and dropped items given their stock bases.
            public bool Stock { get; set; }

            // import --terrain --write: change the map's files, not only tell what would change.
            public bool Write { get; set; }

            // new --size, resize: the ground's width and height in tiles; 0 when not given.
            public int Width { get; set; }

            public int Height { get; set; }

            // resize --anchor, --offset: where the old ground sits in the new one; null and 0 are the lower left corner.
            public string? Anchor { get; set; }

            public int OffsetX { get; set; }

            public int OffsetY { get; set; }

            // resize --drop-outside: remove the placed things the new ground leaves outside, not refuse.
            public bool DropOutside { get; set; }

            // resize --keep-border: leave the old ground's border as it was where it lies inside the new playable area, not open it.
            public bool KeepBorder { get; set; }

            public bool Release { get; set; }

            // build, run and watch --verbose: every line of the build's log, dotnet's whole output among them, beside the checklist.
            public bool Verbose { get; set; }

            public string? Out { get; set; }

            public bool CheckUnused { get; set; }

            // run, and watch --run: start the game with the map.
            public bool Launch { get; set; }

            // objects --to-map: write the built object files into the source map. No build sets it (decisions 4 and 275).
            public bool ToMap { get; set; }

            // run and watch --run, --graphics: the game's -hd mode; the game's own setting when not given.
            public int? Graphics { get; set; }

            // run and watch --run, --game: the install's folder, when it is not in its usual place.
            public string? Game { get; set; }

            // run and watch --run, --exe: the game's exe, when it is not the one in the install's folder.
            public string? Exe { get; set; }

            public string GameExe => Exe ?? Path.Combine(GameInstall.Places(Game)[0], "_retail_", "x86_64", "Warcraft III.exe");
        }
    }
}
