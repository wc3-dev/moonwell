using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// The areas package's world in a Simulation, so that an Area hears units enter and leave from the fake's own units, as
    /// the game's region events give (seen 10-25, 10-26): a region covers whole 32 cells; code that moves a unit or a walk
    /// fires its leave events, then its enter events, in the order the regions were made; a unit made inside enters when
    /// time next advances; nothing fires for a unit that dies, is removed, hidden or loaded, or a hero revived inside, which
    /// the area's own death events and check at each quarter second take care of. World Editor's regions are not read: a
    /// region of the map has no name here, so only the rect, polygon and circle shapes are played.
    /// </summary>
    internal sealed class SimulatedAreaWorld : IAreaWorld
    {
        /// <summary>A region as the area made it: its parts, its events and the units it held at the last event.</summary>
        private sealed class Made
        {
            internal region Handle = new region();

            internal List<float> Rects = new List<float>();

            internal List<float> Cells = new List<float>();

            internal Action? Entered;

            internal Action? Left;

            internal bool Destroyed;

            internal List<unit> Inside = new List<unit>();
        }

        private readonly FakeWorld world;

        /// <summary>The regions made, in the order made.</summary>
        private readonly List<Made> regions = new List<Made>();

        /// <summary>The unit of the event being delivered; put back around each, as an event can start another.</summary>
        private unit? current;

        private Action? died;

        private Action? revived;

        private SimulatedAreaWorld(FakeWorld world)
        {
            this.world = world;
        }

        /// <summary>Makes a fake world the areas package's world, which a Simulation does at its start.</summary>
        internal static void Install(FakeWorld world)
        {
            var made = new SimulatedAreaWorld(world);
            world.PlaceChanged = made.Placed;
            world.PlaceReset = made.Reset;
            world.UnitDied = made.Died;
            world.UnitRevived = made.Revived;
            AreaSystem.Install(made, new string[0], new float[0]);
        }

        /// <summary>Makes an empty region.</summary>
        public region NewRegion()
        {
            var made = new Made();
            regions.Add(made);
            return made.Handle;
        }

        /// <summary>Adds a rect to a region.</summary>
        public void AddRect(region r, float minX, float minY, float maxX, float maxY)
        {
            var made = Find(r);
            made.Rects.Add(minX);
            made.Rects.Add(minY);
            made.Rects.Add(maxX);
            made.Rects.Add(maxY);
        }

        /// <summary>Adds the cell that holds a point to a region.</summary>
        public void AddCell(region r, float x, float y)
        {
            var made = Find(r);
            made.Cells.Add(x);
            made.Cells.Add(y);
        }

        /// <summary>Keeps the two events of a region; the units already inside do not enter, as in the game.</summary>
        public void Listen(region r, Action entered, Action left)
        {
            var made = Find(r);
            if (made.Entered != null)
            {
                return;
            }

            made.Entered = entered;
            made.Left = left;
            var all = Everyone();
            for (var i = 0; i < all.Count; i++)
            {
                if (Covers(made, world.UnitX(all[i]), world.UnitY(all[i])))
                {
                    made.Inside.Add(all[i]);
                }
            }
        }

        /// <summary>The unit of the event being delivered.</summary>
        public unit EventUnit() => current!;

        /// <summary>Destroys a region and its events.</summary>
        public void DestroyRegion(region r)
        {
            var made = Find(r);
            made.Destroyed = true;
            made.Entered = null;
            made.Left = null;
            made.Inside.Clear();
        }

        /// <summary>Whether a unit is inside a region: its place is covered, and the game has not removed it; a dead unit keeps answering true, as in the game (seen 10-26).</summary>
        public bool IsInside(region r, unit u)
        {
            return !Removed(u) && Covers(Find(r), world.UnitX(u), world.UnitY(u));
        }

        /// <summary>Adds every unit whose centre is in a rect, hidden and Locust units too, in the order of the player slots.</summary>
        public void UnitsIn(float minX, float minY, float maxX, float maxY, List<unit> into)
        {
            var all = Everyone();
            for (var i = 0; i < all.Count; i++)
            {
                var x = world.UnitX(all[i]);
                var y = world.UnitY(all[i]);
                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                {
                    into.Add(all[i]);
                }
            }
        }

        /// <summary>Keeps the death and revive events.</summary>
        public void ListenDeaths(Action died, Action revived)
        {
            this.died = died;
            this.revived = revived;
        }

        /// <summary>Whether a unit is alive, not hidden and not loaded.</summary>
        public bool HasPlace(unit u) => world.IsAlive(u) && !world.IsHidden(u) && !world.IsLoaded(u);

        /// <summary>A unit's place changed: each region it left sends its leave event, then each it entered its enter event, in the order the regions were made.</summary>
        private void Placed(unit moved)
        {
            if (Removed(moved))
            {
                return;
            }

            var x = world.UnitX(moved);
            var y = world.UnitY(moved);
            var leaving = new List<Made>();
            var entering = new List<Made>();
            for (var i = 0; i < regions.Count; i++)
            {
                var made = regions[i];
                if (made.Destroyed || made.Entered == null)
                {
                    continue;
                }

                var was = made.Inside.Contains(moved);
                var now = Covers(made, x, y);
                if (was && !now)
                {
                    leaving.Add(made);
                }
                else if (!was && now)
                {
                    entering.Add(made);
                }
            }

            for (var i = 0; i < leaving.Count; i++)
            {
                leaving[i].Inside.Remove(moved);
                Deliver(moved, leaving[i].Left);
            }

            for (var i = 0; i < entering.Count; i++)
            {
                entering[i].Inside.Add(moved);
                Deliver(moved, entering[i].Entered);
            }
        }

        /// <summary>A unit's place changed with no event: each region keeps what it holds of it by the new place.</summary>
        private void Reset(unit moved)
        {
            var x = world.UnitX(moved);
            var y = world.UnitY(moved);
            for (var i = 0; i < regions.Count; i++)
            {
                var made = regions[i];
                made.Inside.Remove(moved);
                if (!made.Destroyed && made.Entered != null && Covers(made, x, y))
                {
                    made.Inside.Add(moved);
                }
            }
        }

        private void Died(unit target)
        {
            Deliver(target, died);
        }

        private void Revived(unit target)
        {
            Deliver(target, revived);
        }

        /// <summary>Runs an event's action with the unit set, and puts the previous unit back after.</summary>
        private void Deliver(unit target, Action? action)
        {
            if (action == null)
            {
                return;
            }

            var before = current;
            current = target;
            try
            {
                action();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Areas", error);
            }
            finally
            {
                current = before;
            }
        }

        private Made Find(region r)
        {
            for (var i = 0; i < regions.Count; i++)
            {
                if (regions[i].Handle == r)
                {
                    return regions[i];
                }
            }

            throw new ExpectationFailed("the areas package asked the game about a region it never made");
        }

        /// <summary>Whether the game has removed a unit.</summary>
        private bool Removed(unit target)
        {
            return world.RemovedUnits.Contains(target) || world.UnitTypeId(target) == 0;
        }

        /// <summary>Every unit the game has, by player slot and in the order made.</summary>
        private List<unit> Everyone()
        {
            var all = new List<unit>();
            for (var slot = 0; slot < Player.MaxSlots; slot++)
            {
                all.AddRange(world.UnitsOf(world.PlayerAt(slot)));
            }

            return all;
        }

        /// <summary>Whether a region covers a point as the game's does: each cell it was given, and for each rect every 32 cell from the one holding its min corner to the one holding its max corner.</summary>
        private static bool Covers(Made region, float x, float y)
        {
            var column = MathF.Floor(x / 32f);
            var row = MathF.Floor(y / 32f);
            for (var i = 0; i < region.Cells.Count; i += 2)
            {
                if (MathF.Floor(region.Cells[i] / 32f) == column && MathF.Floor(region.Cells[i + 1] / 32f) == row)
                {
                    return true;
                }
            }

            for (var i = 0; i < region.Rects.Count; i += 4)
            {
                if (column >= MathF.Floor(region.Rects[i] / 32f) && column <= MathF.Floor(region.Rects[i + 2] / 32f)
                    && row >= MathF.Floor(region.Rects[i + 1] / 32f) && row <= MathF.Floor(region.Rects[i + 3] / 32f))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
