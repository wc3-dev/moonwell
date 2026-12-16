using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private record Coin(int Value) : IEquatable<int>
        {
            public bool Equals(int other) => Value == other;
        }

        private sealed class Cell : IEquatable<Cell>, IEquatable<int>
        {
            public int V;

            public bool Equals(Cell? other) => other != null && V == other.V;

            public bool Equals(int other) => V == other;

            public override bool Equals(object? obj) => obj is Cell c && Equals(c);

            public override int GetHashCode() => V;
        }

        private sealed class Tally : IEquatable<int>, IEquatable<string>
        {
            public int V;

            public bool Equals(int other) => V == other;

            public bool Equals(string? other) => V.ToString() == other;
        }

        /// <summary>A record or a class that also implements IEquatable of a number or text keeps its own comparison for each type: an Equals of an equal record through IEquatable of the record was false.</summary>
        public static void EqualsOfOtherTypes(FakeWorld world)
        {
            IEquatable<Coin> asCoin = new Coin(1);
            IEquatable<int> asInt = new Coin(1);
            Expect.True(asCoin.Equals(new Coin(1)), "an equal record through IEquatable of the record");
            Expect.True(!asCoin.Equals(new Coin(2)), "a different record");
            Expect.True(asInt.Equals(1), "the number through IEquatable<int>");
            Expect.True(!asInt.Equals(2), "another number");
            Expect.True(new Coin(1).Equals(1) && new Coin(1).Equals(new Coin(1)), "both from the record");
            Expect.True(new Coin(1).Equals((object)new Coin(1)), "as an object");
            Expect.True(new HashSet<Coin> { new Coin(1) }.Contains(new Coin(1)), "in a set");

            var c1 = new Cell { V = 1 };
            IEquatable<Cell> cellEq = c1;
            IEquatable<int> intEq = c1;
            Expect.True(cellEq.Equals(new Cell { V = 1 }), "a class through IEquatable of the class");
            Expect.True(!cellEq.Equals(new Cell { V = 2 }), "a different one");
            Expect.True(!cellEq.Equals(null), "null");
            Expect.True(intEq.Equals(1) && !intEq.Equals(2), "the class through IEquatable<int>");
            Expect.True(c1.Equals(1) && c1.Equals(new Cell { V = 1 }) && c1.Equals((object)new Cell { V = 1 }), "from the class");
            Expect.True(new HashSet<Cell> { c1 }.Contains(new Cell { V = 1 }), "in a set");

            var tally = new Tally { V = 3 };
            Expect.True(tally.Equals(3) && tally.Equals("3") && !tally.Equals("4"), "a number and a text");
            Expect.True(((IEquatable<int>)tally).Equals(3) && !((IEquatable<string>)tally).Equals("4"), "through each interface");
        }
    }
}
