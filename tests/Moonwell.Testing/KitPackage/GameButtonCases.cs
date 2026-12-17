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

        private const float LetterSize = 0.015625f;

        /// <summary>The game's buttons as they are fresh (seen 12-14): a command button has one child, the hotkey letter, and an item button two, the charges and the letter, all 0.015625 square.</summary>
        private static FakeFramesWorld WithGameChildren()
        {
            var frames = FrameCases.Installed();
            for (var i = 0; i < 12; i++)
            {
                frames.AddGameChild("origin 1 " + i, LetterSize, false, true);
            }

            for (var i = 0; i < 6; i++)
            {
                frames.AddGameChild("origin 7 " + i, LetterSize, false, true);
                frames.AddGameChild("origin 7 " + i, LetterSize, false, true);
            }

            return frames;
        }

        /// <summary>A cooldown on a command button makes it two children with no size, which read hidden, in front of the letter or behind it (seen 12-14).</summary>
        private static void GameMakesTheSweep(FakeFramesWorld frames, int button, bool atFront)
        {
            frames.AddGameChild("origin 1 " + button, 0.0f, atFront, false);
            frames.AddGameChild("origin 1 " + button, 0.0f, atFront, false);
        }

        private static FakeFrame Child(FakeFramesWorld frames, int kind, int button, int index)
        {
            return frames.FrameOf(frames.ChildAt(frames.OriginFrame(kind, button)!, index));
        }

        /// <summary>The game shows the button's children again, as it does 0.3 s after the unit is selected again.</summary>
        private static void GameShowsChildren(FakeFramesWorld frames, int kind, int button)
        {
            var count = frames.ChildCount(frames.OriginFrame(kind, button)!);
            for (var i = 0; i < count; i++)
            {
                Child(frames, kind, button, i).Shown = true;
            }
        }

        /// <summary>A fresh command button has one child, the hotkey letter: it is hidden under Kit's hotkey, and again when the game shows it; a button with no hotkey of Kit's, or KeepGameLabels, keeps it.</summary>
        public static void CommandButtonHidesTheGameHotkey(FakeWorld world)
        {
            var frames = WithGameChildren();
            var button = Screen.Add(new GameButton { Hotkey = "Q" }, Game.Instance);
            button.Follow(Player.One, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the game's hotkey letter, the only child, is hidden");
            GameShowsChildren(frames, 1, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "hidden again after the game showed it");
            button.KeepGameLabels = true;
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 1, 0, 0).Shown, "KeepGameLabels gives the game's letter back");
            var plain = Screen.Add(new GameButton(), Game.Instance);
            plain.Follow(Player.One, 1);
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 1, 1, 0).Shown, "no hotkey of Kit's: the game's letter stays");
        }

        /// <summary>The game makes more children later, in front of the letter or behind it: they are looked up again, the letter stays hidden and the ones with no size are not touched without HideGameSweep.</summary>
        public static void ChildrenMadeLaterAreFoundInEitherOrder(FakeWorld world)
        {
            var frames = WithGameChildren();
            var behind = Screen.Add(new GameButton { Hotkey = "Q" }, Game.Instance);
            var before = Screen.Add(new GameButton { Hotkey = "W" }, Game.Instance);
            behind.Follow(Player.One, 0);
            before.Follow(Player.One, 1);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the letter is hidden at first");
            GameMakesTheSweep(frames, 0, false);
            GameMakesTheSweep(frames, 1, true);
            world.Advance(0.06f);
            GameShowsChildren(frames, 1, 0);
            GameShowsChildren(frames, 1, 1);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "letter first: the letter is hidden");
            Expect.Equal(true, Child(frames, 1, 0, 1).Shown, "the first without a size stays");
            Expect.Equal(true, Child(frames, 1, 0, 2).Shown, "the second stays");
            Expect.Equal(true, Child(frames, 1, 1, 0).Shown, "letter last: the first without a size stays");
            Expect.Equal(true, Child(frames, 1, 1, 1).Shown, "the second stays");
            Expect.Equal(false, Child(frames, 1, 1, 2).Shown, "the letter, now the third child, is hidden");
        }

        /// <summary>A shop's button has a countdown after its letter and the two without a size: only the letter is hidden.</summary>
        public static void AShopsCountdownStays(FakeWorld world)
        {
            var frames = WithGameChildren();
            GameMakesTheSweep(frames, 0, false);
            frames.AddGameChild("origin 1 0", LetterSize, false, true);
            var button = Screen.Add(new GameButton { Hotkey = "Q", HideGameSweep = true }, Game.Instance);
            button.Follow(Player.One, 0);
            GameShowsChildren(frames, 1, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the letter is hidden");
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "a child without a size is hidden for the sweep");
            Expect.Equal(false, Child(frames, 1, 0, 2).Shown, "the other too");
            Expect.Equal(true, Child(frames, 1, 0, 3).Shown, "the countdown stays");
        }

        /// <summary>HideGameSweep hides every child without a size at every read, in either order, whether it reads shown or not, and leaves the letter with no hotkey of Kit's; with it off they are given back.</summary>
        public static void CommandButtonHidesTheGameSweepOnRequest(FakeWorld world)
        {
            var frames = WithGameChildren();
            GameMakesTheSweep(frames, 0, false);
            GameMakesTheSweep(frames, 1, true);
            var behind = Screen.Add(new GameButton { HideGameSweep = true }, Game.Instance);
            var before = Screen.Add(new GameButton { HideGameSweep = true }, Game.Instance);
            behind.Follow(Player.One, 0);
            before.Follow(Player.One, 1);
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 1, 0, 0).Shown, "letter first: the letter stays with no hotkey of Kit's");
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "the first without a size is hidden");
            Expect.Equal(false, Child(frames, 1, 0, 2).Shown, "the second too");
            Expect.Equal(false, Child(frames, 1, 1, 0).Shown, "letter last: the first without a size is hidden");
            Expect.Equal(false, Child(frames, 1, 1, 1).Shown, "the second too");
            Expect.Equal(true, Child(frames, 1, 1, 2).Shown, "the letter stays");
            Child(frames, 1, 0, 1).Shown = true;
            Child(frames, 1, 1, 0).Shown = true;
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "set again at the next read, whatever it read");
            Expect.Equal(false, Child(frames, 1, 1, 0).Shown, "in either order");
            behind.HideGameSweep = false;
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "no longer asked: given back as it read before, hidden");
            Child(frames, 1, 0, 2).Shown = true;
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 1, 0, 2).Shown, "and not touched again");
        }

        /// <summary>KeepGameLabels leaves the labels, however many there are and wherever they are, and still hides the sweep when asked.</summary>
        public static void KeepGameLabelsLeavesTheLabels(FakeWorld world)
        {
            var frames = WithGameChildren();
            GameMakesTheSweep(frames, 0, true);
            var button = Screen.Add(new GameButton { Hotkey = "Q", KeepGameLabels = true, HideGameSweep = true }, Game.Instance);
            button.Follow(Player.One, 0);
            GameShowsChildren(frames, 1, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the first without a size is hidden");
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "the second too");
            Expect.Equal(true, Child(frames, 1, 0, 2).Shown, "the letter stays");
            var items = Screen.Add(new GameButton { Hotkey = "1", Count = 3, KeepGameLabels = true }, Game.Instance);
            items.FollowItem(Player.One, 0);
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 7, 0, 0).Shown, "an item button's charges stay");
            Expect.Equal(true, Child(frames, 7, 0, 1).Shown, "and its letter");
        }

        /// <summary>An item button has its two children from the start: the charges (child 0) are hidden while Kit's count shows, and the letter (child 1) when Kit has a hotkey.</summary>
        public static void ItemButtonHidesTheGameChargesAndHotkey(FakeWorld world)
        {
            var frames = WithGameChildren();
            var unit = Footman(world);
            var potion = Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance);
            potion.Charges = 3;
            Expect.True(unit.Give(potion), "given");
            var counted = Screen.Add(new GameButton(), Game.Instance);
            var keyed = Screen.Add(new GameButton { Hotkey = "1" }, Game.Instance);
            counted.FollowItem(Player.One, 0);
            keyed.FollowItem(Player.One, 1);
            var other = Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance);
            other.Charges = 2;
            Expect.True(unit.Give(other), "given");
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 7, 0, 0).Shown, "the game's charges are hidden while Kit shows them");
            Expect.Equal(true, Child(frames, 7, 0, 1).Shown, "no hotkey of Kit's: the game's letter stays");
            Expect.Equal(false, Child(frames, 7, 1, 0).Shown, "charges hidden on the second button too");
            Expect.Equal(false, Child(frames, 7, 1, 1).Shown, "the game's hotkey letter is hidden under Kit's");
            GameShowsChildren(frames, 7, 0);
            GameShowsChildren(frames, 7, 1);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 7, 0, 0).Shown, "charges hidden again after the game showed them");
            Expect.Equal(false, Child(frames, 7, 1, 1).Shown, "letter hidden again");
            keyed.KeepGameLabels = true;
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 7, 1, 0).Shown, "KeepGameLabels keeps the game's charges");
            Expect.Equal(true, Child(frames, 7, 1, 1).Shown, "and its letter");
        }

        /// <summary>An item button followed after its unit was selected, with nothing listening for selections yet, is right at its first read: Kit's labels show and the game's are hidden (seen 12-14: it showed the game's until the unit was selected again).</summary>
        public static void ItemButtonIsRightAtItsFirstRead(FakeWorld world)
        {
            var frames = WithGameChildren();
            var unit = Footman(world);
            var potion = Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance);
            potion.Charges = 3;
            Expect.True(unit.Give(potion), "given");
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.5f);
            Expect.Equal(0, Player.One.Selection.Count, "nothing listened to the selection, so it is not known");
            var button = Screen.Add(new GameButton { Hotkey = "1", Count = 3 }, Game.Instance);
            button.FollowItem(Player.One, 0);
            Expect.Equal(true, frames.FrameOf(button.HotkeyLabel.Handle!).Shown, "Kit's hotkey shows at once");
            Expect.Equal(true, frames.FrameOf(button.CountLabel.Handle!).Shown, "and its count");
            Expect.Equal(false, Child(frames, 7, 0, 0).Shown, "the game's charges are hidden at once");
            Expect.Equal(false, Child(frames, 7, 0, 1).Shown, "and its letter");
        }

        /// <summary>Ending the button, or hiding it, gives the game's children back as they read before, also those found later; another player's machine hides nothing.</summary>
        public static void EndingGivesTheGameChildrenBack(FakeWorld world)
        {
            var frames = WithGameChildren();
            var button = Screen.Add(new GameButton { Hotkey = "Q", HideGameSweep = true }, Game.Instance);
            button.Follow(Player.One, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the letter is hidden");
            GameMakesTheSweep(frames, 0, true);
            Child(frames, 1, 0, 1).Shown = true;
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the child found later is hidden");
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "the other too");
            Expect.Equal(false, Child(frames, 1, 0, 2).Shown, "the letter is hidden still");
            button.Visible = false;
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "hidden button: a child that read hidden is given back hidden");
            Expect.Equal(true, Child(frames, 1, 0, 1).Shown, "one that read shown is shown");
            Expect.Equal(true, Child(frames, 1, 0, 2).Shown, "and the letter");
            button.Visible = true;
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 1).Shown, "shown again: hidden again");
            Expect.Equal(false, Child(frames, 1, 0, 2).Shown, "the letter too");
            button.End();
            Expect.Equal(true, Child(frames, 1, 0, 2).Shown, "ended: the letter is back");
            Expect.Equal(true, Child(frames, 1, 0, 1).Shown, "ended: the one that read shown is back");
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "ended: the one that read hidden is as it was");
            world.Advance(0.2f);
            Expect.Equal(true, Child(frames, 1, 0, 2).Shown, "and stays");
        }

        /// <summary>
        /// In a game of several people no machine asks for a child of a command or item button, whatever it holds there (the second
        /// machine's button has two more children): the game's own letter, charges and sweep stay as the game shows them, and a
        /// development build says so once. The twin run checks that the two machines make the same calls.
        /// </summary>
        public static void SeveralPeopleAskNoChildrenOfTheButtons(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.User);
            var frames = WithGameChildren();
            if (FakeWorld.MachineShift == 1)
            {
                GameMakesTheSweep(frames, 0, true);
                GameMakesTheSweep(frames, 1, false);
            }

            var unit = Footman(world);
            var potion = Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance);
            potion.Charges = 3;
            Expect.True(unit.Give(potion), "given");
            var command = Screen.Add(new GameButton { Hotkey = "Q", HideGameSweep = true }, Game.Instance);
            var item = Screen.Add(new GameButton { Hotkey = "1" }, Game.Instance);
            command.Follow(Player.One, 0);
            item.FollowItem(Player.One, 0);
            frames.ChildAsked.Clear();
            world.PlayerSelects(unit.Handle, 0);
            world.Advance(0.3f);
            Expect.Equal(0, frames.ChildAsked.FindAll(name => name.StartsWith("origin 1 ") || name.StartsWith("origin 7 ")).Count, "no child of a command or item button asked for: " + string.Join(", ", frames.ChildAsked));
            Expect.Equal(true, Child(frames, 1, 0, 0).Shown, "the game's letter stays beside Kit's");
            Expect.Equal(true, Child(frames, 7, 0, 0).Shown, "and its charges");
            Expect.Equal(true, Child(frames, 7, 0, 1).Shown, "and its item letter");
#if DEBUG
            Expect.Equal(1, world.Printed.FindAll(line => line.Contains("several people")).Count, "said once");
#endif
            command.End();
            Expect.Equal(true, Child(frames, 1, 0, 0).Shown, "ending gives back what was never hidden");
        }

        /// <summary>A computer does not make a game one of several people: a person and a computer, and the game's letter is hidden under Kit's as for one.</summary>
        public static void AComputerIsNotAPerson(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.SetSlot(1, SlotState.Playing, Controller.Computer);
            var frames = WithGameChildren();
            var button = Screen.Add(new GameButton { Hotkey = "Q" }, Game.Instance);
            button.Follow(Player.One, 0);
            world.Advance(0.06f);
            Expect.Equal(false, Child(frames, 1, 0, 0).Shown, "the game's hotkey letter is hidden, as for one person");
        }

        /// <summary>The game's children are hidden on the following player's machine only.</summary>
        public static void OnlyThePlayersMachineHidesTheGameChildren(FakeWorld world)
        {
            world.LocalSlot = 1;
            var frames = WithGameChildren();
            var button = Screen.Add(new GameButton { Hotkey = "Q" }, Game.Instance);
            button.Follow(Player.One, 0);
            world.Advance(0.06f);
            Expect.Equal(true, Child(frames, 1, 0, 0).Shown, "player one's button on player two's machine: nothing hidden");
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
