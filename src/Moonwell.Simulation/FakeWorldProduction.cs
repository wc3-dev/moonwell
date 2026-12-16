using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// The fake world's production, which <see cref="RunProduction"/> turns on (since 0.62.0): a building's training and research
    /// take their cost at the order, wait their turn in a queue of seven, take their build time from the play's clock and end as the
    /// game's do, and a cancel, a death and a removal give back what the game gives back. Off, an order to train or research is
    /// answered and nothing comes of it, as it always was.
    /// </summary>
    public sealed partial class FakeWorld
    {
        /// <summary>
        /// Whether an order to train, research or upgrade is carried out by the play's clock: refused as the game refuses, paid at the
        /// order, one at a time from the building's queue, done after the type's build time. False unless set; it needs a Simulation to
        /// run its clock, and a type's cost and time from its object data (on .NET) or from SetProduction and SetUpgrade.
        /// </summary>
        public bool RunProduction
        {
            get { return runProduction; }
            set
            {
                var was = runProduction;
                runProduction = value;
                if (value && !was)
                {
                    CountStanding();
                }
            }
        }

        private bool runProduction;

        /// <summary>How many orders a building holds at once, the one under way and those that wait (seen 11-29: seven fit, the eighth was refused).</summary>
        private const int QueueLength = 7;

        /// <summary>The kinds of work a building does.</summary>
        private const int WorkTrain = 0, WorkResearch = 1, WorkUpgrade = 2;

        /// <summary>One order in a building's queue.</summary>
        private sealed class Work
        {
            public int Kind;
            public int Id;
            public int Level;
            public int Gold;
            public int Lumber;
            public int Food;
            public bool Token;
            public bool Started;
            public int DueStep;
            public int Steps;
        }

        /// <summary>What each building is doing, in the order it was ordered: the first entry is under way, the rest wait.</summary>
        private readonly Dictionary<unit, List<Work>> works = new Dictionary<unit, List<Work>>();

        /// <summary>The buildings that are rising from a worker's order and are not done, which count for no requirement and take no order.</summary>
        private readonly HashSet<unit> rising = new HashSet<unit>();

        /// <summary>The buildings with work, in the order they got it, so that a step visits them in the same order each time.</summary>
        private readonly List<unit> working = new List<unit>();

        /// <summary>The numbers each unit type was given by SetProduction, or read from its object data.</summary>
        private readonly Dictionary<int, ProductionNumbers> productionNumbers = new Dictionary<int, ProductionNumbers>();

        /// <summary>The numbers each upgrade was given by SetUpgrade, or read from its object data.</summary>
        private readonly Dictionary<int, UpgradeNumbers> upgradeNumbers = new Dictionary<int, UpgradeNumbers>();

#if !MOONWELL_LUA
        /// <summary>The types and upgrades the object data gave nothing for, so that each is looked up once.</summary>
        private readonly HashSet<int> productionless = new HashSet<int>();

        private readonly HashSet<int> upgradeless = new HashSet<int>();
#endif

        /// <summary>The food each living unit holds of its player's food used, and the cap each standing building gives, as production counted them (seen 12-16: a unit made adds its food, its death takes it off at once, a removal within the frame, an owner change moves both, a Farm adds its 6 once it stands and a rising one adds none).</summary>
        private readonly Dictionary<unit, int> foodCounted = new Dictionary<unit, int>();

        private readonly Dictionary<unit, int> capCounted = new Dictionary<unit, int>();

        /// <summary>The units whose food and cap production has counted, those with none too, so that a unit is counted once whenever the switch is set.</summary>
        private readonly HashSet<unit> counted = new HashSet<unit>();

        /// <summary>
        /// Set just before production makes a unit whose food it counts itself, to the food it already holds: a trained unit's food
        /// was taken as it started, and a rising building holds none and gives its cap when it stands. The first unit counted takes it,
        /// before any reaction to the unit runs, so a reaction that makes or kills a unit leaves the food right.
        /// </summary>
        private int? placeFood;

        /// <summary>Counts the food and the cap of every unit that stands when the switch is set: a map's own start made its hall and its workers before a test could set it.</summary>
        private void CountStanding()
        {
            var standing = madeUnits.ToArray();
            for (var i = 0; i < standing.Length; i++)
            {
                if (!Gone(standing[i]) && !IsHelperUnit(standing[i]) && unitTypes.TryGetValue(standing[i], out var typeId) && typeId != 0)
                {
                    CountFood(standing[i]);
                }
            }
        }

        /// <summary>
        /// With production on, a unit made counts its type's food in the player's food used and its food made in the cap, in what a test
        /// set by hand (seen 12-16, 3.0.1.24371). Units that stand before the switch is set are not counted, nor is a type whose food
        /// neither the production numbers nor the unit numbers give.
        /// </summary>
        private void CountFood(unit made)
        {
            if (!RunProduction || !counted.Add(made))
            {
                return;
            }

            if (placeFood != null)
            {
                var held = placeFood.Value;
                placeFood = null;
                if (held != 0)
                {
                    foodCounted[made] = held;
                }

                return;
            }

            var typeId = unitTypes[made];
            var type = ProductionOrNull(typeId);
            var numbers = NumbersOf(typeId);
            var food = type != null && type.Food >= 0 ? type.Food : numbers != null ? numbers.Food : 0;
            var cap = type != null ? type.FoodMade : 0;
            var slot = UnitSlot(made);
            if (food != 0)
            {
                foodCounted[made] = food;
                SetStateAt(slot, PlayerState.FoodUsed, StateAt(slot, PlayerState.FoodUsed) + food);
            }

            if (cap != 0)
            {
                capCounted[made] = cap;
                SetStateAt(slot, PlayerState.FoodCap, StateAt(slot, PlayerState.FoodCap) + cap);
            }
        }

        /// <summary>A unit that dies or is removed takes its food and its cap off the player's, once; a dead hero holds none (seen 12-16).</summary>
        private void ReleaseFood(unit gone)
        {
            if (foodCounted.Count == 0 && capCounted.Count == 0)
            {
                return;
            }

            var slot = UnitSlot(gone);
            if (foodCounted.TryGetValue(gone, out var food))
            {
                foodCounted.Remove(gone);
                SetStateAt(slot, PlayerState.FoodUsed, StateAt(slot, PlayerState.FoodUsed) - food);
            }

            if (capCounted.TryGetValue(gone, out var cap))
            {
                capCounted.Remove(gone);
                SetStateAt(slot, PlayerState.FoodCap, StateAt(slot, PlayerState.FoodCap) - cap);
            }
        }

        /// <summary>A unit that changes hands takes its food and its cap from the old player to the new at once (seen 12-16).</summary>
        private void MoveFood(unit moved, int from, int to)
        {
            if (from == to || from < 0 || to < 0)
            {
                return;
            }

            if (foodCounted.TryGetValue(moved, out var food))
            {
                SetStateAt(from, PlayerState.FoodUsed, StateAt(from, PlayerState.FoodUsed) - food);
                SetStateAt(to, PlayerState.FoodUsed, StateAt(to, PlayerState.FoodUsed) + food);
            }

            if (capCounted.TryGetValue(moved, out var cap))
            {
                SetStateAt(from, PlayerState.FoodCap, StateAt(from, PlayerState.FoodCap) - cap);
                SetStateAt(to, PlayerState.FoodCap, StateAt(to, PlayerState.FoodCap) + cap);
            }
        }

        /// <summary>The seconds the play's clock gives a step.</summary>
        private const float StepSeconds = 0.02f;

        /// <summary>Gives a unit type its production numbers, in place of those of its object data on .NET and as the only ones in Lua.</summary>
        public void SetProduction(int typeId, ProductionNumbers numbers)
        {
            productionNumbers[typeId] = numbers;
        }

        /// <summary>Gives an upgrade its levels' cost, time and requirements, in place of those of its object data on .NET and as the only ones in Lua.</summary>
        public void SetUpgrade(int upgradeId, UpgradeNumbers numbers)
        {
            upgradeNumbers[upgradeId] = numbers;
        }

        /// <summary>What a unit type costs and does, or null when neither a test nor the object data says.</summary>
        private ProductionNumbers? ProductionOrNull(int typeId)
        {
            if (productionNumbers.TryGetValue(typeId, out var known))
            {
                return known;
            }

#if !MOONWELL_LUA
            if (!productionless.Contains(typeId))
            {
                var read = ObjectNumbers.ProductionOf(typeId);
                if (read != null)
                {
                    productionNumbers[typeId] = read;
                    return read;
                }

                productionless.Add(typeId);
            }
#endif
            return null;
        }

        /// <summary>What a unit type costs and does; the simulation says so when it does not know, as a guess of 0 would be wrong.</summary>
        private ProductionNumbers ProductionOf(int typeId, string what)
        {
            var found = ProductionOrNull(typeId);
            if (found == null)
            {
                throw new InvalidOperationException(what + " of unit type " + Names.IdText(typeId) + " is not known: a simulation reads it from the type's object data on .NET only, so give it with sim.SetProduction(typeId, new ProductionNumbers { ... })");
            }

            return found;
        }

        /// <summary>The levels of an upgrade; the simulation says so when it does not know them.</summary>
        private UpgradeNumbers UpgradeOf(int upgradeId)
        {
            if (upgradeNumbers.TryGetValue(upgradeId, out var known))
            {
                return known;
            }

#if !MOONWELL_LUA
            if (!upgradeless.Contains(upgradeId))
            {
                var read = ObjectNumbers.UpgradeOf(upgradeId);
                if (read != null)
                {
                    upgradeNumbers[upgradeId] = read;
                    return read;
                }

                upgradeless.Add(upgradeId);
            }
#endif
            throw new InvalidOperationException("the levels of upgrade " + Names.IdText(upgradeId) + " are not known: a simulation reads them from the upgrade's object data on .NET only, so give them with sim.SetUpgrade(upgradeId, new UpgradeNumbers { ... })");
        }

        /// <summary>A number of a type that must be known to carry out an order; the simulation says so when it is not.</summary>
        private static int Known(int number, int typeId, string what)
        {
            if (number < 0)
            {
                throw new InvalidOperationException("the " + what + " of unit type " + Names.IdText(typeId) + " is not known: give it with sim.SetProduction(typeId, new ProductionNumbers { ... })");
            }

            return number;
        }

        /// <summary>A time of a type that must be known to carry out an order; the simulation says so when it is not.</summary>
        private static float KnownSeconds(float seconds, int typeId, string what)
        {
            if (seconds < 0.0f)
            {
                throw new InvalidOperationException("the " + what + " of unit type " + Names.IdText(typeId) + " is not known: give it with sim.SetProduction(typeId, new ProductionNumbers { ... })");
            }

            return seconds;
        }

        /// <summary>The seconds a type takes to build or train as whole steps, at least one.</summary>
        private static int StepsFor(float seconds)
        {
            var steps = (int)Math.Ceiling(seconds / StepSeconds - 0.001f);
            return steps < 1 ? 1 : steps;
        }

        private static bool Lists(int[]? list, int id)
        {
            if (list == null)
            {
                return false;
            }

            for (var i = 0; i < list.Length; i++)
            {
                if (list[i] == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether an id names a hero type: the id decides, a capital letter first (seen 10-28).</summary>
        private static bool IsHeroId(int typeId)
        {
            var first = (typeId >> 24) & 0xFF;
            return first >= 'A' && first <= 'Z';
        }

        /// <summary>The work a building has, in order; none for an idle one.</summary>
        private List<Work>? WorkOf(unit building)
        {
            return works.TryGetValue(building, out var list) && list.Count > 0 ? list : null;
        }

        /// <summary>Whether a slot has a unit of a type standing: alive, not removed and not still rising.</summary>
        private bool Owns(int slot, int typeId)
        {
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var one = madeUnits[i];
                if (UnitSlot(one) == slot && unitTypes.TryGetValue(one, out var type) && type == typeId && !Gone(one) && !rising.Contains(one))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether a slot meets a requirement: it has a standing unit of the type (a copy listed in the type's Dependency Equivalents
        /// counts as the type, seen 11-12), or the upgrade of that id at level 1 or more.
        /// </summary>
        private bool Meets(int slot, int required)
        {
            if (Owns(slot, required) || UpgradeLevel(PlayerAt(slot), required) >= 1)
            {
                return true;
            }

            var equivalents = ProductionOrNull(required)?.Equivalents;
            if (equivalents != null)
            {
                for (var i = 0; i < equivalents.Length; i++)
                {
                    if (Owns(slot, equivalents[i]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool MeetsAll(int slot, int[]? required)
        {
            if (required != null)
            {
                for (var i = 0; i < required.Length; i++)
                {
                    if (!Meets(slot, required[i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>How many units of a type a slot has standing or waiting in a queue, for the limit SetTechMax gives.</summary>
        private int CountOf(int slot, int typeId)
        {
            var count = 0;
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var one = madeUnits[i];
                if (UnitSlot(one) == slot && unitTypes.TryGetValue(one, out var type) && type == typeId && !Gone(one))
                {
                    count++;
                }
            }

            for (var i = 0; i < working.Count; i++)
            {
                if (UnitSlot(working[i]) != slot)
                {
                    continue;
                }

                var list = works[working[i]];
                for (var at = 0; at < list.Count; at++)
                {
                    if (list[at].Kind == WorkTrain && list[at].Id == typeId)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>Whether a slot already has an upgrade in a queue, for any building.</summary>
        private bool IsResearching(int slot, int upgradeId)
        {
            for (var i = 0; i < working.Count; i++)
            {
                if (UnitSlot(working[i]) != slot)
                {
                    continue;
                }

                var list = works[working[i]];
                for (var at = 0; at < list.Count; at++)
                {
                    if (list[at].Kind == WorkResearch && list[at].Id == upgradeId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private int StateAt(int slot, PlayerState state)
        {
            return ((IWorld)this).StateOf(PlayerAt(slot), state);
        }

        private void SetStateAt(int slot, PlayerState state, int value)
        {
            ((IWorld)this).SetState(PlayerAt(slot), state, value);
        }

        /// <summary>Takes what an order costs: gold, then lumber (seen 11-29), and the hero token a token hero takes in place of gold.</summary>
        private void Pay(int slot, Work work)
        {
            if (work.Token)
            {
                SetStateAt(slot, PlayerState.HeroTokens, StateAt(slot, PlayerState.HeroTokens) - 1);
            }

            if (work.Gold != 0)
            {
                SetStateAt(slot, PlayerState.Gold, StateAt(slot, PlayerState.Gold) - work.Gold);
            }

            if (work.Lumber != 0)
            {
                SetStateAt(slot, PlayerState.Lumber, StateAt(slot, PlayerState.Lumber) - work.Lumber);
            }

        }

        /// <summary>Gives back what an order took, in the same order: the token, gold, lumber, and the food it held.</summary>
        private void GiveBack(int slot, int gold, int lumber, int food, bool token)
        {
            if (token)
            {
                SetStateAt(slot, PlayerState.HeroTokens, StateAt(slot, PlayerState.HeroTokens) + 1);
            }

            if (gold != 0)
            {
                SetStateAt(slot, PlayerState.Gold, StateAt(slot, PlayerState.Gold) + gold);
            }

            if (lumber != 0)
            {
                SetStateAt(slot, PlayerState.Lumber, StateAt(slot, PlayerState.Lumber) + lumber);
            }

            if (food != 0)
            {
                SetStateAt(slot, PlayerState.FoodUsed, StateAt(slot, PlayerState.FoodUsed) - food);
            }
        }

        /// <summary>
        /// A by-id order the production takes: training a unit type, researching an upgrade or upgrading the building to a type.
        /// Refused, with no event and nothing taken, when the building is not done rising or is upgrading, its queue is full, it does not
        /// list the type or upgrade, the owner lacks a requirement, the gold, the lumber or the food, or its tech limit is reached. Taken,
        /// it fires the order event, takes the whole cost, then fires the start event when the building was idle, all inside the call
        /// (seen 11-29); an order that waits fires its start event when its turn comes, with no cost.
        /// </summary>
        private bool ProductionOrdered(unit building, int id)
        {
            var slot = UnitSlot(building);
            var own = ProductionOf(unitTypes[building], "what a building trains and researches");
            var list = WorkOf(building);
            var asksUnit = Lists(own.Trains, id);
            var asksResearch = Lists(own.Researches, id);
            var asksUpgrade = Lists(own.UpgradesTo, id);
            if (!asksUnit && !asksResearch && !asksUpgrade)
            {
                if (own.Trains == null || own.Researches == null || own.UpgradesTo == null)
                {
                    throw new InvalidOperationException("what unit type " + Names.IdText(unitTypes[building]) + " trains, researches and upgrades to is not known, so " + Names.IdText(id) + " cannot be told from a refusal: give it with sim.SetProduction(typeId, new ProductionNumbers { Trains = ..., Researches = ..., UpgradesTo = ... })");
                }

                return false;
            }

            if (rising.Contains(building) || (list != null && (list.Count >= QueueLength || list[0].Kind == WorkUpgrade)))
            {
                return false;
            }

            var work = new Work { Id = id };
            if (asksUnit || asksUpgrade)
            {
                if (asksUpgrade && !asksUnit && list != null)
                {
                    return false;
                }

                var type = ProductionOf(id, "what a unit costs and takes");
                work.Kind = asksUnit ? WorkTrain : WorkUpgrade;
                work.Gold = Known(type.GoldCost, id, "gold cost");
                work.Lumber = Known(type.LumberCost, id, "lumber cost");
                work.Steps = StepsFor(KnownSeconds(type.BuildTime, id, "build time"));
                work.Food = asksUnit ? FoodOf(id, type) : 0;
                if (!MeetsAll(slot, type.Requires) || CountOf(slot, id) >= TechMaxOf(PlayerAt(slot), id))
                {
                    return false;
                }

                if (asksUnit && IsHeroId(id) && StateAt(slot, PlayerState.HeroTokens) > 0)
                {
                    work.Token = true;
                    work.Gold = 0;
                    work.Lumber = 0;
                }
            }
            else
            {
                var upgrade = UpgradeOf(id);
                var level = UpgradeLevel(PlayerAt(slot), id) + 1;
                if (level > upgrade.Levels || IsResearching(slot, id) || !MeetsAll(slot, upgrade.Requires == null || level > upgrade.Requires.Length ? null : upgrade.Requires[level - 1]))
                {
                    return false;
                }

                work.Kind = WorkResearch;
                work.Level = level;
                work.Gold = upgrade.Gold[level - 1];
                work.Lumber = upgrade.Lumber[level - 1];
                work.Steps = StepsFor(upgrade.Time[level - 1]);
            }

            if (StateAt(slot, PlayerState.Gold) < work.Gold || StateAt(slot, PlayerState.Lumber) < work.Lumber)
            {
                return false;
            }

            if (list == null && work.Food > 0 && StateAt(slot, PlayerState.FoodUsed) + work.Food > StateAt(slot, PlayerState.FoodCap))
            {
                return false;
            }

            TrainOrdered(building, id);
            Pay(slot, work);
            if (list == null)
            {
                list = new List<Work>();
                works[building] = list;
            }

            if (list.Count == 0)
            {
                working.Add(building);
            }

            list.Add(work);
            if (list.Count == 1)
            {
                TryStart(building, work);
            }

            return true;
        }

        /// <summary>The food a unit type takes: its production numbers', else its unit numbers'.</summary>
        private int FoodOf(int typeId, ProductionNumbers type)
        {
            if (type.Food >= 0)
            {
                return type.Food;
            }

            var numbers = NumbersOf(typeId);
            if (numbers == null)
            {
                throw new InvalidOperationException("the food of unit type " + Names.IdText(typeId) + " is not known: give it with sim.SetProduction(typeId, new ProductionNumbers { Food = ... }) or sim.SetNumbers");
            }

            return numbers.Food;
        }

        /// <summary>
        /// Starts the first order of a queue when its unit's food is there: the food is taken as it starts, not at its order, and an
        /// entry that finds the cap full waits at the front, trying again each step (seen 12-16: with a cap of 2 the second Footman
        /// was ordered at 2 of 2 and waited, then began when the cap rose). Its start event and its time run from then.
        /// </summary>
        private bool TryStart(unit building, Work work)
        {
            var slot = UnitSlot(building);
            if (work.Food > 0)
            {
                if (StateAt(slot, PlayerState.FoodUsed) + work.Food > StateAt(slot, PlayerState.FoodCap))
                {
                    return false;
                }

                SetStateAt(slot, PlayerState.FoodUsed, StateAt(slot, PlayerState.FoodUsed) + work.Food);
            }

            StartWork(building, work);
            return true;
        }

        /// <summary>Starts an order: its start event, and its time from now.</summary>
        private void StartWork(unit building, Work work)
        {
            work.Started = true;
            work.DueStep = playStep + work.Steps;
            if (work.Kind == WorkTrain)
            {
                StartTraining(building, work.Id);
            }
            else if (work.Kind == WorkResearch)
            {
                StartResearch(building, work.Id);
            }
            else
            {
                StartUpgrade(building);
            }
        }

        /// <summary>
        /// The cancel order (851976) with production on: it takes the last entry of the queue (seen 12-14), fires the order event, then
        /// the cancel event, and gives the whole cost back (a unit's, a research's) or 75 % of it, rounded down, for a building's upgrade
        /// (seen 11-29; the refund of an upgrade comes before its cancel event). A building doing nothing answers true and
        /// nothing happens. A click on an entry that is not the last (a person's) is not an order and is not played here.
        /// </summary>
        private bool CancelOrdered(unit building)
        {
            TrainOrdered(building, 851976);
            if (rising.Contains(building))
            {
                return CancelRising(building);
            }

            var list = WorkOf(building);
            if (list == null)
            {
                return true;
            }

            var slot = UnitSlot(building);
            var at = list.Count - 1;
            var work = list[at];
            list.RemoveAt(at);
            if (list.Count == 0)
            {
                working.Remove(building);
            }

            if (work.Kind == WorkUpgrade)
            {
                GiveBack(slot, work.Gold * 3 / 4, work.Lumber * 3 / 4, 0, false);
                CancelUpgrade(building);
                Spending.Refunded(slot, true);
            }
            else
            {
                if (work.Kind == WorkTrain)
                {
                    CancelTraining(building, work.Id);
                }
                else
                {
                    CancelResearch(building, work.Id);
                }

                // The cancel event of a unit or a research comes before its refund, and tells what counts as spent that it is one.
                Spending.Refunded(slot, false, work.Kind == WorkTrain && IsHeroId(work.Id));
                GiveBack(slot, work.Gold, work.Lumber, work.Started ? work.Food : 0, work.Token);
            }

            return true;
        }

        /// <summary>Gives back a dying or removed building's queue, as the game does before the building's death event: what each entry took, with no cancel event; an upgrade's cost is not given back (seen 11-29).</summary>
        private void EndWork(unit building, bool died)
        {
            if (!works.TryGetValue(building, out var list))
            {
                return;
            }

            var slot = UnitSlot(building);
            works.Remove(building);
            working.Remove(building);
            for (var i = 0; i < list.Count; i++)
            {
                var work = list[i];
                if (work.Kind != WorkUpgrade)
                {
                    GiveBack(slot, work.Gold, work.Lumber, work.Started ? work.Food : 0, work.Token);
                }
            }

            if (died)
            {
                Spending.BuildingDied(slot);
            }
        }

        /// <summary>The work of one step: each building's under way entry that is due ends, and the next entry of its queue starts.</summary>
        private void ProductionStep(int k)
        {
            BuildingStep();
            if (working.Count == 0)
            {
                return;
            }

            var visit = working.ToArray();
            for (var i = 0; i < visit.Length; i++)
            {
                var building = visit[i];
                if (!works.TryGetValue(building, out var list) || list.Count == 0)
                {
                    continue;
                }

                if (!list[0].Started)
                {
                    TryStart(building, list[0]);
                    continue;
                }

                if (list[0].DueStep > k)
                {
                    continue;
                }

                var work = list[0];
                list.RemoveAt(0);
                if (list.Count == 0)
                {
                    works.Remove(building);
                    working.Remove(building);
                }

                Finish(building, work);
                if (list.Count > 0 && works.ContainsKey(building))
                {
                    TryStart(building, list[0]);
                }
            }
        }

        /// <summary>
        /// Ends an entry: a trained unit is made for the building's owner at the building's place and then the building's train finish
        /// event runs (seen 11-28: the unit comes into the game, then its trainer is told), a research puts the owner a level up inside
        /// its finish event, and an upgrade gives the building its new type on the same handle.
        /// </summary>
        private void Finish(unit building, Work work)
        {
            var owner = PlayerAt(UnitSlot(building));
            if (work.Kind == WorkTrain)
            {
                placeFood = work.Food;
                var made = SpawnUnit(owner, work.Id, UnitX(building), UnitY(building), 270.0f);
                placeFood = null;
                if (made != null)
                {
                    FinishTraining(building, made);
                }
            }
            else if (work.Kind == WorkResearch)
            {
                FinishResearch(building, work.Id);
            }
            else
            {
                var before = ProductionOrNull(unitTypes[building]);
                var after = ProductionOrNull(work.Id);
                FinishUpgrade(building, work.Id);
                if (before != null && after != null && after.FoodMade != before.FoodMade)
                {
                    var slot = UnitSlot(building);
                    SetStateAt(slot, PlayerState.FoodCap, StateAt(slot, PlayerState.FoodCap) + after.FoodMade - before.FoodMade);
                    if (after.FoodMade != 0)
                    {
                        capCounted[building] = after.FoodMade;
                    }
                    else
                    {
                        capCounted.Remove(building);
                    }
                }
            }
        }
    }
}
