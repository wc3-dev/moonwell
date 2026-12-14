using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's heroes, as IWorldHeroes declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The experience of each hero, 0 until set.</summary>
        private readonly Dictionary<unit, int> experiences = new Dictionary<unit, int>();

        /// <summary>The experience of a hero; 0 until set.</summary>
        public int ExperienceOf(unit hero)
        {
            NoteGone(hero);
            return !vanishedUnits.Contains(hero) && experiences.TryGetValue(hero, out var experience) ? experience : 0;
        }

        /// <summary>Sets the experience of a hero, and records an "experience". It only raises, as SetHeroXP (seen 10-21): a lower value changes nothing. A higher one gives the levels that come with it (seen 11-02).</summary>
        public void SetExperience(unit hero, int experience, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("experience " + experience + " " + Flag(showEffect));
            if (experience > ExperienceOf(hero))
            {
                GiveExperience(hero, experience);
            }
        }

        /// <summary>Adds experience to a hero, or takes it with a negative amount, and records an "add-experience": AddHeroXP with -400 lowers the experience but not the level (seen 10-21), and more gives the levels that come with it (seen 11-02); it stops at 0 (assumed). At the top level it changes nothing (seen 11-02; for a negative amount, assumed).</summary>
        public void AddExperience(unit hero, int experience, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("add-experience " + experience + " " + Flag(showEffect));
            if (LevelOf(hero) >= HeroTable.Experience.Length)
            {
                return;
            }

            var now = ExperienceOf(hero) + experience;
            GiveExperience(hero, now < 0 ? 0 : now);
        }

        /// <summary>Sets a hero's experience, which stops at the top level's (seen 10-21 and 11-02), and raises the hero to the level of the experience table it reaches; a lower experience keeps the level.</summary>
        private void GiveExperience(unit hero, int experience)
        {
            var table = HeroTable.Experience;
            var top = table[table.Length - 1];
            var now = experience > top ? top : experience;
            experiences[hero] = now;
            var level = 1;
            while (level < table.Length && now >= table[level])
            {
                level++;
            }

            if (level > LevelOf(hero))
            {
                RaiseLevel(hero, level);
            }
        }

        /// <summary>Gives a hero the level and that level's experience, and records a "level". It only raises and stops at the top level, as SetHeroLevel (seen 10-21 and 11-02): a lower level changes nothing.</summary>
        public void LevelHero(unit hero, int level, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("level " + level + " " + Flag(showEffect));
            var table = HeroTable.Experience;
            var reached = level < table.Length ? level : table.Length;
            if (reached > LevelOf(hero))
            {
                experiences[hero] = table[reached - 1];
                RaiseLevel(hero, reached);
            }
        }

        /// <summary>
        /// Raises a hero to a level and fires one level event inside the call, as the game does for a jump of several levels (seen 11-02),
        /// when the runtime listens for it. Each level gained gives one skill point, before the event, which reads the final points
        /// (seen 11-02): a Paladin that read 1 at level 1 read 5 at level 5, and 10 at level 10 with its points unspent (game-facts, the
        /// hero levels and the talents probes). The count per level rests on those two readings of SetHeroLevel and on the game's
        /// rule that a level gives a point; experience gained in play gives them the same way (a hero at level 5 by AddHeroXP alone read 5, seen 12-14, and
        /// AddHeroXP and SetHeroXP take this path). Past level 10 the rule is not known: the game gave a level-12 Paladin 10 points
        /// (seen 12-14), where this gives 12; it may cap at level 10 or at what the hero can still learn.
        /// </summary>
        private void RaiseLevel(unit hero, int level)
        {
            var was = levels.TryGetValue(hero, out var kept) ? kept : 1;
            if (level > was)
            {
                skillPoints[hero] = PointsOf(hero) + (level - was);
            }

            levels[hero] = level;
            if (Listening.Contains(GameEvent.HeroLevel))
            {
                LevelEvents++;
                Inbound.HeroLevel(hero);
            }
        }

        /// <summary>Has a hero learn a skill, as SelectHeroSkill does: with a skill point, the ability's level goes up by one and the skill event fires inside the call, before the point is spent (seen 11-02); with none, nothing happens. Answers whether it learned.</summary>
        public bool LearnSkill(unit hero, int abilityId)
        {
            var points = SkillPointsOf(hero);
            if (points <= 0 || (levelCounts.TryGetValue(abilityId, out var most) && AbilityLevel(hero, abilityId) >= most))
            {
                return false;
            }

            SetAbilityLevel(hero, abilityId, AbilityLevel(hero, abilityId) + 1);
            if (Listening.Contains(GameEvent.HeroSkill))
            {
                Inbound.HeroSkill(hero, abilityId);
            }

            skillPoints[hero] = points - 1;
            return true;
        }

        /// <summary>Takes levels from a hero, down to 1, and records a "strip": UnitStripHeroLevel lowers the level and sets the experience to the lower level's (seen 11-02). Each level lost takes one skill point, down to 0: from level 5 with all five unspent, taking 2 left 3 (seen 12-14). With points already spent the game's count is not seen: the simulation takes the same one per level and stops at 0.</summary>
        public void StripLevels(unit hero, int count)
        {
            NoteGone(hero);
            HeroCalls.Add("strip " + count);
            var now = LevelOf(hero) - count;
            var level = now < 1 ? 1 : now;
            var lost = LevelOf(hero) - level;
            if (lost > 0)
            {
                var left = PointsOf(hero) - lost;
                skillPoints[hero] = left < 0 ? 0 : left;
            }

            levels[hero] = level;
            var table = HeroTable.Experience;
            experiences[hero] = table[(level < table.Length ? level : table.Length) - 1];
        }

        /// <summary>A stat of a hero, 0 until set: which is 0 for strength, 1 for agility and 2 for intelligence.</summary>
        private int StatOf(unit hero, int which, bool withBonus)
        {
            NoteGone(hero);
            if (vanishedUnits.Contains(hero))
            {
                return 0;
            }

            var value = stats.TryGetValue(hero, out var set) ? set[which] : 0;
            if (withBonus && statBonuses.TryGetValue(hero, out var bonus))
            {
                value += bonus[which];
            }

            return value;
        }

        /// <summary>Sets a base stat of a hero, and records its name with the value and that it is for good.</summary>
        private void SetStat(unit hero, int which, string name, int value)
        {
            NoteGone(hero);
            HeroCalls.Add(name + " " + value + " " + Flag(true));
            if (!stats.TryGetValue(hero, out var set))
            {
                set = new int[3];
                stats[hero] = set;
            }

            set[which] = value;
        }

        /// <summary>The strength of a hero.</summary>
        public int StrengthOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 0, withBonus);
        }

        /// <summary>The agility of a hero.</summary>
        public int AgilityOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 1, withBonus);
        }

        /// <summary>The intelligence of a hero.</summary>
        public int IntelligenceOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 2, withBonus);
        }

        /// <summary>Sets the base strength of a hero.</summary>
        public void SetStrength(unit hero, int strength)
        {
            SetStat(hero, 0, "strength", strength);
        }

        /// <summary>Sets the base agility of a hero.</summary>
        public void SetAgility(unit hero, int agility)
        {
            SetStat(hero, 1, "agility", agility);
        }

        /// <summary>Sets the base intelligence of a hero.</summary>
        public void SetIntelligence(unit hero, int intelligence)
        {
            SetStat(hero, 2, "intelligence", intelligence);
        }

        /// <summary>The skill points of a hero: the ones set or gained, else the 1 a new hero has (a new Paladin has 1, seen 10-21); 0 for a unit that is not a hero.</summary>
        public int SkillPointsOf(unit hero)
        {
            NoteGone(hero);
            return vanishedUnits.Contains(hero) ? 0 : PointsOf(hero);
        }

        /// <summary>The skill points a hero holds now, without counting the call: those set or gained, else 1 for a hero and 0 for any other unit.</summary>
        private int PointsOf(unit hero)
        {
            if (skillPoints.TryGetValue(hero, out var points))
            {
                return points;
            }

            return heroes.TryGetValue(hero, out var isHero) && isHero ? 1 : 0;
        }

        /// <summary>Adds skill points to a hero and records "skill-points"; true unless the points would go below 0, which leaves them as they were.</summary>
        public bool AddSkillPoints(unit hero, int delta)
        {
            NoteGone(hero);
            HeroCalls.Add("skill-points " + delta);
            var now = SkillPointsOf(hero) + delta;
            if (now < 0)
            {
                return false;
            }

            skillPoints[hero] = now;
            return true;
        }

        /// <summary>Revives a dead hero at the place, with full life but its mana as it was (seen 10-21), and records a "revive"; false for a hero that is not dead.</summary>
        public bool ReviveAt(unit hero, float x, float y, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("revive " + (int)x + " " + (int)y + " " + Flag(showEffect));
            if (!dead.Remove(hero))
            {
                return false;
            }

            unitXs[hero] = x;
            unitYs[hero] = y;
            lives[hero] = maxLives.TryGetValue(hero, out var most) ? most : 0.0f;
            PlaceReset?.Invoke(hero);
            UnitRevived?.Invoke(hero);
            if (Listening.Contains(GameEvent.Revive))
            {
                Inbound.Revived(hero);
            }

            return true;
        }

        /// <summary>A flag as the hero calls record it: "True" or "False", the same on .NET and in Lua.</summary>
        private static string Flag(bool value)
        {
            return value ? "True" : "False";
        }
    }
}
