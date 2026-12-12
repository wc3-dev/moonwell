using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The events the world delivers to the runtime, and what the runtime does with each.</summary>
    internal static partial class Inbound
    {
        /// <summary>The damage Unit.Damage is dealing, whose event keeps the damage it makes; null outside the call.</summary>
        private static Dealing? dealing;
        /// <summary>
        /// Runs OnGameStart on the game's components, then on each existing player's, in slot order; then, while that added
        /// components to any of them, goes round again with the new ones only, in the same order, so a component added during the
        /// start is started once wherever it was added from.
        /// </summary>
        internal static void GameStarted()
        {
            var started = new HashSet<MapComponent>();
            var again = true;
            while (again)
            {
                again = StartComponents(Game.Instance, started);
                for (var slot = 0; slot < Player.MaxSlots; slot++)
                {
                    var existing = Player.Existing(slot);
                    if (existing != null && StartComponents(existing, started))
                    {
                        again = true;
                    }
                }
            }
        }

        /// <summary>A unit enters the map: it is taken in when its type is registered, when a component wants to hear of entries, or once the interactions package tracks units (KnownUnits.EveryUnit). A hero is also taken in while a component wants OnHeroLevelUp, so its level is known before its first level-up. A unit another reaction to its own entry took in first (an area's enter trigger, which the game may run before this one) runs the map's OnUnitCreated now, once, after that reaction; the game fires the entry once for a unit, so one taken in long after never does.</summary>
        private static void HandleEntered(unit handle)
        {
            var known = KnownUnits.Find(handle);
            if (known != null)
            {
                if (known.awaitsEntry)
                {
                    known.awaitsEntry = false;
                    KnownUnits.RunCreated(known);
                }

                return;
            }

            if (KnownUnits.EveryUnit || ObjectTypes.UnitMaker(Runtime.World.UnitTypeId(handle)) != null || Events.Wants(Hook.OnUnitCreated)
                || (Events.Wants(Hook.OnHeroLevelUp) && Runtime.World.IsHero(handle)))
            {
                KnownUnits.TakeIn(handle, null, true);
            }
        }

        /// <summary>A unit picks up an item: first of all, before anything else, the stats package's listener hears it (not a powerup); the item becomes the unit's player's, as the game leaves its owner alone (seen 11-02), every item, so one taken in later reads right; a new carry starts, unless the item went into the 3.0 bag (decision 166) or is a powerup the game is using up, which starts no carry and is never asked whether it is bagged or equipped, as the game crashes on that (seen 12-03); then the item's OnPickedUp and components, then the unit's OnItemPickedUp and components, then the game's components' OnItemPickedUp and the unit's player's. For a map component's reaction the unit and the item are taken in whether or not either has a class (the cost is one object for each). A reaction that drops or removes the item ends the pick-up: the reactions after it run nothing. An item or unit that is ending reacts to none.</summary>
        private static void HandlePickedUp(unit u, item i)
        {
            // First of all: a reaction may give the item on, and its next carrier must read the numbers as this pick-up leaves them.
            if (Events.ItemListener != null && !Runtime.World.IsPowerup(i))
            {
                Events.ItemListener(u, i, true);
            }

            var carrierPlayer = Runtime.World.OwnerOf(u);
            if (carrierPlayer != null)
            {
                Runtime.World.SetItemOwner(i, carrierPlayer);
                var known = KnownItems.Find(i);
                if (known != null)
                {
                    known.OwningPlayer = carrierPlayer;
                }
            }

            if (KnownUnits.Find(u) == null && KnownItems.Find(i) == null && ObjectTypes.ItemMaker(Runtime.World.ItemTypeId(i)) == null && !Events.Wants2(Hook2.OnMapItem))
            {
                return;
            }

            var by = Unit.Of(u);
            var picked = Item.Of(i);
            if (by == null || picked == null || by.ending || picked.ending)
            {
                return;
            }

            picked.CarrierUnit = by;
            picked.deathDrop = null;
            if (picked.carry != null)
            {
                picked.carry.End();
                picked.carry = null;
            }

            var powerup = Runtime.World.IsPowerup(i);
            picked.intoBag = !powerup && Runtime.World.IsInBag(i);
            if (!powerup && !picked.intoBag)
            {
                var carry = new Carrying();
                by.Adopt(carry);
                picked.carry = carry;
            }

            var turn = ++picked.moves;
            ItemPickedUp(picked, by, turn);
            UnitItemPickedUp(by, picked, turn);
            MapItemPickedUp(by, picked, turn);
            if (picked.moves == turn && !picked.ending && !by.ending && !powerup && Runtime.World.IsEquipped(i))
            {
                picked.equippedOn = by;
                Equipment(picked, by, true);
            }
        }

        /// <summary>A unit drops an item: first of all, the stats package's listener hears it (not a powerup); then the item's OnDropped and components, then the unit's OnItemDropped and components, then the game's components' OnItemDropped and the unit's player's, then the carry the drop is about ends. The game fires a drop for a move between slots too, and takes a dropped item out of its slot only after the event, so a carry whose unit still has the item in a slot is looked at again a moment later, and ends only if the unit has let go of it by then; Unit.Drop ends it inside its call.</summary>
        private static void HandleDropped(unit u, item i)
        {
            // First of all: a reaction may give the item to another unit, whose pick-up must read the item's own numbers.
            if (Events.ItemListener != null && !Runtime.World.IsPowerup(i))
            {
                Events.ItemListener(u, i, false);
            }

            if (KnownUnits.Find(u) == null && KnownItems.Find(i) == null && ObjectTypes.ItemMaker(Runtime.World.ItemTypeId(i)) == null && !Events.Wants2(Hook2.OnMapItem))
            {
                return;
            }

            // One that is ending reacts to none: the game fires the drop of a carried item inside RemoveItem.
            var by = Unit.Of(u);
            var dropped = Item.Of(i);
            if (by == null || dropped == null || dropped.ending)
            {
                return;
            }

            // Read before the reactions: one may give the item to another unit, whose carry starts inside them.
            var carry = dropped.carry;
            dropped.moves++;
            var before = dropped.deathDrop;
            if (!Runtime.World.IsAlive(u))
            {
                dropped.deathDrop = dropped.PlaceSeenOn(by);
            }

            ItemDropped(dropped, by);
            if (!by.ending)
            {
                UnitItemDropped(by, dropped);
                MapItemDropped(by, dropped);
            }

            if (dropped.equippedOn == by)
            {
                dropped.equippedOn = null;
                if (!dropped.ending)
                {
                    Equipment(dropped, by, false);
                }
            }

            dropped.deathDrop = before;
            if (carry == null || carry.HasEnded)
            {
                return;
            }

            if (!Runtime.World.CarriesItem(u, i))
            {
                dropped.EndCarry(carry);
                return;
            }

            carry.OwnAfter(0.0f, () =>
            {
                if (!Runtime.World.CarriesItem(u, i))
                {
                    dropped.EndCarry(carry);
                }
            });
        }

        /// <summary>A destructable dies: its type's OnDeath, then its components' OnDeath; one that is ending reacts to none, since the game fires the death event inside RemoveDestructable.</summary>
        private static void HandleDestructableDied(destructable d)
        {
            var dead = Destructable.Of(d);
            if (dead == null || dead.ending || dead.opening)
            {
                return;
            }

            if (!dead.HasEnded && (dead.Mask & Hook.OnDeath) != 0)
            {
                try
                {
                    dead.OnDeath();
                }
                catch (Exception error)
                {
                    Errors.Report(dead, ".OnDeath", error);
                }
            }

            var count = dead.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = dead.ComponentAt(i) as DestructableComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDeath) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDeath();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDeath", error);
                }
            }

            dead.EndDispatch();
        }

        /// <summary>A unit takes damage: the source's type and components deal it, the target's take it, then the map's and the players' reactions; returns the amount after them. A dummy's damage is the unit it casts for's, or no one's for a player's cast (decisions 168, 172).</summary>
        private static float HandleDamaged(unit target, unit? source, float amount, bool isAttack)
        {
            if (dealing != null && dealing.Target == target && dealing.Source == source)
            {
                dealing.Fired = true;
            }

            var dummy = source != null && Dummies.IsDummy(source) ? source : null;
            Unit? from = dummy != null ? Dummies.CastFor(dummy) : null;
            var knownSource = dummy != null ? from != null : source != null && KnownUnits.Find(source) != null;
            if (KnownUnits.Find(target) == null && !knownSource && !Events.Wants(Hook.OnUnitDamaged))
            {
                return amount;
            }

            // One that is ending reacts to none: it is leaving, and its OnLeave has run.
            var hit = Unit.Of(target);
            if (hit == null || hit.ending)
            {
                return amount;
            }

            if (dummy == null)
            {
                from = source == null ? null : Unit.Of(source);
            }

            // The game's event says no attack for damage from code even when dealt as one, so Unit.Damage's own flag counts.
            var deal = dealing != null && dealing.Damage == null && dealing.Target == target && dealing.Source == source ? dealing : null;
            var damage = new Damage(hit, from, amount, deal != null ? deal.IsAttack : isAttack);
            damage.Dummy = dummy;
            if (deal != null)
            {
                deal.Damage = damage;
                damage.Tag = deal.Tag;
                damage.IsArea = deal.Area;
                damage.Power = deal.Power;
            }

            Dispatch(damage, amount == 0.0f && deal == null);
            return damage.Amount;
        }

        /// <summary>Deals damage from code through the world, and returns the damage the reactions saw; one made here when the runtime does not listen for damage, null when the game dealt nothing.</summary>
        internal static Damage? Deal(Unit source, Unit target, float amount, DamageKind kind, AttackType attackType, bool isAttack, bool ranged, WeaponSound sound, object? tag, bool area, float power)
        {
            // The game answers true for a dead target, though it deals nothing and fires no event (seen 10-31).
            var alive = target.IsAlive;
            var previous = dealing;
            var deal = new Dealing(source.Handle, target.Handle, isAttack, tag, area, power);
            dealing = deal;
            bool dealt;
            try
            {
                dealt = Runtime.World.DealDamage(source.Handle, target.Handle, amount, isAttack, ranged, TypeCodes.AttackCode(attackType), (int)kind, (int)sound);
            }
            finally
            {
                dealing = previous;
            }

            // Spell immunity stops a hit before its damage event, though the game answers true (seen 10-31).
            if (!dealt || !alive || (!deal.Fired && Events.Listens(Hosting.GameEvent.Damage)))
            {
                return null;
            }

            var damage = deal.Damage ?? new Damage(target, source, amount, isAttack);
            damage.Tag = tag;
            damage.IsArea = area;
            damage.Power = power;
            return damage;
        }

        /// <summary>A damage Unit.Damage deals: its handles, and the damage its event made.</summary>
        private sealed class Dealing
        {
            internal Dealing(unit source, unit target, bool isAttack, object? tag, bool area, float power)
            {
                Source = source;
                Target = target;
                IsAttack = isAttack;
                Tag = tag;
                Area = area;
                Power = power;
            }

            internal bool IsAttack { get; }

            internal object? Tag { get; }

            internal bool Area { get; }

            internal float Power { get; }

            internal unit Source { get; }

            internal unit Target { get; }

            internal Damage? Damage { get; set; }

            /// <summary>Whether the game's damage event for it came.</summary>
            internal bool Fired { get; set; }
        }

        /// <summary>Runs a damage's reactions: the watch checks the target first (decision 163), then the source's type and components deal it, the target's take it, then the map's and the players' reactions; a damage package calls it with its own kind of damage. gameHitOfZero: the game started the hit, with 0, which is how a spell gives its buff again (seen 11-03); a hit from code or one a reaction set to 0 gives none.</summary>
        internal static void Dispatch(Damage damage, bool gameHitOfZero)
        {
            var hit = damage.Target;
            var from = damage.Source;

            // Any hit checks for a spell's buff put on just before.
            SpellBuffs.Hit(hit, from, damage.Dummy, gameHitOfZero);
            var hitSlot = hit.Owner.Slot;
            var fromSlot = from == null ? -1 : from.Owner.Slot;
            if (from != null)
            {
                DealtDamage(from, damage);
            }

            TookDamage(hit, damage);
            MapDamaged(Game.Instance, damage);
            var first = Player.Existing(hitSlot);
            if (first != null)
            {
                MapDamaged(first, damage);
            }

            if (from != null)
            {
                var second = Player.Existing(fromSlot);
                if (second != null && fromSlot != hitSlot)
                {
                    MapDamaged(second, damage);
                }
            }
        }

        /// <summary>A unit dies: its type's OnDeath and components, then the killer's OnKill and components, then the map's and the players' reactions, then the buffs a death ends end, of those on the unit as it died; a killer equal to the dying unit counts as none, and a dummy is the unit it casts for, or none for a player's cast (decisions 168, 172).</summary>
        private static void HandleDied(unit dying, unit? killer)
        {
            Events.DeathListener?.Invoke(dying);
            unit? slain = killer == dying ? null : killer;
            var byDummy = slain != null && Dummies.IsDummy(slain);
            Unit? slayer = byDummy ? Dummies.CastFor(slain!) : null;
            var knownSlayer = byDummy ? slayer != null : slain != null && KnownUnits.Find(slain) != null;
            if (KnownUnits.Find(dying) == null && !knownSlayer && !Events.Wants(Hook.OnUnitDied))
            {
                return;
            }

            // One that is ending reacts to none: it is leaving, not dying, and its OnLeave has run.
            var dead = Unit.Of(dying);
            if (dead == null || dead.ending)
            {
                return;
            }

            // Where it died is kept, for a reaction's timer that first reads it once the corpse is gone (decision 270).
            dead.lastX = Runtime.World.UnitX(dying);
            dead.lastY = Runtime.World.UnitY(dying);
            dead.Keep(Kept.X | Kept.Y);

            // The buffs the death ends are those on the unit now, which see it; one its reactions apply stays.
            var buffs = dead.GetAll<Buff>();
            var applied = Buff.AppliesOf(buffs);
            if (!byDummy)
            {
                slayer = slain == null ? null : Unit.Of(slain);
            }

            // A dummy's cast for the dying unit itself is its own damage, which kills with no killer.
            if (slayer == dead)
            {
                slayer = null;
            }

            var deadSlot = dead.Owner.Slot;
            var slayerSlot = slayer == null ? -1 : slayer.Owner.Slot;
            Dying(dead, slayer);
            if (slayer != null)
            {
                Killing(slayer, dead);
            }

            MapDied(Game.Instance, dead, slayer);
            var first = Player.Existing(deadSlot);
            if (first != null)
            {
                MapDied(first, dead, slayer);
            }

            if (slayer != null)
            {
                var second = Player.Existing(slayerSlot);
                if (second != null && slayerSlot != deadSlot)
                {
                    MapDied(second, dead, slayer);
                }
            }

            Buff.EndOnDeath(buffs, applied);
            Summoning.SummonerEnds(dead);
            Pets.Died(dead);
        }

        /// <summary>A unit's spell takes effect: its previous cast ends, the ability and the caster see the new cast, then the map's and the caster's player's reactions run. A dummy's cast runs none (decision 171); only the spell-buff watch sees it, as the cast of the unit it casts for.</summary>
        private static void HandleSpellEffect(unit caster, int abilityId, unit? target, float x, float y)
        {
            if (Dummies.IsDummy(caster))
            {
                Dummies.TookEffect(caster);
                SpellBuffs.Cast(caster, Dummies.CastFor(caster), abilityId, Runtime.World.AbilityLevel(caster, abilityId), target == null ? null : Unit.Of(target), x, y);
                return;
            }

            if (KnownUnits.Find(caster) == null && ObjectTypes.AbilityMaker(abilityId) == null && !Events.Wants(Hook.OnUnitCast))
            {
                return;
            }

            var by = Unit.Of(caster);
            if (by == null)
            {
                return;
            }

            SpellOrderDone(by);
            var casterSlot = by.Owner.Slot;
            var running = by.ActiveCast;
            if (running != null)
            {
                running.End();
            }

            var ability = by.AbilityOf(abilityId);
            var cast = by.Starting;
            by.Starting = null;
            if (cast == null || cast.HasEnded || cast.Ability != ability)
            {
                cast?.End();
                cast = new Cast(ability, by, target == null ? null : Unit.Of(target), x, y, Runtime.World.AbilityLevel(caster, abilityId));
                ability.Adopt(cast);
            }

            cast.TookEffect = true;
            by.ActiveCast = cast;
            SpellBuffs.Cast(caster, by, abilityId, cast.Level, cast.Target, x, y);
            AbilityCast(ability, cast);
            CasterCast(by, cast);
            MapCast(Game.Instance, cast);
            var first = Player.Existing(casterSlot);
            if (first != null)
            {
                MapCast(first, cast);
            }
        }

        /// <summary>A unit starts to cast a spell (the game's channel event, before mana, cooldown and effect): an ability class with a cast reaction gets the cast in OnCasting (decision 225), and a cast it refuses ends, the caster is stopped, which spends nothing (seen 11-08), and the caster's owner sees the text as an error. A cast that is not refused then runs the unit's, its components', and the map's and the player's reactions to a cast's start, when any class has one. A dummy's cast runs none (decision 171).</summary>
        private static void HandleSpellChannel(unit caster, int abilityId, unit? target, float x, float y)
        {
            if (Dummies.IsDummy(caster))
            {
                return;
            }

            var abilityMaker = ObjectTypes.AbilityMaker(abilityId) != null;
            var unitsHear = Events.Wants2(Hook2.OnCastStart | Hook2.OnCastEnd);
            if (!abilityMaker && !unitsHear)
            {
                return;
            }

            var by = Unit.Of(caster);
            if (by == null)
            {
                return;
            }

            var ability = by.AbilityOf(abilityId);
            var abilityHears = !ability.HasEnded && (ability.Mask & Hook.OnCast) != 0;
            if (!abilityHears && !unitsHear)
            {
                return;
            }

            by.Starting?.End();
            var cast = new Cast(ability, by, target == null ? null : Unit.Of(target), x, y, Runtime.World.AbilityLevel(caster, abilityId));
            ability.Adopt(cast);
            by.Starting = cast;
            if (abilityHears)
            {
                try
                {
                    ability.OnCasting(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(ability, ".OnCasting", error);
                }
            }

            var refusal = cast.Refusal;
            if (refusal == null || cast.HasEnded)
            {
                if (unitsHear && !cast.HasEnded)
                {
                    CastStarted(by, cast);
                }

                return;
            }

            if (by.Starting == cast)
            {
                by.Starting = null;
            }

            cast.End();
            if (!by.IsGone)
            {
                by.Order(Orders.Stop);
                if (refusal.Length > 0)
                {
                    by.Owner.Error(refusal);
                }
            }
        }

        /// <summary>A unit's spell runs to its end (the game's finish event): the cast ran to its end, and the ability's OnFinished runs, when the cast it is making is live, has taken effect and is for this ability.</summary>
        private static void HandleSpellFinished(unit caster, int abilityId)
        {
            if (Events.Wants2(Hook2.OnTypeChange))
            {
                TypeChanges.Note(KnownUnits.Find(caster));
            }

            var by = KnownUnits.Find(caster);
            var cast = by?.ActiveCast;
            if (cast == null || cast.HasEnded || cast.Ability.Id != abilityId)
            {
                return;
            }

            cast.RanToEnd = true;
            var ability = cast.Ability;
            if (ability.HasEnded || (ability.Mask & Hook.OnCast) == 0)
            {
                return;
            }

            try
            {
                ability.OnFinished(cast);
            }
            catch (Exception error)
            {
                Errors.Report(ability, ".OnFinished", error);
            }
        }

        /// <summary>A unit's spell ends: the cast it is making ends, when that cast is live and is for this ability; a dummy's spell ending starts its time to be free again.</summary>
        private static void HandleSpellEnded(unit caster, int abilityId)
        {
            if (Dummies.IsDummy(caster))
            {
                Dummies.SpellEnded(caster);
                return;
            }

            var ended = KnownUnits.Find(caster);
            if (ended != null && Events.Wants2(Hook2.OnTypeChange))
            {
                TypeChanges.Note(ended);
            }

            if (ended == null)
            {
                return;
            }

            var starting = ended.Starting;
            if (starting != null && starting.Ability.Id == abilityId)
            {
                ended.Starting = null;
                if (!starting.HasEnded)
                {
                    CastEnded(ended, starting);
                }

                starting.End();
            }

            var cast = ended.ActiveCast;
            if (cast != null && !cast.HasEnded && cast.Ability.Id == abilityId)
            {
                CastEnded(ended, cast);
                cast.End();
            }
        }

        /// <summary>Whether a pick-up is over: the item was dropped or picked up again since (its turn moved on), or it is ending.</summary>
        private static bool PickUpOver(Item item, int turn)
        {
            return item.moves != turn || item.ending || item.HasEnded;
        }

        /// <summary>Runs OnPickedUp on an item, then on its components, in add order, until a reaction drops or removes the item.</summary>
        private static void ItemPickedUp(Item item, Unit by, int turn)
        {
            if (!item.HasEnded && (item.Mask & Hook.OnPickedUp) != 0)
            {
                try
                {
                    item.OnPickedUp(by);
                }
                catch (Exception error)
                {
                    Errors.Report(item, ".OnPickedUp", error);
                }
            }

            var count = item.BeginDispatch();
            for (var i = 0; i < count && !PickUpOver(item, turn); i++)
            {
                var component = item.ComponentAt(i) as ItemComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnPickedUp) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnPickedUp(by);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnPickedUp", error);
                }
            }

            item.EndDispatch();
        }

        /// <summary>Runs OnItemPickedUp on a unit, then on its components, in add order, until a reaction drops or removes the item, or ends the unit.</summary>
        private static void UnitItemPickedUp(Unit unit, Item item, int turn)
        {
            if (PickUpOver(item, turn) || unit.ending || unit.HasEnded)
            {
                return;
            }

            if ((unit.Mask & Hook.OnItemPickedUp) != 0)
            {
                try
                {
                    unit.OnItemPickedUp(item);
                }
                catch (Exception error)
                {
                    Errors.Report(unit, ".OnItemPickedUp", error);
                }
            }

            var count = unit.BeginDispatch();
            for (var i = 0; i < count && !PickUpOver(item, turn) && !unit.ending; i++)
            {
                var component = unit.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnItemPickedUp) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnItemPickedUp(item);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnItemPickedUp", error);
                }
            }

            unit.EndDispatch();
        }

        /// <summary>Runs OnItemPickedUp on the game's map components, then on the picking unit's player's, after the item, the unit and their components saw it; none runs once a reaction dropped or removed the item or ended the unit.</summary>
        private static void MapItemPickedUp(Unit unit, Item item, int turn)
        {
            if (!Events.Wants2(Hook2.OnMapItem) || PickUpOver(item, turn) || unit.ending || unit.HasEnded)
            {
                return;
            }

            var slot = unit.Owner.Slot;
            MapItem(Game.Instance, unit, item, true);
            var player = Player.Existing(slot);
            if (player != null && !PickUpOver(item, turn) && !unit.ending)
            {
                MapItem(player, unit, item, true);
            }
        }

        /// <summary>Runs OnItemDropped on the game's map components, then on the dropping unit's player's, after the item, the unit and their components saw it.</summary>
        private static void MapItemDropped(Unit unit, Item item)
        {
            if (!Events.Wants2(Hook2.OnMapItem) || unit.HasEnded)
            {
                return;
            }

            var slot = unit.Owner.Slot;
            MapItem(Game.Instance, unit, item, false);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapItem(player, unit, item, false);
            }
        }

        /// <summary>Runs OnItemPickedUp (pickedUp) or OnItemDropped on the map components of an actor, in add order.</summary>
        private static void MapItem(Actor actor, Unit unit, Item item, bool pickedUp)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask2 & Hook2.OnMapItem) == 0)
                {
                    continue;
                }

                try
                {
                    if (pickedUp)
                    {
                        component.OnItemPickedUp(unit, item);
                    }
                    else
                    {
                        component.OnItemDropped(unit, item);
                    }
                }
                catch (Exception error)
                {
                    Errors.Report(component, pickedUp ? ".OnItemPickedUp" : ".OnItemDropped", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs OnDropped on an item, then on its components, in add order.</summary>
        private static void ItemDropped(Item item, Unit by)
        {
            if (!item.HasEnded && (item.Mask & Hook.OnDropped) != 0)
            {
                try
                {
                    item.OnDropped(by);
                }
                catch (Exception error)
                {
                    Errors.Report(item, ".OnDropped", error);
                }
            }

            var count = item.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = item.ComponentAt(i) as ItemComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDropped) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDropped(by);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDropped", error);
                }
            }

            item.EndDispatch();
        }

        /// <summary>Runs OnItemDropped on a unit, then on its components, in add order.</summary>
        private static void UnitItemDropped(Unit unit, Item item)
        {
            if (!unit.HasEnded && (unit.Mask & Hook.OnItemDropped) != 0)
            {
                try
                {
                    unit.OnItemDropped(item);
                }
                catch (Exception error)
                {
                    Errors.Report(unit, ".OnItemDropped", error);
                }
            }

            var count = unit.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = unit.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnItemDropped) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnItemDropped(item);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnItemDropped", error);
                }
            }

            unit.EndDispatch();
        }

        /// <summary>Runs OnDealtDamage on a unit, then on its components, in add order.</summary>
        private static void DealtDamage(Unit from, Damage damage)
        {
            if (!from.HasEnded && (from.Mask & Hook.OnDealtDamage) != 0)
            {
                try
                {
                    from.OnDealtDamage(damage);
                }
                catch (Exception error)
                {
                    Errors.Report(from, ".OnDealtDamage", error);
                }
            }

            var count = from.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = from.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDealtDamage) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDealtDamage(damage);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDealtDamage", error);
                }
            }

            from.EndDispatch();
        }

        /// <summary>Runs OnDamaged on a unit, then on its components, in add order.</summary>
        private static void TookDamage(Unit hit, Damage damage)
        {
            if (!hit.HasEnded && (hit.Mask & Hook.OnDamaged) != 0)
            {
                try
                {
                    hit.OnDamaged(damage);
                }
                catch (Exception error)
                {
                    Errors.Report(hit, ".OnDamaged", error);
                }
            }

            var count = hit.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = hit.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDamaged) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDamaged(damage);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDamaged", error);
                }
            }

            hit.EndDispatch();
        }

        /// <summary>Runs OnDeath on a unit, then on its components, in add order. Death is not an end: the unit and its corpse go on until it leaves the game, so what should outlast the corpse, such as a respawn timer, names another scope.</summary>
        private static void Dying(Unit dead, Unit? killer)
        {
            if (!dead.HasEnded && (dead.Mask & Hook.OnDeath) != 0)
            {
                try
                {
                    dead.OnDeath(killer);
                }
                catch (Exception error)
                {
                    Errors.Report(dead, ".OnDeath", error);
                }
            }

            var count = dead.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = dead.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnDeath) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnDeath(killer);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnDeath", error);
                }
            }

            dead.EndDispatch();
        }

        /// <summary>Runs OnKill on a unit, then on its components, in add order.</summary>
        private static void Killing(Unit slayer, Unit victim)
        {
            if (!slayer.HasEnded && (slayer.Mask & Hook.OnKill) != 0)
            {
                try
                {
                    slayer.OnKill(victim);
                }
                catch (Exception error)
                {
                    Errors.Report(slayer, ".OnKill", error);
                }
            }

            var count = slayer.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = slayer.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnKill) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnKill(victim);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnKill", error);
                }
            }

            slayer.EndDispatch();
        }

        /// <summary>Runs OnUnitDamaged on the map components of an actor, in add order.</summary>
        private static void MapDamaged(Actor actor, Damage damage)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnUnitDamaged) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitDamaged(damage);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitDamaged", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs OnUnitDied on the map components of an actor, in add order.</summary>
        private static void MapDied(Actor actor, Unit dying, Unit? killer)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnUnitDied) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitDied(dying, killer);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitDied", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs OnCast on an ability, unless the ability has ended or does not override it: what it makes in its own scope runs on after the spell ends (decision 63), and work that stops with a channel names the cast.</summary>
        private static void AbilityCast(Ability ability, Cast cast)
        {
            if (!ability.HasEnded && (ability.Mask & Hook.OnCast) != 0)
            {
                try
                {
                    ability.OnCast(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(ability, ".OnCast", error);
                }
            }
        }

        /// <summary>Runs OnCast on a unit, then on its components, in add order.</summary>
        private static void CasterCast(Unit caster, Cast cast)
        {
            if (!caster.HasEnded && (caster.Mask & Hook.OnCast) != 0)
            {
                try
                {
                    caster.OnCast(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(caster, ".OnCast", error);
                }
            }

            var count = caster.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = caster.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnCast) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnCast(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnCast", error);
                }
            }

            caster.EndDispatch();
        }

        /// <summary>A hero gains one level or more, as one event that reads the last: first the hero's game stats that a level changes are worked out and put again (StatSheet.LevelUp); then, for each level gained, in order, the hero's OnLevelUp and its components', then the map's and the hero's player's OnHeroLevelUp. A hero first taken in here, or whose level was known as this one or higher (taken away by a native), runs them once, for the level reached. The levels after one whose reactions ended the hero run nothing.</summary>
        private static void HandleHeroLevel(unit handle)
        {
            if (KnownUnits.Find(handle) == null && !Events.Wants(Hook.OnHeroLevelUp))
            {
                return;
            }

            var hero = Unit.Of(handle) as Hero;
            if (hero == null)
            {
                return;
            }

            var reached = Runtime.World.LevelOf(handle);
            if (hero.leveledTo >= reached)
            {
                hero.leveledTo = reached - 1;
            }

            // The game's own numbers have moved with the level: the stats that scale or read them are put again before any reaction runs (I52).
            hero.stats?.LevelUp();

            // One level at a time, so that a reaction that raises the hero again runs the new levels once, in order, inside
            // its call, and this loop then finds them done; one that lowers it ends the loop.
            var slot = hero.Owner.Slot;
            while (hero.leveledTo < reached && !hero.HasEnded)
            {
                var level = hero.leveledTo + 1;
                hero.leveledTo = level;
                HeroLeveled(hero, level);
                MapLeveled(Game.Instance, hero, level);
                var player = Player.Existing(slot);
                if (player != null)
                {
                    MapLeveled(player, hero, level);
                }

                if (hero.leveledTo < level)
                {
                    break;
                }

                // A reaction that lowered the hero took the levels above away: they run nothing.
                reached = Runtime.World.LevelOf(handle);
            }
        }

        /// <summary>A hero learns a skill or raises its level: the ability's OnLearned, the hero's OnSkillLearned and its components', then the map's and the hero's player's OnHeroSkillLearned. The game spends the skill point after the event (seen 11-02).</summary>
        private static void HandleHeroSkill(unit handle, int abilityId)
        {
            if (KnownUnits.Find(handle) == null && ObjectTypes.AbilityMaker(abilityId) == null && !Events.Wants(Hook.OnHeroSkillLearned))
            {
                return;
            }

            var hero = Unit.Of(handle) as Hero;
            if (hero == null)
            {
                return;
            }

            Events.AbilitiesListener?.Invoke(hero);
            Learned(hero, hero.AbilityOf(abilityId));
        }

        /// <summary>Runs the learn reactions for a skill a hero learned or code gave it a level of: the ability's OnLearned, the hero's OnSkillLearned and its components', then the map's and the hero's player's OnHeroSkillLearned.</summary>
        internal static void Learned(Hero hero, Ability ability)
        {
            var slot = hero.Owner.Slot;
            AbilityLearned(ability);
            HeroLearned(hero, ability);
            MapLearned(Game.Instance, hero, ability);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapLearned(player, hero, ability);
            }
        }

        /// <summary>Runs OnLost on an ability RemoveAbility took from a hero whose skill it is.</summary>
        internal static void Lost(Ability ability)
        {
            if (!ability.HasEnded && (ability.Mask & Hook.OnLost) != 0)
            {
                try
                {
                    ability.OnLost();
                }
                catch (Exception error)
                {
                    Errors.Report(ability, ".OnLost", error);
                }
            }
        }

        /// <summary>Runs OnLevelUp on a hero, then on its components, in add order.</summary>
        private static void HeroLeveled(Hero hero, int level)
        {
            if (!hero.HasEnded && (hero.Mask & Hook.OnLevelUp) != 0)
            {
                try
                {
                    hero.OnLevelUp(level);
                }
                catch (Exception error)
                {
                    Errors.Report(hero, ".OnLevelUp", error);
                }
            }

            var count = hero.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = hero.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnLevelUp) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnLevelUp(level);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnLevelUp", error);
                }
            }

            hero.EndDispatch();
        }

        /// <summary>Runs OnHeroLevelUp on the map components of an actor, in add order.</summary>
        private static void MapLeveled(Actor actor, Hero hero, int level)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnHeroLevelUp) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnHeroLevelUp(hero, level);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnHeroLevelUp", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs OnLearned on an ability, unless it has ended or does not override it.</summary>
        private static void AbilityLearned(Ability ability)
        {
            if (!ability.HasEnded && (ability.Mask & Hook.OnSkillLearned) != 0)
            {
                try
                {
                    ability.OnLearned();
                }
                catch (Exception error)
                {
                    Errors.Report(ability, ".OnLearned", error);
                }
            }
        }

        /// <summary>Runs OnSkillLearned on a hero, then on its components, in add order.</summary>
        private static void HeroLearned(Hero hero, Ability ability)
        {
            if (!hero.HasEnded && (hero.Mask & Hook.OnSkillLearned) != 0)
            {
                try
                {
                    hero.OnSkillLearned(ability);
                }
                catch (Exception error)
                {
                    Errors.Report(hero, ".OnSkillLearned", error);
                }
            }

            var count = hero.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = hero.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnSkillLearned) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnSkillLearned(ability);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnSkillLearned", error);
                }
            }

            hero.EndDispatch();
        }

        /// <summary>Runs OnHeroSkillLearned on the map components of an actor, in add order.</summary>
        private static void MapLearned(Actor actor, Hero hero, Ability ability)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnHeroSkillLearned) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnHeroSkillLearned(hero, ability);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnHeroSkillLearned", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>A player leaves the game: the game's components react, then the leaving player's.</summary>
        private static void HandleLeft(player p)
        {
            var leaving = Player.Of(p);
            if (leaving == null)
            {
                return;
            }

            MapLeft(Game.Instance, leaving);
            MapLeft(leaving, leaving);
            Sharing.Left(leaving);
        }

        /// <summary>The game is about to write a saved game: the terrain package takes its craters out of the game, as a save that holds them loads wrong (game facts, 11-11). No map code runs.</summary>
        internal static void GameSaving()
        {
            try
            {
                Events.TerrainSaveListener?.Invoke();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Terrain", error);
            }
        }

        /// <summary>A game saved with the game's own Save Game was loaded: Lua is as at the save, so the shared date is old, and the map's lightning and frames are gone (game facts, 11-06), and so are its painted tiles (11-11). Moonwell makes its lasting lightning again, the terrain package its craters and tiles, the frames package its frames, then the game components' OnGameLoaded runs.</summary>
        private static void HandleGameLoaded()
        {
            RealClock.Loaded();
            LastingLightning.Loaded();
            try
            {
                Events.TerrainLoadListener?.Invoke();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Terrain", error);
            }

            try
            {
                Events.LoadListener?.Invoke();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Frames", error);
            }

            var game = Game.Instance;
            var count = game.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = game.ComponentAt(i) as GameComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnGameLoaded) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnGameLoaded();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnGameLoaded", error);
                }
            }

            game.EndDispatch();
        }

        /// <summary>A person typed a chat line with a dash in it, anywhere.</summary>
        private static void HandleChatArrived(player p, string text)
        {
            var from = Player.Of(p);
            if (from != null)
            {
                ChatCommand.Heard(from, text);
            }
        }

        /// <summary>A person pressed Esc.</summary>
        private static void HandleEscArrived(player p)
        {
            var from = Player.Of(p);
            if (from != null)
            {
                Cinematic.Esc(from);
            }
        }

        /// <summary>A sharing message arrived from a player.</summary>
        private static void HandleSyncArrived(player p, string data)
        {
            var from = Player.Of(p);
            if (from != null)
            {
                Sharing.Arrived(from, data);
            }
        }

        /// <summary>Runs OnLeave on the map components of an actor, in add order.</summary>
        private static void MapLeft(Actor actor, Player leaving)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnLeave) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnLeave(leaving);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnLeave", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>Runs OnUnitCast on the map components of an actor, in add order.</summary>
        private static void MapCast(Actor actor, Cast cast)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnUnitCast) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitCast(cast);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitCast", error);
                }
            }

            actor.EndDispatch();
        }

        /// <summary>
        /// Runs OnGameStart on the map components of an actor, in add order, those added during the dispatch too, as they come:
        /// every other dispatch leaves them to the next, as they did not exist when the event happened, but a component added
        /// at the start is part of it. Those already started (the set) are passed over, so each is started once however many
        /// rounds GameStarted makes. True when it started any.
        /// </summary>
        private static bool StartComponents(Actor actor, HashSet<MapComponent> started)
        {
            var any = false;
            actor.BeginDispatch();
            for (var i = 0; i < actor.SlotCount(); i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnGameStart) == 0)
                {
                    continue;
                }

                if (!started.Add(component))
                {
                    continue;
                }

                any = true;
                try
                {
                    component.OnGameStart();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnGameStart", error);
                }
            }

            actor.EndDispatch();
            return any;
        }
    }
}
