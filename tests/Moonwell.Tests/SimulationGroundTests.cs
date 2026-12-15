using System.Reflection;
using System.Reflection.Emit;

namespace Moonwell.Tests
{
    /// <summary>The size and ground a simulation takes from the terrain data the map's last build wrote into its assembly, or from the options.</summary>
    public class SimulationGroundTests
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

        private sealed class PlainMap : Map
        {
        }

        // A map in an assembly of its own with the terrain data of a map 4 tiles across and 3 up: 5 by 4 corners, from (-256, -192), two tiles listed, the left two columns of corners on the first.
        private static Assembly? emitted;

        private static Map MapOfFourByThree()
        {
            if (emitted != null)
            {
                return (Map)Activator.CreateInstance(emitted.GetType("GroundMap")!)!;
            }

            var made = new PersistedAssemblyBuilder(new AssemblyName("MapWithGround"), typeof(object).Assembly);
            var module = made.DefineDynamicModule("MapWithGround");
            var map = module.DefineType("GroundMap", TypeAttributes.Public | TypeAttributes.Class, typeof(Map));
            var constructor = map.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, Type.EmptyTypes);
            var il = constructor.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(Map).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, Type.EmptyTypes)!);
            il.Emit(OpCodes.Ret);
            map.CreateType();

            var data = module.DefineType("Moonwell.Generated.TerrainData", TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.Abstract | TypeAttributes.Sealed);
            Constant(data, "Columns", typeof(int), 5);
            Constant(data, "Rows", typeof(int), 4);
            Constant(data, "Left", typeof(float), -256f);
            Constant(data, "Bottom", typeof(float), -192f);
            Constant(data, "PlayableLeft", typeof(float), -128f);
            Constant(data, "PlayableBottom", typeof(float), -64f);
            Constant(data, "PlayableRight", typeof(float), 128f);
            Constant(data, "PlayableTop", typeof(float), 64f);
            var value = (49152 << 7) | (2 << 3) | (1 << 3);
            var corner = new string(new[] { Alphabet[(value >> 18) & 63], Alphabet[(value >> 12) & 63], Alphabet[(value >> 6) & 63], Alphabet[value & 63] });
            Text(data, "Corners", string.Concat(Enumerable.Repeat(corner, 20)));
            Text(data, "Tiles", "LdrtLrok");
            var tiles = new System.Text.StringBuilder();
            for (var row = 0; row < 4; row++)
            {
                tiles.Append("AABBB");
            }

            Text(data, "CornerTiles", tiles.ToString());
            Constant(data, "SimulatedPathingColumns", typeof(int), 16);
            Constant(data, "SimulatedPathingRows", typeof(int), 12);
            Text(data, "SimulatedPathing", Moonwell.Build.SimulatedPathingCodec.Encode(PathingOfFourByThree()));
            data.CreateType();
            using var stream = new MemoryStream();
            made.Save(stream);
            stream.Position = 0;
            emitted = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromStream(stream);
            return (Map)Activator.CreateInstance(emitted.GetType("GroundMap")!)!;
        }

        // The pathing of that map, 16 by 12 cells of 32 from (-256, -192): a ring of two cells that allows nothing (as the file has its bits: 8 is "not water"), deep water (not walkable or buildable) at x -64 to 0 and y -64 to 0, and one column of cells not buildable at x 64 to 96, y -64 to 0.
        private static byte[] PathingOfFourByThree()
        {
            var cells = new byte[16 * 12];
            for (var row = 0; row < 12; row++)
            {
                for (var column = 0; column < 16; column++)
                {
                    var value = 8;
                    if (column < 2 || column >= 14 || row < 2 || row >= 10)
                    {
                        value = 15;
                    }
                    else if (column >= 6 && column <= 7 && row >= 4 && row <= 5)
                    {
                        value = 1 | 4;
                    }
                    else if (column == 10 && row >= 4 && row <= 5)
                    {
                        value = 4 | 8;
                    }

                    cells[(row * 16) + column] = (byte)value;
                }
            }

            return cells;
        }

        private static void Constant(TypeBuilder type, string name, Type kind, object value)
        {
            type.DefineField(name, kind, FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal).SetConstant(value);
        }

        private static void Text(TypeBuilder type, string name, string text)
        {
            var method = type.DefineMethod(name, MethodAttributes.Public | MethodAttributes.Static, typeof(string), Type.EmptyTypes);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldstr, text);
            il.Emit(OpCodes.Ret);
        }

        /// <summary>A map built with terrain data gives the world its own size, and the ground its cliff-free heights, its tiles and blight, which the test reads back as the map painted them and as the map's code changes them.</summary>
        [Fact]
        public void The_world_takes_the_maps_size_and_tiles()
        {
            var sim = Simulation.Start(MapOfFourByThree());
            Assert.Equal(new[] { -256f, -192f, 256f, 192f }, sim.World.WorldBounds());
            Assert.False(Terrain.IsInstalled);
            sim.InstallPathing();
            Assert.True(Terrain.IsInstalled);
            Assert.Equal(ObjectTypes.FourCC("Ldrt"), Terrain.Tile(-256f, 64f));
            Assert.Equal(ObjectTypes.FourCC("Lrok"), Terrain.Tile(128f, 64f));
            Assert.False(Terrain.IsBlighted(0f, 0f));
            Terrain.Blight(0f, 0f, 100f, Game.Instance);
            Assert.True(Terrain.IsBlighted(0f, 0f));
            Assert.False(Terrain.IsBlighted(200f, 150f));
            Terrain.SetTile(128f, 64f, ObjectTypes.FourCC("Ldrt"), 40f, Game.Instance);
            sim.Run(2f);
            Assert.Equal(ObjectTypes.FourCC("Ldrt"), Terrain.Tile(128f, 64f));
        }

        /// <summary>The ground answers from the map's pathing file: a ring that allows nothing, deep water, a cell not buildable, and a point past the edge reads the edge's cell.</summary>
        [Fact]
        public void The_ground_is_the_maps_pathing()
        {
            var sim = Simulation.Start(MapOfFourByThree());
            sim.InstallPathing();
            Assert.True(Terrain.IsWalkable(0f, 0f));
            Assert.True(Terrain.IsFlyable(0f, 0f));
            Assert.True(Terrain.IsBuildable(0f, 0f));
            Assert.False(Terrain.IsWater(0f, 0f));
            Assert.False(Terrain.IsWalkable(-250f, 0f));
            Assert.False(Terrain.IsFlyable(-250f, 0f));
            Assert.False(Terrain.IsBuildable(-250f, 0f));
            Assert.True(Terrain.IsWalkable(-190f, 0f));
            Assert.False(Terrain.IsWalkable(-30f, -30f));
            Assert.False(Terrain.IsBuildable(-30f, -30f));
            Assert.True(Terrain.IsFlyable(-30f, -30f));
            Assert.True(Terrain.IsWater(-30f, -30f));
            Assert.True(Terrain.IsWalkable(80f, -30f));
            Assert.False(Terrain.IsBuildable(80f, -30f));
            Assert.True(Terrain.IsBuildable(80f, 40f));
            Assert.False(Terrain.IsWalkable(-4000f, 0f));
            Assert.False(Terrain.IsWalkable(0f, 9000f));
        }

        /// <summary>What a test sets lies on the file's cells: a block adds to them, a clear opens them (the file's wall too), and water makes a cell float.</summary>
        [Fact]
        public void The_test_shapes_the_ground_over_the_file()
        {
            var sim = Simulation.Start(MapOfFourByThree());
            var ground = sim.InstallPathing();
            ground.Block(0f, 0f, 40f, 40f, GroundKinds.Walk);
            Assert.False(Terrain.IsWalkable(20f, 20f));
            Assert.True(Terrain.IsBuildable(20f, 20f));
            ground.Clear(-256f, -64f, -200f, 64f);
            Assert.True(Terrain.IsWalkable(-250f, 0f));
            Assert.True(Terrain.IsBuildable(-250f, 0f));
            Assert.True(Terrain.IsFlyable(-250f, 0f));
            Assert.False(Terrain.IsWalkable(-250f, 100f));
            ground.Water(100f, 100f, 130f, 130f);
            Assert.True(Terrain.IsWater(110f, 110f));
            Assert.False(Terrain.IsWalkable(110f, 110f));
        }

        /// <summary>A unit's place and a path follow the file: a spot in the border lands on the nearest cell that fits, and a walk across the water is round it.</summary>
        [Fact]
        public void A_unit_cannot_stand_where_the_file_forbids()
        {
            var sim = Simulation.Start(MapOfFourByThree());
            sim.InstallPathing();
            Assert.False(Paths.CanStand(16f, -250f, 0f));
            Assert.True(Paths.CanStand(16f, 0f, 100f));
            Assert.False(Paths.CanStand(16f, -30f, -30f));
        }

        /// <summary>OpenGround keeps the ground open where the file would shape it, and a map built before 0.58.0 (no pathing text) is open.</summary>
        [Fact]
        public void OpenGround_keeps_the_ground_open()
        {
            var sim = Simulation.Start(MapOfFourByThree(), options: new StartOptions { OpenGround = true });
            sim.InstallPathing();
            Assert.True(Terrain.IsWalkable(-250f, 0f));
            Assert.True(Terrain.IsWalkable(-30f, -30f));
            Assert.False(Terrain.IsWater(-30f, -30f));
            Assert.True(Terrain.IsBuildable(80f, -30f));
            var again = Simulation.Start(MapOfFourByThree());
            again.InstallPathing();
            Assert.False(Terrain.IsWalkable(-250f, 0f));
        }

        /// <summary>The file's cells are unpacked once for a test run, not for each start.</summary>
        [Fact]
        public void The_files_cells_are_read_once()
        {
            var map = MapOfFourByThree();
            var first = MapGround.Read(map.GetType().Assembly);
            Simulation.Start(MapOfFourByThree());
            Simulation.Start(MapOfFourByThree());
            Assert.NotNull(first!.Pathing);
            Assert.Same(first, MapGround.Read(map.GetType().Assembly));
            Assert.Same(first.Pathing, MapGround.Read(map.GetType().Assembly)!.Pathing);
        }

        /// <summary>The playable area is the one the build wrote from the map's margins, not the whole of the corners; the corners' heights and cliff levels are the file's, as the package reads them.</summary>
        [Fact]
        public void The_playable_area_is_the_maps_margins()
        {
            var sim = Simulation.Start(MapOfFourByThree());
            sim.InstallPathing();
            Assert.Equal(-128f, Terrain.Playable.Min.X);
            Assert.Equal(-64f, Terrain.Playable.Min.Y);
            Assert.Equal(128f, Terrain.Playable.Max.X);
            Assert.Equal(64f, Terrain.Playable.Max.Y);
            Assert.Equal(3, Terrain.CliffLevel(0f, 64f));
            Assert.Equal(0f, Terrain.Height(0f, 64f));
        }

        /// <summary>The first query outside the ground is reported once, with the edges and how to give a size.</summary>
        [Fact]
        public void A_query_outside_is_reported_once()
        {
            var sim = Simulation.Start(MapOfFourByThree());
            sim.InstallPathing();
            Assert.True(Terrain.IsWalkable(0f, 0f));
            Assert.DoesNotContain(sim.World.Printed, line => line.Contains("outside the simulated ground"));
            Paths.CanStand(16f, 3000f, 0f);
            Paths.CanStand(16f, 4000f, 0f);
            Assert.Single(sim.World.Printed, line => line.Contains("outside the simulated ground"));
        }

        /// <summary>The options give a size where no build did, and a game with no size given keeps -4096 to 4096.</summary>
        [Fact]
        public void The_options_give_a_size_and_the_default_stays()
        {
            var sim = Simulation.Start(new PlainMap(), options: new StartOptions { TilesAcross = 96, TilesUp = 64 });
            Assert.Equal(new[] { -6144f, -4096f, 6144f, 4096f }, sim.World.WorldBounds());
            sim.InstallPathing();
            Assert.True(Terrain.IsWalkable(6000f, 4000f));
            Assert.Equal(new[] { -4096f, -4096f, 4096f, 4096f }, Simulation.Start(new PlainMap()).World.WorldBounds());
        }
    }
}
