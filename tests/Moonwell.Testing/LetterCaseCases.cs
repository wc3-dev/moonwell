using System.Collections.Generic;
using System.Text;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for text with letters from U+0080 up. In the game a text is its UTF-8 bytes, and these places once counted or
    /// folded such a text by bytes: a chat command's name, a class found by name, a label's text in a refusal, a
    /// transmission's time on screen and the size of a file's text.
    /// </summary>
    public static class LetterCaseCases
    {
        // "Oppna" with an O diaeresis, and "Rest" and its capital forms with letters whose case has another length in bytes (U+023A, 2 bytes, and U+2C65, 3).
        private const string Open = "Öppna";

        /// <summary>A command named with a capital letter from 0x80 up is heard in the other case, and its rest is cut where the word typed ends.</summary>
        public static void CommandInOtherCase(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var heard = new List<string>();
            Game.Instance.Command(Open, (player, rest) => heard.Add("open:[" + rest + "]"), new CommandOptions { Exact = true });
            world.Chat(Player.One, "-öPPNA  2");
            world.Chat(Player.One, "-" + Open.ToLower() + " 3");
            world.Chat(Player.One, "-Öppnat 4");
            Expect.Equal(2, heard.Count, "two heard, and not the longer word: " + string.Join("|", heard));
            Expect.Equal("open:[  2]", heard[0], "the rest of an exact command is untrimmed");
            Expect.Equal("open:[ 3]", heard[1], "in the case it is named");
        }

        /// <summary>A prefix command whose name has a letter whose capital is shorter in bytes than its small form still gets what follows its name.</summary>
        public static void PrefixNameOfAnotherLength(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var heard = new List<string>();
            Game.Instance.Command("ⱥ" + "b", (player, rest) => heard.Add("p:[" + rest + "]"), new CommandOptions { Prefix = true });
            world.Chat(Player.One, "-Ⱥb12 x");
            world.Chat(Player.One, "-ⱥb7");
            Expect.Equal(2, heard.Count, "both heard: " + string.Join("|", heard));
            Expect.Equal("p:[12 x]", heard[0], "after the capital form");
            Expect.Equal("p:[7]", heard[1], "after the small form");
        }

        private sealed class \u00c4lg : Unit
        {
        }

        /// <summary>A class found by name (the debug -spawn, a Stat's base by text) is found in any case of its letters.</summary>
        public static void ClassFoundInAnyCase(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h0EK"), () => new \u00c4lg());
            Expect.True(ObjectTypes.UnitClassOfName("\u00e4LG") == typeof(\u00c4lg), "a small a with a diaeresis, for the class's capital");
            Expect.True(ObjectTypes.UnitClassOfName("\u00c4lg") == typeof(\u00c4lg), "as it is spelled");
            Expect.True(ObjectTypes.UnitClassOfName("alg") == null, "another word");
        }

        /// <summary>A transmission with no voice stays 2 s and 0.05 s a letter, whether the letters are one byte or more.</summary>
        public static void TransmissionTimeByLetters(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            Transmission.Play<TestHero>("Captain", "Räksmörgås", color: PlayerColor.Blue);
            Expect.True(world.ScreenCalls.Contains("scene Captain: Räksmörgås 4/2.5"), "10 letters, 2.5 s: " + string.Join("|", world.ScreenCalls));
        }

        /// <summary>A label's text in a refusal is cut after 24 letters, and no letter is cut in half.</summary>
        public static void LabelTextCutAtLetters(FakeWorld world)
        {
            FrameCases.Installed();
            var named = Screen.Add(new Label { Text = "Räksmörgåsar och köttbullar åt alla" }, Game.Instance);
            world.Logged.Clear();
            named.Size = 0.02f;
            Expect.Equal(1, world.Logged.FindAll(line => line.Contains("(the label \"Räksmörgåsar och köttbul...\")")).Count, "cut at 24 letters: " + string.Join(" | ", world.Logged));
        }

        private static string Repeat(string letter, int count)
        {
            var text = new StringBuilder();
            for (var i = 0; i < count; i++)
            {
                text.Append(letter);
            }

            return text.ToString();
        }

        /// <summary>A text for Preload is measured in bytes, as the game keeps it: 258 bytes of 179 letters are kept, 260 bytes of 180 letters are reported as bytes.</summary>
        public static void FileTextCountedInBytes(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.Logged.Clear();
            PlayerFile.WriteTexts(Player.One, "texts.txt", new List<string> { new string('a', 100) + Repeat("\u00e5", 79) });
            Expect.Equal(0, world.Logged.Count, "258 bytes are kept: " + string.Join(" | ", world.Logged));
            PlayerFile.WriteTexts(Player.One, "texts2.txt", new List<string> { new string('a', 100) + Repeat("\u00e5", 80) });
#if DEBUG
            Expect.Equal(1, world.Logged.Count, "260 bytes are over the limit, though 180 letters are not: " + string.Join(" | ", world.Logged));
#endif
        }
    }
}
