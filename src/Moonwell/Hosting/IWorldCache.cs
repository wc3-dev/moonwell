namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Opens a game cache by its file name (InitGameCache); every call makes a new handle, and a game holds at most 255.</summary>
        gamecache CacheOpen(string file);

        /// <summary>Stores a whole number under a mission and a key.</summary>
        void CacheStoreInteger(gamecache cache, string mission, string key, int value);

        /// <summary>Stores a real number under a mission and a key.</summary>
        void CacheStoreReal(gamecache cache, string mission, string key, float value);

        /// <summary>Stores a true or false under a mission and a key.</summary>
        void CacheStoreBoolean(gamecache cache, string mission, string key, bool value);

        /// <summary>Stores a text under a mission and a key.</summary>
        void CacheStoreString(gamecache cache, string mission, string key, string value);

        /// <summary>The whole number stored under a mission and a key; 0 when none.</summary>
        int CacheGetInteger(gamecache cache, string mission, string key);

        /// <summary>The real number stored under a mission and a key; 0 when none.</summary>
        float CacheGetReal(gamecache cache, string mission, string key);

        /// <summary>The true or false stored under a mission and a key; false when none.</summary>
        bool CacheGetBoolean(gamecache cache, string mission, string key);

        /// <summary>The text stored under a mission and a key; empty when none.</summary>
        string CacheGetString(gamecache cache, string mission, string key);

        /// <summary>Whether a value of a kind is stored under a mission and a key.</summary>
        bool CacheHas(gamecache cache, string mission, string key, CacheKind kind);

        /// <summary>Sends the value of a kind this machine holds under a mission and a key to every machine (SyncStored*): the replay records it.</summary>
        void CacheSync(gamecache cache, string mission, string key, CacheKind kind);

        /// <summary>Forgets the value of a kind under a mission and a key.</summary>
        void CacheFlush(gamecache cache, string mission, string key, CacheKind kind);

        /// <summary>Forgets every value of a mission.</summary>
        void CacheFlushMission(gamecache cache, string mission);

        /// <summary>Forgets every value of the cache.</summary>
        void CacheFlushAll(gamecache cache);

        /// <summary>Writes the cache to its file (SaveGameCache); false when the game could not.</summary>
        bool CacheSave(gamecache cache);
    }
}
