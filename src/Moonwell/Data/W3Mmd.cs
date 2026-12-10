using System.Collections.Generic;
using System.Text;

namespace Moonwell
{
    /// <summary>A player's result for W3MMD.</summary>
    public enum W3MmdFlag
    {
        /// <summary>The player won ("winner").</summary>
        Winner,

        /// <summary>The player lost ("loser").</summary>
        Loser,

        /// <summary>The player drew ("draw").</summary>
        Draw,

        /// <summary>The player left before the end ("leaver").</summary>
        Leaver,

        /// <summary>The player was only practising, and the result is not counted ("practicing").</summary>
        Practicing,
    }

    /// <summary>The type of a W3MMD variable.</summary>
    public enum W3MmdType
    {
        /// <summary>A whole number ("int").</summary>
        Integer,

        /// <summary>A real number ("real").</summary>
        Real,

        /// <summary>A text ("string").</summary>
        Text,
    }

    /// <summary>Which way a W3MMD variable is better.</summary>
    public enum W3MmdGoal
    {
        /// <summary>No better or worse ("none").</summary>
        None,

        /// <summary>Higher is better ("high").</summary>
        High,

        /// <summary>Lower is better ("low").</summary>
        Low,
    }

    /// <summary>What a W3MMD reader should do with a variable.</summary>
    public enum W3MmdSuggest
    {
        /// <summary>Nothing in particular ("none").</summary>
        None,

        /// <summary>Keep a record of it ("track").</summary>
        Track,

        /// <summary>Put it on a leaderboard ("leaderboard").</summary>
        Leaderboard,
    }

    /// <summary>
    /// Match results for W3MMD, the message format a map writes into a game cache for the match's replay to carry: who won, who
    /// lost, each player's numbers, and events. A call builds one message line and <see cref="Messages"/> keeps it, so a
    /// test reads what a map reported with no game; it goes into the cache <c>MMD.Dat</c> as the text under the mission
    /// <c>MMD.Dat</c> and the key <c>msg:N</c> (N counting from 0 in the order sent), and each is synced
    /// (<see cref="GameCache.Sync"/>), by every machine alike, as W3MMD asks. The first message starts it: it sends
    /// <c>init version 0 1</c> and an <c>init pid</c> line for each person.
    /// <para>
    /// Not checked against a W3MMD reader or in the game: the version numbers, the keys beside <c>msg:N</c> that a reader's
    /// own checks use (a checksum of each message, as the original library writes), and whether a reader takes the message
    /// forms below as spelled. The message lines are the format's core (<c>init</c>, <c>DefVarP</c>, <c>VarP</c>, <c>FlagP</c>,
    /// <c>DefEvent</c>, <c>Event</c>, <c>custom</c>); the original library's message queue (it spreads messages over time to
    /// keep within what a game takes) is not copied, so many messages sent at once are sent at once.
    /// </para>
    /// </summary>
    public static class W3Mmd
    {
        /// <summary>The file name of the cache and the mission its messages are stored under.</summary>
        public const string Mission = "MMD.Dat";

        private static GameCache? cache;
        private static List<string> messages = new List<string>();

        /// <summary>Every message line sent since the game started (or the last <see cref="Reset"/>), in order: what a test reads.</summary>
        public static IReadOnlyList<string> Messages => messages;

        /// <summary>The cache the messages go into; null until the first message.</summary>
        public static GameCache? Cache => cache;

        /// <summary>Forgets what was sent and opens the cache again at the next message. The runtime's reset calls it.</summary>
        public static void Reset()
        {
            cache = null;
            messages = new List<string>();
        }

        /// <summary>Defines a variable every player has: its name, its type, which way is better and what a reader should do with it. Send it before the first <see cref="SetVariable(Player, string, float)"/> of it.</summary>
        [ChangesState]
        public static void DefineVariable(string name, W3MmdType type, W3MmdGoal goal = W3MmdGoal.None, W3MmdSuggest suggest = W3MmdSuggest.None)
        {
            Send("DefVarP " + Pack(name) + " " + TypeText(type) + " " + GoalText(goal) + " " + SuggestText(suggest));
        }

        /// <summary>Sets a player's whole-number variable.</summary>
        [ChangesState]
        public static void SetVariable(Player player, string name, int value)
        {
            Send("VarP " + player.Slot + " " + Pack(name) + " = " + value);
        }

        /// <summary>Sets a player's real-number variable.</summary>
        [ChangesState]
        public static void SetVariable(Player player, string name, float value)
        {
            Send("VarP " + player.Slot + " " + Pack(name) + " = " + Number(value));
        }

        /// <summary>Sets a player's text variable.</summary>
        [ChangesState]
        public static void SetVariable(Player player, string name, string value)
        {
            Send("VarP " + player.Slot + " " + Pack(name) + " = " + Pack(value));
        }

        /// <summary>Adds an amount (negative to take away) to a player's number variable.</summary>
        [ChangesState]
        public static void AddToVariable(Player player, string name, float amount)
        {
            Send("VarP " + player.Slot + " " + Pack(name) + " += " + Number(amount));
        }

        /// <summary>Marks a player's result.</summary>
        [ChangesState]
        public static void SetFlag(Player player, W3MmdFlag flag)
        {
            Send("FlagP " + player.Slot + " " + FlagText(flag));
        }

        /// <summary>Defines an event: its name and the format a reader shows it by, with <c>{0}</c>, <c>{1}</c> for the arguments of <see cref="Event"/>.</summary>
        [ChangesState]
        public static void DefineEvent(string name, int arguments, string format)
        {
            Send("DefEvent " + Pack(name) + " " + arguments + " " + Pack(format));
        }

        /// <summary>Reports an event defined with <see cref="DefineEvent"/>, with its arguments.</summary>
        [ChangesState]
        public static void Event(string name, params string[] arguments)
        {
            var line = new StringBuilder("Event ").Append(Pack(name));
            for (var i = 0; i < arguments.Length; i++)
            {
                line.Append(' ').Append(Pack(arguments[i]));
            }

            Send(line.ToString());
        }

        /// <summary>Sends a line of the map's own, which a reader that knows it can take: <c>custom</c> and the text.</summary>
        [ChangesState]
        public static void Custom(string text)
        {
            Send("custom " + Pack(text));
        }

        /// <summary>Sends a message line, starting W3MMD first when it has not started.</summary>
        private static void Send(string line)
        {
            if (cache == null)
            {
                Start();
            }

            Put(line);
        }

        private static void Start()
        {
            cache = GameCache.Open(Mission);
            Put("init version 0 1");
            var users = Player.Users;
            for (var i = 0; i < users.Count; i++)
            {
                Put("init pid " + users[i].Slot + " " + Pack(users[i].Name));
            }
        }

        private static void Put(string line)
        {
            var key = "msg:" + messages.Count;
            messages.Add(line);
            cache!.StoreString(Mission, key, line);
            cache.Sync(Mission, key, CacheKind.String);
        }

        // A name or text as one word: a backslash and a space are each marked with a backslash before them.
        private static string Pack(string text)
        {
            return text.Replace("\\", "\\\\").Replace(" ", "\\ ");
        }

        private static string Number(float value)
        {
            return value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string TypeText(W3MmdType type)
        {
            return type == W3MmdType.Integer ? "int" : type == W3MmdType.Real ? "real" : "string";
        }

        private static string GoalText(W3MmdGoal goal)
        {
            return goal == W3MmdGoal.High ? "high" : goal == W3MmdGoal.Low ? "low" : "none";
        }

        private static string SuggestText(W3MmdSuggest suggest)
        {
            return suggest == W3MmdSuggest.Track ? "track" : suggest == W3MmdSuggest.Leaderboard ? "leaderboard" : "none";
        }

        private static string FlagText(W3MmdFlag flag)
        {
            return flag == W3MmdFlag.Winner ? "winner" : flag == W3MmdFlag.Loser ? "loser" : flag == W3MmdFlag.Draw ? "draw" : flag == W3MmdFlag.Leaver ? "leaver" : "practicing";
        }
    }
}
