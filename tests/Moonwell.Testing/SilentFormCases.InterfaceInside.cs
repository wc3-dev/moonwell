namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class Door : Door.IOpen
        {
            public interface IOpen
            {
                string Open();
            }

            public string Open() => "open";

            public sealed class Handle : IOpen
            {
                public string Open() => "handle";
            }
        }

        private struct Latch : Latch.ILock
        {
            public interface ILock
            {
                string Lock();
            }

            public string Lock() => "lock";
        }

        /// <summary>A type that implements an interface declared inside it, and a type nested in it that does too.</summary>
        public static void InterfaceDeclaredInside(FakeWorld world)
        {
            Door.IOpen door = new Door();
            Door.IOpen handle = new Door.Handle();
            Latch.ILock latch = new Latch();
            Expect.Equal("open", door.Open(), "a class with its own interface");
            Expect.Equal("handle", handle.Open(), "a nested class that implements it");
            Expect.Equal("lock", latch.Lock(), "a struct with its own interface");
        }
    }
}
