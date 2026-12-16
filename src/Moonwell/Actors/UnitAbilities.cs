using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The ability of the unit with an id: one object per id, made by the registered maker or as a plain Ability, in the unit's scope.</summary>
        public Ability AbilityOf(int abilityId)
        {
            if (abilities.TryGetValue(abilityId, out var known))
            {
                return known;
            }

            var maker = ObjectTypes.AbilityMaker(abilityId);
            var made = maker != null ? maker() : new Ability();
            made.Unit = this;
            made.Id = abilityId;
            Adopt(made);
            made.Mask = Hooks.MaskOf(made, Ability.AbilityHooks, out made.Mask2);
            Events.Need(made.Mask, made.Mask2);
            abilities[abilityId] = made;
            Events.AbilitiesListener?.Invoke(this);
            return made;
        }

        /// <summary>The abilities the unit has in the game now, not the ones its type starts with (a declared class's Abilities), as the objects AbilityOf gives, in the game's order: a new list each read, so a loop may add or remove abilities. Moonwell's own helper abilities are left out (a stat's bonus ability, a buff's carrier and game buff), and so are the game buffs a buff class of the map watches. A carried item's ability counts, as the game gives it to the unit; the abilities of the unit's type do too. Makes the object of an ability not asked for before, so it is not for Local.For code. An ability the unit loses or gains through a morph, or another change the game makes itself, is in the list at the next read, but no notice comes for it. Empty once the unit is gone.</summary>
        public IReadOnlyList<Ability> LiveAbilities
        {
            get
            {
                var found = new List<Ability>();
                if (IsGone)
                {
                    return found;
                }

                var ids = Runtime.World.AbilityIdsOf(Handle);
                for (var i = 0; i < ids.Count; i++)
                {
                    if (!ObjectTypes.IsHelperAbility(ids[i]))
                    {
                        found.Add(AbilityOf(ids[i]));
                    }
                }

                return found;
            }
        }

        /// <summary>The ability of the unit of a registered class: the object of that class.</summary>
        public T AbilityOf<T>()
            where T : Ability => (T)AbilityOf(ObjectTypes.IdOf<T>());

        /// <summary>Gives the unit an ability at level 1, made permanent so that a morph keeps it at its level (with permanent false it is not made permanent, and a morph takes it away, as the game's own UnitAddAbility does), and returns the unit's object of it. A hero skill given to a hero runs the learn reactions, as learning it does: the ability's OnLearned, the hero's OnSkillLearned and its components', then the map's OnHeroSkillLearned. A unit that has the ability already keeps it at its level, and nothing runs. Once the unit is gone, the object, and no call to the game.</summary>
        public Ability AddAbility(int abilityId, bool permanent = true)
        {
            var ability = AbilityOf(abilityId);
            if (IsGone || !Runtime.World.AddAbility(Handle, abilityId))
            {
                return ability;
            }

            if (permanent)
            {
                Runtime.World.MakeAbilityPermanent(Handle, abilityId);
            }

            ability.lastLevel = 1;
            UnitPool.Added(this, abilityId);
            Events.AbilitiesListener?.Invoke(this);
            var hero = this as Hero;
            if (hero != null && Runtime.World.IsHeroAbility(Handle, abilityId))
            {
                Inbound.Learned(hero, ability);
            }

            return ability;
        }

        /// <summary>Gives the unit an ability of a registered class, as AddAbility(id, permanent) does, and returns the object of that class.</summary>
        public T AddAbility<T>(bool permanent = true)
            where T : Ability => (T)AddAbility(ObjectTypes.IdOf<T>(), permanent);

        /// <summary>Takes an ability from the unit, one of its type's own too, and answers whether it had it. A cast of the ability that is running ends inside the call, as the game ends the spell. A hero skill taken from a hero runs the ability's OnLost after the removal, and gives no skill point back. The numbers set on it (LiveCooldown, LiveManaCost, LiveRange) go with it, as the game gives it back with its data's (seen 12-02). False, and no call to the game, once the unit is gone.</summary>
        public bool RemoveAbility(int abilityId)
        {
            if (IsGone)
            {
                return false;
            }

            var skill = this is Hero && Runtime.World.IsHeroAbility(Handle, abilityId);
            if (!Runtime.World.RemoveAbility(Handle, abilityId))
            {
                return false;
            }

            UnitPool.Removed(this, abilityId);
            if (abilities.TryGetValue(abilityId, out var known))
            {
                known.lastLevel = 0;
                known.ForgetNumbers();
            }

            Events.AbilitiesListener?.Invoke(this);

            if (skill)
            {
                Inbound.Lost(AbilityOf(abilityId));
            }

            return true;
        }

        /// <summary>Takes an ability of a registered class from the unit, as RemoveAbility(id) does.</summary>
        public bool RemoveAbility<T>()
            where T : Ability => RemoveAbility(ObjectTypes.IdOf<T>());

        /// <summary>Whether the unit has an ability: its level is above 0. A carried item's ability counts, as the game gives it to the unit. False once the unit is gone.</summary>
        [LocalSafe]
        public bool HasAbility(int abilityId)
        {
            return !IsGone && Runtime.World.AbilityLevel(Handle, abilityId) > 0;
        }

        /// <summary>Whether the unit has an ability of a registered class, as HasAbility(id) says.</summary>
        [LocalSafe]
        public bool HasAbility<T>()
            where T : Ability => HasAbility(ObjectTypes.IdOf<T>());

        /// <summary>Ends the cooldown of every ability the unit has, and of its items' abilities, at once (UnitResetCooldown). The game leaves 0.01 s on an ability that was cooling (seen 11-21). Does nothing once the unit is gone.</summary>
        public void ResetCooldowns()
        {
            if (InGame())
            {
                Runtime.World.ResetCooldowns(Handle);
            }
        }

        /// <summary>Whether the unit could cast an ability now: it has it, the map has not disabled it (Ability.Disable), the ability's cooldown is over, and its mana is at least the ability's mana cost at its level, all read from the game. It does not ask whether the unit is stunned, silenced or paused, nor whether a target is in range, nor whether a channel of its own has locked its other abilities: a PulseChannel keeps Disable Other Abilities on for its Follow Through Time, and the game refuses the order then while this answers true (seen on 0.46.0: refused at 1.0 s and 1.8 s into a 1.6 s follow through, taken at 2.6 s). False once the game has removed the unit.</summary>
        [LocalSafe]
        public bool CanCast(int abilityId)
        {
            if (IsGone)
            {
                return false;
            }

            if (abilities.TryGetValue(abilityId, out var known) && known.disabled)
            {
                return false;
            }

            var level = Runtime.World.AbilityLevel(Handle, abilityId);
            return level > 0
                && Runtime.World.AbilityCooldownLeft(Handle, abilityId) <= 0.0f
                && Runtime.World.ManaOf(Handle) >= Runtime.World.AbilityManaCost(Handle, abilityId, level - 1);
        }

        /// <summary>
        /// Whether the unit can attack a target when ordered to, as the game decides it: one of its enabled weapons takes the
        /// target by its Targets Allowed (the kind the target is targeted as, vulnerable or not, a hero, a machine, a sapper or an
        /// ancient), read live from the game. An ordered attack takes a unit of any owner, the unit's own too, whatever the list
        /// names, and never a corpse. An ethereal unit attacks nothing; an ethereal target takes only a magic attack, and a unit
        /// immune to spells any but a magic one. False for a unit with no attack, for the unit itself (my call: the game was not
        /// asked), and once either unit is gone. It does not ask the range, whether the owner sees the target, nor a stun or a
        /// pause.
        /// </summary>
        [LocalSafe]
        public bool CanAttack(Unit target)
        {
            if (IsGone || target.IsGone || target == this || !Runtime.World.IsAlive(Handle) || Runtime.World.IsEthereal(Handle))
            {
                return false;
            }

            var ethereal = Runtime.World.IsEthereal(target.Handle);
            var immune = Runtime.World.IsMagicImmune(target.Handle);
            for (var weapon = 0; weapon < 2; weapon++)
            {
                if (!Runtime.World.AttackEnabledOf(Handle, weapon))
                {
                    continue;
                }

                var magic = Runtime.World.AttackTypeOf(Handle, weapon) == MagicAttackType;
                if ((magic ? !immune : !ethereal) && TargetLists.Allows(Runtime.World.AttackTargetsOf(Handle, weapon), this, target, true))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>JASS's ATTACK_TYPE_MAGIC, as the natives read a weapon's attack type (seen 10-20).</summary>
        private const int MagicAttackType = 4;

        /// <summary>Whether the unit could cast an ability of a registered class now, as CanCast(id) says: <c>if (unit.CanCast&lt;StormBolt&gt;())</c>.</summary>
        [LocalSafe]
        public bool CanCast<T>()
            where T : Ability => CanCast(ObjectTypes.IdOf<T>());
    }
}
