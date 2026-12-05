namespace Moonwell
{
    /// <summary>
    /// One button of the command card, as the map class's <c>Commands</c> sets it: the name the button shows, the description
    /// under it, its hotkey, its place on the card and its art. A setting left null keeps the game's.
    /// </summary>
    public sealed class CommandButton
    {
        /// <summary>The button's name, as its tooltip's first line shows it (<c>"Set Rally Point"</c>).</summary>
        public string? Tip { get; set; }

        /// <summary>The description in the tooltip under the name; the game's line break is <c>|n</c>.</summary>
        public string? Ubertip { get; set; }

        /// <summary>The button's hotkey: a letter (<c>"Y"</c>), or the key's code as the game's file writes it (<c>"27"</c> is Escape).</summary>
        public string? Hotkey { get; set; }

        /// <summary>
        /// The button's column on the command card, 0 to 3 from the left (the first number of the game's <c>Buttonpos=x,y</c>). Set
        /// <see cref="Row"/> with it; the build stops when only one of them is set. Buttons that share a place move to the next free one.
        /// </summary>
        public int? Column { get; set; }

        /// <summary>The button's row on the command card, 0 to 2 from the top (the second number of <c>Buttonpos=x,y</c>). Set <see cref="Column"/> with it.</summary>
        public int? Row { get; set; }

        /// <summary>
        /// The button's picture, the path of a texture (<c>"ReplaceableTextures\CommandButtons\BTNHoldPosition.blp"</c>). The game draws
        /// each command button from a picture it names once, so a button that shares its picture with others changes them too: the four
        /// cancel buttons share one. Seen on Move and Cancel; on the build buttons (Build, BuildHuman) it does nothing in the game (seen 12-05,
        /// Orc HUD), and the build warns when one is set. A wrong path shows a green square.
        /// </summary>
        public string? Art { get; set; }
    }

    /// <summary>
    /// The command card's own buttons, the map class's <c>Commands</c>: one <see cref="CommandButton"/> for each button of the game's
    /// <c>Units\CommandStrings.txt</c>, null for one that keeps the game's. The build writes the texts into the map's copy of that
    /// file, the places into its copy of <c>Units\CommandFunc.txt</c> and the art into the map's <c>war3mapSkin.txt</c>; nothing of
    /// them runs in the game.
    /// </summary>
    public sealed class CommandButtons
    {
        /// <summary>The Move button (<c>CmdMove</c>).</summary>
        public CommandButton? Move { get; set; }

        /// <summary>The Attack button (<c>CmdAttack</c>).</summary>
        public CommandButton? Attack { get; set; }

        /// <summary>The Attack Ground button (<c>CmdAttackGround</c>).</summary>
        public CommandButton? AttackGround { get; set; }

        /// <summary>The Stop button (<c>CmdStop</c>).</summary>
        public CommandButton? Stop { get; set; }

        /// <summary>The Hold Position button (<c>CmdHoldPos</c>).</summary>
        public CommandButton? HoldPosition { get; set; }

        /// <summary>The Patrol button (<c>CmdPatrol</c>).</summary>
        public CommandButton? Patrol { get; set; }

        /// <summary>The Set Rally Point button (<c>CmdRally</c>).</summary>
        public CommandButton? Rally { get; set; }

        /// <summary>The button that opens a hero's ability menu (<c>CmdSelectSkill</c>, "Hero Abilities").</summary>
        public CommandButton? SelectSkill { get; set; }

        /// <summary>The shop's button (<c>CmdPurchase</c>, "Sell Items").</summary>
        public CommandButton? Purchase { get; set; }

        /// <summary>The button that cancels an order not yet given (<c>CmdCancel</c>).</summary>
        public CommandButton? Cancel { get; set; }

        /// <summary>The button that cancels a building's construction (<c>CmdCancelBuild</c>).</summary>
        public CommandButton? CancelBuild { get; set; }

        /// <summary>The button that cancels training a unit (<c>CmdCancelTrain</c>).</summary>
        public CommandButton? CancelTrain { get; set; }

        /// <summary>The button that cancels reviving a hero (<c>CmdCancelRevive</c>).</summary>
        public CommandButton? CancelRevive { get; set; }

        /// <summary>The Build Structure button (<c>CmdBuild</c>).</summary>
        public CommandButton? Build { get; set; }

        /// <summary>The Human worker's Build Structure button (<c>CmdBuildHuman</c>).</summary>
        public CommandButton? BuildHuman { get; set; }

        /// <summary>The Orc worker's Build Structure button (<c>CmdBuildOrc</c>).</summary>
        public CommandButton? BuildOrc { get; set; }

        /// <summary>The Night Elf worker's Build Structure button (<c>CmdBuildNightElf</c>).</summary>
        public CommandButton? BuildNightElf { get; set; }

        /// <summary>The Undead worker's Build Structure button (<c>CmdBuildUndead</c>).</summary>
        public CommandButton? BuildUndead { get; set; }

        /// <summary>The Naga worker's Build Structure button (<c>CmdBuildNaga</c>).</summary>
        public CommandButton? BuildNaga { get; set; }
    }
}
