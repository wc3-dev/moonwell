using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>Makes the frame and the frames added to it, then places them all, so a point tied to a frame added later finds it made.</summary>
        internal void MakeTree(framehandle parent, Player? shownTo)
        {
            Make(parent, shownTo);
            Place();
        }

        /// <summary>Makes the frame in the game under a parent, for a player or everyone, taking an ended one of its kind made under the same parent when the pool has one, and then the frames added to it.</summary>
        internal void Make(framehandle parent, Player? shownTo)
        {
            player = shownTo;
            parentHandle = parent;
            var old = FramesSystem.Pool.Take(this, parent);
            if (old == null)
            {
                var template = MakeTemplate;
                var made = FramesSystem.World.MakeFrame(GameType, template, parent);
                madeTemplate = template;
                if (made == null)
                {
                    Errors.Refuse(Names.NameOf(this) + ".Template", "the game has no frame template named " + template + " (one from an .fdf needs its TOC loaded): made by its type instead");
                    made = FramesSystem.World.MakeFrame(GameType, "", parent)!;
                    madeTemplate = "";
                }

                handle = made;
                if (madeTemplate.Length > 0)
                {
                    // A template's size reads at once; a size the game works out from points reads only later (seen 11-05).
                    madeWidth = FramesSystem.World.FrameWidth(made);
                    madeHeight = FramesSystem.World.FrameHeight(made);
                }

                MakeParts();
            }
            else
            {
                handle = old.handle!;
                madeTemplate = old.madeTemplate;
                madeWidth = old.madeWidth;
                madeHeight = old.madeHeight;
                TakeOver(old);
            }

            if (listened != 0)
            {
                FramesSystem.Events.Own(this);
                ListenForDrags();
            }

            if (tooltip != null && !tooltip.HasEnded)
            {
                MakeTip();
            }

            if (player == null && ForOnePlayerOnly())
            {
                Dev.Report(Names.NameOf(this), "a check box, slider or text box is one player's only (decision 156): add it to a frame made for one player, shownTo, so the screens never disagree");
            }

            MakeChildren();
            if (found != null)
            {
                FindAgain();
            }
        }

        /// <summary>
        /// Forgets the game's frames a saved game's load took (game facts, 11-06), this one's and those inside it, and lines up
        /// the frames made under it to be made again with it, in the order added. Its tooltip is made again with it, and the
        /// frames found in its template are found again (FindAgain); a frame added to the screen in its scope is made again as
        /// the screen's.
        /// </summary>
        internal void Forget()
        {
            var was = handle;
            handle = null;
            ForgetParts();
            children.Clear();
            foreach (var item in ChildrenNow())
            {
                if (!(item is Frame frame) || frame.HasEnded || frame.handle == null)
                {
                    continue;
                }

                if (frame == tooltip || frame.foundInTemplate)
                {
                    frame.Forget();
                }
                else if (frame.parentHandle == was)
                {
                    frame.Forget();
                    children.Add(frame);
                }
            }
        }

        /// <summary>Forgets the game's frames a kind keeps that its MakeParts does not always make again.</summary>
        internal virtual void ForgetParts()
        {
        }

        /// <summary>Finds again, in this frame made anew after a load, the frames found in its template before, in the order found, and gives each what the map set on it, as Child did.</summary>
        private void FindAgain()
        {
            foreach (var item in ChildrenNow())
            {
                if (!(item is Frame frame) || !frame.foundInTemplate || frame.HasEnded)
                {
                    continue;
                }

                var match = Find(handle!, frame.foundName);
                if (match == null)
                {
                    continue;
                }

                frame.handle = match;
                frame.parentHandle = handle;
                frame.player = player;
                frame.over = over;
                if (frame.listened != 0)
                {
                    FramesSystem.Events.Own(frame);
                    frame.ListenForDrags();
                }

                if (frame.WantsMouse())
                {
                    frame.PrepareMouse();
                }

                if (frame.tooltip != null && !frame.tooltip.HasEnded)
                {
                    frame.MakeTip();
                }

                frame.MakeChildren();
                if (frame.found != null)
                {
                    frame.FindAgain();
                }

                frame.Place();
            }
        }

        /// <summary>Whether the map placed the frame: a frame found in its template keeps the template's place until it does.</summary>
        private bool PlacedByMap()
        {
            return ties != null || filled != null || anchor != FramePoint.Center || offset.X != 0.0f || offset.Y != 0.0f;
        }

        /// <summary>Whether the kind is one player's only, as a control with a value is (decision 156).</summary>
        internal virtual bool ForOnePlayerOnly()
        {
            return false;
        }

        /// <summary>Makes the game's frames a kind keeps under its own, before the frames added to it, so those draw above them.</summary>
        internal virtual void MakeParts()
        {
        }

        /// <summary>Takes an ended frame's game frame, undoing what the ended one set that this one's Place does not set again; Place then gives this one's values.</summary>
        internal virtual void TakeOver(Frame old)
        {
            var world = FramesSystem.World;
            if (old.sized && !sized)
            {
                world.SizeFrame(handle!, 0.0f, 0.0f);
            }

            if (old.scale != 1.0f)
            {
                world.ScaleFrame(handle!, 1.0f);
            }

            if (old.alpha != 255)
            {
                world.FadeFrame(handle!, 255);
            }

            if (old.level != 0)
            {
                world.LevelFrame(handle!, 0);
            }

            if (!old.EnabledHere() && EnabledHere())
            {
                TakeMouse(true);
            }

            if (ShowsHere())
            {
                world.ShowFrame(handle!, true);
            }
        }

        /// <summary>Whether an ended frame of its kind and template can be given to this one: one sized on a template only to one that sets its own size, as the template's size cannot be given back.</summary>
        internal virtual bool Fits(Frame old)
        {
            return sized || !(old.sized && old.madeTemplate.Length > 0);
        }

        /// <summary>Hides the game's frame and keeps it for the next of its kind: a frame is never destroyed, as destroying one can desync (a claim in the game facts). One a live frame is still tied to, once its parent has closed up, is not given out again, so the tied frame stays where it was rather than follow the next frame of the kind (review G6).</summary>
        internal override void Finish()
        {
            if (rooted)
            {
                FramesSystem.Unrooted(this);
            }

            if (handle != null)
            {
                FramesSystem.World.ShowFrame(handle, false);
                FramesSystem.Events.Disown(this);
            }

            if (Parent is Frame holder && !holder.ending && !holder.HasEnded)
            {
                holder.ChildEnded(this);
            }

            if (piecesHere != null)
            {
                var pieces = piecesHere;
                piecesHere = null;
                for (var i = 0; i < pieces.Count; i++)
                {
                    pieces[i].TargetEnded(this);
                }
            }

            if (handle == null)
            {
                return;
            }

            // shortcut: a frame kept out of the pool stays out, with the frames it is inside, even when the frame tied to it later moves or ends; recheck then if hidden frames pile up.
            if (HeldByLive())
            {
                for (var outer = Parent as Frame; outer != null; outer = outer.Parent as Frame)
                {
                    outer.holdsTie = true;
                }
            }
            else if (!foundInTemplate && found == null)
            {
                FramesSystem.Pool.Keep(this);
            }
        }
    }
}
