namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>Runs when the unit picks up an item, before the unit's components see it.</summary>
        /// <param name="pickedItem">The item the unit picked up.</param>
        public virtual void OnItemPickedUp(Item pickedItem)
        {
        }

        /// <summary>Runs when the unit drops an item, before the unit's components see it; for the items a dying unit drops, before its OnDeath (see Drop).</summary>
        /// <param name="droppedItem">The item the unit dropped.</param>
        public virtual void OnItemDropped(Item droppedItem)
        {
        }

        /// <summary>Runs when the unit takes damage, before the unit's components see it.</summary>
        public virtual void OnDamaged(Damage damage)
        {
        }

        /// <summary>Runs when the unit deals damage, before the unit's components see it.</summary>
        public virtual void OnDealtDamage(Damage damage)
        {
        }

        /// <summary>Runs when the unit dies, before the unit's components see it; the killer is null when no unit killed it. Death is not an end: the unit lasts until its corpse goes, which can be at any time (it decays, explodes or is raised), so a timer made here with After is the unit's and ends with the corpse; a respawn timer is made on the game: Game.Instance.After(30f, Respawn).</summary>
        /// <param name="killerUnit">The unit whose damage killed it; null when no unit did: Kill() or Life set to 0 from code, timed life running out, or its own damage (seen 10-21).</param>
        public virtual void OnDeath(Unit? killerUnit)
        {
        }

        /// <summary>Runs when the unit kills another, before the unit's components see it.</summary>
        /// <param name="killedUnit">The unit it killed.</param>
        public virtual void OnKill(Unit killedUnit)
        {
        }

        /// <summary>Runs when a spell of the unit takes effect (the game's effect event, not the start of the cast), after the cast's ability has seen it and before the unit's components see it.</summary>
        public virtual void OnCast(Cast cast)
        {
        }

        /// <summary>
        /// Runs when the unit is given an order, by a player or by code (inside the call), before the order is carried out and
        /// before the unit's components hear it. <c>order.Cancel()</c> refuses it; an order given here replaces it. The game's own
        /// orders (the stunned order, the order a stun's end gives back, undefend from a unit that dies, is removed or is paused) and Moonwell's own refusing orders run nothing.
        /// </summary>
        public virtual void OnOrdered(Order order)
        {
        }

        /// <summary>Runs when this unit summons another, by Summon or by the game's spell, before its components see it; the summon's Summoner is already this unit. A summon whose scope had ended, which dies at once, runs none.</summary>
        /// <param name="summonedUnit">The unit summoned.</param>
        public virtual void OnSummon(Unit summonedUnit)
        {
        }

        /// <summary>Runs when this unit's Pet changes, by code or as the pet died or left the game, before its components see it; Pet already reads the new one. Not for a master that has left the game itself.</summary>
        /// <param name="before">Its pet until the change, which may be dead or gone; null when it had none.</param>
        public virtual void OnPetChanged(Unit? before)
        {
        }

        /// <summary>Runs when this unit starts an attack (the game's attacked event, before the damage), before its components and the map's components see it. Not for the unit attacked: that is OnAttacked.</summary>
        /// <param name="target">The unit it attacks.</param>
        public virtual void OnAttacking(Unit target)
        {
        }

        /// <summary>Runs when another unit starts an attack on this one (the game's attacked event, before the damage), after the attacker's own reactions and before this unit's components and the map's components see it.</summary>
        /// <param name="attacker">The unit that attacks it.</param>
        public virtual void OnAttacked(Unit attacker)
        {
        }

        /// <summary>Runs when this unit uses an item (the game's use-item event), before its components and the map's components see it. A powerup the game uses up on pick-up is a pick-up, not a use.</summary>
        /// <param name="item">The item used.</param>
        public virtual void OnItemUsed(Item item)
        {
        }

        /// <summary>Runs when this unit starts to cast a spell (the game's channel event, before its mana, cooldown and effect), after the ability's own OnCasting and before its components and the map's components see it. It runs for every ability, with or without a class, but not for a cast the ability's OnCasting refuses, and not for a dummy's. The cast's Ended says how it ends; OnCast is when it takes effect.</summary>
        /// <param name="cast">The cast that starts.</param>
        public virtual void OnCasting(Cast cast)
        {
        }

        /// <summary>Runs when a cast of this unit ends (the game's end-of-cast event), after the ability's own end and before its components and the map's components see it. It runs for every ability, with or without a class, also for a cast the ability's OnCasting refused, and not for a dummy's. The cast's TookEffect and RanToEnd say how it went; it has not ended yet, so what is made on it can still be read.</summary>
        /// <param name="cast">The cast that ends.</param>
        public virtual void OnCastEnded(Cast cast)
        {
        }

        /// <summary>Runs when this unit changes hands (given away with Owner or SetOwner, charmed, possessed), inside the change and before its components and the map's components see it; Owner already reads the new player. Not when it is given to the player that has it.</summary>
        /// <param name="previous">The player that had it until the change.</param>
        public virtual void OnOwnerChanged(Player previous)
        {
        }

        /// <summary>Runs when this building starts a research, inside the order that starts it, before its components see it (decision 213).</summary>
        /// <param name="upgrade">The upgrade researched: its class's object, or a plain Upgrade of its id.</param>
        public virtual void OnResearchStarted(Upgrade upgrade)
        {
        }

        /// <summary>Runs when this building's research is cancelled, before its components see it.</summary>
        /// <param name="upgrade">The upgrade whose research was cancelled.</param>
        public virtual void OnResearchCancelled(Upgrade upgrade)
        {
        }

        /// <summary>Runs when this building's research finishes, after the upgrade's OnResearched for the new level, before its components see it.</summary>
        /// <param name="upgrade">The upgrade researched.</param>
        public virtual void OnResearchFinished(Upgrade upgrade)
        {
        }

        /// <summary>Runs when this building's construction starts, as its builder lays it down, before its components and the map's components see it (J55). The building has come into the game: its OnCreated has run.</summary>
        public virtual void OnConstructionStarted()
        {
        }

        /// <summary>Runs when this building's construction is cancelled, before its components and the map's components see it; the game removes the building right after.</summary>
        public virtual void OnConstructionCancelled()
        {
        }

        /// <summary>Runs when this building's construction finishes, before its components and the map's components see it. An upgrade (a Town Hall to a Keep) is not a construction and runs none of these; see OnUpgradeFinished.</summary>
        public virtual void OnConstructionFinished()
        {
        }

        /// <summary>Runs when this building starts an upgrade of its own (a Town Hall to a Keep), before its components and the map's components see it. The building still has its old type id.</summary>
        public virtual void OnUpgradeStarted()
        {
        }

        /// <summary>Runs when this building's upgrade is cancelled, before its components and the map's components see it. The building has kept its type id. A building destroyed during its upgrade runs nothing here.</summary>
        public virtual void OnUpgradeCancelled()
        {
        }

        /// <summary>Runs when this building's upgrade finishes, before its components and the map's components see it. It runs on this same object, of the class the building came in as, with TypeId already the new type: a map class for the new type is not made or swapped in, and Default stays the first type's.</summary>
        /// <param name="previousTypeId">The type id the building had before the upgrade: the one it had when Moonwell saw the upgrade start, else the last one Moonwell read; 0 when it knows none (a building it first met at its finish).</param>
        public virtual void OnUpgradeFinished(int previousTypeId)
        {
        }

        /// <summary>Runs when this unit's type changes: a morph (Bear Form, Metamorphosis, Burrow, Stone Form, a tech that swaps a type) or a building's upgrade. It runs on this same object, of the class the unit came in as, with its components, declared fields and stats carried over: no class for the new type is made or swapped in. TypeId is already the new type and the stats are the new type's (Stat.SetBase by type id). It runs before the unit's components and the map's components see it, once for a change, after OnUpgradeFinished when an upgrade finished. The game tells of some changes at once (a spell's end, an upgrade's finish) and Moonwell reads the rest within a quarter of a second. A unit the game has removed, and a skin change, are no type change.</summary>
        /// <param name="previousTypeId">The type id the unit had before.</param>
        public virtual void OnTypeChanged(int previousTypeId)
        {
        }

        /// <summary>Runs when this building finishes training a unit, before its components see it; the trained unit has come into the game (its OnCreated and the map's OnUnitCreated have run).</summary>
        /// <param name="trainedUnit">The unit trained.</param>
        public virtual void OnTrained(Unit trainedUnit)
        {
        }

        /// <summary>Runs when a worker brings gold or lumber in to this building, as the game adds it to the player's gathered gold or lumber, before its components and the map's components see it (J109). The game has no delivery event: Moonwell reads one from the player's gathered gold and lumber and the order back to harvest that the game gives the worker in the same instant (probe, 11-28).</summary>
        /// <param name="worker">The worker that brought it.</param>
        /// <param name="gold">The gold brought in; 0 for lumber.</param>
        /// <param name="lumber">The lumber brought in; 0 for gold.</param>
        public virtual void OnDelivered(Unit worker, int gold, int lumber)
        {
        }

        /// <summary>Runs when this shop sells an item, to a player's click or to IssueNeutralImmediateOrder: inside the game's sale, with the gold and lumber already taken and before the buyer's pick-up, so the item has no owner yet (seen 11-08). Before its components see it (decision 214).</summary>
        /// <param name="item">The item sold.</param>
        /// <param name="buyer">The unit that receives it.</param>
        public virtual void OnItemSold(Item item, Unit buyer)
        {
        }

        /// <summary>Runs when a unit sells an item to this shop: before the seller's drop, and before its gold comes; the game removes the item soon after (seen 11-08). Before its components see it.</summary>
        /// <param name="item">The item sold to the shop.</param>
        /// <param name="seller">The unit that sold it.</param>
        public virtual void OnItemPawned(Item item, Unit seller)
        {
        }

        /// <summary>Runs when this shop sells a unit, as a mercenary camp does, on the game's sale event; how it falls among the new unit's other events is not measured. Before its components see it.</summary>
        /// <param name="soldUnit">The unit sold.</param>
        /// <param name="buyer">The unit that bought it.</param>
        public virtual void OnUnitSold(Unit soldUnit, Unit buyer)
        {
        }

        /// <summary>
        /// Runs when the total of one of the unit's own stats changes, after the game has the new number, before its components and the game's and its player's components see it: its modifiers, its base, or a stat it reads
        /// (From, Formula, CappedBy). It runs once for each change of the total, with before the old total, and not when the total did not change (a modifier a stacking rule leaves out, a value a limit holds). A stat it
        /// reads that changes is announced after this one. It may change stats; a chain of more than 16 nested changes in one instant is reported once and the innermost is not announced (the game drops deeper chains silently). A change the game makes on its own
        /// (a tome, an item's bonus) is seen at the hero's next level-up or the stat's next change; setting a type's base or a stat's Least or Most announces nothing.
        /// </summary>
        /// <param name="stat">The stat whose total changed.</param>
        /// <param name="before">Its total before the change.</param>
        public virtual void OnStatChanged(Stat stat, float before)
        {
        }

        /// <summary>Runs when the unit puts an item into its 3.0 equipment slots, after the item's OnEquipped, before its components see it (decision 215).</summary>
        /// <param name="equippedItem">The item equipped.</param>
        public virtual void OnItemEquipped(Item equippedItem)
        {
        }

        /// <summary>Runs when an item the unit had equipped leaves its equipment slots, after the item's OnUnequipped, before its components see it.</summary>
        /// <param name="unequippedItem">The item unequipped.</param>
        public virtual void OnItemUnequipped(Item unequippedItem)
        {
        }

        /// <summary>Runs when a player selects the unit, before the unit's components see it: a click, a drag, a control group or code, as the game's event says, so a click on a unit already selected runs it again. It comes a moment after Select (0.1 to 0.2 s in single player, the network's delay online), and Selection already holds the unit. A unit the game drops from a selection with no event (it dies, is removed, hidden, gets Locust or changes hands) runs no OnDeselected (decision 203).</summary>
        /// <param name="selectingPlayer">The player who selected it.</param>
        public virtual void OnSelected(Player selectingPlayer)
        {
        }

        /// <summary>Runs when a player deselects the unit, before the unit's components see it; Selection no longer holds it. A click on another unit, a drag or a control group deselects every unit first, even one selected again in the same instant.</summary>
        /// <param name="deselectingPlayer">The player who deselected it.</param>
        public virtual void OnDeselected(Player deselectingPlayer)
        {
        }

        /// <summary>Runs when the unit is loaded into a transport, before the unit's components see it, then the transport's OnCargoLoaded. The unit's place reads where it was loaded until it comes out (seen 11-08).</summary>
        /// <param name="carryingTransport">The transport it is in.</param>
        public virtual void OnLoaded(Unit carryingTransport)
        {
        }

        /// <summary>Runs when the unit comes out of its transport, before the unit's components see it: unloaded, or let out because the transport died or was removed (the game puts it down alive where the transport was; seen 11-08). For a transport Moonwell removes (Remove(), or its scope ending) it runs as the transport begins to end, before its OnLeave, while the game still has the unit aboard: the game puts it down just after (seen 11-09). A unit that dies or leaves the game inside runs none.</summary>
        /// <param name="carryingTransport">The transport it was in.</param>
        public virtual void OnUnloaded(Unit carryingTransport)
        {
        }

        /// <summary>Runs when a unit is loaded into this transport, after the unit and its components saw it, before this unit's components see it.</summary>
        /// <param name="loadedUnit">The unit loaded.</param>
        public virtual void OnCargoLoaded(Unit loadedUnit)
        {
        }

        /// <summary>Runs when a unit comes out of this transport, after the unit and its components saw it, before this unit's components see it; Cargo no longer holds it.</summary>
        /// <param name="unloadedUnit">The unit that came out.</param>
        public virtual void OnCargoUnloaded(Unit unloadedUnit)
        {
        }
    }
}
