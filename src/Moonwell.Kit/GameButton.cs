using System;

namespace Moonwell
{
    /// <summary>
    /// Kit's look laid over one of the game's own command buttons or item buttons, which keep casting, targeting and their
    /// own cooldown: the button's slot is this frame, the game's button is put on it with GamePiece.Fill (Follow), and what Kit
    /// draws over it takes no click, so the click reaches the game's button. It draws the sweep in the 64 dark wedge images the
    /// build writes for a map that uses the kit, the hotkey's text in the top right corner, a count in the bottom right and
    /// the selection frame of an ActionButton. Of a command button it follows the first selected unit's ability that sits
    /// on that place of the card (its ButtonColumn and ButtonRow) for the sweep; of an item button, the item in that slot of
    /// the unit for the count (its charges). 0.04 square unless sized.
    /// What the game draws on its own button by itself is hidden on the player's machine, as Kit draws its own: its hotkey
    /// letter while Hotkey shows (a command button's first child that has a size; an item button's second), its charges number
    /// while Kit's count shows (an item button's first) unless KeepGameLabels, and its cooldown sweep (the children of a
    /// command button that have no size) when HideGameSweep. The game makes a command button's children one by one, in no fixed
    /// order, so they are found by their size and looked up again when their number changes. The game shows them again when it
    /// shows the button, so they are hidden again at each read (since 0.51.0). A cooldown's number is no child frame and
    /// stays. They are shown again as they read before when the button ends or is hidden.
    /// </summary>
    public class GameButton : Panel
    {
        /// <summary>The columns of the command card.</summary>
        internal const int CardColumns = 4;

        /// <summary>The buttons of the command card.</summary>
        internal const int CardButtons = 12;

        /// <summary>The slots of a unit's inventory, and so the item buttons.</summary>
        internal const int ItemButtons = 6;

        internal readonly Image sweep;

        internal readonly Label hotkeyLabel;

        internal readonly Label countLabel;

        internal Theme theme;

        internal Player? followed;

        internal bool forItem;

        internal int at = -1;

        internal int step = -1;

        /// <summary>The cooldown the sweep is a share of: the ability's full one when it was first seen running, or the longest left seen since; 0 when none runs.</summary>
        internal float total;

        /// <summary>The id of the ability the total was taken from; 0 when none.</summary>
        internal int totalOf;

        internal int? countValue;

        /// <summary>Whether Kit's sweep, hotkey and count show: they hide while the place followed holds nothing.</summary>
        internal bool partsShown = true;

        internal bool ticking;

        internal bool keepGameLabels;

        internal bool hideGameSweep;

        /// <summary>The game button whose children are kept in gameKids, to ask again when the game gives another.</summary>
        internal framehandle? gameKidsOf;

        /// <summary>How many children the game's button had when gameKids was looked up; -1 before. A button with another number is looked up again.</summary>
        internal int gameKidsSeen = -1;

        internal framehandle[]? gameKids;

        /// <summary>For each of gameKids: whether it has no size (the sweep or its companion; the rest are labels), read by the player's machine at its first change after the lookup (gameKidsSized).</summary>
        internal bool[]? gameKidZero;

        internal bool gameKidsSized;

        /// <summary>For each of gameKids: whether this hid it on this machine.</summary>
        internal bool[]? gameKidHidden;

        /// <summary>For each of gameKids: whether it read shown just before this hid it, which is what it is given back.</summary>
        internal bool[]? gameKidWas;

        /// <summary>How many of gameKids this hides now.</summary>
        internal int gameHiddenCount;

        internal bool selected;

        internal Image[]? edges;

        /// <summary>Makes a button's overlay with no slot yet, to be added to the screen or to another frame, then given a slot with Follow or FollowItem.</summary>
        public GameButton()
        {
            Template = "";
            width = 0.04f;
            height = 0.04f;
            sized = true;
            theme = Kit.Theme;

            // Decided here, in code every machine runs, and not at the first read, which only the player's machine makes.
            People.Several();
            sweep = Add(new Image { Texture = Image.Blank });
            sweep.Fill(this);
            hotkeyLabel = Add(new Label { Alignment = FramePoint.TopRight });
            SpanInside(hotkeyLabel);
            countLabel = Add(new Label { Alignment = FramePoint.BottomRight });
            SpanInside(countLabel);
            Dress();
        }

        /// <summary>Spans a label across the button, in from its edges by the thickness of the selection frame, so a selected button's frame does not cover the text.</summary>
        private void SpanInside(Label label)
        {
            var edge = ActionButton.EdgeThickness;
            label.Attach(FramePoint.TopLeft, this, FramePoint.TopLeft, edge, -edge);
            label.Attach(FramePoint.BottomRight, this, FramePoint.BottomRight, -edge, edge);
        }

        /// <summary>The button's look, Kit.Theme as it was made unless set: the hotkey's and count's colour, size and font. Set it before the button is added, as the sizes and font are read when the labels are made.</summary>
        [LocalSafe]
        public Theme Theme
        {
            get { return theme; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                theme = value;
                Dress();
            }
        }

        private void Dress()
        {
            hotkeyLabel.Color = theme.Text;
            countLabel.Color = theme.Text;
            theme.Style(hotkeyLabel, theme.TextSize);
            theme.Style(countLabel, theme.TextSize);
        }

        /// <summary>The player whose game button this lays over; null before Follow.</summary>
        [LocalSafe]
        public Player? Followed => followed;

        /// <summary>The place on the command card or the inventory it follows, from 0; -1 before Follow. The command card is four columns by three rows, from the top left, so a place is its row times four plus its column; the inventory's slots are 0 to 5.</summary>
        [LocalSafe]
        public int Slot => at;

        /// <summary>Whether it follows an item button, not a command button.</summary>
        [LocalSafe]
        public bool IsItem => forItem;

        /// <summary>The key's text in the top right corner, as Q; empty unless set. It only shows the key: the game's own button takes the key press. It, the count and the sweep hide while the place followed holds nothing (a command place with no ability of the selected unit and no button of the game's shown there, an item slot with no item, or nothing selected), and show again when it fills.</summary>
        [LocalSafe]
        public string Hotkey
        {
            get { return hotkeyLabel.Text; }
            set { hotkeyLabel.Text = value; }
        }

        /// <summary>
        /// A number in the bottom right corner the map sets, as a stack; null, the default, shows none. On an item button the item's charges
        /// show instead while it has any, each time they are read.
        /// </summary>
        [LocalSafe]
        public int? Count
        {
            get { return countValue; }
            set
            {
                countValue = value;
                countLabel.Text = value == null ? "" : value.Value.ToString();
            }
        }

        /// <summary>
        /// Whether the game's own hotkey letter and charges number stay on its button beside Kit's (since 0.51.0); false, the default,
        /// hides them while Kit shows its own, Hotkey for the letter and the count for the charges. Set on every machine.
        /// </summary>
        [LocalSafe]
        public bool KeepGameLabels
        {
            get { return keepGameLabels; }
            set { keepGameLabels = value; }
        }

        /// <summary>
        /// Whether the game's own cooldown sweep on a command button is hidden under Kit's (since 0.51.0); false, the default, as the
        /// map may draw no sweep of its own. It hides the children of the button that have no size, at every read. The cooldown's number cannot be hidden, as it is no child frame (seen 12-14). An item button has none. Set on every machine.
        /// </summary>
        [LocalSafe]
        public bool HideGameSweep
        {
            get { return hideGameSweep; }
            set { hideGameSweep = value; }
        }

        /// <summary>Whether the button shows as selected, a frame of Theme.Selected round its edge; false unless set. It is only a look.</summary>
        [LocalSafe]
        public bool Selected
        {
            get { return selected; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                selected = value;
                if (edges == null && value)
                {
                    edges = ActionButton.MakeEdges(this, theme);
                }

                if (edges != null)
                {
                    for (var i = 0; i < edges.Length; i++)
                    {
                        edges[i].Visible = value;
                    }
                }
            }
        }

        /// <summary>The image the sweep draws in, covering the button.</summary>
        [LocalSafe]
        public Image Sweep => sweep;

        /// <summary>The hotkey's text.</summary>
        [LocalSafe]
        public Label HotkeyLabel => hotkeyLabel;

        /// <summary>The count's text.</summary>
        [LocalSafe]
        public Label CountLabel => countLabel;

        /// <summary>
        /// Puts the player's game command button of that place on the card (0 to 11, from the top left, four to a row) on this frame, at its
        /// size, and draws Kit's look over it from now on, following the first selected unit's ability on that place. The button must be
        /// added first. It follows one place for good: a second Follow is refused, as a game button cannot be taken off a frame it fills.
        /// The game's button keeps casting, targeting and its own cooldown.
        /// </summary>
        public void Follow(Player player, int place)
        {
            Take(player, place, false);
        }

        /// <summary>Puts the player's game item button of that slot (0 to 5) on this frame and draws Kit's look over it, as Follow does for a command button; its count is the charges of the item in that slot of the first selected unit.</summary>
        public void FollowItem(Player player, int inventorySlot)
        {
            Take(player, inventorySlot, true);
        }

        private void Take(Player player, int place, bool item)
        {
            if (HasEnded)
            {
                return;
            }

            if (handle == null)
            {
                Errors.Refuse("GameButton.Follow", Names.NameOf(this) + " is not added yet: add it to the screen first");
                return;
            }

            if (at >= 0)
            {
                Errors.Refuse("GameButton.Follow", Names.NameOf(this) + " follows a game button already: a game button cannot be taken off a frame it fills");
                return;
            }

            var most = item ? ItemButtons : CardButtons;
            if (place < 0 || place >= most)
            {
                Errors.Refuse("GameButton.Follow", "place " + place + " is not one of the " + most + " " + (item ? "item buttons" : "command buttons") + " (0 to " + (most - 1) + ")");
                return;
            }

            if (!over)
            {
                Errors.Warn(this, ".Follow", new MoonwellException(Names.NameOf(this) + " is below the game's HUD, where the game's button draws over Kit's sweep, hotkey and count: add it with Screen.AddOver"));
            }

            followed = player;
            forItem = item;
            at = place;
            var ui = player.GameUi();
            (item ? ui.ItemButtons[place] : ui.CommandButtons[place]).Fill(this);
            SelectionChanges.Watch(Changed);
            Read();
            if (!ticking)
            {
                ticking = true;
                KitTicks.Join(Tick);
            }
        }

        // The selection is only followed once something listens for its events: the kit's own lists do it this way.
        private bool Changed(Player player)
        {
            if (HasEnded)
            {
                return false;
            }

            if (player == followed)
            {
                Read();
            }

            return true;
        }

        private bool Tick()
        {
            if (HasEnded)
            {
                ticking = false;
                return false;
            }

            Read();
            return true;
        }

        /// <summary>The unit whose card the game shows: the first the player has selected; null when none.</summary>
        internal Unit? Shown()
        {
            if (followed == null)
            {
                return null;
            }

            var selection = followed.Selection;
            return selection.Count > 0 ? selection[0] : null;
        }

        /// <summary>The ability of the unit on this place of the card; null when none.</summary>
        internal Ability? OnCard(Unit unit)
        {
            var abilities = unit.LiveAbilities;
            for (var i = 0; i < abilities.Count; i++)
            {
                if (abilities[i].ButtonRow * CardColumns + abilities[i].ButtonColumn == at)
                {
                    return abilities[i];
                }
            }

            return null;
        }

        /// <summary>Reads the unit again and draws the sweep or the charges, only on a change.</summary>
        internal void Read()
        {
            var unit = Shown();
            if (forItem)
            {
                var held = unit?.ItemIn(at);
                // No unit read is not always no unit selected: the selection is only known from when something listens for it, and a
                // button followed after the unit was selected finds it empty until the next change. The game's own item button, shown only
                // for a unit with an inventory, stands in for it then, as GameShows does for a command button.
                ShowParts(held != null || (unit == null && GameShowsItem()));
                if (held != null && held.Charges > 0)
                {
                    SetCountText(held.Charges.ToString());
                }
                else
                {
                    SetCountText(countValue == null ? "" : countValue.Value.ToString());
                }

                HideGameParts();
                return;
            }

            var ability = unit == null ? null : OnCard(unit);
            ShowParts(ability != null || GameShows());
            var left = ability == null ? 0.0f : ability.CooldownLeft;
            var id = ability == null ? 0 : ability.Id;
            if (id != totalOf)
            {
                // Another ability on this place: the old one's cooldown is not its total (shortcut: a different unit with the same ability keeps the total).
                totalOf = id;
                total = 0.0f;
            }

            if (left <= 0.0f)
            {
                total = 0.0f;
            }
            else if (total <= 0.0f)
            {
                // First seen: the ability's full cooldown if it is the longer (a cooldown started part way is shown as part way), else what is left.
                var full = ability!.LiveCooldown;
                total = full > left ? full : left;
            }
            else if (left > total)
            {
                total = left;
            }

            var now = left > 0.0f ? ActionButton.SweepStep(left, total) : 0;
            if (now != step)
            {
                step = now;
                sweep.Texture = ActionButton.SweepTexture(now);
            }

            HideGameParts();
        }

        /// <summary>Hides the children of the game's button that draw what Kit draws, on the player's machine, and gives back those no longer wanted hidden.</summary>
        /// <remarks>
        /// The game makes a command button's children when it first needs them and in no fixed order (seen 12-14: one child, the hotkey
        /// letter, on a fresh button; three after a cooldown, the two without a size before or after the letter), so the children are
        /// looked up again whenever the button has another number of them than at the last lookup. A command button has none until the
        /// local player's selection fills it, and an item button none until it first shows an item for the local player; asking for a
        /// child uses up a handle id the first time it gives that frame (seen 12-17). So the number of children, and the number of
        /// handle ids used, differs between machines: in a game of several people (People) no machine asks, and the game's own letter,
        /// charges and sweep stay beside Kit's. With one person the count is read and the lookup follows it. What only the player's
        /// machine does is to read the children's sizes and visibility and to set them (ChangeGameParts). A button that hides nothing,
        /// with KeepGameLabels and no HideGameSweep, looks nothing up, which every machine knows alike as both are set on every machine.
        /// </remarks>
        private void HideGameParts()
        {
            if (followed == null)
            {
                return;
            }

            if (People.Several())
            {
                if (hideGameSweep || (!keepGameLabels && (hotkeyLabel.Text.Length > 0 || countLabel.Text.Length > 0)))
                {
                    Dev.Note("a game with several people leaves the game's own hotkey letter, charges and sweep on its command and item buttons, beside Kit's: the game makes their children at a different time on each machine, and asking for one uses up a handle id, so no machine asks. Set KeepGameLabels and give a GameButton no Hotkey or Count of its own to show each once.");
                }

                return;
            }

            if (gameHiddenCount == 0 && keepGameLabels && !hideGameSweep)
            {
                return;
            }

            var world = FramesSystem.World;
            var ui = followed.GameUi();
            var button = (forItem ? ui.ItemButtons[at] : ui.CommandButtons[at]).Handle;
            if (button == null)
            {
                return;
            }

            if (gameKidsOf != button)
            {
                GiveBackGameParts();
                gameKidsOf = button;
                gameKidsSeen = -1;
            }

            var count = world.ChildCount(button);
            if (count != gameKidsSeen)
            {
                LookUpGameParts(button, count);
            }

            ChangeGameParts();
        }

        /// <summary>Looks the children of the game's button up again: those hidden are given back first, as the new order may be another.</summary>
        private void LookUpGameParts(framehandle button, int count)
        {
            GiveBackGameParts();
            var world = FramesSystem.World;
            gameKidsSeen = count;
            gameKids = new framehandle[count];
            gameKidZero = new bool[count];
            gameKidHidden = new bool[count];
            gameKidWas = new bool[count];
            gameKidsSized = false;
            for (var i = 0; i < count; i++)
            {
                gameKids[i] = world.ChildAt(button, i);
            }
        }

        /// <summary>Whether this hides the child, from what it is: a child with no size is the sweep or its companion, which only HideGameSweep hides on a command button; of the labels, a command button's first is its hotkey letter (the others, a shop's countdown, stay), an item button's first its charges and its second its hotkey letter.</summary>
        private bool Wants(int index, int labelsBefore)
        {
            if (gameKidZero![index])
            {
                return hideGameSweep && !forItem;
            }

            if (keepGameLabels)
            {
                return false;
            }

            if (forItem)
            {
                return labelsBefore == 0 ? countLabel.Text.Length > 0 : labelsBefore == 1 && hotkeyLabel.Text.Length > 0;
            }

            return labelsBefore == 0 && hotkeyLabel.Text.Length > 0;
        }

        [InStep("only this machine's player's machine reads and sets the game's own frames, drawing and nothing a map reads; GameShows is the same")]
        private void ChangeGameParts()
        {
            if (gameKids == null || !Runtime.World.IsLocal(followed!.Handle))
            {
                return;
            }

            var hide = !ending && !HasEnded && partsShown && ShowsHere();
            var world = FramesSystem.World;
            if (!gameKidsSized)
            {
                gameKidsSized = true;
                for (var i = 0; i < gameKids.Length; i++)
                {
                    gameKidZero![i] = world.FrameWidth(gameKids[i]) <= 0.0f && world.FrameHeight(gameKids[i]) <= 0.0f;
                }
            }

            var labels = 0;
            for (var i = 0; i < gameKids.Length; i++)
            {
                var zero = gameKidZero![i];
                var wanted = hide && Wants(i, labels);
                if (!zero)
                {
                    labels++;
                }

                if (wanted)
                {
                    // A label is set when it reads shown. The sweep reads hidden while it draws (seen 12-14), so a child with no size is set at every read.
                    var reads = world.FrameShown(gameKids[i]);
                    if (zero || reads)
                    {
                        if (!gameKidHidden![i])
                        {
                            gameKidHidden[i] = true;
                            gameKidWas![i] = reads;
                            gameHiddenCount++;
                        }

                        world.ShowFrame(gameKids[i], false);
                    }
                }
                else if (gameKidHidden![i])
                {
                    world.ShowFrame(gameKids[i], gameKidWas![i]);
                    gameKidHidden[i] = false;
                    gameHiddenCount--;
                }
            }
        }

        /// <summary>Gives back what this hid among the children looked up, each as it read before, and forgets them.</summary>
        [InStep("only this machine's player's machine sets the game's own frames, drawing and nothing a map reads; ChangeGameParts is the same")]
        private void GiveBackGameParts()
        {
            if (gameKids != null && gameHiddenCount > 0 && Runtime.World.IsLocal(followed!.Handle))
            {
                var world = FramesSystem.World;
                for (var i = 0; i < gameKids.Length; i++)
                {
                    if (gameKidHidden![i])
                    {
                        world.ShowFrame(gameKids[i], gameKidWas![i]);
                    }
                }
            }

            gameKids = null;
            gameKidZero = null;
            gameKidHidden = null;
            gameKidWas = null;
            gameHiddenCount = 0;
        }

        /// <summary>The game's own hotkey, charges and sweep show again on its button once this ends.</summary>
        protected override void OnEnd()
        {
            HideGameParts();
            base.OnEnd();
        }

        /// <summary>Whether the game shows its own command button on this place: a place the card fills with an order that is no ability (Move, Stop, Attack) has its button shown, and the unit's abilities alone would call it empty. Not checked in the game for a place the card leaves empty.</summary>
        [InStep("a read of the game's button on this machine, given only to ShowParts, which shows or hides this button's own hotkey, count and sweep frames, drawing and nothing a map reads; it is local as GameButton's Read is")]
        private bool GameShows()
        {
            return followed != null && FramesSystem.World.FrameShown(followed.GameUi().CommandButtons[at].Handle);
        }

        [InStep("a read of the game's button on this machine, given only to ShowParts, which shows or hides this button's own hotkey, count and sweep frames, drawing and nothing a map reads; it is local as GameButton's Read is")]
        private bool GameShowsItem()
        {
            return followed != null && FramesSystem.World.FrameShown(followed.GameUi().ItemButtons[at].Handle);
        }

        private void ShowParts(bool filled)
        {
            if (filled == partsShown)
            {
                return;
            }

            partsShown = filled;
            sweep.Visible = filled;
            hotkeyLabel.Visible = filled;
            countLabel.Visible = filled;
        }

        private void SetCountText(string text)
        {
            if (countLabel.Text != text)
            {
                countLabel.Text = text;
            }
        }
    }
}
