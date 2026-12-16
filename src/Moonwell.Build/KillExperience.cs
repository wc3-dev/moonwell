using System.Globalization;

namespace Moonwell.Build
{
    /// <summary>The experience of a kill, from the gameplay constants, which a simulation plays.</summary>
    /// <param name="MaxUnitLevel">The most a unit's level counts as (<c>MaxUnitLevel</c>).</param>
    /// <param name="Normal">The experience of a unit of each level from level 1, as far as the list goes (<c>GrantNormalXP</c>).</param>
    /// <param name="NormalFactor">What the formula multiplies the previous level's experience by (<c>GrantNormalXPFormulaA</c>).</param>
    /// <param name="NormalLevelFactor">What the formula multiplies the level by (<c>GrantNormalXPFormulaB</c>).</param>
    /// <param name="NormalConstant">What the formula adds (<c>GrantNormalXPFormulaC</c>).</param>
    /// <param name="Hero">The experience of a hero of each level from level 1, as far as the list goes (<c>GrantHeroXP</c>).</param>
    /// <param name="HeroFactor">What the formula multiplies the previous level's experience by (<c>GrantHeroXPFormulaA</c>).</param>
    /// <param name="HeroLevelFactor">What the formula multiplies the level by (<c>GrantHeroXPFormulaB</c>).</param>
    /// <param name="HeroConstant">What the formula adds (<c>GrantHeroXPFormulaC</c>).</param>
    /// <param name="Factors">The percent of its share a hero of each level from level 1 gets, the last for the levels past the list (<c>HeroFactorXP</c>).</param>
    /// <param name="Range">How far from the dying unit a hero still gets experience (<c>HeroExpRange</c>).</param>
    /// <param name="BuildingsGive">Whether the death of a building gives experience (<c>BuildingKillsGiveExp</c>).</param>
    /// <param name="SummonedFactor">What the experience of a summoned unit is multiplied by (<c>SummonedKillFactor</c>).</param>
    public sealed record KillExperience(
        int MaxUnitLevel,
        IReadOnlyList<float> Normal,
        float NormalFactor,
        float NormalLevelFactor,
        float NormalConstant,
        IReadOnlyList<float> Hero,
        float HeroFactor,
        float HeroLevelFactor,
        float HeroConstant,
        IReadOnlyList<float> Factors,
        float Range,
        bool BuildingsGive,
        float SummonedFactor)
    {
        /// <summary>The standard constants of <c>units/miscgame.txt</c>, which the runtime has when none is installed (KillTable in Moonwell).</summary>
        public static KillExperience Standard { get; } = new KillExperience(
            20, new[] { 25f }, 1f, 5f, 5f, new[] { 100f, 120f, 160f, 220f, 300f }, 1f, 0f, 100f, new[] { 80f, 70f, 60f, 50f, 0f }, 1200f, false, 0.5f);

        /// <summary>The call that gives a simulation these constants, or null when they are the standard ones, which it has already.</summary>
        internal string? Install()
        {
            var call = Call();
            return call == Standard.Call() ? null : call;
        }

        /// <summary>
        /// The build's note for a map that raises its top hero level and leaves the factors of <c>HeroFactorXP</c> as they are, when those
        /// reach 0: a hero from that level gets no experience from kills of Neutral Hostile's units, whatever the top level is.
        /// </summary>
        /// <param name="maxLevel">The map's top hero level.</param>
        /// <param name="standardMaxLevel">The top hero level of the data set the map plays under.</param>
        /// <param name="standard">The constants of the data set the map plays under.</param>
        /// <returns>The note's text; null when the map does not raise the top level, changes the factors, or the factors do not reach 0.</returns>
        internal string? NoteFor(int maxLevel, int standardMaxLevel, KillExperience standard)
        {
            var zero = Array.FindIndex(Factors.ToArray(), factor => factor <= 0f);
            if (maxLevel <= standardMaxLevel || !Factors.SequenceEqual(standard.Factors) || zero < 0 || zero + 1 > maxLevel)
            {
                return null;
            }

            return "note: the map's war3mapMisc.txt raises MaxHeroLevel to " + maxLevel.ToString(CultureInfo.InvariantCulture)
                + " and leaves HeroFactorXP at " + string.Join(",", Factors.Select(Number))
                + ", so a hero of level " + (zero + 1).ToString(CultureInfo.InvariantCulture)
                + " and up gets no experience from kills of creeps (units of Neutral Aggressive, Victim and Extra); set HeroFactorXP in the file to change it";
        }

        private string Call()
        {
            return "global::Moonwell.Runtime.InstallKillExperience("
                + List(Normal) + ", " + List(new[] { NormalFactor, NormalLevelFactor, NormalConstant }) + ", " + MaxUnitLevel.ToString(CultureInfo.InvariantCulture) + ", "
                + List(Hero) + ", " + List(new[] { HeroFactor, HeroLevelFactor, HeroConstant }) + ", " + List(Factors) + ", "
                + Literal(Range) + ", " + (BuildingsGive ? "true" : "false") + ", " + Literal(SummonedFactor) + ");";
        }

        private static string List(IEnumerable<float> values)
        {
            return "new float[] { " + string.Join(", ", values.Select(Literal)) + " }";
        }

        private static string Literal(float value)
        {
            return Number(value) + "f";
        }

        private static string Number(float value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
