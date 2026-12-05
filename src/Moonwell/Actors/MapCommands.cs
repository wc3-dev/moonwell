namespace Moonwell
{
    /// <summary>
    /// The texts of one button of the command card, as the map class's <c>Commands</c> sets them: the name the button shows, the
    /// description under it, and its hotkey. A text left null keeps the game's.
    /// </summary>
    public sealed class CommandText
    {
        /// <summary>The button's name, as its tooltip's first line shows it (<c>"Set Rally Point"</c>).</summary>
        public string? Tip { get; set; }

        /// <summary>The description in the tooltip under the name; the game's line break is <c>|n</c>.</summary>
        public string? Ubertip { get; set; }

        /// <summary>The button's hotkey: a letter (<c>"Y"</c>), or the key's code as the game's file writes it (<c>"27"</c> is Escape).</summary>
        public string? Hotkey { get; set; }
    }

    /// <summary>
    /// The texts of the command card's own buttons, the map class's <c>Commands</c>: one <see cref="CommandText"/> for each button
    /// of the game's <c>Units\CommandStrings.txt</c>, null for one that keeps the game's. The build writes them into the map's copy
    /// of that file; nothing of them runs in the game. Only the texts are set: the buttons' art and places stay the game's.
    /// </summary>
    public sealed class CommandTexts
    {
        /// <summary>The Move button (<c>CmdMove</c>).</summary>
        public CommandText? Move { get; set; }

        /// <summary>The Attack button (<c>CmdAttack</c>).</summary>
        public CommandText? Attack { get; set; }

        /// <summary>The Attack Ground button (<c>CmdAttackGround</c>).</summary>
        public CommandText? AttackGround { get; set; }

        /// <summary>The Stop button (<c>CmdStop</c>).</summary>
        public CommandText? Stop { get; set; }

        /// <summary>The Hold Position button (<c>CmdHoldPos</c>).</summary>
        public CommandText? HoldPosition { get; set; }

        /// <summary>The Patrol button (<c>CmdPatrol</c>).</summary>
        public CommandText? Patrol { get; set; }

        /// <summary>The Set Rally Point button (<c>CmdRally</c>).</summary>
        public CommandText? Rally { get; set; }

        /// <summary>The button that opens a hero's ability menu (<c>CmdSelectSkill</c>, "Hero Abilities").</summary>
        public CommandText? SelectSkill { get; set; }

        /// <summary>The shop's button (<c>CmdPurchase</c>, "Sell Items").</summary>
        public CommandText? Purchase { get; set; }

        /// <summary>The button that cancels an order not yet given (<c>CmdCancel</c>).</summary>
        public CommandText? Cancel { get; set; }

        /// <summary>The button that cancels a building's construction (<c>CmdCancelBuild</c>).</summary>
        public CommandText? CancelBuild { get; set; }

        /// <summary>The button that cancels training a unit (<c>CmdCancelTrain</c>).</summary>
        public CommandText? CancelTrain { get; set; }

        /// <summary>The button that cancels reviving a hero (<c>CmdCancelRevive</c>).</summary>
        public CommandText? CancelRevive { get; set; }

        /// <summary>The Build Structure button (<c>CmdBuild</c>).</summary>
        public CommandText? Build { get; set; }

        /// <summary>The Human worker's Build Structure button (<c>CmdBuildHuman</c>).</summary>
        public CommandText? BuildHuman { get; set; }

        /// <summary>The Orc worker's Build Structure button (<c>CmdBuildOrc</c>).</summary>
        public CommandText? BuildOrc { get; set; }

        /// <summary>The Night Elf worker's Build Structure button (<c>CmdBuildNightElf</c>).</summary>
        public CommandText? BuildNightElf { get; set; }

        /// <summary>The Undead worker's Build Structure button (<c>CmdBuildUndead</c>).</summary>
        public CommandText? BuildUndead { get; set; }

        /// <summary>The Naga worker's Build Structure button (<c>CmdBuildNaga</c>).</summary>
        public CommandText? BuildNaga { get; set; }
    }
}
