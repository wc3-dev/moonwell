namespace Moonwell.Testing
{
    /// <summary>Cases for a player's camera pans from the core runtime, with no input package.</summary>
    public static class CameraPanCases
    {
        /// <summary>PanCamera without seconds is the game's own glide, with seconds a timed pan; each is recorded for its own player.</summary>
        public static void PlayerPans(FakeWorld world)
        {
            Player.One.PanCamera(10f, 20f);
            Player.Two.PanCamera(30f, 40f, 2.5f);
            Player.One.PanCamera(5f, 6f);
            Player.Two.PanCamera(7f, 8f, 0f);
            var pans = world.CameraPans;
            Expect.Equal(4, pans.Count, "the number of pans");
            Expect.True(pans[0].Player == Player.One.Handle, "pan 1 player");
            Expect.True(!pans[0].Timed, "pan 1 is the game's own glide");
            Expect.Near(10f, pans[0].X, "pan 1 x");
            Expect.Near(20f, pans[0].Y, "pan 1 y");
            Expect.True(pans[1].Player == Player.Two.Handle, "pan 2 player");
            Expect.True(pans[1].Timed, "pan 2 is timed");
            Expect.Near(30f, pans[1].X, "pan 2 x");
            Expect.Near(40f, pans[1].Y, "pan 2 y");
            Expect.Near(2.5f, pans[1].Seconds, "pan 2 seconds");
            Expect.True(!pans[2].Timed && pans[2].Player == Player.One.Handle, "pan 3 glide, player one");
            Expect.Near(5f, pans[2].X, "pan 3 x");
            Expect.Near(6f, pans[2].Y, "pan 3 y");
            Expect.True(pans[3].Timed && pans[3].Seconds == 0f, "pan 4 is timed, at once");
            Expect.Near(8f, pans[3].Y, "pan 4 y");
        }
    }
}
