using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for what a Simulation seats and plays: the slots a map does not list, chat from a slot no person plays, and the areas package's enter and leave reactions.</summary>
    public static class SimulationGapsCases
    {
        private static readonly int Walker = ObjectTypes.FourCC("s0aw");

        /// <summary>A map with a person, a computer, a neutral slot and a slot of no one.</summary>
        private sealed class SeatedMap : Map
        {
            public SeatedMap()
            {
                var blue = new Team("Blue");
                var red = new Team("Red");
                Slots.Add(
                    new Slot(0, blue, Controller.User),
                    new Slot(1, red, Controller.Computer),
                    new Slot(2, red, Controller.Neutral),
                    new Slot(3, red, Controller.None));
            }
        }

        /// <summary>A map that lists no slot.</summary>
        private sealed class UnseatedMap : Map
        {
        }

        /// <summary>Start(map) seats a slot the map does not list as the game does, empty with no one in control, and slots 24 to 27 as the creeps; a slot it lists keeps its controller; a seating a case makes after the start wins.</summary>
        public static void UnlistedSlots(FakeWorld world)
        {
            var sim = Simulation.Start(new SeatedMap());
            world = sim.World;
            Expect.True(Player.Get(0).Controller == Controller.User && Player.Get(0).SlotState == SlotState.Playing, "the person");
            Expect.True(Player.Get(1).Controller == Controller.Computer && Player.Get(1).SlotState == SlotState.Playing, "the computer");
            Expect.True(Player.Get(2).Controller == Controller.Neutral && Player.Get(2).SlotState == SlotState.Empty, "a neutral slot reads Neutral and Empty, as in a game started on its own");
            Expect.True(Player.Get(3).Controller == Controller.None && Player.Get(3).SlotState == SlotState.Empty, "a slot of no one is empty");
            Expect.True(Player.Get(5).Controller == Controller.None && Player.Get(5).SlotState == SlotState.Empty, "a slot the map does not list");
            Expect.True(Player.Get(23).Controller == Controller.None, "the last slot of the people");
            Expect.True(Player.Get(24).Controller == Controller.Creep && Player.Get(24).SlotState == SlotState.Playing, "slot 24 plays as the creeps");
            Expect.True(Player.Get(27).Controller == Controller.Creep, "and slot 27");
            var users = 0;
            for (var slot = 0; slot < Player.PlayableSlots; slot++)
            {
                if (Player.Get(slot).SlotState == SlotState.Playing && Player.Get(slot).Controller == Controller.User)
                {
                    users++;
                }
            }

            Expect.Equal(1, users, "one slot a person plays");
            world.SetSlot(5, SlotState.Playing, Controller.User);
            Expect.True(Player.Get(5).Controller == Controller.User, "a case's own seating wins");
        }

        /// <summary>A map that lists no slot seats slot 0 as a person and every other slot of the people empty.</summary>
        public static void NoSlotsListed(FakeWorld world)
        {
            Simulation.Start(new UnseatedMap());
            Expect.True(Player.Get(0).Controller == Controller.User && Player.Get(0).SlotState == SlotState.Playing, "slot 0 is a person");
            Expect.True(Player.Get(1).Controller == Controller.None && Player.Get(1).SlotState == SlotState.Empty, "slot 1 is no one's");
        }

        /// <summary>A chat line from a slot no person plays throws ExpectationFailed, naming the slot, where the game sends none; a person's line is heard.</summary>
        public static void ChatFromNoOne(FakeWorld world)
        {
            var sim = Simulation.Start(new SeatedMap());
            world = sim.World;
            var heard = new List<string>();
            Game.Instance.Command("go", (player, rest) => heard.Add(player.Slot + ":" + rest));
            world.Chat(Player.Get(0), "-go now");
            Expect.Equal(1, heard.Count, "the person's line");
            Expect.Throws<ExpectationFailed>(() => world.Chat(Player.Get(1), "-go"), "a computer's");
            Expect.Throws<ExpectationFailed>(() => world.Chat(Player.Get(5), "-go"), "an empty slot's");
            world.SetSlot(5, SlotState.Playing, Controller.User);
            world.Chat(Player.Get(5), "-go"); // seated as a person it throws no more, though nothing listens to it
        }

        /// <summary>An area of a rect that a walker heads for, with a label on it.</summary>
        private static LogArea AreaAt(float x, string label, out Unit walker, Simulation sim)
        {
            sim.SetNumbers(Walker, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f });
            var area = new LogArea(AreaShape.Rect(Bounds.FromCorners(new Vector2(x - 100.0f, -100.0f), new Vector2(x + 100.0f, 100.0f))));
            Game.Instance.Add(area);
            sim.Run(0.1f);
            walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            area.Labels[walker] = label;
            return area;
        }

        /// <summary>A unit that walks into an area enters it, and one that walks out leaves it, with the reactions the map wrote.</summary>
        public static void AreaEnterAndLeave(FakeWorld world)
        {
            var sim = Simulation.Start();
            var area = AreaAt(1000.0f, "a", out var walker, sim);
            sim.Run(0.5f);
            Expect.Equal("", string.Join(",", area.Log.ToArray()), "nothing while it stands outside");
            walker.OrderAt("move", 1000.0f, 0.0f);
            Expect.True(sim.RunUntil(() => area.Log.Count > 0, 10.0f), "it enters");
            Expect.Equal("entered a", string.Join(",", area.Log.ToArray()), "once");
            Expect.True(walker.X < 1000.0f, "before it arrives");
            sim.Run(1.0f);
            walker.OrderAt("move", 2000.0f, 0.0f);
            Expect.True(sim.RunUntil(() => area.Log.Count > 1, 10.0f), "it leaves");
            Expect.Equal("entered a,left a", string.Join(",", area.Log.ToArray()), "in that order");
        }

        /// <summary>Moving a unit by code into an area, and out of it, fires the enter and the leave inside the call.</summary>
        public static void AreaMovedByCode(FakeWorld world)
        {
            var sim = Simulation.Start();
            var area = AreaAt(1000.0f, "a", out var walker, sim);
            walker.MoveTo(1000.0f, 0.0f);
            Expect.Equal("entered a", string.Join(",", area.Log.ToArray()), "entered in the call");
            walker.MoveTo(-1000.0f, 0.0f);
            Expect.Equal("entered a,left a", string.Join(",", area.Log.ToArray()), "left in the call");
        }

        /// <summary>A unit made inside an area enters it, once time next advances, as the game's enter event comes after CreateUnit returns.</summary>
        public static void AreaUnitMadeInside(FakeWorld world)
        {
            var sim = Simulation.Start();
            var area = AreaAt(1000.0f, "a", out var walker, sim);
            var made = Unit.Create(Walker, Player.One, 1000.0f, 0.0f, Game.Instance);
            area.Labels[made] = "b";
            Expect.Equal("", string.Join(",", area.Log.ToArray()), "not inside the call");
            sim.Run(0.1f);
            Expect.Equal("entered b", string.Join(",", area.Log.ToArray()), "entered after it");
        }

        /// <summary>A unit removed from inside an area leaves it with no event of the game's own: the area's place check sees it gone within a quarter second.</summary>
        public static void AreaUnitRemoved(FakeWorld world)
        {
            var sim = Simulation.Start();
            var area = AreaAt(1000.0f, "a", out var walker, sim);
            walker.MoveTo(1000.0f, 0.0f);
            Expect.Equal("entered a", string.Join(",", area.Log.ToArray()), "inside");
            walker.Remove();
            Expect.True(sim.RunUntil(() => area.Log.Count > 1, 1.0f), "it leaves");
            Expect.Equal("entered a,left a", string.Join(",", area.Log.ToArray()), "once removed");
        }

        /// <summary>A unit that dies inside an area leaves it, at the death event.</summary>
        public static void AreaUnitDies(FakeWorld world)
        {
            var sim = Simulation.Start();
            var area = AreaAt(1000.0f, "a", out var walker, sim);
            walker.MoveTo(1000.0f, 0.0f);
            walker.Kill();
            sim.Run(0.1f);
            Expect.Equal("entered a,left a", string.Join(",", area.Log.ToArray()), "dead, it left");
        }
    }
}
