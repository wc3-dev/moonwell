using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// What each player spent (J86). The game tells every change of a player's gold and lumber but not why (probe
    /// probe-spending, 11-29), so every fall counts as spent, but for one Player.Gold or Player.Lumber made. Three kinds of
    /// rise are refunds. One in the instant of a cancel event of the player's, which comes before the rise or after it. One
    /// before the death of one of its buildings, in its instant: what comes after the death is income (Unsummon's last
    /// payment). And one of exactly what a build order cost, before its construction starts: the game takes the cost at
    /// the order, and gives it back with no event when the builder never builds (probe check-spending, 11-29). A rise is
    /// held for the instant until one of these tells it. A cancel event knows which side its own refund is on: for a
    /// training, research or revive it comes after the event, and the event claims the next gold and lumber rise, which
    /// are taken off and take no waiting build off, whatever they amount to; for a building under construction or an
    /// upgrade it comes before, and the build that rise took off the list, if any, is put back when the event comes. A hero trained with a token gives the token back, not gold, so the rise of the player's hero tokens is a hero's cancel's own refund. The refunds of a dying building's queue come before its death and no cancel event follows: the builds they took off the list are put back when the death comes. Any
    /// other rise after a cancel event is taken off, and if it is exactly what a build order cost, that build no longer
    /// waits (see unstarted). A refund names no builder, so it first takes the oldest build of its cost; the builder's own
    /// order event (a stop, move or pause, or the stop it gets when given to another player) or death event comes right
    /// after its refund in the same instant, and then the build of that builder is the one taken (see UnitHeard). A
    /// builder that is removed gives the refund and no event, and then the oldest stays taken.
    /// </summary>
    internal static class Spending
    {
        /// <summary>The gold (at slot * 2) and lumber (the next place) each player had when last read, and the same for what it had gathered.</summary>
        private static int[] had = new int[Player.MaxSlots * 2];

        private static int[] gathered = new int[Player.MaxSlots * 2];

        /// <summary>What each player spent, refunds taken off.</summary>
        private static int[] spent = new int[Player.MaxSlots * 2];

        /// <summary>The rises of this instant that nothing has made a refund yet.</summary>
        private static int[] held = new int[Player.MaxSlots * 2];

        /// <summary>Whether a player's rises in this instant are refunds, by slot.</summary>
        private static bool[] refunding = new bool[Player.MaxSlots];

        /// <summary>The builds each player has paid for and not started, by slot. A refund names no builder, so it takes the oldest build of its cost off at once, and the builder's own order or death event, which follows in the same instant (seen 12-05), changes that to the build of the builder it names (UnitHeard). A removed builder gives no event, so then the oldest stays taken, and if that was another builder's, the removed one's build is dropped by ForgetGone and the other's own refund is missed. shortcut: only the build the last refund took is checked against an event. Two refunds of one cost in one instant that both come before their builders' events (a call order not seen) leave the first refund's build as the oldest took it, and the first event is matched to the second refund. Revisit if a game run shows that order.</summary>
        private static List<Cost>?[] unstarted = new List<Cost>?[Player.MaxSlots];

        /// <summary>What each building type last cost a player, by slot and type id: its construction's start takes one of that cost off unstarted.</summary>
        private static Dictionary<string, Cost> costs = new Dictionary<string, Cost>();

        /// <summary>The build order whose cost each player's next falls are, by slot; 0 for none. The game takes the gold, then the lumber, right after the order's event (seen 11-29).</summary>
        private static int[] paying = new int[Player.MaxSlots];

        /// <summary>The unit that was given that order, by slot.</summary>
        private static unit?[] payingBuilder = new unit?[Player.MaxSlots];

        /// <summary>The gold paid for that order; -1 before the gold's fall.</summary>
        private static int[] payingGold = new int[Player.MaxSlots];

        /// <summary>Each player's last change, when it was a held rise of its gold: the gold of a refund whose lumber may come next. 0 for none.</summary>
        private static int[] goldBack = new int[Player.MaxSlots];

        /// <summary>What a player's last cancel event of a refund-after kind still expects, by slot: 0 nothing, 1 its gold and lumber, 2 its lumber only.</summary>
        private static int[] owed = new int[Player.MaxSlots];

        /// <summary>The build the last refund took off a player's unstarted list, by slot, for a cancel event whose refund came first to put it back; null for none.</summary>
        private static Cost?[] took = new Cost?[Player.MaxSlots];

        /// <summary>Where that build was on the list.</summary>
        private static int[] tookAt = new int[Player.MaxSlots];

        /// <summary>Whether an order or death event has already been matched to the build the last refund took, by slot: only the first counts.</summary>
        private static bool[] heard = new bool[Player.MaxSlots];

        /// <summary>Whether a player's last change was a rise of its gold, so that a lumber rise next is the same refund's.</summary>
        private static bool[] goldRose = new bool[Player.MaxSlots];

        /// <summary>The build and place the last Forget took off.</summary>
        private static Cost? forgotten;

        private static int forgottenAt;

        /// <summary>The builds the rises of this instant took off a player's unstarted list, by slot, and where each was: a building's death in the instant puts them back (they were the refunds of its queued units).</summary>
        private static List<Cost>?[] takenBuilds = new List<Cost>?[Player.MaxSlots];

        private static List<int>?[] takenAts = new List<int>?[Player.MaxSlots];

        /// <summary>The hero tokens each player had when last read.</summary>
        private static int[] tokens = new int[Player.MaxSlots];

        /// <summary>Whether a player's last cancel event was a hero training's, whose own refund may be a hero token and no gold.</summary>
        private static bool[] heroCancel = new bool[Player.MaxSlots];

        /// <summary>Whether a player's hero tokens rose in this instant before a cancel event came to claim the rise.</summary>
        private static bool[] tokenBack = new bool[Player.MaxSlots];

        /// <summary>The place whose next change is one Moonwell is making; -1 for none.</summary>
        private static int setting = -1;

        /// <summary>The timer of 0 s that ends the instant.</summary>
        private static Timer? clear;

        /// <summary>
        /// Whether the world tells Spending each change: in the game, set while the map loads when the map's code names
        /// GoldSpent or LumberSpent (Runtime.WatchSpending), before the runtime starts and its reset, which keeps it; a fake
        /// world tells every change, so it is always set there.
        /// </summary>
        internal static bool Watched { get; set; }

        /// <summary>Forgets the game before's totals.</summary>
        internal static void Reset()
        {
            had = new int[Player.MaxSlots * 2];
            gathered = new int[Player.MaxSlots * 2];
            spent = new int[Player.MaxSlots * 2];
            held = new int[Player.MaxSlots * 2];
            refunding = new bool[Player.MaxSlots];
            unstarted = new List<Cost>?[Player.MaxSlots];
            costs = new Dictionary<string, Cost>();
            paying = new int[Player.MaxSlots];
            payingBuilder = new unit?[Player.MaxSlots];
            payingGold = new int[Player.MaxSlots];
            goldBack = new int[Player.MaxSlots];
            owed = new int[Player.MaxSlots];
            took = new Cost?[Player.MaxSlots];
            tookAt = new int[Player.MaxSlots];
            heard = new bool[Player.MaxSlots];
            goldRose = new bool[Player.MaxSlots];
            takenBuilds = new List<Cost>?[Player.MaxSlots];
            takenAts = new List<int>?[Player.MaxSlots];
            tokens = new int[Player.MaxSlots];
            heroCancel = new bool[Player.MaxSlots];
            tokenBack = new bool[Player.MaxSlots];
            forgotten = null;
            setting = -1;
            clear = null;
        }

        /// <summary>What a player spent of its gold, or of its lumber. Throws where nothing watches, as a read the build did not see would get no total.</summary>
        internal static int Of(int slot, bool isGold)
        {
            if (!Watched)
            {
                throw new InvalidOperationException("GoldSpent and LumberSpent are not kept: the build keeps them in a map whose code names one of them");
            }

            return spent[Place(slot, isGold)];
        }

        /// <summary>What a player has and had gathered when the changes start being told.</summary>
        internal static void Begin(int slot, bool isGold, int now, int gatheredNow)
        {
            var place = Place(slot, isGold);
            had[place] = now;
            gathered[place] = gatheredNow;
        }

        /// <summary>A player's gold or lumber changed: a fall is spent, and a rise above what it gathered since may be a refund. The gathered total rises before the gold or lumber does (seen 11-28).</summary>
        internal static void Changed(int slot, bool isGold, int now, int gatheredNow)
        {
            var place = Place(slot, isGold);
            var by = now - had[place];
            var income = Math.Max(gatheredNow - gathered[place], 0);
            had[place] = now;
            gathered[place] = gatheredNow;
            if (setting == place)
            {
                // Only this change is Moonwell's: one made inside another reaction to it counts.
                setting = -1;
                return;
            }

            var back = goldBack[slot];
            goldBack[slot] = 0;
            if (isGold || !goldRose[slot])
            {
                took[slot] = null;
            }

            goldRose[slot] = false;
            if (by < 0)
            {
                spent[place] -= by;
                Paid(slot, isGold, -by);
                return;
            }

            EndPaying(slot);
            var rise = by - income;
            if (rise <= 0)
            {
                return;
            }

            goldRose[slot] = isGold;
            if (refunding[slot])
            {
                // Taken off whatever it is.
                TakeOff(place, rise);
                if (owed[slot] != 0 && (owed[slot] == 1 || !isGold))
                {
                    // A cancel event's own refund: it takes no build off the list.
                    owed[slot] = isGold ? 2 : 0;
                    return;
                }

                owed[slot] = 0;

                // One build of exactly its cost no longer waits, as with a held rise.
                if (isGold)
                {
                    if (Forget(slot, rise, 0))
                    {
                        Remember(slot);
                    }
                    else
                    {
                        goldBack[slot] = rise;
                    }
                }
                else if (Forget(slot, back, rise))
                {
                    Remember(slot);
                }

                return;
            }

            held[place] += rise;
            clear ??= Game.Instance.OwnAfter(0.0f, Clear);
            if (isGold)
            {
                if (!TakeBack(slot, rise, 0))
                {
                    goldBack[slot] = rise;
                }
            }
            else
            {
                TakeBack(slot, back, rise);
            }
        }

        private static void Remember(int slot)
        {
            took[slot] = forgotten;
            tookAt[slot] = forgottenAt;
            heard[slot] = false;
            if (forgotten != null)
            {
                var builds = takenBuilds[slot];
                var ats = takenAts[slot];
                if (builds == null || ats == null)
                {
                    builds = new List<Cost>();
                    ats = new List<int>();
                    takenBuilds[slot] = builds;
                    takenAts[slot] = ats;
                }

                builds.Add(forgotten);
                ats.Add(forgottenAt);
            }
        }

        /// <summary>A player's hero tokens were told: a rise is the refund of a token hero's cancelled training, which gives no gold or lumber back, whether it comes before the cancel event or after it.</summary>
        internal static void TokensChanged(int slot, int now)
        {
            if (slot < 0 || slot >= Player.MaxSlots)
            {
                return;
            }

            var rose = now > tokens[slot];
            tokens[slot] = now;
            if (!rose)
            {
                return;
            }

            if (heroCancel[slot] && owed[slot] == 1)
            {
                // The hero's own refund is this token: no gold or lumber is owed.
                owed[slot] = 0;
                heroCancel[slot] = false;
            }
            else if (!refunding[slot])
            {
                tokenBack[slot] = true;
                clear ??= Game.Instance.OwnAfter(0.0f, Clear);
            }
        }

        /// <summary>What a player has of hero tokens when the changes start being told.</summary>
        internal static void BeginTokens(int slot, int now)
        {
            if (slot >= 0 && slot < Player.MaxSlots)
            {
                tokens[slot] = now;
            }
        }

        /// <summary>One of a player's cancel events: its rises in this instant, before and after, are refunds. refundBefore is whether its own refund came before the event (a hall's upgrade, a building under construction) and not after it (training, research, an altar's revive). hero is whether it is a hero's training being cancelled: a hero trained with a token gives the token back and no gold, so a rise of the player's hero tokens in the instant is its refund, and until one comes its gold and lumber are owed as any unit's. The game gives the token back right after the cancel event, inside the cancel's call, so no other refund comes between them (seen 12-05).</summary>
        internal static void Refunded(int slot, bool refundBefore, bool hero = false)
        {
            if (slot < 0 || slot >= Player.MaxSlots)
            {
                return;
            }

            refunding[slot] = true;
            TakeOffHeld(slot);
            if (refundBefore)
            {
                // The rise that took a waiting build off was this cancel's refund, not the build's.
                var build = took[slot];
                took[slot] = null;
                if (build != null)
                {
                    var waiting = unstarted[slot];
                    if (waiting == null)
                    {
                        waiting = new List<Cost>();
                        unstarted[slot] = waiting;
                    }

                    waiting.Insert(Math.Min(tookAt[slot], waiting.Count), build);
                }
            }
            else if (hero && tokenBack[slot])
            {
                // The token came first: no gold or lumber is owed.
                tokenBack[slot] = false;
            }
            else
            {
                owed[slot] = 1;
                heroCancel[slot] = hero;
            }

            clear ??= Game.Instance.OwnAfter(0.0f, Clear);
        }

        /// <summary>One of a player's buildings died: its rises in this instant before the death are refunds, the queued units' and research's of that building (no cancel event follows). A rise that took a waiting build off was one of those, not the build's refund: that build is put back. shortcut: a build's own refund in the instant of an unrelated building's death is put back too, and then waits until it starts or its builder goes; revisit if that is seen to matter.</summary>
        internal static void BuildingDied(int slot)
        {
            if (slot >= 0 && slot < Player.MaxSlots)
            {
                TakeOffHeld(slot);
                PutBack(slot);
            }
        }

        /// <summary>Puts the builds this instant's rises took off a player's list back where they were, the last first.</summary>
        private static void PutBack(int slot)
        {
            var builds = takenBuilds[slot];
            var ats = takenAts[slot];
            takenBuilds[slot] = null;
            takenAts[slot] = null;
            took[slot] = null;
            if (builds == null || ats == null || builds.Count == 0)
            {
                return;
            }

            var waiting = unstarted[slot];
            if (waiting == null)
            {
                waiting = new List<Cost>();
                unstarted[slot] = waiting;
            }

            for (var i = builds.Count - 1; i >= 0; i--)
            {
                waiting.Insert(Math.Min(ats[i], waiting.Count), builds[i]);
            }
        }

        /// <summary>One of a unit's order events or its death event came (the unit is the trigger unit, whoever owns it now: a unit given to another player gets its stop after its old owner's refund). The game gives the refund of an unstarted build, then the event of its builder in the same instant (seen 12-05). If the last refund of a player took a build whose builder is not this unit, and this unit is the builder of a waiting build of the same cost, that build is the one refunded: the taken one is put back where it was and this one is taken instead. Only the first event that names a builder of the taken build or of a waiting one of its cost counts for a refund; an event of any other unit changes nothing.</summary>
        internal static void UnitHeard(unit? who)
        {
            if (who == null)
            {
                return;
            }

            for (var slot = 0; slot < Player.MaxSlots; slot++)
            {
                var build = took[slot];
                var waiting = unstarted[slot];
                if (build == null || heard[slot] || waiting == null)
                {
                    continue;
                }

                if (build.Builder == who)
                {
                    // Its own event: the refund was its.
                    heard[slot] = true;
                    continue;
                }

                var other = waiting.Find(w => w.Builder == who && w.Gold == build.Gold && w.Lumber == build.Lumber);
                if (other == null)
                {
                    continue;
                }

                // The taken one goes back where it was, and this builder's takes its place off the list.
                waiting.Insert(Math.Min(tookAt[slot], waiting.Count), build);
                var at = waiting.IndexOf(other);
                waiting.RemoveAt(at);
                heard[slot] = true;
                took[slot] = other;
                tookAt[slot] = at;
                var builds = takenBuilds[slot];
                var ats = takenAts[slot];
                if (builds != null && ats != null)
                {
                    var last = builds.LastIndexOf(build);
                    if (last >= 0)
                    {
                        builds[last] = other;
                        ats[last] = at;
                    }
                }
            }
        }

        /// <summary>One of a player's units is ordered to build: the falls that come next are its cost, when the player can pay.</summary>
        internal static void BuildOrdered(int slot, int typeId, unit builder)
        {
            if (slot < 0 || slot >= Player.MaxSlots)
            {
                return;
            }

            EndPaying(slot);
            paying[slot] = typeId;
            payingBuilder[slot] = builder;
            payingGold[slot] = -1;
            clear ??= Game.Instance.OwnAfter(0.0f, Clear);
        }

        /// <summary>A player's building starts: one build of its cost is no longer waiting.</summary>
        internal static void BuildStarted(int slot, int typeId)
        {
            if (slot < 0 || slot >= Player.MaxSlots)
            {
                return;
            }

            EndPaying(slot);
            if (costs.TryGetValue(Key(slot, typeId), out var cost))
            {
                Forget(slot, cost.Gold, cost.Lumber);
            }
        }

        /// <summary>Forgets the builds whose builder is dead, removed or another player's, or whose player has left, so that no later income matches them: their refunds came in the instant that happened (seen 11-29 for a builder killed or removed). Sweep runs it every 0.25 seconds.</summary>
        internal static void ForgetGone()
        {
            for (var slot = 0; slot < unstarted.Length; slot++)
            {
                var waiting = unstarted[slot];
                if (waiting == null)
                {
                    continue;
                }

                for (var i = waiting.Count - 1; i >= 0; i--)
                {
                    if (IsGone(slot, waiting[i].Builder))
                    {
                        waiting.RemoveAt(i);
                    }
                }
            }
        }

        private static bool IsGone(int slot, unit? builder)
        {
            if (builder == null || Runtime.World.UnitTypeId(builder) == 0 || !Runtime.World.IsAlive(builder))
            {
                return true;
            }

            var owner = Runtime.World.OwnerOf(builder);
            return Runtime.World.SlotOf(owner) != slot || Runtime.World.SlotStateOf(owner) == (int)SlotState.Left;
        }

        /// <summary>Sets a player's gold or lumber for the map's code: the change is neither spent nor refunded.</summary>
        internal static void Set(Player player, bool isGold, int value)
        {
            var before = setting;
            setting = Place(player.Slot, isGold);
            try
            {
                Runtime.World.SetState(player.Handle, isGold ? Hosting.PlayerState.Gold : Hosting.PlayerState.Lumber, value);
            }
            finally
            {
                setting = before;
            }
        }

        /// <summary>The map's code set what a player has gathered: the next rise is not measured from the total before.</summary>
        internal static void SetGathered(int slot, bool isGold, int value)
        {
            gathered[Place(slot, isGold)] = value;
        }

        private static int Place(int slot, bool isGold)
        {
            return slot * 2 + (isGold ? 0 : 1);
        }

        private static string Key(int slot, int typeId)
        {
            return slot + ":" + typeId;
        }

        /// <summary>A fall: the gold a build order costs comes first, then its lumber; any other change ends its payment.</summary>
        private static void Paid(int slot, bool isGold, int amount)
        {
            if (paying[slot] == 0)
            {
                return;
            }

            if (!isGold)
            {
                var gold = Math.Max(payingGold[slot], 0);
                var typeId = paying[slot];
                paying[slot] = 0;
                Wait(slot, typeId, gold, amount);
                return;
            }

            if (payingGold[slot] >= 0)
            {
                EndPaying(slot);
                return;
            }

            payingGold[slot] = amount;
        }

        /// <summary>Ends a build order's payment: one that took gold and no lumber waits for its start; one that took nothing was refused.</summary>
        private static void EndPaying(int slot)
        {
            var typeId = paying[slot];
            paying[slot] = 0;
            if (typeId != 0 && payingGold[slot] > 0)
            {
                Wait(slot, typeId, payingGold[slot], 0);
            }
        }

        /// <summary>A paid build waits for its construction's start.</summary>
        private static void Wait(int slot, int typeId, int gold, int lumber)
        {
            var cost = new Cost(gold, lumber, payingBuilder[slot]);
            costs[Key(slot, typeId)] = cost;
            var waiting = unstarted[slot];
            if (waiting == null)
            {
                waiting = new List<Cost>();
                unstarted[slot] = waiting;
            }

            waiting.Add(cost);
        }

        /// <summary>Whether the rise just held, with the gold held right before it, is what an unstarted build cost; then it is taken off, and the build no longer waits.</summary>
        private static bool TakeBack(int slot, int gold, int lumber)
        {
            if (!Forget(slot, gold, lumber))
            {
                return false;
            }

            Give(slot * 2, gold);
            Give(slot * 2 + 1, lumber);
            Remember(slot);
            return true;
        }

        /// <summary>Takes a held amount off a total.</summary>
        private static void Give(int place, int amount)
        {
            TakeOff(place, amount);
            held[place] -= amount;
        }

        /// <summary>Takes one build of a cost off those waiting; false when none is.</summary>
        private static bool Forget(int slot, int gold, int lumber)
        {
            var waiting = unstarted[slot];
            if (waiting == null)
            {
                return false;
            }

            for (var i = 0; i < waiting.Count; i++)
            {
                if (waiting[i].Gold == gold && waiting[i].Lumber == lumber)
                {
                    forgotten = waiting[i];
                    forgottenAt = i;
                    waiting.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Takes a player's held rises off its totals.</summary>
        private static void TakeOffHeld(int slot)
        {
            goldBack[slot] = 0;
            for (var place = slot * 2; place < slot * 2 + 2; place++)
            {
                TakeOff(place, held[place]);
                held[place] = 0;
            }
        }

        /// <summary>Takes a refund off a total, which stays 0 or more.</summary>
        private static void TakeOff(int place, int amount)
        {
            spent[place] = Math.Max(spent[place] - amount, 0);
        }

        /// <summary>After the instant: a rise nothing made a refund is income.</summary>
        private static void Clear()
        {
            clear = null;
            for (var slot = 0; slot < refunding.Length; slot++)
            {
                EndPaying(slot);
                refunding[slot] = false;
                goldBack[slot] = 0;
                owed[slot] = 0;
                took[slot] = null;
                heard[slot] = false;
                takenBuilds[slot] = null;
                takenAts[slot] = null;
                heroCancel[slot] = false;
                tokenBack[slot] = false;
                goldRose[slot] = false;
                held[slot * 2] = 0;
                held[slot * 2 + 1] = 0;
            }
        }

        /// <summary>What a build cost, and who was ordered to build it.</summary>
        private sealed class Cost
        {
            internal readonly int Gold;
            internal readonly int Lumber;
            internal readonly unit? Builder;

            internal Cost(int gold, int lumber, unit? builder)
            {
                Builder = builder;
                Gold = gold;
                Lumber = lumber;
            }
        }
    }
}
