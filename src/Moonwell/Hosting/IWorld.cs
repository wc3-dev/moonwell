namespace Moonwell.Hosting
{
    /// <summary>The game as the runtime sees it; the game implements it later, and the tests fake it.</summary>
    internal partial interface IWorld
    {
        /// <summary>Game seconds since the runtime started.</summary>
        float Now();

        /// <summary>Calls Runtime.Wake() once after the seconds; replaces any earlier request.</summary>
        void WakeIn(float seconds);

        /// <summary>This machine's clock: its seconds since 1970, in UTC.</summary>
        int ClockSeconds();

        /// <summary>How many seconds this machine's time zone is ahead of UTC now, summer time included.</summary>
        int ZoneOffset();

        /// <summary>The game's time of day, in hours.</summary>
        float HourOfDay();

        /// <summary>Sets the game's time of day, in hours from 0 up to the day's hours.</summary>
        void SetHourOfDay(float hours);

        /// <summary>How fast the time of day goes: 1 is the game's own, 0 stops it, below 0 runs it backward.</summary>
        float DayScale();

        /// <summary>Sets how fast the time of day goes.</summary>
        void SetDayScale(float scale);

        /// <summary>Whether the time of day stands still, apart from its speed; the game has no reading for it, so the world remembers what was set.</summary>
        bool IsDayStopped();

        /// <summary>Stops the time of day or lets it go on, keeping its speed.</summary>
        void StopDay(bool stopped);

        /// <summary>A whole number from low to high, both included, from the game's random numbers, which every machine shares.</summary>
        int RandomBetween(int low, int high);

        /// <summary>A real number from the game's random numbers, which every machine shares: GetRandomReal(low, high), one draw.</summary>
        float RandomRealBetween(float low, float high);
    }
}
