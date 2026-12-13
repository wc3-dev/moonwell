namespace Moonwell.Testing
{
    /// <summary>Cases of a unit's scale on a machine whose graphics mode gives the game another scale for a type than Moonwell's data holds.</summary>
    public static class ScaleCases
    {
        private sealed class ScaledUnit : Unit
        {
        }

        private sealed class InheritingUnit : Unit
        {
        }

        private sealed class ScaledHero : Hero
        {
        }

        /// <summary>An unset scale reads the data's value outside Local.For and the machine's own inside it, whichever is read first, and a first read inside keeps nothing.</summary>
        public static void UnsetReadOutsideAndInside(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("hfoo");
            world.SetTypeValue(type, "usca", 0.8f);
            world.SetMachineScale(type, 1.0f);
            var first = Unit.Of(world.NewUnit(type))!;
            var second = Unit.Of(world.NewUnit(type))!;
            var inside = 0.0f;
            Local.For(Player.Get(0), () => inside = first.Scale);
            Expect.Near(1.0f, inside, "the machine's own scale inside Local.For");
            Expect.Near(0.8f, first.Scale, "the data's scale outside, read after one inside");
            Expect.Near(0.8f, second.Scale, "the data's scale outside, read first");
            Expect.Near(0.8f, second.Default.Scale, "what Default reads");
        }

        /// <summary>Scale *= 1.5 gives the data's value times 1.5, and every machine the same number.</summary>
        public static void ScaledByAFactor(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("hfoo");
            world.SetTypeValue(type, "usca", 0.8f);
            world.SetMachineScale(type, 1.0f);
            var unit = Unit.Of(world.NewUnit(type))!;
            unit.Scale *= 1.5f;
            Expect.Near(1.2f, unit.Scale, "the scale after");
            Expect.Near(1.2f, world.ScaleOf(unit.Handle!), "the game's scale");
        }

        /// <summary>A set scale is read as set, outside Local.For and inside it.</summary>
        public static void SetThenRead(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("hfoo");
            world.SetTypeValue(type, "usca", 0.8f);
            world.SetMachineScale(type, 1.0f);
            var unit = Unit.Of(world.NewUnit(type))!;
            unit.Scale = 2.0f;
            var inside = 0.0f;
            Local.For(Player.Get(0), () => inside = unit.Scale);
            Expect.Near(2.0f, unit.Scale, "outside Local.For");
            Expect.Near(2.0f, inside, "inside Local.For");
        }

        /// <summary>A class that declares its scale reads it; a class that declares none reads its base's data; a type the data holds no scale of reads 1.</summary>
        public static void DeclaredAndInherited(FakeWorld world)
        {
            var own = ObjectTypes.FourCC("h0s1");
            var inherited = ObjectTypes.FourCC("h0s2");
            var unknown = ObjectTypes.FourCC("h0s3");
            ObjectTypes.Unit(own, () => new ScaledUnit());
            ObjectTypes.Unit(inherited, () => new InheritingUnit());
            world.SetTypeValue(own, "usca", 1.5f);
            world.SetTypeValue(inherited, "usca", 0.8f);
            world.SetMachineScale(own, 1.0f);
            world.SetMachineScale(inherited, 1.0f);
            var a = Unit.Of(world.NewUnit(own))!;
            var b = Unit.Of(world.NewUnit(inherited))!;
            var c = Unit.Of(world.NewUnit(unknown))!;
            var inside = 0.0f;
            Local.For(Player.Get(0), () => inside = b.Scale);
            Expect.Near(1.5f, a.Scale, "the class's own scale");
            Expect.Near(0.8f, b.Scale, "the base's scale");
            Expect.Near(1.0f, inside, "the machine's own inside Local.For");
            Expect.Near(1.0f, c.Scale, "a type with no scale in the data");
        }

        /// <summary>A hero reads the data's scale as a unit does.</summary>
        public static void HeroScale(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("H0s1");
            ObjectTypes.Unit(type, () => new ScaledHero());
            world.SetTypeValue(type, "usca", 0.935f);
            world.SetMachineScale(type, 1.0f);
            var hero = (Hero)Unit.Of(world.NewUnit(type, hero: true))!;
            var inside = 0.0f;
            Local.For(Player.Get(0), () => inside = hero.Scale);
            Expect.Near(1.0f, inside, "inside Local.For");
            Expect.Near(0.935f, hero.Scale, "outside Local.For");
            hero.Scale *= 1.5f;
            Expect.Near(1.4025f, hero.Scale, "after a factor");
        }
    }
}
