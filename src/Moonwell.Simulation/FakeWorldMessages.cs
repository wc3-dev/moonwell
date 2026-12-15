using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's messages, chat, sync and files, as IWorldMessages declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Records a line printed on the screen.</summary>
        public void Print(string text)
        {
            Printed.Add(text);
        }

        /// <summary>Records a line printed to one player.</summary>
        public void PrintTo(player player, string text, float seconds)
        {
            PrintedSlots.Add(SlotOf(player));
            PrintedTexts.Add(text);
            PrintedSeconds.Add(seconds);
        }

        /// <summary>Records a chat line shown to a viewer as another player's.</summary>
        public void ShowChatTo(player viewer, player from, int channel, string line)
        {
            ShownChats.Add(SlotOf(viewer) + ", " + SlotOf(from) + ", " + channel + ": " + line);
        }

        /// <summary>Records an error line shown to one player, as "error: " and its text.</summary>
        public void ErrorTo(player player, string text)
        {
            PrintedSlots.Add(SlotOf(player));
            PrintedTexts.Add("error: " + text);
            PrintedSeconds.Add(2.0f);
        }

        /// <summary>Records a line printed to everyone.</summary>
        public void PrintToAll(string text, float seconds)
        {
            PrintedSlots.Add(-1);
            PrintedTexts.Add(text);
            PrintedSeconds.Add(seconds);
        }

        /// <summary>Whether the log file is written at every line; true until set, as in a development build.</summary>
        public bool LogAtOnce { get; set; } = true;

        /// <summary>Records a line appended to the log.</summary>
        public void Log(string text)
        {
            Logged.Add(text);
        }

        /// <summary>Whether a path is read once a game, as the game's Preloader reads it: the first read of a path on a machine keeps what it found, and a later read of that path gives the same whatever was written to the path since, by the map or by a test (<c>sim.WriteFile</c>, <c>Files</c>). True until set. Moonwell's own reads of its files give what the map last wrote, so this shows in a read through <c>PlayerFile.WriteTexts</c> and <c>ReadPieces</c> and in a file a test puts in place after a read.</summary>
        public bool PreloaderReadsOnce { get; set; } = true;

        /// <summary>What a machine's first read of a path found: the pieces and the texts as they were then.</summary>
        private sealed class PreloadedFile
        {
            internal Dictionary<string, List<string>> Files = new Dictionary<string, List<string>>();
            internal Dictionary<string, List<string>> RawFiles = new Dictionary<string, List<string>>();
        }

        /// <summary>The first reads, by the machine's slot and the path in lower case.</summary>
        private readonly Dictionary<string, PreloadedFile> preloaded = new Dictionary<string, PreloadedFile>();

        /// <summary>Keeps a player file's pieces, replacing the file: the game has one file at a path, whichever call wrote it last.</summary>
        public void WritePreload(string path, IReadOnlyList<string> pieces)
        {
            Forget(path);
            Files[path] = new List<string>(pieces);
        }

        /// <summary>Keeps a file's pieces on the machine of the person in a slot, replacing the file there.</summary>
        internal void WritePreloadAs(int slot, string path, IReadOnlyList<string> pieces)
        {
            var here = LocalSlot;
            LocalSlot = slot - MachineShift;
            try
            {
                WritePreload(path, pieces);
            }
            finally
            {
                LocalSlot = here;
            }
        }

        /// <summary>The key a path is kept under in a store of files, found as Windows finds a file; null when there is none.</summary>
        internal static string? FileKey(Dictionary<string, List<string>> store, string path)
        {
            return KeyOf(store, path);
        }

        /// <summary>A copy of a player file's pieces; null when there is none. The game reads them through Moonwell's own store ability, so a file written through another ability has none.</summary>
        public List<string>? ReadPreload(string path)
        {
            return ReadPreload(path, "AMWf");
        }

        /// <summary>
        /// The key a path is kept under in a store, found as Windows finds a file: in any case, with / and \ the same; null when
        /// the store has none.
        /// </summary>
        private static string? KeyOf(Dictionary<string, List<string>> store, string path)
        {
            var wanted = path.Replace('/', '\\').ToLower();
            foreach (var key in store.Keys)
            {
                if (key.Replace('/', '\\').ToLower() == wanted)
                {
                    return key;
                }
            }

            return null;
        }

        /// <summary>Drops the file at a path from both stores, as writing a file over it does.</summary>
        private void Forget(string path)
        {
            var kept = KeyOf(Files, path);
            if (kept != null)
            {
                Files.Remove(kept);
            }

            var raw = KeyOf(RawFiles, path);
            if (raw != null)
            {
                RawFiles.Remove(raw);
            }
        }

        /// <summary>Keeps a file's Preload texts as they are, replacing the file.</summary>
        public void WritePreloadTexts(string path, IReadOnlyList<string> texts)
        {
            Forget(path);
            RawFiles[path] = new List<string>(texts);
        }

        /// <summary>
        /// A file's pieces read through an ability's tooltips, as the game does: each kept text that sets a tooltip of the ability
        /// (<c>call BlzSetAbilityTooltip('A000', "piece", 3)</c>) puts its piece at its level, the extended tooltips after the
        /// first 100; the pieces are read from the first until one is missing. An ability that keeps one tooltip for every level (Ahea) reads null, reported in a development build, as the game's reader does. A file the runtime wrote sets only the store
        /// ability's tooltips, so it is its own pieces for that ability and nothing for another. Null when there is no file or no piece.
        /// </summary>
        public List<string>? ReadPreload(string path, string ability)
        {
            // shortcut: only Ahea is known to keep one tooltip for every level (seen 12-11); the object data of other abilities is not read, and the Lua build has none, so any other ability reads as one with a tooltip for each level.
            if (ability == "Ahea")
            {
                Dev.Report("PlayerFile.ReadPieces", ability + " keeps one tooltip for every level (as Ahea does), so the pieces of a file cannot be told apart: use an ability with a tooltip for each level, such as AHbz");
                return null;
            }

            var files = Files;
            var raws = RawFiles;
            if (PreloaderReadsOnce)
            {
                // A path is read once a game: what the first read found is what every read of it finds, whatever is written after it.
                var seen = (LocalSlot + MachineShift) + "|" + path.Replace('/', '\\').ToLower();
                if (!preloaded.TryGetValue(seen, out var first))
                {
                    var writtenFirst = KeyOf(Files, path);
                    var rawFirst = KeyOf(RawFiles, path);
                    if (writtenFirst != null || rawFirst != null)
                    {
                        first = new PreloadedFile();
                        first.Files = new Dictionary<string, List<string>>();
                        first.RawFiles = new Dictionary<string, List<string>>();
                        if (writtenFirst != null)
                        {
                            first.Files[writtenFirst] = new List<string>(Files[writtenFirst]);
                        }

                        if (rawFirst != null)
                        {
                            first.RawFiles[rawFirst] = new List<string>(RawFiles[rawFirst]);
                        }

                        preloaded[seen] = first;
                    }
                }

                if (first != null)
                {
                    files = first.Files;
                    raws = first.RawFiles;
                }
            }

            var writtenKey = KeyOf(files, path);
            if (writtenKey != null)
            {
                return ability == "AMWf" ? new List<string>(files[writtenKey]) : null;
            }

            var rawKey = KeyOf(raws, path);
            if (rawKey == null)
            {
                return null;
            }

            var texts = raws[rawKey];

            var set = new Dictionary<int, string>();
            foreach (var text in texts)
            {
                foreach (var (call, offset) in new[] { ("BlzSetAbilityTooltip('", 0), ("BlzSetAbilityExtendedTooltip('", 100) })
                {
                    var head = call + ability + "', \"";
                    var at = text.IndexOf(head, StringComparison.Ordinal);
                    var end = text.LastIndexOf("\", ", StringComparison.Ordinal);
                    if (at < 0 || end < at + head.Length)
                    {
                        continue;
                    }

                    var level = text.Substring(end + 3).TrimEnd('\n', '/', ')');
                    if (int.TryParse(level, out var number))
                    {
                        set[offset + number] = text.Substring(at + head.Length, end - at - head.Length);
                    }
                }
            }

            var pieces = new List<string>();
            while (set.TryGetValue(pieces.Count, out var piece))
            {
                pieces.Add(piece);
            }

            return pieces.Count == 0 ? null : pieces;
        }

        /// <summary>Records a sharing message this machine sends; the next Advance delivers it as the local player's.</summary>
        public void SendSync(string text)
        {
            SentSync.Add(text);
            pendingSync.Add(text);
            pendingSyncSlots.Add(LocalSlot + MachineShift);
        }

        /// <summary>Records a sharing message another person's machine sends; the next Advance delivers it as theirs, as the game delivers it a moment later. It is not in SentSync, which is this machine's.</summary>
        public void SendSyncFrom(int slot, string text)
        {
            pendingSync.Add(text);
            pendingSyncSlots.Add(slot);
        }

        /// <summary>Records that a player's sharing messages are listened for.</summary>
        public void ListenSync(player player)
        {
            ListenedSync.Add(SlotOf(player));
        }

        /// <summary>Records that a person's chat lines are listened for.</summary>
        public void ListenChat(player player)
        {
            ListenedChat.Add(SlotOf(player));
        }
    }
}
