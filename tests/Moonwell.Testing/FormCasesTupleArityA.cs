namespace Moonwell.Testing
{
    /// <summary>
    /// A tuple of three used in one file and a pair in a later one (CoreSystem 2.0.3-moonwell.21): <c>System.ValueTuple</c> is one
    /// generic for every arity, and the pair got a plain table for its class where the three was made first.
    /// </summary>
    public static partial class FormCases
    {
        /// <summary>A method returning a tuple of three, made before the pair of the next file.</summary>
        private static (int, int, string) TripleOf(int a, int b) => (a, b, "t" + (a + b));
    }
}
