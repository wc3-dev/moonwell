using System;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        /// <summary>An enum or a char cast to Enum, IComparable or object, and a nullable one, is written by its name or letter where the cast is joined, put in a hole or asked for ToString.</summary>
        public static void EnumAndCharCastToBox(FakeWorld world)
        {
            var kind = DoorKind.Shut;
            DoorKind? maybe = DoorKind.Shut;
            DoorKind? none = null;
            var letter = 'k';
            Expect.Equal("x Shut", "x " + (object)kind, "an enum cast to object, joined");
            Expect.Equal("x Shut", "x " + (Enum)kind, "cast to Enum, joined");
            Expect.Equal("x Shut", "x " + (IComparable)kind, "cast to IComparable, joined");
            Expect.Equal("x Shut", $"x {(object)kind}", "in a hole");
            Expect.Equal("x Shut", "x " + (object?)maybe, "a nullable cast to object");
            Expect.Equal("x ", "x " + (object?)none, "a null one");
            Expect.Equal("Shut", ((object)kind).ToString(), "ToString of an enum cast to object");
            Expect.Equal("Shut", ((Enum)kind).ToString(), "ToString of an enum cast to Enum");
            Expect.Equal("x k", "x " + (object)letter, "a char cast to object");
            Expect.Equal("x k", $"x {(IComparable)letter}", "a char cast to IComparable, in a hole");
        }
    }
}
