namespace Moonwell.Build
{
    /// <summary>
    /// Writes the pictures of the command card's own buttons into the map's <c>war3mapSkin.txt</c>, from the map class's
    /// <c>Commands</c>. The game's <c>Units\CommandFunc.txt</c> names each button's picture by a skin key (<c>Art=CommandMove</c>),
    /// and the game's <c>UI\war3skins.txt</c> gives that key a texture path (<c>CommandMove=ReplaceableTextures\CommandButtons\BTNMove.blp</c>);
    /// World Editor's skin table (<c>UI\SkinMetaData.slk</c>) lists the keys as <c>[CustomSkin]</c> fields of the map's
    /// <c>war3mapSkin.txt</c>. So a picture is a <c>key=path</c> line in that section. The map's own file (<c>assets\</c> first, then
    /// the map's folder) is the start, else a new one: the game has no file of that name. Only the keys the map class sets are
    /// replaced; every other line stays as it was, byte for byte.
    /// </summary>
    /// <remarks>
    /// shortcut: seen 12-05 (classic, Orc HUD) for <c>CommandMove</c> and <c>CommandCancel</c>, which drew the map's pictures;
    /// <c>CommandBasicStruct</c> and <c>CommandBasicStructHuman</c> did not, the workers' build buttons keeping the game's. The
    /// build still writes those keys. Revisit when a way to draw a build button is found. The path is not checked against the
    /// game's or the map's files.
    /// </remarks>
    public static class CommandSkin
    {
        /// <summary>The file's path in the map.</summary>
        public const string MapPath = "war3mapSkin.txt";

        /// <summary>The section of the file the keys are in.</summary>
        public const string Section = "CustomSkin";

        // The skin key each button's section of the game's Units\CommandFunc.txt names in its Art line. The four cancel buttons share
        // one; the Naga worker's build button has no section there, so no key.
        private static readonly Dictionary<string, string> KeyOf = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Move"] = "CommandMove",
            ["Attack"] = "CommandAttack",
            ["AttackGround"] = "CommandAttackGround",
            ["Stop"] = "CommandStop",
            ["HoldPosition"] = "CommandHoldPosition",
            ["Patrol"] = "CommandPatrol",
            ["Rally"] = "CommandRally",
            ["SelectSkill"] = "CommandNewSkill",
            ["Purchase"] = "CommandPurchase",
            ["Cancel"] = "CommandCancel",
            ["CancelBuild"] = "CommandCancel",
            ["CancelTrain"] = "CommandCancel",
            ["CancelRevive"] = "CommandCancel",
            ["Build"] = "CommandBasicStruct",
            ["BuildHuman"] = "CommandBasicStructHuman",
            ["BuildOrc"] = "CommandBasicStructOrc",
            ["BuildNightElf"] = "CommandBasicStructNightElf",
            ["BuildUndead"] = "CommandBasicStructUndead",
        };

        /// <summary>The skin key of each button whose picture the map class can set, by the button's name in <c>Commands</c>.</summary>
        public static IReadOnlyDictionary<string, string> Keys => KeyOf;

        /// <summary>Writes the file into the staged map, with the pictures the map class set.</summary>
        /// <param name="project">The map project, whose staged folder gets the file.</param>
        /// <param name="commands">The buttons the map class set; those with art are written.</param>
        /// <param name="log">The build log; a picture that replaces a different one in the map's own copy is noted in it.</param>
        /// <returns>The file's path in the map; null when no button sets art. It is no import: the game reads the file by its name.</returns>
        /// <exception cref="BuildException">A path cannot be written, a button has no picture to set, or two buttons of one picture set different ones.</exception>
        public static string? Write(MapProject project, IReadOnlyList<CommandButtonSetting> commands, TextWriter log)
        {
            foreach (var command in commands)
            {
                CommandStrings.CheckName(command);
                Check(command);
            }

            var arts = commands.Where(command => command.Art != null).ToList();
            if (arts.Count == 0)
            {
                return null;
            }

            CheckShared(arts);
            foreach (var build in arts.Where(command => command.Name is "Build" or "BuildHuman"))
            {
                log.WriteLine($"warning: Commands.{build.Name}.Art does nothing in the game (seen under the Orc HUD, 12-05): the game keeps its own build pictures; the key is written anyway");
            }

            var own = IniFile.OwnCopy(project, MapPath);
            var content = Replace(own != null ? File.ReadAllBytes(own) : Array.Empty<byte>(), arts, own != null ? log : null);
            var target = Path.Combine(project.StagedFolder, MapPath);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, content);
            return MapPath;
        }

        /// <summary>The text of a file with the pictures set; the bytes of every line it does not set stay as they are.</summary>
        /// <param name="file">The file's bytes; empty for a new file, which gets the game's line breaks.</param>
        /// <param name="commands">The pictures to set.</param>
        /// <param name="log">Where a picture that replaces a different one is noted; null notes none.</param>
        /// <returns>The new file's bytes.</returns>
        public static byte[] Replace(byte[] file, IReadOnlyList<CommandButtonSetting> commands, TextWriter? log)
        {
            var ini = new IniFile(file, newFileCrLf: true);
            foreach (var command in commands.Where(command => command.Art != null))
            {
                var key = KeyOf[command.Name];
                ini.Set(Section, key, IniFile.Shown(command.Art!), held =>
                    log?.WriteLine($"note: the map's {MapPath} sets [{Section}] {key} to \"{IniFile.Plain(held)}\", which the map class's Commands.{command.Name}.Art replaces with \"{command.Art}\""));
            }

            return ini.ToBytes();
        }

        private static void Check(CommandButtonSetting command)
        {
            if (command.Art == null)
            {
                return;
            }

            if (!KeyOf.ContainsKey(command.Name))
            {
                throw new BuildException($"Commands.{command.Name}.Art cannot be set: the game's Units\\CommandFunc.txt has no picture for this button; leave Art out");
            }

            if (string.IsNullOrWhiteSpace(command.Art))
            {
                throw new BuildException($"Commands.{command.Name}.Art is empty; give the picture's path, as in ReplaceableTextures\\CommandButtons\\BTNMove.blp");
            }

            if (command.Art.Contains('\n') || command.Art.Contains('\r'))
            {
                throw new BuildException($"Commands.{command.Name}.Art has a line break, which a path cannot hold");
            }

            if (command.Art.Contains('"'))
            {
                throw new BuildException($"Commands.{command.Name}.Art has a double quote; write the path without one");
            }
        }

        // Buttons that share a key (the four cancel buttons) draw one picture, so they cannot set different ones.
        private static void CheckShared(List<CommandButtonSetting> arts)
        {
            foreach (var group in arts.GroupBy(command => KeyOf[command.Name], StringComparer.Ordinal))
            {
                var first = group.First();
                var other = group.FirstOrDefault(command => !string.Equals(command.Art, first.Art, StringComparison.OrdinalIgnoreCase));
                if (other != null)
                {
                    throw new BuildException($"Commands.{first.Name}.Art and Commands.{other.Name}.Art differ, but the game draws both buttons from one picture ({group.Key}); set one picture for them");
                }
            }
        }
    }
}
