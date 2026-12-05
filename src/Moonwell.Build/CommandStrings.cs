using System.Text;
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
    /// shortcut: only the buttons' texts are set. Their art and places are in <c>Units\CommandFunc.txt</c>, which the game also
    /// replaces as a whole, and a map class has no setting for them; revisit when a map needs a button moved or redrawn.
    /// Also, the text is the English file's, so a map played in another language shows English command texts; the game's other
    /// locales' files are not stored on a computer that has one installed, so revisit when a locale's own text is wanted.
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
        /// <param name="commands">The texts the map class set; at least one.</param>
        /// <param name="log">The build log; a value that replaces a different one in the map's own copy is noted in it.</param>
        /// <param name="game">Gives the game's English file, which is read only when the map has no copy of its own; null reads it from the install.</param>
        /// <returns>The file's path in the map, for the import list.</returns>
        /// <exception cref="BuildException">A text cannot be written, or the map has no copy and the game's cannot be read.</exception>
        public static string Write(MapProject project, IReadOnlyList<CommandTextSetting> commands, TextWriter log, Func<byte[]?>? game = null)
        {
            foreach (var command in commands)
            {
                Check(command);
            }

            var own = OwnCopy(project);
            var read = game ?? FromInstall;
            var bytes = own != null ? File.ReadAllBytes(own) : read() ?? throw Unreadable("the game has no English Units\\CommandStrings.txt stored on this computer");
            var content = Replace(bytes, commands, own != null ? log : null);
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
        public static byte[] Replace(byte[] file, IReadOnlyList<CommandTextSetting> commands, TextWriter? log)
        {
            // Latin-1 gives each byte one char, so the lines come back as they went in whatever their encoding; a text is put in
            // the same way, as its UTF-8 bytes.
            var bom = file.Length >= 3 && file[0] == 0xEF && file[1] == 0xBB && file[2] == 0xBF;
            var text = Encoding.Latin1.GetString(file, bom ? 3 : 0, file.Length - (bom ? 3 : 0));
            var lines = text.Split('\n').ToList();
            var carriage = text.Contains("\r\n", StringComparison.Ordinal) ? "\r" : string.Empty;
            foreach (var command in commands)
            {
                var section = SectionOf[command.Name];
                // The game's file writes a description between quotes, and a name as it is; a comma in a name needs quotes too.
                Set(lines, carriage, section, "Tip", command.Tip, command.Tip?.Contains(',') == true, command.Name, log);
                Set(lines, carriage, section, "Ubertip", command.Ubertip, true, command.Name, log);
                Set(lines, carriage, section, "Hotkey", command.Hotkey, false, command.Name, log);
            }

            var written = Encoding.Latin1.GetBytes(string.Join("\n", lines));
            return bom ? new byte[] { 0xEF, 0xBB, 0xBF }.Concat(written).ToArray() : written;
        }

        // Puts "key=value" in the section: over each line of that key it has, else after the section's last key, else a new section at the end.
        private static void Set(List<string> lines, string carriage, string section, string key, string? text, bool quoted, string button, TextWriter? log)
        {
            if (text == null)
            {
                return;
            }

            var shown = Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(quoted ? "\"" + text + "\"" : text));
            var header = lines.FindIndex(line => string.Equals(line.Trim(), "[" + section + "]", StringComparison.OrdinalIgnoreCase));
            if (header < 0)
            {
                // A blank line parts the new section from the last; the file ends with a line break, as it did or now.
                var added = new[] { carriage, "[" + section + "]" + carriage, key + "=" + shown + carriage };
                if (lines[^1].Length == 0)
                {
                    lines.InsertRange(lines.Count - 1, added);
                }
                else
                {
                    lines[^1] += carriage;
                    lines.AddRange(added);
                    lines.Add(string.Empty);
                }

                return;
            }

            var end = header + 1;
            var lastKey = header;
            var found = false;
            for (; end < lines.Count && !IsHeader(lines[end]); end++)
            {
                var line = lines[end].Trim();
                var equals = line.IndexOf('=');
                if (line.StartsWith("//", StringComparison.Ordinal) || equals <= 0)
                {
                    continue;
                }

                lastKey = end;
                if (string.Equals(line.Substring(0, equals).Trim(), key, StringComparison.OrdinalIgnoreCase))
                {
                    var held = Unquoted(line.Substring(equals + 1));
                    if (held != Unquoted(shown) && log != null)
                    {
                        log.WriteLine($"note: the map's {MapPath} sets [{section}] {key} to \"{Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(held))}\", which the map class's Commands.{button}.{key} replaces with \"{text}\"");
                    }

                    lines[end] = lines[end].Substring(0, lines[end].IndexOf('=') + 1) + shown + (lines[end].EndsWith('\r') ? "\r" : string.Empty);
                    found = true;
                }
            }

            if (!found)
            {
                lines.Insert(lastKey + 1, key + "=" + shown + carriage);
            }
        }

        private static bool IsHeader(string line)
        {
            var trimmed = line.Trim();
            return trimmed.Length > 1 && trimmed[0] == '[' && trimmed[^1] == ']';
        }

        private static string Unquoted(string value)
        {
            var trimmed = value.Trim();
            return trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"' ? trimmed.Substring(1, trimmed.Length - 2) : trimmed;
        }

        // The file the map holds already: the assets' when they have one, as it replaces the map's.
        private static string? OwnCopy(MapProject project)
        {
            foreach (var folder in new[] { project.AssetsFolder, project.MapFolder })
            {
                var path = Path.Combine(folder, MapPath);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        private static void Check(CommandTextSetting command)
        {
            if (!SectionOf.ContainsKey(command.Name))
            {
                throw new BuildException($"Commands.{command.Name} is no button this version of Moonwell knows; use one of {string.Join(", ", SectionOf.Keys)}");
            }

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
