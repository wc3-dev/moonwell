using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>Gives the game the frame's points and looks, then its children's.</summary>
        internal virtual void Place()
        {
            var world = FramesSystem.World;

            // shortcut: a found frame given Anchor Center with no offset keeps its template's place after a load; keep a flag if a map needs that.
            if (!foundInTemplate || PlacedByMap())
            {
                PlacePoints();
            }

            if (sized)
            {
                GiveSize();
            }

            if (scale != 1.0f)
            {
                world.ScaleFrame(handle!, scale);
            }

            if (!ShowsHere())
            {
                world.ShowFrame(handle!, false);
            }

            if (!EnabledHere())
            {
                TakeMouse(false);
            }

            if (alpha != 255)
            {
                world.FadeFrame(handle!, alpha);
            }

            if (level != 0)
            {
                world.LevelFrame(handle!, level);
            }

            PlaceChildren();
            if (tiedHere != null)
            {
                for (var i = tiedHere.Count - 1; i >= 0; i--)
                {
                    var frame = tiedHere[i];
                    if (frame.HasEnded)
                    {
                        tiedHere.RemoveAt(i);
                    }
                    else if (frame.handle != null && frame.TiedTo(this))
                    {
                        frame.PlacePoints();
                    }
                }
            }
        }

        /// <summary>Gives the game the frame's points: what it covers, its ties, or its Anchor.</summary>
        private void PlacePoints()
        {
            var world = FramesSystem.World;
            world.ClearFramePoints(handle!);
            if (filled != null)
            {
                if (filled.handle != null)
                {
                    world.FillFrame(handle!, filled.handle);
                }

                return;
            }

            if (ties != null)
            {
                for (var i = 0; i < ties.Count; i++)
                {
                    Tie(ties[i]);
                }

                return;
            }

            world.PlaceFrame(handle!, (int)anchor, parentHandle!, (int)anchor, offset.X / PlaceScale, offset.Y / PlaceScale);
        }

        /// <summary>The template the frame is made from: its Template, but a label's text template for its Size, Font and Shadow.</summary>
        internal virtual string MakeTemplate => Template;

        /// <summary>
        /// Works out where the frame is on this machine's screen, in the game's units (x 0 to 0.8 over the 4:3 middle, y 0 to
        /// 0.6), from how the map placed it: its Anchor and Offset on its parent, the frame it fills, its ties to other frames,
        /// its size or its template's, and its scale and its parents' up to the screen, whose whole-width root spans this
        /// machine's window. False where Moonwell cannot know it: a tie to a piece of the HUD, a frame under one of the game's
        /// frames, a side with no size, or a window with no size. With shapeOnly the whole-width root is taken as the 4:3
        /// middle, so the answer is the same on every machine whatever its window.
        /// </summary>
        internal bool ScreenPlace(bool shapeOnly, out float left, out float bottom, out float right, out float top)
        {
            return ScreenPlace(0, shapeOnly, out left, out bottom, out right, out top);
        }

        private bool ScreenPlace(int depth, bool shapeOnly, out float left, out float bottom, out float right, out float top)
        {
            left = bottom = right = top = 0.0f;
            if (depth > 32 || HasEnded)
            {
                return false;
            }

            if (filled != null)
            {
                return filled.ScreenPlace(depth + 1, shapeOnly, out left, out bottom, out right, out top);
            }

            var drawn = DrawnScale() / PlaceScale;
            var sizeDrawn = DrawnScale() / SizeScale;
            var w = (width != 0.0f ? width : madeWidth) * sizeDrawn;
            var h = (height != 0.0f ? height : madeHeight) * sizeDrawn;
            float xLow = 0.0f, xHigh = 0.0f, yLow = 0.0f, yHigh = 0.0f, xAt = 0.0f, yAt = 0.0f;
            bool xLowSet = false, xHighSet = false, xAtSet = false, yLowSet = false, yHighSet = false, yAtSet = false;
            if (ties != null)
            {
                for (var i = 0; i < ties.Count; i++)
                {
                    var tie = ties[i];
                    if (tie.Other == null || !tie.Other.ScreenPlace(depth + 1, shapeOnly, out var l, out var b, out var r, out var t))
                    {
                        return false;
                    }

                    var x = PointX(tie.OtherPoint, l, r) + tie.X * drawn;
                    var y = PointY(tie.OtherPoint, b, t) + tie.Y * drawn;
                    var side = Side(tie.Point);
                    if (side.X == 0) { xLow = x; xLowSet = true; } else if (side.X == 2) { xHigh = x; xHighSet = true; } else { xAt = x; xAtSet = true; }
                    if (side.Y == 0) { yLow = y; yLowSet = true; } else if (side.Y == 2) { yHigh = y; yHighSet = true; } else { yAt = y; yAtSet = true; }
                }
            }
            else
            {
                float pl, pb, pr, pt;
                if (Parent is Frame frame && frame.handle != null && frame.handle == parentHandle)
                {
                    if (!frame.ScreenPlace(depth + 1, shapeOnly, out pl, out pb, out pr, out pt))
                    {
                        return false;
                    }
                }
                else if (parentHandle == null || !FramesSystem.RootPlace(parentHandle, shapeOnly, out pl, out pb, out pr, out pt))
                {
                    return false;
                }

                var x = PointX(anchor, pl, pr) + offset.X * drawn;
                var y = PointY(anchor, pb, pt) + offset.Y * drawn;
                var side = Side(anchor);
                if (side.X == 0) { xLow = x; xLowSet = true; } else if (side.X == 2) { xHigh = x; xHighSet = true; } else { xAt = x; xAtSet = true; }
                if (side.Y == 0) { yLow = y; yLowSet = true; } else if (side.Y == 2) { yHigh = y; yHighSet = true; } else { yAt = y; yAtSet = true; }
            }

            return Span(xLowSet, xLow, xAtSet, xAt, xHighSet, xHigh, w, out left, out right)
                && Span(yLowSet, yLow, yAtSet, yAt, yHighSet, yHigh, h, out bottom, out top);
        }

        /// <summary>The scale the game draws the frame at: its own times its parents' frames'.</summary>
        internal float DrawnScale()
        {
            var drawn = scale;
            for (var up = Parent as Frame; up != null; up = up.Parent as Frame)
            {
                drawn *= up.scale;
            }

            return drawn;
        }

        // A side from the points set on it, as the game works it out: two points give it, one point gives it with the size.
        private static bool Span(bool lowSet, float low, bool atSet, float at, bool highSet, float high, float size, out float from, out float to)
        {
            from = to = 0.0f;
            if (lowSet && highSet)
            {
                from = low;
                to = high;
            }
            else if (lowSet && atSet)
            {
                from = low;
                to = low + (at - low) * 2.0f;
            }
            else if (atSet && highSet)
            {
                from = high - (high - at) * 2.0f;
                to = high;
            }
            else if (size <= 0.0f)
            {
                return false;
            }
            else if (lowSet)
            {
                from = low;
                to = low + size;
            }
            else if (highSet)
            {
                from = high - size;
                to = high;
            }
            else
            {
                from = at - size / 2.0f;
                to = at + size / 2.0f;
            }

            return true;
        }

        // Which side a point is on, across and up: 0 the low side, 1 the middle, 2 the high side.
        private static (int X, int Y) Side(FramePoint point)
        {
            var index = (int)point;
            return (index % 3, 2 - (index / 3));
        }

        private static float PointX(FramePoint point, float left, float right)
        {
            return left + (right - left) * Side(point).X / 2.0f;
        }

        private static float PointY(FramePoint point, float bottom, float top)
        {
            return bottom + (top - bottom) * Side(point).Y / 2.0f;
        }

        /// <summary>What the frame's own offsets and tie offsets are divided by when given to the game: its Scale, as the game multiplies them by it (seen), so the frame keeps its place; 1 for a scale too near 0 to divide by.</summary>
        internal float PlaceScale => scale >= MinPlaceScale ? scale : 1.0f;

        /// <summary>What the frame's own size is divided by when given to the game: 1, but a label's Scale, which sizes its text only.</summary>
        internal virtual float SizeScale => 1.0f;

        /// <summary>The smallest scale an offset is divided by: the game hides a frame at scale 0.00001, and a place divided by that is beyond what a float holds.</summary>
        private const float MinPlaceScale = 0.0001f;

        /// <summary>Gives the game the frame's points again, and its size when the size is divided by the scale, after the scale changed what they are divided by.</summary>
        private void Replace()
        {
            if (!foundInTemplate || PlacedByMap())
            {
                PlacePoints();
            }

            if (sized && this is Label)
            {
                GiveSize();
            }
        }

        /// <summary>Gives the game one tie, once the other frame is made.</summary>
        private void Tie(Tie tie)
        {
            var other = tie.Other != null ? tie.Other.handle : tie.Piece!.Handle;
            if (other != null)
            {
                FramesSystem.World.PlaceFrame(handle!, (int)tie.Point, other, (int)tie.OtherPoint, tie.X / PlaceScale, tie.Y / PlaceScale);
            }
        }

        /// <summary>Drops the ties and what it covers, and places the frame by its Anchor and Offset.</summary>
        private void UseAnchor()
        {
            ties = null;
            filled = null;
            if (handle != null)
            {
                PlacePoints();
            }
        }

        /// <summary>Keeps a size the map gave and gives it to the game; the sides it names are the map's from now on (unless 0), so a container leaves them be. This is the one way the map's size comes in; FitSize is the container's own. Does nothing once it has ended.</summary>
        private void Size(float newWidth, float newHeight, bool setsWidth, bool setsHeight)
        {
            if (HasEnded)
            {
                return;
            }

            if (setsWidth)
            {
                widthSet = newWidth != 0.0f;
            }

            if (setsHeight)
            {
                heightSet = newHeight != 0.0f;
            }

            width = newWidth;
            height = newHeight;
            sized = true;
            if (handle != null)
            {
                GiveSize();
            }

            Resized();
            FitContent();
            (Parent as Frame)?.ChildResized(this);
        }

        /// <summary>Gives a container the size it takes from what it lays out, on the sides the map did not set: it keeps it and gives it to the game, and tells the frames covering it and the container it is in. Does nothing when the size is the same, so a container that fits and one it is in cannot loop.</summary>
        internal void FitSize(float newWidth, float newHeight)
        {
            if (HasEnded || (newWidth == width && newHeight == height))
            {
                return;
            }

            width = newWidth;
            height = newHeight;
            sized = true;
            if (handle != null)
            {
                GiveSize();
            }

            Resized();
            (Parent as Frame)?.ChildResized(this);
        }

        /// <summary>The size a container with frames in it gives the game on a side its frames bring to 0: the game draws a container's frames at their template sizes only when the container has some size on both sides, and collapses them to nothing when one is 0 (seen 12-13, classic and Reforged: 0.02 by 0, 0 by 0.02, 0 by 0 and never sized collapsed them; 0.0001 by 0.0001 drew them whole).</summary>
        internal const float TinySize = 0.0001f;

        /// <summary>A side a container fits: what its frames bring, or TinySize when that is 0 and it has frames in it; 0 for an empty container.</summary>
        internal float Fitted(float brought, int frames)
        {
            return frames > 0 && brought <= 0.0f ? TinySize : brought;
        }

        /// <summary>Runs when the frame is given a size it did not have, or sets one of the map's: a container takes the size of what it lays out on the sides the map did not set. Nothing for most frames.</summary>
        internal virtual void FitContent()
        {
        }

        /// <summary>Runs when a frame in this one is added, ended or given a new size: a container fits itself to what it lays out.</summary>
        internal virtual void ChildResized(Frame child)
        {
            FitContent();
        }

        /// <summary>The frame whose size is this one's: itself, or the frame it covers, or the one that one covers. A kind that draws by its size reads it here, as the game reads a frame's size only some time after it is placed (seen 11-05).</summary>
        internal Frame SizedBy()
        {
            var size = this;
            while (!size.sized && size.filled != null)
            {
                size = size.filled;
            }

            return size;
        }

        /// <summary>Gives the game the frame's size, a side left at 0 as its template made it.</summary>
        private void GiveSize()
        {
            FramesSystem.World.SizeFrame(handle!, (width != 0.0f ? width : madeWidth) / SizeScale, (height != 0.0f ? height : madeHeight) / SizeScale);
        }

        /// <summary>Runs when the map gives the frame, one it is in or one it covers a new scale: a model view, whose model does not follow the scale of the frames it is in, scales it here. The frames in this one follow, and those covering it that set no size of their own.</summary>
        internal virtual void Rescaled()
        {
            foreach (var item in ChildrenNow())
            {
                if (item is Frame frame && !frame.HasEnded)
                {
                    frame.Rescaled();
                }
            }

            if (tiedHere == null)
            {
                return;
            }

            for (var i = 0; i < tiedHere.Count; i++)
            {
                var frame = tiedHere[i];
                if (frame.filled == this && !frame.sized && !frame.HasEnded && frame.Parent != this)
                {
                    frame.Rescaled();
                }
            }
        }

        /// <summary>Runs when the map gives the frame a new size, or the frame it covers one: a progress bar refills here, and the frames covering this one that set no size of their own follow.</summary>
        internal virtual void Resized()
        {
            if (tiedHere == null)
            {
                return;
            }

            for (var i = 0; i < tiedHere.Count; i++)
            {
                var frame = tiedHere[i];
                if (frame.filled == this && !frame.sized && !frame.HasEnded)
                {
                    frame.Resized();
                }
            }
        }
    }
}
