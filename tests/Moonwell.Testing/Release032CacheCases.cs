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

        /// <summary>Close empties the cache with the game's flush and ends its use: reads give the defaults, stores and a save do nothing, a second Close changes nothing; another cache of the file is its own (since 0.60.0).</summary>
        public static void CloseCache(FakeWorld world)
        {
            var cache = GameCache.Open("closing.w3v");
            var other = GameCache.Open("closing-other.w3v");
            cache.StoreInteger("m", "k", 7);
            other.StoreInteger("m", "k", 8);
            Expect.Equal(false, cache.IsClosed, "open at first");
            cache.Close();
            Expect.Equal(true, cache.IsClosed, "closed");
            Expect.Equal(0, cache.GetInteger("m", "k"), "emptied");
            Expect.Equal(0, world.CacheOf("closing.w3v")!.Integers.Count, "the game's cache is empty");
            cache.StoreInteger("m", "k", 9);
            Expect.Equal(0, cache.GetInteger("m", "k"), "a store after does nothing");
            Expect.Equal(0, world.CacheOf("closing.w3v")!.Integers.Count, "and does not reach the game's cache");
            Expect.Equal(false, cache.Has("m", "k", CacheKind.Integer), "Has gives false");
            Expect.Equal(false, cache.Save(), "a save gives false");
            Expect.Equal(0, world.CacheOf("closing.w3v")!.Saves, "and is not made");
            cache.Close();
            Expect.Equal(8, other.GetInteger("m", "k"), "another cache is its own");
        }

        /// <summary>W3Mmd builds the format's message lines, starts with init lines for each person, stores each in MMD.Dat under val:N with its check, and the first person's machine syncs it.</summary>
        public static void W3MmdMessages(FakeWorld world)
        {
            W3Mmd.Reset();
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            var one = Player.One;
            W3Mmd.DefineVariable("kills", W3MmdType.Integer, W3MmdGoal.High, W3MmdSuggest.Leaderboard);
            W3Mmd.SetVariable(one, "kills", 3);
            W3Mmd.AddToVariable(one, "kills", 2.0f);
            W3Mmd.SetVariable(one, "hero name", "Arthas Menethil");
            W3Mmd.SetFlag(one, W3MmdFlag.Winner);
            W3Mmd.DefineEvent("tower dies", 1, "Tower {0} died");
            W3Mmd.Event("tower dies", "north gate");
            W3Mmd.Custom("round", "2 of 3");
            var lines = W3Mmd.Messages;
            Expect.Equal("init version 1 1", lines[0], "the first line");
            var at = lines.Count - 8;
            Expect.Equal("DefVarP kills int high leaderboard", lines[at], "a definition");
            Expect.Equal("VarP 0 kills = 3", lines[at + 1], "a set");
            Expect.Equal("VarP 0 kills += 2", lines[at + 2], "an add");
            Expect.Equal("VarP 0 hero\\ name = Arthas\\ Menethil", lines[at + 3], "spaces are marked");
            Expect.Equal("FlagP 0 winner", lines[at + 4], "a flag");
            Expect.Equal("DefEvent tower\\ dies 1 Tower\\ {0}\\ died", lines[at + 5], "an event definition");
            Expect.Equal("Event tower\\ dies north\\ gate", lines[at + 6], "an event");
            Expect.Equal("custom round 2\\ of\\ 3", lines[at + 7], "a custom line");
            var cache = world.CacheOf("MMD.Dat")!;
            Expect.Equal("MMD.Dat", W3Mmd.Cache!.File, "the cache");
            var n = at + 3;
            Expect.Equal(n * lines[n].Length % 127, cache.Integers["val:" + n + "|" + lines[n]], "each line is stored as val:N with its check");
            // Only the first person's machine syncs; the twin run, as the second person's machine, syncs nothing.
            if (world.IsLocal(one.Handle))
            {
                Expect.Equal(lines.Count, cache.Synced.Count, "synced by the first person's machine");
                Expect.Equal("val:0|init version 1 1|Integer", cache.Synced[0], "the first sync");
            }
            else
            {
                Expect.Equal(0, cache.Synced.Count, "not synced by another machine");
            }
        }
    }
}
