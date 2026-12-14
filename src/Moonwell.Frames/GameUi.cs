using System.Collections.Generic;
using Moonwell.Engine;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// A player's own view of the game's HUD, from player.GameUi(): each piece set here changes only that player's screen,
    /// and lasts until set again, as a camera's does. Reads give what was set, the same on every machine; setting is not
    /// allowed inside Local.For. What the game shows or places again by itself is set again every second on the player's
    /// machine. Moving the chat and the game's messages, and moving the hero buttons, are left out, as the game crashes or draws them
    /// wrong (seen 10-15 and 11-05).
    /// </summary>
    public sealed class GameUi
    {
        private readonly Player player;

        private HudFrames hud;

        private readonly List<GamePiece> pieces = new List<GamePiece>();

        private bool visible = true;

        /// <summary>Whether this machine has the command card's click blocker hidden.</summary>
        [MachineLocal]
        private bool blockerOff;

        /// <summary>Whether this machine has each hero button's glow off the screen.</summary>
        [MachineLocal]
        private readonly bool[] glowsOff;

        internal GameUi(Player player, HudFrames hud)
        {
            this.player = player;
            this.hud = hud;
            glowsOff = new bool[hud.Glows.Length];
            Minimap = Keep(new MovablePiece(player, hud.Minimap, false, true, null, false, 0.139375f, 0.138125f));
            MinimapButtons = Plain(hud.MinimapButtons);
            Portrait = Keep(new PortraitPiece(player, hud.Portrait));
            HeroBar = Keep(new GamePiece(player, new[] { hud.HeroBar }));
            HeroButtons = Plain(hud.HeroButtons);
            TopBar = Keep(new GamePiece(player, hud.TopBar));
            CommandButtons = Movable(hud.CommandButtons, hud.CommandHolders, true);
            ItemButtons = Movable(hud.ItemButtons, hud.ItemHolders, false);
            SelectionIcons = Keep(new MovablePiece(player, hud.SelectionPanel, false, false, null, true));
            UnitDetails = Keep(new HeldPiece(player, hud.UnitDetailParts, HeldPiece.Way.Scale, null));
            UnitName = Keep(new HeldPiece(player, new[] { hud.UnitName, hud.BuildingName }, HeldPiece.Way.Points, new[] { hud.UnitDetail, hud.BuildingDetail }));
            InventoryText = Keep(new HeldPiece(player, new[] { hud.InventoryText }, HeldPiece.Way.Alpha, null));
            InventoryCover = Keep(new HeldPiece(player, new[] { hud.InventoryCover }, HeldPiece.Way.Scale, null));
            BuildQueue = Keep(new HeldPiece(player, new[] { hud.BuildingDetail }, HeldPiece.Way.Scale, null));
            ChatMessages = Keep(new GamePiece(player, new[] { hud.ChatMessages }));
            ChatBox = FramesSystem.ChatBoxOf(player);
            var buttons = new List<MenuButton>();
            for (var i = 0; i < hud.MenuButtons.Length; i++)
            {
                buttons.Add(Keep(new MenuButton(player, hud.MenuButtons[i], hud.MenuLabels[i])));
            }

            Menu = new GameMenu(buttons, Keep(new MenuText(player, hud.ConfirmTitle)), Keep(new MenuText(player, hud.ConfirmMessage)));
        }

        /// <summary>A saved game loaded: each piece takes its game frames, looked up again on every machine, before the map's frames are made again, so a frame tied to a piece finds it.</summary>
        internal void Rebind(HudFrames fresh)
        {
            var made = new GameUi(player, fresh);
            hud = fresh;
            blockerOff = false;
            for (var i = 0; i < glowsOff.Length; i++)
            {
                glowsOff[i] = false;
            }

            for (var i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] is FoundPiece found)
                {
                    found.Look();
                }
                else
                {
                    pieces[i].Rebind(made.pieces[i]);
                }
            }
        }

        /// <summary>The game's menu frames are back after a load: the menu's pieces take them and, on the player's machine, set again what the map set.</summary>
        internal void RestoreMenu(HudFrames fresh)
        {
            var made = new GameUi(player, fresh);
            for (var i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] is MenuButton || pieces[i] is MenuText)
                {
                    pieces[i].Rebind(made.pieces[i]);
                    if (Runtime.World.IsLocal(player.Handle))
                    {
                        pieces[i].Restore();
                    }
                }
            }
        }

        /// <summary>After the map's frames are made again, the player's machine sets the HUD again as the map left it, as the load may give it back as the game starts it; a piece tied to a frame follows the frame made again.</summary>
        internal void Restore()
        {
            if (!Runtime.World.IsLocal(player.Handle))
            {
                return;
            }

            if (!visible)
            {
                Apply();
            }

            for (var i = 0; i < pieces.Count; i++)
            {
                pieces[i].Restore();
            }

            Hold();
        }

        /// <summary>Whether the game's HUD shows on the player's screen; true unless set. Hidden, the console's art and the frames over it go, clicks reach the world down to the window's bottom, nothing left behind takes them (the command card's blocker is hidden), and the map's own frames still draw; the command buttons and life bars stay, as the game leaves them (seen 11-05 and 11-13). A piece set Visible again shows over it (see GamePiece.Visible); shown again, pieces the map hid stay hidden.</summary>
        [LocalSafe]
        public bool Visible
        {
            get { return visible; }
            set
            {
                visible = value;
                if (!value)
                {
                    for (var i = 0; i < pieces.Count; i++)
                    {
                        pieces[i].overHud = false;
                    }
                }

                if (Runtime.World.IsLocal(player.Handle))
                {
                    Apply();
                }

                Held();
            }
        }

        /// <summary>The minimap, which can be moved: given a map's frame to sit by, it draws over the console's art.</summary>
        [LocalSafe]
        public MovablePiece Minimap { get; }

        /// <summary>The five buttons beside the minimap.</summary>
        [LocalSafe]
        public IReadOnlyList<GamePiece> MinimapButtons { get; }

        /// <summary>The portrait of the first unit selected, which can be put in a map's frame with Fill. Hidden with Visible or with the whole HUD, it takes the unit's voice with it; PictureVisible hides its picture alone (heard 11-29).</summary>
        [LocalSafe]
        public PortraitPiece Portrait { get; }

        /// <summary>The bar of hero icons at the top left, with its buttons.</summary>
        [LocalSafe]
        public GamePiece HeroBar { get; }

        /// <summary>The seven hero icons; hidden, or with the whole HUD hidden, each one's glow for unspent skill points is put off the screen too, as hiding the glow does not hold (seen 11-12).</summary>
        [LocalSafe]
        public IReadOnlyList<GamePiece> HeroButtons { get; }

        /// <summary>The top bar: its buttons, the gold, lumber and food, and the FPS line; hidden, it leaves its black boxes (seen 11-03).</summary>
        [LocalSafe]
        public GamePiece TopBar { get; }

        /// <summary>The twelve command buttons, from the top left, row by row; hidden by a scale of nothing, as the game shows them again at each selection otherwise, and their hotkeys still work (seen 11-03). A moved one leaves nothing behind taking clicks.</summary>
        [LocalSafe]
        public IReadOnlyList<MovablePiece> CommandButtons { get; }

        /// <summary>The six inventory buttons, from the top left, row by row. With the whole HUD hidden, set Visible they show alone: the inventory's text and cover stay hidden unless set Visible too. A moved one leaves nothing behind taking clicks.</summary>
        [LocalSafe]
        public IReadOnlyList<MovablePiece> ItemButtons { get; }

        /// <summary>The selection panel: a group's icons, with life and mana. Moved, it takes no clicks: tied at no size, a group's icons draw up and left of its point (three icons with their bars from about 0.093 to 0.002 left of it and 0.064 to 0.099 above it), and one unit's name and class line hang centred from it (seen 11-13). It shows one unit's details too, unless UnitDetails and UnitName are hidden. The inventory's bar sits in the panel, so moving the icons moves the inventory's text with them (seen 11-13), and the item buttons not moved too.</summary>
        [LocalSafe]
        public MovablePiece SelectionIcons { get; }

        /// <summary>One unit's damage, armour and stat boxes in the selection panel.</summary>
        [LocalSafe]
        public GamePiece UnitDetails { get; }

        /// <summary>The selected unit's name in the selection panel, with its class or level line and the hero's experience bar, which are tied to it; and a building's name over its queue (see BuildQueue), with the line under it.</summary>
        [LocalSafe]
        public GamePiece UnitName { get; }

        /// <summary>The inventory's "Inventory" text.</summary>
        [LocalSafe]
        public GamePiece InventoryText { get; }

        /// <summary>The console's stone art over the slots of a unit with no inventory.</summary>
        [LocalSafe]
        public GamePiece InventoryCover { get; }

        /// <summary>A building's panel in the selection panel while it trains or researches: its name, the "Training" line and bar, the icon in progress and the queued icons, which cancel when clicked. It moves with SelectionIcons, and hidden it takes the building's name with it; UnitName hides the name alone. An idle building shows UnitDetails instead (seen 11-13).</summary>
        [LocalSafe]
        public GamePiece BuildQueue { get; }

        /// <summary>The game's chat messages, the lines players' chat prints at the lower left; it only shows and hides, never moves, as moving it crashes the game (seen 11-05). Hidden, it leaves the chat's own box and Enter alone, and a line sent while hidden shows once it is shown again; the lines a map prints (DisplayTextToPlayer) and the "was victorious" lines are not in it and stay shown (seen 12-04).</summary>
        [LocalSafe]
        public GamePiece ChatMessages { get; }

        /// <summary>The game's chat box, the edit box the player types a chat line into: the text typed so far, and Enter (see ChatBox). Read only, as the game lets a map neither read nor set its text; it is followed by the game's events on it. It has no Visible: it opens and closes by the player's Enter and Esc.</summary>
        [LocalSafe]
        public ChatBox ChatBox { get; }

        /// <summary>The buttons of the game's menu (F10): Pause, SaveGame, LoadGame, Options, Help, Tips, EndGame and Return, each shown, enabled and labelled for this player alone, as in player.GameUi().Menu.SaveGame.Enabled = false; also the buttons of its End Game panel and of its quit confirmation, and the confirmation's two texts.</summary>
        [LocalSafe]
        public GameMenu Menu { get; }

        private readonly Dictionary<string, FoundPiece> found = new Dictionary<string, FoundPiece>();

        /// <summary>A frame of the game's by its name in its .fdf and create context (0 for most; the game's dialog frames, ScriptDialog, ScriptDialogBackdrop and ScriptDialogButton, have contexts of their own, 0 to 256), as a FoundPiece: Visible, and a map's frame tied to it with Attach. The same piece again for the same name and context; null when the game has none. Call it on every machine, not inside Local.For, as the first lookup of a frame gives it a handle. The game's own frames can be unsafe to touch (the game crashed on some, seen 10-15): only a frame the map knows is the game's dialog or HUD.</summary>
        public FoundPiece? Find(string name, int context = 0)
        {
            var key = context + ":" + name;
            if (!found.TryGetValue(key, out var piece))
            {
                var frame = FramesSystem.World.GameFrame(name, context);
                if (frame == null)
                {
                    return null;
                }

                piece = Keep(new FoundPiece(player, name, context, frame));
                found[key] = piece;
            }

            return piece;
        }

        /// <summary>The parent of a found piece; null when the game gives none.</summary>
        internal FoundPiece? ParentOf(FoundPiece below)
        {
            if (below.parent == null)
            {
                var frame = below.frames[0] == null ? null : FramesSystem.World.ParentOf(below.frames[0]);
                if (frame == null)
                {
                    return null;
                }

                below.parent = Keep(new FoundPiece(player, below, frame));
            }

            return below.parent;
        }

        /// <summary>Opens the game's menu (F10) on the player's screen, as a click on the top bar's Menu button does, even while the HUD or the top bar is hidden (seen 11-20, by the map's own click). Not inside Local.For: call it for the player whose button was clicked, as button.Clicked += who => who.GameUi().OpenMenu().</summary>
        public void OpenMenu()
        {
            Click(hud.MenuButton);
        }

        /// <summary>Opens the game's allies dialog (F11) on the player's screen, as a click on the top bar's Allies button does. Not inside Local.For.</summary>
        public void OpenAllies()
        {
            Click(hud.AlliesButton);
        }

        /// <summary>Opens the game's quest log (F9) on the player's screen, as a click on the top bar's Quests button does. Not inside Local.For.</summary>
        public void OpenQuests()
        {
            Click(hud.QuestsButton);
        }

        /// <summary>Opens the game's message log (F12) on the player's screen, as a click on the top bar's Log button does. Not inside Local.For.</summary>
        public void OpenLog()
        {
            Click(hud.LogButton);
        }

        /// <summary>Clicks a top bar button on the player's machine alone.</summary>
        [InStep("a click on a button of the game's own top bar opens its panel (the log, the menus) on that player's screen and sends nothing to the other machines")]
        private void Click(framehandle button)
        {
            if (Runtime.World.IsLocal(player.Handle))
            {
                FramesSystem.World.ClickFrame(button);
            }
        }

        /// <summary>Whether a piece shows now on its player's screen: set Visible, and the whole HUD shown or the piece set Visible over it.</summary>
        internal bool Shows(GamePiece piece)
        {
            return piece.visible && (visible || piece.overHud);
        }

        /// <summary>This machine's window changed size: the portrait, placed by the window's shape, is placed again.</summary>
        internal void WindowChanged()
        {
            if (Runtime.World.IsLocal(player.Handle))
            {
                Portrait.Place();
            }
        }

        /// <summary>Whether a piece of this player's HUD is moved on this machine, so the game's auto position stays off.</summary>
        internal bool AnyMoved()
        {
            for (var i = 0; i < pieces.Count; i++)
            {
                if ((pieces[i] is MovablePiece movable && movable.moved) || (pieces[i] is PortraitPiece portrait && portrait.moved))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Sets the HUD on this machine as the map left it, and starts setting again every second what the game puts back.</summary>
        internal void Held()
        {
            FramesSystem.HoldHud();
            Hold();
        }

        /// <summary>Sets again, on the player's machine, what the game shows or places again by itself.</summary>
        internal void Hold()
        {
            if (!Runtime.World.IsLocal(player.Handle))
            {
                return;
            }

            var world = FramesSystem.World;
            if (!visible)
            {
                // Hidden alone or moved alone it took clicks again later; both held (seen 11-13).
                world.ShowFrame(hud.CardBlocker, false);
                HudFrames.Off(world, hud.CardBlocker, true);
                blockerOff = true;
                var holder = false;
                for (var i = 0; i < ItemButtons.Count; i++)
                {
                    if (ItemButtons[i].visible && (ItemButtons[i].overHud || ItemButtons[i].Tied))
                    {
                        // With the HUD hidden the item buttons show only once their first holder is shown (seen 11-12). That did not draw them in 3.0.1.24371: the four levels from a button up read hidden, and showing each of them did (seen 12-13).
                        if (!holder)
                        {
                            holder = true;
                            world.ShowFrame(hud.ItemHolders[0], true);
                        }

                        ShowAbove(world, hud.ItemChains[i]);
                    }
                }

                // A piece tied to a map frame, as the item buttons are, shows over the hidden HUD unless the map hid it, so a frame it was moved to is not left empty.
                for (var i = 0; i < pieces.Count; i++)
                {
                    if (pieces[i].visible && !pieces[i].overHud && pieces[i].Tied)
                    {
                        pieces[i].Show(true);
                    }
                }
            }

            for (var i = 0; i < glowsOff.Length; i++)
            {
                if (!Shows(HeroButtons[i]))
                {
                    HudFrames.Off(world, hud.Glows[i], false);
                    glowsOff[i] = true;
                }
                else if (glowsOff[i])
                {
                    glowsOff[i] = false;
                    world.ClearFramePoints(hud.Glows[i]);
                    world.PlaceFrame(hud.Glows[i], (int)FramePoint.Center, hud.HeroButtons[i], (int)FramePoint.Center, 0.0f, 0.0f);
                }
            }

            for (var i = 0; i < pieces.Count; i++)
            {
                pieces[i].Hold(this);
            }
        }

        /// <summary>Shows an item button and each frame above it that the game reads as hidden, up to the first it reads as shown: with the HUD hidden an item button reads hidden four levels up, and draws once each is shown (seen 12-13, classic and Reforged).</summary>
        private static void ShowAbove(IFramesWorld world, framehandle[] chain)
        {
            var hidden = 0;
            while (hidden < chain.Length && !world.FrameShown(chain[hidden]))
            {
                hidden++;
            }

            for (var i = 0; i < hidden; i++)
            {
                world.ShowFrame(chain[i], true);
            }
        }

        /// <summary>Hides or shows the whole HUD on this machine, as set.</summary>
        private void Apply()
        {
            var world = FramesSystem.World;
            world.HideHud(!visible);

            // Hidden, the console's backdrop still takes the clicks where the console was; shrunk, it lets them through (seen 11-05).
            world.SizeFrame(hud.ConsoleBackdrop, visible ? 0.8f : 0.0f, visible ? 0.13f : 0.0001f);
            if (!visible)
            {
                return;
            }

            if (blockerOff)
            {
                blockerOff = false;
                world.ShowFrame(hud.CardBlocker, true);
            }

            for (var i = 0; i < pieces.Count; i++)
            {
                if (!pieces[i].visible)
                {
                    pieces[i].Show(false);
                }
            }
        }

        private T Keep<T>(T piece)
            where T : GamePiece
        {
            pieces.Add(piece);
            return piece;
        }

        private IReadOnlyList<GamePiece> Plain(framehandle[] frames)
        {
            var list = new List<GamePiece>();
            for (var i = 0; i < frames.Length; i++)
            {
                list.Add(Keep(new GamePiece(player, new[] { frames[i] })));
            }

            return list;
        }

        private IReadOnlyList<MovablePiece> Movable(framehandle[] frames, framehandle[] holders, bool hiddenByScale)
        {
            var list = new List<MovablePiece>();
            for (var i = 0; i < frames.Length; i++)
            {
                // A command button's place is the card's, four to a row from the top left; an item button's the inventory's, two to a row.
                // The sizes and steps are read from the game's FDFs (UI\FrameDef\UI\CommandBar.fdf: CommandButtonTemplate 0.039, CommandButton_N at
                // 0.0434 across and 0.044 down; InventoryBar.fdf: InventoryButtonTemplate 0.03125, InventoryButton_N at 0.04 across, rows 0.0382
                // and 0.0381 down). The two bars are placed by the engine (SetAllPoints), so the first button's corner is measured (see MovablePiece): against a difference picture of a reset HUD and the game's own,
                // 1900x1013 in both graphics modes and 1280x720 (12-14), within a pixel; the command buttons' x is 0.9 px left of the first reading (0.6180), the item buttons' 1 px left and 0.5 px down.
                var x = hiddenByScale ? 0.61745f + (i % 4) * 0.0434f : 0.5164f + (i % 2) * 0.04f;
                var y = hiddenByScale ? 0.0942f - (i / 4) * 0.044f : 0.0808f - (i / 2) * 0.0382f;
                list.Add(Keep(new MovablePiece(player, frames[i], hiddenByScale, false, holders[i], false, 0.0f, 0.0f, x, y, hiddenByScale ? 0.039f : 0.03125f)));
            }

            return list;
        }
    }
}
