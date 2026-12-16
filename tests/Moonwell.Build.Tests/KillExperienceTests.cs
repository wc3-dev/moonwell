namespace Moonwell.Build.Tests
{
    public sealed class KillExperienceTests
    {
        [Fact]
        public void the_standard_constants_install_nothing_as_a_simulation_has_them()
        {
            Assert.Null(KillExperience.Standard.Install());
        }

        [Fact]
        public void changed_constants_install_as_one_call_with_their_lists_and_formulas()
        {
            var kills = KillExperience.Standard with { Factors = new[] { 100f }, Range = 800.5f, BuildingsGive = true };

            Assert.Equal(
                "global::Moonwell.Runtime.InstallKillExperience(new float[] { 25f }, new float[] { 1f, 5f, 5f }, 20, new float[] { 100f, 120f, 160f, 220f, 300f }, new float[] { 1f, 0f, 100f }, new float[] { 100f }, 800.5f, true, 0.5f);",
                kills.Install());
        }

        [Fact]
        public void a_raised_top_level_with_the_standard_factors_has_a_note_naming_the_level_they_reach_zero_at()
        {
            var note = KillExperience.Standard.NoteFor(20, 10, KillExperience.Standard);

            Assert.Equal(
                "note: the map's war3mapMisc.txt raises MaxHeroLevel to 20 and leaves HeroFactorXP at 80,70,60,50,0, so a hero of level 5 and up gets no experience from kills of creeps (units of Neutral Aggressive, Victim and Extra); set HeroFactorXP in the file to change it",
                note);
        }

        [Theory]
        [InlineData(10, 10)]
        [InlineData(8, 10)]
        public void a_top_level_that_is_not_raised_has_no_note(int level, int standardLevel)
        {
            Assert.Null(KillExperience.Standard.NoteFor(level, standardLevel, KillExperience.Standard));
        }

        [Fact]
        public void changed_factors_have_no_note_whether_or_not_they_reach_zero()
        {
            var whole = KillExperience.Standard with { Factors = new[] { 100f } };
            var other = KillExperience.Standard with { Factors = new[] { 90f, 40f, 0f } };

            Assert.Null(whole.NoteFor(20, 10, KillExperience.Standard));
            Assert.Null(other.NoteFor(20, 10, KillExperience.Standard));
        }

        [Fact]
        public void factors_that_are_the_sets_own_and_never_reach_zero_have_no_note()
        {
            var melee = KillExperience.Standard with { Factors = new[] { 100f } };

            Assert.Null(melee.NoteFor(20, 10, melee));
        }
    }
}
