using System;
using System.Collections.Generic;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The lines of the log file and when it is next written.</summary>
        private readonly LogFile log = new LogFile();

        /// <summary>Shows a line on the screen of the local player.</summary>
        public void Print(string text)
        {
            Natives.DisplayTimedTextToPlayer(Natives.GetLocalPlayer(), 0.0f, 0.0f, 30.0f, text);
        }

        /// <summary>Shows a line to one player: the game shows it only on that player's machine.</summary>
        public void PrintTo(player player, string text, float seconds)
        {
            if (seconds < 0.0f)
            {
                Natives.DisplayTextToPlayer(player, 0.0f, 0.0f, text);
            }
            else
            {
                Natives.DisplayTimedTextToPlayer(player, 0.0f, 0.0f, seconds, text);
            }
        }

        /// <summary>Shows a chat line on the viewer's machine only, as the other player's.</summary>
        public void ShowChatTo(player viewer, player from, int channel, string line)
        {
            if (Natives.GetLocalPlayer() == viewer)
            {
                Natives.BlzDisplayChatMessage(from, channel, line);
            }
        }

        /// <summary>Shows a line to one player in the game's message text, in the error's colour, at the left edge of the game's error line and as low as a message goes: one line above it (seen 11-08).</summary>
        public void ErrorTo(player player, string text)
        {
            // The offset moves the whole message box; below 0 it stays at 0. Blank lines before the text only move it by
            // overflowing the box, and a message shown after it pushes it up (seen 11-08).
            Natives.DisplayTimedTextToPlayer(player, 0.52f, 0.0f, 2.0f, text.Colored(Color.TooltipGold));
        }

        /// <summary>Shows a line to every player: each machine shows it to its own player.</summary>
        public void PrintToAll(string text, float seconds)
        {
            PrintTo(Natives.GetLocalPlayer(), text, seconds);
        }

        /// <summary>Adds a line to the log, and rewrites the log file now or once the second since its last write is up.</summary>
        [InStep("keeps and writes this machine's own log file; only that file's writing reads what it keeps")]
        public void Log(string text)
        {
            if (log.Add(text, GameNow()))
            {
                WriteLog();
            }
        }

        /// <summary>Whether the log file is written at every line, rather than at most once a second.</summary>
        public bool LogAtOnce
        {
            get => log.AtOnce;
            set => log.AtOnce = value;
        }

        private void LogCheckAction()
        {
            if (log.Due(GameNow()))
            {
                WriteLog();
            }
        }

        private void WriteLog()
        {
            log.Written(GameNow());
            if (log.IndexDue)
            {
                Natives.PreloadGenClear();
                Natives.PreloadGenStart();
                Natives.Preload(log.IndexLine());
                Natives.PreloadGenEnd(LogFile.IndexPath);
                log.IndexWritten();
            }

            Natives.PreloadGenClear();
            Natives.PreloadGenStart();
            foreach (var line in log.Header)
            {
                Natives.Preload("\")\n" + line + "\n//");
            }

            foreach (var line in log.Lines)
            {
                Natives.Preload("\")\n" + line + "\n//");
            }

            Natives.PreloadGenEnd("Moonwell\\log.txt");
            if (log.Slot > 0)
            {
                // The texts stay until PreloadGenClear (game facts), so the ring's file gets the same lines.
                Natives.PreloadGenEnd(log.RingPath);
            }
        }

        /// <summary>
        /// Opens the log's ring of past games (decision 264), while the map loads: Preloader runs the index file, which stores
        /// the slot in a game cache, and the log opens with the map's name and this machine's date. A machine with no index
        /// makes the cache once more, so every machine makes as many handles.
        /// </summary>
        public void OpenLog(string mapName)
        {
            if (log.Slot > 0)
            {
                return;
            }

            Natives.Preloader(LogFile.IndexPath);
            var stored = Natives.GetStoredInteger(Natives.InitGameCache(LogFile.CacheName), "log", "next");
            if (stored == 0)
            {
                Natives.InitGameCache(LogFile.CacheName);
            }

            log.Open(stored, "Moonwell log: " + (mapName.Length > 0 ? mapName + ", " : string.Empty) + "started " + OsDate());
        }

        /// @CSharpLua.Template = "os.date('%Y-%m-%d %H:%M:%S')"
        private static string OsDate()
        {
            return string.Empty;
        }

        /// <summary>Sends a sharing message from this machine.</summary>
        public void SendSync(string text)
        {
            Natives.BlzSendSyncData(Sharing.Prefix, text);
        }

        /// <summary>One trigger for a player's sharing messages.</summary>
        public void ListenSync(player player)
        {
            var trigger = Natives.CreateTrigger();
            Natives.BlzTriggerRegisterPlayerSyncEvent(trigger, player, Sharing.Prefix, false);
            Natives.TriggerAddAction(trigger, SyncAction);
        }

        /// <summary>Listens for every chat line a person types (the empty text is in every line, as the event's text is not an exact match), for the chat commands and listeners.</summary>
        public void ListenChat(player player)
        {
            var trigger = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerChatEvent(trigger, player, "", false);
            Natives.TriggerAddAction(trigger, ChatAction);
        }

        /// <summary>Writes a player file: each piece a Preload line that puts it in the store ability's tooltips (FileText).</summary>
        public void WritePreload(string path, IReadOnlyList<string> pieces)
        {
            Natives.PreloadGenClear();
            Natives.PreloadGenStart();
            for (var i = 0; i < pieces.Count; i++)
            {
                Natives.Preload(FileText.Line(i, pieces[i]));
            }

            Natives.PreloadGenEnd(path);
        }

        /// <summary>Reads a player file: every tooltip of the store ability is set to a mark no piece holds, Preloader runs the file's lines, and the pieces are read until a mark.</summary>
        [InStep("writes and reads the tooltips of Moonwell's own store ability, which no unit shows and nothing else reads, as reading a file with Preloader needs, on this machine only")]
        public List<string>? ReadPreload(string path)
        {
            return ReadPreload(path, FileText.StoreId);
        }

        /// <summary>Writes a file's Preload texts as they are, one call each: a map's own layout, such as lines that set another ability's tooltips.</summary>
        public void WritePreloadTexts(string path, IReadOnlyList<string> texts)
        {
            Natives.PreloadGenClear();
            Natives.PreloadGenStart();
            for (var i = 0; i < texts.Count; i++)
            {
                Natives.Preload(texts[i]);
            }

            Natives.PreloadGenEnd(path);
        }

        /// <summary>Reads a file as <see cref="ReadPreload(string)"/> does, through the tooltips of another ability (null, reported in a development build, when the ability keeps one tooltip for all levels, as Ahea does: seen 12-11): every tooltip of the ability is set to a mark no piece holds first, so it should be one no unit shows.</summary>
        [InStep("writes and reads the tooltips of an ability of the map's own that nothing shows, as reading a file with Preloader needs, on this machine only")]
        public List<string>? ReadPreload(string path, string ability)
        {
            const string Mark = "\u0001";
            var store = ObjectTypes.FourCC(ability);
            Natives.BlzSetAbilityTooltip(store, "\u0002", 0);
            Natives.BlzSetAbilityTooltip(store, "\u0003", 1);
            // Seen 12-11: Ahea then reads "\u0002" at both levels (level 1 reads level 0's), AHbz each its own.
            if (Natives.BlzGetAbilityTooltip(store, 1) != "\u0003")
            {
                Dev.Report("PlayerFile.ReadPieces", ability + " keeps one tooltip for every level (as Ahea does), so the pieces of a file cannot be told apart: use an ability with a tooltip for each level, such as AHbz");
                return null;
            }

            for (var level = 0; level < 100; level++)
            {
                Natives.BlzSetAbilityTooltip(store, Mark, level);
                Natives.BlzSetAbilityExtendedTooltip(store, Mark, level);
            }

            Natives.Preloader(path);
            var pieces = new List<string>();
            for (var i = 0; i < FileText.MostPieces; i++)
            {
                var piece = i < 100 ? Natives.BlzGetAbilityTooltip(store, i) : Natives.BlzGetAbilityExtendedTooltip(store, i - 100);
                if (piece == Mark)
                {
                    break;
                }

                pieces.Add(piece);
            }

            return pieces.Count == 0 ? null : pieces;
        }

        private static void LoadedAction()
        {
            try
            {
                Inbound.GameLoaded();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Loaded", error);
            }
        }

        private static void SavingAction()
        {
            try
            {
                Inbound.GameSaving();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Saving", error);
            }
        }

        private static void ChatAction()
        {
            try
            {
                Inbound.ChatArrived(Natives.GetTriggerPlayer(), Natives.GetEventPlayerChatString());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Chat", error);
            }
        }

        private static void SyncAction()
        {
            try
            {
                Inbound.SyncArrived(Natives.GetTriggerPlayer(), Natives.BlzGetTriggerSyncData());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Share", error);
            }
        }
    }
}
