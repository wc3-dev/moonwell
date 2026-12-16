using System.ComponentModel;

namespace Moonwell
{
    /// <summary>
    /// The values a unit type declares, read apart from any unit: <c>unit.Default</c>, <c>unit.TypeDefault</c> and
    /// <c>Unit.DefaultOf&lt;T&gt;()</c> give one. It is values only (the live unit's members are always the live unit's), the
    /// same whatever the unit's are now and once it is gone, and there is one for each type. For a type no class of the map
    /// declares it reads the type as World Editor made it. The standard classes of <c>Moonwell.Objects</c> give a
    /// <c>StandardUnit.Fields</c>, which has every field of the kind and which a declared class's constructor sets
    /// (<c>Default.Name = "Champion"</c>); here only the eight a unit also has live are read.
    /// </summary>
    [LocalSafe]
    public class UnitDefault
    {
        internal readonly Unit? owner;
        internal readonly int typeId;

        /// <summary>The default of a type no class of the map declares, read from its type id.</summary>
        internal UnitDefault(int typeId)
        {
            this.typeId = typeId;
        }

        /// <summary>The default of a declared class, made by the class's own object, whose constructor puts the values.</summary>
        /// <param name="owner">The unit the class's constructor runs on.</param>
        protected UnitDefault(Unit owner)
        {
            this.owner = owner;
        }

        /// <summary>Whether two reads give the default of one class: the same object, or defaults made for objects of the same class (each object of a standard class has its own view of the class's values, which are the same). In the game a class's default is one object.</summary>
        public static bool operator ==(UnitDefault? left, UnitDefault? right)
        {
            return object.ReferenceEquals(left, right) || (left is not null && right is not null && left.owner != null && right.owner != null && Names.TypeOf(left.owner) == Names.TypeOf(right.owner));
        }

        /// <summary>Whether two reads give the defaults of different classes.</summary>
        public static bool operator !=(UnitDefault? left, UnitDefault? right)
        {
            return !(left == right);
        }

        /// <summary>As ==: the same class's default.</summary>
        public override bool Equals(object? obj)
        {
            return obj is UnitDefault other && this == other;
        }

        /// <summary>One value for the defaults of one class, so a default is a key of a dictionary as the class's default is.</summary>
        public override int GetHashCode()
        {
            return owner != null ? Names.TypeOf(owner).GetHashCode() : base.GetHashCode();
        }

        /// <summary>The id of the type: the id of the unit a default of a class belongs to, else, while its constructor runs, the id its class is registered with, else 0.</summary>
        public int TypeId => owner != null ? owner.DeclaredTypeId : typeId;

        /// <summary>The most life a unit of the type starts with (uhpm); for a hero, with its strength's life added, as it starts.</summary>
        public float MaxLife => DeclaredValue<int>("uhpm");

        /// <summary>The most mana a unit of the type starts with (umpm); for a hero, with its intelligence's mana added.</summary>
        public float MaxMana => DeclaredValue<int>("umpm");

        /// <summary>The mana a unit of the type starts with (umpi); for a hero, with its intelligence's mana added.</summary>
        public float Mana => DeclaredValue<int>("umpi");

        /// <summary>The level of a unit of the type (ulev); 1 for a hero, whose level is not declared.</summary>
        public int Level => this is HeroDefault ? 1 : DeclaredValue<int>("ulev");

        /// <summary>The size of the model as a factor of its normal size (usca). For a type no class declares it is the Reforged value, whatever the machine's graphics mode: a footman's is 0.8 here, and its unit reads 1.0 in Classic; with <c>StockAssets.Classic</c> it is the Classic value (1.0), which the build writes into the map's object files.</summary>
        public float Scale => DeclaredValue<float>("usca");

        /// <summary>How high a unit of the type flies above the ground (umvh).</summary>
        public float FlyHeight => DeclaredValue<float>("umvh");

        /// <summary>The name of the type (unam); empty for a type the build's table does not hold.</summary>
        public string Name => DeclaredValue<string>("unam") ?? string.Empty;

        /// <summary>The icon of the type (uico); empty for a type the build's table does not hold.</summary>
        public string Icon => DeclaredValue<string>("uico") ?? string.Empty;

        /// <summary>The value the type declares for a field: here, what the build wrote for the map; the classes of <c>Moonwell.Objects</c> read their own declared values on .NET.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual T DeclaredValue<T>(string field)
        {
            return TypeValues.Read<T>(TypeId, field);
        }
    }

    /// <summary>The values a hero type declares: a <see cref="UnitDefault"/> with the base attributes, which a hero has live too.</summary>
    [LocalSafe]
    public class HeroDefault : UnitDefault
    {
        /// <summary>The default of a hero type no class of the map declares, read from its type id.</summary>
        internal HeroDefault(int typeId)
            : base(typeId)
        {
        }

        /// <summary>The default of a declared class, made by the class's own object.</summary>
        /// <param name="owner">The hero the class's constructor runs on.</param>
        protected HeroDefault(Hero owner)
            : base(owner)
        {
        }

        /// <summary>The base strength a hero of the type starts with (ustr).</summary>
        public int Strength => DeclaredValue<int>("ustr");

        /// <summary>The base agility a hero of the type starts with (uagi).</summary>
        public int Agility => DeclaredValue<int>("uagi");

        /// <summary>The base intelligence a hero of the type starts with (uint).</summary>
        public int Intelligence => DeclaredValue<int>("uint");
    }

    /// <summary>
    /// The values an item type declares, read apart from any item: <c>item.Default</c> and <c>Item.DefaultOf&lt;T&gt;()</c>
    /// give one. Values only, one for each type, the same whatever the item's are now and once it is gone.
    /// </summary>
    [LocalSafe]
    public class ItemDefault
    {
        internal readonly Item? owner;
        internal readonly int typeId;

        /// <summary>The default of a type no class of the map declares, read from its type id.</summary>
        internal ItemDefault(int typeId)
        {
            this.typeId = typeId;
        }

        /// <summary>The default of a declared class, made by the class's own object, whose constructor puts the values.</summary>
        /// <param name="owner">The item the class's constructor runs on.</param>
        protected ItemDefault(Item owner)
        {
            this.owner = owner;
        }

        /// <summary>Whether two reads give the default of one class: the same object, or defaults made for objects of the same class (each object of a standard class has its own view of the class's values, which are the same). In the game a class's default is one object.</summary>
        public static bool operator ==(ItemDefault? left, ItemDefault? right)
        {
            return object.ReferenceEquals(left, right) || (left is not null && right is not null && left.owner != null && right.owner != null && Names.TypeOf(left.owner) == Names.TypeOf(right.owner));
        }

        /// <summary>Whether two reads give the defaults of different classes.</summary>
        public static bool operator !=(ItemDefault? left, ItemDefault? right)
        {
            return !(left == right);
        }

        /// <summary>As ==: the same class's default.</summary>
        public override bool Equals(object? obj)
        {
            return obj is ItemDefault other && this == other;
        }

        /// <summary>One value for the defaults of one class, so a default is a key of a dictionary as the class's default is.</summary>
        public override int GetHashCode()
        {
            return owner != null ? Names.TypeOf(owner).GetHashCode() : base.GetHashCode();
        }

        /// <summary>The id of the type: the id of the item a default of a class belongs to, else, while its constructor runs, the id its class is registered with, else 0.</summary>
        public int TypeId => owner != null ? owner.DeclaredTypeId : typeId;

        /// <summary>The charges an item of the type starts with (iuse).</summary>
        public int Charges => DeclaredValue<int>("iuse");

        /// <summary>The name of the type (unam); empty for a type the build's table does not hold.</summary>
        public string Name => DeclaredValue<string>("unam") ?? string.Empty;

        /// <summary>The value the type declares for a field: here, what the build wrote for the map; the classes of <c>Moonwell.Objects</c> read their own declared values on .NET.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual T DeclaredValue<T>(string field)
        {
            return TypeValues.Read<T>(TypeId, field);
        }
    }

    /// <summary>The values the world holds for a type id: what the build wrote for the map (<c>MoonwellTypeValues</c>), in the simulation what the world was given.</summary>
    internal static class TypeValues
    {
        /// <summary>The value of a field of a type, the type's default value when the world has none.</summary>
        internal static T Read<T>(int typeId, string field)
        {
            // The build has no world; the classes it reads override the hook.
#if MOONWELL_LUA
            if (Runtime.World == null)
#else
            if (!Runtime.HasWorld)
#endif
            {
                return default(T)!;
            }

            var value = Runtime.World.TypeValue(typeId, field);
            return value == null ? default(T)! : (T)value;
        }
    }
}
