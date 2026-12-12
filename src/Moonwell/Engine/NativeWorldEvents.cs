using System;
using Moonwell.Hosting;
using System.Collections.Generic;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The trigger that sees each watched destructable die, one each, destroyed as the destructable leaves, since a trigger's events cannot be taken off it.</summary>
        private readonly Dictionary<destructable, trigger> deathTriggers = new Dictionary<destructable, trigger>();

        /// <summary>The trigger that sees each watched unit pick a target, one each, destroyed when the watch ends, since a trigger's events cannot be taken off it.</summary>
        private readonly Dictionary<unit, trigger> acquireTriggers = new Dictionary<unit, trigger>();

        /// <summary>Starts delivering an event to Inbound.</summary>
        public void Listen(GameEvent gameEvent)
        {
            switch (gameEvent)
            {
                case GameEvent.Damage:
                    Register(Natives.EVENT_PLAYER_UNIT_DAMAGED, DamageAction);
                    break;
                case GameEvent.Death:
                    Register(Natives.EVENT_PLAYER_UNIT_DEATH, DeathAction);
                    break;
                case GameEvent.Spell:
                    Register(Natives.EVENT_PLAYER_UNIT_SPELL_CHANNEL, SpellChannelAction);
                    Register(Natives.EVENT_PLAYER_UNIT_SPELL_EFFECT, SpellEffectAction);
                    Register(Natives.EVENT_PLAYER_UNIT_SPELL_FINISH, SpellFinishedAction);
                    Register(Natives.EVENT_PLAYER_UNIT_SPELL_ENDCAST, SpellEndedAction);
                    break;
                case GameEvent.PickUp:
                    Register(Natives.EVENT_PLAYER_UNIT_PICKUP_ITEM, PickUpAction);
                    break;
                case GameEvent.Drop:
                    Register(Natives.EVENT_PLAYER_UNIT_DROP_ITEM, DropAction);
                    break;
                case GameEvent.Leave:
                    var trigger = Natives.CreateTrigger();
                    for (var slot = 0; slot < Natives.bj_MAX_PLAYERS; slot++)
                    {
                        Natives.TriggerRegisterPlayerEvent(trigger, Natives.Player(slot), Natives.EVENT_PLAYER_LEAVE);
                    }

                    Natives.TriggerAddAction(trigger, LeaveAction);
                    break;
                case GameEvent.Alliance:
                    // The game tells only the giving player's registration, with no trigger player (game facts, 11-06): one trigger for each giver.
                    for (var slot = 0; slot < Natives.bj_MAX_PLAYER_SLOTS; slot++)
                    {
                        var giver = Natives.Player(slot);
                        var watch = Natives.CreateTrigger();
                        for (var type = 0; type < 10; type++)
                        {
                            Natives.TriggerRegisterPlayerAllianceChange(watch, giver, Natives.ConvertAllianceType(type));
                        }

                        Natives.TriggerAddAction(watch, () => AllianceAction(giver));
                    }

                    break;
                case GameEvent.Loaded:
                    var loaded = Natives.CreateTrigger();
                    Natives.TriggerRegisterGameEvent(loaded, Natives.EVENT_GAME_LOADED);
                    Natives.TriggerAddAction(loaded, LoadedAction);
                    break;
                case GameEvent.Saving:
                    var saving = Natives.CreateTrigger();
                    Natives.TriggerRegisterGameEvent(saving, Natives.EVENT_GAME_SAVE);
                    Natives.TriggerAddAction(saving, SavingAction);
                    break;
                case GameEvent.HeroLevel:
                    Register(Natives.EVENT_PLAYER_HERO_LEVEL, HeroLevelAction);
                    break;
                case GameEvent.HeroSkill:
                    Register(Natives.EVENT_PLAYER_HERO_SKILL, HeroSkillAction);
                    break;
                case GameEvent.Order:
                    Register(Natives.EVENT_PLAYER_UNIT_ISSUED_ORDER, () => OrderAction(OrderKind.None));
                    Register(Natives.EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER, () => OrderAction(OrderKind.Place));
                    Register(Natives.EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, () => OrderAction(OrderKind.Target));
                    break;
                case GameEvent.OwnerChange:
                    Register(Natives.EVENT_PLAYER_UNIT_CHANGE_OWNER, OwnerChangeAction);
                    break;
                case GameEvent.Cargo:
                    Register(Natives.EVENT_PLAYER_UNIT_LOADED, CargoAction);
                    break;
                case GameEvent.Selection:
                    Register(Natives.EVENT_PLAYER_UNIT_SELECTED, () => SelectionAction(true));
                    Register(Natives.EVENT_PLAYER_UNIT_DESELECTED, () => SelectionAction(false));
                    break;
                case GameEvent.Summon:
                    Register(Natives.EVENT_PLAYER_UNIT_SUMMON, SummonAction);
                    break;
                case GameEvent.Research:
                    Register(Natives.EVENT_PLAYER_UNIT_RESEARCH_START, () => ResearchAction(Researching.Started));
                    Register(Natives.EVENT_PLAYER_UNIT_RESEARCH_CANCEL, () => ResearchAction(Researching.Cancelled));
                    Register(Natives.EVENT_PLAYER_UNIT_RESEARCH_FINISH, () => ResearchAction(Researching.Finished));
                    break;
                case GameEvent.Construction:
                    Register(Natives.EVENT_PLAYER_UNIT_CONSTRUCT_START, () => ConstructionAction(Constructing.Started));
                    Register(Natives.EVENT_PLAYER_UNIT_CONSTRUCT_CANCEL, () => ConstructionAction(Constructing.Cancelled));
                    Register(Natives.EVENT_PLAYER_UNIT_CONSTRUCT_FINISH, () => ConstructionAction(Constructing.Finished));
                    break;
                case GameEvent.Upgrade:
                    Register(Natives.EVENT_PLAYER_UNIT_UPGRADE_START, () => UpgradeAction(Upgrading.Started));
                    Register(Natives.EVENT_PLAYER_UNIT_UPGRADE_CANCEL, () => UpgradeAction(Upgrading.Cancelled));
                    Register(Natives.EVENT_PLAYER_UNIT_UPGRADE_FINISH, () => UpgradeAction(Upgrading.Finished));
                    break;
                case GameEvent.Train:
                    Register(Natives.EVENT_PLAYER_UNIT_TRAIN_START, () => TrainTypeAction(Constructing.Started));
                    Register(Natives.EVENT_PLAYER_UNIT_TRAIN_CANCEL, () => TrainTypeAction(Constructing.Cancelled));
                    Register(Natives.EVENT_PLAYER_UNIT_TRAIN_FINISH, TrainAction);
                    break;
                case GameEvent.Attack:
                    Register(Natives.EVENT_PLAYER_UNIT_ATTACKED, AttackAction);
                    break;
                case GameEvent.ItemUse:
                    Register(Natives.EVENT_PLAYER_UNIT_USE_ITEM, ItemUseAction);
                    break;
                case GameEvent.Revive:
                    Register(Natives.EVENT_PLAYER_HERO_REVIVE_FINISH, ReviveAction);
                    break;
                case GameEvent.Delivery:
                    for (var slot = 0; slot < Natives.bj_MAX_PLAYERS; slot++)
                    {
                        WatchGathered(slot);
                    }

                    break;
                case GameEvent.Sale:
                    Register(Natives.EVENT_PLAYER_UNIT_SELL_ITEM, () => SaleAction(Selling.ItemSold));
                    Register(Natives.EVENT_PLAYER_UNIT_PAWN_ITEM, () => SaleAction(Selling.ItemPawned));
                    Register(Natives.EVENT_PLAYER_UNIT_SELL, () => SaleAction(Selling.UnitSold));
                    break;
                case GameEvent.Equip:
                    Register(Natives.EVENT_PLAYER_UNIT_EQUIP_ITEM, EquipAction);
                    Register(Natives.EVENT_PLAYER_UNIT_UNEQUIP_ITEM, UnequipAction);
                    break;
            }
        }

        /// <summary>Hands a unit loaded into a transport to Inbound.</summary>
        private static void CargoAction()
        {
            try
            {
                Inbound.Loaded(Natives.GetLoadedUnit(), Natives.GetTransportUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Loaded", error);
            }
        }

        /// <summary>Hands a player's selection or deselection of a unit to Inbound.</summary>
        private static void SelectionAction(bool selected)
        {
            try
            {
                Inbound.Selection(Natives.GetTriggerUnit(), Natives.GetTriggerPlayer(), selected);
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Selection", error);
            }
        }

        /// <summary>Hands a unit's change of hands to Inbound.</summary>
        private static void OwnerChangeAction()
        {
            try
            {
                Inbound.OwnerChanged(Natives.GetTriggerUnit(), Natives.GetChangingUnitPrevOwner());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.OwnerChanged", error);
            }
        }

        /// <summary>Delivers a destructable's death to Inbound.</summary>
        public void WatchDeath(destructable destructable)
        {
            if (deathTriggers.ContainsKey(destructable))
            {
                return;
            }

            var watch = Natives.CreateTrigger();
            Natives.TriggerRegisterDeathEvent(watch, destructable);
            Natives.TriggerAddAction(watch, DestructableDeathAction);
            deathTriggers[destructable] = watch;
        }

        /// <summary>Stops delivering a destructable's death: its trigger is destroyed.</summary>
        public void UnwatchDeath(destructable destructable)
        {
            if (deathTriggers.TryGetValue(destructable, out var watch))
            {
                deathTriggers.Remove(destructable);
                Natives.DestroyTrigger(watch);
            }
        }

        /// <summary>Delivers a unit's picks of a target to Inbound, on a trigger of its own.</summary>
        public void WatchAcquire(unit unit)
        {
            if (acquireTriggers.ContainsKey(unit))
            {
                return;
            }

            var watch = Natives.CreateTrigger();
            Natives.TriggerRegisterUnitEvent(watch, unit, Natives.EVENT_UNIT_ACQUIRED_TARGET);
            Natives.TriggerAddAction(watch, AcquireAction);
            acquireTriggers[unit] = watch;
        }

        /// <summary>Stops delivering a unit's picks: its trigger is destroyed.</summary>
        public void UnwatchAcquire(unit unit)
        {
            if (acquireTriggers.TryGetValue(unit, out var watch))
            {
                acquireTriggers.Remove(unit);
                Natives.DestroyTrigger(watch);
            }
        }

        /// <summary>Hands a watched unit's pick of a target to Inbound.</summary>
        private static void AcquireAction()
        {
            try
            {
                Inbound.Acquired(Natives.GetTriggerUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Acquired", error);
            }
        }

        /// <summary>Registers a player unit event for every player slot, with one trigger that runs the action.</summary>
        private static void Register(playerunitevent playerEvent, Action action)
        {
            var trigger = Natives.CreateTrigger();
            for (var slot = 0; slot < Natives.bj_MAX_PLAYER_SLOTS; slot++)
            {
                Natives.TriggerRegisterPlayerUnitEvent(trigger, Natives.Player(slot), playerEvent, null);
            }

            Natives.TriggerAddAction(trigger, action);
        }

        /// <summary>The wake timer's callback: runs the timers that are due, and keeps the wake alive if that fails.</summary>
        private static void WakeAction()
        {
            try
            {
                Runtime.Wake();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Wake", error);
                Runtime.Scheduler.Rearm();
            }
        }

        /// <summary>Hands a unit's entry to Inbound.</summary>
        private static void EnterAction()
        {
            try
            {
                Inbound.Entered(Natives.GetTriggerUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Enter", error);
            }
        }

        /// <summary>Hands a unit's damage to Inbound, and sets the damage to the amount it returns.</summary>
        private static void DamageAction()
        {
            try
            {
                var amount = Natives.GetEventDamage();
                var result = Inbound.Damaged(
                    Natives.BlzGetEventDamageTarget(),
                    Natives.GetEventDamageSource(),
                    amount,
                    Natives.BlzGetEventIsAttack());
                if (result != amount)
                {
                    Natives.BlzSetEventDamage(result);
                }
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Damage", error);
            }
        }

        /// <summary>Hands a unit's death to Inbound.</summary>
        private static void DeathAction()
        {
            try
            {
                Inbound.Died(Natives.GetDyingUnit(), Natives.GetKillingUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Death", error);
            }
        }

        /// <summary>Hands an order to Inbound, with its kind, as its event gave it: a target order's place is 0, 0, and the queue counts it and the orders queued after it.</summary>
        private static void OrderAction(OrderKind kind)
        {
            try
            {
                var ordered = Natives.GetOrderedUnit();
                Inbound.Ordered(
                    ordered,
                    Natives.GetIssuedOrderId(),
                    kind,
                    Natives.GetOrderPointX(),
                    Natives.GetOrderPointY(),
                    kind == OrderKind.Target ? Natives.GetOrderTargetUnit() : null,
                    kind == OrderKind.Target ? Natives.GetOrderTargetItem() : null,
                    kind == OrderKind.Target ? Natives.GetOrderTargetDestructable() : null,
                    Natives.BlzGetUnitOrderCount(ordered));
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Ordered", error);
            }
        }

        /// <summary>Hands the start of a spell's cast to Inbound.</summary>
        private static void SpellChannelAction()
        {
            try
            {
                Inbound.SpellChannel(
                    Natives.GetSpellAbilityUnit(),
                    Natives.GetSpellAbilityId(),
                    Natives.GetSpellTargetUnit(),
                    Natives.GetSpellTargetX(),
                    Natives.GetSpellTargetY());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.SpellChannel", error);
            }
        }

        /// <summary>Hands a spell that ran to its end to Inbound.</summary>
        private static void SpellFinishedAction()
        {
            try
            {
                Inbound.SpellFinished(Natives.GetSpellAbilityUnit(), Natives.GetSpellAbilityId());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.SpellFinished", error);
            }
        }

        /// <summary>Hands a sale or a pawn to Selling.</summary>
        private static void SaleAction(int kind)
        {
            try
            {
                Selling.FromGame(kind, Natives.GetSellingUnit(), Natives.GetBuyingUnit(), Natives.GetSoldItem(), Natives.GetSoldUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Sale", error);
            }
        }

        /// <summary>Hands a research's start, cancel or finish to Researching.</summary>
        private static void ResearchAction(int kind)
        {
            try
            {
                Researching.FromGame(Natives.GetTriggerUnit(), Natives.GetTriggerPlayer(), Natives.GetResearched(), kind);
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Research", error);
            }
        }

        /// <summary>Hands a construction's start, cancel or finish to Constructing: the building is the event's own unit (GetConstructingStructure, GetCancelledStructure, GetConstructedStructure).</summary>
        private static void ConstructionAction(int kind)
        {
            try
            {
                var building = kind == Constructing.Started ? Natives.GetConstructingStructure() : kind == Constructing.Cancelled ? Natives.GetCancelledStructure() : Natives.GetConstructedStructure();
                Constructing.FromGame(building, kind);
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Construction", error);
            }
        }

        /// <summary>Hands a building's upgrade start, cancel or finish to Upgrading: the building is the event's trigger unit.</summary>
        private static void UpgradeAction(int kind)
        {
            try
            {
                Upgrading.FromGame(Natives.GetTriggerUnit(), kind);
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Upgrade", error);
            }
        }

        /// <summary>Hands a finished training to Constructing: the trigger unit is the building, GetTrainedUnit the unit.</summary>
        private static void TrainAction()
        {
            try
            {
                Constructing.Trained(Natives.GetTriggerUnit(), Natives.GetTrainedUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Train", error);
            }
        }

        /// <summary>Hands a building's training start or cancel, with the unit type, to Constructing.</summary>
        private static void TrainTypeAction(int kind)
        {
            try
            {
                Constructing.TrainType(Natives.GetTriggerUnit(), Natives.GetTrainedUnitType(), kind);
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Train", error);
            }
        }

        /// <summary>Hands a unit's start of an attack to Inbound: the attacker, then the attacked unit.</summary>
        private static void AttackAction()
        {
            try
            {
                Inbound.Attacked(Natives.GetAttacker(), Natives.GetTriggerUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Attack", error);
            }
        }

        /// <summary>Hands a unit's use of an item to Inbound.</summary>
        private static void ItemUseAction()
        {
            try
            {
                Inbound.ItemUsed(Natives.GetTriggerUnit(), Natives.GetManipulatedItem());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.ItemUse", error);
            }
        }

        /// <summary>Hands a hero's finished revive to Inbound.</summary>
        private static void ReviveAction()
        {
            try
            {
                Inbound.Revived(Natives.GetRevivingUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Revive", error);
            }
        }

        /// <summary>Hands each rise of a player's gathered gold or lumber to Delivering: a state event of at least 0 fires at every change (seen 11-08), and the rise is the change from the last value read.</summary>
        private static void WatchGathered(int slot)
        {
            var player = Natives.Player(slot);
            var states = new[] { Natives.PLAYER_STATE_GOLD_GATHERED, Natives.PLAYER_STATE_LUMBER_GATHERED };
            for (var i = 0; i < states.Length; i++)
            {
                var state = states[i];
                var isGold = i == 0;
                var last = Natives.GetPlayerState(player, state);
                var watch = Natives.CreateTrigger();
                Natives.TriggerRegisterPlayerStateEvent(watch, player, state, Natives.GREATER_THAN_OR_EQUAL, 0.0f);
                Natives.TriggerAddAction(watch, () =>
                {
                    try
                    {
                        var now = Natives.GetPlayerState(player, state);
                        var added = now - last;
                        last = now;
                        Delivering.Gathered(slot, isGold ? added : 0, isGold ? 0 : added);
                    }
                    catch (Exception error)
                    {
                        Errors.Report("Moonwell.Delivery", error);
                    }
                });
            }
        }

        /// <summary>Tells Spending every change of a player's gold and lumber, and what makes a rise a refund: the cancel events, the death of a building, and the build orders and their starts (seen 11-29). Kept apart from Listen: Runtime.Start runs it when the map's code names GoldSpent or LumberSpent.</summary>
        internal static void WatchSpending()
        {
            for (var slot = 0; slot < Natives.bj_MAX_PLAYERS; slot++)
            {
                WatchResource(slot, true);
                WatchResource(slot, false);
            }

            for (var slot = 0; slot < Natives.bj_MAX_PLAYERS; slot++)
            {
                WatchTokens(slot);
            }

            Register(Natives.EVENT_PLAYER_UNIT_TRAIN_CANCEL, () =>
            {
                // A hero's cancel is told as one whose refund may be a hero token: the token's state event comes after this one (seen 12-05).
                var hero = Natives.IsHeroUnitId(Natives.GetTrainedUnitType());
                SpendingAction(slot => Spending.Refunded(slot, false, hero));
            });
            Register(Natives.EVENT_PLAYER_UNIT_RESEARCH_CANCEL, RefundAfterAction);
            Register(Natives.EVENT_PLAYER_UNIT_UPGRADE_CANCEL, RefundBeforeAction);
            Register(Natives.EVENT_PLAYER_UNIT_CONSTRUCT_CANCEL, RefundBeforeAction);
            Register(Natives.EVENT_PLAYER_HERO_REVIVE_CANCEL, RefundAfterAction);
            Register(Natives.EVENT_PLAYER_UNIT_DEATH, () =>
            {
                SpendingUnitHeard();
                if (Natives.IsUnitType(Natives.GetTriggerUnit(), Natives.UNIT_TYPE_STRUCTURE))
                {
                    SpendingAction(Spending.BuildingDied);
                }
            });
            // The builder's own order event (a stop, move or pause) comes right after the refund of its unstarted build.
            Register(Natives.EVENT_PLAYER_UNIT_ISSUED_ORDER, SpendingUnitHeard);
            Register(Natives.EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER, SpendingUnitHeard);
            Register(Natives.EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER, () =>
            {
                SpendingUnitHeard();
                // A build order's id is its building's type id; the game's own order ids are all below a million.
                var id = Natives.GetIssuedOrderId();
                if (id >= 1000000)
                {
                    var builder = Natives.GetTriggerUnit();
                    SpendingAction(slot => Spending.BuildOrdered(slot, id, builder));
                }
            });
            Register(Natives.EVENT_PLAYER_UNIT_CONSTRUCT_START, () =>
            {
                var id = Natives.GetUnitTypeId(Natives.GetTriggerUnit());
                SpendingAction(slot => Spending.BuildStarted(slot, id));
            });
        }

        /// <summary>Hands each change of a player's gold or lumber to Spending, with what the player has gathered.</summary>
        private static void WatchResource(int slot, bool isGold)
        {
            var player = Natives.Player(slot);
            var state = isGold ? Natives.PLAYER_STATE_RESOURCE_GOLD : Natives.PLAYER_STATE_RESOURCE_LUMBER;
            var income = isGold ? Natives.PLAYER_STATE_GOLD_GATHERED : Natives.PLAYER_STATE_LUMBER_GATHERED;
            Spending.Begin(slot, isGold, Natives.GetPlayerState(player, state), Natives.GetPlayerState(player, income));
            var watch = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerStateEvent(watch, player, state, Natives.GREATER_THAN_OR_EQUAL, 0.0f);
            Natives.TriggerAddAction(watch, () =>
            {
                try
                {
                    Spending.Changed(slot, isGold, Natives.GetPlayerState(player, state), Natives.GetPlayerState(player, income));
                }
                catch (Exception error)
                {
                    Errors.Report("Moonwell.Spending", error);
                }
            });
        }

        /// <summary>Hands each change of a player's hero tokens to Spending: a token hero's cancel gives the token back.</summary>
        private static void WatchTokens(int slot)
        {
            var player = Natives.Player(slot);
            Spending.BeginTokens(slot, Natives.GetPlayerState(player, Natives.PLAYER_STATE_RESOURCE_HERO_TOKENS));
            var watch = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerStateEvent(watch, player, Natives.PLAYER_STATE_RESOURCE_HERO_TOKENS, Natives.GREATER_THAN_OR_EQUAL, 0.0f);
            Natives.TriggerAddAction(watch, () =>
            {
                try
                {
                    Spending.TokensChanged(slot, Natives.GetPlayerState(player, Natives.PLAYER_STATE_RESOURCE_HERO_TOKENS));
                }
                catch (Exception error)
                {
                    Errors.Report("Moonwell.Spending", error);
                }
            });
        }

        /// <summary>The trigger unit's owner gets back what it paid, after this event.</summary>
        private static void RefundAfterAction()
        {
            SpendingAction(slot => Spending.Refunded(slot, false));
        }

        /// <summary>The trigger unit's owner got back what it paid, before this event.</summary>
        private static void RefundBeforeAction()
        {
            SpendingAction(slot => Spending.Refunded(slot, true));
        }

        /// <summary>Tells Spending the trigger unit had an order event or died: the unit of the build a refund just took off.</summary>
        private static void SpendingUnitHeard()
        {
            try
            {
                Spending.UnitHeard(Natives.GetTriggerUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Spending", error);
            }
        }

        /// <summary>Tells Spending the slot of the trigger unit's owner.</summary>
        private static void SpendingAction(Action<int> tell)
        {
            try
            {
                tell(Natives.GetPlayerId(Natives.GetOwningPlayer(Natives.GetTriggerUnit())));
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Spending", error);
            }
        }

        /// <summary>Hands a summon to Inbound.</summary>
        private static void SummonAction()
        {
            try
            {
                Summoning.FromGame(Natives.GetSummoningUnit(), Natives.GetSummonedUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Summon", error);
            }
        }

        /// <summary>Hands a spell's effect to Inbound.</summary>
        private static void SpellEffectAction()
        {
            try
            {
                Inbound.SpellEffect(
                    Natives.GetSpellAbilityUnit(),
                    Natives.GetSpellAbilityId(),
                    Natives.GetSpellTargetUnit(),
                    Natives.GetSpellTargetX(),
                    Natives.GetSpellTargetY());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.SpellEffect", error);
            }
        }

        /// <summary>Hands the end of a spell's cast to Inbound.</summary>
        private static void SpellEndedAction()
        {
            try
            {
                Inbound.SpellEnded(Natives.GetSpellAbilityUnit(), Natives.GetSpellAbilityId());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.SpellEnded", error);
            }
        }

        /// <summary>Hands a hero's level-up to Inbound.</summary>
        private static void HeroLevelAction()
        {
            try
            {
                Inbound.HeroLevel(Natives.GetLevelingUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.HeroLevel", error);
            }
        }

        /// <summary>Hands a learned skill to Inbound.</summary>
        private static void HeroSkillAction()
        {
            try
            {
                Inbound.HeroSkill(Natives.GetLearningUnit(), Natives.GetLearnedSkill());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.HeroSkill", error);
            }
        }

        /// <summary>Hands a pickup to Inbound.</summary>
        private static void PickUpAction()
        {
            try
            {
                Inbound.PickedUp(Natives.GetManipulatingUnit(), Natives.GetManipulatedItem());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.PickUp", error);
            }
        }

        /// <summary>Hands an alliance change of a giving player to Inbound.</summary>
        private static void AllianceAction(player giver)
        {
            try
            {
                Inbound.AllianceChanged(giver);
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Alliance", error);
            }
        }

        /// <summary>Hands a leave to Inbound.</summary>
        private static void LeaveAction()
        {
            try
            {
                Inbound.Left(Natives.GetTriggerPlayer());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Leave", error);
            }
        }

        /// <summary>Hands an equip to Inbound: the game names the item with GetEquippedItem (seen 11-08).</summary>
        private static void EquipAction()
        {
            try
            {
                Inbound.EquipEvent(Natives.GetTriggerUnit(), Natives.GetEquippedItem());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Equip", error);
            }
        }

        /// <summary>Hands an unequip to Inbound, which names no item (seen 11-09).</summary>
        private static void UnequipAction()
        {
            try
            {
                Inbound.UnequipEvent(Natives.GetTriggerUnit());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Unequip", error);
            }
        }

        private static void DropAction()
        {
            try
            {
                Inbound.Dropped(Natives.GetManipulatingUnit(), Natives.GetManipulatedItem());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Drop", error);
            }
        }

        /// <summary>Hands a destructable's death to Inbound.</summary>
        private static void DestructableDeathAction()
        {
            try
            {
                Inbound.DestructableDied(Natives.GetTriggerDestructable());
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.DestructableDeath", error);
            }
        }
    }
}
