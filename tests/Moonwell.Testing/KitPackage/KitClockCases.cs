namespace Moonwell.Testing
{
    /// <summary>Cases for kit parts that read the game's clock or the game's state again: a selection list, cooldowns, cast bars, names and lists' columns.</summary>
    public static class KitClockCases
    {
        private static Unit Footman(FakeWorld world)
        {
            return Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
        }

        /// <summary>A selection list drops a unit the game drops from the selection when it is hidden, and shows what the selection is.</summary>
        public static void SelectionListDropsHidden(FakeWorld world)
        {
            FrameCases.Installed();
            var unit = Footman(world);
            var list = Screen.Add(new SelectionList(), Game.Instance, Player.Get(0));
            list.Follow(Player.Get(0));
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.2f);
            Expect.Equal(1, list.Entries.Count, "one entry for the unit selected");
            unit.IsHidden = true;
            world.Advance(0.5f);
            Expect.Equal(0, Player.Get(0).Selection.Count, "the game dropped the hidden unit from the selection");
            Expect.Equal(0, list.Entries.Count, "and the list drops it too");
            unit.IsHidden = false;
            world.Advance(0.5f);
            Expect.Equal(0, list.Entries.Count, "showing it does not select it again");
        }

        /// <summary>A cooldown is up when its time has passed on the game's clock: none left after exactly its seconds.</summary>
        public static void CooldownEndsOnTheClock(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = Screen.Add(new ActionButton(), Game.Instance);
            button.Cooldown(2f);
            world.Advance(2f);
            Expect.Near(0f, button.CooldownLeft, "none left after 2 s");
            Expect.Equal(Image.Blank, frames.FrameOf(button.Sweep.Handle!).Texture, "no sweep after 2 s");
        }

        /// <summary>A short cooldown started part way into a tick of the shared ticker is not up early.</summary>
        public static void CooldownNotEarly(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var other = Screen.Add(new ActionButton(), Game.Instance);
            var phase = Screen.Add(new ActionButton(), Game.Instance);
            phase.Cooldown(10f);
            world.Advance(0.04f);
            other.Cooldown(0.05f);
            world.Advance(0.02f);
            Expect.True(other.CooldownLeft > 0.02f && other.CooldownLeft < 0.04f, "0.03 s left 0.02 s into 0.05, not up: " + other.CooldownLeft);
            world.Advance(0.04f);
            Expect.Near(0f, other.CooldownLeft, "up once 0.05 s have passed");
            Expect.Equal(Image.Blank, frames.FrameOf(other.Sweep.Handle!).Texture, "and the sweep drawn no more");
        }

        /// <summary>A cast ends when its seconds have passed on the game's clock.</summary>
        public static void CastEndsOnTheClock(FakeWorld world)
        {
            FrameCases.Installed();
            var cast = Screen.Add(new CastBar(), Game.Instance);
            cast.Start("One", 1f);
            world.Advance(1f);
            Expect.Equal(false, cast.Casting, "the 1 s cast is over after 1 s");
            cast.Start("Two", 2f);
            world.Advance(2f);
            Expect.Equal(false, cast.Casting, "the 2 s cast is over after 2 s");
        }

        /// <summary>A short cast started part way into a tick of the shared ticker is not over early.</summary>
        public static void CastNotEarly(FakeWorld world)
        {
            FrameCases.Installed();
            var cast = Screen.Add(new CastBar(), Game.Instance);
            var frame = Screen.Add(new UnitFrame(), Game.Instance);
            frame.Show(Footman(world));
            world.Advance(0.04f);
            cast.Start("Short", 0.05f);
            world.Advance(0.02f);
            Expect.Equal(true, cast.Casting, "a 0.05 s cast is not over 0.02 s in");
            Expect.True(cast.Bar.Value > 0.01f && cast.Bar.Value < 0.04f, "the bar at 0.02 s: " + cast.Bar.Value);
            world.Advance(0.04f);
            Expect.Equal(false, cast.Casting, "over 0.06 s in");
        }

        /// <summary>A unit frame shows a unit's new name within a reading or two, without Show again.</summary>
        public static void UnitFrameFollowsRename(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            world.RenameUnit(unit.Handle, "start");
            var frame = Screen.Add(new UnitFrame(), Game.Instance);
            frame.Show(unit);
            Expect.Equal("|cfffcd312start|r", frames.FrameOf(frame.NameLabel.Handle!).Text, "the name at first");
            world.RenameUnit(unit.Handle, "changed");
            world.Advance(0.6f);
            Expect.Equal("|cfffcd312changed|r", frames.FrameOf(frame.NameLabel.Handle!).Text, "the new name");
        }

        /// <summary>A map's own text or an ability's name on a unit frame's name label stays through renames; showing the unit again brings its name back and renames are followed again.</summary>
        public static void UnitFrameNameKeepsMapsText(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            world.RenameUnit(unit.Handle, "start");
            var frame = Screen.Add(new UnitFrame(), Game.Instance);
            frame.Show(unit);
            Local.For(Player.Get(0), () => frame.NameLabel.ShowLocal("mine"));
            world.RenameUnit(unit.Handle, "changed");
            world.Advance(0.6f);
            Expect.Equal("|cfffcd312mine|r", frames.FrameOf(frame.NameLabel.Handle!).Text, "the map's local text stays");
            var strike = ObjectTypes.FourCC("AHfs");
            world.SetObjectName(strike, "Flame Strike");
            frame.NameLabel.ShowNameOf(unit.AddAbility(strike));
            world.RenameUnit(unit.Handle, "again");
            world.Advance(0.6f);
            Expect.Equal("|cfffcd312Flame Strike|r", frames.FrameOf(frame.NameLabel.Handle!).Text, "an ability's name stays");
            frame.Show(unit);
            Expect.Equal("|cfffcd312again|r", frames.FrameOf(frame.NameLabel.Handle!).Text, "showing the unit brings its name back");
            world.RenameUnit(unit.Handle, "last");
            world.Advance(0.6f);
            Expect.Equal("|cfffcd312last|r", frames.FrameOf(frame.NameLabel.Handle!).Text, "and renames are followed again");
        }

        /// <summary>A unit list is sized again when Columns changes.</summary>
        public static void UnitListColumnsFit(FakeWorld world)
        {
            FrameCases.Installed();
            var list = Screen.Add(new UnitList(), Game.Instance);
            list.Follow(new System.Collections.Generic.List<Unit> { Footman(world), Footman(world) });
            Expect.Near(0.14f, list.Width, "one column wide");
            Expect.Near(2f * 0.036f + 0.004f, list.Height, "two lines high");
            list.Columns = 2;
            world.Advance(0.5f);
            Expect.Near(2f * 0.14f + 0.004f, list.Width, "two columns wide");
            Expect.Near(0.036f, list.Height, "one line high");
        }
    }
}
