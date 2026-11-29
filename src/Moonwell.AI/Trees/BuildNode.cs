using System;

namespace Moonwell.AI
{
    /// <summary>
    /// Builds a building at a place read at the start, through the unit's brain: Running while the unit goes there and while
    /// the building is raised, Succeeded once it is finished. A builder found idle with nothing laid down is sent once more,
    /// then the node fails. Failed too for a refused order, a builder idle just after it (too little gold), a building
    /// cancelled or destroyed, and a dead or removed unit.
    /// </summary>
    internal sealed class BuildNode : Node
    {
        /// <summary>The type to build.</summary>
        private readonly int type;

        /// <summary>Gives the place's x, read at the start.</summary>
        private readonly Func<float> x;

        /// <summary>Gives the place's y, read at the start.</summary>
        private readonly Func<float> y;

        /// <summary>The place read at this run's first pass.</summary>
        private float toX;

        /// <summary>The place read at this run's first pass.</summary>
        private float toY;

        /// <summary>Whether the place was read in this run.</summary>
        private bool read;

        /// <summary>The site of this run's order; null before it was given.</summary>
        private Site? site;

        /// <summary>Whether the builder was found idle with nothing laid down and sent once more in this run.</summary>
        private bool retried;

        /// <summary>Builds a type at the place two functions give.</summary>
        internal BuildNode(int type, Func<float> x, Func<float> y)
        {
            this.type = type;
            this.x = x;
            this.y = y;
        }

        /// <summary>Starts with no site.</summary>
        protected override void Start()
        {
            read = false;
            site = null;
            retried = false;
        }

        /// <summary>Reads the place at the first pass, then asks the brain to build there at every pass: the brain sends the order, drops its repeats, and sends a builder that left the unfinished building back to it.</summary>
        protected override Status Run()
        {
            var unit = Unit;
            if (site != null && site.Done)
            {
                // Before the unit is asked: an ancient's wisp is used up as its building is finished (seen 11-29).
                return Status.Succeeded;
            }

            if (unit == null || !unit.IsAlive)
            {
                return Status.Failed;
            }

            if (!read)
            {
                read = true;
                toX = x();
                toY = y();
            }

            if (site != null)
            {
                if (site.Lost || (retried && IsIdleWithNothing(unit)))
                {
                    return Status.Failed;
                }

                retried = retried || IsIdleWithNothing(unit);
            }

            var brain = tree!.unitBrain!;
            if (!brain.Build(type, toX, toY))
            {
                return Status.Failed;
            }

            site = brain.site;
            if (site == null || !site.Is(type, toX, toY))
            {
                // Boarding a transport, it was sent nothing: the next pass asks again.
                site = null;
                return Status.Running;
            }

            if (site.Done)
            {
                return Status.Succeeded;
            }

            return IsIdleWithNothing(unit) ? Status.Failed : Status.Running;
        }

        /// <summary>Whether nothing is laid down yet and the unit carries out no order.</summary>
        private bool IsIdleWithNothing(Unit unit)
        {
            return site!.Building == null && Runtime.World.CurrentOrderOf(unit.Handle) == 0;
        }
    }
}
