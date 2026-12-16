namespace Moonwell
{
    /// <summary>The kinds of value a game cache holds that code can ask about, sync or forget by kind.</summary>
    public enum CacheKind
    {
        /// <summary>A whole number.</summary>
        Integer = 0,

        /// <summary>A real number.</summary>
        Real = 1,

        /// <summary>A true or false.</summary>
        Boolean = 2,

        /// <summary>A text.</summary>
        String = 3,
    }

    /// <summary>
    /// The game's cache: values kept by a mission and a key, per kind, in a file. Moonwell's own use is match results for
    /// W3MMD (<see cref="W3Mmd"/>); a map may keep its own values in one. Units are not offered (StoreUnit and RestoreUnit).
    /// <para>
    /// Sync rules. The Store calls change the game's state as every machine runs them alike, so they are refused inside
    /// <c>Local.For</c> (<c>[ChangesState]</c>), as is <see cref="Open"/>, which makes a handle. The reads and <see cref="Sync"/>
    /// may be called anywhere. <see cref="Sync"/> sends the value this machine holds to every machine (SyncStored*), and
    /// the replay records it: called on every machine after the same Stores, as W3MMD does, it changes nothing the machines
    /// do not already hold, and only the record is made. Moonwell offers no store for one machine alone, because a store
    /// inside <c>Local.For</c> is refused; to give every machine what one player knows, use <c>Sharing</c> (its request and
    /// answer ride the sync messages), not a cache. At most 255 caches are open in a game; each <see cref="Open"/> makes a new one.
    /// </para>
    /// </summary>
    public sealed class GameCache
    {
        private readonly gamecache handle;

        private bool closed;

        private GameCache(gamecache handle, string file)
        {
            this.handle = handle;
            File = file;
        }

        /// <summary>The file name the cache was opened with (the game writes it under its own folder when <see cref="Save"/> is called).</summary>
        public string File { get; }

        /// <summary>Opens a cache by its file name; every call makes a new cache, even for a name already open.</summary>
        [CreatesHandle]
        public static GameCache Open(string file)
        {
            return new GameCache(Runtime.World.CacheOpen(file), file);
        }

        /// <summary>Stores a whole number under a mission and a key, replacing what was there.</summary>
        [ChangesState]
        public void StoreInteger(string mission, string key, int value)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheStoreInteger(handle, mission, key, value);
        }

        /// <summary>Stores a real number under a mission and a key, replacing what was there.</summary>
        [ChangesState]
        public void StoreReal(string mission, string key, float value)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheStoreReal(handle, mission, key, value);
        }

        /// <summary>Stores a true or false under a mission and a key, replacing what was there.</summary>
        [ChangesState]
        public void StoreBoolean(string mission, string key, bool value)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheStoreBoolean(handle, mission, key, value);
        }

        /// <summary>Stores a text under a mission and a key, replacing what was there.</summary>
        [ChangesState]
        public void StoreString(string mission, string key, string value)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheStoreString(handle, mission, key, value);
        }

        /// <summary>The whole number stored under a mission and a key; 0 when none.</summary>
        public int GetInteger(string mission, string key)
        {
            if (closed)
            {
                return 0;
            }

            return Runtime.World.CacheGetInteger(handle, mission, key);
        }

        /// <summary>The real number stored under a mission and a key; 0 when none.</summary>
        public float GetReal(string mission, string key)
        {
            if (closed)
            {
                return 0.0f;
            }

            return Runtime.World.CacheGetReal(handle, mission, key);
        }

        /// <summary>The true or false stored under a mission and a key; false when none.</summary>
        public bool GetBoolean(string mission, string key)
        {
            if (closed)
            {
                return false;
            }

            return Runtime.World.CacheGetBoolean(handle, mission, key);
        }

        /// <summary>The text stored under a mission and a key; empty when none.</summary>
        public string GetString(string mission, string key)
        {
            if (closed)
            {
                return "";
            }

            return Runtime.World.CacheGetString(handle, mission, key);
        }

        /// <summary>Whether a value of a kind is stored under a mission and a key.</summary>
        public bool Has(string mission, string key, CacheKind kind)
        {
            if (closed)
            {
                return false;
            }

            return Runtime.World.CacheHas(handle, mission, key, kind);
        }

        /// <summary>Sends the value of a kind this machine holds under a mission and a key to every machine, and the replay records it (see the class text for the rules).</summary>
        public void Sync(string mission, string key, CacheKind kind)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheSync(handle, mission, key, kind);
        }

        /// <summary>Forgets the value of a kind under a mission and a key.</summary>
        [ChangesState]
        public void Flush(string mission, string key, CacheKind kind)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheFlush(handle, mission, key, kind);
        }

        /// <summary>Forgets every value of a mission.</summary>
        [ChangesState]
        public void FlushMission(string mission)
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheFlushMission(handle, mission);
        }

        /// <summary>Forgets every value of the cache.</summary>
        [ChangesState]
        public void FlushAll()
        {
            if (closed)
            {
                return;
            }

            Runtime.World.CacheFlushAll(handle);
        }

        /// <summary>
        /// Lets go of the cache (since 0.60.0): it is emptied with the game's FlushGameCache, the one call the game has for it,
        /// and every call on it after does nothing, reads give 0, false or "" and Save gives false, as the game's handle does
        /// after that flush (seen). The game has no call that destroys a cache, and whether this gives one of the 255 back is
        /// not known: a map that opens a file's cache again and again should keep the one it opened. A second Close does nothing.
        /// </summary>
        [ChangesState]
        public void Close()
        {
            if (closed)
            {
                return;
            }

            closed = true;
            Runtime.World.CacheFlushAll(handle);
        }

        /// <summary>Whether Close was called on the cache.</summary>
        [LocalSafe]
        public bool IsClosed => closed;

        /// <summary>Writes the cache to its file; false when the game could not (SaveGameCache).</summary>
        [ChangesState]
        public bool Save()
        {
            if (closed)
            {
                return false;
            }

            return Runtime.World.CacheSave(handle);
        }
    }
}
