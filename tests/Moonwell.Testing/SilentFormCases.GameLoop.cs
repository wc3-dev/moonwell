using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class Mortal : Unit
        {
            public static readonly List<Mortal> Alive = new List<Mortal>();

            public override void OnDeath(Unit? killer) => Alive.Remove(this);
        }

        private static void Fell(Mortal mortal) => mortal.Kill();

        private static void FellTwice(Mortal mortal) => Fell(mortal);

        private static void Muster(FakeWorld world)
        {
            Mortal.Alive.Clear();
            for (var i = 0; i < 4; i++)
            {
                Mortal.Alive.Add((Mortal)Unit.Of(world.NewUnit(ObjectTypes.FourCC("M001")))!);
            }
        }

        /// <summary>A for bounded by a list's Count whose body kills a unit, which removes itself from the list in its OnDeath, reads the bound on every pass.</summary>
        public static void CountLoopKillsInBody(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("M001"), () => new Mortal());
            Muster(world);
            var visits = 0;
            for (var i = 0; i < Mortal.Alive.Count; i++)
            {
                visits++;
                Mortal.Alive[i].Kill();
            }

            Expect.Equal(2, visits, "a kill in the body");

            Muster(world);
            visits = 0;
            for (var i = 0; i < Mortal.Alive.Count; i++)
            {
                visits++;
                FellTwice(Mortal.Alive[i]);
            }

            Expect.Equal(2, visits, "a kill two calls away");

            Muster(world);
            visits = 0;
            var reads = 0.0f;
            for (var i = 0; i < Mortal.Alive.Count; i++)
            {
                visits++;
                reads += Mortal.Alive[i].Life;
            }

            Expect.Equal(4, visits, "a body that only reads");

            Muster(world);
            var own = new List<Mortal>(Mortal.Alive);
            visits = 0;
            for (var i = 0; i < own.Count; i++)
            {
                visits++;
                own[i].Kill();
            }

            Expect.Equal(4, visits, "a list that nothing else reaches");
        }
    }
}