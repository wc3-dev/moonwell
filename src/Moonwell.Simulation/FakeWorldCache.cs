using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>A game cache in the fake world: what a map stored in it, kept in memory, and what it synced and saved. Nothing is written to a file.</summary>
    public sealed class FakeGameCache
    {
        /// <summary>The handle the map holds.</summary>
        internal readonly gamecache Handle = new gamecache();

        /// <summary>The file name the cache was opened with.</summary>
        public string File = "";

        /// <summary>The whole numbers stored, by "mission|key".</summary>
        public Dictionary<string, int> Integers = new Dictionary<string, int>();

        /// <summary>The real numbers stored, by "mission|key".</summary>
        public Dictionary<string, float> Reals = new Dictionary<string, float>();

        /// <summary>The true or false values stored, by "mission|key".</summary>
        public Dictionary<string, bool> Booleans = new Dictionary<string, bool>();

        /// <summary>The texts stored, by "mission|key".</summary>
        public Dictionary<string, string> Strings = new Dictionary<string, string>();

        /// <summary>Each sync asked for, in order, as "mission|key|Kind" (the kind as <see cref="CacheKind"/> names it).</summary>
        public List<string> Synced = new List<string>();

        /// <summary>How many times the cache was saved.</summary>
        public int Saves;

        /// <summary>The name a value is kept under.</summary>
        public static string Name(string mission, string key)
        {
            return mission + "|" + key;
        }

        /// <summary>The text stored under a mission and a key; empty when none.</summary>
        public string Text(string mission, string key)
        {
            return Strings.TryGetValue(Name(mission, key), out var value) ? value : "";
        }

        /// <summary>The texts stored under a mission, in the order of their keys as stored, as "key=text".</summary>
        public List<string> TextsOf(string mission)
        {
            var found = new List<string>();
            var prefix = mission + "|";
            foreach (var entry in Strings)
            {
                if (entry.Key.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    found.Add(entry.Key.Substring(prefix.Length) + "=" + entry.Value);
                }
            }

            return found;
        }
    }

    /// <summary>The fake world's game caches.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The caches the runtime opened, in the order opened.</summary>
        public List<FakeGameCache> Caches = new List<FakeGameCache>();

        private readonly Dictionary<gamecache, FakeGameCache> caches = new Dictionary<gamecache, FakeGameCache>();

        /// <summary>The first cache opened with a file name; null when none was.</summary>
        public FakeGameCache? CacheOf(string file)
        {
            for (var i = 0; i < Caches.Count; i++)
            {
                if (Caches[i].File == file)
                {
                    return Caches[i];
                }
            }

            return null;
        }

        private FakeGameCache Cache(gamecache handle)
        {
            return caches[handle];
        }

        /// <summary>Opens a cache and records it.</summary>
        public gamecache CacheOpen(string file)
        {
            var made = new FakeGameCache { File = file };
            Caches.Add(made);
            caches[made.Handle] = made;
            return made.Handle;
        }

        /// <summary>Stores a whole number.</summary>
        public void CacheStoreInteger(gamecache cache, string mission, string key, int value)
        {
            Cache(cache).Integers[FakeGameCache.Name(mission, key)] = value;
        }

        /// <summary>Stores a real number.</summary>
        public void CacheStoreReal(gamecache cache, string mission, string key, float value)
        {
            Cache(cache).Reals[FakeGameCache.Name(mission, key)] = value;
        }

        /// <summary>Stores a true or false.</summary>
        public void CacheStoreBoolean(gamecache cache, string mission, string key, bool value)
        {
            Cache(cache).Booleans[FakeGameCache.Name(mission, key)] = value;
        }

        /// <summary>Stores a text.</summary>
        public void CacheStoreString(gamecache cache, string mission, string key, string value)
        {
            Cache(cache).Strings[FakeGameCache.Name(mission, key)] = value;
        }

        /// <summary>Reads a whole number; 0 when none.</summary>
        public int CacheGetInteger(gamecache cache, string mission, string key)
        {
            return Cache(cache).Integers.TryGetValue(FakeGameCache.Name(mission, key), out var value) ? value : 0;
        }

        /// <summary>Reads a real number; 0 when none.</summary>
        public float CacheGetReal(gamecache cache, string mission, string key)
        {
            return Cache(cache).Reals.TryGetValue(FakeGameCache.Name(mission, key), out var value) ? value : 0.0f;
        }

        /// <summary>Reads a true or false; false when none.</summary>
        public bool CacheGetBoolean(gamecache cache, string mission, string key)
        {
            return Cache(cache).Booleans.TryGetValue(FakeGameCache.Name(mission, key), out var value) && value;
        }

        /// <summary>Reads a text; empty when none.</summary>
        public string CacheGetString(gamecache cache, string mission, string key)
        {
            return Cache(cache).Text(mission, key);
        }

        /// <summary>Whether a value of a kind is stored.</summary>
        public bool CacheHas(gamecache cache, string mission, string key, CacheKind kind)
        {
            var held = Cache(cache);
            var name = FakeGameCache.Name(mission, key);
            switch (kind)
            {
                case CacheKind.Integer:
                    return held.Integers.ContainsKey(name);
                case CacheKind.Real:
                    return held.Reals.ContainsKey(name);
                case CacheKind.Boolean:
                    return held.Booleans.ContainsKey(name);
                default:
                    return held.Strings.ContainsKey(name);
            }
        }

        /// <summary>Records a sync; the fake has one machine's cache, so nothing else changes.</summary>
        public void CacheSync(gamecache cache, string mission, string key, CacheKind kind)
        {
            Cache(cache).Synced.Add(FakeGameCache.Name(mission, key) + "|" + kind);
        }

        /// <summary>Forgets a value of a kind.</summary>
        public void CacheFlush(gamecache cache, string mission, string key, CacheKind kind)
        {
            var held = Cache(cache);
            var name = FakeGameCache.Name(mission, key);
            switch (kind)
            {
                case CacheKind.Integer:
                    held.Integers.Remove(name);
                    break;
                case CacheKind.Real:
                    held.Reals.Remove(name);
                    break;
                case CacheKind.Boolean:
                    held.Booleans.Remove(name);
                    break;
                default:
                    held.Strings.Remove(name);
                    break;
            }
        }

        /// <summary>Forgets every value of a mission.</summary>
        public void CacheFlushMission(gamecache cache, string mission)
        {
            var held = Cache(cache);
            var prefix = mission + "|";
            var integers = Prefixed(held.Integers.Keys, prefix);
            for (var i = 0; i < integers.Count; i++)
            {
                held.Integers.Remove(integers[i]);
            }

            var reals = Prefixed(held.Reals.Keys, prefix);
            for (var i = 0; i < reals.Count; i++)
            {
                held.Reals.Remove(reals[i]);
            }

            var booleans = Prefixed(held.Booleans.Keys, prefix);
            for (var i = 0; i < booleans.Count; i++)
            {
                held.Booleans.Remove(booleans[i]);
            }

            var strings = Prefixed(held.Strings.Keys, prefix);
            for (var i = 0; i < strings.Count; i++)
            {
                held.Strings.Remove(strings[i]);
            }
        }

        private static List<string> Prefixed(IEnumerable<string> keys, string prefix)
        {
            var found = new List<string>();
            foreach (var key in keys)
            {
                if (key.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    found.Add(key);
                }
            }

            return found;
        }

        /// <summary>Forgets every value of the cache.</summary>
        public void CacheFlushAll(gamecache cache)
        {
            var held = Cache(cache);
            held.Integers.Clear();
            held.Reals.Clear();
            held.Booleans.Clear();
            held.Strings.Clear();
        }

        /// <summary>Counts a save, which succeeds.</summary>
        public bool CacheSave(gamecache cache)
        {
            Cache(cache).Saves++;
            return true;
        }
    }
}
