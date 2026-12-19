#if !MOONWELL_LUA

using System;

namespace Moonwell.Objects
{
    /// <summary>
    /// Lets a declared class put values past World Editor's limits on the properties it names
    /// (<c>[BeyondLimits(nameof(Fields.MaxLife))]</c> on a class deriving a standard unit; the property is on the nested
    /// <c>Fields</c> class, so <c>nameof(MaxLife)</c> alone is CS0103 there, and the plain string <c>"MaxLife"</c> compiles too):
    /// <see cref="LimitsAttribute"/>, <see cref="MaxLengthAttribute"/> and
    /// <see cref="MaxEntriesAttribute"/> and <see cref="NonNegativeAttribute"/>. It never lifts
    /// <see cref="RequiredAttribute"/> or a choice that is no value of its enum. A class inherits the names its base
    /// classes give.
    /// </summary>
    /// @CSharpLua.Ignore
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    public sealed class BeyondLimitsAttribute : Attribute
    {
        /// <summary>The names of the properties whose limits are lifted.</summary>
        public string[] Properties { get; }

        /// <summary>Lifts the limits of the properties with these names.</summary>
        public BeyondLimitsAttribute(params string[] properties)
        {
            Properties = properties;
        }
    }
}

#endif
