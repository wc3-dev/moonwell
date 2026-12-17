using System.Collections.Generic;
using System.Text;

namespace Moonwell
{
    /// <summary>
    /// A file on a player's own computer, in <c>Documents\Warcraft III\CustomMapData\</c> and the map's save folder (decision 179):
    /// written on that player's machine only, read on it at once inside <c>Local.For</c>, or read and shared with every machine
    /// through a scope's <c>ReadFile</c>. A file is plain text the player can read and change, unless it is written and read
    /// with <c>encrypted: true</c> (decision 398). A name is letters, digits, <c>-</c>, <c>_</c> and <c>.</c>, ending in <c>.txt</c> or
    /// <c>.pld</c>, the extensions the game reads back.
    /// </summary>
    public static class PlayerFile
    {
        /// <summary>The map's save folder in CustomMapData; the build installs it from the map's settings.</summary>
        internal static string Folder { get; set; } = "Map";

        // What an encrypted file's seal is made for, so that a save is no file.
        private const string Kind = "file";

        /// <summary>
        /// Writes a text to a file on the player's computer, replacing what it held; nothing happens on other machines. The game reads a
        /// path once a game, so a read of one it read before would give the text it held then; Moonwell hands back this text instead,
        /// from the write on, to <see cref="Read"/>, <c>ReadFile</c> and <c>Load</c>. A file
        /// holds about 40,000 bytes of text (a letter from U+0080 up takes 2 to 4); a longer text is reported in development builds and not written. With
        /// <paramref name="encrypted"/> the text is sealed under the map's SaveKey and the player's name (decision 398): it
        /// cannot be read or changed without the key, it holds about 29,000 bytes, and it is read back with
        /// <c>encrypted: true</c>.
        /// </summary>
        [LocalSafe]
        public static void Write(Player player, string path, string text, bool encrypted = false)
        {
            const string label = "PlayerFile.Write";
            if (!Allowed(path, label) || (encrypted && !Keyed(label)) || !Runtime.World.IsLocal(player.Handle))
            {
                return;
            }

            var kept = encrypted ? Seal.ToLetters(Seal.Close(Kind, SealName(path), player.StartName, Utf8.Encode(text))) : text;
            var pieces = FileText.Pieces(FileText.Escape(kept));
            if (pieces.Count > FileText.MostPieces)
            {
                Dev.Report(label, path + " is too long for a file: " + Utf8.ByteCount(text) + " bytes");
                return;
            }

            var full = Folder + "\\" + path;
            FileMemory.Wrote(full, FileText.StoreId, pieces);
            ReplayGuard.WhenWritable(() => Runtime.World.WritePreload(full, pieces));
        }

        /// <summary>
        /// The text of a file on this machine's computer, null when there is none, or the last text written to it in this game when
        /// it was read before; it differs between machines, so it is read inside Local.For. With <paramref name="encrypted"/> it reads a file written with <c>encrypted: true</c>: one that
        /// fails its check, as a plain or changed file does, gives null and a line in the log.
        /// </summary>
        [MachineLocal]
        public static string? Read(string path, bool encrypted = false)
        {
            const string label = "PlayerFile.Read";
            if (encrypted && !Keyed(label))
            {
                return null;
            }

            var text = Kept(path);
            if (text == null || !encrypted)
            {
                return text;
            }

            for (var slot = 0; slot < Player.MaxSlots; slot++)
            {
                var player = Player.Get(slot);
                if (Runtime.World.IsLocal(player.Handle))
                {
                    return Opened(player, path, text, label);
                }
            }

            return null;
        }

        /// <summary>
        /// Writes Preload texts as they are, one <c>Preload</c> call each, to a file on the player's computer, replacing what it
        /// held; nothing happens on other machines. This is for a map that has its own file layout, such as texts that set the
        /// tooltips of an ability of its own, which <see cref="ReadPieces"/> reads back. The <paramref name="path"/> is under
        /// <c>CustomMapData</c> itself, not under the map's save folder, and may name folders: letters, digits, <c>-</c>,
        /// <c>_</c> and <c>.</c> in each name, <c>\</c> or <c>/</c> between them, ending in <c>.txt</c> or <c>.pld</c>. A text
        /// is kept up to 259 bytes; a longer one writes nothing, and a development build reports it.
        /// </summary>
        [LocalSafe]
        public static void WriteTexts(Player player, string path, IReadOnlyList<string> texts)
        {
            const string label = "PlayerFile.WriteTexts";
            if (!Pathed(path, label) || !Runtime.World.IsLocal(player.Handle))
            {
                return;
            }

            for (var i = 0; i < texts.Count; i++)
            {
                if (Utf8.ByteCount(texts[i]) > FileText.LongestText)
                {
                    Dev.Report(label, "the text " + i + " of " + path + " is " + Utf8.ByteCount(texts[i]) + " bytes, and Preload keeps " + FileText.LongestText);
                    return;
                }
            }

            FileMemory.WroteTexts(path);
            ReplayGuard.WhenWritable(() => Runtime.World.WritePreloadTexts(path, texts));
        }

        /// <summary>
        /// The pieces of a file on this machine's computer, read through the tooltips of an ability of the map's own, given by its
        /// id: the file's texts set them (<c>call BlzSetAbilityTooltip('A000', "piece", 0)</c>, the extended tooltips after the
        /// first 100 pieces), and the pieces come back in that order, up to the first level that no text set; null when there
        /// is no file. The ability must keep a tooltip for each level, as a multi-level ability such as <c>AHbz</c> does: one that keeps
        /// only level 0 (<c>Ahea</c>) gave the same piece for every level (seen 12-11), and the read then returns null and a
        /// development build reports it. The ability's tooltips are overwritten by the read, so use one that no unit shows. It differs between
        /// machines, so it is read inside <c>Local.For</c>. The <paramref name="path"/> is as for <see cref="WriteTexts"/>.
        /// </summary>
        [MachineLocal]
        public static List<string>? ReadPieces(string path, string ability)
        {
            const string label = "PlayerFile.ReadPieces";
            if (!Pathed(path, label) || !Abilitied(ability, label))
            {
                return null;
            }

            return FileMemory.Pieces(path, ability);
        }

        /// <summary>
        /// Writes a text as <see cref="Write"/> does, in a file and through an ability of the map's own that the map already
        /// has, rather than the save folder and Moonwell's own store ability: the text is escaped and cut into pieces, and each
        /// piece is a text that sets a tooltip of <paramref name="ability"/>, which must keep a tooltip for each level as
        /// <see cref="ReadPieces"/> says. <see cref="ReadAs"/> reads it back. The
        /// <paramref name="path"/> is as for <see cref="WriteTexts"/>, and the limit of a file is the same, about 40,000 bytes.
        /// </summary>
        [LocalSafe]
        public static void WriteAs(Player player, string path, string ability, string text)
        {
            const string label = "PlayerFile.WriteAs";
            if (!Pathed(path, label) || !Abilitied(ability, label) || !Runtime.World.IsLocal(player.Handle))
            {
                return;
            }

            var pieces = FileText.Pieces(FileText.Escape(text));
            if (pieces.Count > FileText.MostPieces)
            {
                Dev.Report(label, path + " is too long for a file: " + Utf8.ByteCount(text) + " bytes");
                return;
            }

            var texts = new List<string>();
            for (var i = 0; i < pieces.Count; i++)
            {
                texts.Add(FileText.Line(ability, i, pieces[i]));
            }

            FileMemory.Wrote(path, ability, pieces);
            ReplayGuard.WhenWritable(() => Runtime.World.WritePreloadTexts(path, texts));
        }

        /// <summary>The text <see cref="WriteAs"/> wrote, on this machine; null when there is no file. It is read inside <c>Local.For</c>.</summary>
        [MachineLocal]
        public static string? ReadAs(string path, string ability)
        {
            var pieces = ReadPieces(path, ability);
            return pieces == null ? null : FileText.Unescape(Joined(pieces));
        }

        /// <summary>Whether the map has a SaveKey for an encrypted file; a development build reports one without.</summary>
        internal static bool Keyed(string label)
        {
            if (!Seal.HasKey)
            {
                Dev.Report(label, "an encrypted file needs the map's SaveKey: set SaveKey = \"a long private text, never changed\" in the map's constructor in Map.cs");
            }

            return Seal.HasKey;
        }

        /// <summary>A file's text as it is kept, sealed or plain, on this machine; null when there is none or the name is no file's.</summary>
        internal static string? Kept(string path)
        {
            if (!Allowed(path, "PlayerFile.Read"))
            {
                return null;
            }

            var pieces = FileMemory.Pieces(Folder + "\\" + path, FileText.StoreId);
            return pieces == null ? null : FileText.Unescape(Joined(pieces));
        }

        /// <summary>The text of a player's encrypted file from what the file kept; null, and a line in the log, when it fails its check.</summary>
        internal static string? Opened(Player player, string path, string kept, string label)
        {
            var closed = Seal.FromLetters(kept);
            var bytes = closed == null ? null : Seal.Open(Kind, SealName(path), player.StartName, closed);
            if (bytes == null)
            {
                Seal.Failed(label, "the file " + path + " of " + player.Name + " fails its check, so it gives null: it was not encrypted, was changed, or was made under another SaveKey, for another name or as another file");
                return null;
            }

            return Utf8.Decode(bytes, 0, bytes.Count);
        }

        // The game finds a file in any case, so a file's seal is made for its name in lower case.
        private static string SealName(string path)
        {
            return path.ToLower();
        }

        private static string Joined(List<string> pieces)
        {
            var text = new StringBuilder();
            for (var i = 0; i < pieces.Count; i++)
            {
                text.Append(pieces[i]);
            }

            return text.ToString();
        }

        // A path below CustomMapData: names of letters, digits, -, _ and . with \ or / between, none empty or only dots, ending in
        // .txt or .pld, and at most 201 characters (game facts: ".." writes nothing, an absolute path does nothing).
        private static bool Pathed(string path, string label)
        {
            var named = path.Length > 4 && path.Length <= 201 && (path.EndsWith(".txt") || path.EndsWith(".pld"));
            var dots = 0;
            var length = 0;
            for (var i = 0; named && i < path.Length; i++)
            {
                var c = path[i];
                if (c == '\\' || c == '/')
                {
                    named = length > 0 && dots < length;
                    dots = 0;
                    length = 0;
                    continue;
                }

                length++;
                if (c == '.')
                {
                    dots++;
                }

                named = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.';
            }

            named = named && length > 0 && dots < length;
            if (!named)
            {
                Dev.Report(label, "\"" + path + "\" is no path in CustomMapData: names of letters, digits, -, _ and . with \\ or / between, ending in .txt or .pld, at most 201 characters");
            }

            return named;
        }

        private static bool Abilitied(string ability, string label)
        {
            var named = ability.Length == 4;
            for (var i = 0; named && i < 4; i++)
            {
                var c = ability[i];
                named = c > ' ' && c < 127 && c != '\'' && c != '"' && c != '\\';
            }

            if (!named)
            {
                Dev.Report(label, "\"" + ability + "\" is no ability id: four characters, such as \"A000\"");
            }

            return named;
        }

        private static bool Allowed(string path, string label)
        {
            var named = path.Length > 4 && (path.EndsWith(".txt") || path.EndsWith(".pld"));
            for (var i = 0; named && i < path.Length; i++)
            {
                var c = path[i];
                named = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.';
            }

            if (!named)
            {
                Dev.Report(label, "\"" + path + "\" is no file name: letters, digits, -, _ and ., ending in .txt or .pld, the extensions the game reads back");
            }

            return named;
        }
    }
}
