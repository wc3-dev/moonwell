using System;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    /// <summary>The game as the runtime sees it, through the game's natives; the only class that calls them.</summary>
    internal sealed partial class NativeWorld : IWorld
    {
        /// <summary>How often the log file is checked for lines that wait to be written.</summary>
        private const float LogCheck = 0.25f;

        /// <summary>The seconds the clock runs before it starts again: its elapsed time reads exact at 10 s, and steps by 0.0625 s at 604800 s.</summary>
        private const float Lap = 10.0f;

        /// <summary>The clock: the game time is the laps it has run plus its elapsed time.</summary>
        private readonly timer clock;

        /// <summary>The game time the clock last started at, a whole number of laps.</summary>
        private float lapStart = 0.0f;

        /// <summary>The timer that calls Runtime.Wake when the next wake is due.</summary>
        private readonly timer wake;

        /// <summary>The rect of the whole map, made once; every call to GetWorldBounds makes a new one.</summary>
        private readonly rect bounds;

        /// <summary>Whether the time of day was last stopped; the game has no reading for it.</summary>
        private bool dayStopped;

        /// <summary>Starts the clock and the wake timer, and listens for units entering the map.</summary>
        public NativeWorld()
        {
            bounds = Natives.GetWorldBounds();
            clock = Natives.CreateTimer();
            Natives.TimerStart(clock, Lap, false, ClockLapped);
            wake = Natives.CreateTimer();

            var region = Natives.CreateRegion();
            Natives.RegionAddRect(region, bounds);
            var enter = Natives.CreateTrigger();
            Natives.TriggerRegisterEnterRegion(enter, region, null);
            Natives.TriggerAddAction(enter, EnterAction);


            // First of anything that hears a saved game load, so no code meets the string type the load left (game facts, 11-03).
            var loaded = Natives.CreateTrigger();
            Natives.TriggerRegisterGameEvent(loaded, Natives.EVENT_GAME_LOADED);
            Natives.TriggerAddAction(loaded, () => LoadRepair.Strings());

            // Every machine runs the check, so a line logged inside Local.For starts no timer of one machine's.
            Natives.TimerStart(Natives.CreateTimer(), LogCheck, true, LogCheckAction);
        }

        /// <summary>Game seconds since the runtime started; in a development build, Moonwell's time on its clock (Runtime.Clock).</summary>
        public float Now()
        {
#if DEBUG
            return Runtime.Clock.Now(GameNow());
#else
            return GameNow();
#endif
        }

        /// <summary>Game seconds since the runtime started, under Moonwell's clock: what the clock, the debug world and the log file take.</summary>
        internal float GameNow()
        {
            return lapStart + Natives.TimerGetElapsed(clock);
        }

        /// <summary>Calls Runtime.Wake once after the seconds; a later request replaces it. In a development build the seconds are Moonwell's, and a request while its clock is halted stops the wake until the clock re-arms it.</summary>
        public void WakeIn(float seconds)
        {
#if DEBUG
            if (Runtime.Clock.Arm(seconds, out var gameSeconds))
            {
                Natives.TimerStart(wake, gameSeconds < 0.0f ? 0.0f : gameSeconds, false, WakeAction);
            }
            else
            {
                Natives.PauseTimer(wake);
            }
#else
            Natives.TimerStart(wake, seconds < 0.0f ? 0.0f : seconds, false, WakeAction);
#endif
        }

        /// <summary>This machine's seconds since 1970, from Lua's os.time.</summary>
        public int ClockSeconds()
        {
            return OsTime();
        }

        /// <summary>The zone's offset, from os.date's local and UTC fields; os.time reads the UTC fields as winter time, so summer time adds its hour.</summary>
        public int ZoneOffset()
        {
            return OsOffset();
        }

        /// @CSharpLua.Template = "os.time()"
        private static int OsTime()
        {
            return 0;
        }

        /// @CSharpLua.Template = "(os.time(os.date('*t')) - os.time(os.date('!*t')) + (os.date('*t').isdst and 3600 or 0))"
        private static int OsOffset()
        {
            return 0;
        }

        /// <summary>The game's time of day, in hours.</summary>
        public float HourOfDay()
        {
            return Natives.GetFloatGameState(Natives.GAME_STATE_TIME_OF_DAY);
        }

        /// <summary>Sets the game's time of day; the game reads a time of 24 or more, or below 0, as 0 (game facts).</summary>
        public void SetHourOfDay(float hours)
        {
            Natives.SetFloatGameState(Natives.GAME_STATE_TIME_OF_DAY, hours);
        }

        /// <summary>How fast the time of day goes.</summary>
        public float DayScale()
        {
            return Natives.GetTimeOfDayScale();
        }

        /// <summary>Sets how fast the time of day goes.</summary>
        public void SetDayScale(float scale)
        {
            Natives.SetTimeOfDayScale(scale);
        }

        /// <summary>Whether the time of day stands still, as last set.</summary>
        public bool IsDayStopped()
        {
            return dayStopped;
        }

        /// <summary>Stops the time of day or lets it go on; the game keeps the speed, and does not count stops (game facts).</summary>
        public void StopDay(bool stopped)
        {
            dayStopped = stopped;
            Natives.SuspendTimeOfDay(stopped);
        }

        /// <summary>GetRandomInt.</summary>
        public int RandomBetween(int low, int high) => Natives.GetRandomInt(low, high);

        /// <summary>GetRandomReal.</summary>
        public float RandomRealBetween(float low, float high) => Natives.GetRandomReal(low, high);

        /// <summary>Runs a callback once, after the map's main function has returned.</summary>
        internal static void Later(Action callback)
        {
            Natives.TimerStart(Natives.CreateTimer(), 0.0f, false, callback);
        }

        /// <summary>The clock's callback: counts the lap and starts the clock again.</summary>
        private void ClockLapped()
        {
            lapStart += Lap;
            Natives.TimerStart(clock, Lap, false, ClockLapped);
        }
    }
}
