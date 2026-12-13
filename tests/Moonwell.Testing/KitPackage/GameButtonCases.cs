namespace Moonwell.Testing
{
    /// <summary>Cases for the kit's GameButton (J66): Kit's look laid over the game's own command and item buttons. Not checked in the game.</summary>
    public static class GameButtonCases
    {
        private static readonly int BoltId = ObjectTypes.FourCC("AHtb");

        private static Unit Footman(FakeWorld world)
        {
            return Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
        }

        /// <summary>Follow puts the game's command button of that place on the frame at its size and draws over it nothing that takes a click.</summary>
        public static void FollowFillsTheGameButton(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = new GameButton();
            Expect.Equal(-1, button.Slot, "no place before Follow");
            button.Follow(Player.One, 5);
            Expect.Equal(-1, button.Slot, "refused before it is added");
            Screen.Add(button, Game.Instance);
            button.Follow(Player.One, 5);
            Expect.Equal(5, button.Slot, "the place");
            Expect.Same(Player.One, button.Followed, "the player");
            Expect.Equal(false, button.IsItem, "a command button");
            var game = frames.FrameOf(Player.One.GameUi().CommandButtons[5].Handle);
            Expect.True(game.Points.Exists(point => point.Other == frames.FrameOf(button.Handle!)), "the game's button is tied to the frame");
            Expect.Near(0.04f, game.Width, "at the frame's size");
            Expect.True(frames.FrameOf(button.Sweep.Handle!).Listened.Count == 0, "the sweep takes no click");
            Expect.True(frames.FrameOf(button.HotkeyLabel.Handle!).Listened.Count == 0, "nor the hotkey");
            button.Follow(Player.One, 6);
            Expect.Equal(5, button.Slot, "a second Follow is refused");
        }

        /// <summary>A place outside the card or the inventory is refused.</summary>
        public static void PlacesAreChecked(FakeWorld world)
        {
            FrameCases.Installed();
            var button = Screen.Add(new GameButton(), Game.Instance);
            button.Follow(Player.One, 12);
            button.Follow(Player.One, -1);
            Expect.Equal(-1, button.Slot, "no command place 12 or -1");
            button.FollowItem(Player.One, 6);
            Expect.Equal(-1, button.Slot, "no item slot 6");
            button.FollowItem(Player.One, 5);
            Expect.Equal(5, button.Slot, "the last slot");
            Expect.Equal(true, button.IsItem, "an item button");
        }

        /// <summary>The sweep follows the cooldown of the selected unit's ability on that place of the card, row times four plus column.</summary>
        public static void SweepFollowsTheAbilityOnThatPlace(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            unit.AddAbility(BoltId);
            Ability.SetButtonPosition(BoltId, 1, 2);
            var button = Screen.Add(new GameButton(), Game.Instance);
            var other = Screen.Add(new GameButton(), Game.Instance);
            button.Follow(Player.One, 9);
            other.Follow(Player.One, 0);
            world.PlayerSelects(unit.Handle, 0);
            world.StartAbilityCooldown(unit.Handle, BoltId, 8f);
            world.Advance(0.06f);
            Expect.Equal(@"MoonwellKit\Sweep64.blp", frames.FrameOf(button.Sweep.Handle!).Texture, "dark whole at first on 2 * 4 + 1");
            Expect.Equal(Image.Blank, frames.FrameOf(other.Sweep.Handle!).Texture, "none on another place");
            world.Advance(4f);
            var texture = frames.FrameOf(button.Sweep.Handle!).Texture;
            Expect.True(texture != Image.Blank && texture != @"MoonwellKit\Sweep64.blp", "uncovering");
            world.Advance(5f);
            Expect.Equal(Image.Blank, frames.FrameOf(button.Sweep.Handle!).Texture, "nothing once it is up");
        }

        /// <summary>With nothing selected, or a unit without the ability, the sweep draws nothing.</summary>
        public static void NothingSelectedDrawsNothing(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            unit.AddAbility(BoltId);
            Ability.SetButtonPosition(BoltId, 0, 0);
            var button = Screen.Add(new GameButton(), Game.Instance);
            button.Follow(Player.One, 0);
            world.StartAbilityCooldown(unit.Handle, BoltId, 8f);
            world.Advance(0.06f);
            Expect.Equal(Image.Blank, frames.FrameOf(button.Sweep.Handle!).Texture, "no one selected");
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.06f);
            Expect.Equal(@"MoonwellKit\Sweep64.blp", frames.FrameOf(button.Sweep.Handle!).Texture, "selected");
            world.PlayerSelects(unit.Handle, 0, false);
            world.Advance(0.06f);
            Expect.Equal(Image.Blank, frames.FrameOf(button.Sweep.Handle!).Texture, "deselected");
        }

        /// <summary>An item button shows the charges of the item in its slot of the selected unit, and the map's own count when there is no item with charges.</summary>
        public static void ItemButtonShowsCharges(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            var potion = Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance);
            potion.Charges = 3;
            Expect.True(unit.Give(potion), "given");
            var button = Screen.Add(new GameButton(), Game.Instance);
            button.FollowItem(Player.One, 0);
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.06f);
            Expect.Equal("3", frames.FrameOf(button.CountLabel.Handle!).Text, "the charges");
            potion.Charges = 2;
            world.Advance(0.06f);
            Expect.Equal("2", frames.FrameOf(button.CountLabel.Handle!).Text, "read again");
            world.PlayerSelects(unit.Handle, 0, false);
            world.Advance(0.06f);
            Expect.Equal("", frames.FrameOf(button.CountLabel.Handle!).Text, "nothing selected, nothing shown");
            button.Count = 7;
            world.Advance(0.06f);
            Expect.Equal("7", frames.FrameOf(button.CountLabel.Handle!).Text, "the map's own count");
        }

        /// <summary>Hotkey and Selected draw as on an ActionButton: the key in the corner, and four edges once selected.</summary>
        public static void HotkeyAndSelected(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = Screen.Add(new GameButton { Hotkey = "Q" }, Game.Instance);
            Expect.Equal("Q", frames.FrameOf(button.HotkeyLabel.Handle!).Text, "the hotkey");
            var before = frames.FrameOf(button.Handle!).Children.Count;
            button.Selected = true;
            Expect.Equal(before + 4, frames.FrameOf(button.Handle!).Children.Count, "four edges");
            Expect.Equal(true, frames.FrameOf(button.Handle!).Children[before].Shown, "shown");
            button.Selected = false;
            Expect.Equal(false, frames.FrameOf(button.Handle!).Children[before].Shown, "hidden again");
        }

        /// <summary>The hotkey and the count are spread across the button in from its edges by the thickness of the selection frame, not on them.</summary>
        public static void LabelsStayInsideTheSelectedEdge(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = Screen.Add(new GameButton { Hotkey = "Q" }, Game.Instance);
            var edge = ActionButton.EdgeThickness;
            foreach (var label in new[] { button.HotkeyLabel, button.CountLabel })
            {
                var fake = frames.FrameOf(label.Handle!);
                Expect.Equal(2, fake.Points.Count, "two points");
                Expect.Same(frames.FrameOf(button.Handle!), fake.Points[0].Other, "tied to the button");
                Expect.Near(edge, fake.Points[0].X, "in from the left");
                Expect.Near(-edge, fake.Points[0].Y, "and down from the top");
                Expect.Near(-edge, fake.Points[1].X, "in from the right");
                Expect.Near(edge, fake.Points[1].Y, "and up from the bottom");
            }
        }

        /// <summary>A command button whose place holds nothing, or with nothing selected, hides Kit's hotkey, count and sweep, and shows them again when an ability fills the place.</summary>
        public static void EmptyCommandPlaceHidesTheParts(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            unit.AddAbility(BoltId);
            Ability.SetButtonPosition(BoltId, 0, 0);
            var button = Screen.Add(new GameButton { Hotkey = "Q", Count = 2 }, Game.Instance);
            var empty = Screen.Add(new GameButton { Hotkey = "W" }, Game.Instance);
            button.Follow(Player.One, 0);
            empty.Follow(Player.One, 5);
            // The game shows a command button only where the card has one, which the fake world is told.
            var card = frames.GameFrames["origin 1 0"];
            var card5 = frames.GameFrames["origin 1 5"];
            var order = Screen.Add(new GameButton { Hotkey = "A" }, Game.Instance);
            order.Follow(Player.One, 3);
            card.Shown = false;
            card5.Shown = false;
            frames.GameFrames["origin 1 3"].Shown = false;
            world.Advance(0.06f);
            Expect.Equal(false, frames.FrameOf(button.HotkeyLabel.Handle!).Shown, "nothing selected: no hotkey");
            Expect.Equal(false, frames.FrameOf(button.CountLabel.Handle!).Shown, "no count");
            Expect.Equal(false, frames.FrameOf(button.Sweep.Handle!).Shown, "no sweep");
            world.PlayerSelects(unit.Handle, 0);
            card.Shown = true;
            frames.GameFrames["origin 1 3"].Shown = true;
            world.Advance(0.06f);
            Expect.Equal(true, frames.FrameOf(order.HotkeyLabel.Handle!).Shown, "a place the game shows a button on, an order and no ability: the hotkey shows");
            Expect.Equal(true, frames.FrameOf(button.HotkeyLabel.Handle!).Shown, "an ability on the place: the hotkey");
            Expect.Equal(true, frames.FrameOf(button.CountLabel.Handle!).Shown, "the count");
            Expect.Equal(true, frames.FrameOf(button.Sweep.Handle!).Shown, "the sweep");
            Expect.Equal(false, frames.FrameOf(empty.HotkeyLabel.Handle!).Shown, "a place with no ability: none");
            world.PlayerSelects(unit.Handle, 0, false);
            card.Shown = false;
            world.Advance(0.06f);
            Expect.Equal(false, frames.FrameOf(button.HotkeyLabel.Handle!).Shown, "deselected: hidden again");
        }

        /// <summary>An item button with no item in its slot hides Kit's hotkey, count and sweep, and shows them when an item comes.</summary>
        public static void EmptyItemSlotHidesTheParts(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var unit = Footman(world);
            var button = Screen.Add(new GameButton { Hotkey = "1" }, Game.Instance);
            button.FollowItem(Player.One, 0);
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.06f);
            Expect.Equal(false, frames.FrameOf(button.HotkeyLabel.Handle!).Shown, "an empty slot: no hotkey");
            Expect.Equal(false, frames.FrameOf(button.CountLabel.Handle!).Shown, "no count");
            Expect.Equal(false, frames.FrameOf(button.Sweep.Handle!).Shown, "no sweep");
            var potion = Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance);
            Expect.True(unit.Give(potion), "given");
            world.Advance(0.06f);
            Expect.Equal(true, frames.FrameOf(button.HotkeyLabel.Handle!).Shown, "an item: the hotkey");
            Expect.Equal(true, frames.FrameOf(button.CountLabel.Handle!).Shown, "the count");
            Expect.Equal(true, frames.FrameOf(button.Sweep.Handle!).Shown, "the sweep");
        }

        /// <summary>An ability put in the place of another starts its own sweep: the cooldown the first one was a share of is not carried over.</summary>
        public static void SweepRestartsForANewAbility(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var blizzard = ObjectTypes.FourCC("AHbz");
            var unit = Footman(world);
            unit.AddAbility(BoltId);
            Ability.SetButtonPosition(BoltId, 1, 2);
            var button = Screen.Add(new GameButton(), Game.Instance);
            button.Follow(Player.One, 9);
            world.PlayerSelects(unit.Handle, 0);
            world.StartAbilityCooldown(unit.Handle, BoltId, 20f);
            world.Advance(0.06f);
            unit.RemoveAbility(BoltId);
            unit.AddAbility(blizzard);
            Ability.SetButtonPosition(blizzard, 1, 2);
            world.StartAbilityCooldown(unit.Handle, blizzard, 5f);
            world.Advance(0.06f);
            var fresh = Screen.Add(new GameButton(), Game.Instance);
            fresh.Follow(Player.One, 9);
            world.Advance(0.06f);
            Expect.Equal(frames.FrameOf(fresh.Sweep.Handle!).Texture, frames.FrameOf(button.Sweep.Handle!).Texture, "the same as a fresh overlay on that slot");
        }
    }
}
