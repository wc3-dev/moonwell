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
    }
}
