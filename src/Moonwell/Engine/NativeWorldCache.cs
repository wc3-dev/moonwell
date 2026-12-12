namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Opens a game cache by file name.</summary>
        public gamecache CacheOpen(string file)
        {
            return Natives.InitGameCache(file);
        }

        /// <summary>Stores a whole number.</summary>
        public void CacheStoreInteger(gamecache cache, string mission, string key, int value)
        {
            Natives.StoreInteger(cache, mission, key, value);
        }

        /// <summary>Stores a real number.</summary>
        public void CacheStoreReal(gamecache cache, string mission, string key, float value)
        {
            Natives.StoreReal(cache, mission, key, value);
        }

        /// <summary>Stores a true or false.</summary>
        public void CacheStoreBoolean(gamecache cache, string mission, string key, bool value)
        {
            Natives.StoreBoolean(cache, mission, key, value);
        }

        /// <summary>Stores a text.</summary>
        public void CacheStoreString(gamecache cache, string mission, string key, string value)
        {
            Natives.StoreString(cache, mission, key, value);
        }

        /// <summary>Reads a whole number.</summary>
        public int CacheGetInteger(gamecache cache, string mission, string key)
        {
            return Natives.GetStoredInteger(cache, mission, key);
        }

        /// <summary>Reads a real number.</summary>
        public float CacheGetReal(gamecache cache, string mission, string key)
        {
            return Natives.GetStoredReal(cache, mission, key);
        }

        /// <summary>Reads a true or false.</summary>
        public bool CacheGetBoolean(gamecache cache, string mission, string key)
        {
            return Natives.GetStoredBoolean(cache, mission, key);
        }

        /// <summary>Reads a text.</summary>
        public string CacheGetString(gamecache cache, string mission, string key)
        {
            return Natives.GetStoredString(cache, mission, key) ?? string.Empty;
        }

        /// <summary>Whether a value of a kind is stored.</summary>
        public bool CacheHas(gamecache cache, string mission, string key, CacheKind kind)
        {
            switch (kind)
            {
                case CacheKind.Integer:
                    return Natives.HaveStoredInteger(cache, mission, key);
                case CacheKind.Real:
                    return Natives.HaveStoredReal(cache, mission, key);
                case CacheKind.Boolean:
                    return Natives.HaveStoredBoolean(cache, mission, key);
                default:
                    return Natives.HaveStoredString(cache, mission, key);
            }
        }

        /// <summary>Syncs a value of a kind from this machine to every machine.</summary>
        public void CacheSync(gamecache cache, string mission, string key, CacheKind kind)
        {
            switch (kind)
            {
                case CacheKind.Integer:
                    Natives.SyncStoredInteger(cache, mission, key);
                    break;
                case CacheKind.Real:
                    Natives.SyncStoredReal(cache, mission, key);
                    break;
                case CacheKind.Boolean:
                    Natives.SyncStoredBoolean(cache, mission, key);
                    break;
                default:
                    Natives.SyncStoredString(cache, mission, key);
                    break;
            }
        }

        /// <summary>Forgets a value of a kind.</summary>
        public void CacheFlush(gamecache cache, string mission, string key, CacheKind kind)
        {
            switch (kind)
            {
                case CacheKind.Integer:
                    Natives.FlushStoredInteger(cache, mission, key);
                    break;
                case CacheKind.Real:
                    Natives.FlushStoredReal(cache, mission, key);
                    break;
                case CacheKind.Boolean:
                    Natives.FlushStoredBoolean(cache, mission, key);
                    break;
                default:
                    Natives.FlushStoredString(cache, mission, key);
                    break;
            }
        }

        /// <summary>Forgets a mission.</summary>
        public void CacheFlushMission(gamecache cache, string mission)
        {
            Natives.FlushStoredMission(cache, mission);
        }

        /// <summary>Forgets the whole cache.</summary>
        public void CacheFlushAll(gamecache cache)
        {
            Natives.FlushGameCache(cache);
        }

        /// <summary>Saves the cache to its file.</summary>
        public bool CacheSave(gamecache cache)
        {
            return Natives.SaveGameCache(cache);
        }
    }
}
