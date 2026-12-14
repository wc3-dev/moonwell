using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>
    /// A frame of the map's own UI. It is made in the game when it is added, to the screen with Screen.Add or to another
    /// frame with Add, and ends with the scope it was added in; a frame added to another ends with it. A frame for one
    /// player is made on every machine and shown only on that player's. Every read gives what was set, the same on every
    /// machine; sizes and places are in the game's units, the screen's 4:3 middle 0.8 wide and 0.6 high.
    /// </summary>
    public abstract partial class Frame : Scope
    {
        // The fields are internal, not private, as a map's panel class may name a field of its own the same (see Scope).

        /// <summary>The game's frame; null until the frame is made.</summary>
        internal framehandle? handle;

        /// <summary>The game's frame it was made under; null until the frame is made.</summary>
        internal framehandle? parentHandle;

        /// <summary>The player the frame is shown to; null for everyone.</summary>
        internal Player? player;

        /// <summary>The frames added to this one before it is made, in the order added, made with it and then let go; a frame added once it is made is made at once and not kept here.</summary>
        internal readonly List<Frame> children = new List<Frame>();

        internal FramePoint anchor = FramePoint.Center;

        internal Vector2 offset;

        /// <summary>The points tied to other frames, which replace the anchor; null when the anchor places it.</summary>
        internal List<Tie>? ties;

        /// <summary>The frame it covers, all points; null when none.</summary>
        internal Frame? filled;

        /// <summary>The frames tied to this one or covering it, placed again when it is made; ended ones are dropped as they are met.</summary>
        internal List<Frame>? tiedHere;

        /// <summary>Whether a frame inside this one was kept out of the pool for a live frame tied to it, so this one is too: given out, its game frame would move the one inside (review G6).</summary>
        internal bool holdsTie;

        internal float width;

        internal float height;

        internal bool sized;

        /// <summary>Whether the map set the width (to something but 0), or the height: a container that fits itself to what it lays out leaves a side the map set, and sizes the other.</summary>
        internal bool widthSet, heightSet;

        /// <summary>The pieces of the game's HUD that are tied to or fill this frame, told when it ends so they go back to their own place.</summary>
        internal List<GamePiece>? piecesHere;

        /// <summary>Keeps a piece tied to this frame, to tell it when this one ends.</summary>
        internal void PieceTied(GamePiece piece)
        {
            piecesHere ??= new List<GamePiece>();
            if (!piecesHere.Contains(piece))
            {
                piecesHere.Add(piece);
            }
        }

        /// <summary>The size the game gave the frame from its template, read as it was made: this machine's own reading, given to the game for a side the map leaves at 0 and never read back; 0 by 0 for a frame made by type.</summary>
        internal float madeWidth, madeHeight;

        internal float scale = 1.0f;

        internal bool visible = true;

        /// <summary>Whether Visible was set inside Local.For on this machine since it was last set outside it, so this machine shows shownLocally.</summary>
        [MachineLocal]
        internal bool setLocally;

        /// <summary>What Visible was last set inside Local.For on this machine; read while setLocally.</summary>
        [MachineLocal]
        internal bool shownLocally;

        internal bool enabled = true;

        /// <summary>The slots SetEnabledFor turned the frame off for, a bit each by slot; the same on every machine. 0 when none.</summary>
        internal int offFor;

        internal bool keepsKeyboard;

        internal int alpha = 255;

        internal int level;

        /// <summary>The kinds of the game's frame events the frame is listened to for, a bit each by the game's number.</summary>
        internal int listened;

        internal List<Action<Player, int>>? wheeled;

        /// <summary>Whether the frame is on the layer over the HUD, as one added with Screen.AddOver, or added to a frame there.</summary>
        internal bool over;

        /// <summary>For a frame added with Screen.AddTo, how its game frame is found, and found again after a load; null for others.</summary>
        internal System.Func<framehandle?>? gameFrame;

        /// <summary>The game frame a frame added with Screen.AddTo shows and hides with, checked every 0.03 s, as the game would not keep it as a child; null where the game does it, and for other frames.</summary>
        internal framehandle? gameFrameFollowed;

        /// <summary>Whether the followed game frame showed at its last check on this machine.</summary>
        [MachineLocal]
        internal bool gameShown = true;

        /// <summary>The frame's tooltip; null unless set.</summary>
        internal Tooltip? tooltip;

        /// <summary>Whether the map set the frame to catch the clicks on it (Panel.CatchesClicks, Image.CatchesClicks).</summary>
        internal bool catchesClicks;

        /// <summary>The template the game's frame was made from, which the pool matches; empty until made.</summary>
        internal string madeTemplate = "";

        /// <summary>The frames found in this one's template by name, each one object; null until one is found. A frame with found ones is not given out again.</summary>
        internal Dictionary<string, Frame>? found;

        /// <summary>Whether the frame was found in its window's template, not made: it is never given out on its own.</summary>
        internal bool foundInTemplate;

        /// <summary>The name it was found by in its window's template, to be found again after a load; empty for a frame made.</summary>
        internal string foundName = "";

        /// <summary>Whether the frame was added to the screen, so it is made again when a saved game loads.</summary>
        internal bool rooted;

        /// <summary>Internal, as a map's own frame inherits Panel.</summary>
        internal Frame()
        {
        }

        /// <summary>The game's frame, for anything Moonwell does not do; null until the frame is added to the screen, or to a frame that is. Once the frame has ended, the game's frame may be given to the next frame of its kind. A saved game's load makes a new one, with what Moonwell set: redo what the map set itself in GameComponent.OnGameLoaded.</summary>
        [LocalSafe]
        public framehandle? Handle => handle;

        /// <summary>The player the frame is shown to; null when it is shown to everyone. A frame added to another is shown to the other's player.</summary>
        [LocalSafe]
        public Player? Player => player;

        /// <summary>The game's template the frame is made from; empty to make it by its type alone. Read when the frame is made.</summary>
        [LocalSafe]
        public string Template { get; set; } = "";

        /// <summary>The game's frame type the frame is made by when it has no template: a FRAME, which draws nothing, unless the kind says otherwise. Not abstract: CSharp.lua reads an abstract property by its bare name, in its own class, as a field (C45 in docs/upstream.md).</summary>
        internal virtual string GameType => "FRAME";

    }

    /// <summary>A point of a frame tied to a point of another frame or of a piece of the game's HUD, moved by an offset; also a piece of the HUD tied to a frame.</summary>
    internal sealed class Tie
    {
        internal Tie(FramePoint point, Frame? other, GamePiece? piece, FramePoint otherPoint, float x, float y)
        {
            Point = point;
            Other = other;
            Piece = piece;
            OtherPoint = otherPoint;
            X = x;
            Y = y;
        }

        internal FramePoint Point { get; }

        internal Frame? Other { get; }

        /// <summary>The piece of the HUD tied to, whose game frame is looked up again after a load; null for a frame.</summary>
        internal GamePiece? Piece { get; }

        internal FramePoint OtherPoint { get; }

        internal float X { get; }

        internal float Y { get; }
    }
}
