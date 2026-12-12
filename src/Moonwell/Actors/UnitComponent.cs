namespace Moonwell
{
    /// <summary>A component on a unit, which reacts to the unit's events.</summary>
    public abstract class UnitComponent : Component
    {
        /// <summary>The table behind ComponentHooks, made on first use so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static HookTable? componentHooks;

        /// <summary>The reactions of unit components, named as Unit's are.</summary>
        internal static HookTable ComponentHooks
        {
            get
            {
                if (componentHooks == null)
                {
                    componentHooks = new HookTable(typeof(UnitComponent), new string[] { "OnItemPickedUp", "OnItemDropped", "OnDamaged", "OnDealtDamage", "OnDeath", "OnKill", "OnCast", "OnLevelUp", "OnSkillLearned", "OnOrdered", "OnSelected", "OnDeselected", "OnSummon", "OnLoaded", "OnUnloaded", "OnCargoLoaded", "OnCargoUnloaded", "OnItemEquipped", "OnItemUnequipped" }, new int[] { Hook.OnItemPickedUp, Hook.OnItemDropped, Hook.OnDamaged, Hook.OnDealtDamage, Hook.OnDeath, Hook.OnKill, Hook.OnCast, Hook.OnLevelUp, Hook.OnSkillLearned, Hook.OnOrdered, Hook.OnSelection, Hook.OnSelection, Hook.OnSummon, Hook.OnTransport, Hook.OnTransport, Hook.OnTransport, Hook.OnTransport, Hook.OnItemPickedUp, Hook.OnItemDropped }, names2: new string[] { "OnResearchStarted", "OnResearchCancelled", "OnResearchFinished", "OnItemSold", "OnItemPawned", "OnUnitSold", "OnStatChanged", "OnConstructionStarted", "OnConstructionCancelled", "OnConstructionFinished", "OnTrained", "OnDelivered", "OnPetChanged", "OnUpgradeStarted", "OnUpgradeCancelled", "OnUpgradeFinished", "OnAttacking", "OnAttacked", "OnItemUsed", "OnCasting", "OnOwnerChanged", "OnCastEnded", "OnRevived", "OnTypeChanged" }, bits2: new int[] { Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnStatChanged, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnTrained, Hook2.OnDelivered, Hook2.OnPetChanged, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnAttack, Hook2.OnAttack, Hook2.OnItemUse, Hook2.OnCastStart, Hook2.OnOwnerChange, Hook2.OnCastEnd, Hook2.OnRevive, Hook2.OnTypeChange });
                }

                return componentHooks;
            }
        }

        /// <summary>The unit this component is on; null before the component is added, though its type does not say so (read it from OnAdded on).</summary>
        [LocalSafe]
        public Unit Unit => (Unit)Actor;

        /// <summary>The reactions this kind of component declares.</summary>
        internal override HookTable Table => ComponentHooks;

        /// <summary>Runs when the unit picks up an item.</summary>
        /// <param name="pickedItem">The item the unit picked up.</param>
        public virtual void OnItemPickedUp(Item pickedItem)
        {
        }

        /// <summary>Runs when the unit drops an item.</summary>
        /// <param name="droppedItem">The item the unit dropped.</param>
        public virtual void OnItemDropped(Item droppedItem)
        {
        }

        /// <summary>Runs when the unit takes damage.</summary>
        public virtual void OnDamaged(Damage damage)
        {
        }

        /// <summary>Runs when the unit deals damage.</summary>
        public virtual void OnDealtDamage(Damage damage)
        {
        }

        /// <summary>Runs when the unit dies; the killer is null when no unit killed it. A timer made here with After is the component's, which ends when the unit leaves the game, as its corpse goes; a respawn timer is made on the game: Game.Instance.After(60f, Respawn).</summary>
        /// <param name="killerUnit">The unit whose damage killed it; null when no unit did: Kill() or Life set to 0 from code, timed life running out, or its own damage (seen 10-21).</param>
        public virtual void OnDeath(Unit? killerUnit)
        {
        }

        /// <summary>Runs when the unit kills another.</summary>
        /// <param name="killedUnit">The unit it killed.</param>
        public virtual void OnKill(Unit killedUnit)
        {
        }

        /// <summary>Runs when a spell of the unit takes effect (the game's effect event, not the start of the cast).</summary>
        public virtual void OnCast(Cast cast)
        {
        }

        /// <summary>Runs when the unit is given an order, after its class has heard it; <c>order.Cancel()</c> refuses it, and an order given here replaces it.</summary>
        public virtual void OnOrdered(Order order)
        {
        }

        /// <summary>Runs when the unit summons another, after its class has seen it (see Unit.OnSummon).</summary>
        /// <param name="summonedUnit">The unit summoned.</param>
        public virtual void OnSummon(Unit summonedUnit)
        {
        }

        /// <summary>Runs when the unit's Pet changes, after its class has seen it (see Unit.OnPetChanged).</summary>
        /// <param name="before">Its pet until the change; null when it had none.</param>
        public virtual void OnPetChanged(Unit? before)
        {
        }

        /// <summary>Runs when the unit starts an attack, after its class has seen it (see Unit.OnAttacking).</summary>
        /// <param name="target">The unit it attacks.</param>
        public virtual void OnAttacking(Unit target)
        {
        }

        /// <summary>Runs when another unit starts an attack on the unit, after its class has seen it (see Unit.OnAttacked).</summary>
        /// <param name="attacker">The unit that attacks it.</param>
        public virtual void OnAttacked(Unit attacker)
        {
        }

        /// <summary>Runs when the unit uses an item, after its class has seen it (see Unit.OnItemUsed).</summary>
        /// <param name="item">The item used.</param>
        public virtual void OnItemUsed(Item item)
        {
        }

        /// <summary>Runs when the unit starts to cast a spell, after its class has seen it (see Unit.OnCasting).</summary>
        /// <param name="cast">The cast that starts.</param>
        public virtual void OnCasting(Cast cast)
        {
        }

        /// <summary>Runs when a cast of the unit ends, after its class has seen it (see Unit.OnCastEnded).</summary>
        /// <param name="cast">The cast that ends.</param>
        public virtual void OnCastEnded(Cast cast)
        {
        }

        /// <summary>Runs when the unit changes hands, after its class has seen it (see Unit.OnOwnerChanged).</summary>
        /// <param name="previous">The player that had it until the change.</param>
        public virtual void OnOwnerChanged(Player previous)
        {
        }

        /// <summary>Runs when the unit, a hero, is revived, after its class has seen it (see Hero.OnRevived). It runs only for a hero.</summary>
        public virtual void OnRevived()
        {
        }

        /// <summary>Runs when the unit, a building, starts a research, after its class has seen it (see Unit.OnResearchStarted).</summary>
        /// <param name="upgrade">The upgrade researched.</param>
        public virtual void OnResearchStarted(Upgrade upgrade)
        {
        }

        /// <summary>Runs when the unit's research is cancelled, after its class has seen it.</summary>
        /// <param name="upgrade">The upgrade whose research was cancelled.</param>
        public virtual void OnResearchCancelled(Upgrade upgrade)
        {
        }

        /// <summary>Runs when the unit's research finishes, after its class has seen it (see Unit.OnResearchFinished).</summary>
        /// <param name="upgrade">The upgrade researched.</param>
        public virtual void OnResearchFinished(Upgrade upgrade)
        {
        }

        /// <summary>Runs when the unit's construction starts, after its class has seen it (see Unit.OnConstructionStarted).</summary>
        public virtual void OnConstructionStarted()
        {
        }

        /// <summary>Runs when the unit's construction is cancelled, after its class has seen it.</summary>
        public virtual void OnConstructionCancelled()
        {
        }

        /// <summary>Runs when the unit's construction finishes, after its class has seen it.</summary>
        public virtual void OnConstructionFinished()
        {
        }

        /// <summary>Runs when the unit's upgrade starts, after its class has seen it (see Unit.OnUpgradeStarted).</summary>
        public virtual void OnUpgradeStarted()
        {
        }

        /// <summary>Runs when the unit's upgrade is cancelled, after its class has seen it.</summary>
        public virtual void OnUpgradeCancelled()
        {
        }

        /// <summary>Runs when the unit's upgrade finishes, after its class has seen it (see Unit.OnUpgradeFinished).</summary>
        /// <param name="previousTypeId">The type id the building had before the upgrade.</param>
        public virtual void OnUpgradeFinished(int previousTypeId)
        {
        }

        /// <summary>Runs when the unit's type changes, after its class has seen it (see Unit.OnTypeChanged).</summary>
        /// <param name="previousTypeId">The type id the unit had before.</param>
        public virtual void OnTypeChanged(int previousTypeId)
        {
        }

        /// <summary>Runs when the unit, a building, finishes training a unit, after its class has seen it (see Unit.OnTrained).</summary>
        /// <param name="trainedUnit">The unit trained.</param>
        public virtual void OnTrained(Unit trainedUnit)
        {
        }

        /// <summary>Runs when a worker brings gold or lumber in to the unit, a building, after its class has seen it (see Unit.OnDelivered).</summary>
        /// <param name="worker">The worker that brought it.</param>
        /// <param name="gold">The gold brought in; 0 for lumber.</param>
        /// <param name="lumber">The lumber brought in; 0 for gold.</param>
        public virtual void OnDelivered(Unit worker, int gold, int lumber)
        {
        }

        /// <summary>Runs when the unit, a shop, sells an item, after its class has seen it (see Unit.OnItemSold).</summary>
        /// <param name="item">The item sold.</param>
        /// <param name="buyer">The unit that receives it.</param>
        public virtual void OnItemSold(Item item, Unit buyer)
        {
        }

        /// <summary>Runs when a unit sells an item to the unit, a shop, after its class has seen it (see Unit.OnItemPawned).</summary>
        /// <param name="item">The item sold to the shop.</param>
        /// <param name="seller">The unit that sold it.</param>
        public virtual void OnItemPawned(Item item, Unit seller)
        {
        }

        /// <summary>Runs when the unit, a shop, sells a unit, after its class has seen it (see Unit.OnUnitSold).</summary>
        /// <param name="soldUnit">The unit sold.</param>
        /// <param name="buyer">The unit that bought it.</param>
        public virtual void OnUnitSold(Unit soldUnit, Unit buyer)
        {
        }

        /// <summary>Runs when the total of one of the unit's own stats changes, after its class has seen it (see Unit.OnStatChanged).</summary>
        /// <param name="stat">The stat whose total changed.</param>
        /// <param name="before">Its total before the change.</param>
        public virtual void OnStatChanged(Stat stat, float before)
        {
        }

        /// <summary>Runs when the unit equips an item, after its class has seen it (see Unit.OnItemEquipped).</summary>
        /// <param name="equippedItem">The item equipped.</param>
        public virtual void OnItemEquipped(Item equippedItem)
        {
        }

        /// <summary>Runs when an item the unit had equipped leaves its equipment slots, after its class has seen it.</summary>
        /// <param name="unequippedItem">The item unequipped.</param>
        public virtual void OnItemUnequipped(Item unequippedItem)
        {
        }

        /// <summary>Runs when a player selects the unit, after its class has seen it (see Unit.OnSelected).</summary>
        /// <param name="selectingPlayer">The player who selected it.</param>
        public virtual void OnSelected(Player selectingPlayer)
        {
        }

        /// <summary>Runs when a player deselects the unit, after its class has seen it (see Unit.OnDeselected).</summary>
        /// <param name="deselectingPlayer">The player who deselected it.</param>
        public virtual void OnDeselected(Player deselectingPlayer)
        {
        }

        /// <summary>Runs when the unit is loaded into a transport, after its class has seen it (see Unit.OnLoaded).</summary>
        /// <param name="carryingTransport">The transport it is in.</param>
        public virtual void OnLoaded(Unit carryingTransport)
        {
        }

        /// <summary>Runs when the unit comes out of its transport, after its class has seen it (see Unit.OnUnloaded).</summary>
        /// <param name="carryingTransport">The transport it was in.</param>
        public virtual void OnUnloaded(Unit carryingTransport)
        {
        }

        /// <summary>Runs when a unit is loaded into this transport, after the transport's class has seen it (see Unit.OnCargoLoaded).</summary>
        /// <param name="loadedUnit">The unit loaded.</param>
        public virtual void OnCargoLoaded(Unit loadedUnit)
        {
        }

        /// <summary>Runs when a unit comes out of this transport, after the transport's class has seen it (see Unit.OnCargoUnloaded).</summary>
        /// <param name="unloadedUnit">The unit that came out.</param>
        public virtual void OnCargoUnloaded(Unit unloadedUnit)
        {
        }

        /// <summary>Runs when the unit, a hero, gains a level, once for each level gained, after the hero's own OnLevelUp; never on a unit that is not a hero.</summary>
        /// <param name="reachedLevel">The level gained. In a jump of several levels (the game fires one event for it) Level already reads the last.</param>
        public virtual void OnLevelUp(int reachedLevel)
        {
        }

        /// <summary>Runs when the unit, a hero, learns a skill or raises its level, after the hero's own OnSkillLearned; never on a unit that is not a hero. The skill point is not spent yet: the hero's SkillPoints reads one more than after (seen 11-02).</summary>
        /// <param name="learnedAbility">The ability learned; its Level reads the new level.</param>
        public virtual void OnSkillLearned(Ability learnedAbility)
        {
        }
    }
}
