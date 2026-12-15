namespace Moonwell
{
    /// <summary>
    /// The experience a kill gives, from the gameplay constants (<c>GrantNormalXP</c>, <c>GrantHeroXP</c>, <c>HeroFactorXP</c>, <c>HeroExpRange</c>,
    /// <c>BuildingKillsGiveExp</c> and <c>SummonedKillFactor</c>): the standard constants, or those the build installs when the map's
    /// gameplay constants change them. Only a simulation reads them.
    /// </summary>
    internal static class KillTable
    {
        /// <summary>Whether the map's constants were installed; the fields below are set only then, so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static bool installed;

        /// <summary>The list of the experience of a unit of each level, from level 1 (<c>GrantNormalXP</c>).</summary>
        private static float[]? normal;

        /// <summary>What the formula multiplies the previous level's experience by, then the level by, then adds (<c>GrantNormalXPFormulaA</c>, B and C).</summary>
        private static float[]? normalFormula;

        /// <summary>The most a unit's level counts as (<c>MaxUnitLevel</c>).</summary>
        private static int maxUnitLevel;

        /// <summary>The list of the experience of a hero of each level, from level 1 (<c>GrantHeroXP</c>).</summary>
        private static float[]? hero;

        /// <summary>The formula of the levels past the hero list (<c>GrantHeroXPFormulaA</c>, B and C).</summary>
        private static float[]? heroFormula;

        /// <summary>The percent of a share a hero of each level gets, from level 1; the last holds for the levels past the list (<c>HeroFactorXP</c>).</summary>
        private static float[]? factors;

        /// <summary>How far from the dying unit a hero still gets experience (<c>HeroExpRange</c>).</summary>
        private static float range;

        /// <summary>Whether the death of a building gives experience (<c>BuildingKillsGiveExp</c>).</summary>
        private static bool buildingsGive;

        /// <summary>What the experience of a summoned unit is multiplied by (<c>SummonedKillFactor</c>).</summary>
        private static float summonedFactor;

        /// <summary>How far from the dying unit a hero still gets experience: 1200 as standard.</summary>
        internal static float Range => installed ? range : 1200.0f;

        /// <summary>Whether the death of a building gives experience: not as standard.</summary>
        internal static bool BuildingsGive => installed && buildingsGive;

        /// <summary>What the experience of a summoned unit is multiplied by: 0.5 as standard.</summary>
        internal static float SummonedFactor => installed ? summonedFactor : 0.5f;

        /// <summary>The experience of a kill of a unit of a level, before the heroes' shares: the list, then the formula past it; a level past the top unit level counts as it.</summary>
        internal static float OfUnit(int level)
        {
            var top = installed ? maxUnitLevel : 20;
            return Grow(installed ? normal! : new float[] { 25.0f }, installed ? normalFormula! : new float[] { 1.0f, 5.0f, 5.0f }, level < top ? level : top);
        }

        /// <summary>The experience of a kill of a hero of a level, before the heroes' shares.</summary>
        internal static float OfHero(int level)
        {
            return Grow(installed ? hero! : new float[] { 100.0f, 120.0f, 160.0f, 220.0f, 300.0f }, installed ? heroFormula! : new float[] { 1.0f, 0.0f, 100.0f }, level);
        }

        /// <summary>The percent of a share a hero of a level gets: the level's own entry of the factor list, the last for a level past it.</summary>
        internal static float FactorOf(int level)
        {
            var list = installed ? factors! : new float[] { 80.0f, 70.0f, 60.0f, 50.0f, 0.0f };
            var index = level < 1 ? 0 : level - 1;
            return list[index < list.Length ? index : list.Length - 1];
        }

        /// <summary>The list's entry of a level, or what the formula makes of the last entry for a level past it: each level is the previous level's times A, plus the level times B, plus C.</summary>
        private static float Grow(float[] list, float[] formula, int level)
        {
            if (level < 1)
            {
                level = 1;
            }

            if (level <= list.Length)
            {
                return list[level - 1];
            }

            var total = list[list.Length - 1];
            for (var next = list.Length + 1; next <= level; next++)
            {
                total = formula[0] * total + formula[1] * next + formula[2];
            }

            return total;
        }

        /// <summary>Puts the map's constants in place of the standard ones.</summary>
        internal static void Install(float[] normalList, float[] normalFormulaValues, int topUnitLevel, float[] heroList, float[] heroFormulaValues, float[] factorList, float heroRange, bool buildings, float summoned)
        {
            installed = true;
            normal = normalList;
            normalFormula = normalFormulaValues;
            maxUnitLevel = topUnitLevel;
            hero = heroList;
            heroFormula = heroFormulaValues;
            factors = factorList;
            range = heroRange;
            buildingsGive = buildings;
            summonedFactor = summoned;
        }

        /// <summary>Goes back to the standard constants; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            installed = false;
            normal = null;
            normalFormula = null;
            hero = null;
            heroFormula = null;
            factors = null;
            maxUnitLevel = 0;
            range = 0.0f;
            buildingsGive = false;
            summonedFactor = 0.0f;
        }
    }
}
