namespace Moonwell.Testing
{
    /// <summary>Cases that check a Row, Column or Grid whose size the map did not set: it takes the size of what it lays out, a size the map sets wins on its side, and it follows its frames.</summary>
    public static class ContainerSizeCases
    {
        /// <summary>A row with no size is the widths and gaps and its padding across by its tallest frame, given to the game; a child added later, sized later or ended changes it; an empty one has none.</summary>
        public static void RowFitsItself(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var row = Screen.Add(new Row { Gap = 0.01f, Padding = 0.02f }, Game.Instance);
            Expect.Near(0.0f, row.Width, "empty: no width");
            Expect.Near(0.0f, row.Height, "and no height");
            var first = row.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(0.14f, row.Width, "a frame and the padding at both ends");
            Expect.Near(0.04f, row.Height, "its height");
            Expect.Near(0.14f, frames.FrameOf(row.Handle!).Width, "given to the game");
            var second = row.Add(new Panel { Width = 0.05f, Height = 0.06f });
            Expect.Near(0.20f, row.Width, "two frames, a gap");
            Expect.Near(0.06f, row.Height, "the tallest");
            second.Width = 0.08f;
            Expect.Near(0.23f, row.Width, "a frame sized later");
            second.End();
            Expect.Near(0.14f, row.Width, "a frame ended");
            Expect.Near(0.04f, row.Height, "and the tallest again");
            row.Gap = 0.03f;
            first.Width = 0.2f;
            Expect.Near(0.24f, row.Width, "padding and one frame: the gap is between two");
            first.End();
            Expect.Near(0.0f, row.Width, "empty again");
        }

        /// <summary>A size the map sets wins on its side, and the other side is still taken; setting it back to 0 gives the side back to the frames.</summary>
        public static void RowKeepsTheMapsSize(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var row = Screen.Add(new Row { Width = 0.5f }, Game.Instance);
            row.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(0.5f, row.Width, "the map's width");
            Expect.Near(0.04f, row.Height, "the height from the frame");
            Expect.Near(0.5f, frames.FrameOf(row.Handle!).Width, "the game has the map's width");
            row.Width = 0.0f;
            Expect.Near(0.1f, row.Width, "a width set back to 0 is taken again");
            row.Height = 0.2f;
            row.Add(new Panel { Width = 0.1f, Height = 0.3f });
            Expect.Near(0.2f, row.Height, "the map's height too");
            Expect.Near(0.2f, row.Width, "the width follows");
        }

        /// <summary>A column with no size is the heights and gaps and its padding down by its widest frame.</summary>
        public static void ColumnFitsItself(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var column = Screen.Add(new Column { Gap = 0.01f, Padding = 0.02f }, Game.Instance);
            Expect.Near(0.0f, column.Height, "empty: no height");
            column.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(0.08f, column.Height, "a frame and the padding at both ends");
            Expect.Near(0.1f, column.Width, "its width");
            var late = column.Add(new Panel { Width = 0.15f, Height = 0.05f });
            Expect.Near(0.14f, column.Height, "a frame added later, a gap");
            Expect.Near(0.15f, column.Width, "the widest");
            Expect.Near(0.14f, frames.FrameOf(column.Handle!).Height, "given to the game");
            late.End();
            Expect.Near(0.08f, column.Height, "a frame ended");
            var set = Screen.Add(new Column { Height = 0.5f }, Game.Instance);
            set.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(0.5f, set.Height, "the map's height wins");
            Expect.Near(0.1f, set.Width, "and the width is taken");
        }

        /// <summary>A grid with no size is Columns cells across by the lines of cells its frames take, with gaps and padding; one the map sizes keeps it; an empty one has none.</summary>
        public static void GridFitsItself(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var grid = Screen.Add(new Grid { Columns = 2, CellWidth = 0.1f, CellHeight = 0.05f, Gap = 0.01f, Padding = 0.02f }, Game.Instance);
            Expect.Near(0.0f, grid.Width, "empty: no width");
            Expect.Near(0.0f, grid.Height, "and no height");
            grid.Add(new Panel { Width = 0.1f, Height = 0.05f });
            Expect.Near(0.25f, grid.Width, "two cells across and the padding");
            Expect.Near(0.09f, grid.Height, "one line");
            grid.Add(new Panel { Width = 0.1f, Height = 0.05f });
            Expect.Near(0.09f, grid.Height, "two frames fill the first line");
            var third = grid.Add(new Panel { Width = 0.1f, Height = 0.05f });
            Expect.Near(0.15f, grid.Height, "a third makes a second line");
            Expect.Near(0.15f, frames.FrameOf(grid.Handle!).Height, "given to the game");
            third.End();
            Expect.Near(0.09f, grid.Height, "ended: one line again");
            grid.CellHeight = 0.07f;
            Expect.Near(0.11f, grid.Height, "a new cell height");
            var set = Screen.Add(new Grid { Columns = 2, CellWidth = 0.1f, CellHeight = 0.05f, Width = 0.9f }, Game.Instance);
            set.Add(new Panel());
            Expect.Near(0.9f, set.Width, "the map's width wins");
            Expect.Near(0.05f, set.Height, "and the height is taken");
        }

        /// <summary>A grid of no size set takes the size of its lines again when Columns changes after frames were added, as Gap and Padding do.</summary>
        public static void GridFitsItselfAfterColumns(FakeWorld world)
        {
            FrameCases.Installed();
            var grid = Screen.Add(new Grid { CellWidth = 0.1f, CellHeight = 0.05f }, Game.Instance);
            grid.Add(new Panel { Width = 0.1f, Height = 0.05f });
            grid.Add(new Panel { Width = 0.1f, Height = 0.05f });
            Expect.Near(0.1f, grid.Width, "one column");
            Expect.Near(0.1f, grid.Height, "two lines");
            grid.Columns = 2;
            Expect.Near(0.2f, grid.Width, "two columns across");
            Expect.Near(0.05f, grid.Height, "one line");
        }

        /// <summary>A container in a container: the inner one's size reaches the outer one, which gives its own to the game; a frame covering the container follows.</summary>
        public static void ContainersNest(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var outer = Screen.Add(new Column(), Game.Instance);
            var inner = outer.Add(new Row());
            Expect.Near(0.0f, outer.Height, "both empty");
            inner.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(0.04f, outer.Height, "the inner row's height reaches the column");
            Expect.Near(0.1f, outer.Width, "and its width");
            var cover = Screen.Add(new Image(), Game.Instance);
            cover.Fill(outer);
            inner.Add(new Panel { Width = 0.1f, Height = 0.06f });
            Expect.Near(0.2f, outer.Width, "grown by a later frame");
            Expect.Near(0.2f, frames.FrameOf(outer.Handle!).Width, "given to the game");
            Expect.Same(outer, cover.SizedBy(), "a frame covering it is sized by it");
        }

        /// <summary>A size given through Add(child, x, y, width, height) is the map's: a row and a grid with content keep it.</summary>
        public static void SizeGivenByAddIsKept(FakeWorld world)
        {
            FrameCases.Installed();
            var host = Screen.Add(new Panel { Width = 1.0f, Height = 1.0f }, Game.Instance);
            var unit = 0.6f / Screen.DesignHeight;
            var row = host.Add(new Row(), 10.0f, 10.0f, 200.0f, 50.0f);
            row.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(200.0f * unit, row.Width, "the row keeps the width it was added with");
            Expect.Near(50.0f * unit, row.Height, "and the height");
            var grid = host.Add(new Grid { Columns = 2, CellWidth = 0.1f, CellHeight = 0.05f }, 10.0f, 80.0f, 300.0f, 120.0f);
            grid.Add(new Panel());
            Expect.Near(300.0f * unit, grid.Width, "the grid keeps its width");
            Expect.Near(120.0f * unit, grid.Height, "and its height");
        }

        /// <summary>A size tweened with SizeTo is the map's: read half way and at its end, a row and a grid with content hold it, and content added later does not take it back.</summary>
        public static void SizeToIsKept(FakeWorld world)
        {
            FrameCases.Installed();
            var row = Screen.Add(new Row(), Game.Instance);
            row.Add(new Panel { Width = 0.1f, Height = 0.04f });
            row.SizeTo(0.5f, 0.3f, 1.0f);
            world.Advance(0.5f);
            Expect.True(row.Width > 0.11f && row.Width < 0.49f, "half way across: " + row.Width);
            Expect.True(row.Height > 0.05f && row.Height < 0.29f, "half way down: " + row.Height);
            world.Advance(0.7f);
            Expect.Near(0.5f, row.Width, "at its end");
            Expect.Near(0.3f, row.Height, "and its height");
            row.Add(new Panel { Width = 0.2f, Height = 0.4f });
            Expect.Near(0.5f, row.Width, "a frame added later leaves it");
            var grid = Screen.Add(new Grid { Columns = 2, CellWidth = 0.1f, CellHeight = 0.05f }, Game.Instance);
            grid.Add(new Panel());
            grid.SizeTo(0.7f, 0.4f, 1.0f);
            world.Advance(0.5f);
            Expect.True(grid.Width > 0.21f && grid.Width < 0.69f, "the grid half way: " + grid.Width);
            world.Advance(0.7f);
            Expect.Near(0.7f, grid.Width, "the grid at its end");
            Expect.Near(0.4f, grid.Height, "and its height");
        }

        /// <summary>A container with frames in it that bring no size on a side gives the game 0.0001 there, as the game draws a container's frames whole only with some size on both sides (seen 12-13); no warning; an empty one is given none, and a side the frames size is exact.</summary>
        public static void FramesOfNoSizeGetATinySize(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var row = Screen.Add(new Row(), Game.Instance);
            Expect.Near(0.0f, frames.FrameOf(row.Handle!).Width, "empty: none given");
            row.Add(new Button());
            row.Add(new Button());
            Expect.Near(Frame.TinySize, row.Width, "a row of frames with no size: the tiny width");
            Expect.Near(Frame.TinySize, row.Height, "and height");
            Expect.Near(Frame.TinySize, frames.FrameOf(row.Handle!).Width, "given to the game");
            Expect.Near(Frame.TinySize, frames.FrameOf(row.Handle!).Height, "both sides");
            world.Advance(0.1f);
            Expect.True(!world.Logged.Exists(line => line.Contains("takes no")), "and nothing reported: " + string.Join(" | ", world.Logged));

            var gap = Screen.Add(new Row { Gap = 0.01f }, Game.Instance);
            gap.Add(new Button());
            gap.Add(new Button());
            Expect.Near(0.01f, gap.Width, "the gaps still count");
            Expect.Near(Frame.TinySize, gap.Height, "and a height of nothing is tiny");

            var width = Screen.Add(new Row { Width = 0.02f }, Game.Instance);
            width.Add(new Button());
            Expect.Near(0.02f, width.Width, "a width the map set stays");
            Expect.Near(Frame.TinySize, width.Height, "and the height is tiny");

            var column = Screen.Add(new Column(), Game.Instance);
            column.Add(new Button());
            Expect.Near(Frame.TinySize, column.Width, "a column too");
            var grid = Screen.Add(new Grid { Columns = 2 }, Game.Instance);
            grid.Add(new Button());
            Expect.Near(Frame.TinySize, grid.Width, "and a grid of no cells");

            var sized = Screen.Add(new Row(), Game.Instance);
            sized.Add(new Panel { Width = 0.1f, Height = 0.04f });
            Expect.Near(0.1f, sized.Width, "frames with a size give it exactly");
            sized.Add(new Button());
            Expect.Near(0.1f, sized.Width, "a frame of no size adds nothing");
        }
    }
}
