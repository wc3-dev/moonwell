using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for the kit's TreeView (J89), and what a TalentWindow built on it opens up (J110): its lines, its tooltips from the map and its insets.</summary>
    public static class KitTreeCases
    {
        private const int Click = 1;

        private sealed class Root : Talent
        {
            public Root()
            {
                Name = "Root";
                MaxRank = 2;
                Column = 1;
            }
        }

        private sealed class Branch : Talent
        {
            public Branch()
            {
                Name = "Branch";
                Row = 1;
                Needs<Root>(2);
            }
        }

        private sealed class FireRoot : Talent
        {
            public FireRoot()
            {
                Name = "Fire Root";
                Tree = "Fire";
            }
        }

        private sealed class FrostBranch : Talent
        {
            public FrostBranch()
            {
                Name = "Frost Branch";
                Tree = "Frost";
                Row = 2;
                Needs<FireRoot>();
            }
        }

        private static void ClickOn(FakeFramesWorld frames, Frame frame)
        {
            frames.Fire(frames.FrameOf(frame.MouseHandle!), Click, 0);
        }

        private static void Place(float x, float y, float width, float height, Image line, string what)
        {
            Expect.Near(x, line.Offset.X, what + ": x");
            Expect.Near(-y, line.Offset.Y, what + ": y");
            Expect.Near(width, line.Width, what + ": width");
            Expect.Near(height, line.Height, what + ": height");
            Expect.True(line.Visible, what + ": shown");
        }

        private static void At(float x, float y, TreeItem item, string what)
        {
            Expect.Equal(1, item.ties!.Count, what + ": one point");
            Expect.Near(x, item.ties[0].X, what + ": x");
            Expect.Near(-y, item.ties[0].Y, what + ": y");
        }

        /// <summary>A tree places its items by tier and column with its padding, gaps and foot, and sizes itself to them, again when one of them, or an item's tier or column, is set, or an item ends.</summary>
        public static void Lays(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var tree = Screen.Add(new TreeView(), Game.Instance);
            Expect.Near(0.04f, tree.Width, "an empty tree is one item wide");
            Expect.Near(0.04f, tree.Height, "and one high");
            var a = tree.Add(new TreeItem { Icon = "a.blp", Column = 1 });
            var b = tree.Add(new TreeItem { Icon = "b.blp", Tier = 2, Column = -1 });
            Expect.Equal(0, b.Column, "a column is never less than 0");
            Expect.Equal(2, tree.Items.Count, "two items");
            At(0.052f, 0.0f, a, "the first");
            At(0.0f, 0.104f, b, "the second");
            Expect.Near(0.04f, frames.FrameOf(a.Handle!).Width, "the tree sizes its items");
            Expect.Near(0.092f, tree.Width, "two columns wide");
            Expect.Near(0.144f, tree.Height, "three tiers high, the empty one kept");
            tree.ItemSize = 0.03f;
            tree.ColumnGap = 0.05f;
            tree.TierGap = 0.01f;
            tree.Foot = 0.02f;
            tree.Padding = 0.005f;
            At(0.085f, 0.005f, a, "the first, laid again");
            At(0.005f, 0.125f, b, "the second, laid again");
            Expect.Near(0.12f, tree.Width, "two columns and the padding");
            Expect.Near(0.18f, tree.Height, "three tiers with their feet, two gaps and the padding");
            b.Tier = 1;
            At(0.005f, 0.065f, b, "moved up a tier");
            Expect.Near(0.12f, tree.Height, "two tiers");
            a.End();
            Expect.Equal(1, tree.Items.Count, "an ended item is out");
            At(0.005f, 0.065f, b, "the other stays");
            Expect.Near(0.04f, tree.Width, "one column");
        }

        /// <summary>A tree draws a line from each item needed: straight down a column, down, across and down to another, across to one beside it; whichever is added first, from under the foot, and none to one that has ended or is in another tree. The lines lie under the items.</summary>
        public static void Lines(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var tree = Screen.Add(new TreeView { Foot = 0.02f }, Game.Instance);
            var other = Screen.Add(new TreeView(), Game.Instance);
            var top = new TreeItem();
            var below = tree.Add(new TreeItem { Tier = 1, Needs = new List<TreeItem> { top } });
            Expect.Equal(0, tree.lineCount, "no line from an item not added yet");
            tree.Add(top);
            Expect.Equal(1, tree.lineCount, "a line once it is");
            Place(0.019f, 0.06f, 0.002f, 0.012f, tree.lines[0], "straight down, from under the foot");
            below.Column = 1;
            Expect.Equal(3, tree.lineCount, "three lines to another column");
            Place(0.019f, 0.06f, 0.002f, 0.006f, tree.lines[0], "down");
            Place(0.019f, 0.065f, 0.054f, 0.002f, tree.lines[1], "across");
            Place(0.071f, 0.066f, 0.002f, 0.006f, tree.lines[2], "and down");
            below.Tier = 0;
            Expect.Equal(1, tree.lineCount, "one line to the item beside it");
            Place(0.04f, 0.019f, 0.012f, 0.002f, tree.lines[0], "across");
            Expect.True(!tree.lines[1].Visible && !tree.lines[2].Visible, "the lines left over are hidden");
            var elsewhere = other.Add(new TreeItem());
            below.Needs = new List<TreeItem> { elsewhere, below };
            Expect.Equal(0, tree.lineCount, "none to another tree's item, nor to itself");
            Expect.True(!tree.lines[0].Visible, "and the old one hidden");
            below.Needs = new List<TreeItem> { top };
            top.End();
            Expect.Equal(0, tree.lineCount, "none to an ended item");
            var parent = frames.FrameOf(tree.lineLayer.Handle!);
            Expect.True(frames.FrameOf(tree.lines[0].Handle!).Parent == parent, "the lines on their layer");
            Expect.True(frames.FrameOf(tree.Handle!).Children.IndexOf(parent) < frames.FrameOf(tree.Handle!).Children.IndexOf(frames.FrameOf(below.Handle!)), "which is made before the items, so it lies under them");
        }

        /// <summary>A tree's lines take its theme's texture, an item's lines its own when it has one, and a width of 0 draws none; the clicks, the greying and what is on an item are the map's.</summary>
        public static void Marks(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var tree = Screen.Add(new TreeView { Theme = new Theme { TreeLine = "ink.blp" } }, Game.Instance);
            var top = tree.Add(new TreeItem { Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp" });
            var below = tree.Add(new TreeItem { Tier = 1, Needs = new List<TreeItem> { top } });
            Expect.Equal("ink.blp", frames.FrameOf(tree.lines[0].Handle!).Texture, "the theme's line");
            below.LineTexture = "done.blp";
            Expect.Equal("done.blp", frames.FrameOf(tree.lines[0].Handle!).Texture, "the item's own");
            below.LineTexture = "";
            tree.Theme = new Theme { TreeLine = "chalk.blp" };
            Expect.Equal("chalk.blp", frames.FrameOf(tree.lines[0].Handle!).Texture, "another theme's");
            tree.LineWidth = 0.0f;
            Expect.True(!tree.lines[0].Visible, "no width, no line");
            tree.LineWidth = 0.004f;
            Place(0.018f, 0.04f, 0.004f, 0.012f, tree.lines[0], "a wider line");
            var picked = 0;
            below.Clicked += who => picked++;
            ClickOn(frames, below);
            Expect.Equal(1, picked, "a click is the map's, whatever the item needs");
            top.Enabled = false;
            Expect.Equal(@"ReplaceableTextures\CommandButtonsDisabled\DISBTNSteelMelee.blp", frames.FrameOf(top.iconFrame!).Texture, "greyed by the map");
            var cost = below.Add(new Label { Text = "150 gold" });
            Expect.True(frames.FrameOf(cost.Handle!).Parent == frames.FrameOf(below.Handle!), "a label on its item");
        }

        /// <summary>A talent window draws a line from what a talent needs, whichever is added first, and none between two tabs.</summary>
        public static void TalentLines(FakeWorld world)
        {
            FrameCases.Installed();
            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true))!;
            var window = Screen.Add(new TalentWindow(hero), Game.Instance, shownTo: Player.One);
            window.Add(() => new Branch());
            Expect.Equal(0, window.views[0].lineCount, "what it needs is not in the window yet");
            window.Add(() => new Root());
            Expect.Equal(3, window.views[0].lineCount, "down, across and down");
            Expect.Same(window.buttons[1], window.buttons[0].Needs[0], "from Root");
            At(0.0f, 0.052f, window.buttons[0], "Branch at row 1");
            At(0.052f, 0.0f, window.buttons[1], "Root at column 1");
            var wow = new Theme { TreeLine = "wow-line.blp" };
            window.Theme = wow;
            Expect.Equal("wow-line.blp", window.views[0].lines[0].Texture, "the lines in the window's theme");
            var tabbed = Screen.Add(new TalentWindow(hero), Game.Instance, shownTo: Player.One);
            tabbed.Add(() => new FireRoot());
            tabbed.Add(() => new FrostBranch());
            Expect.Equal(2, tabbed.views.Count, "a view a tree");
            Expect.Equal(0, tabbed.views[0].lineCount + tabbed.views[1].lineCount, "no line between tabs");
        }

        /// <summary>A talent window's TooltipFor makes each talent's tooltip with its rank, again when the rank, its row or its need changes and not else; a throw is reported, and null brings the window's own back, in its theme.</summary>
        public static void TalentTooltips(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true))!;
            var window = Screen.Add(new TalentWindow(hero), Game.Instance, shownTo: Player.One);
            window.PointsPerRow = 1;
            window.Add(() => new Root());
            window.Add(() => new Branch());
            var asked = new List<string>();
            window.TooltipFor = (talent, rank) =>
            {
                asked.Add(talent.Name + " " + rank);
                return new Tooltip { Text = talent.Name + " at " + rank };
            };
            Expect.Equal("Root 0, Branch 0", string.Join(", ", asked), "made as it is set");
            Expect.Equal("Root at 0", window.buttons[0].Tooltip!.Text, "in place of the window's");
            var first = window.buttons[0].Tooltip!;
            asked.Clear();
            window.Points = 3;
            Expect.Equal("", string.Join(", ", asked), "not for the points");
            ClickOn(frames, window.buttons[0]);
            Expect.Equal("Root 1, Branch 0", string.Join(", ", asked), "for the rank learned, and the row it opens");
            Expect.Equal("Root at 1", window.buttons[0].Tooltip!.Text, "at the new rank");
            Expect.True(first.HasEnded, "the one before ended");
            asked.Clear();
            ClickOn(frames, window.buttons[0]);
            Expect.Equal("Root 2, Branch 0", string.Join(", ", asked), "and for the need met");
            asked.Clear();
            window.Theme = new Theme { Window = "Other" };
            Expect.Equal("Root 2, Branch 0", string.Join(", ", asked), "and for a new theme");
            var before = world.Printed.Count;
            window.TooltipFor = (talent, rank) => throw new InvalidOperationException("no tip");
            Expect.True(world.Printed.Count > before, "a throw is reported");
            Expect.Equal("Root at 2", window.buttons[0].Tooltip!.Text, "and the tooltip before stays");
            window.TooltipFor = null;
            var own = (RichTooltip)window.buttons[0].Tooltip!;
            Expect.Equal("Root", own.Title, "the window's own back");
            Expect.Equal("Other", own.Template, "in the window's theme");
        }

        /// <summary>A talent window is sized to its talents and its insets: the game's window's unless set, the points' line and the tabs in from them too.</summary>
        public static void TalentInsets(FakeWorld world)
        {
            FrameCases.Installed();
            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true))!;
            var window = Screen.Add(new TalentWindow(hero), Game.Instance, shownTo: Player.One);
            window.Add(() => new Root());
            window.Add(() => new Branch());
            Expect.Near(0.142f, window.Width, "two columns and the game's insets, as before");
            Expect.Near(0.191f, window.Height, "two rows, the gap, the points' line and the insets, as before");
            Expect.Near(0.025f, window.views[0].Offset.X, "the talents in from the left");
            Expect.Near(-0.044f, window.views[0].Offset.Y, "and below the title");
            window.TopLeftInset = new Vector2(0.06f, 0.08f);
            window.BottomRightInset = new Vector2(0.01f, 0.02f);
            Expect.Near(0.06f, window.views[0].Offset.X, "the map's inset");
            Expect.Near(-0.08f, window.views[0].Offset.Y, "and down");
            Expect.Near(0.162f, window.Width, "the width from them");
            Expect.Near(0.222f, window.Height, "and the height");
            Expect.Near(0.06f, window.pointsLabel.Offset.X, "the points under the talents");
            Expect.Near(0.02f, window.pointsLabel.Offset.Y, "above the bottom inset");
            var tabbed = Screen.Add(new TalentWindow(hero) { TopLeftInset = new Vector2(0.06f, 0.08f) }, Game.Instance, shownTo: Player.One);
            tabbed.Add(() => new FireRoot());
            tabbed.Add(() => new FrostBranch());
            Expect.Near(0.06f, tabbed.tabs!.Offset.X, "the tabs in from the left");
            Expect.Near(-0.08f, tabbed.tabs.Offset.Y, "and down");
            Expect.Near(0.164f, tabbed.tabs.Width, "as wide as the two tab buttons");
            Expect.Near(0.249f, tabbed.Width, "and the window from them");
            Expect.Near(0.313f, tabbed.Height, "three rows under the tab buttons");
        }
    }
}
