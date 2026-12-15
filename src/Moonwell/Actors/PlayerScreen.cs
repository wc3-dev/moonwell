using Moonwell.Hosting;

namespace Moonwell
{
    public sealed partial class Player
    {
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

        /// <summary>Shows the player a hint as the game does, with its sound, for the seconds, or for the game's own time for a hint without them; it changes nothing in the game.</summary>
        [LocalSafe]
        public void Hint(string text, float seconds = -1.0f)
        {
            if (Runtime.World.IsLocal(Handle))
            {
                Runtime.World.QuestNews(QuestNews.Hint, text, seconds);
            }
        }

        /// <summary>Shows the player a warning as the game does, with its sound, for the seconds, or for the game's own time for a warning without them; it changes nothing in the game.</summary>
        [LocalSafe]
        public void Warning(string text, float seconds = -1.0f)
        {
            if (Runtime.World.IsLocal(Handle))
            {
                Runtime.World.QuestNews(QuestNews.Warning, text, seconds);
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
    }
}
