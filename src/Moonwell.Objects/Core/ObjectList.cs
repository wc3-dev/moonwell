using System;
using System.Collections.Generic;
using System.Linq;

namespace Moonwell.Objects
{
    /// <summary>
    /// A list of declared classes a field holds, in order; it starts as the standard object's list. <c>Add</c> and <c>Set</c> keep
    /// each entry once, <c>Append</c> keeps a repeat where the game's data has one, and <c>At</c> changes the list of one level.
    /// </summary>
    /// <remarks>
    /// The list remembers what was done to it, in order (<see cref="Changes"/>): where the standard object has a list for each
    /// level (an upgrade's requirements), the build does the same to each level's own list (decision 72), while the list read
    /// here starts as level 1's.
    /// </remarks>
    /// @CSharpLua.Ignore
    public sealed class ObjectList<T>
#if !MOONWELL_LUA
        : IObjectList
#endif
    {
        // Each entry is a Type, or the id text of a standard object that has no standard class.
        private readonly List<object> entries;
        private readonly object[] standard;

        // What was done to the list, in order: { "add", entry }, { "remove", entry }, { "set", entries... } or
        // { "replace", old, new }, each entry a Type or the id text of a standard object with no class.
        private readonly List<object[]> changes = new List<object[]>();

        // The changes made to the list of one level (At(2).Set<A>()), by level; done after the changes of every level.
        private readonly SortedDictionary<int, ObjectList<T>> levelLists = new SortedDictionary<int, ObjectList<T>>();

        /// <summary>Gives the standard entries of a level, for a list that reads them; null starts a level's list as this one's.</summary>
        internal Func<int, IReadOnlyList<object>>? StandardAt { get; set; }

        /// <summary>Called with the number of entries after the list grew, to check it against its field's rules; null for none.</summary>
        internal Action<int>? Grew { get; set; }

        /// <summary>Makes an empty list.</summary>
        public ObjectList()
            : this(Array.Empty<object>())
        {
        }

        /// <summary>Makes a list that starts with the standard object's entries.</summary>
        internal ObjectList(IReadOnlyList<object> standard)
        {
            this.standard = standard.ToArray();
            entries = new List<object>(this.standard);
        }

        /// <summary>The number of entries in the list.</summary>
        [LocalSafe]
        public int Count
        {
            get { return entries.Count; }
        }

        /// <summary>The classes in the list, in order; ids of standard objects with no class are left out.</summary>
        internal IReadOnlyList<Type> Types
        {
            get { return entries.OfType<Type>().ToList(); }
        }

        /// <summary>The entries in order: a <see cref="Type"/>, or the id text of a standard object with no class.</summary>
        internal IReadOnlyList<object> Entries
        {
            get { return entries; }
        }

        /// <summary>The entries the list started with.</summary>
        internal IReadOnlyList<object> Standard
        {
            get { return standard; }
        }

        /// <summary>
        /// What was done to the list since it started, in order, for the build to do again on another level's list: each an
        /// array of the change's name and its entries (<c>add</c>, <c>remove</c>, <c>set</c>, <c>replace</c> old and new), an
        /// entry a <see cref="Type"/> or the id text of a standard object with no class.
        /// </summary>
        internal IReadOnlyList<object[]> Changes
        {
            get { return changes; }
        }

        /// <summary>The lists of the levels given to <see cref="At"/>, with what was done to each, by level.</summary>
        internal IReadOnlyDictionary<int, ObjectList<T>> LevelLists
        {
            get { return levelLists; }
        }

        /// <summary>What was done to the list of each level given to <see cref="At"/>, in order, by level.</summary>
        internal IReadOnlyDictionary<int, IReadOnlyList<object[]>> LevelChanges
        {
            get { return levelLists.ToDictionary(one => one.Key, one => one.Value.Changes); }
        }

        /// <summary>Adds a class to the end of the list; one already there stays where it is.</summary>
        public void Add<TObject>()
            where TObject : T
        {
            changes.Add(new object[] { "add", typeof(TObject) });
            if (!entries.Contains(typeof(TObject)))
            {
                entries.Add(typeof(TObject));
                Grew?.Invoke(entries.Count);
            }
        }

        /// <summary>
        /// Adds the object of an id to the end of the list, one that has no class to name it by (<c>Requires.Add("tec1")</c>); one
        /// already there stays where it is. A standard class's constructor writes such an entry so.
        /// </summary>
        /// <exception cref="ArgumentException">The id is empty.</exception>
        public void Add(string id)
        {
            CheckId(id);
            changes.Add(new object[] { "add", id });
            if (!entries.Contains(id))
            {
                entries.Add(id);
                Grew?.Invoke(entries.Count);
            }
        }

        /// <summary>Empties the list, as a field World Editor leaves empty is.</summary>
        public void Clear()
        {
            SetTo();
        }

        /// <summary>Takes a class out of the list; one not there changes nothing.</summary>
        public void Remove<TObject>()
            where TObject : T
        {
            changes.Add(new object[] { "remove", typeof(TObject) });
            entries.Remove(typeof(TObject));
        }

        /// <summary>Takes the object of an id out of the list, the first place it is; one not there changes nothing.</summary>
        /// <exception cref="ArgumentException">The id is empty.</exception>
        public void Remove(string id)
        {
            CheckId(id);
            changes.Add(new object[] { "remove", id });
            entries.Remove(id);
        }

        /// <summary>
        /// Adds a class to the end of the list even when it is already there, as the game's data lists an ability on an item four
        /// times; <c>Add</c> and <c>Set</c> keep each entry once. <c>Clear()</c> then <c>Append</c> for each makes a list with repeats.
        /// </summary>
        public void Append<TObject>()
            where TObject : T
        {
            changes.Add(new object[] { "append", typeof(TObject) });
            entries.Add(typeof(TObject));
            Grew?.Invoke(entries.Count);
        }

        /// <summary>Adds the object of an id to the end of the list even when it is already there; see <see cref="Append{TObject}"/>.</summary>
        /// <exception cref="ArgumentException">The id is empty.</exception>
        public void Append(string id)
        {
            CheckId(id);
            changes.Add(new object[] { "append", id });
            entries.Add(id);
            Grew?.Invoke(entries.Count);
        }

        /// <summary>
        /// The list of one level, counted from 1, for a field the game has a list for each level of (an upgrade's requirements, a
        /// spell book's spells): what is done to it is done to that level only, after what is done to this list, which is done to
        /// every level. A field with no levels fails the build.
        /// </summary>
        /// <param name="level">The level, from 1.</param>
        public ObjectList<T> At(int level)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Levels count from 1");
            }

            if (!levelLists.TryGetValue(level, out var found))
            {
                found = new ObjectList<T>(StandardAt != null ? StandardAt(level) : entries);
                found.Grew = Grew;
                levelLists[level] = found;
            }

            return found;
        }

        /// <summary>Replaces the whole list with this class.</summary>
        public void Set<T1>()
            where T1 : T
        {
            SetTo(typeof(T1));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2>()
            where T1 : T
            where T2 : T
        {
            SetTo(typeof(T1), typeof(T2));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3>()
            where T1 : T
            where T2 : T
            where T3 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6, T7>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
            where T7 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6, T7, T8>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
            where T7 : T
            where T8 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6, T7, T8, T9>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
            where T7 : T
            where T8 : T
            where T9 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
            where T7 : T
            where T8 : T
            where T9 : T
            where T10 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
            where T7 : T
            where T8 : T
            where T9 : T
            where T10 : T
            where T11 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10), typeof(T11));
        }

        /// <summary>Replaces the whole list with these classes, in order; a class given twice is kept at its first place.</summary>
        public void Set<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>()
            where T1 : T
            where T2 : T
            where T3 : T
            where T4 : T
            where T5 : T
            where T6 : T
            where T7 : T
            where T8 : T
            where T9 : T
            where T10 : T
            where T11 : T
            where T12 : T
        {
            SetTo(typeof(T1), typeof(T2), typeof(T3), typeof(T4), typeof(T5), typeof(T6), typeof(T7), typeof(T8), typeof(T9), typeof(T10), typeof(T11), typeof(T12));
        }

        /// <summary>Puts a class in the place of another; with the other absent nothing changes, and with the class already there the other is only taken out.</summary>
        public void Replace<TOld, TNew>()
            where TOld : T
            where TNew : T
        {
            changes.Add(new object[] { "replace", typeof(TOld), typeof(TNew) });
            var at = entries.IndexOf(typeof(TOld));
            if (at < 0)
            {
                return;
            }

            if (entries.Contains(typeof(TNew)))
            {
                entries.RemoveAt(at);
                return;
            }

            entries[at] = typeof(TNew);
        }

        private void SetTo(params Type[] types)
        {
            var change = new object[types.Length + 1];
            change[0] = "set";
            Array.Copy(types, 0, change, 1, types.Length);
            changes.Add(change);
            entries.Clear();
            foreach (var type in types)
            {
                if (!entries.Contains(type))
                {
                    entries.Add(type);
                }
            }

            Grew?.Invoke(entries.Count);
        }

        /// <summary>Whether the list holds this class.</summary>
        [LocalSafe]
        public bool Contains<TObject>()
            where TObject : T
        {
            return entries.Contains(typeof(TObject));
        }

        /// <summary>Whether the list holds the object of this id.</summary>
        [LocalSafe]
        public bool Contains(string id)
        {
            return entries.Contains(id);
        }

        private static void CheckId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("an object id is not empty", nameof(id));
            }
        }
    }
}
