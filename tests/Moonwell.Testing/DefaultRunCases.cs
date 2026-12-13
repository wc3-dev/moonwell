namespace Moonwell.Testing
{
    /// <summary>
    /// When the constructor of a class that declares a type runs, on .NET and in the game's Lua alike: once for the class when it is
    /// registered, and once for each object made; a read of a default (a unit's Default or TypeDefault, DefaultOf&lt;T&gt;(), a kind
    /// base's own) runs none, whichever read comes first. A class that is never registered has its constructor run once, for the
    /// first read of its default.
    /// </summary>
    public static class DefaultRunCases
    {
        private class ByDefaultFirst : Unit
        {
            public static int Made;

            public ByDefaultFirst()
            {
                Made++;
            }
        }

        private class ByUnitFirst : Unit
        {
            public static int Made;

            public ByUnitFirst()
            {
                Made++;
            }
        }

        private class Base : Unit
        {
            public static int Made;

            public Base()
            {
                Made++;
            }
        }

        private sealed class Under : Base
        {
            public static int UnderMade;

            public Under()
            {
                UnderMade++;
            }
        }

        private class ViewedBase : Unit
        {
            private ViewedFields? view;

            public new ViewedFields Default => view ??= new ViewedFields(this);

            public static ViewedFields KindDefaultOf<T>()
                where T : ViewedBase, new()
            {
                return (ViewedFields)Unit.DefaultOf<T>();
            }

            protected internal override UnitDefault? DeclaredDefault() => Default;
        }

        private sealed class ViewedFields : UnitDefault
        {
            public ViewedFields(Unit owner)
                : base(owner)
            {
            }
        }

        private sealed class Viewed : ViewedBase
        {
            public static int Made;

            public Viewed()
            {
                Made++;
            }
        }

        private sealed class ReadsLater : Unit
        {
            public static int Made;

            public ReadsLater()
            {
                Made++;
                Unit.DefaultOf<ReadLater>();
            }
        }

        private sealed class ReadLater : Unit
        {
            public static int Made;

            public ReadLater()
            {
                Made++;
            }
        }

        private sealed class Unregistered : Unit
        {
            public static int Made;

            public Unregistered()
            {
                Made++;
            }
        }

        private sealed class CountedItem : Item
        {
            public static int Made;

            public CountedItem()
            {
                Made++;
            }
        }

        private sealed class CountedHero : Hero
        {
            public static int Made;

            public CountedHero()
            {
                Made++;
            }
        }

        /// <summary>The default read first, then units: one run for the class, one for each unit.</summary>
        public static void DefaultFirst(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("h0d1");
            ByDefaultFirst.Made = 0;
            ObjectTypes.Unit(type, () => new ByDefaultFirst());
            Expect.Equal(1, ByDefaultFirst.Made, "registering runs it once");

            Expect.Near(0.0f, Unit.DefaultOf<ByDefaultFirst>().MaxLife, "the class's default");
            Expect.Equal(1, ByDefaultFirst.Made, "the class's default runs none");
            var first = Unit.Of(world.NewUnit(type))!;
            Expect.Equal(2, ByDefaultFirst.Made, "a unit runs one");
            Expect.Near(0.0f, first.Default.MaxLife, "a unit's default");
            Expect.Near(0.0f, first.TypeDefault.MaxLife, "a unit's type default");
            Expect.Equal(2, ByDefaultFirst.Made, "the unit's defaults run none");
            Unit.Of(world.NewUnit(type));
            Expect.Equal(3, ByDefaultFirst.Made, "a second unit runs one");
            Expect.Same(Unit.DefaultOf<ByDefaultFirst>(), first.Default, "one default");
            Expect.Equal(3, ByDefaultFirst.Made, "a later read runs none");
        }

        /// <summary>A unit first, then its default read each way.</summary>
        public static void UnitFirst(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("h0d2");
            ByUnitFirst.Made = 0;
            ObjectTypes.Unit(type, () => new ByUnitFirst());
            var unit = Unit.Of(world.NewUnit(type))!;
            Expect.Equal(2, ByUnitFirst.Made, "the registration's run and the unit's");
            Expect.Near(0.0f, unit.TypeDefault.MaxLife, "the type's default");
            Expect.Near(0.0f, unit.Default.MaxLife, "the unit's default");
            Expect.Near(0.0f, Unit.DefaultOf<ByUnitFirst>().MaxLife, "the class's default");
            Expect.Equal(2, ByUnitFirst.Made, "no read ran one");
        }

        /// <summary>A class under a class runs its base's constructor for each of its objects, the registration's included, and a read of either default runs none.</summary>
        public static void DefaultsUnderABase(FakeWorld world)
        {
            var basic = ObjectTypes.FourCC("h0d3");
            var under = ObjectTypes.FourCC("h0d4");
            Base.Made = 0;
            Under.UnderMade = 0;
            ObjectTypes.Unit(basic, () => new Base());
            ObjectTypes.Unit(under, () => new Under());
            Expect.Equal(2, Base.Made, "the base's constructor ran for each registration");
            Expect.Equal(1, Under.UnderMade, "the class under it ran once");

            Expect.Near(0.0f, Unit.DefaultOf<Under>().MaxLife, "the class under it");
            Expect.Near(0.0f, Unit.DefaultOf<Base>().MaxLife, "the base");
            var unit = Unit.Of(world.NewUnit(under))!;
            Expect.Equal(3, Base.Made, "a unit of the class under it runs the base's once");
            Expect.Equal(2, Under.UnderMade, "and its own once");
            Expect.Near(0.0f, unit.Default.MaxLife, "the unit's default");
            Expect.Same(unit.Default, Unit.DefaultOf<Under>(), "the class under it has a default of its own");
            Expect.Equal(3, Base.Made, "no read ran the base's");
            Expect.Equal(2, Under.UnderMade, "no read ran its own");
        }

        /// <summary>A kind base as Moonwell.Objects writes one: its own default, its class's default and the plain Unit's read each run none.</summary>
        public static void DefaultsOfAKindBase(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("h0d5");
            Viewed.Made = 0;
            ObjectTypes.Unit(type, () => new Viewed());
            Expect.Equal(1, Viewed.Made, "registering runs it once");

            Expect.Near(0.0f, ViewedBase.KindDefaultOf<Viewed>().MaxLife, "the class's default with every field");
            var unit = Unit.Of(world.NewUnit(type))!;
            var kind = (Viewed)unit;
            Expect.Equal(2, Viewed.Made, "a unit runs one");
            Expect.Near(0.0f, kind.Default.MaxLife, "the kind base's default");
            Expect.Near(0.0f, ((Unit)kind).Default.MaxLife, "the plain Unit's default");
            Expect.Near(0.0f, unit.TypeDefault.MaxLife, "the type default");
            Expect.Near(0.0f, Unit.DefaultOf<Viewed>().MaxLife, "the plain Unit's class default");
            Expect.Equal(2, Viewed.Made, "no read ran one");
        }

        /// <summary>A constructor that reads the default of a class registered after its own makes that class's one run: the registration of that class makes no other.</summary>
        public static void DefaultReadBeforeItsRegistration(FakeWorld world)
        {
            var first = ObjectTypes.FourCC("h0d6");
            var later = ObjectTypes.FourCC("h0d7");
            ReadsLater.Made = 0;
            ReadLater.Made = 0;
            Runtime.Install(new TestMap(), () =>
            {
                ObjectTypes.Id<ReadsLater>(first);
                ObjectTypes.Id<ReadLater>(later);
                ObjectTypes.Unit(first, () => new ReadsLater());
                ObjectTypes.Unit(later, () => new ReadLater());
            });

            Expect.Equal(1, ReadsLater.Made, "the reading class ran once");
            Expect.Equal(1, ReadLater.Made, "the class read before its registration ran once, for both");
            Unit.Of(world.NewUnit(later));
            Expect.Equal(2, ReadLater.Made, "a unit of it runs one");
            Expect.Near(0.0f, Unit.DefaultOf<ReadLater>().MaxLife, "its default");
            Expect.Equal(2, ReadLater.Made, "the read runs none");
        }

        /// <summary>A class that is never registered has no registration: its constructor runs once, for the first read of its default, from the class or from an object of it.</summary>
        public static void DefaultOfAClassNeverRegistered(FakeWorld world)
        {
            Unregistered.Made = 0;
            Expect.Near(0.0f, Unit.DefaultOf<Unregistered>().MaxLife, "the class's default");
            Expect.Equal(1, Unregistered.Made, "the first read runs one");
            Expect.Near(0.0f, Unit.DefaultOf<Unregistered>().MaxLife, "again");
            Expect.Equal(1, Unregistered.Made, "a later read runs none");
        }

        /// <summary>An item: registered once, made once for each item, and no read of its default runs one.</summary>
        public static void ItemDefaults(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("I0d1");
            CountedItem.Made = 0;
            ObjectTypes.Item(type, () => new CountedItem());
            Expect.Equal(1, CountedItem.Made, "registering runs it once");
            Expect.Equal(0, Item.DefaultOf<CountedItem>().Charges, "the class's default");
            Expect.Equal(1, CountedItem.Made, "the class's default runs none");
            var item = Item.Of(world.NewItem(type))!;
            Expect.Equal(2, CountedItem.Made, "an item runs one");
            Expect.Equal(0, item.Default.Charges, "the item's default");
            Expect.Same(item.Default, Item.DefaultOf<CountedItem>(), "one default");
            Expect.Equal(2, CountedItem.Made, "no read ran one");
        }

        /// <summary>A hero: registered once, made once for each hero, and a level gained or a default read runs none.</summary>
        public static void HeroDefaults(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("H0d1");
            CountedHero.Made = 0;
            ObjectTypes.Unit(type, () => new CountedHero());
            Expect.Equal(1, CountedHero.Made, "registering runs it once");
            var hero = (Hero)Unit.Of(world.NewUnit(type, hero: true))!;
            Expect.Equal(2, CountedHero.Made, "a hero runs one");
            hero.SetLevel(3, false);
            world.Advance(0.1f);
            Expect.Equal(3, hero.Level, "the hero gained levels");
            Expect.Equal(1, hero.Default.Level, "the default's level");
            Expect.Same(hero.Default, Hero.DefaultOf<CountedHero>(), "one default");
            Expect.Equal(2, CountedHero.Made, "no level and no read ran one");
        }
    }
}
