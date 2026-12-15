using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>Something that holds what is made in it, and ends it, newest first, when it ends.</summary>
    public abstract class Scope : Scoped
    {
        // The instance fields are internal, not private, as a map's subclass may name a field of its own the same:
        // CSharp.lua gives a subclass's field a name of its own only when it sees the base's field of that name,
        // and it does not see a private one, so in Lua the two would be one field (PrivateFieldTests).

        /// <summary>Internal, as what code makes sits in the tree of scopes: a map's scope of its own is a component.</summary>
        internal Scope()
        {
        }

        /// <summary>
        /// The children in the order adopted, oldest first, null where one has left; the newest is last, as the nulls after it
        /// are cut. A list, not a chain of siblings: the game writes a saved game's Lua state by following references, and a
        /// chain of 90,000 children (Procgen's trees in one scope) ended the game at the save, where a list of 220,000 saved
        /// (3.0.1.24371, game facts 12-02).
        /// </summary>
        internal readonly List<Scoped?> childSlots = new List<Scoped?>();

        /// <summary>Whether the children are ending or have ended; a child adopted from then on ends at once.</summary>
        internal bool childrenEnded;

        /// <summary>How many children are linked to this scope.</summary>
        internal int count;

#if DEBUG
        /// <summary>The children at which a development build next reports this scope as growing (decision 262); 0 until the first report, which is the map's ScopeLeakBudget.</summary>
        internal int leakAt;

        /// <summary>How many of the children are timers of Moonwell's own work, which the leak report does not count.</summary>
        internal int ownCount;
#endif

        /// <summary>How many children this scope holds that have not ended.</summary>
        [LocalSafe]
        public int ChildCount
        {
            get
            {
                return count;
            }
        }

        /// <summary>Runs an action once after the seconds, as a timer in this scope: it ends with the scope if the scope ends first.</summary>
        public Timer After(float seconds, Action action)
        {
            Dev.Check(seconds >= 0.0f, Names.NameOf(this) + ".After: seconds must be 0 or more");
            var timer = new Timer(Runtime.Scheduler.Now(), seconds, false, action);
#if DEBUG
            timer.madeLine = Profiler.MadeLine();
#endif
            return Timer.Start(timer, this);
        }

        /// <summary>
        /// Runs an action at every interval of the seconds, as a timer in this scope, until the scope ends. Seconds of 0 or less
        /// are reported and refused in every build, since such a timer would freeze the game: the timer given back has ended and
        /// never runs (decision 74).
        /// </summary>
        public Timer Every(float seconds, Action action)
        {
            // Not more than 0, so NaN is refused too.
            if (!(seconds > 0.0f))
            {
                return Timer.Refuse(Names.NameOf(this) + ".Every", seconds, action);
            }

            var timer = new Timer(Runtime.Scheduler.Now(), seconds, true, action);
#if DEBUG
            timer.madeLine = Profiler.MadeLine();
#endif
            return Timer.Start(timer, this);
        }

        /// <summary>
        /// Runs a method that yields what it waits for, as a sequence in this scope: <c>scope.Run(Phases())</c> where
        /// <c>IEnumerable&lt;Wait&gt; Phases()</c> says what it does between its <c>yield return Wait.Seconds(5f)</c>. It starts in
        /// the instant after, so a handle given back can be kept first. It ends with the scope, at the method's end or at its End,
        /// and the waits that Cinematic's scene takes (Wait.Seconds, a fade, a line) are taken here too. An error in it is reported
        /// as one in a timer is, and ends it. A scope that has ended ends the sequence at once, and it runs nothing.
        /// </summary>
        public Sequence Run(IEnumerable<Wait> steps)
        {
            var sequence = new Sequence(steps);
            Adopt(sequence);
            if (!sequence.HasEnded)
            {
                sequence.OwnAfter(0.0f, sequence.Next);
            }

            return sequence;
        }

        /// <summary>
        /// Reads a file on a player's computer, on their machine, and hands its text to every machine once it has arrived, as a
        /// child of this scope: nothing runs if the scope ends first. A file written in this game and read before gives the text last written, not the one it held at the first read. Null when there is no file, when the player leaves first,
        /// or when they are not a person playing. With <paramref name="encrypted"/> it reads a file written with
        /// <c>encrypted: true</c>: the file is shared as it is kept and opened on every machine, and one that fails its check,
        /// as a plain or changed file does, gives null and a line in the log.
        /// </summary>
        public void ReadFile(Player player, string path, Action<string?> arrived, bool encrypted = false)
        {
            if (!encrypted)
            {
                Sharing.Request(this, player, () => PlayerFile.Read(path), arrived);
                return;
            }

            const string label = "ReadFile";
            var keyed = PlayerFile.Keyed(label);
            Sharing.Request(this, player, () => keyed ? PlayerFile.Kept(path) : null, kept => arrived(kept == null ? null : PlayerFile.Opened(player, path, kept, label)));
        }

        /// <summary>
        /// Runs <paramref name="read"/> on the player's machine only, where it may read what only that machine knows, and hands
        /// its answer to every machine once it has arrived, as a child of this scope. Null when the player leaves first or is
        /// not a person playing.
        /// </summary>
        public void Share(Player player, Func<string?> read, Action<string?> arrived)
        {
            Sharing.Request(this, player, read, arrived);
        }

        /// <summary>Shares a whole number one machine knows with every machine, as the text Share does; 0 when none arrives.</summary>
        public void Share(Player player, Func<int> read, Action<int> arrived)
        {
            Sharing.Request(this, player, () => read().ToString(), text => arrived(text != null && int.TryParse(text, out var value) ? value : 0));
        }

        /// <summary>Shares a float one machine knows with every machine, exactly, as the text Share does; 0 when none arrives.</summary>
        public void Share(Player player, Func<float> read, Action<float> arrived)
        {
            Sharing.Request(this, player, () =>
            {
                var bytes = new ByteWriter();
                bytes.WriteFloat(read());
                return bytes.ToCode();
            }, text =>
            {
                var bytes = text == null ? null : ByteReader.FromCode(text);
                arrived(bytes != null && bytes.Remaining == 4 ? bytes.ReadFloat() : 0.0f);
            });
        }

        /// <summary>Shares a bool one machine knows with every machine, as the text Share does; false when none arrives.</summary>
        public void Share(Player player, Func<bool> read, Action<bool> arrived)
        {
            Sharing.Request(this, player, () => read() ? "1" : "0", text => arrived(text == "1"));
        }

        /// <summary>
        /// Hears a chat command, a line that starts with a dash and the name, in any case: <c>Command("load", (player, rest) =>
        /// ...)</c> hears "-load X7KQ-M3PA" from any person, with the rest of the line trimmed, on every machine, as a child of
        /// this scope: it ends when the scope ends, or when the command given back ends. A name that is empty, holds a space or
        /// starts with the dash is reported and refused in every build: the command given back has ended (decision 191).
        /// </summary>
        public ChatCommand Command(string name, Action<Player, string> heard)
        {
            return ChatCommand.Make(this, name, heard);
        }

        /// <summary>
        /// Hears a chat command by the start of its word: with <c>new CommandOptions { Prefix = true }</c>, <c>Command("rr", ...)</c>
        /// hears "-rr", "-rr1" and "-rr 5" with the rest "", "1" and "5" (what follows the name, trimmed, in the case typed). The
        /// name matches in any case. With <c>Exact = true</c> the rest is everything after the name, untrimmed
        /// ("-zoom  2000" gives "  2000"). Everything else is as Command without options.
        /// </summary>
        public ChatCommand Command(string name, Action<Player, string> heard, CommandOptions options)
        {
            return ChatCommand.Make(this, name, heard, options);
        }

        /// <summary>
        /// Hears every chat line, a command or plain text, from any person, on every machine, as a child of this scope: <c>Chat((player,
        /// text) => ...)</c> gets the line as the game gives it, untrimmed. It ends when the scope ends, or when the listener given
        /// back ends. On one line the commands run first, then the listeners, each the oldest first. The game tells nothing of whether
        /// a line went to allies or to all.
        /// </summary>
        public ChatListener Chat(Action<Player, string> heard)
        {
            return ChatListener.Make(this, heard);
        }

        /// <summary>
        /// Reads a player's save from the default slot's file on their computer, and hands it to every machine once it has
        /// arrived, as a child of this scope: nothing runs if the scope ends first. Null when there is no file, when it fails
        /// its check (it is then written to the log), when the player leaves first, or when they are not a person playing.
        /// </summary>
        public void Load<T>(Player player, Action<T?> arrived)
            where T : SaveGame, new()
        {
            SaveGame.Load(this, player, SaveGame.DefaultSlot, arrived);
        }

        /// <summary>Reads a player's save from a slot's file on their computer, as Load from the default slot does.</summary>
        public void Load<T>(Player player, string slot, Action<T?> arrived)
            where T : SaveGame, new()
        {
            SaveGame.Load(this, player, slot, arrived);
        }

        /// <summary>Runs an action once after the seconds, as a timer of Moonwell's own work in this scope, which the never-ran report skips.</summary>
        internal Timer OwnAfter(float seconds, Action action)
        {
            var timer = new Timer(Runtime.Scheduler.Now(), seconds, false, action);
            timer.own = true;
            return Timer.Start(timer, this);
        }

        /// <summary>Runs an action once after the seconds, as a timer of Moonwell's own work that closes something (a buff's expiry): it runs after the other timers due in the same millisecond.</summary>
        internal Timer OwnClose(float seconds, Action action)
        {
            var timer = new Timer(Runtime.Scheduler.Now(), seconds, false, action);
            timer.own = true;
            timer.closing = true;
            return Timer.Start(timer, this);
        }

        /// <summary>Runs an action at every interval of the seconds, more than 0, as a timer of Moonwell's own work in this scope, which the never-ran report skips.</summary>
        internal Timer OwnEvery(float seconds, Action action)
        {
            // Not more than 0, so NaN is refused too, as Every refuses it.
            if (!(seconds > 0.0f))
            {
                return Timer.Refuse(Names.NameOf(this) + ".Every", seconds, action);
            }

            var timer = new Timer(Runtime.Scheduler.Now(), seconds, true, action);
            timer.own = true;
            return Timer.Start(timer, this);
        }

        /// <summary>Takes a child under this scope; a child adopted by an ended scope ends at once. A child that already has a parent, or has ended, is left as it is, and the error is reported, in every build: linked twice, it would break the scopes' lists (decision 74).</summary>
        internal void Adopt(Scoped child)
        {
            if (child.Parent != null || child.HasEnded)
            {
                Errors.Refuse(Names.NameOf(this) + ".Adopt", Names.NameOf(child) + " already has a parent or has ended");
                return;
            }

            child.Parent = this;
            if (HasEnded || childrenEnded)
            {
                EndAdopted(child);
                return;
            }

            child.slot = childSlots.Count;
            childSlots.Add(child);
            child.linked = true;
            count++;
#if DEBUG
            if (Leaks.IsOwnTimer(child))
            {
                ownCount++;
            }

            if (count - ownCount >= (leakAt > 0 ? leakAt : Leaks.ScopeReportAt))
            {
                Leaks.ScopeGrew(this);
            }
#endif
        }

        /// <summary>
        /// Ends a child adopted by a scope that has ended, at once. The check of Moonwell's own code would follow every
        /// override of OnEnd from here, a Cast's too, as it cannot tell the child's class.
        /// </summary>
        [InStep("runs only when the adopting scope has ended. Code of one machine adopts in a frame's or Kit window's constructor, which adds frames it made to frames it made, none ended, so this does not run there. A child made before is one whose Parent Adopt changes: in a member a map may call the check reports that write, and in a constructor it is left to MakersOwn's shortcut, as any write to an object given")]
        private static void EndAdopted(Scoped child)
        {
            child.End();
        }

        /// <summary>Leaves this scope out of a development build's leak report, as it holds many things by design: Procgen's ground (decision 326).</summary>
        internal void IgnoreLeaks()
        {
#if DEBUG
            leakAt = int.MaxValue;
#endif
        }

        /// <summary>Takes a child out of the list of children, so it does not end with this scope.</summary>
        internal void Unlink(Scoped child)
        {
            if (!child.linked)
            {
                return;
            }

            childSlots[child.slot] = null;
            child.slot = -1;
            child.linked = false;
            count--;
#if DEBUG
            if (Leaks.IsOwnTimer(child))
            {
                ownCount--;
            }
#endif
            while (childSlots.Count > 0 && childSlots[childSlots.Count - 1] == null)
            {
                childSlots.RemoveAt(childSlots.Count - 1);
            }

            // Packed again, in order, once over half the slots are empty, so a scope whose children come and go stays small.
            if (childSlots.Count > 32 && count * 2 < childSlots.Count)
            {
                var kept = 0;
                for (var k = 0; k < childSlots.Count; k++)
                {
                    var held = childSlots[k];
                    if (held != null)
                    {
                        held.slot = kept;
                        childSlots[kept] = held;
                        kept++;
                    }
                }

                childSlots.RemoveRange(kept, childSlots.Count - kept);
            }
        }

        /// <summary>The newest child, the first one to end; null when there is none.</summary>
        internal Scoped? NewestChild()
        {
            return childSlots.Count > 0 ? childSlots[childSlots.Count - 1] : null;
        }

        /// <summary>The children now, oldest first: a copy, so a walk may end or add children as it goes.</summary>
        internal Scoped[] ChildrenNow()
        {
            var now = new Scoped[count];
            var at = 0;
            for (var k = 0; k < childSlots.Count; k++)
            {
                var held = childSlots[k];
                if (held != null)
                {
                    now[at] = held;
                    at++;
                }
            }

            return now;
        }
    }
}
