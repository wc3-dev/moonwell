#if !MOONWELL_LUA

namespace Moonwell.Objects
{
    // The groups of the standard classes (generated in Generated/), marked once here: a map's Local.For may read a standard
    // class's field, which gives its declared value, the same on every machine. A field is set only in a constructor, which
    // the build checks (a set anywhere else fails it), and a standard class is never made with new in the game (MW0046).

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Campaign
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Creeps
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Critters
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Demon
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Destructables
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Doodads
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Human
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Items
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Naga
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class NightElf
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Orc
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Other
    {
    }

    /// @CSharpLua.Ignore
    [LocalSafe]
    public static partial class Undead
    {
    }
}

#endif
