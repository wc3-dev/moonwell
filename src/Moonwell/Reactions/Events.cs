using System;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>Registers each game event with the world once, when a reaction first needs it.</summary>
    internal static class Events
    {
        /// <summary>Whether the world already listens for each game event, indexed by GameEvent.</summary>
        private static bool[] listening = new bool[EventCount];

        /// <summary>How many GameEvents there are.</summary>
        private const int EventCount = 26;

        /// <summary>The reaction bits that some class overrides, once any has been needed.</summary>
        private static int wanted;

        /// <summary>The Hook2 bits that some class overrides, once any has been needed.</summary>
        private static int wanted2;

        /// <summary>Set by a damage package: called in place of listening for the game's damage event; null without one.</summary>
        internal static Action? DamageListener;

        /// <summary>Set by the frames package: makes its frames again when a saved game loads, before the map's OnGameLoaded; null without one.</summary>
        internal static Action? LoadListener;

        /// <summary>Set by the terrain package: makes its raises and painted tiles again when a saved game loads, before the map's OnGameLoaded; null without one.</summary>
        internal static Action? TerrainLoadListener;

        /// <summary>Set by the terrain package: takes its craters out of the game when the game is about to write a saved game; null without one.</summary>
        internal static Action? TerrainSaveListener;

        /// <summary>Set by the AI package: hears a unit whose acquire event is watched pick a target by itself; null without one.</summary>
        internal static Action<Unit>? AcquireListener;

        /// <summary>Set by the AI package: hears each order given to a known unit, before its reactions, by its id and whether it came from code, and once more when a reaction refused it, as from code, with the id of the order the unit is left with. Moonwell's own orders, undefend, the stunned order and instant orders are not heard. Null without one.</summary>
        internal static Action<Unit, int, bool>? OrderListener;

        /// <summary>Set by the AI package: hears a building's construction start, be cancelled or finish (a kind of Constructing's), before its reactions; null without one. The package asks for the event itself (Listen).</summary>
        internal static Action<Unit, int>? ConstructionListener;

        /// <summary>Set by the stats package: hears that a unit's set of abilities or the level of one of them changed (an ability's object first made, AddAbility, RemoveAbility, a hero learning or raising a skill, a Level set), so it can scale a new ability or level; null without one.</summary>
        internal static Action<Unit>? AbilitiesListener;

        /// <summary>Set by the stats package: hears that a unit picked up an item (true) or dropped one (false), first of all, before any early return and any reaction of Moonwell's, whether or not either unit or item is known, by their handles, so it can scale the item's own ability while the unit carries it and give back its numbers at the drop; a powerup the game uses up is not heard. The package asks for the pick-up and drop events itself (Listen). Null without one.</summary>
        internal static Action<unit, item, bool>? ItemListener;

        /// <summary>Set by the stats package: hears each unit's death first, before any reaction of Moonwell's runs for it and whether or not anything else listens, by the dying unit's handle, so it can add to what the game gave for the kill; null without one. The package asks for the death event itself (Listen) once it has something to add.</summary>
        internal static Action<unit>? DeathListener;

        /// <summary>A damage package's own Unit.Damage, which deals through its stages and returns its hit; null without one.</summary>
        internal static Func<Unit, Unit, float, DamageKind, AttackType, bool, bool, WeaponSound, object?, bool, float, Damage?>? DamageDealer;

        /// <summary>A damage package's own heal from code, which goes through its stages; null without one, and a heal then adds to the life, never past the most.</summary>
        internal static Action<Unit, Unit, float, object?>? HealDealer;

        /// <summary>Adds the reaction bits to the wanted ones, and listens for the event each bit, of Hook and of Hook2 (mask2), needs.</summary>
        internal static void Need(int mask, int mask2 = 0)
        {
            wanted |= mask;
            wanted2 |= mask2;
            if ((mask & (Hook.OnDamaged | Hook.OnDealtDamage | Hook.OnUnitDamaged)) != 0)
            {
                if (DamageListener != null)
                {
                    DamageListener();
                }
                else
                {
                    Listen(GameEvent.Damage);
                }
            }

            if ((mask & (Hook.OnDeath | Hook.OnKill | Hook.OnUnitDied)) != 0)
            {
                Listen(GameEvent.Death);
            }

            if ((mask & (Hook.OnCast | Hook.OnUnitCast)) != 0)
            {
                Listen(GameEvent.Spell);
            }

            // The equip event too: an equip or unequip by hand in the 3.0 panel fires neither a pick-up nor a drop (I54).
            if ((mask & (Hook.OnItemPickedUp | Hook.OnPickedUp)) != 0)
            {
                Listen(GameEvent.PickUp);
                Listen(GameEvent.Equip);
            }

            if ((mask & (Hook.OnItemDropped | Hook.OnDropped)) != 0)
            {
                Listen(GameEvent.Drop);
                Listen(GameEvent.Equip);
            }

            if ((mask & Hook.OnLeave) != 0)
            {
                Listen(GameEvent.Leave);
            }

            if ((mask & (Hook.OnLevelUp | Hook.OnHeroLevelUp)) != 0)
            {
                if (!listening[(int)GameEvent.HeroLevel])
                {
                    KnownUnits.RememberLevels();
                }

                Listen(GameEvent.HeroLevel);
            }

            if ((mask & (Hook.OnSkillLearned | Hook.OnHeroSkillLearned)) != 0)
            {
                Listen(GameEvent.HeroSkill);
            }

            if ((mask & (Hook.OnOrdered | Hook.OnUnitOrdered)) != 0)
            {
                Listen(GameEvent.Order);
                Listen(GameEvent.Spell);
            }

            if ((mask & (Hook.OnDawn | Hook.OnDusk)) != 0)
            {
                DayChange.Start();
            }

            if ((mask & Hook.OnGameLoaded) != 0)
            {
                Listen(GameEvent.Loaded);
            }

            if ((mask & Hook.OnSelection) != 0)
            {
                Listen(GameEvent.Selection);
            }

            if ((mask & Hook.OnTransport) != 0)
            {
                // The game has no unload event: the order it gives the cargo on every way out tells it (seen 11-08).
                Listen(GameEvent.Cargo);
                Listen(GameEvent.Order);
            }

            if ((mask & Hook.OnSummon) != 0)
            {
                Listen(GameEvent.Summon);
            }

            if ((mask2 & Hook2.OnResearchOrSale) != 0)
            {
                Listen(GameEvent.Research);
                Listen(GameEvent.Sale);
            }

            if ((mask2 & Hook2.OnMapItem) != 0)
            {
                Listen(GameEvent.PickUp);
                Listen(GameEvent.Drop);
            }

            if ((mask2 & Hook2.OnMapSale) != 0)
            {
                Listen(GameEvent.Sale);
            }

            if ((mask2 & Hook2.OnConstruction) != 0)
            {
                Listen(GameEvent.Construction);
            }

            if ((mask2 & Hook2.OnUpgrade) != 0)
            {
                Listen(GameEvent.Upgrade);
            }

            if ((mask2 & Hook2.OnTypeChange) != 0)
            {
                // A spell's finish and end and an upgrade's finish already read the new type; the sweep catches the rest.
                Listen(GameEvent.Spell);
                Listen(GameEvent.Upgrade);
            }

            if ((mask2 & Hook2.OnTrained) != 0)
            {
                Listen(GameEvent.Train);
            }

            if ((mask2 & Hook2.OnDelivered) != 0)
            {
                // The game has no delivery event: a player's gathered gold or lumber rising, then the worker's order back to harvest, tell it (seen 11-28).
                Delivering.Active = true;
                Listen(GameEvent.Delivery);
                Listen(GameEvent.Order);
            }

            if ((mask2 & Hook2.OnAttack) != 0)
            {
                Listen(GameEvent.Attack);
            }

            if ((mask2 & Hook2.OnItemUse) != 0)
            {
                Listen(GameEvent.ItemUse);
            }

            if ((mask2 & (Hook2.OnCastStart | Hook2.OnCastEnd)) != 0)
            {
                Listen(GameEvent.Spell);
            }

            if ((mask2 & Hook2.OnOwnerChange) != 0)
            {
                Listen(GameEvent.OwnerChange);
            }

            if ((mask2 & Hook2.OnMapTrain) != 0)
            {
                Listen(GameEvent.Train);
            }

            if ((mask2 & Hook2.OnRevive) != 0)
            {
                // An Ankh's reincarnation fires no revive event: its item use, then the hero standing again, tell it (seen 12-09).
                Listen(GameEvent.Revive);
                Listen(GameEvent.ItemUse);
            }

            if ((mask & Hook.OnAllianceChanged) != 0)
            {
                if (!listening[(int)GameEvent.Alliance])
                {
                    Inbound.WatchAlliances();
                }

                Listen(GameEvent.Alliance);
            }
        }

        /// <summary>Needs the reactions obj's class overrides, in both words.</summary>
        internal static void NeedOf(object obj, HookTable table)
        {
            var mask = Hooks.MaskOf(obj, table, out var mask2);
            Need(mask, mask2);
        }

        /// <summary>Whether the world delivers a game event.</summary>
        internal static bool Listens(GameEvent gameEvent)
        {
            return listening[(int)gameEvent];
        }

        /// <summary>Whether a reaction bit has been needed.</summary>
        internal static bool Wants(int bit)
        {
            return (wanted & bit) != 0;
        }

        /// <summary>Whether a Hook2 reaction bit has been needed.</summary>
        internal static bool Wants2(int bit)
        {
            return (wanted2 & bit) != 0;
        }

        /// <summary>Forgets every registration and need; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            listening = new bool[EventCount];
            wanted = 0;
            wanted2 = 0;
            DamageListener = null;
            LoadListener = null;
            TerrainLoadListener = null;
            TerrainSaveListener = null;
            AcquireListener = null;
            OrderListener = null;
            ConstructionListener = null;
            AbilitiesListener = null;
            ItemListener = null;
            DeathListener = null;
            DamageDealer = null;
            HealDealer = null;
        }

        /// <summary>Asks the world to deliver an event, once. In a development build, a first ask inside Local.For is reported (Local.Changed): the world's trigger would be this machine's only.</summary>
        internal static void Listen(GameEvent gameEvent)
        {
            var index = (int)gameEvent;
            if (listening[index])
            {
                return;
            }

#if DEBUG
            if (Local.Depth > 0)
            {
                Local.Changed("the game's " + gameEvent.ToString() + " event was listened for");
            }
#endif
            listening[index] = true;
            Runtime.World.Listen(gameEvent);
        }
    }
}
