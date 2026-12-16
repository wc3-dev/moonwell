using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// The fake world's building, under <see cref="RunProduction"/> (since 0.62.0): a worker's order to build takes its cost, the
    /// worker walks to the site, the building rises over its build time with its life growing, and the worker does what its race does.
    /// </summary>
    public sealed partial class FakeWorld
    {
        /// <summary>How far from the site a builder starts its building (seen 11-19: about 60).</summary>
        private const float BuildReach = 60.0f;

        /// <summary>The life a rising building starts with, as a part of its most (seen 11-28: 50 of 500), and it grows to the most over the build time.</summary>
        private const float StartingLife = 0.1f;

        /// <summary>A Peasant's order on the building it raises: repair (seen 11-28).</summary>
        private const int RepairOrder = 852024;

        /// <summary>One building a worker was ordered to raise.</summary>
        private sealed class BuildJob
        {
            public unit Builder = null!;
            public unit? Building;
            public int TypeId;
            public int Slot;
            public float X;
            public float Y;
            public int Gold;
            public int Lumber;
            public bool Started;
            public int Done;
            public int Total;
            public float MostLife;
            public int FoodMade;
            public BuilderRace Race;
        }

        /// <summary>The builds each worker has, by worker, from the order until the building stands, is cancelled or is killed.</summary>
        private readonly Dictionary<unit, BuildJob> jobs = new Dictionary<unit, BuildJob>();

        /// <summary>The builds that have started, by building, in the order they started.</summary>
        private readonly Dictionary<unit, BuildJob> risingJobs = new Dictionary<unit, BuildJob>();

        private readonly List<unit> risingOrder = new List<unit>();

        /// <summary>
        /// A worker's order to build, with production on. Refused, with no event and nothing taken, for a type the worker does not list,
        /// a requirement the player lacks, and the same building asked again of a worker already raising it. Taken, it fires the order
        /// event, takes the gold then the lumber, and the worker walks (seen 11-29); with too little gold or lumber it is taken all the
        /// same, with its event, and the worker reads no order just after and never goes (seen 11-29).
        /// </summary>
        private bool ProductionBuild(unit builder, int typeId, float x, float y)
        {
            if (!OrderAnswer)
            {
                return false;
            }

            var slot = UnitSlot(builder);
            var own = ProductionOf(unitTypes[builder], "what a worker builds");
            if (own.Builds == null)
            {
                throw new InvalidOperationException("what unit type " + Names.IdText(unitTypes[builder]) + " builds is not known: give it with sim.SetProduction(typeId, new ProductionNumbers { Builds = ..., Race = ... })");
            }

            if (own.Race == BuilderRace.Unknown)
            {
                throw new InvalidOperationException("the race of unit type " + Names.IdText(unitTypes[builder]) + " is not known, and the worker does what its race does while it builds: give it with sim.SetProduction(typeId, new ProductionNumbers { Race = BuilderRace.Human })");
            }

            if (!played.ContainsKey(builder))
            {
                throw new InvalidOperationException("unit type " + Names.IdText(unitTypes[builder]) + " has no numbers, so its worker cannot walk to the site: give them with sim.SetNumbers(typeId, new UnitNumbers { ... })");
            }

            if (!Lists(own.Builds, typeId))
            {
                return false;
            }

            var type = ProductionOf(typeId, "what a building costs and takes");
            var gold = Known(type.GoldCost, typeId, "gold cost");
            var lumber = Known(type.LumberCost, typeId, "lumber cost");
            var seconds = KnownSeconds(type.BuildTime, typeId, "build time");
            if (!MeetsAll(slot, type.Requires) || (jobs.TryGetValue(builder, out var had) && had.Started && had.TypeId == typeId && OnBuilding(had)))
            {
                return false;
            }

            DeliverOrder(builder, typeId, OrderKind.Place, x, y, null, null);
            if (StateAt(slot, PlayerState.Gold) < gold || StateAt(slot, PlayerState.Lumber) < lumber)
            {
                currentOrders[builder] = 0;
                return true;
            }

            Spending.BuildOrdered(slot, typeId, builder);
            Pay(slot, new Work { Gold = gold, Lumber = lumber });
            var numbers = NumbersOf(typeId);
            jobs[builder] = new BuildJob
            {
                Builder = builder,
                TypeId = typeId,
                Slot = slot,
                X = x,
                Y = y,
                Gold = gold,
                Lumber = lumber,
                Total = StepsFor(seconds),
                MostLife = numbers == null ? 0.0f : numbers.Life,
                FoodMade = type.FoodMade,
                Race = own.Race,
            };
            return true;
        }

        /// <summary>
        /// A new order for a worker that has paid for a building and not started it gives the cost back, inside the call and before the
        /// new order's event (seen 11-29); one that is raising its building leaves it, which a Peasant's stops rising.
        /// </summary>
        private void BuilderOrdered(unit unit)
        {
            if (jobs.Count != 0 && jobs.TryGetValue(unit, out var job) && !job.Started)
            {
                jobs.Remove(unit);
                GiveBack(job.Slot, job.Gold, job.Lumber, 0, false);
            }
        }

        /// <summary>A worker that dies or is removed before it starts gives the cost back, before its death event (seen 11-29); one that started leaves its building, a hidden one coming out.</summary>
        private void BuilderGone(unit unit)
        {
            if (jobs.Count == 0 || !jobs.TryGetValue(unit, out var job))
            {
                return;
            }

            jobs.Remove(unit);
            if (!job.Started)
            {
                GiveBack(job.Slot, job.Gold, job.Lumber, 0, false);
            }
        }

        /// <summary>A building that dies or is removed while it rises is gone with nothing given back (seen 11-29: a Farm being built gave nothing); its worker reads no order and a hidden one is shown.</summary>
        private void BuildingGone(unit building)
        {
            if (!risingJobs.TryGetValue(building, out var job))
            {
                return;
            }

            Release(job);
            risingJobs.Remove(building);
            risingOrder.Remove(building);
            rising.Remove(building);
        }

        /// <summary>The buildings a worker is repairing now, found once for each step: a worker of any player on the repair order with the building as its target.</summary>
        private readonly HashSet<unit> repaired = new HashSet<unit>();

        private void RepairedNow()
        {
            repaired.Clear();
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var one = madeUnits[i];
                if (RawOrderOf(one) == RepairOrder && played.TryGetValue(one, out var play) && play.Target != null && risingJobs.ContainsKey(play.Target) && !Gone(one))
                {
                    repaired.Add(play.Target);
                }
            }
        }

        /// <summary>Whether the worker of a build is on the building it laid down: a Peasant on the repair order with that building as its target, any other race while the building rises.</summary>
        private bool OnBuilding(BuildJob job)
        {
            if (job.Building == null || !risingJobs.ContainsKey(job.Building))
            {
                return false;
            }

            if (job.Race != BuilderRace.Human)
            {
                return true;
            }

            return RawOrderOf(job.Builder) == RepairOrder && played.TryGetValue(job.Builder, out var play) && play.Target == job.Building;
        }

        /// <summary>Frees the workers that were repairing a building that stands, is cancelled or is gone: they read no order.</summary>
        private void FreeRepairers(unit? building)
        {
            if (building == null)
            {
                return;
            }

            for (var i = 0; i < madeUnits.Count; i++)
            {
                var one = madeUnits[i];
                if (RawOrderOf(one) == RepairOrder && played.TryGetValue(one, out var play) && play.Target == building)
                {
                    currentOrders[one] = 0;
                }
            }
        }

        /// <summary>Frees a worker of its building: it reads no order, and a Peon or a Wisp that was inside comes out.</summary>
        private void Release(BuildJob job)
        {
            FreeRepairers(job.Building);
            if (!jobs.TryGetValue(job.Builder, out var current) || current != job)
            {
                // The worker has a newer build, or none: it is not this building's to free.
                return;
            }

            jobs.Remove(job.Builder);
            if (!Gone(job.Builder))
            {
                if (job.Race == BuilderRace.Orc || job.Race == BuilderRace.NightElf)
                {
                    SetUnitShown(job.Builder, true);
                }

                if (RawOrderOf(job.Builder) == job.TypeId || RawOrderOf(job.Builder) == RepairOrder)
                {
                    currentOrders[job.Builder] = 0;
                }
            }
        }

        /// <summary>
        /// A worker's step with a build to carry out: walking until it is within 60 of the site, then the building starts. A worker with
        /// any other order is none of this. Returns whether the play has nothing more for the worker in this step.
        /// </summary>
        private bool BuilderActs(unit made, PlayedUnit unitPlay, int id)
        {
            if (id == RepairOrder && rising.Count != 0 && unitPlay.Target != null && rising.Contains(unitPlay.Target))
            {
                // A worker on the repair order of a building that rises stays on it, whoever laid the building down.
                return true;
            }

            if (!jobs.TryGetValue(made, out var job))
            {
                return false;
            }

            if (job.Started)
            {
                // A Peon or a Wisp inside stays on the order it started with, an Acolyte for a second.
                return job.Race != BuilderRace.Human && id == job.TypeId;
            }

            if (id != job.TypeId)
            {
                return false;
            }

            var dx = job.X - XOf(made);
            var dy = job.Y - YOf(made);
            var away = Maths.Sqrt(dx * dx + dy * dy);
            var toX = XOf(made);
            var toY = YOf(made);
            if (away > BuildReach)
            {
                toX = job.X - dx / away * BuildReach;
                toY = job.Y - dy / away * BuildReach;
            }

            var arrived = true;
            if (toX != XOf(made) || toY != YOf(made))
            {
                Walk(made, unitPlay, toX, toY);
                arrived = RawOrderOf(made) == 0;
                if (arrived)
                {
                    currentOrders[made] = job.TypeId;
                }
            }

            if (arrived)
            {
                BeginBuilding(job);
            }

            return true;
        }

        /// <summary>
        /// The building starts: it is made for the player at the site with a tenth of its life (seen 11-28), the construction start event
        /// runs, and the worker does what its race does: a Peasant is given the repair order on it (an order event outside any call), a
        /// Peon or a Wisp goes into it, and an Acolyte stands a second and is free (seen 11-29).
        /// </summary>
        private void BeginBuilding(BuildJob job)
        {
            job.Started = true;
            placeFood = 0;
            var building = SpawnUnit(PlayerAt(job.Slot), job.TypeId, job.X, job.Y, 270.0f);
            placeFood = null;
            job.Building = building;
            rising.Add(building);
            risingJobs[building] = job;
            risingOrder.Add(building);
            if (job.MostLife > 0.0f)
            {
                lives[building] = job.MostLife * StartingLife;
            }

            Spending.BuildStarted(job.Slot, job.TypeId);
            StartConstruction(building);
            if (job.Race == BuilderRace.Human)
            {
                DeliverOrder(job.Builder, RepairOrder, OrderKind.Target, 0f, 0f, building, null);
            }
            else if (job.Race != BuilderRace.Undead)
            {
                SetUnitShown(job.Builder, false);
            }
        }

        /// <summary>One step of the buildings that rise: a Peasant's only while it is on its repair order, the others' always; the life grows with the time, and the last step finishes the building.</summary>
        private void BuildingStep()
        {
            if (risingOrder.Count == 0)
            {
                return;
            }

            var visit = risingOrder.ToArray();
            RepairedNow();
            for (var i = 0; i < visit.Length; i++)
            {
                if (!risingJobs.TryGetValue(visit[i], out var job))
                {
                    continue;
                }

                if (job.Race == BuilderRace.Human && !repaired.Contains(visit[i]))
                {
                    continue;
                }

                job.Done++;
                if (job.Race == BuilderRace.Undead && job.Done == 50 && jobs.TryGetValue(job.Builder, out var own) && own == job)
                {
                    // The Acolyte is free a second on: its order ends and it is no longer this building's worker.
                    jobs.Remove(job.Builder);
                    if (RawOrderOf(job.Builder) == job.TypeId)
                    {
                        currentOrders[job.Builder] = 0;
                    }
                }

                if (job.Done < job.Total)
                {
                    if (job.MostLife > 0.0f)
                    {
                        lives[visit[i]] = job.MostLife * (StartingLife + (1.0f - StartingLife) * job.Done / job.Total);
                    }

                    continue;
                }

                EndBuilding(job);
            }
        }

        /// <summary>The building stands: its life is its most, the player's food cap grows by what it gives, the construction finish event runs, and the worker is free.</summary>
        private void EndBuilding(BuildJob job)
        {
            var building = job.Building!;
            risingJobs.Remove(building);
            risingOrder.Remove(building);
            rising.Remove(building);
            if (job.MostLife > 0.0f)
            {
                lives[building] = job.MostLife;
            }

            if (job.FoodMade != 0)
            {
                capCounted[building] = job.FoodMade;
                SetStateAt(job.Slot, PlayerState.FoodCap, StateAt(job.Slot, PlayerState.FoodCap) + job.FoodMade);
            }

            FinishConstruction(building);
            Release(job);
        }

        /// <summary>
        /// The cancel order on a building that rises: 75 % of the cost back, rounded down, first (seen 11-28: 60 and 15 of 80 and 20),
        /// then the building's death, then the construction cancel event, all inside the call; the building's type id reads 0 after.
        /// </summary>
        private bool CancelRising(unit building)
        {
            if (!risingJobs.TryGetValue(building, out var job))
            {
                return true;
            }

            risingJobs.Remove(building);
            risingOrder.Remove(building);
            rising.Remove(building);
            GiveBack(job.Slot, job.Gold * 3 / 4, job.Lumber * 3 / 4, 0, false);
            Die(building, null);
            Spending.BuildingDied(job.Slot);
            CancelConstruction(building);
            Spending.Refunded(job.Slot, true);
            Release(job);
            VanishUnit(building);
            return true;
        }
    }
}
