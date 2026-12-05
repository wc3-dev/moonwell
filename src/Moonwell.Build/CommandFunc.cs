using Moonwell.GameData;

namespace Moonwell.Build
{
    /// <summary>
    /// Writes the map's <c>Units\CommandFunc.txt</c> from the map class's <c>Commands</c>: the places of the command card's own
    /// buttons, each a <c>Buttonpos=x,y</c> line in the button's <c>[Cmd...]</c> section. A file at that path replaces the game's
    /// whole file (seen: a button it leaves out loses its art and place), so the map holds all of it: the map's own copy
    /// (<c>assets\</c> first, then the map's folder) when it has one, else the game's. Only the <c>Buttonpos</c> lines of the buttons
    /// the map class places are replaced; every other line stays as it was, byte for byte.
    /// </summary>
    /// <remarks>
    /// shortcut: a place is written but not yet seen to move a button in the game; check it before a map relies on it. The file's
    /// <c>Art=</c> lines hold names of the game's skin file (<c>CommandMove</c>), not paths, so the art is not set here: see
    /// <see cref="CommandSkin"/>. The game's file is no locale's, so it is read as it is.
    /// </remarks>
    public static class CommandFunc
    {
        /// <summary>The file's path in the map, and in the game.</summary>
        public const string MapPath = @"Units\CommandFunc.txt";

        /// <summary>The highest column of the command card; the columns are 0 to this from the left.</summary>
        public const int LastColumn = 3;

        /// <summary>The highest row of the command card; the rows are 0 to this from the top.</summary>
        public const int LastRow = 2;

        /// <summary>Writes the file into the staged map, with the places the map class set.</summary>
        /// <param name="project">The map project, whose staged folder gets the file.</param>
        /// <param name="commands">The buttons the map class set; those with a place are written.</param>
        /// <param name="log">The build log; a place that replaces a different one in the map's own copy is noted in it.</param>
        /// <param name="game">Gives the game's file, which is read only when the map has no copy of its own; null reads it from the install.</param>
        /// <returns>The file's path in the map, for the import list; null when no button sets a place.</returns>
        /// <exception cref="BuildException">A place is out of the card or half set, or the file has no section for the button, or the map has no copy and the game's cannot be read.</exception>
        public static string? Write(MapProject project, IReadOnlyList<CommandButtonSetting> commands, TextWriter log, Func<byte[]?>? game = null)
        {
            foreach (var command in commands)
            {
                CommandStrings.CheckName(command);
                Check(command);
            }

            var places = commands.Where(command => command.HasPlace).ToList();
            if (places.Count == 0)
            {
                return null;
            }

            var own = IniFile.OwnCopy(project, MapPath);
            var read = game ?? FromInstall;
            var bytes = own != null ? File.ReadAllBytes(own) : read() ?? throw Unreadable("the game has no Units\\CommandFunc.txt");
            var content = Replace(bytes, places, own != null ? log : null);
            var target = Path.Combine(project.StagedFolder, MapPath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, content);
            return MapPath;
        }

        /// <summary>The text of a file with the places set; the bytes of every line it does not set stay as they are.</summary>
        /// <param name="file">The file's bytes.</param>
        /// <param name="commands">The places to set.</param>
        /// <param name="log">Where a place that replaces a different one is noted; null notes none.</param>
        /// <returns>The new file's bytes.</returns>
        /// <exception cref="BuildException">The file has no section for a button.</exception>
        public static byte[] Replace(byte[] file, IReadOnlyList<CommandButtonSetting> commands, TextWriter? log)
        {
            var ini = new IniFile(file);
            foreach (var command in commands)
            {
                var section = CommandStrings.Sections[command.Name];
                if (!ini.Has(section))
                {
                    // Its Art line is in the section too, so a section made here would hold a place and no picture.
                    throw new BuildException($"Commands.{command.Name} sets a place, but {MapPath} has no [{section}] section to put it in; the game's own file has none for this button");
                }

                ini.Set(section, "Buttonpos", $"{command.Column},{command.Row}", held =>
                    log?.WriteLine($"note: the map's {MapPath} sets [{section}] Buttonpos to \"{held}\", which the map class's Commands.{command.Name}.Column and Row replace with \"{command.Column},{command.Row}\""));
            }

            return ini.ToBytes();
        }

        private static void Check(CommandButtonSetting command)
        {
            if ((command.Column == null) != (command.Row == null))
            {
                var set = command.Column != null ? "Column" : "Row";
                var other = command.Column != null ? "Row" : "Column";
                throw new BuildException($"Commands.{command.Name}.{set} is set without {other}; set both, the button's place is a column and a row");
            }

            if (command.Column is { } column && (column < 0 || column > LastColumn))
            {
                throw new BuildException($"Commands.{command.Name}.Column is {column}; the command card's columns are 0 to {LastColumn} from the left");
            }

            if (command.Row is { } row && (row < 0 || row > LastRow))
            {
                throw new BuildException($"Commands.{command.Name}.Row is {row}; the command card's rows are 0 to {LastRow} from the top");
            }
        }

        // The game's file, from the install the build finds.
        private static byte[]? FromInstall()
        {
            try
            {
                using var files = GameFiles.Open(GameInstall.Require(null));
                return files.Read("units/commandfunc.txt");
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException)
            {
                throw Unreadable(failure.Message);
            }
        }

        private static BuildException Unreadable(string reason)
        {
            return new BuildException($@"Commands: the map sets command places, so its {MapPath} must hold the game's whole file, which cannot be read ({reason}); install Warcraft III, or put the game's copy of {MapPath} in assets\ or the map's folder");
        }
    }
}
