using System.Text;

namespace Moonwell.Testing
{
    /// <summary>Cases for the terrain changes a map makes and its scopes take back, on a flat grid of 20 by 20 corners from (0, 0).</summary>
    public static class ChangeCases
    {
        /// <summary>A game component that holds what a case makes, ended by the case.</summary>
        private sealed class Holder : GameComponent
        {
        }

        private static FakeTerrainWorld Flat()
        {
            var fake = new FakeTerrainWorld();
            var text = new StringBuilder();
            for (var k = 0; k < 20 * 20; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(fake, 20, 20, 0f, 0f, text.ToString());
            return fake;
        }

        /// <summary>
        /// A raise moves each corner inside its radius by its amount x cos(90 degrees x distance / radius), rounded to the
        /// nearest quarter, in Height and in the game alike, with one crater a corner; its end takes exactly that off again.
        /// </summary>
        public static void RaiseHeight(FakeWorld world)
        {
            var fake = Flat();
            var holder = Game.Instance.Add(new Holder());
            Terrain.Raise(1280f, 1280f, 256f, 100f, holder);
            Expect.Near(100f, Terrain.Height(1280f, 1280f), "the centre");
            Expect.Near(70.75f, Terrain.Height(1408f, 1280f), "a corner at 128: 70.711 rounded to a quarter");
            Expect.Near(44.5f, Terrain.Height(1408f, 1408f), "a corner at 181: 44.45 rounded");
            Expect.Near(85.375f, Terrain.Height(1344f, 1280f), "half way, blended");
            Expect.Near(0f, Terrain.Height(1536f, 1280f), "the radius");
            Expect.Equal(9, fake.Raised.Count, "a crater for each of the 9 corners inside the radius");
            Expect.Near(70.75f, fake.Raised[5][2], "each by its own quarters");
            Expect.Equal(0, Disagree(fake), "the game's ground is Height at every corner");
            holder.End();
            Expect.Near(0f, Terrain.Height(1280f, 1280f), "the centre after");
            Expect.Near(0f, Terrain.Height(1408f, 1280f), "a corner after");
            Expect.Equal(18, fake.Raised.Count, "the end asks the 9 opposite craters");
            Expect.Equal(0, Disagree(fake), "and the game's ground is flat again, exactly");
        }

        /// <summary>Lets game time pass until no corner crater waits its turn.</summary>
        internal static void CatchUp(FakeWorld world)
        {
            for (var k = 0; k < 100000 && Terrain.CratersWaiting > 0; k++)
            {
                world.Advance(0.02f);
            }
        }

        /// <summary>The corners of the 20 by 20 grid where the fake game's ground is not Height, exactly.</summary>
        private static int Disagree(FakeTerrainWorld fake)
        {
            var off = 0;
            for (var j = 0; j < 20; j++)
            {
                for (var i = 0; i < 20; i++)
                {
                    off += fake.LocationZ(i * 128f, j * 128f) == Terrain.Height(i * 128f, j * 128f) ? 0 : 1;
                }
            }

            return off;
        }

        /// <summary>The same round raise and the same wide raise, made and taken back 100 times over each other, end exactly flat in Height and in the game.</summary>
        public static void HundredCycles(FakeWorld world)
        {
            var fake = Flat();
            var wideAmounts = new[] { 33.3f, 71.9f, 12.34f, 50f };
            for (var k = 0; k < 100; k++)
            {
                var round = Terrain.Raise(1280f, 1280f, 448f, 123.456f, Game.Instance);
                var wide = Terrain.Raise(640f, 640f, 2, wideAmounts, Game.Instance, spacing: 4, radius: 768f);
                if (k == 50)
                {
                    Expect.True(Terrain.CratersWaiting > 0, "past the game's 500 at once, the rest wait their turn: " + Terrain.CratersWaiting);
                    CatchUp(world);
                    Expect.Equal(0, Disagree(fake), "the game's ground is Height while they are held, once none waits");
                }

                round.End();
                wide.End();
                world.Advance(0.05f);
            }

            CatchUp(world);
            Expect.Equal(0, Disagree(fake), "the game's ground is Height after 100");
            var flat = 0;
            for (var j = 0; j < 20; j++)
            {
                for (var i = 0; i < 20; i++)
                {
                    flat += Terrain.Height(i * 128f, j * 128f) == 0f && fake.RaisedAt(i, j) == 0f ? 1 : 0;
                }
            }

            Expect.Equal(400, flat, "every corner exactly 0, in Height and in the game");
        }
        /// <summary>Raises add up where they meet, and ending one leaves the other; Lower goes down.</summary>
        public static void RaisesAdd(FakeWorld world)
        {
            Flat();
            var first = Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            var second = Terrain.Lower(1280f, 1280f, 512f, 30f, Game.Instance);
            Expect.Near(70f, Terrain.Height(1280f, 1280f), "100 up and 30 down");
            first.End();
            Expect.Near(-30f, Terrain.Height(1280f, 1280f), "the lower is left");
            second.End();
            Expect.Near(0f, Terrain.Height(1280f, 1280f), "flat again");
        }

        /// <summary>A ray over flat ground hits a hill raised in its way, though its block was read before the raise.</summary>
        public static void RaiseRaycast(FakeWorld world)
        {
            Flat();
            Expect.True(!Terrain.Raycast(new Vector3(256f, 1280f, 50f), new Vector3(2304f, 1280f, 50f), out _), "no hit on flat ground");
            Terrain.Raise(1280f, 1280f, 384f, 200f, Game.Instance);
            Expect.True(Terrain.Raycast(new Vector3(256f, 1280f, 50f), new Vector3(2304f, 1280f, 50f), out var hit), "the hill is hit");
            Expect.True(hit.Point.X < 1280f && hit.Point.X > 896f, "on its near side: " + hit.Point.X);
        }

        /// <summary>
        /// A raise's craters can't be stopped before a save, so a save leaves them alone. A load whose game kept the ground
        /// they wrote asks no crater: each corner reads Height. A load that dropped it gets it back, a crater for each corner
        /// a raise holds, by the difference: two raises meeting at a corner give it one crater of their sum. A load paints
        /// the tiles held again and leaves pathing; the later looks find nothing more to do; the raises' ends then take
        /// back exactly their own, the ground flat again.
        /// </summary>
        public static void SaveAndLoad(FakeWorld world)
        {
            var fake = Flat();
            var holder = Game.Instance.Add(new Holder());
            Terrain.Block(1280f, 1280f, 64f, Pathing.Walk, holder);
            Expect.True(!world.Listening.Contains(Moonwell.Hosting.GameEvent.Loaded) && !world.Listening.Contains(Moonwell.Hosting.GameEvent.Saving), "pathing asks for no save or load to be heard");
            var first = Terrain.Raise(1280f, 1280f, 256f, 100f, holder);
            Expect.True(!world.Listening.Contains(Moonwell.Hosting.GameEvent.Saving), "a raise asks for no save to be heard: a save reads nothing");
            Expect.True(world.Listening.Contains(Moonwell.Hosting.GameEvent.Loaded), "but for a loaded game");
            var second = Terrain.Raise(1408f, 1280f, 256f, 30f, Game.Instance);
            Terrain.SetTile(1280f, 1280f, Tile.LordaeronSummerGrass, 64f, holder);
            Expect.Equal(18, fake.Raised.Count, "9 corners each");
            Inbound.GameSaving();
            world.Advance(0.01f);
            Expect.Equal(18, fake.Raised.Count, "a save asks nothing");

            // A load whose game kept the ground.
            world.Advance(2f);
            fake.Tiles.Clear();
            fake.Variations.Clear();
            var paints = fake.Paints;
            var sets = fake.PathSets;
            Inbound.GameLoaded();
            Expect.Equal(18, fake.Raised.Count, "the ground kept: no crater asked");
            Expect.Equal(Tile.LordaeronSummerGrass, Terrain.Tile(1280f, 1280f), "the tile is painted again");
            Expect.Equal(paints + 1, fake.Paints, "one corner painted");
            Expect.Equal(sets, fake.PathSets, "pathing lasts through a load: nothing is set again");
            world.Advance(5f);
            Expect.Equal(18, fake.Raised.Count, "nor by the later looks");

            // A load whose game dropped it.
            fake.Flatten();
            Inbound.GameLoaded();
            Expect.Equal(18 + 12, fake.Raised.Count, "a crater for each of the 12 corners the two raises hold, once a corner");
            Expect.Equal(0, Disagree(fake), "the game's ground is Height again");
            world.Advance(5f);
            Expect.Equal(30, fake.Raised.Count, "the later looks find nothing more");
            Expect.Equal(3, Moonwell.Engine.Changes.SetRightByLook.Count, "three looks");
            Expect.Equal(12, Moonwell.Engine.Changes.SetRightByLook[0], "the first set the 12 right");
            Expect.Equal(0, Moonwell.Engine.Changes.SetRightByLook[1] + Moonwell.Engine.Changes.SetRightByLook[2], "the others none");

            first.End();
            second.End();
            holder.End();
            Expect.Equal(0, Disagree(fake), "the ends take back exactly their own");
            Expect.Near(0f, fake.LocationZ(1280f, 1280f), "flat again in the game");
            Expect.Equal(Tile.LordaeronSummerDirt, Terrain.Tile(1280f, 1280f), "and the tile");
            Expect.True(Terrain.IsWalkable(1296f, 1296f), "and the pathing");
        }

        /// <summary>
        /// The ground under a raise is not what Height was installed with (a cliff, water, ground the map changed): the
        /// game's own ground is read when the raise first moves a corner, so a load that dropped the raise gets back only
        /// the raise, on that ground, and a load that kept it gets nothing.
        /// </summary>
        public static void LoadOnOtherGround(FakeWorld world)
        {
            var fake = Flat();
            fake.Ground = (x, y) => x < 1300f ? 37.5f : -12.25f;
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            world.Advance(2f);
            Inbound.GameSaving();
            Inbound.GameLoaded();
            world.Advance(5f);
            Expect.Equal(9, fake.Raised.Count, "a load that kept the ground asks nothing, though the ground is not Height");
            fake.Flatten();
            Inbound.GameLoaded();
            world.Advance(5f);
            Expect.Equal(18, fake.Raised.Count, "a load that dropped it gets a crater a corner of the raise");
            Expect.Near(137.5f, fake.LocationZ(1280f, 1280f), "the raise back on its own ground: 37.5 and 100");
            Expect.Near(-12.25f + 70.75f, fake.LocationZ(1408f, 1280f), "and on the other ground beside it");
            Expect.Near(37.5f, fake.LocationZ(640f, 640f), "the ground the raise does not reach left alone");
        }

        /// <summary>
        /// The map's own code moves a corner under a raise, with a crater of its own, before a save. A load that kept the
        /// ground reads it off from the raise by the map's change, not by the raise, so it is left alone. A load that dropped
        /// every crater's ground reads the corner's own ground with no raise: the raise is made again there, and the map's
        /// change, which the load dropped, is not (Moonwell can't tell it from anything else the game holds, so it touches
        /// only a corner that reads exactly as if its raises were dropped).
        /// </summary>
        public static void LoadAfterMapChange(FakeWorld world)
        {
            var fake = Flat();
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            world.Advance(2f);
            fake.RaiseCorner(1280f, 1280f, 20f);
            world.Advance(2f);
            Inbound.GameSaving();
            Inbound.GameLoaded();
            world.Advance(5f);
            Expect.Equal(10, fake.Raised.Count, "a load that kept the ground asks nothing: the map's change stays");
            Expect.Near(120f, fake.LocationZ(1280f, 1280f), "the raise and the map's 20");
            fake.Flatten();
            Inbound.GameLoaded();
            world.Advance(5f);
            Expect.Near(100f, fake.LocationZ(1280f, 1280f), "a load that dropped it: the raise back, the map's dropped change not");
            Expect.Near(70.75f, fake.LocationZ(1408f, 1280f), "and the raise's other corners");
        }
        /// <summary>
        /// Two machines that read the ground differently at a load (here the second's load dropped the raises, the first's
        /// kept them): each sets its own ground right, and both end with the same craters waiting, the same timers started
        /// (the twin run checks those) and the same making's state, as the look's pace follows shared state only.
        /// </summary>
        public static void LoadReadsDifferByMachine(FakeWorld world)
        {
            var fake = Flat();
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            Terrain.Raise(0f, 0f, 20, new float[400], Game.Instance);
            var land = new Moonwell.Procgen.TerrainGenerator(4) { Lowest = 0f, Highest = 100f, EdgeFade = 0f };
            var making = land.Make(Bounds.FromCorners(new Vector2(0f, 1536f), new Vector2(2432f, 2432f)), Game.Instance, msPerStep: 1f);
            world.Advance(0.1f);
            if (FakeWorld.MachineShift == 1)
            {
                fake.Flatten();
            }

            Inbound.GameLoaded();
            for (var k = 0; k < 2000 && !making.IsDone; k++)
            {
                world.Advance(0.02f);
            }

            world.Advance(6f);
            Expect.True(making.IsDone, "the making ends on both machines");
            Expect.Equal(0, Terrain.CratersWaiting, "no crater waits on either");
            Expect.Equal(3, Moonwell.Engine.Changes.SetRightByLook.Count, "three looks on either");
            Expect.Equal(0, Disagree(fake), "each machine's ground is Height");
        }

        /// <summary>Seats two people, which a game with several is.</summary>
        private static void SeatTwo(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
        }

        /// <summary>
        /// In a game of several people a load makes the same craters on every machine, whatever each reads: the load dropped
        /// the raised ground on both, the second machine reads a corner another deformation moved, and both ask the craters
        /// of every raised corner once, none reading the ground (the twin run checks the calls are the same).
        /// </summary>
        public static void LoadSeveralPeopleMakeTheSameCraters(FakeWorld world)
        {
            SeatTwo(world);
            var fake = Flat();
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            Terrain.Raise(0f, 0f, 20, new float[400], Game.Instance);
            world.Advance(0.1f);
            fake.Flatten();
            if (FakeWorld.MachineShift == 1)
            {
                fake.Nudge(10, 10, 3f);
            }

            var reads = fake.HeightCalls;
            var asked = fake.Raised.Count;
            Inbound.GameLoaded();
            world.Advance(6f);
            Expect.Equal(9, fake.Raised.Count - asked, "a crater for each of the 9 raised corners, on either machine");
            Expect.Equal(reads, fake.HeightCalls, "no read of the ground by the look");
            Expect.Equal(1, Moonwell.Engine.Changes.SetRightByLook.Count, "one look, as a second would raise again what the first did");
            Expect.Equal(9, Moonwell.Engine.Changes.SetRightByLook[0], "which set the 9 corners");
            if (FakeWorld.MachineShift == 0)
            {
                Expect.Equal(0, Disagree(fake), "the game's ground is Height");
            }
        }

        /// <summary>
        /// A load of a game of several people while craters still wait their turn, with a raise made just after it over some
        /// of the same corners: what waits is asked after the load, and the new raise too, so the replay asks neither again
        /// and the ground ends as Height, on both machines.
        /// </summary>
        public static void LoadSeveralPeopleWhileCratersWait(FakeWorld world)
        {
            SeatTwo(world);
            var fake = Flat();
            var by = new float[400];
            for (var k = 0; k < by.Length; k++)
            {
                by[k] = 10f;
            }

            Terrain.Raise(0f, 0f, 20, by, Game.Instance);
            Terrain.Raise(0f, 0f, 20, by, Game.Instance);
            Expect.True(Terrain.CratersWaiting > 0, "past the 500 at once, some wait: " + Terrain.CratersWaiting);
            fake.Flatten();
            Inbound.GameLoaded();
            Terrain.Raise(1280f, 1280f, 256f, 40f, Game.Instance);
            CatchUp(world);
            world.Advance(6f);
            Expect.Equal(1, Moonwell.Engine.Changes.SetRightByLook.Count, "one replay");
            Expect.Equal(0, Disagree(fake), "the game's ground is Height");
        }

        /// <summary>A computer does not make a game one of several people: a person and a computer look at the ground, three times, as one person does.</summary>
        public static void LoadWithAComputerLooksAtTheGround(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.Computer);
            var fake = Flat();
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            world.Advance(0.1f);
            fake.Flatten();
            var reads = fake.HeightCalls;
            Inbound.GameLoaded();
            world.Advance(6f);
            Expect.Equal(3, Moonwell.Engine.Changes.SetRightByLook.Count, "three looks");
            Expect.Equal(true, fake.HeightCalls > reads, "which read the ground");
            Expect.Equal(0, Disagree(fake), "the game's ground is Height");
        }

        /// <summary>That a game has several people is decided once, and a test that never begins the game decides at the first raise: one who has left by the load leaves it so, and no look reads the ground.</summary>
        public static void LoadAfterOneLeftIsStillSeveral(FakeWorld world)
        {
            SeatTwo(world);
            var fake = Flat();
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            world.Advance(0.1f);
            world.SetSlot(1, SlotState.Left, Controller.User);
            fake.Flatten();
            var reads = fake.HeightCalls;
            Inbound.GameLoaded();
            world.Advance(6f);
            Expect.Equal(1, Moonwell.Engine.Changes.SetRightByLook.Count, "one look");
            Expect.Equal(reads, fake.HeightCalls, "reading nothing");
            Expect.Equal(0, Disagree(fake), "the game's ground is Height");
        }

        /// <summary>A load while craters still wait their turn: the look starts only once none waits and the last has had a second to show.</summary>
        public static void LoadWaitsForCraters(FakeWorld world)
        {
            var fake = Flat();
            var by = new float[400];
            for (var k = 0; k < by.Length; k++)
            {
                by[k] = 10f;
            }

            Terrain.Raise(0f, 0f, 20, by, Game.Instance);
            Terrain.Raise(0f, 0f, 20, by, Game.Instance);
            Expect.True(Terrain.CratersWaiting > 0, "past the 500 at once, some wait: " + Terrain.CratersWaiting);
            Inbound.GameLoaded();
            Expect.Equal(0, Moonwell.Engine.Changes.SetRightByLook.Count, "no look while craters wait");
            CatchUp(world);
            world.Advance(0.5f);
            Expect.Equal(0, Moonwell.Engine.Changes.SetRightByLook.Count, "nor in the second after the last");
            world.Advance(2f);
            Expect.True(Moonwell.Engine.Changes.SetRightByLook.Count > 0, "then it looks");
            Expect.Equal(0, Moonwell.Engine.Changes.SetRightByLook[0], "and finds the ground right");
            Expect.Equal(0, Disagree(fake), "the game's ground is Height");
        }

        /// <summary>A look and raises made while it walks never ask the game for more than 50 craters in a step of 0.01 s, 5,000 a second, once the first moment's 500 are spent.</summary>
        public static void LookKeepsThePace(FakeWorld world)
        {
            var fake = Flat();
            var by = new float[400];
            for (var k = 0; k < 200; k++)
            {
                by[k] = 10f;
            }

            // The bottom ten rows held, 200 corners; the raises made while the look walks are well above them.
            Terrain.Raise(0f, 0f, 20, by, Game.Instance);
            world.Advance(2f);
            fake.Flatten();
            Inbound.GameLoaded();
            var worst = 0;
            var steps = 0;
            for (var k = 0; k < 300; k++)
            {
                var before = fake.Raised.Count;
                Terrain.Raise(1280f, 2048f, 256f, 30f, Game.Instance).End();
                world.Advance(0.01f);
                if (k > 0)
                {
                    worst = System.Math.Max(worst, fake.Raised.Count - before);
                }

                steps += Moonwell.Engine.Changes.SetRightByLook.Count == 0 ? 1 : 0;
            }

            Expect.True(worst <= 50, "at most 50 craters a step: " + worst);
            Expect.True(steps >= (200 - 50) / 32, "the look took its share of the steps, 50 at first and 32 after, 18 going to the raises: " + steps);
            world.Advance(5f);
            Expect.Equal(0, Disagree(fake), "and the ground is Height");
        }
        /// <summary>
        /// A game that drops the raised ground a moment after the load, as it once dropped the old craters, reads right at
        /// the load and wrong after: the second look, a second later, sets it right. A raise made in the second before a
        /// look is left by it, as its craters may not show yet.
        /// </summary>
        public static void LoadDropsLater(FakeWorld world)
        {
            var fake = Flat();
            Terrain.Raise(1280f, 1280f, 256f, 100f, Game.Instance);
            Inbound.GameLoaded();
            Expect.Equal(9, fake.Raised.Count, "the ground kept at the load: nothing asked");
            fake.Flatten();
            world.Advance(0.5f);
            Terrain.Raise(640f, 640f, 128f, 40f, Game.Instance);
            Expect.Equal(10, fake.Raised.Count, "a raise made after the load asks its one crater");
            fake.Flatten();
            fake.RaiseCorner(640f, 640f, 40f);
            var asked = fake.Raised.Count;
            world.Advance(0.6f);
            Expect.Equal(asked + 9, fake.Raised.Count, "the second look gives the first raise back, and leaves the one made in the second before");
            world.Advance(5f);
            Expect.Equal(0, Disagree(fake), "the game's ground is Height");
        }
        /// <summary>A radius of 0 is refused, and a raise in an ended scope is never made.</summary>
        public static void RaiseRefused(FakeWorld world)
        {
            var fake = Flat();
            var none = Terrain.Raise(0f, 0f, 0f, 100f, Game.Instance);
            Expect.True(none.HasEnded, "a radius of 0 gives an ended change");
            var holder = Game.Instance.Add(new Holder());
            holder.End();
            var late = Terrain.Raise(1280f, 1280f, 256f, 100f, holder);
            Expect.True(late.HasEnded, "ended at once");
            Expect.Equal(0, fake.Raised.Count, "no crater asked");
            Expect.Near(0f, Terrain.Height(1280f, 1280f), "the ground is flat");
        }

        /// <summary>Ripple, Wave and Shake ask the game and leave Height alone.</summary>
        public static void LookOnly(FakeWorld world)
        {
            var fake = Flat();
            Terrain.Ripple(1280f, 1280f, 400f, 30f, 2f);
            Terrain.Wave(0f, 0f, 1000f, 0f, 128f, 40f, 1f);
            Terrain.Shake(1280f, 1280f, 300f, 10f, 3f);
            Expect.Equal(3, fake.Played.Count, "three played");
            Expect.Equal("shake", fake.Played[2], "the last a shake");
            Expect.Near(0f, Terrain.Height(1280f, 1280f), "Height is flat");
        }

        /// <summary>Block takes walking away at once in the cells whose centres are in its circle, and its end gives it back.</summary>
        public static void Block(FakeWorld world)
        {
            var fake = Flat();
            Expect.True(Terrain.IsWalkable(1296f, 1296f), "walkable before");
            var holder = Game.Instance.Add(new Holder());
            Terrain.Block(1280f, 1280f, 64f, Pathing.Walk | Pathing.Build, holder);
            Expect.True(!Terrain.IsWalkable(1296f, 1296f), "not walkable at once");
            Expect.True(!Terrain.IsBuildable(1296f, 1296f), "not buildable");
            Expect.True(Terrain.IsFlyable(1296f, 1296f), "still flyable");
            Expect.True(Terrain.IsWalkable(1424f, 1296f), "a cell outside the circle");
            Expect.True(!fake.IsWalkable(1296f, 1296f), "the game was told");
            holder.End();
            Expect.True(Terrain.IsWalkable(1296f, 1296f), "walkable after");
            Expect.True(fake.IsWalkable(1296f, 1296f) && fake.IsBuildable(1296f, 1296f), "the game was told again");
        }

        /// <summary>The newest pathing change held wins, and ending one shows the one under it, or the ground before.</summary>
        public static void PathingNewestWins(FakeWorld world)
        {
            Flat();
            var wall = Terrain.Block(Bounds.FromCorners(new Vector2(1024f, 1024f), new Vector2(1536f, 1536f)), Pathing.Walk, Game.Instance);
            var gap = Terrain.Allow(1280f, 1280f, 64f, Pathing.Walk, Game.Instance);
            Expect.True(Terrain.IsWalkable(1296f, 1296f), "the gap is walkable");
            Expect.True(!Terrain.IsWalkable(1104f, 1104f), "the wall is not");
            gap.End();
            Expect.True(!Terrain.IsWalkable(1296f, 1296f), "the wall shows under the gap");
            var later = Terrain.Allow(1280f, 1280f, 64f, Pathing.Walk, Game.Instance);
            wall.End();
            Expect.True(Terrain.IsWalkable(1104f, 1104f), "the ground before the wall");
            later.End();
            Expect.True(Terrain.IsWalkable(1296f, 1296f), "the ground before both");
        }

        /// <summary>A cell the map was made unwalkable in, allowed and then ended, is unwalkable again.</summary>
        public static void PathingBefore(FakeWorld world)
        {
            var fake = new FakeTerrainWorld();
            fake.Block(1296f, 1296f, FakeTerrainWorld.NoWalk);
            var text = new StringBuilder();
            for (var k = 0; k < 20 * 20; k++)
            {
                text.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(fake, 20, 20, 0f, 0f, text.ToString());
            var open = Terrain.Allow(1296f, 1296f, 8f, Pathing.Walk, Game.Instance);
            Expect.True(Terrain.IsWalkable(1296f, 1296f), "allowed");
            open.End();
            Expect.True(!Terrain.IsWalkable(1296f, 1296f), "as the map made it");
        }

        /// <summary>SetTile paints the corners in its circle, the newest wins, and ending each shows what is under it, with the first tile's variation.</summary>
        public static void Tiles(FakeWorld world)
        {
            var fake = Flat();
            var holder = Game.Instance.Add(new Holder());
            Terrain.SetTile(1280f, 1280f, Tile.LordaeronSummerGrass, 150f, holder);
            Expect.Equal(Tile.LordaeronSummerGrass, Terrain.Tile(1280f, 1280f), "the centre");
            Expect.Equal(Tile.LordaeronSummerGrass, Terrain.Tile(1408f, 1280f), "a corner at 128");
            Expect.Equal(Tile.LordaeronSummerDirt, Terrain.Tile(1536f, 1280f), "a corner at 256");
            Expect.Equal(5, fake.Paints, "five corners painted");
            var snow = Terrain.SetTile(Bounds.FromCorners(new Vector2(1270f, 1270f), new Vector2(1290f, 1290f)), Tile.LordaeronSummerRock, Game.Instance);
            Expect.Equal(Tile.LordaeronSummerRock, Terrain.Tile(1280f, 1280f), "the newest wins");
            holder.End();
            Expect.Equal(Tile.LordaeronSummerRock, Terrain.Tile(1280f, 1280f), "the rock is held still");
            Expect.Equal(Tile.LordaeronSummerDirt, Terrain.Tile(1408f, 1280f), "the ground before");
            Expect.Equal(3, fake.VariationAt(1408f, 1280f), "with its variation");
            snow.End();
            Expect.Equal(Tile.LordaeronSummerDirt, Terrain.Tile(1280f, 1280f), "the ground before both");
        }

        /// <summary>A development build reports a tile the map's list lacks, and every build paints it all the same.</summary>
        public static void TileOutsideList(FakeWorld world)
        {
            Flat();
            Terrain.InstallTiles("LdrtLgrs");
            var before = world.Printed.Count;
            Terrain.SetTile(1280f, 1280f, Tile.LordaeronSummerGrass, 64f, Game.Instance);
            Expect.Equal(before, world.Printed.Count, "a tile in the list is not reported");
            Terrain.SetTile(1280f, 1280f, Tile.NorthrendSnow, 64f, Game.Instance);
#if DEBUG
            Expect.Equal(before + 1, world.Printed.Count, "one report");
            Expect.True(world.Printed[before].Contains("Nsnw"), "it names the tile: " + world.Printed[before]);
#else
            Expect.Equal(before, world.Printed.Count, "a release build reports nothing");
#endif
            Expect.Equal(Tile.NorthrendSnow, Terrain.Tile(1280f, 1280f), "painted all the same");
        }

        /// <summary>Ending a blight takes its blight off and makes the blight and cleanse changes still held again, oldest first.</summary>
        public static void Blight(FakeWorld world)
        {
            var fake = Flat();
            var wide = Terrain.Blight(1280f, 1280f, 400f, Game.Instance);
            Terrain.Cleanse(1280f, 1280f, 100f, Game.Instance);
            var rect = Terrain.Blight(Bounds.FromCorners(new Vector2(0f, 0f), new Vector2(256f, 128f)), Game.Instance);
            Expect.Equal(3, fake.Blights.Count, "three asked");
            Expect.Equal("off 1280 1280 100", fake.Blights[1], "the cleanse");
            Expect.Equal("on 0 0 256 128", fake.Blights[2], "the rect");
            rect.End();
            Expect.Equal("off 0 0 256 128", fake.Blights[3], "the rect's blight taken off");
            Expect.Equal("on 1280 1280 400", fake.Blights[4], "the wide blight again");
            Expect.Equal("off 1280 1280 100", fake.Blights[5], "then the cleanse");
            Expect.Equal(6, fake.Blights.Count, "nothing more");
            wide.End();
            Expect.Equal("off 1280 1280 400", fake.Blights[6], "the wide blight taken off");
            Expect.Equal("off 1280 1280 100", fake.Blights[7], "the cleanse again");
        }

        /// <summary>
        /// The game's SetBlightRect changes the 128 tiles whose centre lies inside the rect (seen 12-13), so a rect of 64 on a tile
        /// corner changed nothing. A rect blights, and cleanses, every tile it touches: its edges go out to the tile lines.
        /// </summary>
        public static void BlightRectTouchesTiles(FakeWorld world)
        {
            var fake = Flat();
            var onCorner = Terrain.Blight(Bounds.FromCenter(new Vector2(1280f, 1280f), new Vector2(64f, 64f)), Game.Instance);
            Expect.Equal("on 1152 1152 1408 1408", fake.Blights[0], "the four tiles round the corner");
            Expect.Equal(4, fake.BlightTiles.Count, "four tiles changed");
            Expect.True(Terrain.IsBlighted(1280f, 1280f), "the ground at the corner");
            var before = world.Printed.Count;
            Terrain.Cleanse(Bounds.FromCenter(new Vector2(1280f, 1280f), new Vector2(64f, 64f)), Game.Instance);
            Expect.Equal("off 1152 1152 1408 1408", fake.Blights[1], "the same tiles taken off");
            Expect.Equal(0, fake.BlightTiles.Count, "none left");
            Expect.True(!Terrain.IsBlighted(1280f, 1280f), "the corner is clean");
            Expect.Equal(before, world.Printed.Count, "no report: the centre is clean");
            onCorner.End();

            Terrain.Blight(Bounds.FromCenter(new Vector2(1344f, 1344f), new Vector2(64f, 64f)), Game.Instance);
            Expect.Equal("on 1280 1280 1408 1408", fake.Blights[fake.Blights.Count - 1], "a rect inside one tile asks for that tile");
            Terrain.Blight(Bounds.FromCorners(new Vector2(1500f, 1500f), new Vector2(1700f, 1530f)), Game.Instance);
            Expect.Equal("on 1408 1408 1792 1536", fake.Blights[fake.Blights.Count - 1], "edges out to the tile lines, a thin rect too");
        }

        /// <summary>A cleanse whose centre stays blighted (a building's blight) is reported.</summary>
        public static void CleanseReported(FakeWorld world)
        {
            var fake = Flat();
            fake.Blighted = (x, y) => true;
            var before = world.Printed.Count;
            Terrain.Cleanse(1280f, 1280f, 300f, Game.Instance);
#if DEBUG
            Expect.Equal(before + 1, world.Printed.Count, "one report");
            Expect.True(world.Printed[before].Contains("building"), "it says why: " + world.Printed[before]);
#else
            Expect.Equal(before, world.Printed.Count, "a release build reports nothing");
#endif
        }

        /// <summary>The newest water tint held shows, and white when none is.</summary>
        public static void WaterTint(FakeWorld world)
        {
            var fake = Flat();
            var red = Terrain.WaterTint(new Color(255, 0, 0), Game.Instance);
            var blue = Terrain.WaterTint(new Color(0, 0, 255), Game.Instance);
            Expect.Equal("0 0 255 255", fake.Tints[1], "blue");
            red.End();
            Expect.Equal("0 0 255 255", fake.Tints[2], "blue still");
            blue.End();
            Expect.Equal("255 255 255 255", fake.Tints[3], "white");
        }

        /// <summary>Spread makes a change a quarter second's growth wider each step, ends the one before, and stops at the radius.</summary>
        public static void Spread(FakeWorld world)
        {
            var fake = Flat();
            var holder = Game.Instance.Add(new Holder());
            Terrain.Spread(100f, 200f, (radius, scope) => Terrain.Blight(1280f, 1280f, radius, scope), holder);
            Expect.Equal("on 1280 1280 50", fake.Blights[0], "a quarter second's growth at once");
            world.Advance(0.25f);
            Expect.Equal("on 1280 1280 100", fake.Blights[1], "the full radius");
            Expect.Equal("off 1280 1280 50", fake.Blights[2], "the one before ends");
            Expect.Equal("on 1280 1280 100", fake.Blights[3], "the one held is made again");
            var count = fake.Blights.Count;
            world.Advance(1f);
            Expect.Equal(count, fake.Blights.Count, "it stops at the radius");
            holder.End();
            Expect.Equal("off 1280 1280 100", fake.Blights[count], "the scope ends the last");
        }

        /// <summary>Trail lays a piece where its unit is, another once it moved 64, and each ends after its seconds.</summary>
        public static void Trail(FakeWorld world)
        {
            var fake = Flat();
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.PlaceUnit(handle, 1280f, 1280f);
            var footman = Unit.Of(handle)!;
            var holder = Game.Instance.Add(new Holder());
            Terrain.Trail(footman, 1f, (x, y, scope) => Terrain.SetTile(x, y, Tile.LordaeronSummerGrass, 10f, scope), holder);
            Expect.Equal(Tile.LordaeronSummerGrass, Terrain.Tile(1280f, 1280f), "a piece at once");
            world.PlaceUnit(handle, 1300f, 1280f);
            world.Advance(0.25f);
            Expect.Equal(1, fake.Paints, "no piece for 20");
            world.PlaceUnit(handle, 1408f, 1280f);
            world.Advance(0.25f);
            Expect.Equal(Tile.LordaeronSummerGrass, Terrain.Tile(1408f, 1280f), "a piece for 128");
            world.Advance(0.6f);
            Expect.Equal(Tile.LordaeronSummerDirt, Terrain.Tile(1280f, 1280f), "the first ended after a second");
            Expect.Equal(Tile.LordaeronSummerGrass, Terrain.Tile(1408f, 1280f), "the second not yet");
            holder.End();
            Expect.Equal(Tile.LordaeronSummerDirt, Terrain.Tile(1408f, 1280f), "the scope ends the rest");
        }
    }
}
