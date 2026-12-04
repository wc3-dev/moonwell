using System.Collections.Generic;
using Moonwell;

namespace AreaCreatedInTheGame
{
    /// <summary>
    /// Makes footmen inside the area with the raw native CreateUnit, not Unit.Create, which takes the unit in itself, wave after
    /// wave so that the game's order of the area's enter trigger and the world's enter trigger can vary, and writes how often each
    /// reached the area's OnUnitEntered and the map's OnUnitCreated. The J319 bug: when the area's trigger ran first, the area
    /// took the unit in, and OnUnitCreated never ran for it.
    /// </summary>
    public sealed class Report : GameComponent
    {
        /// <summary>The run's file in CustomMapData.</summary>
        public const string File = "MoonwellTests\\AreaCreatedInTheGame.txt";

        private const int Waves = 10;

        private const int PerWave = 6;

        private static readonly List<string> Lines = new List<string>();

        /// <summary>The footmen made, by handle.</summary>
        private static readonly List<unit> Made = new List<unit>();

        /// <summary>How often OnUnitCreated ran for each footman made, by handle.</summary>
        private static readonly Dictionary<unit, int> Created = new Dictionary<unit, int>();

        /// <summary>How often the area's OnUnitEntered ran for each footman made, by handle.</summary>
        private static readonly Dictionary<unit, int> Heard = new Dictionary<unit, int>();

        /// <summary>The units whose area enter ran before OnUnitCreated did, and after it.</summary>
        private static int areaFirst;

        private static int worldFirst;

        private static int wave;

        /// <summary>Counts an area enter.</summary>
        public static void Entered(Unit entering)
        {
            if (!Made.Contains(entering.Handle))
            {
                return;
            }

            Heard[entering.Handle] = (Heard.ContainsKey(entering.Handle) ? Heard[entering.Handle] : 0) + 1;
            if (Created.ContainsKey(entering.Handle))
            {
                worldFirst++;
            }
            else
            {
                areaFirst++;
            }
        }

        public override void OnUnitCreated(Unit createdUnit)
        {
            if (Made.Contains(createdUnit.Handle))
            {
                Created[createdUnit.Handle] = (Created.ContainsKey(createdUnit.Handle) ? Created[createdUnit.Handle] : 0) + 1;
            }
        }

        public override void OnGameStart()
        {
            Keep("started");
            // The area's region is made on its first timer: wait for it.
            Game.Instance.After(2f, Spawn);
        }

        private void Spawn()
        {
            var footman = ObjectTypes.FourCC("hfoo");
            for (var i = 0; i < PerWave; i++)
            {
                var x = -400f + 160f * i;
                var y = -300f + 60f * wave;
                Made.Add(Natives.CreateUnit(Natives.Player(0), footman, x, y, 0f));
            }

            wave++;
            if (wave < Waves)
            {
                Game.Instance.After(0.5f, Spawn);
            }
            else
            {
                Game.Instance.After(3f, Finish);
            }
        }

        private void Finish()
        {
            var created = new int[3];
            var heard = new int[3];
            for (var i = 0; i < Made.Count; i++)
            {
                var timesCreated = Created.ContainsKey(Made[i]) ? Created[Made[i]] : 0;
                var timesHeard = Heard.ContainsKey(Made[i]) ? Heard[Made[i]] : 0;
                created[timesCreated > 2 ? 2 : timesCreated]++;
                heard[timesHeard > 2 ? 2 : timesHeard]++;
            }

            Keep("spawned = " + Made.Count);
            Keep("heard by the area once = " + (heard[1] == Made.Count));
            Keep("reached OnUnitCreated once = " + (created[1] == Made.Count));
            Keep("order: area first " + areaFirst + ", world first " + worldFirst + "; created 0 times " + created[0] + ", once " + created[1] + ", more " + created[2]);
            Keep("-- run over");
        }

        private static void Keep(string line)
        {
            Lines.Add(line);
            Natives.PreloadGenClear();
            Natives.PreloadGenStart();
            for (var i = 0; i < Lines.Count; i++)
            {
                Natives.Preload("\")\n" + Lines[i] + "\n//");
            }

            Natives.PreloadGenEnd(File);
        }
    }
}
