namespace Moonwell
{
    /// <summary>A component that reacts to events of the map as a whole, such as the game's start.</summary>
    public abstract class MapComponent : Component
    {
        /// <summary>Internal, as only a game component or a player component can be added to anything.</summary>
        internal MapComponent()
        {
        }

        /// <summary>The table behind MapHooks, made on first use so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static HookTable? mapHooks;

        /// <summary>The reactions of map components; declared here, so that an override in a subclass is found.</summary>
        internal static HookTable MapHooks
        {
            get
            {
                if (mapHooks == null)
                {
                    mapHooks = new HookTable(typeof(MapComponent), new[] { "OnGameStart", "OnUnitCreated", "OnUnitDamaged", "OnUnitDied", "OnUnitCast", "OnLeave", "OnHeroLevelUp", "OnHeroSkillLearned", "OnUnitOrdered", "OnUnitSelected", "OnUnitDeselected", "OnSelectionChanged", "OnAllianceChanged", "OnUnitSummoned", "OnUnitLoaded", "OnUnitUnloaded" }, new[] { Hook.OnGameStart, Hook.OnUnitCreated, Hook.OnUnitDamaged, Hook.OnUnitDied, Hook.OnUnitCast, Hook.OnLeave, Hook.OnHeroLevelUp, Hook.OnHeroSkillLearned, Hook.OnUnitOrdered, Hook.OnSelection, Hook.OnSelection, Hook.OnSelection, Hook.OnAllianceChanged, Hook.OnSummon, Hook.OnTransport, Hook.OnTransport }, names2: new[] { "OnUnitStatChanged", "OnPlayerStatChanged", "OnConstructionStarted", "OnConstructionCancelled", "OnConstructionFinished", "OnDelivered", "OnUnitPetChanged", "OnItemPickedUp", "OnItemDropped", "OnItemSold", "OnUnitSold", "OnUpgradeStarted", "OnUpgradeCancelled", "OnUpgradeFinished", "OnUnitRemoved", "OnUnitAttacked", "OnItemUsed", "OnUnitCasting", "OnUnitOwnerChanged", "OnUnitCastEnded", "OnTrainStarted", "OnTrainCancelled", "OnTrained", "OnHeroRevived", "OnUnitTypeChanged" }, bits2: new[] { Hook2.OnStatChanged, Hook2.OnStatChanged, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnDelivered, Hook2.OnPetChanged, Hook2.OnMapItem, Hook2.OnMapItem, Hook2.OnMapSale, Hook2.OnMapSale, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnUnitRemoved, Hook2.OnAttack, Hook2.OnItemUse, Hook2.OnCastStart, Hook2.OnOwnerChange, Hook2.OnCastEnd, Hook2.OnMapTrain, Hook2.OnMapTrain, Hook2.OnMapTrain, Hook2.OnRevive, Hook2.OnTypeChange });
                }

                return mapHooks;
            }
        }

        /// <summary>Runs when a building's construction starts, after the building and its components have seen it: on the game's components for every building, and on its owner's for its own (J55).</summary>
        /// <param name="building">The building under construction.</param>
        public virtual void OnConstructionStarted(Unit building)
        {
        }

        /// <summary>Runs when a building's construction is cancelled, after the building and its components have seen it; the game removes the building right after.</summary>
        /// <param name="building">The building whose construction was cancelled.</param>
        public virtual void OnConstructionCancelled(Unit building)
        {
        }

        /// <summary>Runs when a building's construction finishes, after the building and its components have seen it.</summary>
        /// <param name="building">The building finished.</param>
        public virtual void OnConstructionFinished(Unit building)
        {
        }

        /// <summary>Runs when a building's own upgrade (a Town Hall to a Keep) starts, after the building and its components have seen it: on the game's components for every building, and on its owner's for its own. The building still has its old type id.</summary>
        /// <param name="building">The building that starts upgrading.</param>
        public virtual void OnUpgradeStarted(Unit building)
        {
        }

        /// <summary>Runs when a building's upgrade is cancelled, after the building and its components have seen it.</summary>
        /// <param name="building">The building whose upgrade was cancelled.</param>
        public virtual void OnUpgradeCancelled(Unit building)
        {
        }

        /// <summary>Runs when a building's upgrade finishes, after the building and its components have seen it. It is the same object as before; its TypeId is the new type.</summary>
        /// <param name="building">The building upgraded.</param>
        /// <param name="previousTypeId">The type id the building had before the upgrade.</param>
        public virtual void OnUpgradeFinished(Unit building, int previousTypeId)
        {
        }

        /// <summary>Runs when a unit's type changes (a morph, a building's upgrade), for the game's components, then the owner's player's, after the unit and its components saw it (see Unit.OnTypeChanged). It is the same object as before; its TypeId is the new type.</summary>
        /// <param name="unit">The unit whose type changed.</param>
        /// <param name="previousTypeId">The type id the unit had before.</param>
        public virtual void OnUnitTypeChanged(Unit unit, int previousTypeId)
        {
        }

        /// <summary>Runs when a worker brings gold or lumber in to a building, after the building and its components have seen it: on the game's components for every worker, and on the worker's player's for its own (J109; see Unit.OnDelivered). Gold or lumber that comes in with no trip (a wisp's lumber, an acolyte's gold) runs none.</summary>
        /// <param name="worker">The worker that brought it.</param>
        /// <param name="building">The building it was brought to.</param>
        /// <param name="gold">The gold brought in; 0 for lumber.</param>
        /// <param name="lumber">The lumber brought in; 0 for gold.</param>
        public virtual void OnDelivered(Unit worker, Unit building, int gold, int lumber)
        {
        }

        /// <summary>Runs when the game starts, once, for a component on the game or on a player. A component added during the start, by another one's <c>OnGameStart</c> or <c>OnAdded</c>, runs it too, after those already there; one added after the start does not, so it does its work in <c>OnAdded</c>.</summary>
        public virtual void OnGameStart()
        {
        }

        /// <summary>Runs once for each unit Moonwell takes in as it comes into the game: made by code, trained, summoned, or placed in World Editor. A unit that came in while nothing wanted OnUnitCreated, and that Moonwell takes in later (when it is first hit, cast at or found), runs none. A unit that another reaction to its own entry (an area's enter) takes in first still runs it once, when its entry arrives, after that reaction. For the game's components, then the owner's player components.</summary>
        /// <param name="createdUnit">The unit that came into the game.</param>
        public virtual void OnUnitCreated(Unit createdUnit)
        {
        }

        /// <summary>Runs when a unit leaves the game (when removed by code or swept after dying), after its own OnLeave: for the game's components, then its owner's player components.</summary>
        /// <param name="removedUnit">The unit leaving the game.</param>
        public virtual void OnUnitRemoved(Unit removedUnit)
        {
        }

        /// <summary>Runs when a unit in the map takes damage, for the game's components, then the components of the players involved.</summary>
        public virtual void OnUnitDamaged(Damage damage)
        {
        }

        /// <summary>Runs when a unit in the map dies, for the game's components, then the components of the players involved.</summary>
        /// <param name="dyingUnit">The unit that died.</param>
        /// <param name="killerUnit">The unit whose damage killed it; null when no unit did: Kill() or Life set to 0 from code, timed life running out, or its own damage (seen 10-21).</param>
        public virtual void OnUnitDied(Unit dyingUnit, Unit? killerUnit)
        {
        }

        /// <summary>Runs when a unit in the map is given an order, for the game's components, then the components of the unit's player, after the unit and its components heard it; <c>order.Cancel()</c> refuses it.</summary>
        public virtual void OnUnitOrdered(Order order)
        {
        }

        /// <summary>Runs when a unit summons another, by Summon or by the game's spell, for the game's components, then the summoner's player's, after the summoner and its components saw it (see Unit.OnSummon).</summary>
        /// <param name="summoningUnit">The unit that summoned.</param>
        /// <param name="summonedUnit">The unit summoned.</param>
        public virtual void OnUnitSummoned(Unit summoningUnit, Unit summonedUnit)
        {
        }

        /// <summary>Runs when a unit starts an attack (the game's attacked event, before the damage), for the game's components, then the attacker's player's, then the attacked unit's when that is another player, after the two units and their components saw it (see Unit.OnAttacking and Unit.OnAttacked).</summary>
        /// <param name="attacker">The unit that starts the attack.</param>
        /// <param name="target">The unit it attacks.</param>
        public virtual void OnUnitAttacked(Unit attacker, Unit target)
        {
        }

        /// <summary>Runs when a unit uses an item (the game's use-item event), for any unit and item, with or without a class, for the game's components, then the unit's player's, after the unit and its components saw it (see Unit.OnItemUsed).</summary>
        /// <param name="usingUnit">The unit that used the item.</param>
        /// <param name="usedItem">The item used.</param>
        public virtual void OnItemUsed(Unit usingUnit, Item usedItem)
        {
        }

        /// <summary>Runs when a unit in the map starts to cast a spell (the game's channel event; OnUnitCast is when it takes effect), for the game's components, then the caster's player's, after the caster and its components saw it (see Unit.OnCasting).</summary>
        /// <param name="cast">The cast that starts.</param>
        public virtual void OnUnitCasting(Cast cast)
        {
        }

        /// <summary>Runs when a cast of a unit in the map ends (the game's end-of-cast event), for the game's components, then the caster's player's, after the caster and its components saw it (see Unit.OnCastEnded).</summary>
        /// <param name="cast">The cast that ends.</param>
        public virtual void OnUnitCastEnded(Cast cast)
        {
        }

        /// <summary>Runs when a unit changes hands, for the game's components, then the new owner's player's, then the previous owner's, after the unit and its components saw it (see Unit.OnOwnerChanged).</summary>
        /// <param name="unit">The unit that changed hands; unit.Owner reads the new player.</param>
        /// <param name="previous">The player that had it until the change.</param>
        public virtual void OnUnitOwnerChanged(Unit unit, Player previous)
        {
        }

        /// <summary>Runs when a building starts to train a unit (the game's train start event), for the game's components, then the building's owner's, for any building, with or without a class. The unit is not made until the training finishes (OnTrained).</summary>
        /// <param name="building">The building that trains it.</param>
        /// <param name="unitTypeId">The type id of the unit being trained.</param>
        public virtual void OnTrainStarted(Unit building, int unitTypeId)
        {
        }

        /// <summary>Runs when a building's training of a unit is cancelled (the game's train cancel event), for the game's components, then the building's owner's. A building destroyed while it trains runs nothing here.</summary>
        /// <param name="building">The building that trained it.</param>
        /// <param name="unitTypeId">The type id of the unit that was being trained.</param>
        public virtual void OnTrainCancelled(Unit building, int unitTypeId)
        {
        }

        /// <summary>Runs when a building finishes training a unit, for the game's components, then the building's owner's, after the building's own OnTrained and its components'. The trained unit has come into the game: its OnCreated and OnUnitCreated have run.</summary>
        /// <param name="building">The building that trained it.</param>
        /// <param name="trainedUnit">The unit trained.</param>
        public virtual void OnTrained(Unit building, Unit trainedUnit)
        {
        }

        /// <summary>Runs when a hero is revived (the game's hero revive finish event), for the game's components, then the hero's player's, after the hero and its components saw it (see Hero.OnRevived).</summary>
        /// <param name="revivedHero">The hero that came back.</param>
        public virtual void OnHeroRevived(Hero revivedHero)
        {
        }

        /// <summary>Runs when a unit's Pet changes, for the game's components, then the unit's player's, after the unit and its components saw it (see Unit.OnPetChanged).</summary>
        /// <param name="unit">The unit whose pet changed; unit.Pet reads the new one.</param>
        /// <param name="before">Its pet until the change; null when it had none.</param>
        public virtual void OnUnitPetChanged(Unit unit, Unit? before)
        {
        }

        /// <summary>Runs when a unit picks up an item, for any unit and item, whether or not either has a class (Moonwell takes both in), for the game's components, then the picking unit's player's. It runs after the item's OnPickedUp, the unit's OnItemPickedUp and their components, and not when one of those dropped or removed the item or ended the unit. A powerup the game uses up on pick-up runs it too. Needs no component on the unit: a map whose items are imported objects can react here.</summary>
        /// <param name="pickingUnit">The unit that picked the item up.</param>
        /// <param name="pickedItem">The item picked up.</param>
        public virtual void OnItemPickedUp(Unit pickingUnit, Item pickedItem)
        {
        }

        /// <summary>Runs when a unit drops an item, for any unit and item, whether or not either has a class, for the game's components, then the dropping unit's player's, after the item's OnDropped, the unit's OnItemDropped and their components. The game fires it for a move between slots too, and for the items a dying unit drops; see Unit.OnItemDropped.</summary>
        /// <param name="droppingUnit">The unit that dropped the item.</param>
        /// <param name="droppedItem">The item dropped.</param>
        public virtual void OnItemDropped(Unit droppingUnit, Item droppedItem)
        {
        }

        /// <summary>Runs when a shop sells an item (a player's click or IssueNeutralImmediateOrder), for the game's components, then the buying unit's player's, then the shop's player's when that is another (a neutral shop's: Neutral Passive), after the shop's OnItemSold and its components. It runs inside the game's sale, before the buyer's pick-up (seen 11-08), so the item has no owner yet and the buyer's OnItemPickedUp and the map's OnItemPickedUp come after. Runs for any shop and item, whether or not either has a class. A pawn (a unit selling to a shop) and a unit sold run none.</summary>
        /// <param name="soldItem">The item sold.</param>
        /// <param name="sellingShop">The shop that sold it.</param>
        /// <param name="buyingUnit">The unit that receives it.</param>
        public virtual void OnItemSold(Item soldItem, Unit sellingShop, Unit buyingUnit)
        {
        }

        /// <summary>Runs when a shop sells a unit, a mercenary or a hero of a tavern (since 0.63.0), for the game's components, then the buying unit's player's, then the shop's player's, after the shop and its components saw it (see Unit.OnUnitSold).</summary>
        /// <param name="soldUnit">The unit that was sold.</param>
        /// <param name="sellingShop">The shop that sold it.</param>
        /// <param name="buyingUnit">The unit that bought it.</param>
        public virtual void OnUnitSold(Unit soldUnit, Unit sellingShop, Unit buyingUnit)
        {
        }

        /// <summary>Runs when a player selects a unit, for the game's components, then the selecting player's, whoever owns the unit, after the unit and its components saw it (see Unit.OnSelected).</summary>
        /// <param name="selectedUnit">The unit selected.</param>
        /// <param name="selectingPlayer">The player who selected it.</param>
        public virtual void OnUnitSelected(Unit selectedUnit, Player selectingPlayer)
        {
        }

        /// <summary>Runs when a unit is loaded into a transport, for the game's components, then the cargo's player's, after the cargo, the transport and their components saw it (see Unit.OnLoaded).</summary>
        /// <param name="loadedUnit">The unit loaded.</param>
        /// <param name="carryingTransport">The transport it is in.</param>
        public virtual void OnUnitLoaded(Unit loadedUnit, Unit carryingTransport)
        {
        }

        /// <summary>Runs when a unit comes out of a transport, for the game's components, then the cargo's player's, after the cargo, the transport and their components saw it (see Unit.OnUnloaded).</summary>
        /// <param name="unloadedUnit">The unit that came out.</param>
        /// <param name="carryingTransport">The transport it was in.</param>
        public virtual void OnUnitUnloaded(Unit unloadedUnit, Unit carryingTransport)
        {
        }

        /// <summary>Runs when a player deselects a unit, for the game's components, then the deselecting player's, after the unit and its components saw it (see Unit.OnDeselected).</summary>
        /// <param name="deselectedUnit">The unit deselected.</param>
        /// <param name="deselectingPlayer">The player who deselected it.</param>
        public virtual void OnUnitDeselected(Unit deselectedUnit, Player deselectingPlayer)
        {
        }

        /// <summary>Runs once when a player's selection has changed, for the game's components, then that player's: after the instant's selection events are all in (a drag over twelve units is one change, not 24), and only when the units or their order differ from the last time it ran for the player. Read player.Selection inside. A unit the game drops with no event (it dies, is removed, hidden, gets Locust or changes hands) shows at the next change (decision 341).</summary>
        /// <param name="player">The player whose selection changed.</param>
        public virtual void OnSelectionChanged(Player player)
        {
        }

        /// <summary>Runs when a spell of a unit in the map takes effect (the game's effect event, not the start of the cast; OnCasting on the ability is the start), for the game's components, then the components of the caster's player.</summary>
        public virtual void OnUnitCast(Cast cast)
        {
        }

        /// <summary>Runs when a player leaves the game, for the game's components, then the leaving player's. A player taken out by Win or Lose has not left: it runs none.</summary>
        /// <param name="leavingPlayer">The player who left.</param>
        public virtual void OnLeave(Player leavingPlayer)
        {
        }

        /// <summary>
        /// Runs when one player changes what it gives another, by Moonwell's code, a native or the game, inside the change: for
        /// the game's components, then the giving player's, then the receiving player's, once for each pair that changed
        /// (decision 198).
        /// </summary>
        /// <param name="givingPlayer">The player whose alliance changed; givingPlayer.AllianceWith(receivingPlayer) reads it now.</param>
        /// <param name="receivingPlayer">The player it gives the alliance to.</param>
        /// <param name="before">What the giving player gave until the change.</param>
        public virtual void OnAllianceChanged(Player givingPlayer, Player receivingPlayer, Alliance before)
        {
        }

        /// <summary>Runs when a hero in the map gains a level, once for each level gained, for the game's components, then the components of the hero's player.</summary>
        /// <param name="leveledHero">The hero that gained the level.</param>
        /// <param name="reachedLevel">The level gained. In a jump of several levels (the game fires one event for it, and this runs once for each level) the hero's Level already reads the last: <c>if (reachedLevel == leveledHero.Level)</c> acts once for the jump.</param>
        public virtual void OnHeroLevelUp(Hero leveledHero, int reachedLevel)
        {
        }

        /// <summary>
        /// Runs when the total of a unit's stat changes, for the game's components, then the components of the unit's player, after the unit and its components saw it (see Unit.OnStatChanged): once for each
        /// change, with before the old total, and not when the total did not change. It may change stats; a chain of more than 16 nested changes in one instant is reported once and the innermost is not announced (the game drops deeper chains silently).
        /// </summary>
        /// <param name="unit">The unit whose stat changed.</param>
        /// <param name="stat">The stat whose total changed.</param>
        /// <param name="before">Its total before the change.</param>
        public virtual void OnUnitStatChanged(Unit unit, Stat stat, float before)
        {
        }

        /// <summary>Runs when the total of a player's own stat changes, for the game's components, then that player's components (see OnUnitStatChanged); a player takes the map's own stats only.</summary>
        /// <param name="player">The player whose stat changed.</param>
        /// <param name="stat">The stat whose total changed.</param>
        /// <param name="before">Its total before the change.</param>
        public virtual void OnPlayerStatChanged(Player player, Stat stat, float before)
        {
        }

        /// <summary>Runs when a hero in the map learns a skill or raises its level, for the game's components, then the components of the hero's player. The skill point is not spent yet: the hero's SkillPoints reads one more than after (seen 11-02).</summary>
        /// <param name="learningHero">The hero that learned the skill.</param>
        /// <param name="learnedAbility">The ability learned; its Level reads the new level.</param>
        public virtual void OnHeroSkillLearned(Hero learningHero, Ability learnedAbility)
        {
        }

        /// <summary>The reactions this kind of component declares.</summary>
        internal override HookTable Table => MapHooks;
    }
}
