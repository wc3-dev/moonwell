using System;

namespace Moonwell
{
    /// <summary>The hero events: a hero gaining a level or learning a skill, and the reactions to them.</summary>
    internal static partial class Inbound
    {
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
    }
}
