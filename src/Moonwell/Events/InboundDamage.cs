using System;

namespace Moonwell
{
    /// <summary>The damage events: a unit taking damage, damage dealt from code, and the reactions to it.</summary>
    internal static partial class Inbound
    {
        /// <summary>A unit takes damage: the source's type and components deal it, the target's take it, then the map's and the players' reactions; returns the amount after them. A dummy's damage is the unit it casts for's, or no one's for a player's cast (decisions 168, 172).</summary>
        private static float HandleDamaged(unit target, unit? source, float amount, bool isAttack)
        {
            if (target == null)
            {
                // The game gave this event no target: there is no hit to react to.
                Errors.NoUnit("damaged", amount, source);
                return amount;
            }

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
    }
}
