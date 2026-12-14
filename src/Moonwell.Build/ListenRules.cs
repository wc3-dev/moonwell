#if !MOONWELL_LUA

namespace Moonwell.Build
{
    /// <summary>
    /// One rule of "the map reads X, so the runtime must listen for Y from the start": a Moonwell type, the members of it whose
    /// reference in a map's code counts as a read, and the <c>Runtime</c> method that starts the listen.
    /// </summary>
    internal sealed class ListenRule
    {
        /// <summary>Makes a rule.</summary>
        /// <param name="type">The name of the Moonwell class (of namespace Moonwell) the members belong to.</param>
        /// <param name="members">The member names (a property's getter as get_Name) whose reference counts as a read.</param>
        /// <param name="method">The name of the <c>Runtime</c> method, without parameters, that starts the listen.</param>
        internal ListenRule(string type, string[] members, string method)
        {
            Type = type;
            Members = members;
            Method = method;
        }

        /// <summary>The name of the Moonwell class the members belong to.</summary>
        internal string Type { get; }

        /// <summary>The member names whose reference counts as a read.</summary>
        internal string[] Members { get; }

        /// <summary>The name of the <c>Runtime</c> method that starts the listen.</summary>
        internal string Method { get; }
    }

    /// <summary>
    /// The rule of what a map's code reads that only a listen from the start fills, written once: the build writes a call for each
    /// row a map's code (and its own libraries') reads, and the simulation makes the same calls (it throws for a row it does not
    /// know, so a new row fails its tests until it is handled). Spending (Player.GoldSpent, Player.LumberSpent) is not a row: it
    /// is written with the loading, not the installs, and a simulation always watches it.
    /// </summary>
    internal static class ListenRules
    {
        /// <summary>The rows, in the order the build writes their calls.</summary>
        internal static readonly ListenRule[] Rows = new ListenRule[]
        {
            // A unit's last orders: only listening for every unit's orders fills them, order events coming for every order of every unit.
            new ListenRule("Unit", new[] { "get_LastOrder", "Reissue" }, "ListenForOrders"),

            // A player's selection.
            new ListenRule("Player", new[] { "get_Selection" }, "ListenForSelection"),

            // A unit's transport or cargo: loads and unloads.
            new ListenRule("Unit", new[] { "get_Transport", "get_Cargo" }, "ListenForTransports"),

            // Whether a unit is under construction: only listening for constructions from the start has it right for the map's first building.
            new ListenRule("Unit", new[] { "get_IsUnderConstruction" }, "ListenForConstruction"),

            // A unit's summoner or summons: the game's summons.
            new ListenRule("Unit", new[] { "get_Summoner", "get_Summons" }, "ListenForSummons"),
        };
    }
}
#endif
