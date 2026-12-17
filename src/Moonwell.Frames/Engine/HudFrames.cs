using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    /// <summary>The game's HUD frames, looked up on every machine when the package starts, at the game's first instant (the register step, not main), as a frame's first lookup gives it a handle id (a claim). Most are already there at main and are the same at the game's start (seen 11-05), but the chat box is not made until the first instant (seen 12-03), so the lookup waits for it; after a saved game loads they are looked up again.</summary>
    internal sealed class HudFrames
    {
        internal readonly framehandle ConsoleBackdrop;

        internal readonly framehandle Minimap;

        internal readonly framehandle Portrait;

        internal readonly framehandle HeroBar;

        /// <summary>ORIGIN_FRAME_CHAT_MSG, the game's chat messages; only shown and hidden, as moving it crashes the game (seen 11-05).</summary>
        internal readonly framehandle ChatMessages;

        /// <summary>The game's chat box: the game UI's child 12 (the chat bar, 0.4 by 0.03, two children, hidden unless open) and its child 1 (four children), the frame the game's edit box events come on (seen 12-03, 3.0.1.24371, Classic and Reforged graphics). The game names none and has none at load: it is found at the game's first instant by its place, and null when the game UI has a different shape. BlzFrameGetText on it and below it reads nothing.</summary>
        internal readonly framehandle? ChatBox;

        internal readonly framehandle[] TopBar;

        internal readonly framehandle[] MinimapButtons;

        internal readonly framehandle[] HeroButtons;

        internal readonly framehandle[] CommandButtons;

        internal readonly framehandle[] ItemButtons;

        /// <summary>Each item button and the frames above it, up to eight levels or to the top: with the HUD hidden the first four read hidden and the button draws only when each is shown (seen 12-13, 3.0.1.24371). Looked up here on every machine, as a frame's parent is a handle claim.</summary>
        internal readonly framehandle[][] ItemChains;

        /// <summary>The SIMPLEBUTTONs the command buttons sit in, CommandButton_0 to _11: moving a button leaves its one behind, taking clicks (seen 11-13).</summary>
        internal readonly framehandle[] CommandHolders;

        /// <summary>The SIMPLEBUTTONs the item buttons sit in, InventoryButton_0 to _5; with the HUD hidden the item buttons show only once the first is shown (seen 11-12).</summary>
        internal readonly framehandle[] ItemHolders;

        /// <summary>The command and item buttons and the frames that hold them, whose children come at a different time on each machine and use up a handle id each when asked for (seen 12-17).</summary>
        internal HashSet<framehandle> ButtonFrames()
        {
            var frames = new HashSet<framehandle>();
            frames.UnionWith(CommandButtons);
            frames.UnionWith(ItemButtons);
            frames.UnionWith(CommandHolders);
            frames.UnionWith(ItemHolders);
            return frames;
        }

        /// <summary>ConsoleUI's child 5, which takes clicks at the command card's place with the HUD hidden (seen 11-13).</summary>
        internal readonly framehandle CardBlocker;

        /// <summary>The hero buttons' glows for unspent skill points, which stay with the HUD hidden (seen 11-12).</summary>
        internal readonly framehandle[] Glows;

        /// <summary>The selection panel: a group's icons, or one unit's details; the parent of SimpleInfoPanelUnitDetail.</summary>
        internal readonly framehandle SelectionPanel;

        /// <summary>SimpleInfoPanelUnitDetail, which SimpleNameValue sits in.</summary>
        internal readonly framehandle UnitDetail;

        /// <summary>SimpleInfoPanelUnitDetail's children: the damage, armour and stat boxes (seen 11-13).</summary>
        internal readonly framehandle[] UnitDetailParts;

        /// <summary>SimpleNameValue, a String: the game crashes on most natives given it (seen 11-13); its points and size are safe, and the unit's class line is tied to it.</summary>
        internal readonly framehandle UnitName;

        /// <summary>SimpleInfoPanelBuildingDetail, the selection panel's child 1, found at create context 1 from the game's start: a building's queue or research, with its name, "Training" line and bar (seen 11-13).</summary>
        internal readonly framehandle BuildingDetail;

        /// <summary>SimpleBuildingNameValue, a String in the building panel, "Anchor TOP" in its .fdf as SimpleNameValue is in the unit panel; looked up only, never touched but by its points.</summary>
        internal readonly framehandle BuildingName;

        /// <summary>InventoryText, a TEXT frame, not a String: it takes an alpha (seen 11-13).</summary>
        internal readonly framehandle InventoryText;

        /// <summary>SimpleInventoryCover, the SIMPLEFRAME whose texture covers the slots of a unit with no inventory; its texture, InventoryCoverTexture, is never looked up, as the game crashes reading it (seen 11-13).</summary>
        internal readonly framehandle InventoryCover;

        /// <summary>The top bar's four buttons, UpperButtonBarMenuButton, AlliesButton, QuestsButton and ChatButton (the Log): clicked by GameUi's Open methods on one machine, as a click on them opens their dialog even while they are hidden (seen 11-20 for the menu).</summary>
        internal readonly framehandle MenuButton, AlliesButton, QuestsButton, LogButton;

        /// <summary>The names of the F10 menu's buttons in the game's EscMenuMainPanel.fdf, in the order GameMenu has them; each draws its label in a child named as it is with "Text" after.</summary>
        internal static readonly string[] MenuNames = { "PauseButton", "SaveGameButton", "LoadGameButton", "OptionsButton", "HelpButton", "TipsButton", "EndGameButton", "ReturnButton", "RestartButton", "QuitButton", "ExitButton", "PreviousButton", "ConfirmQuitQuitButton", "ConfirmQuitCancelButton" };

        /// <summary>The quit confirmation's title and message, TEXT frames of ConfirmQuitPanel in EscMenuMainPanel.fdf; null where the game has none. The names are the file's as remembered, not yet seen in the game.</summary>
        internal readonly framehandle? ConfirmTitle, ConfirmMessage;

        /// <summary>The F10 menu's buttons by MenuNames, and the frames that draw their labels. A frame the game lacks is null.</summary>
        internal readonly framehandle?[] MenuButtons, MenuLabels;

        /// <summary>Looks them up: the minimap by its name, as its origin frame is nil (seen 11-05), the rest by the game's ORIGIN_FRAME_ numbers or by name.</summary>
        internal HudFrames(IFramesWorld world)
        {
            ConsoleBackdrop = world.GameFrame("ConsoleUIBackdrop")!;
            Minimap = world.GameFrame("MiniMapFrame")!;
            TopBar = new[] { world.GameFrame("ResourceBarFrame")!, world.GameFrame("UpperButtonBarFrame")! };
            Portrait = world.OriginFrame(16, 0)!;
            HeroBar = world.OriginFrame(2, 0)!;
            MinimapButtons = Origins(world, 9, 5);
            HeroButtons = Origins(world, 3, 7);
            CommandButtons = Origins(world, 1, 12);
            ItemButtons = Origins(world, 7, 6);
            ItemChains = new framehandle[ItemButtons.Length][];
            for (var i = 0; i < ItemChains.Length; i++)
            {
                var chain = new List<framehandle>();
                var at = ItemButtons[i];
                for (var depth = 0; depth < 8 && at != null; depth++)
                {
                    chain.Add(at);
                    at = world.ParentOf(at);
                }

                ItemChains[i] = chain.ToArray();
            }

            CommandHolders = Named(world, "CommandButton_", 12);
            ItemHolders = Named(world, "InventoryButton_", 6);
            CardBlocker = world.ChildAt(world.GameFrame("ConsoleUI")!, 5);
            Glows = Origins(world, 6, 7);
            UnitDetail = world.GameFrame("SimpleInfoPanelUnitDetail")!;
            SelectionPanel = world.ParentOf(UnitDetail);
            UnitDetailParts = new framehandle[world.ChildCount(UnitDetail)];
            for (var i = 0; i < UnitDetailParts.Length; i++)
            {
                UnitDetailParts[i] = world.ChildAt(UnitDetail, i);
            }

            UnitName = world.GameFrame("SimpleNameValue")!;
            BuildingDetail = world.GameFrame("SimpleInfoPanelBuildingDetail", 1)!;
            BuildingName = world.GameFrame("SimpleBuildingNameValue", 1)!;
            InventoryText = world.GameFrame("InventoryText")!;
            InventoryCover = world.GameFrame("SimpleInventoryCover")!;
            MenuButton = world.GameFrame("UpperButtonBarMenuButton")!;
            AlliesButton = world.GameFrame("UpperButtonBarAlliesButton")!;
            QuestsButton = world.GameFrame("UpperButtonBarQuestsButton")!;
            LogButton = world.GameFrame("UpperButtonBarChatButton")!;
            MenuButtons = new framehandle?[MenuNames.Length];
            MenuLabels = new framehandle?[MenuNames.Length];
            for (var i = 0; i < MenuNames.Length; i++)
            {
                MenuButtons[i] = world.GameFrame(MenuNames[i]);
                MenuLabels[i] = world.GameFrame(MenuNames[i] + "Text");
            }

            ConfirmTitle = world.GameFrame("ConfirmQuitTitleText");
            ConfirmMessage = world.GameFrame("ConfirmQuitMessageText");
            ChatMessages = world.OriginFrame(13, 0)!;
            ChatBox = FindChatBox(world, world.OriginFrame(0, 0));
        }

        /// <summary>
        /// The chat box by its place in the game UI, checked by the shape seen: at least 13 children, the 13th with two and its
        /// second with four. Anything else gives null, so a game with another layout has no chat box here and nothing breaks.
        /// shortcut: the place is the game's 3.0.1.24371 and the shape only a guard; revisit when the game updates (a probe lists
        /// the bar's children).
        /// </summary>
        private static framehandle? FindChatBox(IFramesWorld world, framehandle? root)
        {
            if (root == null || world.ChildCount(root) < 13)
            {
                return null;
            }

            var bar = world.ChildAt(root, 12);
            if (world.ChildCount(bar) != 2)
            {
                return null;
            }

            var box = world.ChildAt(bar, 1);
            return world.ChildCount(box) == 4 ? box : null;
        }

        /// <summary>Puts a frame far above the screen, where the map that found these put them, on this machine, at no size when sized; the way that frees a game frame's clicks and holds where hiding does not (seen 11-12 and 13). A String is never sized here.</summary>
        internal static void Off(IFramesWorld world, framehandle frame, bool sized)
        {
            world.ClearFramePoints(frame);
            world.PinFrame(frame, (int)FramePoint.Center, 0.4f, 3.0f);
            if (sized)
            {
                world.SizeFrame(frame, 0.0001f, 0.0001f);
            }
        }

        private static framehandle[] Origins(IFramesWorld world, int kind, int count)
        {
            var found = new framehandle[count];
            for (var i = 0; i < count; i++)
            {
                found[i] = world.OriginFrame(kind, i)!;
            }

            return found;
        }

        private static framehandle[] Named(IFramesWorld world, string name, int count)
        {
            var found = new framehandle[count];
            for (var i = 0; i < count; i++)
            {
                found[i] = world.GameFrame(name + i)!;
            }

            return found;
        }
    }
}
