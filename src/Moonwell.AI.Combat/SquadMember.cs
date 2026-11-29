namespace Moonwell.AI.Combat
{
    /// <summary>What a squad keeps of one of its units.</summary>
    internal sealed class SquadMember
    {
        /// <summary>The unit.</summary>
        internal readonly Unit Unit;

        /// <summary>Whether it has a spot.</summary>
        internal bool HasSpot;

        /// <summary>Its spot around the squad's place.</summary>
        internal Vector2 Spot;

        /// <summary>The point of the squad's route it heads for; at the last, its spot.</summary>
        internal int Next;

        /// <summary>How far it has left, as last counted.</summary>
        internal float Left;

        /// <summary>Whether it waits for those behind.</summary>
        internal bool Waits;

        /// <summary>Whether it is as near where it goes as it gets, short of it, so no one waits for it.</summary>
        internal bool Stuck;

        /// <summary>Where it got stuck.</summary>
        internal Vector2 StuckAt;

        /// <summary>The game's seconds when it got stuck, or was last tried again.</summary>
        internal float StuckTime;

        /// <summary>The order the squad's Order last gave it; null for none.</summary>
        internal string? Sent;

        /// <summary>Where the squad's Order last sent it.</summary>
        internal Vector2 SentTo;

        /// <summary>Whether the squad's Order sent it again, idle short of where it goes.</summary>
        internal bool Retried;

        /// <summary>Where it stood when it was sent again.</summary>
        internal Vector2 RetriedAt;

        /// <summary>A member of a squad.</summary>
        internal SquadMember(Unit unit)
        {
            Unit = unit;
        }

        /// <summary>Forgets all but the unit, for a new place.</summary>
        internal void Clear()
        {
            HasSpot = false;
            Next = 0;
            Left = 0f;
            Waits = false;
            Stuck = false;
            Sent = null;
            Retried = false;
        }
    }
}
