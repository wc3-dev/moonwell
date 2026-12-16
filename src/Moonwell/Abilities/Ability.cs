using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The number an ability has at each level that a stats package scales, as the game has it: the ability's own number for each level, read from the game the first time it is needed or set by the map, and the factor that multiplies it into what the game gets. The game's own numbers go with the ability: one removed and given back has its data's again (seen 12-02), so an own number read from the game is read again when the game no longer has the number last put.</summary>
    internal sealed class LiveNumber
    {
        /// <summary>The factor, 1 until a package sets it.</summary>
        internal float Scale = 1.0f;

        /// <summary>The ability's own number at each level index, for the levels read or set.</summary>
        private Dictionary<int, float>? owns;

        /// <summary>The number last put in the game at each level index, to see whether the game has changed it since.</summary>
        private Dictionary<int, float>? puts;

        /// <summary>
        /// The ability's own number at a level index: the one kept, else the game's now, which is kept. The game's now, read by
        /// the caller to put the number, replaces the kept one when it is not the number last put: the ability was removed and
        /// came back without Moonwell seeing it (a native, a morph, the game's own relearning), or a native set it. No call to
        /// the game of its own, so a read of a Live number checks nothing; only a put does.
        /// </summary>
        internal float Of(int index, float gameNow)
        {
            owns ??= new Dictionary<int, float>();
            if (!owns.TryGetValue(index, out var own) || (puts != null && puts.TryGetValue(index, out var put) && !Same(gameNow, put)))
            {
                own = gameNow;
                owns[index] = own;
            }

            return own;
        }

        /// <summary>Makes a number the ability's own at a level index, whatever the game has now.</summary>
        internal void Own(int index, float value)
        {
            owns ??= new Dictionary<int, float>();
            owns[index] = value;
            puts?.Remove(index);
        }

        /// <summary>Notes the number put in the game at a level index.</summary>
        internal void Put(int index, float value)
        {
            puts ??= new Dictionary<int, float>();
            puts[index] = value;
        }

        /// <summary>Forgets every level's own number and what was put: the ability left the unit, and the game's numbers went with it.</summary>
        internal void Forget()
        {
            owns = null;
            puts = null;
        }

        /// <summary>
        /// Whether the game still has the number put: equal, but for the game keeping a real in single precision (the Lua of
        /// the game keeps doubles, so 7.2 put reads back 7.19999981).
        /// </summary>
        private static bool Same(float gameNow, float put)
        {
            var off = gameNow - put;
            var size = put < 0.0f ? -put : put;
            return off <= 0.0001f + size * 0.00001f && -off <= 0.0001f + size * 0.00001f;
        }
    }

    /// <summary>An ability of a unit: one object per unit and ability id, a scope that holds the casts of the ability.</summary>
    public class Ability : Scope
    {
        /// <summary>The table behind AbilityHooks, made on first use so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static HookTable? abilityHooks;

        /// <summary>The reactions of abilities; declared here, so that an override in a subclass is found.</summary>
        internal static HookTable AbilityHooks
        {
            get
            {
                if (abilityHooks == null)
                {
                    abilityHooks = new HookTable(typeof(Ability), new string[] { "OnCast", "OnCasting", "OnFinished", "OnLearned", "OnLost" }, new int[] { Hook.OnCast, Hook.OnCast, Hook.OnCast, Hook.OnSkillLearned, Hook.OnLost });
                }

                return abilityHooks;
            }
        }

        /// <summary>The bit mask of the reactions this class overrides, worked out when the ability is made for its unit.</summary>
        internal int Mask;

        /// <summary>The Hook2 bit mask of the reactions this class overrides, worked out with Mask.</summary>
        internal int Mask2;

        /// <summary>The unit that has the ability.</summary>
        [LocalSafe]
        public Unit Unit { get; internal set; } = null!;

        /// <summary>The id of the ability.</summary>
        [LocalSafe]
        public int Id { get; internal set; }

        /// <summary>The level last read or set, kept for when the unit is gone.</summary>
        internal int lastLevel;

        internal bool permanent;

        /// <summary>The ability's own cooldown for each level, and the factor a package scales it by.</summary>
        internal readonly LiveNumber cooldownNumber = new LiveNumber();

        /// <summary>The ability's own mana cost for each level, and the factor a package scales it by.</summary>
        internal readonly LiveNumber manaCostNumber = new LiveNumber();

        /// <summary>The ability's own cast range for each level, and the factor a package scales it by.</summary>
        internal readonly LiveNumber rangeNumber = new LiveNumber();

        /// <summary>The level of the ability on its unit, as the game reads it now; 0 when the unit lacks it. Setting it keeps it within the ability's levels, as the game does (5 on a three-level ability gives 3, 0 gives 1), and does nothing on a unit without the ability (as the game's SetUnitAbilityLevel adds nothing: <c>AbilityOf</c> makes the object of an ability the unit has not learned, and <c>AddAbility</c> gives it); a development build reports the first, and every build the second. A hero skill raised on a hero runs the learn reactions once for each level gained, in order, each with Level reading that level, as learning does, and a reaction that changes the level ends the levels still to come; lowering runs nothing. Once the unit is gone, the last level read or set, and setting does nothing.</summary>
        [LocalSafe]
        public int Level
        {
            get
            {
                if (Unit.IsGone)
                {
                    return lastLevel;
                }

                var now = Runtime.World.AbilityLevel(Unit.Handle, Id);
                if (now == 0 && Unit.RemovedByGame())
                {
                    return lastLevel;
                }

                if (Local.Depth == 0)
                {
                    lastLevel = now;
                }

                return now;
            }

            set
            {
                if (Unit.IsGone)
                {
                    return;
                }

                var now = Runtime.World.AbilityLevel(Unit.Handle, Id);
                if (now <= 0)
                {
                    Errors.Refuse(Names.NameOf(this) + ".Level", "the unit does not have the ability, so level " + value + " was not set; the game's SetUnitAbilityLevel adds nothing either, so give it with AddAbility first");
                    return;
                }

                var hero = Unit as Hero;
                if (hero == null || value <= now || !Runtime.World.IsHeroAbility(Unit.Handle, Id))
                {
                    SetLevelInGame(value, value);
                    return;
                }

                // One level at a time, as learning gives them, so that each reaction reads its own level.
                for (var level = now + 1; level <= value; level++)
                {
                    if (!SetLevelInGame(level, value))
                    {
                        return;
                    }

                    Inbound.Learned(hero, this);
                    if (Unit.IsGone || Runtime.World.AbilityLevel(Unit.Handle, Id) != level)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>How many levels the ability has on its unit, read from the game (ABILITY_IF_LEVELS): the most Level takes. 0 when the unit lacks the ability or is gone. A declared ability's LevelCount is its type's, as its Cooldown stands beside its LiveCooldown. Setting Level past it still gives the last level and a development build still reports it.</summary>
        [LocalSafe]
        public int LiveLevelCount => Has() ? Runtime.World.AbilityLevelCount(Unit.Handle, Id) : 0;

        /// <summary>Sets the level in the game and keeps the level it gave; whether that is the level asked for. When it is not, a development build reports the level the map asked for and the one the game gave.</summary>
        internal bool SetLevelInGame(int level, int asked)
        {
            UnitPool.LevelWas(Unit, Id);
            var given = Runtime.World.ChangeAbilityLevel(Unit.Handle, Id, level);
            lastLevel = given;
            Events.AbilitiesListener?.Invoke(Unit);
            if (given == level)
            {
                return true;
            }

            Dev.Report(Names.NameOf(this) + ".Level", "set to level " + asked + ", and the game gave " + given + ": an ability's level goes from 1 to its last");
            return false;
        }

        /// <summary>The full cooldown of the ability at its level now, on this unit, in seconds; 0 when the unit lacks it or is gone. Setting it changes this unit's cooldown at this level only, from its next cast on (a level gained later has its own), and does nothing on a unit without the ability; a development build reports that. While the unit carries an item that gives the ability, it reads and sets the instance of the item carried last, not the unit's own (seen 12-05).</summary>
        [LocalSafe]
        public float LiveCooldown
        {
            get => Has() ? Runtime.World.AbilityCooldown(Unit.Handle, Id, Level - 1) : 0.0f;
            set
            {
                if (Usable("LiveCooldown"))
                {
                    cooldownNumber.Own(Level - 1, value);
                    PutCooldown();
                }
            }
        }

        /// <summary>The factor the full cooldown is scaled by, 1 by default: the game gets the ability's own cooldown at the level times it, so a percent set again never compounds. Set by a stats package, which puts it again when the unit's abilities or one's level change; it reaches the game at the level the ability has now, when the unit has it. The package does not set it for an ability a carried item gives: the item's own instance is scaled through the item, as the unit's calls reach only that one (seen 12-05).</summary>
        internal float CooldownScale
        {
            get => cooldownNumber.Scale;
            set
            {
                cooldownNumber.Scale = value;
                PutCooldown();
            }
        }

        /// <summary>Puts the ability's own cooldown at the level now, times its scale, in the game, when the unit has the ability.</summary>
        private void PutCooldown()
        {
            if (Has())
            {
                var index = Level - 1;
                UnitPool.Changed(Unit, Id, "LiveCooldown");
                var own = cooldownNumber.Of(index, Runtime.World.AbilityCooldown(Unit.Handle, Id, index));
                var put = own * cooldownNumber.Scale;
                Runtime.World.SetAbilityCooldown(Unit.Handle, Id, index, put);
                cooldownNumber.Put(index, put);
            }
        }

        /// <summary>The seconds left of the ability's cooldown on this unit; 0 when it is ready, the unit lacks it or is gone.</summary>
        [LocalSafe]
        public float CooldownLeft => Has() ? Runtime.World.AbilityCooldownLeft(Unit.Handle, Id) : 0.0f;

        /// <summary>The mana a cast of the ability costs at its level now, on this unit; 0 when the unit lacks it or is gone. Setting it changes this unit's cost at this level only, from its next cast on, and does nothing on a unit without the ability; a development build reports that. While the unit carries an item that gives the ability, it reads and sets the instance of the item carried last, not the unit's own (seen 12-05).</summary>
        [LocalSafe]
        public int LiveManaCost
        {
            get => Has() ? Runtime.World.AbilityManaCost(Unit.Handle, Id, Level - 1) : 0;
            set
            {
                if (Usable("LiveManaCost"))
                {
                    manaCostNumber.Own(Level - 1, value);
                    PutManaCost();
                }
            }
        }

        /// <summary>The factor the mana cost is scaled by, 1 by default, as CooldownScale works; the game gets a whole number, rounded half up.</summary>
        internal float ManaCostScale
        {
            get => manaCostNumber.Scale;
            set
            {
                manaCostNumber.Scale = value;
                PutManaCost();
            }
        }

        /// <summary>Puts the ability's own mana cost at the level now, times its scale, in the game, when the unit has the ability.</summary>
        private void PutManaCost()
        {
            if (Has())
            {
                var index = Level - 1;
                UnitPool.Changed(Unit, Id, "LiveManaCost");
                var own = manaCostNumber.Of(index, Runtime.World.AbilityManaCost(Unit.Handle, Id, index));
                var put = (int)Math.Floor(own * manaCostNumber.Scale + 0.5f);
                Runtime.World.SetAbilityManaCost(Unit.Handle, Id, index, put);
                manaCostNumber.Put(index, put);
            }
        }

        /// <summary>How far the unit can cast the ability from, at its level now, on this unit; 0 when the unit lacks it or is gone. Setting it changes this unit's range at this level only, from its next cast on, and does nothing on a unit without the ability; a development build reports that. A set becomes the ability's own range, which a package's scale (CastRange) works on. While the unit carries an item that gives the ability, it reads and sets the instance of the item carried last, not the unit's own (seen 12-05).</summary>
        [LocalSafe]
        public float LiveRange
        {
            get => Has() ? Runtime.World.AbilityRange(Unit.Handle, Id, Level - 1) : 0.0f;
            set
            {
                if (Usable("LiveRange"))
                {
                    rangeNumber.Own(Level - 1, value);
                    PutRange();
                }
            }
        }

        /// <summary>The factor the cast range is scaled by, 1 by default, as CooldownScale works.</summary>
        internal float RangeScale
        {
            get => rangeNumber.Scale;
            set
            {
                rangeNumber.Scale = value;
                PutRange();
            }
        }

        /// <summary>Puts the ability's own cast range at the level now, times its scale, in the game, when the unit has the ability.</summary>
        private void PutRange()
        {
            if (Has())
            {
                var index = Level - 1;
                UnitPool.Changed(Unit, Id, "LiveRange");
                var own = rangeNumber.Of(index, Runtime.World.AbilityRange(Unit.Handle, Id, index));
                var put = own * rangeNumber.Scale;
                Runtime.World.SetAbilityRange(Unit.Handle, Id, index, put);
                rangeNumber.Put(index, put);
            }
        }

        /// <summary>The ability's casting time at its level now, on this unit, read from the game at each read: the seconds the caster goes on casting after the spell takes effect, before it finishes, as Flame Strike's (seen 11-19); 0 when it has none, when the unit lacks it or is gone. A declared ability's CastTime is the object data it declares.</summary>
        [LocalSafe]
        public float LiveCastTime => Has() ? Runtime.World.AbilityCastTime(Unit.Handle, Id, Level - 1) : 0.0f;

        /// <summary>The column of the ability's button on the command card, 0 to 3 from the left, as the game holds it now (BlzGetAbilityPosX). It is the ability type's: every unit with the ability id reads the same, and a change to it moves the button for all of them. Set it with <c>SetButtonPosition</c>.</summary>
        public int ButtonColumn => Runtime.World.ButtonPositionOf(Id, false);

        /// <summary>The row of the ability's button on the command card, 0 to 2 from the top, as the game holds it now (BlzGetAbilityPosY); the ability type's, as <c>ButtonColumn</c>.</summary>
        public int ButtonRow => Runtime.World.ButtonPositionOf(Id, true);

        /// <summary>
        /// Moves an ability's button on the command card for every unit that has the ability id (BlzSetAbilityPosX and
        /// BlzSetAbilityPosY): <paramref name="column"/> 0 to 3 from the left and <paramref name="row"/> 0 to 2 from the top, as
        /// the object data's Buttonpos reads. It changes the ability type, not one unit, and does not touch the object data, so
        /// the next game starts with the button where the data put it. Whether a button already on a card moves at once or at
        /// the next selection, whether a place outside the 4 by 3 card hides the button, and whether the change is the same on
        /// every machine or must be made inside <c>Local.For</c> to show for one player are not checked in the game.
        /// </summary>
        public static void SetButtonPosition(int abilityId, int column, int row)
        {
            Runtime.World.SetButtonPosition(abilityId, column, row);
        }

        /// <summary>Moves the button of a registered ability class, as <c>SetButtonPosition(abilityId, column, row)</c>.</summary>
        public static void SetButtonPosition<T>(int column, int row)
            where T : Ability
        {
            SetButtonPosition(ObjectTypes.IdOf<T>(), column, row);
        }

        /// <summary>Makes the ability ready at once on this unit, ending its cooldown.</summary>
        public void ResetCooldown()
        {
            if (Usable("ResetCooldown"))
            {
                Runtime.World.EndAbilityCooldown(Unit.Handle, Id);
            }
        }

        /// <summary>Whether the ability stays on the unit through a morph (UnitMakeAbilityPermanent); false by default. The game provides no getter, so reading returns what Moonwell last set.</summary>
        public bool Permanent
        {
            get => permanent;
            set
            {
                if (Usable("Permanent"))
                {
                    permanent = value;
                    UnitPool.Changed(Unit, Id, "Permanent");
                    Runtime.World.MakeAbilityPermanent(Unit.Handle, Id, value);
                }
            }
        }

        /// <summary>Whether the map disabled the ability on this unit with Disable and has not enabled it since. The game has no getter, so it reads what Moonwell last set; it reads false once the ability is taken off the unit with RemoveAbility.</summary>
        public bool Disabled => disabled;

        internal bool disabled;

        /// <summary>Disables the ability on this unit (BlzUnitDisableAbility): its button is greyed and it cannot be cast or ordered until Enable; with hideButton the button is hidden too. Nothing is lost: its level, cooldown and numbers stay. Does nothing on a unit without the ability, which a development build reports.</summary>
        public void Disable(bool hideButton = false)
        {
            if (Usable("Disable"))
            {
                disabled = true;
                UnitPool.Changed(Unit, Id, "Disable");
                Runtime.World.DisableAbility(Unit.Handle, Id, true, hideButton);
            }
        }

        /// <summary>Enables the ability again after Disable (BlzUnitDisableAbility with false). Does nothing on a unit without the ability, which a development build reports.</summary>
        public void Enable()
        {
            if (Usable("Enable"))
            {
                disabled = false;
                Runtime.World.DisableAbility(Unit.Handle, Id, false, false);
            }
        }

        /// <summary>Starts the ability's cooldown on this unit for so many seconds, shown on its button, in place of what is left; any length, the full cooldown is not changed. 0 or less makes it ready, as the game does nothing for 0 (seen 11-08).</summary>
        public void StartCooldown(float seconds)
        {
            if (!Usable("StartCooldown"))
            {
                return;
            }

            if (seconds <= 0.0f)
            {
                Runtime.World.EndAbilityCooldown(Unit.Handle, Id);
                return;
            }

            UnitPool.Cooled(Unit, Id);
            Runtime.World.StartAbilityCooldown(Unit.Handle, Id, seconds);
        }

        /// <summary>
        /// Whether the ability can target a unit, as the game decides it when the spell is ordered: its Targets Allowed at its
        /// level on this unit (level 1 when the unit lacks it, as a dummy cast through CastOn uses it) take the target by the kind
        /// it is targeted as, whose it is to this unit's owner, alive or dead, vulnerable or not, a hero, a machine, a sapper or an
        /// ancient, read live from the game; a unit immune to spells is refused. False once either unit is gone, and for an ability
        /// whose lists the map does not carry, which a development build reports: the build writes them for the abilities the
        /// map's code names, those of its object files and every standard one, so one a unit has only live answers too. It does
        /// not ask what CanCast does (mana, cooldown), the range, whether the owner sees the target, nor a spell's own rule beyond
        /// its lists, such as Holy Light's harm only to the undead.
        /// </summary>
        [LocalSafe]
        public bool CanTarget(Unit target)
        {
            if (Unit.IsGone || target.IsGone)
            {
                return false;
            }

            if (!Runtime.World.CarriesAbilityTargets(Id))
            {
                Dev.Report(Names.NameOf(this) + ".CanTarget", "the map does not carry the ability's targets, so it answered false: name its class in the map's code");
                return false;
            }

            var level = Runtime.World.AbilityLevel(Unit.Handle, Id);
            var list = Runtime.World.AbilityTargetsOf(Id, level > 0 ? level - 1 : 0);
            return !Runtime.World.IsMagicImmune(target.Handle) && TargetLists.Allows(list, Unit, target, false);
        }

        /// <summary>Whether the unit is in the game and has the ability.</summary>
        private bool Has()
        {
            return !Unit.IsGone && Runtime.World.AbilityLevel(Unit.Handle, Id) > 0;
        }

        /// <summary>Whether a change can be made: the unit is in the game and has the ability; when it lacks it, a development build reports the member.</summary>
        private bool Usable(string member)
        {
            if (Unit.IsGone)
            {
                return false;
            }

            if (Runtime.World.AbilityLevel(Unit.Handle, Id) > 0)
            {
                return true;
            }

            Dev.Report(Names.NameOf(this) + "." + member, "the unit does not have the ability, so nothing was changed");
            return false;
        }

        /// <summary>Forgets the own numbers of every level: the ability left the unit, and the game gives it back with its data's (seen 12-02).</summary>
        internal void ForgetNumbers()
        {
            cooldownNumber.Forget();
            manaCostNumber.Forget();
            rangeNumber.Forget();
            disabled = false;
        }

        /// <summary>Runs when the unit begins a cast of the ability, before anything is spent: before its mana, its cooldown and its effect, while the caster starts to cast (the game's channel event). cast.Refuse(text) stops the cast, shows the text to the caster's owner as the game shows its errors, and nothing is spent. The cast passed here is the one OnCast gets when the spell takes effect; a cast stopped before that ends without an OnCast.</summary>
        public virtual void OnCasting(Cast cast)
        {
        }

        /// <summary>Runs when a cast of the ability runs to its end (the game's finish event), before the cast ends: a channel its whole time, another spell its casting animation. A cast stopped early, by a stun, an order or a death, ends without it.</summary>
        public virtual void OnFinished(Cast cast)
        {
        }

        /// <summary>Runs when a cast of the ability takes effect (the game's effect event), after OnCasting let it through. This ability object is a scope that lasts as long as the caster is in the game, so a delayed effect made here with After runs after the spell has ended; work that should stop with a channel is made on the cast: cast.Every(0.5f, Pulse).</summary>
        public virtual void OnCast(Cast cast)
        {
        }

        /// <summary>Runs when a hero learns the ability or raises its level, before the hero's OnSkillLearned; Level reads the new level. The skill point is not spent yet: the hero's SkillPoints reads one more than after (seen 11-02).</summary>
        public virtual void OnLearned()
        {
        }

        /// <summary>Runs when RemoveAbility takes the ability from a hero whose skill it is, after the removal, so Level reads 0 and a cast of it has ended. The object stays, with what it made: undo here what OnLearned set up. The game fires nothing when an ability goes, so an ability that leaves with an item, or one a native removes, runs nothing.</summary>
        public virtual void OnLost()
        {
        }
    }
}
