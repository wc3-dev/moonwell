using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A unit frame that logs each unit it has shown, and whether its life bar follows it by then.</summary>
    public sealed class LoggedFrame : UnitFrame
    {
        /// <summary>Logs the unit's player.</summary>
        protected override void OnShown(Unit shownUnit)
        {
            TestLog.Lines.Add("shown " + shownUnit.Owner.Slot + " " + (Life.Unit == shownUnit));
        }
    }

    /// <summary>A unit frame whose OnShown throws.</summary>
    public sealed class ThrowingFrame : UnitFrame
    {
        /// <summary>Throws.</summary>
        protected override void OnShown(Unit shownUnit)
        {
            throw new InvalidOperationException("in OnShown");
        }
    }

    /// <summary>Cases for the kit's unit frames' round portrait, hook and click, the pet frame and the unit list (J65, J71, J72).</summary>
    public static class KitPartyCases
    {
        private const int Click = 1;

        private static Unit Footman(FakeWorld world, int slot = 0)
        {
            return Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: slot))!;
        }

        /// <summary>A round portrait is the icon's round copy, in any case of its path, and the icon itself when it has none; it can be set while a unit is shown.</summary>
        public static void RoundPortrait(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            Runtime.InstallRoundIcons("Round", new[] { @"replaceabletextures\commandbuttons\btnfootman", "icons\\wolf.old" });
            Runtime.InstallRoundIcons("Ring", new[] { @"replaceabletextures\commandbuttons\btnfootman", "icons\\bear" });
            Expect.Equal(@"Icons\Bear.Ring.blp", Runtime.RoundIcon(@"Icons\Bear.blp"), "another row's name");
            Expect.Equal(@"Icons\Wolf.old.Round.blp", Runtime.RoundIcon(@"Icons\Wolf.old.blp"), "the last dot is the extension's");
            Expect.Equal(@"Icons\Cat.blp", Runtime.RoundIcon(@"Icons\Cat.blp"), "one with no copy, as it is");
            Expect.Equal("", Runtime.RoundIcon(""), "no path");
            var unit = Footman(world);
            world.SetIcon(unit.TypeId, @"ReplaceableTextures\CommandButtons\BTNFootman.blp");
            var frame = Screen.Add(new UnitFrame { RoundPortrait = true }, Game.Instance);
            frame.Show(unit);
            var portrait = frames.FrameOf(frame.Portrait.Handle!);
            Expect.Equal(@"ReplaceableTextures\CommandButtons\BTNFootman.Round.blp", portrait.Texture, "the first row's copy");
            frame.RoundPortrait = false;
            Expect.Equal(@"ReplaceableTextures\CommandButtons\BTNFootman.blp", portrait.Texture, "square again");
            world.SetIcon(unit.TypeId, @"Icons\Cat.blp");
            frame.RoundPortrait = true;
            Expect.Equal(@"Icons\Cat.blp", portrait.Texture, "square with no copy");
        }

        /// <summary>OnShown runs at each Show of a unit once the pieces follow it, through a variable of the base class too, and not for null; one that throws is reported and the frame still shows.</summary>
        public static void OnShown(FakeWorld world)
        {
            FrameCases.Installed();
            var unit = Footman(world, 1);
            UnitFrame frame = Screen.Add(new LoggedFrame(), Game.Instance);
            TestLog.Lines.Clear();
            frame.Show(unit);
            frame.Show(null);
            Expect.Equal("shown 1 True", string.Join(", ", TestLog.Lines.ToArray()), "once, with the pieces filled");
            var throwing = Screen.Add(new ThrowingFrame(), Game.Instance);
            throwing.Show(unit);
            Expect.Same(unit, throwing.Unit, "still shows it");
            Expect.Equal(1, world.Printed.Count, "reported");
        }

        /// <summary>A clickable frame selects its unit alone, for the player who clicked; set back, its button is hidden.</summary>
        public static void Clickable(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            var frame = Screen.Add(new UnitFrame(), Game.Instance);
            Expect.True(frame.click == null, "no button unless asked");
            frame.Clickable = true;
            frame.Show(unit);
            world.SelectionCalls.Clear();
            frames.Fire(frames.FrameOf(frame.click!.MouseHandle!), Click, 0);
            Expect.Equal("0 clear, 0 select", string.Join(", ", world.SelectionCalls.ToArray()), "selects it alone");
            frame.Clickable = false;
            Expect.Equal(false, frames.FrameOf(frame.click.Handle!).Shown, "the button hidden");
        }

        /// <summary>A pet frame shows its master's pet and the next one, hides as the pet dies, and follows no one at null.</summary>
        public static void PetFrameFollows(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var master = Footman(world);
            var first = Footman(world);
            var second = Footman(world);
            var frame = Screen.Add(new PetFrame(), Game.Instance);
            frame.Follow(master);
            Expect.Equal(false, frames.FrameOf(frame.Handle!).Shown, "hidden with no pet");
            master.Pet = first;
            world.Advance(0.06f);
            Expect.Same(first, frame.Unit, "the pet");
            Expect.Equal(true, frames.FrameOf(frame.Handle!).Shown, "shown");
            master.Pet = second;
            world.Advance(0.06f);
            Expect.Same(second, frame.Unit, "the next one");
            second.Kill();
            world.Advance(0.06f);
            Expect.True(frame.Unit == null, "none once it died");
            Expect.Equal(false, frames.FrameOf(frame.Handle!).Shown, "hidden");
            master.Pet = first;
            frame.Follow(master);
            Expect.Same(first, frame.Unit, "at once when followed");
            Expect.True(frame.Clickable, "clickable unless set");
            frame.Follow(null);
            Expect.True(frame.Unit == null && frame.Followed == null, "null follows no one");
            world.Advance(0.06f);
            frame.Follow(master);
            master.Remove();
            world.Advance(0.06f);
            Expect.True(frame.Unit == null, "a removed master has no pet");
        }

        /// <summary>A unit list shows the map's own list in its order, up to Most, follows it as it changes, keeps a dead unit, drops one that left, and a click selects its unit.</summary>
        public static void UnitListFollowsList(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var first = Footman(world);
            var second = Footman(world);
            var third = Footman(world);
            var units = new List<Unit> { second, first };
            var list = Screen.Add(new UnitList(), Game.Instance);
            list.Follow(units);
            Expect.Equal(2, list.Entries.Count, "two entries");
            Expect.Same(second, list.Entries[0].Unit, "in the list's order");
            Expect.Near(2f * 0.036f + 0.004f, list.Height, "as high as its two entries");
            units.Add(third);
            world.Advance(0.06f);
            Expect.Equal(3, list.Entries.Count, "the one added");
            list.Most = 2;
            world.Advance(0.06f);
            Expect.Equal(2, list.Entries.Count, "no more than Most");
            world.SelectionCalls.Clear();
            frames.Fire(frames.FrameOf(list.entries[1].click!.MouseHandle!), Click, 0);
            Expect.Equal("0 clear, 0 select", string.Join(", ", world.SelectionCalls.ToArray()), "the click selects its unit");
            second.Kill();
            world.Advance(0.06f);
            Expect.Same(second, list.Entries[0].Unit, "a dead unit stays until the map takes it out");
            second.Remove();
            world.Advance(0.06f);
            Expect.Same(first, list.Entries[0].Unit, "one that left is not shown");
            Expect.Same(third, list.Entries[1].Unit, "and the next moves up");
            list.Follow(null);
            Expect.Equal(0, list.Entries.Count, "null empties it");
        }

        /// <summary>A unit list shows a player's units a filter takes: each keeps its place, one that dies leaves at once, a new one and one the filter now takes come last within a quarter second, and one that throws is left out.</summary>
        public static void UnitListFollowsPlayer(FakeWorld world)
        {
            FrameCases.Installed();
            var hero = Footman(world);
            var first = Footman(world);
            var second = Footman(world);
            Footman(world, 1);
            Unit? odd = null;
            var list = Screen.Add(new UnitList { Entry = () => new LoggedFrame() }, Game.Instance);
            list.Follow(Player.Get(0), unit =>
            {
                if (unit == odd)
                {
                    throw new InvalidOperationException("in the filter");
                }

                return unit != hero && unit != hero.Pet;
            });
            Expect.Equal(2, list.Entries.Count, "the player's own but the hero");
            Expect.True(list.Entries[0] is LoggedFrame, "the map's own entries");
            var other = list.Entries[0].Unit == first ? second : first;
            var kept = list.Entries[0].Unit!;
            TestLog.Lines.Clear();
            world.Advance(0.5f);
            Expect.Equal(0, TestLog.Lines.Count, "nothing shown again while nothing changes");
            var third = Footman(world);
            world.Advance(0.3f);
            Expect.Equal(3, list.Entries.Count, "a new one");
            Expect.Same(third, list.Entries[2].Unit, "last");
            hero.Pet = kept;
            world.Advance(0.3f);
            Expect.Equal(2, list.Entries.Count, "the pet leaves");
            Expect.Same(other, list.Entries[0].Unit, "the others keep their order");
            hero.Pet = null;
            world.Advance(0.3f);
            Expect.Same(kept, list.Entries[2].Unit, "and comes back last");
            other.Kill();
            world.Advance(0.06f);
            Expect.Equal(2, list.Entries.Count, "a dead one leaves at once");
            odd = third;
            world.Advance(0.3f);
            Expect.Equal(1, list.Entries.Count, "one whose filter throws is left out");
            Expect.True(world.Printed.Count > 0, "and reported");
        }
    }
}
