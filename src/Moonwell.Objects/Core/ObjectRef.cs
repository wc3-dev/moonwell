using System;

namespace Moonwell.Objects
{
    /// <summary>A declared class a field points to, or none.</summary>
    /// @CSharpLua.Ignore
    public sealed class ObjectRef<T>
    {
        // A Type, the id text of an object that has no class of the field's kind, or "" for a reference cleared to none.
        private object? entry;

        /// <summary>The class the field points to; null when none was set, or when it points to an id.</summary>
        internal Type? Type
        {
            get { return entry as Type; }
        }

        /// <summary>What the field points to: a <see cref="System.Type"/>, the id text of a standard object with no class, or null.</summary>
        internal object? Entry
        {
            get { return entry; }
            set { entry = value; }
        }

        /// <summary>Points the field to this class.</summary>
        public void Set<TObject>()
            where TObject : T
        {
            entry = typeof(TObject);
        }

        /// <summary>
        /// Points the field to the object of an id that has no class of the field's kind to name it by (an object kept in the
        /// object files), as a standard class's constructor writes it.
        /// </summary>
        /// <exception cref="ArgumentException">The id is empty.</exception>
        public void Set(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("an object id is not empty", nameof(id));
            }

            entry = id;
        }

        /// <summary>
        /// Points the field to no object, where the game's data has none and the standard object has one: a summoning ability that
        /// summons nothing at a level, an item with no cooldown group (it shares no cooldown with an item that keeps its base's group, but
        /// two cleared items share one with each other).
        /// </summary>
        public void Clear()
        {
            entry = string.Empty;
        }

        /// <summary>Whether the field was cleared to no object.</summary>
        [LocalSafe]
        public bool IsNone()
        {
            return entry is string text && text.Length == 0;
        }

        /// <summary>Whether the field points to this class.</summary>
        [LocalSafe]
        public bool Is<TObject>()
            where TObject : T
        {
            return Type == typeof(TObject);
        }

        /// <summary>Whether the field points to the object of this id.</summary>
        [LocalSafe]
        public bool Is(string id)
        {
            return entry is string text && text == id;
        }
    }
}
