namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Has a hero spend a skill point on a skill, as SelectHeroSkill does; whether the skill's level went up.</summary>
        bool LearnSkill(unit hero, int abilityId);

        /// <summary>A hero's experience.</summary>
        int ExperienceOf(unit hero);

        /// <summary>Sets a hero's experience; the game gives the levels that come with it, with the level-up effect when asked. It only raises: a lower value changes nothing.</summary>
        void SetExperience(unit hero, int experience, bool showEffect);

        /// <summary>Adds experience to a hero, or with a negative amount takes it away, which lowers the experience but not the level.</summary>
        void AddExperience(unit hero, int experience, bool showEffect);

        /// <summary>Gives a hero a level, with the level-up effect when asked, and the experience of that level. It only raises: a lower level changes nothing.</summary>
        void LevelHero(unit hero, int level, bool showEffect);

        /// <summary>Takes a number of levels from a hero.</summary>
        void StripLevels(unit hero, int levels);

        /// <summary>A hero's strength; with the bonus items and auras give when asked.</summary>
        int StrengthOf(unit hero, bool withBonus);

        /// <summary>A hero's agility; with the bonus items and auras give when asked.</summary>
        int AgilityOf(unit hero, bool withBonus);

        /// <summary>A hero's intelligence; with the bonus items and auras give when asked.</summary>
        int IntelligenceOf(unit hero, bool withBonus);

        /// <summary>Sets a hero's base strength for good.</summary>
        void SetStrength(unit hero, int strength);

        /// <summary>Sets a hero's base agility for good.</summary>
        void SetAgility(unit hero, int agility);

        /// <summary>Sets a hero's base intelligence for good.</summary>
        void SetIntelligence(unit hero, int intelligence);

        /// <summary>The skill points a hero has to spend.</summary>
        int SkillPointsOf(unit hero);

        /// <summary>Adds skill points to a hero, or takes them with a negative number; the game's answer.</summary>
        bool AddSkillPoints(unit hero, int delta);

        /// <summary>Revives a dead hero at a place, with the revive effect when asked; the game's answer.</summary>
        bool ReviveAt(unit hero, float x, float y, bool showEffect);
    }
}
