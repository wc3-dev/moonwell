using System;
using System.Collections.Generic;
using System.ComponentModel;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>A destructable of the game: an object of its declared class, which holds the components the class starts with.</summary>
    public class Destructable : Widget
    {
        /// <summary>The table behind DestructableHooks, made on first use so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static HookTable? destructableHooks;

        /// <summary>The reactions of destructables; declared here, so that an override in a subclass is found.</summary>
        internal static HookTable DestructableHooks
        {
            get
            {
                if (destructableHooks == null)
                {
                    destructableHooks = new HookTable(typeof(Destructable), new string[] { "OnDeath", "OnRestored" }, new int[] { Hook.OnDeath, Hook.OnRestored });
                }

                return destructableHooks;
            }
        }

        /// <summary>The bit mask of the reactions this class overrides, worked out when the destructable is taken in.</summary>
        internal int Mask;

        /// <summary>The Hook2 bit mask of the reactions this class overrides, worked out with Mask.</summary>
        internal int Mask2;

        /// <summary>Whether the world has been asked to deliver this destructable's death, once.</summary>
        internal bool watched;

        /// <summary>The life last read or set.</summary>
        internal float lastLife;

        /// <summary>The most life last read or set.</summary>
        internal float lastMaxLife;

        /// <summary>Whether Open is killing the destructable, so that its death runs no OnDeath.</summary>
        internal bool opening;

        /// <summary>Whether Hide was called last, not Show.</summary>
        internal bool hidden;

        /// <summary>The animation speed last set.</summary>
        internal float animationSpeed = 1.0f;

        /// <summary>The components the class starts with, added in order when the destructable is taken in. Assigning a new list drops what a parent class listed.</summary>
        protected List<DestructableComponent> Components { get; set; } = new List<DestructableComponent>();

        /// <summary>The game's handle of the destructable.</summary>
        [LocalSafe]
        public destructable Handle { get; internal set; } = null!;

        /// <summary>The type id of the destructable, as the game read it when it was taken in.</summary>
        [LocalSafe]
        public int TypeId { get; internal set; }

        /// <summary>The x of the destructable, as the game read it when it was taken in; a destructable does not move, and the value stays once it is gone.</summary>
        [LocalSafe]
        public float X { get; internal set; }

        /// <summary>The y of the destructable, as the game read it when it was taken in; a destructable does not move, and the value stays once it is gone.</summary>
        [LocalSafe]
        public float Y { get; internal set; }

        /// <summary>The starting components, which the runtime adds in order when the destructable is taken in.</summary>
        internal List<DestructableComponent> StartComponents => Components;

        /// <summary>The id of the type whose declared values the destructable reads: its type id, else, while its constructor runs, the id its class is registered with, else 0.</summary>
        internal int DeclaredTypeId => TypeId != 0 ? TypeId : ObjectTypes.IdOfClass(this);

        /// <summary>The value the destructable's type declares for a field, which a shared member reads when the destructable has no handle (in its constructor). Here, the value the build wrote for the map; the standard classes read their own declared values on .NET.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual T DeclaredValue<T>(string field)
        {
            // The build has no world; the classes it reads override this.
#if MOONWELL_LUA
            if (Runtime.World == null)
#else
            if (!Runtime.HasWorld)
#endif
            {
                return default(T)!;
            }

            var value = Runtime.World.TypeValue(DeclaredTypeId, field);
            return value == null ? default(T)! : (T)value;
        }

        /// <summary>Declares the value of a field for the destructable's class, which a shared member does when it is set with no handle. Here, nothing: in the game the values are the build's; the standard classes keep them on .NET.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected virtual void Declare(string field, object value)
        {
        }

        /// <summary>Whether a getter that read 0 read it from a destructable the game has removed: the game gives 0 for everything then, and the type id 0, before the sweep finds it. The getter then keeps the last value instead of the 0.</summary>
        internal bool RemovedByGame()
        {
            return Runtime.World.DestructableTypeId(Handle) == 0;
        }

        /// <summary>The destructable's life. Setting it keeps a fraction and stays at most the most life; 0.4 or less kills it (0.405 does not), and OnDeath runs inside the call. Setting it on a dead destructable does nothing, as the game would leave a stump that reads the life: Restore brings one back. Once the game has removed it, the last life read or set, and setting does nothing.</summary>
        [LocalSafe]
        public float Life
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.Life, nameof(Life));
                    return lastLife;
                }

                var now = Runtime.World.DestructableLifeOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Life, nameof(Life));
                    return lastLife;
                }

                if (Local.Depth == 0)
                {
                    lastLife = now;
                    Keep(Kept.Life);
                }

                return now;
            }

            set
            {
                if (IsAlive)
                {
                    Runtime.World.PutDestructableLife(Handle, value);
                    lastLife = IsGone ? 0.0f : Runtime.World.DestructableLifeOf(Handle);
                    Keep(Kept.Life);
                    PathingHook.Tell(X, Y);
                }
            }
        }

        /// <summary>The most life the destructable can have, which the game keeps as a whole number (80.7 is 81). A full destructable stays full, and one above a lower most falls to it. Once the game has removed it, the last value read or set, and setting does nothing. In a declared class's constructor, the most life every destructable of the class starts with (bhps).</summary>
        [LocalSafe]
        public float MaxLife
        {
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<float>("bhps");
                }

                if (IsGone)
                {
                    CheckKept(Kept.MaxLife, nameof(MaxLife));
                    return lastMaxLife;
                }

                var now = Runtime.World.DestructableMaxLifeOf(Handle);
                if (now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.MaxLife, nameof(MaxLife));
                    return lastMaxLife;
                }

                if (Local.Depth == 0)
                {
                    lastMaxLife = now;
                    Keep(Kept.MaxLife);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    Declare("bhps", value);
                    return;
                }

                if (!IsGone)
                {
                    Runtime.World.PutDestructableMaxLife(Handle, value);
                    lastMaxLife = Runtime.World.DestructableMaxLifeOf(Handle);
                    lastLife = Runtime.World.DestructableLifeOf(Handle);
                    Keep(Kept.MaxLife | Kept.Life);
                }
            }
        }

        /// <summary>Whether the destructable is alive: its life is above 0. False once the game has removed it.</summary>
        [LocalSafe]
        public bool IsAlive => !IsGone && Runtime.World.DestructableLifeOf(Handle) > 0.0f;

        /// <summary>Whether the destructable is a tree: its type's "Targeted As" holds tree, which the build writes into the map's object Lua for a map that calls IsTree or uses the interactions package. False in a map built without that table (one with no <c>Moonwell.Objects</c>). A read of a table; it makes nothing and changes nothing.</summary>
        [LocalSafe]
        public bool IsTree()
        {
            return Runtime.World.IsTreeType(TypeId);
        }

        /// <summary>The facing of a destructable made without one, in degrees, as a unit's. A type with a fixed rotation keeps its own.</summary>
        public const float DefaultFacing = 270.0f;

        /// <summary>Creates a destructable of a type at a place, in a scope, which removes it when it ends, with a facing (270 degrees without one), a scale and a variation (its type's first model without one). The game puts it on its own grid, which X and Y read: a tree asked at 1000 stands at 960. Throws a MoonwellException naming the id when the game makes no destructable of the type.</summary>
        public static Destructable Create(int typeId, float x, float y, Scope scope, float facing = DefaultFacing, float scale = 1.0f, int variation = 0)
        {
            return TakeInMade(Runtime.World.SpawnDestructable(typeId, x, y, facing, scale, variation), typeId, scope);
        }

        /// <summary>Creates a destructable as <c>Create</c> does, standing at a height (CreateDestructableZ): the game draws one made without a height at the ground as it was, sunk into ground raised since (probe 11-13), so give a tree on a hill the ground's height, <c>Terrain.Height(x, y)</c>.</summary>
        public static Destructable Create(int typeId, float x, float y, float z, Scope scope, float facing = DefaultFacing, float scale = 1.0f, int variation = 0)
        {
            return TakeInMade(Runtime.World.SpawnDestructableAt(typeId, x, y, z, facing, scale, variation), typeId, scope);
        }

        /// <summary>Takes in a destructable just made, in a scope; throws naming the type when the game made none.</summary>
        private static Destructable TakeInMade(destructable handle, int typeId, Scope scope)
        {
            if (handle == null)
            {
                throw new MoonwellException("Destructable.Create: the game made no destructable of type " + Names.IdText(typeId));
            }

            var made = KnownDestructables.TakeIn(handle, scope)!;
            if (made.Parent == null)
            {
                scope.Adopt(made);
            }

            PathingHook.Tell(made.X, made.Y);

            return made;
        }

        /// <summary>Creates a destructable of a registered class at a place, in a scope, which removes it when it ends, with a facing (270 degrees without one), a scale and a variation.</summary>
        public static T Create<T>(float x, float y, Scope scope, float facing = DefaultFacing, float scale = 1.0f, int variation = 0)
            where T : Destructable
        {
            return (T)Create(ObjectTypes.IdOf<T>(), x, y, scope, facing, scale, variation);
        }

        /// <summary>Creates a destructable of a registered class at a place and a height, as <c>Create(typeId, x, y, z, scope)</c> does.</summary>
        public static T Create<T>(float x, float y, float z, Scope scope, float facing = DefaultFacing, float scale = 1.0f, int variation = 0)
            where T : Destructable
        {
            return (T)Create(ObjectTypes.IdOf<T>(), x, y, z, scope, facing, scale, variation);
        }

        /// <summary>
        /// Swaps this destructable for another of a type, in the same place and the same scope (or in <c>Game.Instance</c> when
        /// it has none), and returns the new one: the game keeps no facing, scale or variation to read back, so they are given,
        /// as <c>Create</c> takes them, and are not this one's. The new one is made first, standing at the ground's height
        /// there, and this one is removed after, so a type the game makes none of throws (naming the id) and leaves this one
        /// as it was. This one is gone after: its <c>IsGone</c> reads true and it takes no more calls. Its components, life,
        /// name and tint are not carried over. Throws on a destructable that is gone.
        /// </summary>
        public Destructable Replace(int typeId, float facing = DefaultFacing, float scale = 1.0f, int variation = 0)
        {
            if (IsGone || HasEnded)
            {
                throw new MoonwellException("Destructable.Replace: the destructable is gone");
            }

            var scope = Parent ?? Game.Instance;
            var x = X;
            var y = Y;
            var made = Create(typeId, x, y, Runtime.World.GroundZ(x, y), scope, facing, scale, variation);
            End();
            return made;
        }

        /// <summary>Swaps this destructable for one of a registered class, as <c>Replace(typeId)</c> does.</summary>
        public T Replace<T>(float facing = DefaultFacing, float scale = 1.0f, int variation = 0)
            where T : Destructable
        {
            return (T)Replace(ObjectTypes.IdOf<T>(), facing, scale, variation);
        }

        /// <summary>Kills the destructable through the game (KillDestructable): OnDeath runs once, inside this call. It stays in the game, dead, until it is removed or restored. Does nothing to a dead destructable, and once it is gone.</summary>
        public void Kill()
        {
            if (IsAlive)
            {
                Runtime.World.SlayDestructable(Handle);
                lastLife = 0.0f;
                Keep(Kept.Life);
                PathingHook.Tell(X, Y);
            }
        }

        /// <summary>Brings a dead destructable back to life at its most life, with its birth animation when asked, and runs OnRestored and then its components' inside this call. Does nothing to a living destructable, and once it is gone. A destructable brought back with the native DestructableRestoreLife runs no OnRestored, as the game tells nothing.</summary>
        public void Restore(bool showBirth = false)
        {
            if (IsGone || IsAlive)
            {
                return;
            }

            Runtime.World.RestoreDestructable(Handle, MaxLife, showBirth);
            lastLife = Runtime.World.DestructableLifeOf(Handle);
            Keep(Kept.Life);
            IsOpen = false;
            PathingHook.Tell(X, Y);
            if (!HasEnded && (Mask & Hook.OnRestored) != 0)
            {
                try
                {
                    OnRestored();
                }
                catch (Exception error)
                {
                    Errors.Report(this, ".OnRestored", error);
                }
            }

            var count = BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = ComponentAt(i) as DestructableComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnRestored) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnRestored();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnRestored", error);
                }
            }

            EndDispatch();
        }

        /// <summary>Whether Open opened the destructable, a gate, and nothing has closed or restored it since.</summary>
        [LocalSafe]
        public bool IsOpen { get; private set; }

        /// <summary>Opens a gate as World Editor's gate action does: kills it, which takes its pathing away, and plays its "death alternate" animation. No OnDeath runs, as the code opening it knows. A gate destroyed earlier shows as opened. Does nothing to an open gate, and once it is gone.</summary>
        public void Open()
        {
            if (IsGone || IsOpen)
            {
                return;
            }

            if (IsAlive)
            {
                opening = true;
                Runtime.World.SlayDestructable(Handle);
                opening = false;
                lastLife = 0.0f;
                Keep(Kept.Life);
                PathingHook.Tell(X, Y);
            }

            Runtime.World.AnimateDestructable(Handle, "death alternate", false);
            IsOpen = true;
        }

        /// <summary>Closes a gate as World Editor's gate action does: one that is open or destroyed comes back at its most life with its birth animation, then stands. No OnRestored runs. Does nothing once it is gone.</summary>
        public void Close()
        {
            if (IsGone)
            {
                return;
            }

            if (!IsAlive)
            {
                Runtime.World.RestoreDestructable(Handle, MaxLife, true);
                lastLife = Runtime.World.DestructableLifeOf(Handle);
                Keep(Kept.Life);
                PathingHook.Tell(X, Y);
            }

            Runtime.World.AnimateDestructable(Handle, "stand", false);
            IsOpen = false;
        }

        /// <summary>Whether the destructable is shown: true until Hide. A hidden destructable keeps its life and is still found (seen 11-08).</summary>
        [LocalSafe]
        public bool IsShown => !hidden;

        /// <summary>Shows a destructable that Hide hid. Does nothing once it is gone.</summary>
        public void Show()
        {
            if (!IsGone)
            {
                Runtime.World.DisplayDestructable(Handle, true);
                hidden = false;
            }
        }

        /// <summary>Hides the destructable from sight (ShowDestructable). It keeps its life and is still found (seen 11-08). Does nothing once it is gone.</summary>
        public void Hide()
        {
            if (!IsGone)
            {
                Runtime.World.DisplayDestructable(Handle, false);
                hidden = true;
            }
        }

        /// <summary>Plays an animation of the destructable's model by name (SetDestructableAnimation): "death", "birth", "stand hit", or any name the model has. Does nothing once it is gone.</summary>
        public void PlayAnimation(string name)
        {
            if (!IsGone)
            {
                Runtime.World.AnimateDestructable(Handle, name, false);
            }
        }

        /// <summary>Queues an animation of the destructable's model by name, to play after the one playing (QueueDestructableAnimation). Does nothing once it is gone.</summary>
        public void QueueAnimation(string name)
        {
            if (!IsGone)
            {
                Runtime.World.AnimateDestructable(Handle, name, true);
            }
        }

        /// <summary>The speed of the destructable's animations as a factor of the model's own (SetDestructableAnimationSpeed). It reads what was set, 1 unless set, as the game keeps none to read. Once it is gone, setting does nothing.</summary>
        [LocalSafe]
        public float AnimationSpeed
        {
            get
            {
                return animationSpeed;
            }

            set
            {
                if (!IsGone)
                {
                    animationSpeed = value;
                    Runtime.World.PaceDestructableAnimations(Handle, value);
                }
            }
        }

        /// <summary>Tints the destructable's model (SetDestructableVertexColor); each value is clamped to 0-255, and an alpha of 0 makes it see-through. The game keeps no tint to read back. Does nothing once it is gone.</summary>
        public void Tint(int red, int green, int blue, int alpha = 255)
        {
            if (!IsGone)
            {
                Runtime.World.TintDestructable(Handle, Clamp(red), Clamp(green), Clamp(blue), Clamp(alpha));
            }
        }

        /// <summary>Tints the destructable's model in a colour, its alpha included; as Tint(red, green, blue, alpha).</summary>
        public void Tint(Color color)
        {
            Tint(color.R, color.G, color.B, color.A);
        }

        private static int Clamp(int value)
        {
            return value < 0 ? 0 : value > 255 ? 255 : value;
        }

        /// <summary>Whether attacks and spells leave the destructable whole. Setting its Life or Kill still kills an invulnerable one (seen 11-08). False once it is gone, and setting does nothing.</summary>
        [LocalSafe]
        public bool Invulnerable
        {
            get
            {
                return !IsGone && Runtime.World.DestructableInvulnerableOf(Handle);
            }

            set
            {
                if (!IsGone)
                {
                    Runtime.World.PutDestructableInvulnerable(Handle, value);
                }
            }
        }

        /// <summary>The name of the destructable's type, without World Editor's suffix ("Long Stone Bridge"). The game gives it in each player's language, so it is read only inside Local.For. Empty once it is gone. In a declared class's constructor, the name of the class's type (bnam), the same on every machine; the game has no way to rename one destructable.</summary>
        public string Name
        {
            [MachineLocal]
            get
            {
                if (Handle == null)
                {
                    return DeclaredValue<string>("bnam") ?? string.Empty;
                }

                return IsGone ? string.Empty : Runtime.World.DestructableNameOf(Handle);
            }

            protected set
            {
                if (Handle == null)
                {
                    Declare("bnam", value);
                }
            }
        }

        /// <summary>The height up to which the destructable hides what is behind it from units' sight: its type's value (a tree 230, a barrel 0) until set. 0 once it is gone, and setting does nothing.</summary>
        [LocalSafe]
        public float OccluderHeight
        {
            get
            {
                return IsGone ? 0.0f : Runtime.World.DestructableOccluderHeightOf(Handle);
            }

            set
            {
                if (!IsGone)
                {
                    Runtime.World.PutDestructableOccluderHeight(Handle, value);
                }
            }
        }

        /// <summary>A destructable an editor placed in the map, trees among them, by World Editor's name for it without <c>gg_dest_</c>: its type's id and its number, <c>LTlt_0012</c>. Matched at the start of the game to the nearest of its type to its place, as the game may move it a little; null when the map has no such destructable or it is gone. The build checks a name written as a literal; <c>Placed.Destructables</c> lists every one but the trees.</summary>
        public static Destructable? Named(string name)
        {
            return Of(PlacedDestructables.Find(name));
        }

        /// <summary>The destructables whose place is within a radius of a point, as a new list; see the form that fills a list. Not for Local.For code.</summary>
        public static List<Destructable> InRange(float x, float y, float radius, Func<Destructable, bool>? where = null)
        {
            var results = new List<Destructable>();
            InRange(x, y, radius, results, where);
            return results;
        }

        /// <summary>Clears the list and fills it with the destructables of the game whose place is within a radius of a point, trees included, in the game's order (EnumDestructablesInRect over the square round the point, padded by a 32 cell as the game lists by the cell that holds a place, then the distance decides); returns how many. Needs no package: it asks the game at each call. Each one found that the runtime has not met is taken in, as Destructable.Of does. A destructable with no life left is in it, so test IsAlive for the standing. A negative radius finds nothing. The filter, when given, keeps those it accepts. Not for Local.For code.</summary>
        public static int InRange(float x, float y, float radius, List<Destructable> results, Func<Destructable, bool>? where = null)
        {
            results.Clear();
            if (radius < 0.0f)
            {
                return 0;
            }

            var world = Runtime.World;
            var handles = new List<destructable>();
            var pad = radius + 32.0f;
            world.DestructablesInRect(x - pad, y - pad, x + pad, y + pad, handles);
            var limit = radius * radius;
            for (var i = 0; i < handles.Count; i++)
            {
                var dx = world.DestructableX(handles[i]) - x;
                var dy = world.DestructableY(handles[i]) - y;
                if (dx * dx + dy * dy > limit)
                {
                    continue;
                }

                var found = Of(handles[i]);
                if (found != null && !found.IsGone && (where == null || where(found)))
                {
                    results.Add(found);
                }
            }

            return results.Count;
        }

        /// <summary>The object of a game destructable: made when it is first seen; null for null or for one the game has removed.</summary>
        public static Destructable? Of(destructable? handle)
        {
            if (handle == null)
            {
                return null;
            }

            return KnownDestructables.TakeIn(handle, null);
        }

        /// <summary>Adds a component to the destructable, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null)
            where T : DestructableComponent
        {
            var added = AddComponent(component, heldBy);
            WatchIfWanted(Mask | added.Mask);
            return added;
        }

        /// <summary>Removes the destructable from the game: it ends, which runs its OnLeave.</summary>
        public void Remove() => End();

        /// <summary>Runs once, when the destructable comes into the game, after its starting components are added.</summary>
        protected virtual void OnCreated()
        {
        }

        /// <summary>Runs when the destructable leaves the game, before its components end; HasEnded is still false here. It runs once for each OnCreated: one made in a scope that had already ended, which ends at once, runs neither.</summary>
        protected virtual void OnLeave()
        {
        }

        /// <summary>Runs OnCreated; Destructables calls it, since a map overrides the hook as protected.</summary>
        internal void CallEnter()
        {
            OnCreated();
        }

        /// <summary>Runs when the destructable dies, before the components see it.</summary>
        public virtual void OnDeath()
        {
        }

        /// <summary>Runs when Restore brings the destructable back to life, before the components see it.</summary>
        public virtual void OnRestored()
        {
        }

        /// <summary>Asks the world to deliver this destructable's death, once, when a mask has the death bit.</summary>
        internal void WatchIfWanted(int mask)
        {
            if ((mask & Hook.OnDeath) != 0 && !watched && !HasEnded)
            {
                Runtime.World.WatchDeath(Handle);
                watched = true;
            }
        }

        /// <summary>Tells the interactions package, if there is one; runs OnLeave; the components then end, and the destructable leaves the game. One that never came in, as one made in a scope that had ended, runs neither, as it ran no OnCreated.</summary>
        protected sealed override void OnEnd()
        {
            if (!entered)
            {
                return;
            }

            Hooks.CallEnding(this);
            try
            {
                OnLeave();
            }
            catch (Exception error)
            {
                Errors.Report(this, ".OnLeave", error);
            }
        }

        /// <summary>Removes the destructable from the game unless the game has already, and forgets it.</summary>
        internal override void Finish()
        {
            PathingHook.Tell(X, Y);
            if (watched)
            {
                Runtime.World.UnwatchDeath(Handle);
                watched = false;
            }

            if (!IsGone)
            {
                Runtime.World.DeleteDestructable(Handle);
                IsGone = true;
            }

            KnownDestructables.Forget(this);
        }
    }
}
