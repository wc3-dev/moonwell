using System.Reflection;
using System.Reflection.Emit;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>The input world a simulation installs by itself for a map that references the input package, on .NET: before any OnGameStart, from what the map's code names.</summary>
    public class SimulationInputTests
    {
        /// <summary>Sets the camera and reads the keyboard in OnGameStart, as a map that starts with a camera does.</summary>
        private sealed class CameraAtStart : GameComponent
        {
            public bool KeyboardRead;

            public override void OnGameStart()
            {
                Player.One.Camera().SetDistance(3000f);
                Player.One.Camera().PanTo(500f, 600f, 0f);
                KeyboardRead = !Player.One.Keyboard().IsDown(Key.W);
            }
        }

        /// <summary>Plays a cinematic at its start that moves every watcher's camera and ends.</summary>
        private sealed class CinematicAtStart : GameComponent
        {
            public bool Ended;

            public override void OnGameStart()
            {
                var cine = Cinematic.Play(Scene, this);
                cine.Ended += skipped => Ended = true;
            }

            private static IEnumerable<Wait> Scene(Cinematic cine)
            {
                cine.Camera().PanTo(900f, 100f, 2f);
                yield return Wait.Seconds(2f);
            }
        }

        private sealed class StartMap : Map
        {
            public StartMap(params GameComponent[] components)
            {
                Slots.Add(new Slot(0, new Team("Blue"), Controller.User), new Slot(1, new Team("Red"), Controller.User));
                foreach (var component in components)
                {
                    Components.Add(component);
                }
            }
        }

        private static bool ErrorShown(Simulation sim)
        {
            return sim.World.Printed.Any(line => line.StartsWith("Moonwell", StringComparison.Ordinal));
        }

        /// <summary>A camera call in OnGameStart works: the world is in place before any component starts, so the call is not the throw that ended the rest of the start, and the keyboard reads too.</summary>
        [Fact]
        public void A_camera_call_in_OnGameStart_works()
        {
            var start = new CameraAtStart();
            var sim = Simulation.Start(new StartMap(start));
            Assert.False(ErrorShown(sim), string.Join("; ", sim.World.Printed));
            Assert.True(start.KeyboardRead);
            Assert.Equal(3000f, sim.CameraOf(Player.One).Distance);
            Assert.Equal(500f, sim.CameraOf(Player.One).TargetX);
            Assert.Equal(2000f, sim.CameraOf(Player.Two).Distance);
        }

        /// <summary>A cinematic whose scene moves the camera plays to its end, the cameras of the people watching moving as time passes.</summary>
        [Fact]
        public void A_cinematic_that_moves_the_camera_plays()
        {
            var start = new CinematicAtStart();
            var sim = Simulation.Start(new StartMap(start));
            sim.Run(1f);
            Assert.False(start.Ended);
            Assert.InRange(sim.CameraOf(Player.One).TargetX, 1f, 899f);
            sim.Run(3f);
            Assert.True(start.Ended);
            Assert.False(ErrorShown(sim), string.Join("; ", sim.World.Printed));
            Assert.Equal(900f, sim.CameraOf(Player.One).TargetX);
            Assert.Equal(900f, sim.CameraOf(Player.Two).TargetX);
        }

        /// <summary>A map of this assembly names the keyboard, the mouse and the mouse's position, so a simulation installs all three, as the build would for its code.</summary>
        [Fact]
        public void The_keyboard_and_the_mouse_are_installed_for_the_code_that_names_them()
        {
            var sim = Simulation.Start(new StartMap(new CameraAtStart()));
            sim.Press(Player.One, Key.W);
            sim.ClickGround(Player.One, 10f, 20f);
            sim.MoveMouse(Player.One, 30f, 40f);
            Assert.Equal(30f, Player.One.Mouse().X);
        }

        /// <summary>A game started with no map has no input world until the test installs one, and a later game lets go of an earlier one's.</summary>
        [Fact]
        public void A_game_with_no_map_has_none_until_installed_and_a_later_start_forgets_it()
        {
            Simulation.Start(new StartMap());
            Assert.NotNull(Player.One.Camera());
            var bare = Simulation.Start();
            Assert.Throws<InvalidOperationException>(() => Player.One.Camera());
            Assert.Throws<ExpectationFailed>(() => bare.CameraOf(Player.One));
            bare.World.SetSlot(0, SlotState.Playing, Controller.User);
            bare.InstallInput();
            Assert.Equal(2000f, bare.CameraOf(Player.One).Distance);
            bare.Press(Player.One, Key.W);
            Assert.False(Player.One.Keyboard().IsDown(Key.W));
        }

        /// <summary>A map whose assembly does not reference the input package gets no input world: nothing of it reads one.</summary>
        [Fact]
        public void A_map_of_an_assembly_that_does_not_reference_the_package_gets_none()
        {
            var made = new PersistedAssemblyBuilder(new AssemblyName("MapWithoutInput"), typeof(object).Assembly);
            var module = made.DefineDynamicModule("MapWithoutInput");
            var type = module.DefineType("PlainMap", TypeAttributes.Public | TypeAttributes.Class, typeof(Map));
            var constructor = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, Type.EmptyTypes);
            var il = constructor.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call, typeof(Map).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, Type.EmptyTypes)!);
            il.Emit(OpCodes.Ret);
            type.CreateType();
            using var stream = new MemoryStream();
            made.Save(stream);
            stream.Position = 0;
            var assembly = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromStream(stream);
            var map = (Map)Activator.CreateInstance(assembly.GetType("PlainMap")!)!;
            var sim = Simulation.Start(map);
            Assert.Throws<ExpectationFailed>(() => sim.CameraOf(Player.One));
            Assert.Throws<InvalidOperationException>(() => Player.One.Camera());
        }
    }
}
