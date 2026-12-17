using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>A unit of the game: an object of its declared class, which holds the components the class starts with.</summary>
    public partial class Unit : Widget
    {
        /// <summary>The table behind UnitHooks, made on first use. A static initializer would not do: CSharp.lua runs it when the class is first indexed, and a map's static Dictionary keyed by Unit does that while the script loads, before this file has its imports.</summary>
        private static HookTable? unitHooks;

        /// <summary>The reactions of units; declared here, so that an override in a subclass is found.</summary>
        internal static HookTable UnitHooks
        {
            get
            {
                if (unitHooks == null)
                {
                    unitHooks = new HookTable(typeof(Unit), new string[] { "OnItemPickedUp", "OnItemDropped", "OnDamaged", "OnDealtDamage", "OnDeath", "OnKill", "OnCast", "OnOrdered", "OnSelected", "OnDeselected", "OnSummon", "OnLoaded", "OnUnloaded", "OnCargoLoaded", "OnCargoUnloaded", "OnItemEquipped", "OnItemUnequipped" }, new int[] { Hook.OnItemPickedUp, Hook.OnItemDropped, Hook.OnDamaged, Hook.OnDealtDamage, Hook.OnDeath, Hook.OnKill, Hook.OnCast, Hook.OnOrdered, Hook.OnSelection, Hook.OnSelection, Hook.OnSummon, Hook.OnTransport, Hook.OnTransport, Hook.OnTransport, Hook.OnTransport, Hook.OnItemPickedUp, Hook.OnItemDropped }, names2: new string[] { "OnResearchStarted", "OnResearchCancelled", "OnResearchFinished", "OnItemSold", "OnItemPawned", "OnUnitSold", "OnStatChanged", "OnConstructionStarted", "OnConstructionCancelled", "OnConstructionFinished", "OnTrained", "OnDelivered", "OnPetChanged", "OnUpgradeStarted", "OnUpgradeCancelled", "OnUpgradeFinished", "OnAttacking", "OnAttacked", "OnItemUsed", "OnCasting", "OnOwnerChanged", "OnCastEnded", "OnTypeChanged" }, bits2: new int[] { Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnResearchOrSale, Hook2.OnStatChanged, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnConstruction, Hook2.OnTrained, Hook2.OnDelivered, Hook2.OnPetChanged, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnUpgrade, Hook2.OnAttack, Hook2.OnAttack, Hook2.OnItemUse, Hook2.OnCastStart, Hook2.OnOwnerChange, Hook2.OnCastEnd, Hook2.OnTypeChange });
                }

                return unitHooks;
            }
        }

        /// <summary>The reactions of a unit's class: a hero's, which add the hero's own to Unit's, or Unit's.</summary>
        internal static HookTable HooksOf(Unit unit)
        {
            return unit is Hero ? Hero.HeroHooks : UnitHooks;
        }

        /// <summary>The bit mask of the reactions this class overrides, worked out when the unit is taken in.</summary>
        internal int Mask;

        /// <summary>The Hook2 bit mask of the reactions this class overrides, worked out with Mask.</summary>
        internal int Mask2;

        /// <summary>The cast the unit is making now, which ends when its spell ends or its next cast begins; null when none.</summary>
        internal Cast? ActiveCast;

        /// <summary>The cast the unit has started and that has not yet taken effect (decision 225); null when none.</summary>
        internal Cast? Starting;

        /// <summary>The components the class starts with, added in order when the unit enters. Only added to: the list has no setter (since 0.67.0), so what a parent class listed stays.</summary>
        protected List<UnitComponent> Components { get; } = new List<UnitComponent>();

        // The instance fields are internal, not private, as a map's subclass may name a field of its own the same (see Scope).

        /// <summary>The effects, texts, sounds, lightning and minimap icons on the unit that have not ended, which end when it ends; null until the first.</summary>
        internal List<Scoped>? attached;

        /// <summary>The units this unit summoned, oldest first, the dead among them until next read; null when it summoned none.</summary>
        [InStep("Summoning.LivingOf, the only reader, drops the summons that have ended or died before it gives the list, on every machine, so one that drops them first inside Local.For holds what the others hold after their next read")]
        internal List<Unit>? summoned;

        /// <summary>Whether this summon dies when its summoner dies or leaves the game.</summary>
        internal bool diesWithSummoner;

        /// <summary>Whether the unit was taken in before its own entry event arrived, so the map's OnUnitCreated has not run for it: set at a take-in that is not an entry, cleared when the entry arrives (J319). The game fires the world's entry once for a unit, as it comes in, so one taken in long after never has it cleared and runs none.</summary>
        internal bool awaitsEntry;

        /// <summary>Whether the building is being built, from the game's construction events (IsUnderConstruction).</summary>
        internal bool underConstruction;

        /// <summary>The number the unit was given as it was taken in (Serial); 0 until then.</summary>
        internal int serial;

        /// <summary>The unit's pet (J71); null when none.</summary>
        internal Unit? pet;

        /// <summary>The ability objects of the unit, one per ability id, in the order they were first asked for.</summary>
        internal readonly OrderedMap<int, Ability> abilities = new OrderedMap<int, Ability>();

        /// <summary>The game's handle of the unit.</summary>
        [LocalSafe]
        public unit Handle { get; internal set; } = null!;

        /// <summary>The number Moonwell gave the unit when it took it in: 1 for the first unit taken in, 2 for the next, and so on, never reused in a game, and the same on every machine. Units taken in during the map's own start are numbered in the order they were taken in. A unit that is not taken in has none; a default object reads 0. A unit's number is for ordering and for keys: it stays after the unit is gone.</summary>
        [LocalSafe]
        public int Serial => serial;

        /// <summary>Whether the unit still exists in the game (not ended and GetUnitTypeId != 0).</summary>
        [LocalSafe]
        public bool Exists => Handle != null && InGame();

        /// <summary>Whether a getter that read 0 read it from a unit the game has removed: the game gives 0 for everything then, and the type id 0, before the sweep finds the unit. The getter then keeps the last value instead of the 0.</summary>
        internal bool RemovedByGame()
        {
            return Runtime.World.UnitTypeId(Handle) == 0;
        }

        /// <summary>Whether the unit is still in the game for a setter or an action: neither gone nor removed by the game, before the sweep finds it.</summary>
        internal bool InGame()
        {
            return !IsGone && !RemovedByGame();
        }

        /// <summary>The starting components, which the runtime adds in order when the unit enters.</summary>
        internal List<UnitComponent> StartComponents => Components;
    }
}
