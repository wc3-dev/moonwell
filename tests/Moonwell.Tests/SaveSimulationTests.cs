using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>
    /// A simulation registers the map's save classes itself, as the build's generated SaveData.g.cs does in the game, which only
    /// CSharp.lua compiles: <c>SaveGame.Save</c> gave an empty code and no lines, with nothing said, until a test registered the
    /// class by hand (seen on 0.46.0). The classes are those of Moonwell.Testing's SaveCases, whose hand-written registration is
    /// the generated code's form for every kind of member. The map, SaveMap, is in Moonwell.Testing beside the classes, as a map's
    /// classes are found from the map's assembly.
    /// </summary>
    public class SaveSimulationTests
    {
        /// <summary>A save of every kind of member saves and loads with no hand registration, and a save class with an id of its own does too.</summary>
        [Fact]
        public void SavesAndLoadsWithoutRegisteringByHand()
        {
            Simulation.Start(new SaveMap());
            var save = SaveCases.Filled();
            SaveGame.Save(Player.One, save);
            Assert.NotEqual(string.Empty, save.Code);
            Assert.NotEmpty(save.Lines);
            SaveCases.ExpectSame(save, SaveGame.FromCode<CaseSave>(Player.One, save.Code));

            var again = SaveGame.FromCode<CaseSave>(Player.One, save.Code)!;
            SaveGame.Save(Player.One, again);
            Assert.Equal(save.Code, again.Code);

            var settings = new CaseSettings { Volume = 3, Note = "n" };
            SaveGame.Save(Player.One, settings);
            Assert.Equal(3, SaveGame.FromCode<CaseSettings>(Player.One, settings.Code)!.Volume);
            Assert.Null(SaveGame.FromCode<CaseSave>(Player.One, settings.Code));

            var typed = new TypedCode();
            foreach (var line in save.Lines)
            {
                typed = SaveGame.Typed(Player.One, line);
            }

            Assert.Equal(TypedStatus.Code, typed.Status);
            Assert.NotNull(SaveGame.FromCode<CaseSave>(Player.One, typed.Code));
        }

        /// <summary>The code made from the reflection is the code the hand-written form of the generated code makes, and each reads the other's.</summary>
        [Fact]
        public void CodeIsTheGeneratedCodesCode()
        {
            Simulation.Start(new SaveMap());
            var made = SaveCases.Filled();
            SaveGame.Save(Player.One, made);
            var settings = new CaseSettings { Volume = 7, Note = "x" };
            SaveGame.Save(Player.One, settings);

            // A registration by hand after the start replaces the one the simulation made, with no error.
            SaveCases.RegisterCodecs();
            var hand = SaveCases.Filled();
            SaveGame.Save(Player.One, hand);
            var handSettings = new CaseSettings { Volume = 7, Note = "x" };
            SaveGame.Save(Player.One, handSettings);

            Assert.Equal(hand.Code, made.Code);
            Assert.Equal(hand.Lines, made.Lines);
            Assert.Equal(handSettings.Code, settings.Code);
            SaveCases.ExpectSame(made, SaveGame.FromCode<CaseSave>(Player.One, made.Code));
        }

        /// <summary>Each start has its own registration: a hand registration of an earlier start does not outlast it, and the next start registers again.</summary>
        [Fact]
        public void EveryStartRegistersAgain()
        {
            Simulation.Start(new SaveMap());
            SaveCases.RegisterCodecs();
            Simulation.Start(new SaveMap());
            var save = SaveCases.Filled();
            SaveGame.Save(Player.One, save);
            Assert.NotEqual(string.Empty, save.Code);
        }

        /// <summary>Keeps the names of the first two slots as the start's OnGameStart sees them.</summary>
        private sealed class NameWatch : GameComponent
        {
            private readonly List<string> seen;

            public NameWatch(List<string> seen)
            {
                this.seen = seen;
            }

            public override void OnGameStart()
            {
                seen.Add(Player.One.Name);
                seen.Add(Player.Two.Name);
            }
        }

        /// <summary>A save made for the same values in a start whose slot one is named "Local Player", as a single-player game names the person's slot, is not the default start's: it loads in its own start and not the other, a rename after the start leaves it as it was, and player two's code is the same in both.</summary>
        [Fact]
        public void ASlotNamedAtTheStartMakesTheCodeOfThatName()
        {
            var single = new Dictionary<int, string> { [0] = "Local Player" };
            var defaults = new List<string>();
            Simulation.Start(new SaveMap(), components: new List<GameComponent> { new NameWatch(defaults) });
            Assert.Equal(new[] { "Player 1", "Player 2" }, defaults);
            var plain = SaveCases.Filled();
            SaveGame.Save(Player.One, plain);
            var plainTwo = SaveCases.Filled();
            SaveGame.Save(Player.Two, plainTwo);

            var named = new List<string>();
            var sim = Simulation.Start(new SaveMap(), components: new List<GameComponent> { new NameWatch(named) }, names: single);
            Assert.Equal(new[] { "Local Player", "Player 2" }, named);
            var made = SaveCases.Filled();
            SaveGame.Save(Player.One, made);
            var madeTwo = SaveCases.Filled();
            SaveGame.Save(Player.Two, madeTwo);

            Assert.NotEqual(plain.Code, made.Code);
            Assert.Equal(plainTwo.Code, madeTwo.Code);
            SaveCases.ExpectSame(made, SaveGame.FromCode<CaseSave>(Player.One, made.Code));
            Assert.Null(SaveGame.FromCode<CaseSave>(Player.One, plain.Code));

            sim.World.Rename(Player.One.Handle, "Renamed");
            var after = SaveCases.Filled();
            SaveGame.Save(Player.One, after);
            Assert.Equal(made.Code, after.Code);

            Simulation.Start(new SaveMap());
            Assert.Null(SaveGame.FromCode<CaseSave>(Player.One, made.Code));
            Assert.NotNull(SaveGame.FromCode<CaseSave>(Player.One, plain.Code));
        }

        /// <summary>A saved member the build refuses stops the start with the build's message, not a save that writes something else.</summary>
        [Fact]
        public void UnsupportedMemberStopsTheStart()
        {
            var name = new AssemblyName("BadSaveMap");
            var assembly = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.Run);
            var type = assembly.DefineDynamicModule("BadSaveMap").DefineType("BadSave", TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class, typeof(SaveGame));
            var field = type.DefineField("Hoard", typeof(Dictionary<int, int>), FieldAttributes.Public);
            field.SetCustomAttribute(new CustomAttributeBuilder(typeof(SavedAttribute).GetConstructor(new[] { typeof(int) })!, new object[] { 1 }));
            type.CreateType();

            var error = Assert.Throws<InvalidOperationException>(() => SaveCodecs.Register(assembly));
            Assert.Equal("BadSave.Hoard: a Dictionary`2 cannot be saved; a saved field is an int, float, bool, string, enum, RealTime, a list or array of those, or a part class of the map's own", error.Message);
        }
    }
}
