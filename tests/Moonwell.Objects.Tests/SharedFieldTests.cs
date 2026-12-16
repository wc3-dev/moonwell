namespace Moonwell.Objects.Tests
{
    /// <summary>A kind base whose fields have the names of live members: they are properties of its <c>Fields</c> like any other, with rules of their own.</summary>
    public class LiveNamedBase : Moonwell.Unit
    {
        private Declared? declared;

        private Fields? defaults;

        internal Declared Store => declared ??= new Declared(this);

        public new Fields Default => defaults ??= new Fields(this);

        public IReadOnlyDictionary<string, object?> Declared => Store.Values;

        public class Fields : Moonwell.UnitDefault
        {
            internal Fields(LiveNamedBase owner)
                : base(owner)
            {
                Owner = owner;
            }

            internal LiveNamedBase Owner { get; }

            internal Declared Store => Owner.Store;

            protected override T DeclaredValue<T>(string field)
            {
                return Store.Get<T>(Owner, field);
            }

            [Field("uhpm", Label = "Hit Points Maximum (Base)")]
            [Limits(1, 500000)]
            public new float MaxLife
            {
                get { return Store.Get<int>(Owner, "uhpm"); }
                set { Store.Put("uhpm", (int)value); }
            }

            [Field("unam", Label = "Name")]
            [Required]
            public new string Name
            {
                get { return Store.Get<string>(Owner, "unam"); }
                set { Store.Put("unam", value); }
            }

            [Field("usca", Label = "Scale Projectile")]
            [Limits(0.1, 10)]
            [NonNegative]
            public new float Scale
            {
                get { return Store.Get<float>(Owner, "usca"); }
                set { Store.Put("usca", value); }
            }

            public void Set(string field, object value)
            {
                Store.Put(field, value);
            }
        }
    }

    public class Colossus : LiveNamedBase
    {
        public Colossus()
        {
            Default.Set("uhpm", 600000);
        }
    }

    [BeyondLimits("MaxLife")]
    public class LiftedColossus : LiveNamedBase
    {
        public LiftedColossus()
        {
            Default.Set("uhpm", 600000);
        }
    }

    [BeyondLimits("MaxLife")]
    public class LiftedBase : LiveNamedBase
    {
    }

    public class InheritedLift : LiftedBase
    {
        public InheritedLift()
        {
            Default.Set("uhpm", 700000);
        }
    }

    [BeyondLimits("MaxMana")]
    public class WrongLiftColossus : LiveNamedBase
    {
        public WrongLiftColossus()
        {
            Default.Set("uhpm", 600000);
        }
    }

    public class UnnamedColossus : LiveNamedBase
    {
        public UnnamedColossus()
        {
            Default.Set("unam", string.Empty);
        }
    }

    [BeyondLimits("Scale")]
    public class NegativeScale : LiveNamedBase
    {
        public NegativeScale()
        {
            Default.Set("usca", -1f);
        }
    }

    public class PutByName : LiveNamedBase
    {
        public PutByName()
        {
            Default.MaxLife = 600000;
        }
    }

    public class Mystic : TestUnitBase
    {
        public Mystic()
        {
            Default.Set("umpm", 50);
        }
    }

    public class Archmage : TestUnitBase
    {
        public Archmage()
        {
            Default.Set("umpm", 200000);
        }
    }

    [Collection(StandardValuesCollection.Name)]
    public class SharedFieldTests
    {
        [Fact]
        public void a_field_a_live_member_shares_its_name_with_names_its_property_when_out_of_its_limits()
        {
            var error = Assert.Throws<FieldRuleException>(() => new Colossus());

            Assert.Equal("Colossus.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it", error.Message);
            Assert.Equal("Colossus.MaxLife", error.Property);
            Assert.Equal("uhpm", error.FieldId);
            Assert.Equal("Hit Points Maximum (Base)", error.Label);
            Assert.Equal("600000", error.Value);
            Assert.Equal("1 to 500000; [BeyondLimits] goes past it", error.Allowed);
        }

        [Fact]
        public void a_put_by_the_property_is_checked_as_a_put_by_id_is()
        {
            Assert.Equal("PutByName.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it", Assert.Throws<FieldRuleException>(() => new PutByName()).Message);
        }

        [Fact]
        public void beyond_limits_by_member_name_lifts_the_field()
        {
            Assert.Equal(600000, new LiftedColossus().Declared["uhpm"]);
            Assert.Equal(700000, new InheritedLift().Declared["uhpm"]);
        }

        [Fact]
        public void beyond_limits_lifts_only_the_member_it_names()
        {
            var error = Assert.Throws<FieldRuleException>(() => new WrongLiftColossus());

            Assert.Equal("WrongLiftColossus.MaxLife is 600000; Hit Points Maximum (Base) (uhpm) allows 1 to 500000; [BeyondLimits] goes past it", error.Message);
        }

        [Fact]
        public void set_by_id_reaches_the_field()
        {
            var mystic = new Mystic();

            Assert.Equal(50, mystic.Declared["umpm"]);
            Assert.IsType<int>(mystic.Declared["umpm"]);
        }

        [Fact]
        public void a_field_on_a_base_class_is_checked_in_a_subclass()
        {
            var error = Assert.Throws<FieldRuleException>(() => new Archmage());

            Assert.Equal("Archmage.MaxMana is 200000; Mana Maximum (umpm) allows 0 to 100000; [BeyondLimits] goes past it", error.Message);
        }

        [Fact]
        public void a_field_carries_required_and_non_negative()
        {
            Assert.Equal("UnnamedColossus.Name is \"\"; Name (unam) allows any text that is not empty", Assert.Throws<FieldRuleException>(() => new UnnamedColossus()).Message);

            Assert.Equal(-1f, new NegativeScale().Declared["usca"]);
        }

        [Fact]
        public void a_field_is_a_field_of_its_class_for_a_put_by_id()
        {
            var held = new Dictionary<string, Type> { ["umpm"] = typeof(int) };

            Assert.Equal(50, FieldChecks.Value("TestUnitBase", held, new Mystic(), "umpm", 50));

            var other = Assert.Throws<ArgumentException>(() => FieldChecks.Value("LiveNamedBase", held, new LiveNamedBase(), "umpm", 50));
            Assert.Contains("has no field umpm, which other abilities have", other.Message);
        }
    }
}
