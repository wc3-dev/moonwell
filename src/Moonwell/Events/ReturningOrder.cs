namespace Moonwell
{
    /// <summary>
    /// An order a unit was on when code queued another in front of it (seen 12-05): the game gives it back, with its event, once the
    /// queued one is done. Kept so that event can count as from code when the order was.
    /// </summary>
    internal sealed class ReturningOrder
    {
        /// <summary>Notes an order the unit was on. <paramref name="build"/> is for a Build, whose place the game snaps to its grid, so only its id is compared.</summary>
        internal ReturningOrder(int id, OrderKind kind, float x, float y, widget? target, bool fromCode, bool build, int readId = 0)
        {
            Id = id;
            ReadId = readId == 0 ? id : readId;
            Kind = kind;
            X = x;
            Y = y;
            Target = target;
            FromCode = fromCode;
            Build = build;
        }

        /// <summary>The game's number of the order; for a Build, the building type's id.</summary>
        internal int Id { get; }

        /// <summary>The number the game read as the unit's order, when not the one given: move for a smart it carries out as one; else Id.</summary>
        internal int ReadId { get; }

        /// <summary>Whether it was given to nothing, a place or a target.</summary>
        internal OrderKind Kind { get; }

        /// <summary>The place of a place order; for a Build, the place asked for.</summary>
        internal float X { get; }

        /// <summary>The y, as X.</summary>
        internal float Y { get; }

        /// <summary>The target of a target order; null for the others.</summary>
        internal widget? Target { get; }

        /// <summary>Whether the unit's last order heard was from code when the queued one went in front.</summary>
        internal bool FromCode { get; }

        /// <summary>Whether it is a Build, whose tracking the queued order ended and its return takes up again.</summary>
        internal bool Build { get; }

        /// <summary>The most a place may differ, on each axis, between the order and its event.</summary>
        private const float PlaceTolerance = 1.0f;

        /// <summary>Whether an order event is this order coming back: the id given or the one the game read, and for a target order the same target, for a place order the same place within a unit, for one with neither nothing more.</summary>
        internal bool Matches(int id, OrderKind kind, float x, float y, widget? target)
        {
            if (id != Id && id != ReadId)
            {
                return false;
            }

            if (Build)
            {
                return true;
            }

            if (kind != Kind)
            {
                return false;
            }

            if (kind == OrderKind.Target)
            {
                return target != null && target == Target;
            }

            if (kind == OrderKind.Place)
            {
                var dx = x - X;
                var dy = y - Y;
                return dx >= -PlaceTolerance && dx <= PlaceTolerance && dy >= -PlaceTolerance && dy <= PlaceTolerance;
            }

            return true;
        }
    }
}
