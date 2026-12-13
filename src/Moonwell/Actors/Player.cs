using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>A player slot of the map: an actor that holds the components of one player, with one object per slot.</summary>
    public sealed class Player : Actor
    {
        /// <summary>The number of player slots, the game's bj_MAX_PLAYER_SLOTS.</summary>
        public const int MaxSlots = 28;

        /// <summary>The number of slots a person or a computer can play in, the game's bj_MAX_PLAYERS.</summary>
        public const int PlayableSlots = 24;

        /// <summary>No limit: what MaxAllowed reads for a unit class without one, and what SetMaxAllowed takes to lift one.</summary>
        public const int NoLimit = int.MaxValue;

        /// <summary>The player object of each slot, made when the slot is first asked for; null until then. The array is made on first use, so that the class has no static initializer (see Unit.UnitHooks).</summary>
        [InStep("a player object made first inside Local.For has nothing of the map's yet: components and reactions are added outside a block, which makes it on every machine, so where Existing finds it on one machine only its reactions run none")]
        private static Player?[]? bySlot;

        /// <summary>Makes the object of a slot, with the game's player for it.</summary>
        private Player(int slot, player handle)
        {
            Slot = slot;
            Handle = handle;
            StartName = Runtime.World.NameOf(handle);
        }

        /// <summary>The units the game's events say the player has selected, in the order selected, and each one's owner then; a unit the game dropped with no event stays until a read or an event outside Local.For finds it gone.</summary>
        private readonly List<Unit> selection = new List<Unit>();

        /// <summary>The owner of each unit in selection when it was selected, in the same order.</summary>
        private readonly List<Player> selectedOwners = new List<Player>();

        /// <summary>The selection OnSelectionChanged last ran with, in order.</summary>
        private readonly List<Unit> reportedSelection = new List<Unit>();

        /// <summary>The player's name when the player object was made, at the start, which a save is tied to, as the map may rename the player.</summary>
        internal string StartName { get; }

        /// <summary>The slot of the player.</summary>
        [LocalSafe]
        public int Slot { get; }

        /// <summary>The game's player in this slot.</summary>
        [LocalSafe]
        public player Handle { get; }

        /// <summary>The player object of a slot; made on first ask.</summary>
        [LocalSafe]
        public static Player Get(int slot)
        {
            if (bySlot == null)
            {
                bySlot = new Player?[MaxSlots];
            }

            var existing = bySlot[slot];
            if (existing != null)
            {
                return existing;
            }

            var made = new Player(slot, Runtime.World.PlayerAt(slot));
            bySlot[slot] = made;
            return made;
        }

        /// <summary>The x of the player's start location.</summary>
        [LocalSafe]
        public float StartX => Runtime.World.StartXOf(Handle);

        /// <summary>The y of the player's start location.</summary>
        [LocalSafe]
        public float StartY => Runtime.World.StartYOf(Handle);

        /// <summary>The player in slot 0, the lobby's Player 1. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player One => Get(0);

        /// <summary>The player in slot 1, the lobby's Player 2. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Two => Get(1);

        /// <summary>The player in slot 2, the lobby's Player 3. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Three => Get(2);

        /// <summary>The player in slot 3, the lobby's Player 4. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Four => Get(3);

        /// <summary>The player in slot 4, the lobby's Player 5. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Five => Get(4);

        /// <summary>The player in slot 5, the lobby's Player 6. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Six => Get(5);

        /// <summary>The player in slot 6, the lobby's Player 7. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Seven => Get(6);

        /// <summary>The player in slot 7, the lobby's Player 8. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Eight => Get(7);

        /// <summary>The player in slot 8, the lobby's Player 9. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Nine => Get(8);

        /// <summary>The player in slot 9, the lobby's Player 10. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Ten => Get(9);

        /// <summary>The player in slot 10, the lobby's Player 11. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Eleven => Get(10);

        /// <summary>The player in slot 11, the lobby's Player 12. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Twelve => Get(11);

        /// <summary>The player in slot 12, the lobby's Player 13. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Thirteen => Get(12);

        /// <summary>The player in slot 13, the lobby's Player 14. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Fourteen => Get(13);

        /// <summary>The player in slot 14, the lobby's Player 15. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Fifteen => Get(14);

        /// <summary>The player in slot 15, the lobby's Player 16. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Sixteen => Get(15);

        /// <summary>The player in slot 16, the lobby's Player 17. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Seventeen => Get(16);

        /// <summary>The player in slot 17, the lobby's Player 18. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Eighteen => Get(17);

        /// <summary>The player in slot 18, the lobby's Player 19. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Nineteen => Get(18);

        /// <summary>The player in slot 19, the lobby's Player 20. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player Twenty => Get(19);

        /// <summary>The player in slot 20, the lobby's Player 21. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyOne => Get(20);

        /// <summary>The player in slot 21, the lobby's Player 22. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyTwo => Get(21);

        /// <summary>The player in slot 22, the lobby's Player 23. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyThree => Get(22);

        /// <summary>The player in slot 23, the lobby's Player 24. A slot is not a colour: a map can recolour players.</summary>
        [LocalSafe]
        public static Player TwentyFour => Get(23);

        /// <summary>The player in the game with this colour, the first in slot order; null when nobody in the game has it.</summary>
        [LocalSafe]
        public static Player? ByColor(PlayerColor color)
        {
            var playing = Playing;
            for (var i = 0; i < playing.Count; i++)
            {
                if (playing[i].Color == color)
                {
                    return playing[i];
                }
            }

            return null;
        }

        /// <summary>The player in the game coloured red, the lobby's red; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Red => ByColor(PlayerColor.Red);

        /// <summary>The player in the game coloured blue, the lobby's blue; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Blue => ByColor(PlayerColor.Blue);

        /// <summary>The player in the game coloured cyan, the lobby's teal; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Cyan => ByColor(PlayerColor.Cyan);

        /// <summary>The player in the game coloured purple, the lobby's purple; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Purple => ByColor(PlayerColor.Purple);

        /// <summary>The player in the game coloured yellow, the lobby's yellow; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Yellow => ByColor(PlayerColor.Yellow);

        /// <summary>The player in the game coloured orange, the lobby's orange; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Orange => ByColor(PlayerColor.Orange);

        /// <summary>The player in the game coloured green, the lobby's green; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Green => ByColor(PlayerColor.Green);

        /// <summary>The player in the game coloured pink, the lobby's pink; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Pink => ByColor(PlayerColor.Pink);

        /// <summary>The player in the game coloured light gray, the lobby's gray; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? LightGray => ByColor(PlayerColor.LightGray);

        /// <summary>The player in the game coloured light blue, the lobby's light blue; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? LightBlue => ByColor(PlayerColor.LightBlue);

        /// <summary>The player in the game coloured aqua, the lobby's dark green; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Aqua => ByColor(PlayerColor.Aqua);

        /// <summary>The player in the game coloured brown, the lobby's brown; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Brown => ByColor(PlayerColor.Brown);

        /// <summary>The player in the game coloured maroon, the lobby's maroon; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Maroon => ByColor(PlayerColor.Maroon);

        /// <summary>The player in the game coloured navy, the lobby's navy; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Navy => ByColor(PlayerColor.Navy);

        /// <summary>The player in the game coloured turquoise, the lobby's turquoise; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Turquoise => ByColor(PlayerColor.Turquoise);

        /// <summary>The player in the game coloured violet, the lobby's violet; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Violet => ByColor(PlayerColor.Violet);

        /// <summary>The player in the game coloured wheat, the lobby's wheat; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Wheat => ByColor(PlayerColor.Wheat);

        /// <summary>The player in the game coloured peach, the lobby's peach; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Peach => ByColor(PlayerColor.Peach);

        /// <summary>The player in the game coloured mint, the lobby's mint; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Mint => ByColor(PlayerColor.Mint);

        /// <summary>The player in the game coloured lavender, the lobby's lavender; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Lavender => ByColor(PlayerColor.Lavender);

        /// <summary>The player in the game coloured coal, the lobby's coal; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Coal => ByColor(PlayerColor.Coal);

        /// <summary>The player in the game coloured snow, the lobby's snow; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Snow => ByColor(PlayerColor.Snow);

        /// <summary>The player in the game coloured emerald, the lobby's emerald; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Emerald => ByColor(PlayerColor.Emerald);

        /// <summary>The player in the game coloured peanut, the lobby's peanut; null when nobody in the game is.</summary>
        [LocalSafe]
        public static Player? Peanut => ByColor(PlayerColor.Peanut);

        /// <summary>The neutral hostile player, which owns creeps.</summary>
        [LocalSafe]
        public static Player NeutralAggressive => Get(Runtime.World.NeutralAggressiveSlot());

        /// <summary>The neutral victim player.</summary>
        [LocalSafe]
        public static Player NeutralVictim => Get(Runtime.World.NeutralVictimSlot());

        /// <summary>The neutral extra player.</summary>
        [LocalSafe]
        public static Player NeutralExtra => Get(Runtime.World.NeutralExtraSlot());

        /// <summary>The neutral passive player, which owns critters and shops.</summary>
        [LocalSafe]
        public static Player NeutralPassive => Get(Runtime.World.NeutralPassiveSlot());

        /// <summary>The player object of a game player; null for null.</summary>
        [LocalSafe]
        public static Player? Of(player? handle)
        {
            if (handle == null)
            {
                return null;
            }

            return Get(Runtime.World.SlotOf(handle));
        }

        /// <summary>The player object of a slot when one has been made; null otherwise.</summary>
        internal static Player? Existing(int slot)
        {
            if (slot < 0 || slot >= MaxSlots || bySlot == null)
            {
                return null;
            }

            return bySlot[slot];
        }

        /// <summary>The gold the player has.</summary>
        [LocalSafe]
        public int Gold
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.Gold); }
            set { Spending.Set(this, true, value); }
        }

        /// <summary>The lumber the player has.</summary>
        [LocalSafe]
        public int Lumber
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.Lumber); }
            set { Spending.Set(this, false, value); }
        }

        /// <summary>The food the player's units use.</summary>
        [LocalSafe]
        public int FoodUsed
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.FoodUsed); }
            set { Runtime.World.SetState(Handle, PlayerState.FoodUsed, value); }
        }

        /// <summary>The food the player's buildings give.</summary>
        [LocalSafe]
        public int FoodCap
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.FoodCap); }
            set { Runtime.World.SetState(Handle, PlayerState.FoodCap, value); }
        }

        /// <summary>The most food the player can have, whatever its buildings give.</summary>
        [LocalSafe]
        public int FoodCapCeiling
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.FoodCapCeiling); }
            set { Runtime.World.SetState(Handle, PlayerState.FoodCapCeiling, value); }
        }

        /// <summary>The gold the player has gathered in the game.</summary>
        [LocalSafe]
        public int GoldGathered
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.GoldGathered); }
            set
            {
                Spending.SetGathered(Slot, true, value);
                Runtime.World.SetState(Handle, PlayerState.GoldGathered, value);
            }
        }

        /// <summary>The lumber the player has gathered in the game.</summary>
        [LocalSafe]
        public int LumberGathered
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.LumberGathered); }
            set
            {
                Spending.SetGathered(Slot, false, value);
                Runtime.World.SetState(Handle, PlayerState.LumberGathered, value);
            }
        }

        /// <summary>The gold the player spent in the game, refunds taken off: every fall of its gold but those Gold made. Within the instant of a refund it may not be taken off yet. Only a map whose code names it or LumberSpent watches for it.</summary>
        [LocalSafe]
        public int GoldSpent
        {
            get { return Spending.Of(Slot, true); }
        }

        /// <summary>The lumber the player spent in the game, refunds taken off: every fall of its lumber but those Lumber made. Within the instant of a refund it may not be taken off yet. Only a map whose code names it or GoldSpent watches for it.</summary>
        [LocalSafe]
        public int LumberSpent
        {
            get { return Spending.Of(Slot, false); }
        }

        /// <summary>The percent of gathered gold the player loses to upkeep.</summary>
        [LocalSafe]
        public int GoldUpkeepRate
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.GoldUpkeepRate); }
            set { Runtime.World.SetState(Handle, PlayerState.GoldUpkeepRate, value); }
        }

        /// <summary>The percent of gathered lumber the player loses to upkeep.</summary>
        [LocalSafe]
        public int LumberUpkeepRate
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.LumberUpkeepRate); }
            set { Runtime.World.SetState(Handle, PlayerState.LumberUpkeepRate, value); }
        }

        /// <summary>The free heroes the player may still take (PLAYER_STATE_RESOURCE_HERO_TOKENS), as a melee start gives one for the first hero of an altar.</summary>
        [LocalSafe]
        public int HeroTokens
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.HeroTokens); }
            set { Runtime.World.SetState(Handle, PlayerState.HeroTokens, value); }
        }

        /// <summary>
        /// Whether a unit of this player gives its killer the gold and lumber of its bounty (PLAYER_STATE_GIVES_BOUNTY), read from the
        /// game and set. A player slot's units gave 0 gold when killed in the game (their bounty 60; the experience came), where Neutral
        /// Aggressive's gave it (seen on 0.45.0): setting it true makes a slot's units give theirs; the answer for any other player
        /// is what the game reads, and a set is not checked in the game.
        /// </summary>
        [LocalSafe]
        public bool GivesBounty
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.GivesBounty) != 0; }
            set { Runtime.World.SetState(Handle, PlayerState.GivesBounty, value ? 1 : 0); }
        }

        /// <summary>The id of the tech that limits a player's heroes, 'HERO', which SetPlayerMaxHeroesAllowed sets.</summary>
        private const int HeroTech = 0x4845524F;

        /// <summary>How many heroes the player may have, as SetPlayerMaxHeroesAllowed sets it (the limit of the 'HERO' tech); NoLimit unless the map limits it. Setting it does not take away heroes the player has.</summary>
        [LocalSafe]
        public int MaxHeroes
        {
            get { return Runtime.World.TechMaxOf(Handle, HeroTech); }
            set { Runtime.World.SetTechMax(Handle, HeroTech, value); }
        }

        /// <summary>The player's living units, read from the game into a new list at each read (GroupEnumUnitsOfPlayer), in the game's order: hidden ones too (a unit inside a transport), dead ones and Moonwell's dummies and helper units left out. A unit Moonwell has not met yet is taken in by the read, so it is not for Local.For code.</summary>
        public List<Unit> Units
        {
            get
            {
                var handles = Runtime.World.UnitsOf(Handle);
                var found = new List<Unit>(handles.Count);
                for (var i = 0; i < handles.Count; i++)
                {
                    var handle = handles[i];
                    if (!Runtime.World.IsAlive(handle))
                    {
                        continue;
                    }

                    var unit = Unit.Of(handle);
                    if (unit != null && !unit.IsGone)
                    {
                        found.Add(unit);
                    }
                }

                return found;
            }
        }

        /// <summary>Whether the player sees a unit now, so that the player's units may target it (IsUnitVisible): neither fog, black mask nor invisibility hides it from the player. False for a unit the game has removed. In a simulation, true unless the case hides it.</summary>
        [LocalSafe]
        public bool Sees(Unit unit)
        {
            return !unit.IsGone && Runtime.World.Sees(Handle, unit.Handle);
        }

        /// <summary>Shows a line to the player, for the seconds, or for the game's own time without them; it changes nothing in the game.</summary>
        [LocalSafe]
        public void Print(string text, float seconds = -1.0f)
        {
            Runtime.World.PrintTo(Handle, text, seconds);
        }

        /// <summary>Shows the player a line in the chat as if the other player had sent it, with the sender's name and colour and the channel's tag (BlzDisplayChatMessage); it shows on this player's machine only, goes to no one else and no chat listener, and changes nothing in the game. The line is the text as given, with no name added.</summary>
        [LocalSafe]
        public void ShowChat(Player from, string line, ChatChannel channel = ChatChannel.All)
        {
            Runtime.World.ShowChatTo(Handle, from.Handle, (int)channel, line);
        }

        /// <summary>Shows the player a line like the game's errors ("Not enough gold."): the game's message text in the error's colour, one line above the game's own error line, with the error sound; it changes nothing in the game. It is also kept in the message log (F12). Not inside Local.For, as the sound is made on every machine.</summary>
        public void Error(string text)
        {
            Runtime.World.ErrorTo(Handle, text);
            Sound.Play("Sound\\Interface\\Error.wav", this);
        }

        /// <summary>Shows the player a hint as the game does, with its sound, for 12 seconds; it changes nothing in the game.</summary>
        [LocalSafe]
        public void Hint(string text)
        {
            if (Runtime.World.IsLocal(Handle))
            {
                Runtime.World.QuestNews(QuestNews.Hint, text);
            }
        }

        /// <summary>Shows the player a warning as the game does, with its sound, for 12 seconds; it changes nothing in the game.</summary>
        [LocalSafe]
        public void Warning(string text)
        {
            if (Runtime.World.IsLocal(Handle))
            {
                Runtime.World.QuestNews(QuestNews.Warning, text);
            }
        }

        /// <summary>Clears the lines shown on the player's screen; it changes nothing in the game.</summary>
        [LocalSafe]
        public void ClearMessages()
        {
            if (Runtime.World.IsLocal(Handle))
            {
                Runtime.World.ClearMessages();
            }
        }

        /// <summary>Pings the minimap for the player alone, in white unless a colour is given, for the seconds; it changes nothing in the game. PingStyle.Attack is the game's red warning ping, whatever the colour.</summary>
        [LocalSafe]
        public void Ping(float x, float y, float seconds = 3.0f, PingStyle style = PingStyle.Simple)
        {
            Ping(x, y, Moonwell.Color.White, seconds, style);
        }

        /// <summary>Pings the minimap for the player alone in a colour, as Ping does.</summary>
        [LocalSafe]
        public void Ping(float x, float y, Color color, float seconds = 3.0f, PingStyle style = PingStyle.Simple)
        {
            if (Runtime.World.IsLocal(Handle))
            {
                Game.Ping(x, y, color, seconds, style);
            }
        }

        /// <summary>Covers the player's screen alone with a colour, black unless given (its alpha <c>Color.A</c> sets the end opacity), over the seconds (0 is at once), as Game.FadeOut does for everyone; it changes nothing in the game. <c>yield return</c> waits for it. Seconds must be 0 or more.</summary>
        [LocalSafe]
        public Wait FadeOut(float seconds, Color? color = null)
        {
            Dev.Check(seconds >= 0.0f, "Player.FadeOut: seconds must be 0 or more");
            var target = color ?? Moonwell.Color.Black;
            ScreenFades.Begin(target, 0, target.A, seconds, Runtime.World.IsLocal(Handle));
            return Wait.Seconds(seconds);
        }

        /// <summary>Uncovers the player's screen alone over the seconds (0 is at once), from a colour, black unless given (its alpha <c>Color.A</c> sets the starting opacity), and then takes the cover away, as Game.FadeIn does for everyone. It makes a timer for the end on every machine, so call it where every machine runs, not inside Local.For. <c>yield return</c> waits for it. Seconds must be 0 or more.</summary>
        public Wait FadeIn(float seconds, Color? color = null)
        {
            Dev.Check(seconds >= 0.0f, "Player.FadeIn: seconds must be 0 or more");
            var source = color ?? Moonwell.Color.Black;
            var local = Runtime.World.IsLocal(Handle);
            var fade = ScreenFades.Begin(source, source.A, 0, seconds, local);
            Game.Instance.OwnAfter(seconds, () => ScreenFades.End(fade, local));
            return Wait.Seconds(seconds);
        }

        /// <summary>Pans the player's camera to a place at the game's own glide; it moves only that player's camera and changes nothing in the game. A read of the camera's target right after still gives the old place.</summary>
        [LocalSafe]
        public void PanCamera(float x, float y)
        {
            Runtime.World.PanCamera(Handle, x, y);
        }

        /// <summary>Pans the player's camera to a place over some seconds (0 is at once), as PanCamera does.</summary>
        [LocalSafe]
        public void PanCamera(float x, float y, float seconds)
        {
            Runtime.World.PanCameraTimed(Handle, x, y, seconds);
        }

        /// <summary>Lets the player see a circle of the map until the scope ends, or the vision's End, and returns the vision; allies who share the player's vision see it too. The ground stays explored after.</summary>
        public Vision Reveal(float x, float y, float radius, Scope scope)
        {
            return Vision.Circle(this, Vision.Visible, x, y, radius, false, scope);
        }

        /// <summary>Lets the player see a rect of the map, by its left, bottom, right and top edges, as Reveal of a circle does.</summary>
        public Vision Reveal(float left, float bottom, float right, float top, Scope scope)
        {
            return Vision.Rect(this, Vision.Visible, left, bottom, right, top, false, scope);
        }

        /// <summary>Lets the player see the whole map, as Reveal of a circle does.</summary>
        public Vision Reveal(Scope scope)
        {
            var world = Runtime.World.WorldBounds();
            return Reveal(world[0], world[1], world[2], world[3], scope);
        }

        /// <summary>Covers a circle of the map in fog for the player, or in the black mask when black is true, until the scope ends, or the vision's End, and returns the vision; with overUnits, also over what the player's units see there. The newest of the player's visions on a place wins over older ones, and one with overUnits over those without.</summary>
        public Vision Hide(float x, float y, float radius, Scope scope, bool black = false, bool overUnits = false)
        {
            return Vision.Circle(this, black ? Vision.Masked : Vision.Fogged, x, y, radius, overUnits, scope);
        }

        /// <summary>Covers a rect of the map, by its left, bottom, right and top edges, as Hide of a circle does.</summary>
        public Vision Hide(float left, float bottom, float right, float top, Scope scope, bool black = false, bool overUnits = false)
        {
            return Vision.Rect(this, black ? Vision.Masked : Vision.Fogged, left, bottom, right, top, overUnits, scope);
        }

        /// <summary>Covers the whole map, as Hide of a circle does.</summary>
        public Vision Hide(Scope scope, bool black = false, bool overUnits = false)
        {
            var world = Runtime.World.WorldBounds();
            return Hide(world[0], world[1], world[2], world[3], scope, black, overUnits);
        }

        /// <summary>Whether the slot is in the game: empty, playing, or left.</summary>
        [LocalSafe]
        public SlotState SlotState => (SlotState)Runtime.World.SlotStateOf(Handle);

        /// <summary>Who controls the slot: a person, a computer, or another kind.</summary>
        [LocalSafe]
        public Controller Controller => (Controller)Runtime.World.ControllerOf(Handle);

        /// <summary>
        /// Sets who controls the slot (SetPlayerController): a person, a computer, rescuable, neutral, creep or none. Only the
        /// controller changes: the slot's state, its units, its alliances and its name stay, and nothing tells the map. What the
        /// game does with a slot that was a person's, or one that is empty, is not checked in the game; seating a computer
        /// player is done by the map's slots and the build, not here.
        /// </summary>
        public void SetController(Controller controller)
        {
            Runtime.World.SetControllerOf(Handle, (int)controller);
        }

        /// <summary>
        /// Sets only the number of the player's team (SetPlayerTeam), where <c>Team</c> also moves the player's alliances to
        /// match the new team's. The game's call changes the number and no alliance and fires no alliance event (seen 11-06), so
        /// the player's allies and enemies stay as they were, and <c>Team</c> reads another team afterwards (one the map's slots
        /// do not name reads as no team). Use it for a game whose alliances the map sets itself.
        /// </summary>
        public void SetTeamNumber(int team)
        {
            Runtime.World.MoveToTeam(Handle, team);
        }

        /// <summary>The players in the game, people and computers, in slot order: a new list each time it is read.</summary>
        [LocalSafe]
        public static List<Player> Playing => InGame(false);

        /// <summary>The players in the game that a person controls, in slot order: a new list each time it is read.</summary>
        [LocalSafe]
        public static List<Player> Users => InGame(true);

        /// <summary>The level the player has of an upgrade class.</summary>
        [LocalSafe]
        public int LevelOf<T>() where T : Upgrade
        {
            return Runtime.World.UpgradeLevel(Handle, ObjectTypes.IdOf<T>());
        }

        /// <summary>Sets the level the player has of an upgrade class; each level gained runs the class's OnResearched, in order, inside this call (decision 213). Lowering runs nothing.</summary>
        public void SetLevel<T>(int level) where T : Upgrade
        {
            var id = ObjectTypes.IdOf<T>();
            var before = Runtime.World.UpgradeLevel(Handle, id);
            Runtime.World.Research(Handle, id, level);
            Researching.Gained(this, ObjectTypes.UpgradeOf(id), before, Runtime.World.UpgradeLevel(Handle, id));
        }

        /// <summary>Gives the player one more level of an upgrade class, running its OnResearched as SetLevel does; at the top level (MaxAllowed), or with the upgrade forbidden, it does nothing.</summary>
        public void AddLevel<T>() where T : Upgrade
        {
            var id = ObjectTypes.IdOf<T>();
            var level = Runtime.World.UpgradeLevel(Handle, id);
            if (level < Runtime.World.TechMaxOf(Handle, id))
            {
                SetLevel<T>(level + 1);
            }
        }

        /// <summary>How many units of a unit class the player may have, or the top level of an upgrade class it may research; NoLimit for a unit class without a limit.</summary>
        [LocalSafe]
        public int MaxAllowed<T>() where T : class
        {
            return Runtime.World.TechMaxOf(Handle, ObjectTypes.IdOf<T>());
        }

        /// <summary>Sets how many units of a unit class the player may have, or the top level of an upgrade class; 0 forbids it, and NoLimit lifts a unit limit.</summary>
        public void SetMaxAllowed<T>(int max) where T : class
        {
            Runtime.World.SetTechMax(Handle, ObjectTypes.IdOf<T>(), max);
        }

        /// <summary>How many units of a raw object id the player may have, or the top level of an upgrade id it may research, for an id known only from data; NoLimit for a unit id without a limit.</summary>
        [LocalSafe]
        public int MaxAllowed(int typeId)
        {
            return Runtime.World.TechMaxOf(Handle, typeId);
        }

        /// <summary>Sets how many units of a raw object id the player may have, or the top level of an upgrade id, for an id known only from data; 0 forbids it, and NoLimit lifts a unit limit. A negative number reads back as NoLimit, as the game does.</summary>
        public void SetMaxAllowed(int typeId, int max)
        {
            Runtime.World.SetTechMax(Handle, typeId, max);
        }

        /// <summary>Makes an ability class available to the player's units or not.</summary>
        public void SetAvailable<T>(bool available) where T : Ability
        {
            Runtime.World.MakeAvailable(Handle, ObjectTypes.IdOf<T>(), available);
        }

        /// <summary>The player's name.</summary>
        [LocalSafe]
        public string Name
        {
            get { return Runtime.World.NameOf(Handle); }
            set { Runtime.World.Rename(Handle, value); }
        }

        /// <summary>The player's name in the player's colour, for a line such as "Thrall has fallen".</summary>
        [LocalSafe]
        public string ColoredName => Name.Colored(Moonwell.Color.Of(Color));

        /// <summary>The player's colour; setting it also recolours the units the player has.</summary>
        [LocalSafe]
        public PlayerColor Color
        {
            get { return (PlayerColor)Runtime.World.ColorOf(Handle); }
            set { Runtime.World.Recolor(Handle, (int)value); }
        }

        /// <summary>
        /// The player's team. Setting it moves the player: it becomes an ally of the new team's players, as the team sets
        /// (shared vision, shared control), and an enemy of the old team's, both ways. A team no slot of the map names is
        /// refused (decision 198).
        /// </summary>
        [LocalSafe]
        public Team Team
        {
            get
            {
                return Moonwell.Team.Of(Runtime.World.TeamOf(Handle));
            }

            set
            {
                if (value.Number < 0)
                {
                    Errors.Refuse(Names.NameOf(this) + ".Team", value.Name + " is not one of the map's teams: no slot of the map names it");
                    return;
                }

                var old = Team;
                Runtime.World.MoveToTeam(Handle, value.Number);
                var playing = Playing;
                for (var i = 0; i < playing.Count; i++)
                {
                    var other = playing[i];
                    var team = other.Team;
                    if (team == value)
                    {
                        SetBothWays(other, value.Gives);
                    }
                    else if (team == old)
                    {
                        SetBothWays(other, Alliance.None);
                    }
                }
            }
        }

        /// <summary>Whether the player has won, by Win or Game.Over. Moonwell keeps it, as the game has no read of a player's result, so a victory the game gives by itself is not seen.</summary>
        [LocalSafe]
        public bool HasWon { get; private set; }

        /// <summary>Whether the player has lost, by Lose or Game.Over; kept by Moonwell, as HasWon is. A loser's SlotState turns Left, as a player's who quit does.</summary>
        [LocalSafe]
        public bool HasLost { get; private set; }

        /// <summary>Whether the player has drawn, by Draw or Game.Draw; kept by Moonwell, as HasWon is. A player who drew has left the game as neutral: its SlotState turns Left.</summary>
        [LocalSafe]
        public bool HasDrawn { get; private set; }

        /// <summary>Whether the player has won, lost or drawn, by Win, Lose, Draw or Game.Over.</summary>
        internal bool HasResult => HasWon || HasLost || HasDrawn;

        /// <summary>Whether the result boxes pause a game with one person, as the game's own do; Game.PauseOnResult sets it (false is true here), and Runtime.Reset clears it.</summary>
        internal static bool KeepRunning;

        /// <summary>
        /// Takes the player out of the game as a winner, as World Editor's Victory does. A person sees the victory box, which
        /// pauses a single-player game, and its Continue ends their game, with the score screen unless scores is false; without
        /// the dialog it ends at once. The others play on. A player who has won or lost already, or is not in the game, is
        /// refused (decision 197). A slot the map seats a computer in takes a result as a player does; an empty one is refused.
        /// Game.PauseOnResult false shows the "was victorious" line as in a game of several people, but the person's own box
        /// still stops a single-player game (seen 12-04), as any shown dialog does (seen 11-07). With dialog false there is no box, and
        /// the person's game ends at once; to keep it running, the map shows its own result and calls Win later.
        /// </summary>
        public void Win(bool dialog = true, bool scores = true)
        {
            if (TakesResult("Win", Outcome.Won))
            {
                Runtime.World.Win(Handle, dialog, scores, !KeepRunning);
            }
        }

        /// <summary>
        /// Takes the player out of the game as a loser, as World Editor's Defeat does: its slot turns Left, its units stay, and
        /// OnLeave does not run. A person sees the defeat box with the message, or the game's own words without one; in single
        /// player it pauses the game and offers Restart. The others play on. A player who has won or lost already, or is not in
        /// the game, is refused (decision 197). Game.PauseOnResult false is unseen for the person's own defeat box; it is a dialog,
        /// so it is expected to stop the game the same way, and Lose has no dialog argument to avoid it.
        /// </summary>
        public void Lose(string message = "")
        {
            if (TakesResult("Lose", Outcome.Lost))
            {
                Runtime.World.Lose(Handle, message, !KeepRunning);
            }
        }

        /// <summary>
        /// Takes the player out of the game as neither winner nor loser, as RemovePlayerPreserveUnitsBJ with a neutral result
        /// does: its slot turns Left and its units stay. The person sees a "Game over." box with OK, and the game runs on (seen 12-04). It is the call for a draw, and for one player's
        /// game ending with their units kept; OnLeave does not run. The same refusals as Win and Lose apply.
        /// </summary>
        public void Draw()
        {
            if (TakesResult("Draw", Outcome.Drawn))
            {
                Runtime.World.Draw(Handle);
            }
        }

        private enum Outcome
        {
            Won,
            Lost,
            Drawn,
        }

        /// <summary>The race the player plays.</summary>
        [LocalSafe]
        public Race Race => (Race)Runtime.World.RaceOf(Handle);

        /// <summary>What the player gives another player; the other's alliance with this one can differ.</summary>
        [LocalSafe]
        public Alliance AllianceWith(Player other)
        {
            return (Alliance)Runtime.World.AllianceOf(Handle, other.Handle);
        }

        /// <summary>
        /// The units the player has selected, in the order selected, as the game's selection events told every machine: the
        /// same on every machine, so it is read anywhere, Local.For included (decision 203). It follows the events, so a click
        /// or a Select shows a moment later (0.1 to 0.2 s in single player, the network's delay online). It leaves out a unit
        /// the game drops with no event: one that died, is gone, is hidden, has Locust, or changed hands to a player who does not
        /// share control with this one (seen 11-06). A unit hidden and shown again before a read stays in it, though the game
        /// dropped it. A new list at each read.
        /// </summary>
        [LocalSafe]
        public List<Unit> Selection
        {
            get
            {
                var units = new List<Unit>();
                for (var i = 0; i < selection.Count; i++)
                {
                    if (StillSelected(i))
                    {
                        units.Add(selection[i]);
                    }
                    else if (Local.Depth == 0)
                    {
                        selection.RemoveAt(i);
                        selectedOwners.RemoveAt(i);
                        i--;
                    }
                }

                return units;
            }
        }

        /// <summary>Whether Selection differs from the one OnSelectionChanged last ran with, units or order; it is kept as the last one when it does.</summary>
        internal bool SelectionMoved()
        {
            var now = Selection;
            var same = now.Count == reportedSelection.Count;
            for (var i = 0; same && i < now.Count; i++)
            {
                same = now[i] == reportedSelection[i];
            }

            if (!same)
            {
                reportedSelection.Clear();
                reportedSelection.AddRange(now);
            }

            return !same;
        }

        /// <summary>Selects only this unit for the player, as a click does: the player's machine clears its selection and selects the unit, and the game's events then reach every machine, with OnDeselected and OnSelected, a moment later. Does nothing for a unit that is gone, dead, hidden or has Locust (seen 11-06), and the player's selection stays as it was. A change to the game: not for Local.For.</summary>
        public void Select(Unit unit)
        {
            if (unit.InGame() && Selectable(unit))
            {
                Runtime.World.ClearSelectionFor(Handle);
                Runtime.World.SelectFor(Handle, unit.Handle, true);
            }
        }

        /// <summary>Whether the game would select the unit: it is alive, shown and has no Locust. Select checks it first so the selection is not cleared for a unit that is then not selected.</summary>
        private static bool Selectable(Unit unit)
        {
            return unit.IsAlive && !Runtime.World.IsHidden(unit.Handle) && !unit.HasAbility(LocustId);
        }

        /// <summary>Adds a unit to the player's selection, as a Shift-click does; one already selected is selected again, with its OnSelected (seen 11-06). As Select otherwise.</summary>
        public void AddToSelection(Unit unit)
        {
            if (unit.InGame())
            {
                Runtime.World.SelectFor(Handle, unit.Handle, true);
            }
        }

        /// <summary>Takes a unit out of the player's selection, with its OnDeselected a moment later; one not selected runs nothing. As Select otherwise.</summary>
        public void Deselect(Unit unit)
        {
            if (unit.InGame())
            {
                Runtime.World.SelectFor(Handle, unit.Handle, false);
            }
        }

        /// <summary>Clears the player's selection, with OnDeselected for each unit a moment later. A change to the game: not for Local.For.</summary>
        public void ClearSelection()
        {
            Runtime.World.ClearSelectionFor(Handle);
        }

        /// <summary>A selection event reached this machine: the unit joins the selection at the end, or keeps its place with its owner now, or leaves it; then the units the game dropped are let go.</summary>
        internal void Selected(Unit unit, bool selected)
        {
            var at = selection.IndexOf(unit);
            if (selected && at < 0)
            {
                selection.Add(unit);
                selectedOwners.Add(unit.Owner);
            }
            else if (selected)
            {
                selectedOwners[at] = unit.Owner;
            }
            else if (at >= 0)
            {
                selection.RemoveAt(at);
                selectedOwners.RemoveAt(at);
            }

            for (var i = selection.Count - 1; i >= 0; i--)
            {
                if (!StillSelected(i))
                {
                    selection.RemoveAt(i);
                    selectedOwners.RemoveAt(i);
                }
            }
        }

        /// <summary>Whether the unit at an index of the selection is still selected: the game drops one that dies, is removed, hidden, given Locust or given to a player who shares no control with this one, and fires no event (seen 11-06).</summary>
        private bool StillSelected(int index)
        {
            var unit = selection[index];
            if (!unit.IsAlive || Runtime.World.IsHidden(unit.Handle) || unit.HasAbility(LocustId))
            {
                return false;
            }

            var owner = unit.Owner;
            return owner == selectedOwners[index] || owner == this || (owner.AllianceWith(this) & Alliance.SharedControl) != 0;
        }

        /// <summary>Locust, Aloc, which makes a unit unselectable.</summary>
        private const int LocustId = 0x416C6F63;

        /// <summary>Sets what the player gives another player, e.g. Alliance.Allied | Alliance.SharedVision; the other's alliance with this one stays.</summary>
        public void SetAlliance(Player other, Alliance alliance)
        {
            Inbound.HoldAlliances();
            try
            {
                Runtime.World.SetAllianceOf(Handle, other.Handle, (int)alliance);
            }
            finally
            {
                Inbound.ReleaseAlliances(this, other);
            }
        }

        /// <summary>Makes the two players allies, both ways, in place of what they gave each other, and lets each see what the other sees with sharedVision; does nothing for the player itself.</summary>
        public void MakeAllies(Player other, bool sharedVision = false)
        {
            SetBothWays(other, sharedVision ? Alliance.Allied | Alliance.SharedVision : Alliance.Allied);
        }

        /// <summary>Makes the two players enemies, both ways, with nothing left between them, shared vision and control included; does nothing for the player itself.</summary>
        public void MakeEnemies(Player other)
        {
            SetBothWays(other, Alliance.None);
        }

        /// <summary>Whether the other player sees what this player sees.</summary>
        [LocalSafe]
        public bool ShowsVisionTo(Player other)
        {
            return AllianceWith(other).HasFlag(Alliance.SharedVision);
        }

        /// <summary>Lets the other player see what this player sees; it goes one way and leaves the alliance as it is, and does nothing for the player itself.</summary>
        public void ShowVisionTo(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) | Alliance.SharedVision);
            }
        }

        /// <summary>Stops the other player seeing what this player sees; it goes one way and leaves the alliance as it is, and does nothing for the player itself.</summary>
        public void HideVisionFrom(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) & ~Alliance.SharedVision);
            }
        }

        /// <summary>Whether the other player controls what this player owns: both the shared control of its units and the advanced control of its buildings are given (<c>Alliance.SharedControl</c> and <c>Alliance.SharedAdvancedControl</c>).</summary>
        [LocalSafe]
        public bool SharesControlWith(Player other)
        {
            var given = AllianceWith(other);
            return given.HasFlag(Alliance.SharedControl) && given.HasFlag(Alliance.SharedAdvancedControl);
        }

        /// <summary>Lets the other player control this player's units and buildings: it gives shared control and advanced control, as World Editor's Shared Control and Shared Advanced Control do. It goes one way and leaves the alliance as it is, and does nothing for the player itself.</summary>
        public void ShareControlWith(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) | Alliance.SharedControl | Alliance.SharedAdvancedControl);
            }
        }

        /// <summary>Takes control of this player's units and buildings from the other player: it ends both kinds, one way, and leaves the alliance as it is. It does nothing for the player itself.</summary>
        public void StopSharingControlWith(Player other)
        {
            if (other != this)
            {
                SetAlliance(other, AllianceWith(other) & ~(Alliance.SharedControl | Alliance.SharedAdvancedControl));
            }
        }

        /// <summary>Whether the game counts the other player as this player's ally.</summary>
        [LocalSafe]
        public bool IsAlly(Player other)
        {
            return Runtime.World.IsAllyOf(Handle, other.Handle);
        }

        /// <summary>Whether the game counts the other player as this player's enemy.</summary>
        [LocalSafe]
        public bool IsEnemy(Player other)
        {
            return Runtime.World.IsEnemyOf(Handle, other.Handle);
        }

        /// <summary>Adds a flat amount to a stat while a scope holds it (decision 221), and returns the modifier, whose End takes it off sooner: Modify(Stat.GoldBonus, 5, heldBy: this). A holder that has ended adds nothing, reported in development builds. A group names what it stacks with: modifiers of one group on one stat of this player stack by the stacking rule (with a group and no rule, Strongest: only the one farthest from no change counts, and when it ends the next does; Refresh: a new one ends the older ones; PerSource: as Refresh among those with the same source; Separate: all add up), and with no group all add up. A rule with no group is reported in development builds and ignored.</summary>
        public Modifier Modify(Stat stat, float amount, Scope heldBy, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, amount, 0.0f, 1.0f, 0.0f, heldBy, group, stacking, source, "Player.Modify");

        /// <summary>Adds percents, multipliers and a late flat amount to a stat while a scope holds it (decision 385), and returns the modifier: Modify(Stat.GoldBonus, percent: 20, heldBy: this). The stages are (base + flat) * (1 + the percents added up / 100) * each multiplier + the late flats added up, held to the stat's least and most. Group, stacking and source are as for the flat Modify.</summary>
        public Modifier Modify(Stat stat, Scope heldBy, float percent = 0.0f, float times = 1.0f, float late = 0.0f, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, 0.0f, percent, times, late, heldBy, group, stacking, source, "Player.Modify");

        /// <summary>A stat's value now, by the four stages and held to the stat's limits. A player takes the map's own stats only: a game stat is refused, in every build. Reading makes nothing: a player that never had a stat set keeps no sheet of them and nothing is made for the read, so it may be done inside Local.For.</summary>
        [LocalSafe]
        public float Get(Stat stat) => stats != null ? stats.Get(stat) : StatSheet.BareGet(this, stat);

        /// <summary>A stat's base, with what its From and Formula give: the player's own (SetBase), else the stat's own base. A game stat is 0: a player takes the map's own stats only.</summary>
        [LocalSafe]
        public float GetBase(Stat stat) => stats != null ? stats.GetBase(stat) : StatSheet.BareGetBase(this, stat);

        /// <summary>The total less the base: what the modifiers add, as a card's "bonus armor". A game stat's is Moonwell's part.</summary>
        [LocalSafe]
        public float GetBonus(Stat stat) => stats != null ? stats.Get(stat) - stats.GetBase(stat) : StatSheet.BareGet(this, stat) - StatSheet.BareGetBase(this, stat);

        /// <summary>Sets the base of a map's own stat on this player, which the modifiers then work on. A game stat is refused and reported, in every build.</summary>
        public void SetBase(Stat stat, float value) => Stats.SetBase(stat, value, "Player.SetBase");

        /// <summary>Adds an amount to the base: a set of the base plus the amount, for a tome or a level. A game stat is refused and reported, in every build.</summary>
        public void AddBase(Stat stat, float amount) => Stats.AddBase(stat, amount, "Player.AddBase");

        /// <summary>The modifiers on a stat, a copy in the order they were made, so a loop may end them. Those a stacking rule leaves out are in it; Counts says which.</summary>
        [LocalSafe]
        public IReadOnlyList<Modifier> Modifiers(Stat stat) => stats != null ? stats.Modifiers(stat) : StatSheet.NoModifiers;

        internal StatSheet? stats;

        internal StatSheet Stats => stats ??= new StatSheet(this);

        /// <summary>Adds a component to the player, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null) where T : PlayerComponent => AddComponent(component, heldBy);

        /// <summary>
        /// Casts a spell of a registered class at a unit, item or destructable for this player, with no unit of its own: a hidden
        /// dummy of this player's casts it, standing at the target, as a unit's CastOn&lt;T&gt; does. The game gives this player the
        /// bounty and experience; Moonwell names no unit as the spell's buff's or hit's source, nor as the killer (decision 172).
        /// </summary>
        public bool CastOn<T>(Widget target, Scope scope, int level = 1)
            where T : Ability => CastOn(ObjectTypes.IdOf<T>(), target, scope, level);

        /// <summary>Casts a spell by its ability id at a unit, item or destructable for this player, as CastOn&lt;T&gt; does.</summary>
        public bool CastOn(int abilityId, Widget target, Scope scope, int level = 1)
        {
            return Dummies.Cast(null, this, abilityId, target, 0.0f, 0.0f, scope, level);
        }

        /// <summary>Casts a spell of a registered class at a place for this player, through a hidden dummy of this player's standing at the place, as CastOn&lt;T&gt; does.</summary>
        public bool CastAt<T>(float x, float y, Scope scope, int level = 1)
            where T : Ability => CastAt(ObjectTypes.IdOf<T>(), x, y, scope, level);

        /// <summary>Casts a spell by its ability id at a place for this player, as CastAt&lt;T&gt; does.</summary>
        public bool CastAt(int abilityId, float x, float y, Scope scope, int level = 1)
        {
            return Dummies.Cast(null, this, abilityId, null, x, y, scope, level);
        }

        // What the two players give each other, unless they are one player.
        private void SetBothWays(Player other, Alliance alliance)
        {
            if (other != this)
            {
                SetAlliance(other, alliance);
                other.SetAlliance(this, alliance);
            }
        }

        // Whether the player can take a result: in the game, and none taken yet; it is taken if so.
        private bool TakesResult(string action, Outcome outcome)
        {
            if (HasResult)
            {
                Errors.Refuse(Names.NameOf(this) + "." + action, "the player has won or lost already");
                return false;
            }

            // A slot nobody plays but the map seats a computer in is played by the map, and CustomVictoryBJ takes it as it takes any.
            var seated = SlotState == SlotState.Empty && Controller == Controller.Computer;
            if (SlotState != SlotState.Playing && !seated)
            {
                Errors.Refuse(Names.NameOf(this) + "." + action, "the player is not in the game");
                return false;
            }

            if (outcome == Outcome.Won)
            {
                HasWon = true;
            }
            else if (outcome == Outcome.Lost)
            {
                HasLost = true;
            }
            else
            {
                HasDrawn = true;
            }

            return true;
        }

        // The playing players of the slots a person or computer can have, people only when asked.
        private static List<Player> InGame(bool usersOnly)
        {
            var found = new List<Player>();
            for (var slot = 0; slot < PlayableSlots; slot++)
            {
                var player = Get(slot);
                if (player.SlotState == SlotState.Playing && (!usersOnly || player.Controller == Controller.User))
                {
                    found.Add(player);
                }
            }

            return found;
        }

        /// <summary>Forgets every player object; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            bySlot = null;
            KeepRunning = false;
        }
    }
}
