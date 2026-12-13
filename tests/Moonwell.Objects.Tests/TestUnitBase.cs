namespace Moonwell.Objects.Tests
{
    /// <summary>A kind base written by hand, in the pattern the generated kind bases follow: a nested <c>Fields</c> the class's <c>Default</c> gives.</summary>
    public class TestUnitBase : Moonwell.Unit
    {
        private Declared? declared;

        private Fields? defaults;

        /// <summary>The declared values of this object, created on first use.</summary>
        internal Declared Store => declared ??= new Declared(this);

        /// <summary>The values of the type, which the class's constructor sets.</summary>
        public new Fields Default => defaults ??= new Fields(this);

        /// <summary>The values of the declared class, as put so far.</summary>
        public IReadOnlyDictionary<string, object?> Declared => Store.Values;

        /// <summary>Makes a list of per-level values.</summary>
        protected static Levels<T> Levels<T>(params T[] values)
        {
            return new Levels<T>(values);
        }

        /// <summary>Makes per-level values from a formula of the level.</summary>
        protected static Levels<T> PerLevel<T>(Func<int, T> formula)
        {
            return new Levels<T>(formula);
        }

        /// <summary>The default of the class, which reads and puts the declared values.</summary>
        public class Fields : Moonwell.UnitDefault
        {
            /// <summary>Makes the values of an object.</summary>
            internal Fields(TestUnitBase owner)
                : base(owner)
            {
                Owner = owner;
            }

            /// <summary>The object whose values these are.</summary>
            internal TestUnitBase Owner { get; }

            /// <summary>The object's declared values.</summary>
            internal Declared Store => Owner.Store;

            /// <summary>The value the type declares for a field, which the core's members read.</summary>
            protected override T DeclaredValue<T>(string field)
            {
                return Store.Get<T>(Owner, field);
            }

            /// <summary>The most life, which a hero would read as a total.</summary>
            [Field("uhpm", Label = "Hit Points Maximum (Base)")]
            [Limits(1, 500000)]
            public new float MaxLife
            {
                get { return Store.Get<int>(Owner, "uhpm"); }
                set { Store.Put("uhpm", (int)value); }
            }

            /// <summary>The most mana.</summary>
            [Field("umpm", Label = "Mana Maximum")]
            [Limits(0, 100000)]
            public new float MaxMana
            {
                get { return Store.Get<int>(Owner, "umpm"); }
                set { Store.Put("umpm", (int)value); }
            }

            /// <summary>The damage of each attack level.</summary>
            [Field("uatk")]
            public Levels<float> Damage
            {
                get { return Store.GetLevels<float>(Owner, "uatk"); }
                set { Store.Put("uatk", value); }
            }

            /// <summary>The units this one can train.</summary>
            [Field("utra")]
            public ObjectList<Moonwell.Unit> Trains
            {
                get { return Store.GetList<Moonwell.Unit>(Owner, "utra"); }
            }

            /// <summary>The unit this one upgrades to.</summary>
            [Field("uupt")]
            public ObjectRef<Moonwell.Unit> UpgradesTo
            {
                get { return Store.GetRef<Moonwell.Unit>("uupt"); }
            }

            /// <summary>Puts a value by its field id.</summary>
            public void Set(string field, object value)
            {
                Store.Put(field, value);
            }

            /// <summary>Puts the value of one level by its field id.</summary>
            public void Set(string field, int level, object value)
            {
                Store.PutLevel(field, level, value);
            }
        }
    }
}
