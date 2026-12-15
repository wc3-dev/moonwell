using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>The point of the frame that sits on the same point of its parent, moved by Offset; Center unless set. Setting it replaces the frame's points.</summary>
        [LocalSafe]
        public FramePoint Anchor
        {
            get { return anchor; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                anchor = value;
                UseAnchor();
            }
        }

        /// <summary>How far the frame's Anchor sits from its parent's same point, in the game's units; none unless set. Setting it replaces the frame's points.</summary>
        [LocalSafe]
        public Vector2 Offset
        {
            get { return offset; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                offset = value;
                UseAnchor();
            }
        }

        /// <summary>The frame's width in the game's units; 0 unless set, which leaves the size its template gives.</summary>
        [LocalSafe]
        public float Width
        {
            get { return width; }
            set { Size(value, height, true, false); }
        }

        /// <summary>The frame's height in the game's units; 0 unless set, which leaves the size its template gives.</summary>
        [LocalSafe]
        public float Height
        {
            get { return height; }
            set { Size(width, value, false, true); }
        }

        /// <summary>The frame's scale, with its children's; 1 unless set. It sizes the frame and leaves its place alone: the game multiplies the frame's offset by it, so Offset and the offsets of ties are given to the game divided by it, and read as set.</summary>
        [LocalSafe]
        public float Scale
        {
            get { return scale; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                scale = value;
                if (handle != null)
                {
                    FramesSystem.World.ScaleFrame(handle, value);
                    Replace();
                    Rescaled();
                }
            }
        }

        // The ties and cover to one frame, made to another.
        private void Retie(Frame from, Frame to)
        {
            if (filled == from)
            {
                filled = to;
                to.TiedBy(this);
            }

            if (ties == null)
            {
                return;
            }

            for (var i = 0; i < ties.Count; i++)
            {
                var tie = ties[i];
                if (tie.Other == from)
                {
                    ties[i] = new Tie(tie.Point, to, null, tie.OtherPoint, tie.X, tie.Y);
                    to.TiedBy(this);
                }
            }
        }

        /// <summary>Ties a point of the frame to a point of another, moved by an offset, in place of its Anchor; another Attach adds a point, so a frame tied by two points stretches between them. Does nothing once it has ended.</summary>
        public void Attach(FramePoint point, Frame other, FramePoint otherPoint, float x = 0.0f, float y = 0.0f)
        {
            if (!Ended(other, "Attach") && AddTie(new Tie(point, other, null, otherPoint, x, y)))
            {
                other.TiedBy(this);
            }
        }

        /// <summary>Ties a point of the frame to a point of a piece of the game's HUD, from player.GameUi(), as Attach to a frame does: on each machine, to that machine's own piece, wherever its player has put it.</summary>
        public void Attach(FramePoint point, GamePiece piece, FramePoint piecePoint, float x = 0.0f, float y = 0.0f)
        {
            AddTie(new Tie(point, null, piece, piecePoint, x, y));
        }

        /// <summary>Adds a tie in place of the Anchor, or to the ties there are, and gives it to the game; false once the frame has ended.</summary>
        private bool AddTie(Tie tie)
        {
            if (HasEnded)
            {
                return false;
            }

            var first = ties == null;
            if (first)
            {
                ties = new List<Tie>();
                filled = null;
            }

            ties!.Add(tie);
            if (handle == null)
            {
                return true;
            }

            if (first)
            {
                FramesSystem.World.ClearFramePoints(handle);
            }

            Tie(tie);
            return true;
        }

        /// <summary>Whether a frame to tie to or cover has ended, reported when it has: its game frame may be given to the next frame of its kind, which the tie would follow (review G6).</summary>
        private bool Ended(Frame other, string what)
        {
            if (HasEnded || !other.HasEnded)
            {
                return false;
            }

            Errors.Refuse(Names.NameOf(this) + "." + what, Names.NameOf(other) + " has ended: its game frame may be given to the next frame of its kind");
            return true;
        }

        /// <summary>Sets the frame to cover another, all points, in place of its Anchor and its ties. Does nothing once it has ended; refused for a frame that has ended, or that covers this one.</summary>
        public void Fill(Frame other)
        {
            if (HasEnded || Ended(other, "Fill"))
            {
                return;
            }

            for (Frame? covered = other; covered != null; covered = covered.filled)
            {
                if (covered == this)
                {
                    Errors.Refuse(Names.NameOf(this) + ".Fill", Names.NameOf(other) + " is this frame, or covers it");
                    return;
                }
            }

            filled = other;
            ties = null;
            other.TiedBy(this);
            if (handle != null)
            {
                PlacePoints();
            }

            Resized();
        }

        /// <summary>Keeps a frame that ties itself to this one or covers it.</summary>
        private void TiedBy(Frame frame)
        {
            tiedHere ??= new List<Frame>();
            if (!tiedHere.Contains(frame))
            {
                tiedHere.Add(frame);
            }
        }

        /// <summary>Whether the frame is tied to another or covers it.</summary>
        private bool TiedTo(Frame other)
        {
            if (filled == other)
            {
                return true;
            }

            if (ties != null)
            {
                for (var i = 0; i < ties.Count; i++)
                {
                    if (ties[i].Other == other)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Whether a frame not ending, nor in an ending tree, is still tied to this one or to a frame inside it (review G6); one not made yet too, as it ties to this one's game frame when it is made.</summary>
        private bool HeldByLive()
        {
            if (holdsTie)
            {
                return true;
            }

            if (tiedHere == null)
            {
                return false;
            }

            for (var i = 0; i < tiedHere.Count; i++)
            {
                var frame = tiedHere[i];
                if (!frame.TiedTo(this))
                {
                    continue;
                }

                var ending = false;
                for (Scoped? scope = frame; scope != null; scope = scope.Parent)
                {
                    if (scope.ending || scope.HasEnded)
                    {
                        ending = true;
                        break;
                    }
                }

                if (!ending)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Moves the frame's Offset to a new one over the seconds, eased (linear unless given): it replaces the frame's points, as setting Offset does, and stops the frame's last MoveTo.</summary>
        public Tween MoveTo(Vector2 to, float seconds, Func<float, float>? ease = null)
        {
            var from = offset;
            return Tweened(TweenMove, seconds, ease, t => Offset = Vector2.Lerp(from, to, t));
        }

        /// <summary>Sizes the frame from the size the map gave it to a new one over the seconds, eased; it stops the frame's last SizeTo. A side the map left at 0 grows from 0, so give it a size first.</summary>
        public Tween SizeTo(float toWidth, float toHeight, float seconds, Func<float, float>? ease = null)
        {
            var fromWidth = width;
            var fromHeight = height;
            return Tweened(TweenSize, seconds, ease, t => Size(Maths.Lerp(fromWidth, toWidth, t), Maths.Lerp(fromHeight, toHeight, t), true, true));
        }

        /// <summary>Scales the frame to a new Scale over the seconds, eased; it stops the frame's last ScaleTo.</summary>
        public Tween ScaleTo(float to, float seconds, Func<float, float>? ease = null)
        {
            var from = scale;
            return Tweened(TweenScale, seconds, ease, t => Scale = Maths.Lerp(from, to, t));
        }

        /// <summary>Fades the frame to a new Alpha (0 to 255) over the seconds, eased; it stops the frame's last FadeTo.</summary>
        public Tween FadeTo(int to, float seconds, Func<float, float>? ease = null)
        {
            var from = alpha;
            return Tweened(TweenFade, seconds, ease, t => Alpha = (int)(Maths.Lerp(from, to, t) + 0.5f));
        }

        /// <summary>Runs a step with how far along it is, eased, 32 times a second for the seconds, ending with 1: for anything the named tweens do not move. It stops no other tween.</summary>
        public Tween Tween(float seconds, Func<float, float>? ease, Action<float> step)
        {
            return new Tween(this, seconds, ease, step);
        }

        internal const int TweenMove = 0;
        internal const int TweenSize = 1;
        internal const int TweenScale = 2;
        internal const int TweenFade = 3;
        internal const int TweenColour = 4;

        /// <summary>The last tween of each kind, by the kinds above; null until one is made.</summary>
        internal Tween?[]? tweens;

        /// <summary>Makes a tween of a kind, stopping the frame's last one of that kind.</summary>
        internal Tween Tweened(int kind, float seconds, Func<float, float>? ease, Action<float> step)
        {
            tweens ??= new Tween?[5];
            tweens[kind]?.Stop();
            var made = new Tween(this, seconds, ease, step);
            tweens[kind] = made;
            return made;
        }

        /// <summary>Ties the frame by one point only, replacing its anchor, ties and what it covers: how a container places the frames added to it.</summary>
        internal void PlaceBy(FramePoint point, Frame other, FramePoint otherPoint, float x, float y)
        {
            ties = null;
            filled = null;
            Attach(point, other, otherPoint, x, y);
        }
    }
}
