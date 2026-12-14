using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>Adds a frame to this one and returns it: it is made under this frame, shown to this frame's player, and ends with it. Added to a frame that has ended, it ends at once and nothing is made.</summary>
        public T Add<T>(T child)
            where T : Frame
        {
            var added = child.Parent != null;
            Adopt(child);
            if (added || child.Parent != this || child.HasEnded)
            {
                return child;
            }

            child.player = player;
            child.over = over;
            Adopted(child);
            if (handle != null)
            {
                child.MakeTree(handle, player);
            }
            else
            {
                children.Add(child);
            }

            return child;
        }

        /// <summary>Adds a frame to this one as Add does, placed from this frame's top left, y down, with its size, all in the units Screen.DesignHeight sets (the game's unless set), so a layout copied from pixels is written as it is. A frame already added to this one is placed again, as a kit part's pieces are.</summary>
        public T Add<T>(T child, float x, float y, float width, float height)
            where T : Frame
        {
            var unit = 0.6f / Screen.DesignHeight;
            child.Anchor = FramePoint.TopLeft;
            child.Offset = new Vector2(x * unit, -y * unit);
            child.Size(width * unit, height * unit, true, true);
            return child.Parent == this ? child : Add(child);
        }

        /// <summary>
        /// A frame inside this one's template, found by its name in the .fdf at any depth, as a T: a window from the map's own
        /// .fdf comes whole, and its parts are reached this way, window.Child&lt;Label&gt;("ShopTitle"). It is the same object at
        /// each call, is shown to this frame's player, and ends with this frame; the frames T's constructor adds are made in
        /// it. Null, and reported, when this frame is not added yet or has ended, has no frame of that name, the one of that
        /// name has ended or was found as another kind, or T is drawn from parts of Moonwell's own (CheckBox, IconButton,
        /// ProgressBar). This frame is then not given out again when it ends, as the game cannot give back what was set on
        /// its parts.
        /// </summary>
        public T? Child<T>(string name)
            where T : Frame, new()
        {
            Frame? known = null;
            if (found != null && found.TryGetValue(name, out known) && !known.HasEnded && known is T kept)
            {
                return kept;
            }

            var what = Names.NameOf(this) + ".Child(\"" + name + "\")";
            if (handle == null || HasEnded)
            {
                Errors.Refuse(what, "the frame is not added yet, or has ended");
                return null;
            }

            if (known != null)
            {
                Errors.Refuse(what, known.HasEnded ? "the frame of that name has ended" : "it was found as " + Names.NameOf(known) + " before");
                return null;
            }

            var child = new T();
            if (child.DrawnFromParts())
            {
                Errors.Refuse(what, Names.NameOf(child) + " is drawn from parts of Moonwell's own; find the template's frame as another kind");
                return null;
            }

            var match = Find(handle, name);
            if (match == null)
            {
                Errors.Refuse(what, "no frame named " + name + " in its template");
                return null;
            }

            child.handle = match;
            child.parentHandle = handle;
            child.player = player;
            child.over = over;
            child.foundInTemplate = true;
            child.foundName = name;
            Adopt(child);
            found ??= new Dictionary<string, Frame>();
            found[name] = child;
            if (child.listened != 0)
            {
                FramesSystem.Events.Own(child);
                child.ListenForDrags();
            }

            if (!child.EnabledHere())
            {
                child.TakeMouse(false);
            }

            child.MakeChildren();
            child.PlaceChildren();
            return child;
        }

        /// <summary>The first frame of a name under a game frame, depth first, as the template made them.</summary>
        [InStep("the names of a template's frames are its FDF's, the same on every machine, so every machine walks the same children and asks the game for the same handles")]
        private static framehandle? Find(framehandle frame, string name)
        {
            var world = FramesSystem.World;
            var count = world.ChildCount(frame);
            for (var i = 0; i < count; i++)
            {
                var child = world.ChildAt(frame, i);
                if (world.NameOf(child) == name)
                {
                    return child;
                }

                var deeper = Find(child, name);
                if (deeper != null)
                {
                    return deeper;
                }
            }

            return null;
        }

        /// <summary>Whether the kind draws itself from parts it makes, so it cannot be found in a template.</summary>
        internal virtual bool DrawnFromParts()
        {
            return false;
        }

        /// <summary>Runs when a frame is added to this one, before it is made: a container places it here.</summary>
        internal virtual void Adopted(Frame child)
        {
        }

        /// <summary>Runs when a frame added to this one ends on its own, not with this one: the frame's own tooltip is taken away, and a container closes up.</summary>
        internal virtual void ChildEnded(Frame child)
        {
            if (child == tooltip)
            {
                tooltip = null;
                LetMouseGo();
            }
        }

        /// <summary>Makes the frames added to this one before it was made, under its game frame.</summary>
        private void MakeChildren()
        {
            for (var i = 0; i < children.Count; i++)
            {
                if (!children[i].HasEnded)
                {
                    children[i].over = over;
                    children[i].Make(handle!, player);
                }
            }
        }

        /// <summary>Places the frames added to this one before it was made, then lets them go.</summary>
        private void PlaceChildren()
        {
            for (var i = 0; i < children.Count; i++)
            {
                if (!children[i].HasEnded)
                {
                    children[i].Place();
                }
            }

            children.Clear();
        }
    }
}
