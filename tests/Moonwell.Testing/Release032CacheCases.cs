namespace Moonwell.Testing
{
    /// <summary>Cases for J457 in release/0.32.0: the game cache and W3MMD match results, observed through the fake world.</summary>
    public static class Release032CacheCases
    {
        /// <summary>A cache stores each kind under a mission and a key, reads them back, tells what it has, syncs, flushes and saves; the fake records all of it.</summary>
        public static void StoreAndRead(FakeWorld world)
        {
            var cache = GameCache.Open("cases.w3v");
            Expect.Equal("cases.w3v", cache.File, "the file name");
            Expect.True(world.CacheOf("cases.w3v") != null, "the fake knows the cache");
            Expect.True(!cache.Has("m", "k", CacheKind.Integer), "nothing stored");
            Expect.Equal(0, cache.GetInteger("m", "k"), "0 for none");
            cache.StoreInteger("m", "k", 7);
            cache.StoreReal("m", "r", 1.5f);
            cache.StoreBoolean("m", "b", true);
            cache.StoreString("m", "s", "text");
            Expect.Equal(7, cache.GetInteger("m", "k"), "an integer");
            Expect.Near(1.5f, cache.GetReal("m", "r"), "a real");
            Expect.True(cache.GetBoolean("m", "b"), "a boolean");
            Expect.Equal("text", cache.GetString("m", "s"), "a string");
            Expect.True(cache.Has("m", "k", CacheKind.Integer) && !cache.Has("m", "k", CacheKind.String), "Has by kind");
            Expect.Equal("text", world.CacheOf("cases.w3v")!.Text("m", "s"), "the fake holds what the map stored");
            cache.Sync("m", "k", CacheKind.Integer);
            Expect.Equal("m|k|Integer", string.Join(",", world.CacheOf("cases.w3v")!.Synced.ToArray()), "the sync is recorded");
            cache.Flush("m", "k", CacheKind.Integer);
            Expect.True(!cache.Has("m", "k", CacheKind.Integer), "flushed");
            cache.FlushMission("m");
            Expect.Equal("", cache.GetString("m", "s"), "the mission flushed");
            cache.StoreInteger("n", "k", 1);
            cache.FlushAll();
            Expect.Equal(0, cache.GetInteger("n", "k"), "everything flushed");
            Expect.True(cache.Save(), "saved");
            Expect.Equal(1, world.CacheOf("cases.w3v")!.Saves, "the save is counted");
            Expect.True(GameCache.Open("cases.w3v") != cache, "every open makes a new cache");
        }

        /// <summary>W3Mmd builds the format's message lines, starts with init lines for each person, stores each as msg:N in MMD.Dat and syncs it.</summary>
        public static void W3MmdMessages(FakeWorld world)
        {
            W3Mmd.Reset();
            var one = Player.One;
            W3Mmd.DefineVariable("kills", W3MmdType.Integer, W3MmdGoal.High, W3MmdSuggest.Leaderboard);
            W3Mmd.SetVariable(one, "kills", 3);
            W3Mmd.AddToVariable(one, "kills", 2.0f);
            W3Mmd.SetVariable(one, "hero name", "Arthas Menethil");
            W3Mmd.SetFlag(one, W3MmdFlag.Winner);
            W3Mmd.DefineEvent("tower dies", 1, "Tower {0} died");
            W3Mmd.Event("tower dies", "north gate");
            W3Mmd.Custom("round 2");
            var lines = W3Mmd.Messages;
            Expect.Equal("init version 0 1", lines[0], "the first line");
            var at = lines.Count - 8;
            Expect.Equal("DefVarP kills int high leaderboard", lines[at], "a definition");
            Expect.Equal("VarP 0 kills = 3", lines[at + 1], "a set");
            Expect.Equal("VarP 0 kills += 2", lines[at + 2], "an add");
            Expect.Equal("VarP 0 hero\\ name = Arthas\\ Menethil", lines[at + 3], "spaces are marked");
            Expect.Equal("FlagP 0 winner", lines[at + 4], "a flag");
            Expect.Equal("DefEvent tower\\ dies 1 Tower\\ {0}\\ died", lines[at + 5], "an event definition");
            Expect.Equal("Event tower\\ dies north\\ gate", lines[at + 6], "an event");
            Expect.Equal("custom round\\ 2", lines[at + 7], "a custom line");
            var cache = world.CacheOf("MMD.Dat")!;
            Expect.Equal("MMD.Dat", W3Mmd.Cache!.File, "the cache");
            Expect.Equal(lines[at + 3], cache.Text("MMD.Dat", "msg:" + (at + 3)), "each line is stored as msg:N");
            Expect.Equal(lines.Count, cache.Synced.Count, "and synced");
            Expect.Equal("MMD.Dat|msg:0|String", cache.Synced[0], "the first sync");
        }
    }
}
