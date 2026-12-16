using System.Collections.Generic;
using System.Linq;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private struct Pip
        {
            public int X;

            public Pip(int x)
            {
                X = x;
            }

            public void Bump() => X += 10;
        }

        private static void BumpIt(Pip pip) => pip.Bump();

        /// <summary>A struct that is changed in place is copied with its collection, and a method that changes it changes a copy when it is called on an element of a List, a foreach variable or what a call gives back.</summary>
        public static void StructCopies(FakeWorld world)
        {
            var list = new List<Pip> { new Pip(1), new Pip(2) };

            var array = list.ToArray();
            array[0].X = 9;
            Expect.Equal(1, list[0].X, "ToArray holds copies");

            var spread = new Pip[] { new Pip(0) };
            Pip[] joined = [.. list, .. spread];
            joined[1].X = 8;
            Expect.Equal(2, list[1].X, "[.. list] holds copies");

            var made = new List<Pip>(list);
            made[0] = new Pip(5);
            Expect.Equal(1, list[0].X, "a List made of a List");

            array[1].Bump();
            Expect.Equal(12, array[1].X, "an array's element is changed in place");

            list[0].Bump();
            Expect.Equal(1, list[0].X, "a List's element is a copy");

            foreach (var pip in list)
            {
                pip.Bump();
            }

            Expect.Equal(1, list[0].X, "a foreach variable is a copy");

            list.First().Bump();
            Expect.Equal(1, list[0].X, "what a call gives back is a copy");

            list.ForEach(BumpIt);
            Expect.Equal(1, list[0].X, "a named method given to ForEach gets copies");
            Expect.Equal(2, list[1].X, "the second too");
        }
    }
}