using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// The physics package's world in a Simulation, so that missiles, pushes and walls run on the fake's own units: a unit's
    /// size, structure, flying and fly height are the fake's, a push puts a unit at an x or a y as SetUnitX and SetUnitY
    /// do (its orders kept), and the world's bounds are the fake's. The ground is the terrain package's, which the test
    /// is installed at the start of a map that references the physics package, or by <c>InstallPathing</c>, flat at 0. Effects are the fake's own; images and sounds are made and
    /// drawn nowhere, as a simulation has no picture or sound; no destructable is a placed bridge, so no deck is ground.
    /// </summary>
    internal sealed class SimulatedPhysicsWorld : IPhysicsWorld
    {
        private readonly FakeWorld world;

        private SimulatedPhysicsWorld(FakeWorld world)
        {
            this.world = world;
        }

        /// <summary>Makes a fake world the game's own world of the physics package, which installs itself on it at its first use as it does on the game's; Simulation.Start calls it after the runtime is made, and FakeWorld.Install lets it go.</summary>
        internal static void Install(FakeWorld world)
        {
            Physics.native = new SimulatedPhysicsWorld(world);
        }

        /// <summary>Makes an effect at a place on the ground.</summary>
        public effect AddEffect(string model, float x, float y) => world.MakeEffect(model, x, y);

        /// <summary>Puts an effect at a place and height.</summary>
        public void SetEffectPosition(effect target, float x, float y, float z) => world.PlaceEffect(target, x, y, z);

        /// <summary>Turns an effect.</summary>
        public void SetEffectOrientation(effect target, float yaw, float pitch, float roll) => world.TurnEffect(target, yaw, pitch, roll);

        /// <summary>Sets an effect's scale.</summary>
        public void SetEffectScale(effect target, float scale) => world.ScaleEffect(target, scale);

        /// <summary>Tints an effect, keeping the opacity it had (255 until set).</summary>
        public void SetEffectColor(effect target, int red, int green, int blue)
        {
            var tint = world.EffectOf(target).Tint;
            world.TintEffect(target, red, green, blue, tint == null ? 255 : tint[3]);
        }

        /// <summary>Sets an effect's opacity, keeping the tint it had (white until set).</summary>
        public void SetEffectAlpha(effect target, int alpha)
        {
            var tint = world.EffectOf(target).Tint;
            world.TintEffect(target, tint == null ? 255 : tint[0], tint == null ? 255 : tint[1], tint == null ? 255 : tint[2], alpha);
        }

        /// <summary>Ends an effect with its death.</summary>
        public void RemoveEffect(effect target) => world.EndEffect(target, true);

        /// <summary>Makes an image that is drawn nowhere.</summary>
        public image CreateShadow(string file, float size, float x, float y) => new image();

        /// <summary>Does nothing: an image is drawn nowhere.</summary>
        public void MoveImage(image target, float size, float x, float y)
        {
        }

        /// <summary>Does nothing: an image is drawn nowhere.</summary>
        public void SetImageAlpha(image target, int alpha)
        {
        }

        /// <summary>Does nothing: an image is drawn nowhere.</summary>
        public void RemoveImage(image target)
        {
        }

        /// <summary>Makes a sound that is heard nowhere.</summary>
        public sound CreateLoopingSound(string path, float x, float y, float z) => new sound();

        /// <summary>Does nothing: a sound is heard nowhere.</summary>
        public void MoveSound(sound target, float x, float y, float z)
        {
        }

        /// <summary>Does nothing: a sound is heard nowhere.</summary>
        public void SetLoopVolume(sound target, int volume)
        {
        }

        /// <summary>Does nothing: a sound is heard nowhere.</summary>
        public void StopLoop(sound target)
        {
        }

        /// <summary>Does nothing: a sound is heard nowhere.</summary>
        public void PlaySoundAt(string path, float x, float y, float z)
        {
        }

        /// <summary>A unit's collision size, from the fake.</summary>
        public float CollisionSize(unit target) => world.CollisionSizeOf(target);

        /// <summary>Whether a unit is a structure, from the fake.</summary>
        public bool IsStructure(unit target) => world.IsStructure(target);

        /// <summary>Whether a unit flies, from the fake.</summary>
        public bool IsFlying(unit target) => world.CanFly(target);

        /// <summary>The fly height of a unit's type, from the fake.</summary>
        public float DefaultFlyHeight(unit target) => world.DefaultFlyHeightOf(target);

        /// <summary>Puts a unit at an x and keeps its y and its orders.</summary>
        public void PlaceUnitX(unit target, float x) => world.PlaceUnit(target, x, world.UnitY(target));

        /// <summary>Puts a unit at a y and keeps its x and its orders.</summary>
        public void PlaceUnitY(unit target, float y) => world.PlaceUnit(target, world.UnitX(target), y);

        /// <summary>No destructable is placed in a simulation's map, so none is found.</summary>
        public destructable? FindPlacedDestructable(int type, float x, float y) => null;

        /// <summary>The fake's world bounds.</summary>
        public void WorldBounds(out float minX, out float minY, out float maxX, out float maxY)
        {
            var bounds = world.WorldBounds();
            minX = bounds[0];
            minY = bounds[1];
            maxX = bounds[2];
            maxY = bounds[3];
        }
    }
}
