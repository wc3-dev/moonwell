using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// A game text file of <c>[Section]</c> and <c>key=value</c> lines, edited key by key: every line the edits do not touch comes
    /// out with the bytes it went in with, whatever its encoding, and the file's line breaks and byte order mark stay.
    /// </summary>
    internal sealed class IniFile
    {
        private readonly bool bom;
        private readonly List<string> lines;
        private readonly string carriage;

        /// <param name="file">The file's bytes; empty for a new file.</param>
        /// <param name="newFileCrLf">Whether an empty file gets the game's own line break (<c>\r\n</c>) rather than <c>\n</c>.</param>
        public IniFile(byte[] file, bool newFileCrLf = false)
        {
            // Latin-1 gives each byte one char, so the lines come back as they went in whatever their encoding; a value is put in
            // the same way, as its UTF-8 bytes.
            bom = file.Length >= 3 && file[0] == 0xEF && file[1] == 0xBB && file[2] == 0xBF;
            var text = Encoding.Latin1.GetString(file, bom ? 3 : 0, file.Length - (bom ? 3 : 0));
            lines = text.Split('\n').ToList();
            carriage = text.Contains("\r\n", StringComparison.Ordinal) || (text.Length == 0 && newFileCrLf) ? "\r" : string.Empty;
        }

        /// <summary>Whether the file has a section of that name (found in any case).</summary>
        public bool Has(string section) => lines.Any(line => string.Equals(line.Trim(), "[" + section + "]", StringComparison.OrdinalIgnoreCase));

        /// <summary>The file's bytes with the edits.</summary>
        public byte[] ToBytes()
        {
            var written = Encoding.Latin1.GetBytes(string.Join("\n", lines));
            return bom ? new byte[] { 0xEF, 0xBB, 0xBF }.Concat(written).ToArray() : written;
        }

        /// <summary>The text of a value as it is written into the file: its UTF-8 bytes, each as one char.</summary>
        public static string Shown(string text) => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));

        /// <summary>The text a written value holds, the other way round.</summary>
        public static string Plain(string shown) => Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(shown));

        /// <summary>A value without the double quotes around it.</summary>
        public static string Unquoted(string value)
        {
            var trimmed = value.Trim();
            return trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"' ? trimmed.Substring(1, trimmed.Length - 2) : trimmed;
        }

        /// <summary>
        /// Puts <c>key=value</c> in the section: over each line of that key it has (the key's spelling there stays), else after the
        /// section's last key, else in a new section at the end.
        /// </summary>
        /// <param name="section">The section's name, without its brackets; found in any case.</param>
        /// <param name="key">The key; found in any case.</param>
        /// <param name="shown">The value as written (<see cref="Shown"/>), quotes included.</param>
        /// <param name="replaced">Called with the value a line held (without quotes, as written) when it differs from the new one.</param>
        public void Set(string section, string key, string shown, Action<string>? replaced = null)
        {
            var header = lines.FindIndex(line => string.Equals(line.Trim(), "[" + section + "]", StringComparison.OrdinalIgnoreCase));
            if (header < 0)
            {
                // A blank line parts the new section from the last; the file ends with a line break, as it did or now.
                var added = new List<string> { "[" + section + "]" + carriage, key + "=" + shown + carriage };
                if (lines.Any(line => line.Trim().Length > 0))
                {
                    added.Insert(0, carriage);
                }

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
                    if (held != Unquoted(shown))
                    {
                        replaced?.Invoke(held);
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

        /// <summary>The file the map holds already at a path: the assets' when they have one, as it replaces the map's folder's.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="path">The file's path in the map.</param>
        /// <returns>The file's path on disk; null when neither folder has it.</returns>
        public static string? OwnCopy(MapProject project, string path)
        {
            foreach (var folder in new[] { project.AssetsFolder, project.MapFolder })
            {
                var file = Path.Combine(folder, path);
                if (File.Exists(file))
                {
                    return file;
                }
            }

            return null;
        }

        private static bool IsHeader(string line)
        {
            var trimmed = line.Trim();
            return trimmed.Length > 1 && trimmed[0] == '[' && trimmed[^1] == ']';
        }
    }
}
