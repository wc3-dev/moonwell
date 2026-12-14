using System;

namespace Moonwell
{
    /// <summary>The spell events: a unit starting, casting, finishing and ending a spell, and the reactions to a cast.</summary>
    internal static partial class Inbound
    {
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
    }
}
