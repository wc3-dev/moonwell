namespace Moonwell.Testing
{
    /// <summary>Cases for a hero replaced by another type: the life and mana are set after the level-up, as the new hero's most has grown by then.</summary>
    public static class ReplaceHeroCases
    {
        private static readonly int Paladin = ObjectTypes.FourCC("Hpal");
        private static readonly int Archmage = ObjectTypes.FourCC("Hamg");

        /// <summary>A hero that comes with 500 life and 300 mana.</summary>
        private sealed class Grown : Hero
        {
            protected override void OnCreated()
            {
                MaxLife = 500.0f;
                Life = 500.0f;
                MaxMana = 300.0f;
                Mana = 300.0f;
            }
        }

        /// <summary>A game component that gives every hero 100 more life and 50 more mana for each level it reaches, as the game's heroes grow.</summary>
        private sealed class Growth : GameComponent
        {
            public override void OnHeroLevelUp(Hero leveledHero, int reachedLevel)
            {
                leveledHero.MaxLife += 100.0f;
                leveledHero.MaxMana += 50.0f;
            }
        }

        /// <summary>A level 3 hero at half life and mana, replaced by one that grows with levels: Relative ends at the half of the grown most, Absolute at the old numbers when the grown most holds them, Maximum at the grown most.</summary>
        public static void StateAfterLevelUp(FakeWorld world)
        {
            ObjectTypes.Unit(Archmage, () => new Grown());
            Game.Instance.Add(new Growth());
            foreach (var state in new[] { ReplaceState.Relative, ReplaceState.Absolute, ReplaceState.Maximum })
            {
                var old = (Hero)Unit.Of(world.NewUnit(Paladin, 1, true))!;
                old.SetLevel(3, false);
                old.MaxLife = 700.0f;
                old.Life = 350.0f;
                old.MaxMana = 300.0f;
                old.Mana = 150.0f;
                var made = (Hero)old.Replace(Archmage, Game.Instance, state)!;
                Expect.Equal(3, made.Level, "the level goes across: " + state);
                Expect.Near(700.0f, made.MaxLife, "the new hero's most has grown with the levels: " + state);
                if (state == ReplaceState.Relative)
                {
                    Expect.Near(350.0f, made.Life, "half of the grown most, as the old had half: " + state);
                    Expect.Near(200.0f, made.Mana, "half of the grown mana: " + state);
                }
                else if (state == ReplaceState.Absolute)
                {
                    Expect.Near(350.0f, made.Life, "the old life, not held to the level 1 most: " + state);
                    Expect.Near(150.0f, made.Mana, "the old mana: " + state);
                }
                else
                {
                    Expect.Near(700.0f, made.Life, "the grown most: " + state);
                    Expect.Near(400.0f, made.Mana, "the grown most mana: " + state);
                }
            }
        }
    }
}
