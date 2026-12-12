using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Moonwell
{
    /// <summary>
    /// A save the map writes, as Unreal's <c>USaveGame</c> (decisions 180 to 184): a class deriving from it, with
    /// <c>[Saved(n)]</c> on each field to keep. <see cref="Save"/> gives it a code the player can type and writes it to a file
    /// on their computer; a scope's <c>Load</c> reads the file back, and <see cref="FromCode{T}"/> a typed code. A save is
    /// sealed under the map's <c>SaveKey</c> and the player's name (decision 398), so it cannot be read or changed without
    /// the key, and loads only for the player who made it.
    /// </summary>
    public abstract class SaveGame
    {
        /// <summary>The slot a save goes in when none is named.</summary>
        public const string DefaultSlot = "save";

        // A chat line holds 127 characters, and "-load " takes 6 (game facts, 11-03).
        private const int ChatLetters = SaveParts.Line;

        // What a save's seal is made for, so that a sealed file of another kind is no save.
        private const string Kind = "save";

        // The format byte of a save made before 0.23, which still loads.
        private const int FormatBefore = 1;

        private static Dictionary<Type, Codec>? codecs;

        // No initializer: a public type with static setup breaks a map's script in Lua (StaticSetupTests).
        private static string? key;

        /// <summary>The map's SaveKey, which every save and encrypted file is sealed under; set as the runtime installs the map.</summary>
        internal static string Key
        {
            get { return key ?? ""; }
            set { key = value; }
        }

        /// <summary>The code of the save's last <see cref="Save"/>, which the player can type to load it on another computer; empty until then.</summary>
        [LocalSafe]
        public string Code { get; internal set; } = "";

        /// <summary>
        /// What the player types to load the save on another computer, after <c>-load </c>, one line each; empty until the last
        /// <see cref="Save"/>, and when the code needs more than 8 parts (it still loads from its file). A code that fits a chat
        /// line is one line, the code itself; a longer one is numbered parts, <c>1/3 ...</c>, <c>2/3 ...</c>, <c>3/3 ...</c>, typed
        /// in order and read with <see cref="Typed"/> (since 0.39.0).
        /// </summary>
        [LocalSafe]
        public List<string> Lines { get; internal set; } = new List<string>();

        /// <summary>
        /// Saves for a player into a slot: sets <see cref="Code"/> and <see cref="Lines"/> on every machine, and writes the code
        /// to the slot's file on the player's computer. A slot is letters, digits, <c>-</c> and <c>_</c>.
        /// </summary>
        public static void Save(Player player, SaveGame save, string slot = DefaultSlot)
        {
            var codec = CodecOf(Names.TypeOf(save), "SaveGame.Save");
            if (codec == null)
            {
                return;
            }

            save.Code = Encode(codec, player, save);
            save.Lines = LinesOf(save);
            if (IsSlot(slot, "SaveGame.Save"))
            {
                PlayerFile.Write(player, slot + ".pld", save.Code);
            }
        }

        /// <summary>
        /// Reads a code the player typed, at once, as chat reaches every machine; null when it is no code of this class made for
        /// this player under the map's key. Lower case, spaces and missing dashes are read, and O as 0, I and L as 1.
        /// </summary>
        public static T? FromCode<T>(Player player, string text)
            where T : SaveGame, new()
        {
            var codec = CodecOf(typeof(T), "SaveGame.FromCode");
            return codec == null ? null : (T?)Decode(codec, player, text);
        }

        /// <summary>
        /// Takes what a player typed after <c>-load </c> (since 0.39.0), as chat reaches every machine: a whole code gives
        /// <see cref="TypedStatus.Code"/> at once, and a numbered part (<c>2/3 ...</c>, from <see cref="Lines"/>) is kept until the
        /// parts 1 to n have come in order; the last gives <see cref="TypedStatus.Code"/> with the joined code, to give
        /// <see cref="FromCode{T}"/>. A part with a wrong letter, from another code, repeated, out of order, or past 8 parts is
        /// <see cref="TypedStatus.Refused"/> with a message to show the player, and the parts before it stay. A part 1 of
        /// another code starts over, and so does a part 1 whose letters differ from the held part 1, though its tag and count are
        /// the same (two codes can share a tag). Parts that were joined and do not match their tag are refused and forgotten.
        /// </summary>
        public static TypedCode Typed(Player player, string text)
        {
            return SaveParts.Take(player, text);
        }

        /// <summary>Forgets the parts a player has typed so far (since 0.39.0), to start a code again.</summary>
        public static void ForgetTyped(Player player)
        {
            SaveParts.Forget(player);
        }

        /// <summary>Registers a save class's id and the code that writes and reads it: the code the build writes for each save class calls it.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Register<T>(string id, Func<T> make, Action<T, SaveWriter> write, Action<T, SaveReader> read)
            where T : SaveGame
        {
            if (codecs == null)
            {
                codecs = new Dictionary<Type, Codec>();
            }

            codecs[typeof(T)] = new Codec(id, () => make(), (save, writer) => write((T)save, writer), (save, reader) => read((T)save, reader));
        }

        /// <summary>Forgets the registered classes and the key; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            codecs = null;
            key = null;
            SaveParts.Reset();
        }

        /// <summary>Reads a player's save from a slot's file on their computer, shares it, and hands it to every machine, as a child of the scope.</summary>
        internal static void Load<T>(Scope scope, Player player, string slot, Action<T?> arrived)
            where T : SaveGame
        {
            const string label = "Load";
            var codec = CodecOf(typeof(T), label);
            if (codec == null || !IsSlot(slot, label))
            {
                scope.OwnAfter(0.0f, () => arrived(null));
                return;
            }

            scope.ReadFile(player, slot + ".pld", text =>
            {
                if (text == null)
                {
                    arrived(null);
                    return;
                }

                var save = (T?)Decode(codec, player, text);
                if (save == null)
                {
                    Seal.Failed(label, "the file " + slot + ".pld of " + player.Name + " fails its check, so it gives null: it was changed, or made under another SaveKey, for another name or for another save class");
                }

                arrived(save);
            });
        }

        private static string Encode(Codec codec, Player player, SaveGame save)
        {
            var writer = new SaveWriter();
            codec.Write(save, writer);
            var bytes = Seal.Close(Kind, codec.Id, player.StartName, writer.Bytes);

            var dashed = CodeLetters.Encode(bytes);
            if (dashed.Length <= ChatLetters)
            {
                return dashed;
            }

            return CodeLetters.Encode(bytes, false);
        }

        private static List<string> LinesOf(SaveGame save)
        {
            var code = save.Code;
            var lines = new List<string>();
            if (code.Length <= ChatLetters)
            {
                lines.Add(code);
                return lines;
            }

            lines = SaveParts.Split(code);
            if (lines.Count == 0)
            {
                Dev.Report("SaveGame.Save", Names.NameOf(save) + "'s code is " + code.Length + " letters, more than the " + SaveParts.MostParts + " parts of a chat line each hold: it still loads from its file, but cannot be typed");
            }

            return lines;
        }

        private static SaveGame? Decode(Codec codec, Player player, string text)
        {
            var bytes = CodeLetters.Decode(text);
            if (bytes == null)
            {
                return null;
            }

            var body = Seal.Open(Kind, codec.Id, player.StartName, bytes);
            var start = 0;
            if (body == null)
            {
                // A save made before 0.23 (decision 183): its 32-bit check, then its bytes mixed with a stream from the key.
                body = Before(codec, player, bytes);
                start = 1;
            }

            if (body == null)
            {
                return null;
            }

            var save = codec.Make();
            try
            {
                codec.Read(save, new SaveReader(new ByteReader(body, start, body.Count)));
            }
            catch (FormatException)
            {
                return null;
            }

            return save;
        }

        // The bytes of a save in the format before 0.23, from its format byte on; null when its check fails.
        private static List<int>? Before(Codec codec, Player player, List<int> bytes)
        {
            if (bytes.Count < 5)
            {
                return null;
            }

            var check = new List<int> { bytes[0], bytes[1], bytes[2], bytes[3] };
            SaveCheck.Mix(Key, check, bytes, 4);
            var expected = SaveCheck.Of(Key, codec.Id, player.StartName, bytes, 4);
            for (var i = 0; i < 4; i++)
            {
                if (check[i] != expected[i])
                {
                    return null;
                }
            }

            if (bytes[4] != FormatBefore)
            {
                return null;
            }

            bytes.RemoveRange(0, 4);
            return bytes;
        }

        private static Codec? CodecOf(Type type, string label)
        {
            if (codecs != null && codecs.TryGetValue(type, out var codec))
            {
                return codec;
            }

            Dev.Report(label, type.Name + " has no save code: the build writes it for each class deriving from SaveGame in the map's code");
            return null;
        }

        private static bool IsSlot(string slot, string label)
        {
            var named = slot.Length > 0;
            for (var i = 0; named && i < slot.Length; i++)
            {
                var c = slot[i];
                named = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
            }

            if (!named)
            {
                Dev.Report(label, "\"" + slot + "\" is no slot: letters, digits, - and _");
            }

            return named;
        }

        private sealed class Codec
        {
            internal Codec(string id, Func<SaveGame> make, Action<SaveGame, SaveWriter> write, Action<SaveGame, SaveReader> read)
            {
                Id = id;
                Make = make;
                Write = write;
                Read = read;
            }

            internal string Id { get; }

            internal Func<SaveGame> Make { get; }

            internal Action<SaveGame, SaveWriter> Write { get; }

            internal Action<SaveGame, SaveReader> Read { get; }
        }
    }
}
