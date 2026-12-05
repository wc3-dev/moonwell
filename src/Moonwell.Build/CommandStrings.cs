using Moonwell.GameData;

namespace Moonwell.Build
{
    /// <summary>
    /// Writes the map's <c>Units\CommandStrings.txt</c> from the map class's <c>Commands</c>: the texts of the command card's own
    /// buttons (Move, Attack, Rally and the rest). A file at that path replaces the game's whole file, so the map holds all of
    /// it: the map's own copy (<c>assets\</c> first, then the map's folder) when it has one, else the English game's. Only the
    /// keys the map class sets are replaced; every other line stays as it was, byte for byte.
    /// </summary>
    /// <remarks>
    /// shortcut: the text is the English file's, so a map played in another language shows English command texts. The game keeps
    /// this file in each locale's folder (<c>_Locales\enUS.w3mod\Units\CommandStrings.txt</c>) and stores only the installed
    /// locale's on a computer, so the build cannot start from another language's file, and on a computer with another locale
    /// installed it has no English file either and needs the map's own copy; revisit when a locale's own text is wanted.
    /// The places and art are not here: see <see cref="CommandFunc"/> and <see cref="CommandSkin"/>.
    /// </remarks>
    public static class CommandStrings
    {
        /// <summary>The file's path in the map, and in the game.</summary>
        public const string MapPath = @"Units\CommandStrings.txt";

        // The game's locale whose file the map's copy starts from.
        private const string Locale = "enUS";

        // The button names of the map class's Commands, and the sections of the game's file they set.
        private static readonly Dictionary<string, string> SectionOf = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Move"] = "CmdMove",
            ["Attack"] = "CmdAttack",
            ["AttackGround"] = "CmdAttackGround",
            ["Stop"] = "CmdStop",
            ["HoldPosition"] = "CmdHoldPos",
            ["Patrol"] = "CmdPatrol",
            ["Rally"] = "CmdRally",
            ["SelectSkill"] = "CmdSelectSkill",
            ["Purchase"] = "CmdPurchase",
            ["Cancel"] = "CmdCancel",
            ["CancelBuild"] = "CmdCancelBuild",
            ["CancelTrain"] = "CmdCancelTrain",
            ["CancelRevive"] = "CmdCancelRevive",
            ["Build"] = "CmdBuild",
            ["BuildHuman"] = "CmdBuildHuman",
            ["BuildOrc"] = "CmdBuildOrc",
            ["BuildNightElf"] = "CmdBuildNightElf",
            ["BuildUndead"] = "CmdBuildUndead",
            ["BuildNaga"] = "CmdBuildNaga",
        };

        /// <summary>The buttons the map class's <c>Commands</c> names, by their name there, with the section of the game's file each sets.</summary>
        public static IReadOnlyDictionary<string, string> Sections => SectionOf;

        /// <summary>Writes the file into the staged map, with the texts the map class set.</summary>
        /// <param name="project">The map project, whose staged folder gets the file.</param>
        /// <param name="commands">The buttons the map class set; those with a text are written.</param>
        /// <param name="log">The build log; a value that replaces a different one in the map's own copy is noted in it.</param>
        /// <param name="game">Gives the game's English file, which is read only when the map has no copy of its own; null reads it from the install.</param>
        /// <returns>The file's path in the map, for the import list; null when no button sets a text.</returns>
        /// <exception cref="BuildException">A text cannot be written, or the map has no copy and the game's cannot be read.</exception>
        public static string? Write(MapProject project, IReadOnlyList<CommandButtonSetting> commands, TextWriter log, Func<byte[]?>? game = null)
        {
            foreach (var command in commands)
            {
                CheckName(command);
                Check(command);
            }

            var texts = commands.Where(command => command.HasText).ToList();
            if (texts.Count == 0)
            {
                return null;
            }

            var own = IniFile.OwnCopy(project, MapPath);
            var read = game ?? FromInstall;
            var bytes = own != null ? File.ReadAllBytes(own) : read() ?? throw Unreadable("the game has no English Units\\CommandStrings.txt stored on this computer");
            var content = Replace(bytes, texts, own != null ? log : null);
            var target = Path.Combine(project.StagedFolder, MapPath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, content);
            return MapPath;
        }

        /// <summary>The text of a file with the texts set; the bytes of every line it does not set stay as they are.</summary>
        /// <param name="file">The file's bytes.</param>
        /// <param name="commands">The texts to set.</param>
        /// <param name="log">Where a value that replaces a different one is noted; null notes none.</param>
        /// <returns>The new file's bytes.</returns>
        public static byte[] Replace(byte[] file, IReadOnlyList<CommandButtonSetting> commands, TextWriter? log)
        {
            var ini = new IniFile(file);
            foreach (var command in commands)
            {
                var section = SectionOf[command.Name];
                // The game's file writes a description between quotes, and a name as it is; a comma in a name needs quotes too.
                Set(ini, section, "Tip", command.Tip, command.Tip?.Contains(',') == true, command.Name, log);
                Set(ini, section, "Ubertip", command.Ubertip, true, command.Name, log);
                Set(ini, section, "Hotkey", command.Hotkey, false, command.Name, log);
            }

            return ini.ToBytes();
        }

        // Puts "key=value" in the section, and notes a different value it replaces.
        private static void Set(IniFile ini, string section, string key, string? text, bool quoted, string button, TextWriter? log)
        {
            if (text == null)
            {
                return;
            }

            ini.Set(section, key, IniFile.Shown(quoted ? "\"" + text + "\"" : text), held =>
                log?.WriteLine($"note: the map's {MapPath} sets [{section}] {key} to \"{IniFile.Plain(held)}\", which the map class's Commands.{button}.{key} replaces with \"{text}\""));
        }

        /// <summary>Stops the build for a button name this version of Moonwell does not know.</summary>
        /// <param name="command">The button the map class set.</param>
        /// <exception cref="BuildException">The name is not one of <see cref="Sections"/>.</exception>
        internal static void CheckName(CommandButtonSetting command)
        {
            if (!SectionOf.ContainsKey(command.Name))
            {
                throw new BuildException($"Commands.{command.Name} is no button this version of Moonwell knows; use one of {string.Join(", ", SectionOf.Keys)}");
            }
        }

        private static void Check(CommandButtonSetting command)
        {
            foreach (var (key, value) in new[] { ("Tip", command.Tip), ("Ubertip", command.Ubertip), ("Hotkey", command.Hotkey) })
            {
                if (value == null)
                {
                    continue;
                }

                if (value.Contains('\n') || value.Contains('\r'))
                {
                    throw new BuildException($"Commands.{command.Name}.{key} has a line break, which the game's text file cannot hold in a value; write |n for one in a tooltip");
                }

                if (value.Contains('"'))
                {
                    throw new BuildException($"Commands.{command.Name}.{key} has a double quote, which the game's text file writes a value between; leave it out");
                }
            }
        }

        // The game's English file, from the install the build finds.
        private static byte[]? FromInstall()
        {
            try
            {
                using var files = GameFiles.Open(GameInstall.Require(null));
                return files.ReadLocale(Locale, "units/commandstrings.txt");
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException)
            {
                throw Unreadable(failure.Message);
            }
        }

        private static BuildException Unreadable(string reason)
        {
            return new BuildException($@"Commands: the map sets command texts, so its {MapPath} must hold the game's whole file, which cannot be read ({reason}); install Warcraft III, or put the game's copy of {MapPath} in assets\ or the map's folder");
        }
    }
}
