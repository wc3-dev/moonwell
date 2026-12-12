using System.Collections.Generic;

namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Shows a line on every player's screen.</summary>
        void Print(string text);

        /// <summary>Shows a line to one player, for the seconds, or for the game's own time when the seconds are below 0.</summary>
        void PrintTo(player player, string text, float seconds);

        /// <summary>Shows a chat line to a viewer as sent by another player, in a channel (BlzDisplayChatMessage), on the viewer's machine only.</summary>
        void ShowChatTo(player viewer, player from, int channel, string line);

        /// <summary>Shows a line to every player, for the seconds, or for the game's own time when the seconds are below 0.</summary>
        void PrintToAll(string text, float seconds);

        /// <summary>Shows a line to one player in the error's colour, just above where the game shows its errors, for two seconds.</summary>
        void ErrorTo(player player, string text);

        /// <summary>Appends a line to CustomMapData\Moonwell\log.txt.</summary>
        void Log(string text);

        /// <summary>Whether the log file is written at every line, rather than at most once a second.</summary>
        bool LogAtOnce { get; set; }

        /// <summary>Sends a sharing message from this machine to every machine; at most 255 bytes arrive.</summary>
        void SendSync(string text);

        /// <summary>Starts delivering a player's sharing messages to Inbound; called once per player.</summary>
        void ListenSync(player player);

        /// <summary>Starts delivering a person's chat lines, every one, to Inbound; called once per person.</summary>
        void ListenChat(player player);

        /// <summary>Writes a player file's pieces with Preload, replacing the file at the path in CustomMapData.</summary>
        void WritePreload(string path, IReadOnlyList<string> pieces);

        /// <summary>The pieces of the file at the path in CustomMapData, read with Preloader; null when there is none.</summary>
        List<string>? ReadPreload(string path);

        /// <summary>Writes a file's Preload texts as they are, one call each, replacing the file at the path in CustomMapData.</summary>
        void WritePreloadTexts(string path, IReadOnlyList<string> texts);

        /// <summary>The pieces of the file at the path in CustomMapData, read with Preloader from the tooltips of an ability of the map's own, given by its id; null when there is none.</summary>
        List<string>? ReadPreload(string path, string ability);
    }
}
