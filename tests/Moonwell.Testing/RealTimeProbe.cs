namespace Moonwell.Testing
{
    /// <summary>Reads the shared date from this assembly, so that a test project that must not name RealTime itself can read it.</summary>
    public static class RealTimeProbe
    {
        /// <summary>RealTime.Now's seconds since 1970.</summary>
        public static int Seconds()
        {
            return RealTime.Now.Seconds;
        }
    }
}
