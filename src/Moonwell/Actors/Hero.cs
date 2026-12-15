namespace Moonwell
{
    /// <summary>A hero unit: the class of a unit the game makes as a hero when no class is registered for its type. It has experience, a level, stats and skill points, and can be revived.</summary>
    public class Hero : Unit
    {
        /// <summary>The table behind HeroHooks, made on first use so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static HookTable? heroHooks;

        /// <summary>The reactions of heroes: their own, declared here so that an override in a subclass is found, and Unit's.</summary>
        internal static HookTable HeroHooks
        {
            get
            {
                if (heroHooks == null)
                {
                    heroHooks = new HookTable(typeof(Hero), new string[] { "OnLevelUp", "OnSkillLearned" }, new int[] { Hook.OnLevelUp, Hook.OnSkillLearned }, UnitHooks, new string[] { "OnRevived" }, new int[] { Hook2.OnRevive });
                }

                return heroHooks;
            }
        }

        // The instance fields are internal, not private, as a map's subclass may name a field of its own the same (see Scope).

        /// <summary>The experience last read or set.</summary>
        internal int lastExperience;

        /// <summary>The base strength last read or set.</summary>
        internal int lastStrength;

        /// <summary>The base agility last read or set.</summary>
        internal int lastAgility;

        /// <summary>The base intelligence last read or set.</summary>
        internal int lastIntelligence;

        /// <summary>The strength with bonuses last read.</summary>
        internal int lastStrengthWithBonus;

        /// <summary>The agility with bonuses last read.</summary>
        internal int lastAgilityWithBonus;

        /// <summary>The intelligence with bonuses last read.</summary>
        internal int lastIntelligenceWithBonus;

        /// <summary>The skill points last read or set.</summary>
        internal int lastSkillPoints;

        /// <summary>The proper name last set.</summary>
        internal string lastProperName = "";

        /// <summary>The level the level-up reactions have run to: the hero's level when it was taken in or when Moonwell began to listen for level-ups, raised one level at a time by each level event and lowered by SetLevel. The game fires one event for a jump of several levels, which already reads the last, so this is how the levels between are known.</summary>
        internal int leveledTo;

        /// <summary>The default of the hero's type (see Unit.Default), a HeroDefault.</summary>
        [LocalSafe]
        public new HeroDefault Default => (HeroDefault)base.Default;

        /// <summary>The default of a hero's type as <c>Hero.DefaultOf&lt;Champion&gt;()</c> gives it, a HeroDefault (see Unit.DefaultOf).</summary>
        [LocalSafe]
        [InStep("the map's analyzer follows the class's constructor where DefaultOf<T>() is read inside Local.For, as it follows a new, for a class with no [ObjectId] (SyncAnalyzer.DefaultMade)")]
        public static new HeroDefault DefaultOf<T>()
            where T : Hero, new()
        {
            return (HeroDefault)ObjectTypes.DefaultOf<T>();
        }

        /// <summary>The hero's proper name (GetHeroProperName), shown above its type's name. The game gives it in each player's language, so it is read only inside Local.For. Setting it (BlzSetHeroProperName) changes only the proper name, the same on every machine. Once the game has removed the hero, the last value set (a read keeps nothing, as it differs by machine), and setting does nothing.</summary>
        public string ProperName
        {
            [MachineLocal]
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.ProperName, nameof(ProperName));
                    return lastProperName;
                }

                var now = Runtime.World.ProperNameOf(Handle);
                if (string.IsNullOrEmpty(now) && RemovedByGame())
                {
                    CheckKept(Kept.ProperName, nameof(ProperName));
                    return lastProperName;
                }

                return now;
            }

            set
            {
                if (InGame())
                {
                    lastProperName = value;
                    Keep(Kept.ProperName);
                    Runtime.World.SetProperName(Handle, value);
                }
            }
        }

        /// <summary>The hero's experience. Setting a higher value makes the game give the levels that come with it, with the level-up effect (SetHeroXP, which only raises; it stops at the last level's experience). Setting a lower value lowers the experience but keeps the level (AddHeroXP with a negative amount); SetLevel lowers the level; AddExperience can leave the effect out. A read after a set gives what the game took. Once the game has removed the hero, the last value read or set, and setting does nothing.</summary>
        [LocalSafe]
        public int Experience
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.Experience, nameof(Experience));
                    return lastExperience;
                }

                var now = Runtime.World.ExperienceOf(Handle);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.Experience, nameof(Experience));
                    return lastExperience;
                }

                if (Local.Depth == 0)
                {
                    lastExperience = now;
                    Keep(Kept.Experience);
                }

                return now;
            }

            set
            {
                if (InGame())
                {
                    // SetHeroXP only raises (seen 10-21); a negative AddHeroXP lowers the experience and keeps the level.
                    var now = Runtime.World.ExperienceOf(Handle);
                    if (value < now)
                    {
                        Runtime.World.AddExperience(Handle, value - now, true);
                    }
                    else
                    {
                        Runtime.World.SetExperience(Handle, value, true);
                    }

                    // The last value is what the game took, which the getter keeps.
                    Keep(Kept.Experience);
                    lastExperience = Experience;
                }
            }
        }

        /// <summary>Adds experience to the hero, or takes it away with a negative amount (AddHeroXP). Adding gives the levels that come with it, with the level-up effect unless showEffect is false, and stops at the top level's experience; taking lowers the experience but keeps the level (SetLevel lowers the level). The player's XP handicap does not apply (seen 11-02). Does nothing once the hero is gone.</summary>
        public void AddExperience(int amount, bool showEffect = true)
        {
            if (InGame())
            {
                Runtime.World.AddExperience(Handle, amount, showEffect);

                // The last values are what the game took, which the getters keep.
                Keep(Kept.Level);
                lastLevel = Level;
                Keep(Kept.Experience);
                lastExperience = Experience;
            }
        }

        /// <summary>The highest level a hero reaches: the map's <c>MaxHeroLevel</c>, 10 with the standard gameplay constants. In a simulation it is what the map's last <c>moonwell build</c> wrote, so it reads 10 until the map is built and the tests compiled again after the constants changed.</summary>
        [LocalSafe]
        public static int MaxLevel => HeroTable.Experience.Length;

        /// <summary>The total experience a hero has when it reaches a level, from the experience table of the map's gameplay constants (<c>NeedHeroXP</c> and its formula): 0 for level 1 or below, and the top level's for a level above <see cref="MaxLevel"/>.</summary>
        /// <param name="level">The level.</param>
        [LocalSafe]
        public static int ExperienceFor(int level)
        {
            var table = HeroTable.Experience;
            return level <= 1 ? 0 : table[level > table.Length ? table.Length - 1 : level - 1];
        }

        /// <summary>The experience the hero still needs for its next level, from the experience table of the map's gameplay constants; 0 at the top level. Once the game has removed the hero, from the last level and experience read or set; with no handle (in a declared class's constructor, on a default object), a new hero's: what level 2 needs.</summary>
        [LocalSafe]
        public int ExperienceToNextLevel
        {
            get
            {
                var table = HeroTable.Experience;
                var level = Handle == null ? 1 : Level;
                if (level >= table.Length)
                {
                    return 0;
                }

                var left = table[level] - (Handle == null ? 0 : Experience);
                return left > 0 ? left : 0;
            }
        }

        /// <summary>How far the hero is through its level, from 0 to 100: its experience past its level's, out of what the next level needs, from the experience table of the map's gameplay constants. 100 at the top level; 0 when its experience was lowered below its level's, which keeps the level. Once the game has removed the hero, from the last level and experience read or set; with no handle (in a declared class's constructor, on a default object), 0.</summary>
        [LocalSafe]
        public float LevelProgress
        {
            get
            {
                var table = HeroTable.Experience;
                var level = Handle == null ? 1 : Level;
                if (level < 1)
                {
                    return 0.0f;
                }

                if (level >= table.Length)
                {
                    return 100.0f;
                }

                var past = (Handle == null ? 0 : Experience) - table[level - 1];
                var span = table[level] - table[level - 1];
                if (past <= 0 || span <= 0)
                {
                    return past > 0 ? 100.0f : 0.0f;
                }

                var progress = past * 100.0f / span;
                return progress < 100.0f ? progress : 100.0f;
            }
        }

        /// <summary>Gives the hero one level, as SetLevel(Level + 1) does, with the level-up effect unless showEffect is false. Does nothing at the top level of the map's experience table, and once the hero is gone.</summary>
        public void LevelUp(bool showEffect = true)
        {
            if (InGame())
            {
                var level = Level;
                if (level < HeroTable.Experience.Length)
                {
                    SetLevel(level + 1, showEffect);
                }
            }
        }

        /// <summary>Gives the hero a level, as blizzard.j's SetHeroLevelBJ does: a higher one with the level-up effect unless showEffect is false (SetHeroLevel, which only raises, and gives the hero that level's experience; it stops at the last level), a lower one by taking the levels away (UnitStripHeroLevel). Level and Experience read what the game took. Does nothing once the hero is gone.</summary>
        public void SetLevel(int level, bool showEffect = true)
        {
            if (InGame())
            {
                var now = Runtime.World.LevelOf(Handle);
                if (level > now)
                {
                    Runtime.World.LevelHero(Handle, level, showEffect);
                }
                else if (level < now)
                {
                    Runtime.World.StripLevels(Handle, now - level);
                }

                // The last values are what the game took, which the getters keep.
                Keep(Kept.Level);
                lastLevel = Level;
                Keep(Kept.Experience);
                lastExperience = Experience;
                if (lastLevel < leveledTo)
                {
                    leveledTo = lastLevel;
                }
            }
        }

        /// <summary>The hero's base strength, without what items and auras add. Setting it changes the base for good. Once the game has removed the hero, the last value read or set, and setting does nothing. In a declared class's constructor, the strength every hero of the class starts with (ustr); on a default object, its type's.</summary>
        [LocalSafe]
        public int Strength
        {
            get
            {
                if (Handle == null)
                {
                    return lastStrength;
                }

                if (IsGone)
                {
                    CheckKept(Kept.Strength, nameof(Strength));
                    return lastStrength;
                }

                var now = Runtime.World.StrengthOf(Handle, false);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.Strength, nameof(Strength));
                    return lastStrength;
                }

                if (Local.Depth == 0)
                {
                    lastStrength = now;
                    Keep(Kept.Strength);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    lastStrength = value;
                    Keep(Kept.Strength);
                    Runtime.World.SetStrength(Handle, value);
                }
            }
        }

        /// <summary>The hero's base agility, without what items and auras add. Setting it changes the base for good. Once the game has removed the hero, the last value read or set, and setting does nothing. In a declared class's constructor, the agility every hero of the class starts with (uagi); on a default object, its type's.</summary>
        [LocalSafe]
        public int Agility
        {
            get
            {
                if (Handle == null)
                {
                    return lastAgility;
                }

                if (IsGone)
                {
                    CheckKept(Kept.Agility, nameof(Agility));
                    return lastAgility;
                }

                var now = Runtime.World.AgilityOf(Handle, false);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.Agility, nameof(Agility));
                    return lastAgility;
                }

                if (Local.Depth == 0)
                {
                    lastAgility = now;
                    Keep(Kept.Agility);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    lastAgility = value;
                    Keep(Kept.Agility);
                    Runtime.World.SetAgility(Handle, value);
                }
            }
        }

        /// <summary>The hero's base intelligence, without what items and auras add. Setting it changes the base for good. Once the game has removed the hero, the last value read or set, and setting does nothing. In a declared class's constructor, the intelligence every hero of the class starts with (uint); on a default object, its type's.</summary>
        [LocalSafe]
        public int Intelligence
        {
            get
            {
                if (Handle == null)
                {
                    return lastIntelligence;
                }

                if (IsGone)
                {
                    CheckKept(Kept.Intelligence, nameof(Intelligence));
                    return lastIntelligence;
                }

                var now = Runtime.World.IntelligenceOf(Handle, false);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.Intelligence, nameof(Intelligence));
                    return lastIntelligence;
                }

                if (Local.Depth == 0)
                {
                    lastIntelligence = now;
                    Keep(Kept.Intelligence);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    lastIntelligence = value;
                    Keep(Kept.Intelligence);
                    Runtime.World.SetIntelligence(Handle, value);
                }
            }
        }

        /// <summary>The hero's strength with what items and auras add; once the game has removed the hero, the last value read.</summary>
        [LocalSafe]
        public int StrengthWithBonus
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.StrengthWithBonus, nameof(StrengthWithBonus));
                    return lastStrengthWithBonus;
                }

                var now = Runtime.World.StrengthOf(Handle, true);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.StrengthWithBonus, nameof(StrengthWithBonus));
                    return lastStrengthWithBonus;
                }

                if (Local.Depth == 0)
                {
                    lastStrengthWithBonus = now;
                    Keep(Kept.StrengthWithBonus);
                }

                return now;
            }
        }

        /// <summary>The hero's agility with what items and auras add; once the game has removed the hero, the last value read.</summary>
        [LocalSafe]
        public int AgilityWithBonus
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.AgilityWithBonus, nameof(AgilityWithBonus));
                    return lastAgilityWithBonus;
                }

                var now = Runtime.World.AgilityOf(Handle, true);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.AgilityWithBonus, nameof(AgilityWithBonus));
                    return lastAgilityWithBonus;
                }

                if (Local.Depth == 0)
                {
                    lastAgilityWithBonus = now;
                    Keep(Kept.AgilityWithBonus);
                }

                return now;
            }
        }

        /// <summary>The hero's intelligence with what items and auras add; once the game has removed the hero, the last value read.</summary>
        [LocalSafe]
        public int IntelligenceWithBonus
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.IntelligenceWithBonus, nameof(IntelligenceWithBonus));
                    return lastIntelligenceWithBonus;
                }

                var now = Runtime.World.IntelligenceOf(Handle, true);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.IntelligenceWithBonus, nameof(IntelligenceWithBonus));
                    return lastIntelligenceWithBonus;
                }

                if (Local.Depth == 0)
                {
                    lastIntelligenceWithBonus = now;
                    Keep(Kept.IntelligenceWithBonus);
                }

                return now;
            }
        }

        /// <summary>What items and auras add to the hero's strength: StrengthWithBonus less Strength. Once the game has removed the hero, the difference of the last values read; with no handle (in a declared class's constructor, on a default object), 0.</summary>
        [LocalSafe]
        public int StrengthBonus => Handle == null ? 0 : StrengthWithBonus - Strength;

        /// <summary>What items and auras add to the hero's agility: AgilityWithBonus less Agility. Once the game has removed the hero, the difference of the last values read; with no handle (in a declared class's constructor, on a default object), 0.</summary>
        [LocalSafe]
        public int AgilityBonus => Handle == null ? 0 : AgilityWithBonus - Agility;

        /// <summary>What items and auras add to the hero's intelligence: IntelligenceWithBonus less Intelligence. Once the game has removed the hero, the difference of the last values read; with no handle (in a declared class's constructor, on a default object), 0.</summary>
        [LocalSafe]
        public int IntelligenceBonus => Handle == null ? 0 : IntelligenceWithBonus - Intelligence;

        /// <summary>The skill points the hero has to spend. Setting it adds or takes the difference (UnitModifySkillPoints). Once the game has removed the hero, the last value read or set, and setting does nothing.</summary>
        [LocalSafe]
        public int SkillPoints
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.SkillPoints, nameof(SkillPoints));
                    return lastSkillPoints;
                }

                var now = Runtime.World.SkillPointsOf(Handle);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.SkillPoints, nameof(SkillPoints));
                    return lastSkillPoints;
                }

                if (Local.Depth == 0)
                {
                    lastSkillPoints = now;
                    Keep(Kept.SkillPoints);
                }

                return now;
            }

            set
            {
                if (InGame())
                {
                    var delta = value - Runtime.World.SkillPointsOf(Handle);
                    if (delta != 0 && Runtime.World.AddSkillPoints(Handle, delta))
                    {
                        lastSkillPoints = value;
                        Keep(Kept.SkillPoints);
                    }
                }
            }
        }

        /// <summary>Has the hero spend one skill point on a skill, as a click on its learn button does (SelectHeroSkill): the skill is added at level 1, or goes up one level, and the learn reactions run inside the call (the ability's OnLearned, then OnSkillLearned, with SkillPoints not yet lowered). Gives true when the skill's level went up, false when it did not: no skill point, a skill the hero is not able to learn, one already at its last level, or a hero the game has removed. Setting Ability.Level changes a level without a point and does not spend one.</summary>
        public bool Learn(int abilityId)
        {
            return InGame() && Runtime.World.LearnSkill(Handle, abilityId);
        }

        /// <summary>Has the hero spend a skill point on a skill of a registered ability class, as Learn(id) does.</summary>
        public bool Learn<TAbility>()
            where TAbility : Ability => Learn(ObjectTypes.IdOf<TAbility>());

        /// <summary>Revives the hero at a place (ReviveHero), with the revive effect unless showEffect is false. Gives false, and does not ask the game, when the hero is alive or gone.</summary>
        public bool Revive(float x, float y, bool showEffect = true)
        {
            if (IsGone || IsAlive)
            {
                return false;
            }

            return Runtime.World.ReviveAt(Handle, x, y, showEffect);
        }

        /// <summary>The look at a hero that used an Ankh of Reincarnation, until it is back (see Inbound.WatchReincarnation); null when none runs.</summary>
        internal Timer? reincarnation;

        /// <summary>Ends the look at a reincarnating hero, if one runs.</summary>
        internal void StopReincarnation()
        {
            var look = reincarnation;
            reincarnation = null;
            look?.End();
        }

        /// <summary>Runs when the hero's revive finishes (the game's hero revive finish event: an altar's revive, and Revive, inside the call), before the hero's components and the map's components see it. The hero is alive again, at its new place. It also runs for a hero that an Ankh of Reincarnation brings back, which the game gives no event for: Moonwell sees the Ankh used, the hero dead and then alive again within 12 s, and runs it then (inferred, not an event; a reincarnation by a hero's own ability, as the Tauren Chieftain's, is not heard).</summary>
        public virtual void OnRevived()
        {
        }

        /// <summary>Runs when the hero gains a level, once for each level gained, before the hero's components see it. Levels taken away run nothing.</summary>
        /// <param name="reachedLevel">The level gained. In a jump of several levels (the game fires one event for it) Level already reads the last.</param>
        public virtual void OnLevelUp(int reachedLevel)
        {
        }

        /// <summary>Runs when the hero learns a skill or raises its level, after the ability's OnLearned and before the hero's components see it. The skill point is not spent yet: SkillPoints reads one more than after (seen 11-02).</summary>
        /// <param name="learnedAbility">The ability learned; its Level reads the new level.</param>
        public virtual void OnSkillLearned(Ability learnedAbility)
        {
        }
    }
}
