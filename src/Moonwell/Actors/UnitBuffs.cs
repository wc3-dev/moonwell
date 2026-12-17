namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>Takes off positive and/or negative game buffs of the unit (UnitRemoveBuffs). Does not reach Moonwell's own <see cref="Buff"/> components unless their game buff is removed. Does nothing once the unit is gone.</summary>
        public void RemoveBuffs(bool positive, bool negative)
        {
            if (InGame())
            {
                Runtime.World.RemoveBuffs(Handle, positive, negative);
            }
        }

        /// <summary>Takes off the game's buffs the filters match (UnitRemoveBuffsEx; since 0.67.0 the filters are one <see cref="GameBuffs"/>, where seven bools were). Naming neither <c>Positive</c> nor <c>Negative</c> takes both polarities; naming neither <c>Magic</c> nor <c>Physical</c> takes buffs of any kind, those that are neither (a stun, Frost Armor's slow) included; naming both takes either, which the game's native does not (it matches nothing), so it is asked twice. <c>AutoDispel</c> narrows to the buffs the game can dispel by itself. <c>Aura</c> and <c>TimedLife</c> add the auras' buffs and a summon's timed life, which are left alone otherwise; taking a Water Elemental's timed life kills it, and the one UnitApplyTimedLife gives with 'BTLF' is not reached. A positive magic buff alone reads <c>RemoveGameBuffs(GameBuffs.Positive | GameBuffs.Magic)</c>, and with nothing named it takes every game buff of both polarities and any kind but an aura's and a timed life's, as before. The native does not reach a buff put on by <c>Apply</c>, nor one of Moonwell's classes whose game buff it takes off: that class ends as when the game takes the buff off. Does nothing once the unit is gone.</summary>
        public void RemoveGameBuffs(GameBuffs buffs = default)
        {
            if (InGame())
            {
                var both = (buffs & (GameBuffs.Positive | GameBuffs.Negative)) == 0;
                var positive = both || (buffs & GameBuffs.Positive) != 0;
                var negative = both || (buffs & GameBuffs.Negative) != 0;
                var timedLife = (buffs & GameBuffs.TimedLife) != 0;
                var aura = (buffs & GameBuffs.Aura) != 0;
                var autoDispel = (buffs & GameBuffs.AutoDispel) != 0;
                if ((buffs & GameBuffs.Magic) != 0 && (buffs & GameBuffs.Physical) != 0)
                {
                    // The native matches nothing when both are asked for: the magic ones, then the physical ones.
                    Runtime.World.RemoveGameBuffs(Handle, positive, negative, true, false, timedLife, aura, autoDispel);
                    Runtime.World.RemoveGameBuffs(Handle, positive, negative, false, true, timedLife, aura, autoDispel);
                }
                else
                {
                    Runtime.World.RemoveGameBuffs(Handle, positive, negative, (buffs & GameBuffs.Magic) != 0, (buffs & GameBuffs.Physical) != 0, timedLife, aura, autoDispel);
                }
            }
        }

        /// <summary>How many of the game's buffs the filters match (UnitCountBuffsEx), with the meaning of <c>RemoveGameBuffs</c>; with <c>Magic</c> and <c>Physical</c> both named it is the magic ones and the physical ones added, a buff counted once (the game has been seen to give none that is both). It counts the game's buffs only, not a buff put on by <c>Apply</c>. Reads 0 once the unit is gone.</summary>
        public int CountGameBuffs(GameBuffs buffs = default)
        {
            if (!InGame())
            {
                return 0;
            }

            var both = (buffs & (GameBuffs.Positive | GameBuffs.Negative)) == 0;
            var positive = both || (buffs & GameBuffs.Positive) != 0;
            var negative = both || (buffs & GameBuffs.Negative) != 0;
            var timedLife = (buffs & GameBuffs.TimedLife) != 0;
            var aura = (buffs & GameBuffs.Aura) != 0;
            var autoDispel = (buffs & GameBuffs.AutoDispel) != 0;
            if ((buffs & GameBuffs.Magic) != 0 && (buffs & GameBuffs.Physical) != 0)
            {
                return Runtime.World.CountGameBuffs(Handle, positive, negative, true, false, timedLife, aura, autoDispel)
                    + Runtime.World.CountGameBuffs(Handle, positive, negative, false, true, timedLife, aura, autoDispel);
            }

            return Runtime.World.CountGameBuffs(Handle, positive, negative, (buffs & GameBuffs.Magic) != 0, (buffs & GameBuffs.Physical) != 0, timedLife, aura, autoDispel);
        }

        /// <summary>Whether the game's buffs the filters match are on the unit: <c>CountGameBuffs(buffs) &gt; 0</c>, with the same filters. <c>HasGameBuffs(GameBuffs.Negative)</c> asks for harmful buffs of any kind, <c>HasGameBuffs(GameBuffs.Positive | GameBuffs.Magic)</c> for the positive magic buffs <c>RemoveGameBuffs</c> would dispel. False once the unit is gone.</summary>
        public bool HasGameBuffs(GameBuffs buffs = default)
        {
            return CountGameBuffs(buffs) > 0;
        }

        /// <summary>Whether the unit has a game buff with this id now, as the game answers it (GetUnitAbilityLevel of the buff's id): <c>unit.HasGameBuff(ObjectTypes.FourCC("Bclf"))</c>. For a buff of the game's own, a spell's or an aura's, that no map class stands for. False once the unit is gone.</summary>
        [LocalSafe]
        public bool HasGameBuff(int buffId) => !IsGone && Runtime.World.AbilityLevel(Handle, buffId) > 0;

        /// <summary>Whether the unit has the game buff a buff class stands for (a declared buff's object id, or the class a spell lists), as <c>HasGameBuff(int)</c> asks the game for its id. Throws a MoonwellException when the class is not registered. False once the unit is gone.</summary>
        [LocalSafe]
        public bool HasGameBuff<T>()
            where T : Buff => HasGameBuff(ObjectTypes.IdOf<T>());

        /// <summary>Adds a component to the unit, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null)
            where T : UnitComponent => AddComponent(component, heldBy);

        /// <summary>Applies a buff to the unit and returns the buff now on it: a buff of its class already there is refreshed, as its stacking says (it takes the given buff's duration and the source, and keeps its other values and what it has counted), and the given buff is dropped; otherwise the given buff is added and started. A buff that is on a unit already (one that applies itself again in OnExpire) or has ended is left as it is, and the error is reported, in every build. Held by a scope, the buff also ends when its last holder has ended, and an apply from another holder joins it as its stacking says (decision 164); an apply with no holder keeps it on after its holders let go. Given seconds, the buff lasts that long from this apply, whatever the class's Duration is (0 for until it is removed): the one who applies it gives its length, as a refresh takes the length of the apply that refreshes.</summary>
        public T Apply<T>(T buff, Unit? source = null, Scope? heldBy = null, float? seconds = null)
            where T : Buff
        {
            Dev.Check(buff.Duration >= 0.0f && buff.Tick >= 0.0f, "Unit.Apply: Duration and Tick must be 0 or more");
            if (SpellBuffs.Watches(ObjectTypes.BuffIdOf(buff)))
            {
                Errors.Refuse("Unit.Apply", Names.NameOf(buff) + " is a buff a spell lists, which the game puts on and Moonwell watches for (decision 154), so it is not applied");
                return buff;
            }

            if (heldBy != null && (heldBy.HasEnded || heldBy.childrenEnded))
            {
                // AddComponent reports it and ends the given buff, adding nothing.
                return AddComponent(buff, heldBy);
            }

            // An ended buff, or one on another unit, is reported and left as it is, also where it would refresh one on this unit. One on this unit that applies itself again refreshes itself.
            if ((buff.HasEnded || (buff.actor != null && buff.actor != this)) && Refuses(buff, "Apply"))
            {
                return buff;
            }

            // Only a buff that is going to be applied is given its length: a refused one is left as it is.
            var was = buff.Duration;
            if (seconds != null)
            {
                Dev.Check(seconds.Value >= 0.0f, "Unit.Apply: seconds must be 0 or more");
                buff.LastFor(seconds.Value);
            }

            var existing = StackedWith(buff, source);
            if (existing != null && existing.Stacking == Stacking.Strongest)
            {
                existing.Offer(buff, source, heldBy);
                return (T)existing;
            }

            if (existing != null)
            {
                // The holder holds it before OnApply runs, so a holder that ends there leaves it held by this one.
                var timed = existing.expiry != null && !existing.expiry.HasEnded;
                if (heldBy == null)
                {
                    existing.unheld = true;
                }
                else
                {
                    existing.HoldBy(heldBy);
                }

                existing.Refresh(buff, source);

                // A held refresh that ends the duration of an apply with no holder leaves only its holders to keep it on.
                if (heldBy != null && timed && existing.Duration <= 0.0f)
                {
                    existing.unheld = false;
                }

                return (T)existing;
            }

            // A buff on a unit already (one that applies itself again) or one that has ended is reported and left as it is.
            if (Refuses(buff, "Apply"))
            {
                buff.LastFor(was);
                return buff;
            }

            buff.Source = source;
            if (buff.Stacking == Stacking.Strongest)
            {
                // A strongest buff keeps each apply's holder with its strength, which Begin takes.
                AddComponent(buff);
                if (!buff.HasEnded)
                {
                    buff.Begin(heldBy);
                }

                return buff;
            }

            buff.unheld = heldBy == null;
            AddComponent(buff, heldBy);
            if (!buff.HasEnded)
            {
                buff.Begin();
            }

            return buff;
        }

        /// <summary>The buff on the unit that a new apply stacks with, or null: the first of its class for Refresh and Strongest, the first of its class from the same source for PerSource, none for Separate.</summary>
        private Buff? StackedWith(Buff buff, Unit? source)
        {
            if (buff.Stacking == Stacking.Separate)
            {
                return null;
            }

            var found = GetAll<Buff>();
            var key = Names.ClassOf(buff);
            for (var i = 0; i < found.Count; i++)
            {
                var other = found[i];
                if (other.HasEnded || Names.ClassOf(other) != key)
                {
                    continue;
                }

                if (buff.Stacking == Stacking.Refresh || buff.Stacking == Stacking.Strongest || other.Source == source)
                {
                    return other;
                }
            }

            return null;
        }
    }
}
