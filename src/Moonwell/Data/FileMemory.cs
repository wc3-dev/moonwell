using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// What this machine last wrote to each player file path in this game, kept for the paths the game's Preloader has read: it reads
    /// a path once a game (game facts, 11-08), so a read of a path read before gives what the file held then, also after the map wrote it.
    /// Written here, a read of the path gives the last text written, without Preloader. A path no read has met is not kept (its first
    /// read is the file as it is), nor one written before the machine knows it is in no replay and its write waits.
    /// </summary>
    internal static class FileMemory
    {
        /// <summary>The paths Preloader has been asked to read in this game, by <see cref="Key"/>.</summary>
        [InStep("only the machine of the player a file is on reads or writes it (Write, WriteAs and WriteTexts run for that player's machine alone, and Read, ReadPieces and ReadAs, and the reader of ReadFile, run inside Local.For on it); the set decides only whether this machine keeps a write for its own later read, and a read of a path it has marked goes to this machine's Preloader, so no handle, message or branch of the other machines depends on it, and what one machine shares goes through the sync message ReadFile makes; Reset empties it on every machine")]
        private static HashSet<string> read = new HashSet<string>();

        /// <summary>The pieces last written to a path read before, by <see cref="Key"/>, with the ability whose tooltips they set.</summary>
        [InStep("only the machine of the player a file is on writes it, and only that machine's Read, ReadPieces, ReadAs or the reader of ReadFile gives it back, inside Local.For; the other machines hold none and never read it, and what the reader shares goes through the sync message ReadFile makes; Reset empties it on every machine")]
        private static Dictionary<string, Written> written = new Dictionary<string, Written>();

        /// <summary>A write the memory holds: the ability whose tooltips its pieces set, and the pieces.</summary>
        private sealed class Written
        {
            internal string Ability = "";
            internal List<string> Pieces = new List<string>();
        }

        /// <summary>Forgets every path read and written; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            read = new HashSet<string>();
            written = new Dictionary<string, Written>();
        }

        /// <summary>The key a path is kept under: the game finds a file in any case, and / is \.</summary>
        private static string Key(string path)
        {
            return path.Replace('/', '\\').ToLower();
        }

        /// <summary>Keeps a write of pieces that set the tooltips of an ability, when the path has been read already or the write is held back (Preloader would give a text older than it); otherwise there is nothing to keep, as the first read of the path is the file as written.</summary>
        internal static void Wrote(string path, string ability, IReadOnlyList<string> pieces)
        {
            var key = Key(path);
            if (!read.Contains(key) && ReplayGuard.MayWrite)
            {
                written.Remove(key);
                return;
            }

            var kept = new Written();
            kept.Ability = ability;
            kept.Pieces = new List<string>(pieces);
            written[key] = kept;
        }

        /// <summary>Forgets what a path was last written with, for a write of texts as they are, which are not pieces of an ability's tooltips: a later read goes to Preloader.</summary>
        internal static void WroteTexts(string path)
        {
            written.Remove(Key(path));
        }

        /// <summary>The pieces of a file as the world's ReadPreload gives them, a copy: the last written when this machine wrote the path after a read, else what Preloader gives, which marks the path as read. Null when there are none.</summary>
        internal static List<string>? Pieces(string path, string ability)
        {
            var key = Key(path);
            // Ahea keeps one tooltip for every level: the world's read says so, and gives null.
            if (ability != "Ahea" && written.TryGetValue(key, out var kept))
            {
                return kept.Ability == ability ? new List<string>(kept.Pieces) : null;
            }

            read.Add(key);
            return Runtime.World.ReadPreload(path, ability);
        }
    }
}
