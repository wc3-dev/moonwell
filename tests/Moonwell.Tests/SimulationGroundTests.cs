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
            data.CreateType();
            using var stream = new MemoryStream();
            made.Save(stream);
            stream.Position = 0;
            emitted = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromStream(stream);
            return (Map)Activator.CreateInstance(emitted.GetType("GroundMap")!)!;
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
