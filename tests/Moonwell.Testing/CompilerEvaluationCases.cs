using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for C# that CSharp.lua wrote wrong until the fork's 2.0.4-moonwell.48 (C133 to C137): a struct's == with a
    /// null, the object and index of ++ and a compound assignment, a string's starting text with a null set, a get-only
    /// auto-property set in its constructor, and a call to a partial method nobody implements.
    /// </summary>
    public static class CompilerEvaluationCases
    {
        /// <summary>A struct whose == takes a string, which can be null, so <c>tag == null</c> calls it.</summary>
        private readonly struct Tag
        {
            private readonly int length;

            public Tag(int length)
            {
                this.length = length;
            }

            public static bool operator ==(Tag a, string? b) => a.length == (b == null ? 0 : b.Length);

            public static bool operator !=(Tag a, string? b) => !(a == b);

            public override bool Equals(object? obj) => obj is Tag other && other.length == length;

            public override int GetHashCode() => length;
        }

        /// <summary>A class with a count, the object of a compound assignment.</summary>
        private sealed class Counter
        {
            public int N;
        }

        /// <summary>A class that counts the calls to its getter-like method.</summary>
        private sealed class Source
        {
            public int Calls;

            public Counter Counter = new Counter();

            public Counter Get()
            {
                Calls++;
                return Counter;
            }

            public string Key()
            {
                Calls++;
                return "k" + Calls;
            }
        }

        /// <summary>Members with a starting text, which a map may set to null.</summary>
        private sealed class Note
        {
            public string? Text = "none";

            public string? Label { get; set; } = "none";
        }

        private abstract class Shape
        {
            public abstract string Name { get; }
        }

        private sealed class Square : Shape
        {
            public override string Name { get; }

            public Square(string name)
            {
                Name = name;
            }
        }

        private sealed partial class Hooked
        {
            public int Made;

            public int Run()
            {
                Notify(Make());
                return Made;
            }

            private int Make()
            {
                Made++;
                return Made;
            }

            partial void Notify(int value);
        }

        /// <summary>A struct's == with a string parameter is called with the null: <c>tag == null</c> and <c>tag != null</c>.</summary>
        public static void StructEqualsNull(FakeWorld world)
        {
            var empty = new Tag(0);
            var some = new Tag(3);
            Expect.Equal(true, empty == null, "an empty tag == null");
            Expect.Equal(false, empty != null, "an empty tag != null");
            Expect.Equal(false, some == null, "a tag of 3 == null");
            Expect.Equal(true, some != null, "a tag of 3 != null");
            Expect.Equal(true, some == "abc", "a tag of 3 == a text of 3");
        }

        /// <summary>The object and the index of ++ and of a compound assignment run once.</summary>
        public static void CompoundTargetOnce(FakeWorld world)
        {
            var source = new Source();
            var map = new Dictionary<string, int> { ["k1"] = 5, ["k2"] = 7 };
            map[source.Key()]++;
            Expect.Equal(1, source.Calls, "the key of map[Key()]++ is made once");
            Expect.Equal(6, map["k1"], "the first key is raised");
            Expect.Equal(7, map["k2"], "the second key is left alone");

            source.Get().N += 2;
            source.Get().N++;
            Expect.Equal(3, source.Calls, "the object of += and ++ is taken once each");
            Expect.Equal(3, source.Counter.N, "the count is 2 and 1 more");
        }

        /// <summary>A string member with a starting text can be set to null: <c>x == null</c> is then true.</summary>
        public static void StringStartingTextSetToNull(FakeWorld world)
        {
            var note = new Note();
            Expect.Equal("none", note.Text, "the field starts with its text");
            Expect.Equal("none", note.Label, "the property starts with its text");
            note.Text = null;
            note.Label = null;
            Expect.Equal(true, note.Text == null, "the field set to null is null");
            Expect.Equal(true, note.Label == null, "the property set to null is null");
            var made = new Note { Text = null };
            Expect.Equal(true, made.Text == null, "an initializer's null is null");
            Expect.Equal("none", made.Label, "the other member keeps its text");
        }

        /// <summary>A get-only auto-property that overrides an abstract one is set in its constructor.</summary>
        public static void GetOnlyOverrideSetInConstructor(FakeWorld world)
        {
            Shape shape = new Square("square");
            Expect.Equal("square", shape.Name, "the name read through the abstract property");
            Expect.Equal("square", new Square("square").Name, "the name read through the class");
        }

        /// <summary>A call to a partial method nobody implements is dropped, with its arguments.</summary>
        public static void PartialCallDropped(FakeWorld world)
        {
            var hooked = new Hooked();
            Expect.Equal(0, hooked.Run(), "the argument of the dropped call did not run");
        }
    }
}
