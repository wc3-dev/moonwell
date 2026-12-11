using System.Text;
using System.Text.RegularExpressions;
using War3Net.IO.Mpq;

namespace Moonwell.Build
{
    /// <summary>
    /// The files a protected map hides: a map with no <c>(listfile)</c> (or one that lists little) holds files the archive's hash table
    /// finds only by name. <see cref="Reveal"/> reads the files it can open and tries every path it finds written in them (a model's
    /// textures, an object file's models and icons, a <c>.toc</c>'s frame files, an SLK's models), and the names of the game's own
    /// tables a map replaces, until no more open; <see cref="Unnamed"/> says what stays (J248).
    /// </summary>
    internal static class HiddenFiles
    {
        // A file of the sizes the game's art and sounds have is not read for names: they hold none a map needs.
        private const long MostScanned = 16 * 1024 * 1024;

        // A path as a map writes one: folders and a file name with an extension the game reads, spaces and brackets allowed in a name.
        private static readonly Regex PathText = new Regex(
            @"[A-Za-z0-9_\-\.\(\)\[\]' ]+(?:[\\/][A-Za-z0-9_\-\.\(\)\[\]' ]+)*\.(?:mdx|mdl|blp|tga|dds|wav|mp3|flac|ogg|slk|txt|fdf|toc|j|lua|ini|json|w3[a-z]|wpm|wtg|wct|wts|doo|shd|mmp|imp|pld|fx|mid)\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // The tables of the game a map may replace under Units, and the strings and functions files of each race's own.
        private static readonly string[] GameNames = BuildGameNames();

        /// <summary>
        /// Names the files of an archive that have none: from the paths written in the files it can read, and the game's table names.
        /// A file whose reading needs its name (an encrypted one) is read again when it has one.
        /// </summary>
        /// <param name="archive">The map's archive, with the names it already has.</param>
        /// <returns>The number of files that got a name.</returns>
        internal static int Reveal(MpqArchive archive)
        {
            archive.AddFileNames("(listfile)", "(attributes)", "(signature)");
            var before = Enumerable.Range(0, archive.Count).Count(i => archive[i].FileName != null);
            archive.AddFileNames(GameNames);
            var tried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var scanned = new HashSet<int>();
            for (var more = true; more;)
            {
                var candidates = new List<string>();
                for (var i = 0; i < archive.Count; i++)
                {
                    var entry = archive[i];
                    if (scanned.Contains(i) || (entry.Flags & MpqFileFlags.Exists) == 0 || entry.FileSize > MostScanned)
                    {
                        continue;
                    }

                    if (Read(archive, entry) is not { } bytes)
                    {
                        // Needs its name to be read; tried again once another pass names it.
                        continue;
                    }

                    scanned.Add(i);
                    candidates.AddRange(PathsIn(bytes));
                }

                var fresh = candidates.SelectMany(Variants).Where(tried.Add).ToList();

                // Another pass only when a name was found, which a file that could not be read without it may wait for.
                more = fresh.Count > 0 && archive.AddFileNames(fresh) > 0;
            }

            return Enumerable.Range(0, archive.Count).Count(i => archive[i].FileName != null) - before;
        }

        /// <summary>The files of an archive that have no name, by what they are (a model, a texture, a sound, a table, text, other), with how many and how large.</summary>
        /// <param name="archive">The map's archive, after <see cref="Reveal"/>.</param>
        /// <returns>The kinds, most files first.</returns>
        internal static IReadOnlyList<(string Kind, int Count, long Bytes)> Unnamed(MpqArchive archive)
        {
            var kinds = new Dictionary<string, (int Count, long Bytes)>(StringComparer.Ordinal);
            for (var i = 0; i < archive.Count; i++)
            {
                var entry = archive[i];
                if (entry.FileName != null || (entry.Flags & MpqFileFlags.Exists) == 0)
                {
                    continue;
                }

                var kind = KindOf(Read(archive, entry, 16));
                kinds.TryGetValue(kind, out var known);
                kinds[kind] = (known.Count + 1, known.Bytes + entry.FileSize);
            }

            return kinds.Select(one => (one.Key, one.Value.Count, one.Value.Bytes)).OrderByDescending(one => one.Count).ThenBy(one => one.Key, StringComparer.Ordinal).ToList();
        }

        /// <summary>What a file is by its first bytes; "unreadable" for a file that cannot be opened without its name.</summary>
        internal static string KindOf(byte[]? head)
        {
            if (head == null)
            {
                return "unreadable";
            }

            string Start(string text) => Encoding.ASCII.GetString(head, 0, Math.Min(head.Length, text.Length));
            if (Start("MDLX") == "MDLX")
            {
                return "model";
            }

            if (Start("BLP1") == "BLP1" || Start("BLP2") == "BLP2" || Start("DDS ") == "DDS ")
            {
                return "texture";
            }

            if (Start("RIFF") == "RIFF" || Start("ID3") == "ID3" || Start("OggS") == "OggS" || Start("fLaC") == "fLaC" || (head.Length > 1 && head[0] == 0xFF && (head[1] & 0xE0) == 0xE0))
            {
                return "sound";
            }

            if (Start("ID;") == "ID;")
            {
                return "table";
            }

            return head.Length > 0 && head.All(one => one is 9 or 10 or 13 || (one >= 32 && one < 127)) ? "text" : "other";
        }

        /// <summary>Every path written in some bytes: the text runs of printable characters, each as a path the game reads.</summary>
        internal static IEnumerable<string> PathsIn(byte[] bytes)
        {
            var text = new StringBuilder();
            for (var i = 0; i <= bytes.Length; i++)
            {
                if (i < bytes.Length && (bytes[i] is 9 || (bytes[i] >= 32 && bytes[i] < 127)))
                {
                    text.Append((char)bytes[i]);
                    continue;
                }

                if (text.Length >= 5)
                {
                    foreach (Match found in PathText.Matches(text.ToString()))
                    {
                        yield return found.Value.Trim();
                    }
                }

                text.Clear();
            }
        }

        // The names a path may have in the archive: as written, with the slashes the game writes, a model as the .mdx the game reads
        // of the .mdl a map's data names, and a picture as .blp when written as .tga (the game reads both); each also as its portrait.
        internal static IEnumerable<string> Variants(string path)
        {
            var name = path.Replace('/', '\\').TrimStart('\\', ' ');
            yield return name;
            if (name.EndsWith(".mdl", StringComparison.OrdinalIgnoreCase))
            {
                var model = name.Substring(0, name.Length - 4) + ".mdx";
                yield return model;
                yield return model.Substring(0, model.Length - 4) + "_Portrait.mdx";
            }
            else if (name.EndsWith(".mdx", StringComparison.OrdinalIgnoreCase))
            {
                yield return name.Substring(0, name.Length - 4) + "_Portrait.mdx";
            }
            else if (name.EndsWith(".tga", StringComparison.OrdinalIgnoreCase))
            {
                yield return name.Substring(0, name.Length - 4) + ".blp";
            }
        }

        // The bytes of a file (its first `most` when given); null when it cannot be opened, as an encrypted file whose name is unknown.
        private static byte[]? Read(MpqArchive archive, MpqEntry entry, int most = int.MaxValue)
        {
            try
            {
                using var stream = archive.OpenFile(entry);
                var length = (int)Math.Min(Math.Min(stream.Length, most), int.MaxValue);
                var bytes = new byte[length];
                var read = 0;
                while (read < length)
                {
                    var got = stream.Read(bytes, read, length - read);
                    if (got <= 0)
                    {
                        break;
                    }

                    read += got;
                }

                return read == length ? bytes : bytes.AsSpan(0, read).ToArray();
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException or NotSupportedException or ArgumentException or InvalidOperationException or NullReferenceException or IndexOutOfRangeException)
            {
                return null;
            }
        }

        private static string[] BuildGameNames()
        {
            var names = new List<string>
            {
                "Units\\AbilityData.slk", "Units\\AbilityBuffData.slk", "Units\\AbilityMetaData.slk", "Units\\DestructableData.slk",
                "Units\\DestructableMetaData.slk", "Units\\ItemData.slk", "Units\\UnitAbilities.slk", "Units\\UnitBalance.slk", "Units\\UnitData.slk",
                "Units\\UnitMetaData.slk", "Units\\UnitUI.slk", "Units\\UnitWeapons.slk", "Units\\UpgradeData.slk", "Units\\UpgradeMetaData.slk",
                "Units\\ItemFunc.txt", "Units\\ItemStrings.txt", "Units\\CommonAbilityFunc.txt", "Units\\CommonAbilityStrings.txt",
                "Units\\CampaignAbilityFunc.txt", "Units\\CampaignAbilityStrings.txt", "Units\\CampaignUnitFunc.txt", "Units\\CampaignUnitStrings.txt",
                "Units\\CampaignUpgradeFunc.txt", "Units\\CampaignUpgradeStrings.txt", "Units\\NeutralAbilityFunc.txt", "Units\\NeutralAbilityStrings.txt",
                "Units\\NeutralUnitFunc.txt", "Units\\NeutralUnitStrings.txt", "Units\\NeutralUpgradeFunc.txt", "Units\\NeutralUpgradeStrings.txt",
                "Units\\CommandFunc.txt", "Units\\CommandStrings.txt", "Units\\MiscData.txt", "Units\\MiscGame.txt", "Units\\UnitGlobalStrings.txt",
                "Units\\ItemAbilityFunc.txt", "Units\\ItemAbilityStrings.txt", "Units\\Terrain.slk", "Doodads\\Doodads.slk", "Doodads\\DoodadMetaData.slk",
                "UI\\FrameDef\\UI\\FrameDef.toc", "UI\\war3skins.txt", "UI\\SoundInfo\\AbilitySounds.slk", "UI\\SoundInfo\\AnimSounds.slk",
                "UI\\SoundInfo\\UnitAckSounds.slk", "UI\\SoundInfo\\UISounds.slk", "UI\\SoundInfo\\AmbienceSounds.slk",
            };
            foreach (var race in new[] { "Human", "Orc", "Undead", "NightElf" })
            {
                foreach (var part in new[] { "Ability", "Unit", "Upgrade" })
                {
                    names.Add($"Units\\{race}{part}Func.txt");
                    names.Add($"Units\\{race}{part}Strings.txt");
                }
            }

            return names.ToArray();
        }
    }
}
