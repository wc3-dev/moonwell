namespace Moonwell.Testing
{
    /// <summary>Cases for the kit's minimap cluster (J68).</summary>
    public static class KitClusterCases
    {
        /// <summary>A cluster followed before it is added puts the player's minimap on its area once added, scaled to fit, with the theme's border as the minimap's own child; the map's border texture wins over a new theme's.</summary>
        public static void PlacesMinimap(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = frames.GameFrames["MiniMapFrame"];
            var cluster = new MinimapCluster();
            cluster.Follow(Player.One);
            Expect.True(cluster.border == null, "nothing placed before it is added");
            Screen.Add(cluster, Game.Instance, Player.One);
            world.Advance(0.06f);
            Expect.Near(0.138f / 0.139375f, minimap.Scale, "scaled to fit the area");
            Expect.Same(frames.FrameOf(cluster.MapArea.Handle!), Tied(minimap), "tied to the area");
            var border = frames.FrameOf(cluster.border!.Handle!);
            Expect.Same(minimap, border.Parent, "the border is the minimap's child, so it draws over the map");
            Expect.Equal(true, border.Wide, "given its parent once the minimap was moved, so it draws past the 4:3 middle");
            Expect.Equal(2, border.Points.Count, "stretched between two corners");
            Expect.Same(minimap, Tied(border), "of the minimap");
            Expect.Equal(@"MoonwellKit\MinimapBorder.blp", border.Texture, "the theme's border");
            cluster.Theme = new Theme { MinimapBorder = "Ring.blp" };
            Expect.Equal("Ring.blp", border.Texture, "another theme's");
            cluster.BorderTexture = "Mine.blp";
            cluster.Theme = new Theme();
            Expect.Equal("Mine.blp", border.Texture, "the map's own is kept");
            cluster.MapArea.Width = 0.069f;
            world.Advance(1.05f);
            Expect.Near(0.069f / 0.139375f, minimap.Scale, "fits the area's new size within a second");
        }

        /// <summary>After a saved game's load, which makes the border again before the minimap is moved, the border is given its parent and its points again, so it is not squashed at the 4:3 edge.</summary>
        public static void AfterLoad(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var cluster = Screen.Add(new MinimapCluster(), Game.Instance, Player.One);
            cluster.Follow(Player.One);
            var before = cluster.border!.Handle;
            frames.Load();
            Inbound.GameLoaded();
            world.Advance(0.06f);
            Expect.True(cluster.border.Handle != null && cluster.border.Handle != before, "the border made again");
            var minimap = frames.GameFrames["MiniMapFrame"];
            var border = frames.FrameOf(cluster.border.Handle!);
            Expect.Same(minimap, border.Parent, "under the minimap");
            Expect.Equal(true, border.Wide, "given its parent after the minimap was moved");
            Expect.Equal(2, border.Points.Count, "tied again, two corners");
            Expect.Same(frames.FrameOf(cluster.MapArea.Handle!), Tied(minimap), "the minimap on the area again");
        }

        /// <summary>After a letterbox, the border over the minimap has its own opacity, here one no map can set, and the cluster's other frames, under the screen's root, kept theirs through it.</summary>
        public static void AfterLetterbox(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var cluster = Screen.Add(new MinimapCluster { Alpha = 200 }, Game.Instance, Player.One);
            cluster.Follow(Player.One);
            cluster.border!.Alpha = 90;
            var cine = Cinematic.Play(c => Scene(), Game.Instance);
            world.Advance(1.5f);
            Expect.Equal(0, frames.FrameOf(cluster.border.Handle!).Alpha, "the border gone with the minimap");
            Expect.Equal(200, frames.FrameOf(cluster.Handle!).Alpha, "not the cluster");
            world.Advance(0.6f);
            Expect.Equal(true, cine.HasEnded, "the scene over");
            world.Advance(0.2f);
            Expect.Equal(false, frames.FrameOf(cluster.border.Handle!).Shown, "the border hidden while the HUD fades back");
            Expect.Equal(true, frames.FrameOf(cluster.Handle!).Shown, "not the cluster");
            world.Advance(1.4f);
            Expect.Equal(90, frames.FrameOf(cluster.border.Handle!).Alpha, "the border as set");
            Expect.Equal(true, frames.ReadsShown(frames.FrameOf(cluster.border.Handle!)), "and shown again");
        }

        private static System.Collections.Generic.IEnumerable<Wait> Scene()
        {
            yield return Wait.Seconds(2f);
        }

        /// <summary>The texts follow the player's gold, lumber and food by themselves, and are empty when no one is followed.</summary>
        public static void FollowsResources(FakeWorld world)
        {
            world.LocalSlot = 0;
            FrameCases.Installed();
            var cluster = Screen.Add(new MinimapCluster(), Game.Instance, Player.One);
            Player.One.Gold = 500;
            Player.One.Lumber = 150;
            Player.One.FoodUsed = 5;
            Player.One.FoodCap = 12;
            cluster.Follow(Player.One);
            Expect.Equal("500 150 5/12", Texts(cluster), "at once");
            Player.One.Gold = 480;
            Player.One.Lumber = 160;
            Player.One.FoodUsed = 7;
            world.Advance(0.06f);
            Expect.Equal("480 160 7/12", Texts(cluster), "as they change");
            Player.One.FoodCap = 22;
            world.Advance(0.06f);
            Expect.Equal("480 160 7/22", Texts(cluster), "the food given alone");
            cluster.Follow(null);
            Expect.Equal("  ", Texts(cluster), "empty for no one");
            Player.One.Gold = 10;
            world.Advance(0.06f);
            Expect.Equal("  ", Texts(cluster), "and no longer read");
            cluster.Follow(Player.One);
            Expect.Equal("10 160 7/22", Texts(cluster), "followed again");
            cluster.End();
            Player.One.Gold = 20;
            world.Advance(0.06f);
            Expect.True(!cluster.ticking, "an ended cluster reads nothing");
        }

        /// <summary>The minimap shows and hides with the cluster and what it is inside, and shows over a HUD hidden before or after; the border ends with the cluster.</summary>
        public static void ShowsMinimap(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = frames.GameFrames["MiniMapFrame"];
            var ui = Player.One.GameUi();
            ui.Visible = false;
            var holder = Screen.Add(new Panel { Template = "" }, Game.Instance, Player.One);
            var cluster = holder.Add(new MinimapCluster());
            cluster.Follow(Player.One);
            Expect.True(ui.Shows(ui.Minimap), "over a HUD hidden before");
            ui.Visible = true;
            ui.Visible = false;
            Expect.True(!ui.Shows(ui.Minimap), "hidden with the HUD again");
            world.Advance(0.06f);
            Expect.True(ui.Shows(ui.Minimap), "and back a moment later");
            holder.Visible = false;
            world.Advance(0.06f);
            Expect.Equal(false, ui.Minimap.Visible, "hidden with the frame it is in");
            Expect.Equal(false, minimap.Shown, "in the game");
            holder.Visible = true;
            world.Advance(0.06f);
            Expect.Equal(true, minimap.Shown, "shown with it");
            var border = cluster.border!;
            cluster.End();
            Expect.True(border.HasEnded, "the border ends with the cluster");
            Expect.Equal(true, minimap.Shown, "the minimap stays");
        }

        /// <summary>Another player's cluster touches nothing on this machine; followed by another player, the border is made again for them.</summary>
        public static void OtherPlayer(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var minimap = frames.GameFrames["MiniMapFrame"];
            var cluster = Screen.Add(new MinimapCluster(), Game.Instance, Player.Two);
            cluster.Follow(Player.Two);
            world.Advance(0.06f);
            Expect.Equal(0, minimap.Points.Count, "this machine's minimap is left alone");
            Expect.Equal(false, frames.FrameOf(cluster.border!.Handle!).Shown, "the border hidden here");
            var first = cluster.border;
            cluster.Follow(Player.One);
            Expect.True(first.HasEnded && cluster.border != first, "a new border");
            Expect.Equal(1, minimap.Points.Count, "player one's minimap placed");
        }

        /// <summary>What a frame's first point is tied to; null at the machine where it has none.</summary>
        private static FakeFrame? Tied(FakeFrame frame)
        {
            return frame.Points.Count > 0 ? frame.Points[0].Other : null;
        }

        private static string Texts(MinimapCluster cluster)
        {
            return cluster.GoldLabel.Text + " " + cluster.LumberLabel.Text + " " + cluster.FoodLabel.Text;
        }
    }
}
