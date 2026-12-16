using System;

namespace Moonwell.Objects
{
    /// <summary>Keeps the build quiet about a declared class that no other object lists, no code names and the map places none of: kept for later, or used in a way the build doesn't see. On a base class or an interface it counts for each class that derives from or implements it.</summary>
    /// @CSharpLua.Ignore
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
    public sealed class AllowUnusedAttribute : Attribute
    {
    }
}
