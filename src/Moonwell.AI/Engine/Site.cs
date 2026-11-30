using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.AI
{
    /// <summary>
    /// What became of a build order a unit brain gave (J54): the building laid down for it, and whether it is finished. The
    /// game's construction event doesn't say who builds, so a construction's start is matched to the site of its type,
    /// place and player whose builder is nearest and still reads the order (it does inside the event, for every race; probe
    /// 11-29).
    /// </summary>
    internal sealed class Site
    {
        /// <summary>The game the sites below are in; a runtime reset makes another, and they are forgotten.</summary>
        private static Game? game;

        /// <summary>The sites with no building yet or one not finished, in the order they were opened.</summary>
        private static readonly List<Site> open = new List<Site>();

        /// <summary>The brain that gave the order.</summary>
        private readonly UnitBrain brain;

        /// <summary>The type to build.</summary>
        private readonly int type;

        /// <summary>The place asked for.</summary>
        private readonly float x;

        /// <summary>The place asked for.</summary>
        private readonly float y;

        /// <summary>The builder's owner when the order was given.</summary>
        private readonly Player owner;

        /// <summary>The building laid down; null before.</summary>
        internal Unit? Building;

        /// <summary>Whether the building was finished.</summary>
        internal bool Done;

        private Site(UnitBrain brain, int type, float x, float y)
        {
            this.brain = brain;
            this.type = type;
            this.x = x;
            this.y = y;
            owner = brain.Unit.Owner;
        }

        /// <summary>Whether the building was laid down and is dead or gone: cancelled or destroyed.</summary>
        internal bool Lost => Building != null && !Building.IsAlive;

        /// <summary>Opens a site for an order the brain is about to give; the first listens for constructions.</summary>
        internal static Site Open(UnitBrain brain, int type, float x, float y)
        {
            if (game != Game.Instance)
            {
                game = Game.Instance;
                open.Clear();
                Events.ConstructionListener = Constructed;
                Events.Listen(GameEvent.Construction);
            }

            for (var i = open.Count - 1; i >= 0; i--)
            {
                if (open[i].IsOver)
                {
                    open.RemoveAt(i);
                }
            }

            var site = new Site(brain, type, x, y);
            open.Add(site);
            return site;
        }

        /// <summary>Whether a build order asks for this site again: the same type at a place within 32 of it, for the same owner, its building not lost.</summary>
        internal bool Is(int otherType, float otherX, float otherY)
        {
            return type == otherType && UnitBrain.IsSamePlace(x, y, otherX, otherY) && brain.Unit.Owner == owner && !Lost;
        }

        /// <summary>Whether nothing more is to be heard of the site: its brain ended or went on to another before a building was laid down, or the building is lost.</summary>
        private bool IsOver => Building == null ? brain.HasEnded || brain.site != this : Lost;

        /// <summary>A construction started or finished: the start gives its site the building, and the finish marks it done. A cancel's building is dead, which Lost reads.</summary>
        private static void Constructed(Unit building, int kind)
        {
            if (game != Game.Instance)
            {
                return;
            }

            if (kind == Constructing.Started)
            {
                var site = For(building);
                if (site != null)
                {
                    site.Building = building;
                }
            }
            else if (kind == Constructing.Finished)
            {
                for (var i = open.Count - 1; i >= 0; i--)
                {
                    if (open[i].Building == building)
                    {
                        open[i].Done = true;
                        open.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>The site a building is laid down for; null for none. The grid moves a building less than 64 each way from the place asked.</summary>
        private static Site? For(Unit building)
        {
            Site? best = null;
            var bestDistance = 0f;
            for (var i = 0; i < open.Count; i++)
            {
                var site = open[i];
                if (site.Building != null || site.IsOver || site.type != building.TypeId || site.owner != building.Owner
                    || Math.Abs(building.X - site.x) >= 64f || Math.Abs(building.Y - site.y) >= 64f)
                {
                    continue;
                }

                var builder = site.brain.Unit;
                if (builder.IsGone || Runtime.World.CurrentOrderOf(builder.Handle) != site.type)
                {
                    continue;
                }

                var dx = builder.X - building.X;
                var dy = builder.Y - building.Y;
                var distance = dx * dx + dy * dy;
                if (best == null || distance < bestDistance)
                {
                    best = site;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
