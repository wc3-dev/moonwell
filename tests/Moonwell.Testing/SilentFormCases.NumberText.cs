namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        /// <summary>A number's exponent is written as .NET does, a capital E, a sign and two digits at least.</summary>
        public static void ExponentText(FakeWorld world)
        {
            Expect.Equal("1E+20", 1e20f.ToString(), "a float");
            Expect.Equal("3E+30", 3e30f.ToString(), "another");
            Expect.Equal("1E-05", 1e-5f.ToString(), "a small one");
            Expect.Equal("1.5E-07", 1.5e-7.ToString(), "a double");
            Expect.Equal("-2.5E+21", (-2.5e21).ToString(), "a negative one");
            Expect.Equal("1E+20 x", $"{1e20f} x", "in a hole");
            Expect.Equal("0.5", 0.5f.ToString(), "an ordinary one stays");
            Expect.Equal("12345", 12345f.ToString(), "a whole one stays");
        }
    }
}
