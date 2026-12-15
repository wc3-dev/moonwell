using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    public sealed partial class Simulation
    {
        /// <summary>
        /// A person leaves the game, in one call: their slot turns Left (the input package's world lets go of their keys and
        /// camera), then the game's leave event reaches the map, so that <c>OnLeave</c> of the game's components and of the
        /// leaver's own run, and each sharing request still waiting on the leaver (<c>Load</c>, <c>ReadFile</c>) answers null. The slot reads Left
        /// inside <c>OnLeave</c>, so <c>Player.Users</c> and <c>Player.Playing</c> no longer hold the leaver there. What the
        /// game does as a person leaves is only partly measured: the slot state and the event are assumed to come in that
        /// order, and the leaver's units, alliances, gold and settings stay as they were, as the game left them for a computer player
        /// taken out with <c>RemovePlayer</c> (game facts, 11-06); what a map does with the leaver's units is its own.
        /// <c>sim.World.SetSlot(slot, SlotState.Left, controller)</c> alone does the first part and not the event, which the
        /// map's code may be waiting for. Throws <see cref="ExpectationFailed"/> for a player no person plays now.
        /// </summary>
        public void Leave(Player player)
        {
            CheckCurrent();
            if (World.SlotStateOf(player.Handle) != (int)SlotState.Playing || World.ControllerOf(player.Handle) != (int)Controller.User)
            {
                throw new ExpectationFailed("slot " + player.Slot + " leaves, which no person plays: only a person playing can leave (seat it with SetSlot as Playing and User)");
            }

            World.SetSlot(player.Slot, SlotState.Left, Controller.User);
            if (World.Listening.Contains(GameEvent.Leave))
            {
                Inbound.Left(player.Handle);
            }

            Settle();
        }

        /// <summary>The text of a file as the map wrote it with <c>PlayerFile.Write</c> (or a save, which is a file) on the person's machine, at the path under the map's save folder, with the escapes and the pieces undone; null when there is none. A file written with <c>encrypted: true</c> reads as the letters it was sealed to. For the pieces as they are kept, <c>sim.World.FilesOf(slot)</c> has them under their whole path.</summary>
        public string? ReadFile(Player player, string path)
        {
            CheckCurrent();
            var files = World.FilesOf(player.Slot);
            var key = FakeWorld.FileKey(files, PlayerFile.Folder + "\\" + path);
            if (key == null)
            {
                return null;
            }

            var text = new System.Text.StringBuilder();
            for (var i = 0; i < files[key].Count; i++)
            {
                text.Append(files[key][i]);
            }

            return FileText.Unescape(text.ToString());
        }

        /// <summary>Puts a file on a person's machine as <c>PlayerFile.Write</c> would have written it there, replacing what it held: the path is under the map's save folder, as the map writes it. The map's next <c>Load</c> or <c>ReadFile</c> for the person reads it; one the game read already (a path is read once a game) is not read again, as in the game, and the map's own writes after it are seen only by another path.</summary>
        public void WriteFile(Player player, string path, string text)
        {
            CheckCurrent();
            PutFile(player.Slot, path, text);
        }

        private void PutFile(int slot, string path, string text)
        {
            World.WritePreloadAs(slot, PlayerFile.Folder + "\\" + path, FileText.Pieces(FileText.Escape(text)));
        }

        /// <summary>Puts the files the options give in front of the people they are for, before the game's first instant.</summary>
        private void PutFiles(StartOptions? options)
        {
            if (options == null || options.Files == null)
            {
                return;
            }

            foreach (var slotFiles in options.Files)
            {
                var player = World.PlayerAt(slotFiles.Key);
                if (World.SlotStateOf(player) != (int)SlotState.Playing || World.ControllerOf(player) != (int)Controller.User)
                {
                    throw new ArgumentException("StartOptions.Files has files for slot " + slotFiles.Key + ", which no person plays: seat a person there with the map's slots or StartOptions.People");
                }

                foreach (var file in slotFiles.Value)
                {
                    PutFile(slotFiles.Key, file.Key, file.Value);
                }
            }
        }

        /// <summary>Runs a sharing request's read on another person's machine, as the game does on theirs, and queues its answer as their sync messages.</summary>
        private void ReadOnMachineOf(Player player, int number, Func<string?> read)
        {
            var here = World.LocalSlot;
            World.LocalSlot = player.Slot - FakeWorld.MachineShift;
            string? text;
            try
            {
                text = read();
            }
            finally
            {
                World.LocalSlot = here;
            }

            var messages = Sharing.Messages(number, text);
            for (var i = 0; i < messages.Count; i++)
            {
                World.SendSyncFrom(player.Slot, messages[i]);
            }
        }

        /// <summary>The slots a start seats: the options' own, else the map's with the first person only (a second person's slot and a neutral player's read Empty, as when a game is started on its own); with People set, the first that many persons of them and every other slot (computers and the like). <paramref name="listed" /> is every slot listed, whose teams the game numbers whoever fills the slots.</summary>
        private static List<Slot> SlotsFor(Map map, StartOptions? options, out List<Slot> listed)
        {
            listed = options != null && options.Slots != null ? options.Slots : map.StartSlots;
            var people = options == null ? 0 : options.People;
            if (people < 0)
            {
                throw new ArgumentException("StartOptions.People is " + people + ": give the number of people, 1 or more, or leave it at 0 for the map's own", nameof(options));
            }

            if (people == 0)
            {
                if (options != null && options.Slots != null)
                {
                    return listed;
                }

                // A game started on its own seats the first person only: another person's slot and a neutral player's read Empty, in no list of the playing (seen 12-15).
                var alone = new List<Slot>();
                var first = false;
                for (var i = 0; i < listed.Count; i++)
                {
                    if (listed[i].Controller == Controller.Neutral || (listed[i].Controller == Controller.User && first))
                    {
                        continue;
                    }

                    first |= listed[i].Controller == Controller.User;
                    alone.Add(listed[i]);
                }

                return alone;
            }

            if (people > Player.PlayableSlots)
            {
                throw new ArgumentException("StartOptions.People is " + people + ", and a game has " + Player.PlayableSlots + " slots for people");
            }

            var chosen = new List<Slot>();
            if (listed.Count == 0)
            {
                // Nothing names the teams of a map that lists no slots, so each person stands alone on one.
                for (var i = 0; i < people; i++)
                {
                    chosen.Add(new Slot(i, new Team("Player " + (i + 1)), Controller.User));
                }

                listed = chosen;
                return chosen;
            }

            var seated = 0;
            for (var i = 0; i < listed.Count; i++)
            {
                if (listed[i].Controller != Controller.User)
                {
                    chosen.Add(listed[i]);
                }
                else if (seated < people)
                {
                    chosen.Add(listed[i]);
                    seated++;
                }
            }

            if (seated < people)
            {
                throw new ArgumentException("StartOptions.People is " + people + ", but the slots list only " + seated + " persons: give StartOptions.Slots with more, or fewer People");
            }

            return chosen;
        }
    }
}
