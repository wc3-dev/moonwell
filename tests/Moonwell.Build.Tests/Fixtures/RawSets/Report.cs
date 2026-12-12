using Moonwell;

// The analyzer rejects new of these classes (MW0046); the Lua test shows that making them in the script stops nothing.
#pragma warning disable MW0046

namespace Objects
{
    public sealed class Report : GameComponent
    {
        public static string Made()
        {
            new Declares();
            new Runs();
            return "made " + Runs.Made;
        }
    }
}
