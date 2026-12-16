using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases that check the UI kit's parts (decision 212): windows, themes, tabs, lists, slots and rich tooltips.</summary>
    public static class KitCases
    {
        private const int Click = 1, Wheel = 6;

        private static void ClickOn(FakeFramesWorld frames, Frame frame, int slot)
        {
            frames.Fire(frames.FrameOf(frame.MouseHandle!), Click, slot);
        }

        /// <summary>A window is made from the theme's template, 0.3 square, with its title and a close button.</summary>
        public static void WindowMade(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var window = Screen.Add(new Window { Title = "Bag" }, Game.Instance);
            var fake = frames.FrameOf(window.Handle!);
            Expect.Equal("EscMenuBackdrop", fake.Template, "each player's race: the game's Esc menu window");
            Expect.Near(0.3f, fake.Width, "its width");
            Expect.Equal("|cfffcd312Bag|r", frames.FrameOf(window.title.Handle!).Text, "its title, in the theme's gold");
            Expect.Equal(Moonwell.Image.Blank, frames.FrameOf(window.bar.iconFrame!).Texture, "the title bar draws nothing over the title");
            var close = frames.FrameOf(window.close.Handle!);
            Expect.Equal("ScriptDialogButton", close.Template, "the close button is the game's dialog button");
            Expect.Equal("|cfffcd312X|r", frames.FrameOf(window.closeMark.Handle!).Text, "marked X by a label inside it");
        }

        /// <summary>Kit.Theme gives the windows made from then on their template and colours; a window's own Theme overrides it.</summary>
        public static void Themes(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            Kit.Theme = Theme.Orc;
            try
            {
                var orc = Screen.Add(new Window(), Game.Instance);
                var human = Screen.Add(new Window { Theme = Theme.Human }, Game.Instance);
                var tip = new RichTooltip();
                Expect.Equal("MoonwellKitWindowOrc", frames.FrameOf(orc.Handle!).Template, "Kit.Theme's template");
                Expect.Equal("MoonwellKitWindowHuman", frames.FrameOf(human.Handle!).Template, "the window's own theme");
                Expect.Equal("MoonwellKitWindowOrc", tip.Template, "a rich tooltip in Kit.Theme");
                Expect.Equal(211, orc.title.Color.G, "the title in the theme's gold");
            }
            finally
            {
                Kit.Theme = Theme.PlayersRace;
            }
        }

        /// <summary>Showing a window of a group hides the others of the group that its player sees, for each player: windows of another player, of no group or not yet added stay; one shown to everyone closes and is closed by any; Closed does not run for these.</summary>
        public static void WindowGroupShowsOne(FakeWorld world)
        {
            FrameCases.Installed();
            var closed = 0;
            var one = Screen.Add(new Window { Group = "main" }, Game.Instance, shownTo: Player.One);
            var two = Screen.Add(new Window { Group = "main" }, Game.Instance, shownTo: Player.One);
            var other = Screen.Add(new Window { Group = "main" }, Game.Instance, shownTo: Player.Two);
            var apart = Screen.Add(new Window { Group = "side" }, Game.Instance, shownTo: Player.One);
            var free = Screen.Add(new Window(), Game.Instance, shownTo: Player.One);
            var all = Screen.Add(new Window { Group = "main" }, Game.Instance);
            var waiting = new Window { Group = "main" };
            one.Closed += who => closed++;
            Expect.True(one.Visible && two.Visible, "adding shows them as before");
            one.Visible = true;
            Expect.True(!two.Visible, "the one opened hides the other of its player's group");
            Expect.True(one.Visible, "and stays");
            Expect.True(other.Visible && apart.Visible && free.Visible, "another player's, another group's and a window of none stay");
            Expect.True(!all.Visible, "a window shown to everyone is hidden by a group member opening");
            two.Visible = true;
            Expect.True(!one.Visible && two.Visible, "opening the other hides the first");
            Expect.True(other.Visible, "another player's window stays");
            all.Visible = true;
            Expect.True(!two.Visible && !other.Visible, "a window shown to everyone hides the group's for every player");
            Expect.True(apart.Visible, "another group stays");
            Expect.Equal(0, closed, "Closed is for a player's own close");
            two.Group = "";
            two.Visible = true;
            Expect.True(all.Visible && two.Visible, "a window of no group leaves the group alone");
            waiting.Visible = true;
            Expect.True(all.Visible, "a window not added hides nothing when shown");
        }

        /// <summary>Esc hides the open windows that close on it, for the player who pressed it and for windows shown to everyone, and runs Closed with them; others stay.</summary>
        public static void WindowClosesOnEscape(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var heard = new List<string>();
            var one = Screen.Add(new Window { ClosesOnEscape = true }, Game.Instance, shownTo: Player.One);
            var two = Screen.Add(new Window { ClosesOnEscape = true }, Game.Instance, shownTo: Player.Two);
            var all = Screen.Add(new Window { ClosesOnEscape = true }, Game.Instance);
            var plain = Screen.Add(new Window(), Game.Instance, shownTo: Player.One);
            var hidden = Screen.Add(new Window { ClosesOnEscape = true, Visible = false }, Game.Instance, shownTo: Player.One);
            one.Closed += who => heard.Add("one " + who.Slot);
            two.Closed += who => heard.Add("two " + who.Slot);
            all.Closed += who => heard.Add("all " + who.Slot);
            hidden.Closed += who => heard.Add("hidden " + who.Slot);
            frames.PressEscape(0);
            Expect.True(!one.Visible && !all.Visible, "the player's and the everyone's are hidden");
            Expect.True(two.Visible && plain.Visible, "another player's and one that does not close on Esc stay");
            Expect.Equal("one 0, all 0", string.Join(", ", heard), "Closed ran for each, with the player");
            frames.PressEscape(0);
            Expect.Equal(2, heard.Count, "a hidden window is not closed again");
            frames.PressEscape(1);
            Expect.True(!two.Visible, "the other player's");
            Expect.Equal("two 1", heard[2], "with their slot");
            one.Visible = true;
            one.ClosesOnEscape = false;
            frames.PressEscape(0);
            Expect.True(one.Visible, "it stays once it no longer closes on Esc");
        }

        /// <summary>Windows made with ClosesOnEscape or a Group and ended are not kept: the list holds only the living after the next one joins.</summary>
        public static void WindowGroupLetsGoOfEnded(FakeWorld world)
        {
            FrameCases.Installed();
            for (var i = 0; i < 50; i++)
            {
                var window = Screen.Add(new Window { ClosesOnEscape = true }, Game.Instance, shownTo: Player.One);
                window.End();
            }

            var kept = Screen.Add(new Window { Group = "main" }, Game.Instance, shownTo: Player.One);
            Expect.Equal(1, WindowGroups.Count, "only the living window is kept");
            kept.End();
            Screen.Add(new Window { ClosesOnEscape = true }, Game.Instance, shownTo: Player.One).Visible = true;
            Expect.Equal(1, WindowGroups.Count, "an ended one goes at the next join");
        }

        /// <summary>The close button hides the window and runs Closed with the player; Visible shows it again.</summary>
        public static void Close(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var window = Screen.Add(new Window(), Game.Instance);
            var closedBy = -1;
            window.Closed += who => closedBy = who.Slot;
            ClickOn(frames, window.close, 2);
            Expect.Equal(false, window.Visible, "hidden");
            Expect.Equal(2, closedBy, "Closed with the player");
            window.Visible = true;
            Expect.Equal(true, frames.FrameOf(window.Handle!).Shown, "shown again");
        }

        /// <summary>A frame added with no place or size covers the body below the title; one with a size keeps its own place.</summary>
        public static void Body(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var window = Screen.Add(new Window(), Game.Instance);
            var tabs = window.Add(new Tabs());
            var grid = window.Add(new SlotGrid());
            var fake = frames.FrameOf(tabs.Handle!);
            Expect.Equal(2, fake.Points.Count, "tied by two corners");
            Expect.Near(Window.Inset, fake.Points[0].X, "inside the border");
            Expect.True(fake.Points[0].Y < -Window.BarHeight, "below the title");
            Expect.Equal(1, frames.FrameOf(grid.Handle!).Points.Count, "the grid at its own anchor");
        }

        /// <summary>A click on the title picks the window up for that player: its frame follows their cursor on their machine; a second click puts it down there, on every machine, by its Offset. Another player's click meanwhile does nothing, and a window not movable stays.</summary>
        public static void Move(FakeWorld world)
        {
            world.LocalSlot = 0;
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var frames = FrameCases.Installed();
            frames.WindowWidth = 800;
            frames.WindowHeight = 600;
            frames.MouseX = 600;
            frames.MouseY = 150;
            var window = Screen.Add(new Window(), Game.Instance);
            ClickOn(frames, window.bar, 0);
            ClickOn(frames, window.bar, 1);
            world.Advance(0.1f);
            var fake = frames.FrameOf(window.Handle!);
            var drop = 0.15f - Window.BarTop - Window.BarHeight / 2.0f;
            Expect.Near(0.6f - 0.15f, fake.Left, "follows the cursor here");
            Expect.Near(0.45f - drop + 0.15f, fake.Top, "held by its title");
            Expect.Near(0.0f, window.Offset.X, "nothing shared moved yet");
            ClickOn(frames, window.bar, 0);
            world.Advance(0.1f);
            Expect.Near(0.2f, window.Offset.X, "put down: its offset from the screen's centre");
            Expect.Near(0.45f - drop - 0.3f, window.Offset.Y, "and its height");
            frames.MouseX = 100;
            world.Advance(0.1f);
            Expect.Near(0.2f, window.Offset.X, "no longer follows");

            var still = Screen.Add(new Window { Movable = false }, Game.Instance);
            ClickOn(frames, still.bar, 0);
            world.Advance(0.1f);
            Expect.Equal(1, frames.FrameOf(still.Handle!).Points.Count, "not movable: stays at its anchor");
        }

        /// <summary>Tabs show the first page, its button turned off; a click on another shows it and runs Changed; Selected out of range is refused and reported.</summary>
        public static void TabsPages(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var window = Screen.Add(new Window(), Game.Instance);
            var tabs = window.Add(new Tabs());
            var gear = tabs.Page("Gear");
            var stats = tabs.Page("Stats");
            var heard = new List<string>();
            tabs.Changed += (who, page) => heard.Add(who.Slot + ":" + page);
            Expect.Equal(true, gear.Visible, "the first page shows");
            Expect.Equal(false, stats.Visible, "the second does not");
            Expect.Equal(false, tabs.buttons[0].Enabled, "the chosen tab's button off");
            Expect.Equal("Stats", frames.FrameOf(tabs.buttons[1].Handle!).Text, "the tab's title");
            ClickOn(frames, tabs.buttons[1], 0);
            Expect.Equal(true, stats.Visible, "the clicked page shows");
            Expect.Equal(false, gear.Visible, "the other hides");
            Expect.Equal("0:1", string.Join(",", heard), "Changed with the player and the page");
            var printed = world.Printed.Count;
            tabs.Selected = 5;
            Expect.Equal(1, tabs.Selected, "out of range refused");
            Expect.True(world.Printed.Count > printed, "and reported");
            tabs.Selected = 0;
            Expect.Equal("0:1", string.Join(",", heard), "setting it runs no Changed");
        }

        /// <summary>A list shows a page of its items, scrolls with the wheel and its buttons within them, and a row's click runs Picked with its item.</summary>
        public static void List(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var list = Screen.Add(new ScrollList<string> { Rows = 3, Width = 0.2f, Height = 0.1f }, Game.Instance);
            list.Items = new List<string> { "a", "b", "c", "d", "e" };
            string Row(int i) => frames.FrameOf(list.rows[i].Handle!).Text;
            Expect.Equal("a,b,c", Row(0) + "," + Row(1) + "," + Row(2), "the first page");
            Expect.Equal(false, list.up.Enabled, "nothing above");
            frames.Fire(frames.FrameOf(list.rows[0].Handle!), Wheel, 0, -120.0f);
            Expect.Equal(1, list.First, "the wheel down scrolls down");
            ClickOn(frames, list.down, 0);
            ClickOn(frames, list.down, 0);
            Expect.Equal(2, list.First, "kept within the items");
            Expect.Equal(false, list.down.Enabled, "nothing below");
            var picked = "";
            list.Picked += (who, item) => picked = item;
            ClickOn(frames, list.rows[1], 0);
            Expect.Equal("d", picked, "the row's item");
            list.Show = (row, item) => row.Text = item.ToUpper();
            Expect.Equal("C", Row(0), "Show writes the rows");
            list.Items = new List<string> { "x" };
            Expect.Equal(0, list.First, "back to the top when fewer");
            Expect.Equal(false, frames.FrameOf(list.rows[1].Handle!).Shown, "a row past the items hides");
        }

        /// <summary>A First set before the items or the rows reads and draws the same as one set last, and a list that grows gives it back.</summary>
        public static void ListFirstBeforeItems(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var list = Screen.Add(new ScrollList<string> { First = 2, Rows = 3, Width = 0.2f, Height = 0.1f, Items = new List<string> { "a", "b", "c", "d", "e" } }, Game.Instance);
            Expect.Equal(2, list.First, "First first");
            Expect.Equal("c", frames.FrameOf(list.rows[0].Handle!).Text, "draws from it");
            var last = Screen.Add(new ScrollList<string> { Rows = 3, Items = new List<string> { "a", "b", "c", "d", "e" }, First = 2 }, Game.Instance);
            Expect.Equal(2, last.First, "First last");
            var few = Screen.Add(new ScrollList<string> { First = 4, Rows = 3, Items = new List<string> { "a", "b" } }, Game.Instance);
            Expect.Equal(0, few.First, "read within the items");
            few.Items = new List<string> { "a", "b", "c", "d", "e", "f", "g", "h" };
            Expect.Equal(4, few.First, "more items give the asked number back");
            Expect.Equal("e", frames.FrameOf(few.rows[0].Handle!).Text, "and draw from it");
            few.Rows = 5;
            Expect.Equal(3, few.First, "more rows hold it within the items");
            few.Rows = 3;
            Expect.Equal(4, few.First, "fewer rows give it back");
        }

        /// <summary>A slot grid has Columns by Rows slots and its size; dropping a slot on another runs Moved with both, on the target's grid, from this grid or another; an empty slot is not picked up.</summary>
        public static void Slots(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var bag = Screen.Add(new SlotGrid { Columns = 4, Rows = 3 }, Game.Instance);
            var gear = Screen.Add(new SlotGrid { Columns = 2 }, Game.Instance);
            Expect.Equal(12, bag.Count, "Columns by Rows");
            Expect.Near(4 * 0.04f + 3 * SlotGrid.SlotGap, bag.Width, "sized by its slots");
            var look = frames.Frames.Find(f => f.Parent == frames.FrameOf(bag[0].Handle!) && f.Type == "BACKDROP")!;
            Expect.Equal(IconSlot.Empty, look.Texture, "an empty slot draws as the game's empty slots do");
            bag[0].Icon = "sword.blp";
            Expect.Equal("sword.blp", look.Texture, "its icon");
            gear[1].Icon = "shield.blp";
            var heard = new List<string>();
            bag.Moved += (who, from, to) => heard.Add("bag " + (from.Grid == bag ? "bag" : "gear") + from.Index + ">" + to.Index);
            gear.Moved += (who, from, to) => heard.Add("gear " + (from.Grid == bag ? "bag" : "gear") + from.Index + ">" + to.Index);
            ClickOn(frames, bag[0], 0);
            ClickOn(frames, bag[5], 0);
            ClickOn(frames, gear[1], 0);
            ClickOn(frames, bag[2], 0);
            ClickOn(frames, bag[7], 0);
            Expect.Equal("bag bag0>5, bag gear1>2", string.Join(", ", heard), "the moves, on the target's grid; the empty slot not picked up");
            Expect.True(FramesSystem.Drags.HeldBy(Player.Get(0)) == null, "nothing held");
            bag[0].Icon = "";
            Expect.Equal(IconSlot.Empty, look.Texture, "emptied, it draws as an empty slot again");
        }

        /// <summary>A grid's size is the same whatever order Columns, Rows, Gap and Padding are set in.</summary>
        public static void SlotGridSizeIgnoresOrder(FakeWorld world)
        {
            FrameCases.Installed();
            var grid = Screen.Add(new SlotGrid(), Game.Instance);
            grid.Columns = 3;
            grid.Rows = 2;
            grid.Gap = 0.02f;
            grid.Padding = 0.01f;
            Expect.Near(0.18f, grid.Width, "3 slots, 2 gaps and the padding either side");
            Expect.Near(0.12f, grid.Height, "2 slots, a gap and the padding either side");
            var other = Screen.Add(new SlotGrid { Padding = 0.01f, Gap = 0.02f, Rows = 2, Columns = 3 }, Game.Instance);
            Expect.Near(grid.Width, other.Width, "the other order, the width");
            Expect.Near(grid.Height, other.Height, "the other order, the height");
        }

        /// <summary>
        /// A grid's Count and a slot, read inside Local.For right after each change of its size (made, Columns, Rows, SlotSize,
        /// Columns down), make nothing on that machine alone: every machine has made or ended the slots at the change.
        /// </summary>
        public static void SlotsReadInLocalFor(FakeWorld world)
        {
            FrameCases.Installed();
            var grid = Screen.Add(new SlotGrid(), Game.Instance);
            // A unit made after each read puts what one machine made in the read before what the others make later.
            void Read(int index)
            {
                Local.For(Player.One, () =>
                {
                    var count = grid.Count;
                    var slot = grid[index];
                });
                Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
            }

            Read(0);
            grid.Columns = 3;
            Read(2);
            grid.Rows = 2;
            Read(5);
            grid.SlotSize = 0.05f;
            Read(5);
            grid.Columns = 1;
            Read(1);
            Expect.Equal(2, grid.Count, "Columns by Rows after the last change");
        }

        /// <summary>SwapWith swaps two slots' icons and tooltips, as a drop's Moved does (mdlsvensson, 11-07, I42): a tooltip moves to the other slot, shown there and placed above it, and does not end.</summary>
        public static void SwapWith(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var bag = Screen.Add(new SlotGrid { Columns = 4, Rows = 2 }, Game.Instance);
            var sword = new RichTooltip { Title = "Sword" };
            bag[0].Icon = "sword.blp";
            bag[0].Tooltip = sword;
            bag[0].SwapWith(bag[5]);
            Expect.Equal("|sword.blp", bag[0].Icon + "|" + bag[5].Icon, "the icons swapped");
            Expect.Same(sword, bag[5].Tooltip, "the tooltip went with the sword");
            Expect.Same(null, bag[0].Tooltip, "the slot it left has none");
            Expect.Equal(false, sword.HasEnded, "the tooltip did not end");
            var five = frames.FrameOf(bag[5].Handle!);
            var shown = FrameCases.WindowOf(frames, five);
            Expect.True(shown != null && shown == frames.FrameOf(sword.Handle!), "shown in the slot's tooltip place");
            FrameCases.ExpectPoint(shown!, 7, five, 1, 0.0f, 0.01f, "above its new slot");
            Expect.True(FrameCases.WindowOf(frames, frames.FrameOf(bag[0].Handle!)) == null, "the slot it left shows none");
            var shield = new RichTooltip { Title = "Shield" };
            bag[0].Icon = "shield.blp";
            bag[0].Tooltip = shield;
            bag[5].SwapWith(bag[0]);
            Expect.Equal("sword.blp|shield.blp", bag[0].Icon + "|" + bag[5].Icon, "swapped back");
            Expect.True(bag[0].Tooltip == sword && bag[5].Tooltip == shield && !sword.HasEnded && !shield.HasEnded, "both tooltips moved, neither ended");
            Expect.True(FrameCases.WindowOf(frames, five) == frames.FrameOf(shield.Handle!), "the shield's tooltip in slot 6's place");
        }

        /// <summary>A tooltip swapped to another slot keeps the opacity the map set on it and on the frames in it, and a turned-off icon button in it stays faded, though the game sets them all to 255 as it takes its new parent (read 11-30).</summary>
        public static void SwapWithKeepsAlpha(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var bag = Screen.Add(new SlotGrid { Columns = 4, Rows = 2 }, Game.Instance);
            var sword = new RichTooltip { Title = "Sword", Icon = "sword.blp" };
            bag[0].Icon = "sword.blp";
            bag[0].Tooltip = sword;
            sword.Alpha = 160;
            sword.icon.Alpha = 120;
            var rune = sword.Add(new IconButton { Icon = "rune.blp" });
            rune.Enabled = false;
            var picture = frames.FrameOf(rune.Handle!).Children[0];
            var before = Alphas(frames, sword) + " " + picture.Alpha;
            Expect.Equal("160 160 120 " + Moonwell.IconButton.DisabledAlpha, before, "the tooltip, its title, its icon and the button's picture");
            bag[0].SwapWith(bag[5]);
            Expect.Equal(before, Alphas(frames, sword) + " " + picture.Alpha, "all kept after the swap");
        }

        private static string Alphas(FakeFramesWorld frames, RichTooltip tip)
        {
            return frames.FrameOf(tip.Handle!).Alpha + " " + frames.FrameOf(tip.title.Handle!).Alpha + " " + frames.FrameOf(tip.icon.Handle!).Alpha;
        }

        /// <summary>A rich tooltip lays its title beside its icon, or at the corner without one, and shows its cost.</summary>
        public static void RichTip(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var button = Screen.Add(new IconButton(), Game.Instance);
            var tip = new RichTooltip { Title = "Sword", Text = "+10 damage", Cost = "150 gold" };
            button.Tooltip = tip;
            Expect.Near(Moonwell.Tooltip.Inset, tip.title.Offset.X, "the title at the corner with no icon");
            Expect.Equal(false, tip.icon.Visible, "no icon");
            tip.Icon = "sword.blp";
            Expect.Near(Moonwell.Tooltip.Inset + RichTooltip.IconSize + 0.006f, tip.title.Offset.X, "beside the icon");
            Expect.Equal(true, tip.icon.Visible, "the icon shows");
            Expect.Equal("|cfffcd312150 gold|r", frames.FrameOf(tip.cost.Handle!).Text, "the cost, in gold");
            Expect.Equal("+10 damage", tip.Text, "the text");
        }

        /// <summary>A Moved handler that throws is reported with the grid, and the next still runs.</summary>
        public static void MovedThrows(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var bag = Screen.Add(new SlotGrid { Columns = 2 }, Game.Instance);
            bag[0].Icon = "a.blp";
            var second = false;
            bag.Moved += (who, from, to) => { throw new System.InvalidOperationException("boom"); };
            bag.Moved += (who, from, to) => second = true;
            var printed = world.Printed.Count;
            ClickOn(frames, bag[0], 0);
            ClickOn(frames, bag[1], 0);
            Expect.True(world.Printed.Count > printed && world.Printed[printed].Contains("Moved"), "reported with the event");
            Expect.Equal(true, second, "the next handler ran");
        }
    }
}
