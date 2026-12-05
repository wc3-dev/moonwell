namespace Moonwell.Testing
{
    /// <summary>Cases that check floating text: made at a place or on a unit, played once, its fade, its end, and who sees it.</summary>
    public static class FloatingTextCases
    {
        /// <summary>A game component that holds texts, ended by the case.</summary>
        private sealed class Holder : GameComponent
        {
        }

        private static Unit NewFootman(FakeWorld world, out unit handle)
        {
            handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.PlaceUnit(handle, 100f, 50f);
            return Unit.Of(handle)!;
        }

        /// <summary>Create asks the game once for a text at the place, white, at World Editor's size 10, standing still and lasting.</summary>
        public static void Create(FakeWorld world)
        {
            var text = FloatingText.Create("Shop", 100f, 200f, Game.Instance);
            Expect.Equal(1, world.Texts.Count, "texts made");
            var made = world.Texts[0];
            Expect.Equal("Shop", made.Words, "the words");
            Expect.Near(0.023f, made.LetterHeight, "size 10 is the game's 0.023");
            Expect.Near(100f, made.X, "the x");
            Expect.Near(200f, made.Y, "the y");
            Expect.Near(0f, made.Height, "on the ground");
            Expect.Equal(255, made.Color![3], "opaque");
            Expect.Near(0f, made.YVelocity, "standing still");
            Expect.Equal("Shop", text.Text, "the words read back");
            Expect.Near(10f, text.Size, "size 10 unless set");
            Expect.Near(0f, text.Duration, "lasting unless set");
            world.Advance(10f);
            Expect.Equal(false, text.HasEnded, "still there");
        }

        /// <summary>Sets reach the game and read back: words, size, colour, height, place, speed and angle.</summary>
        public static void Sets(FakeWorld world)
        {
            var text = FloatingText.Create("a", 0f, 0f, Game.Instance);
            var made = world.Texts[0];
            text.Text = "b";
            text.Size = 20f;
            text.Color = new Color(255, 0, 0, 128);
            text.Height = 40f;
            text.PlaceAt(10f, 20f);
            text.Speed = 128f;
            text.Angle = 0f;
            Expect.Equal("b", made.Words, "the words");
            Expect.Near(0.046f, made.LetterHeight, "size 20");
            Expect.Equal(255, made.Color![0], "red");
            Expect.Equal(128, made.Color![3], "its alpha");
            Expect.Near(40f, made.Height, "the height");
            Expect.Near(10f, made.X, "the x");
            Expect.Near(0.071f, made.XVelocity, "128 a second east is Blizzard.j's 0.071");
            Expect.Near(0f, made.YVelocity, "none north");
            Expect.Near(128f, text.Speed, "the speed reads back");
            Expect.Equal(128, text.Color.A, "the colour reads back");
        }

        /// <summary>Pop rises 64 a second, stays opaque for 1 s, fades over the next, and ends at 2 s, once, in the game too.</summary>
        public static void Pop(FakeWorld world)
        {
            var before = Game.Instance.ChildCount;
            FloatingText.Pop("+25", 0f, 0f, Color.TooltipGold);
            var made = world.Texts[0];
            Expect.Near(64f * 0.071f / 128f, made.YVelocity, "rises 64 a second");
            Expect.Equal(Color.TooltipGold.R, made.Color![0], "its colour");
            world.Advance(1f);
            Expect.Equal(255, made.Color![3], "opaque for its first second");
            world.Advance(0.5f);
            Expect.True(made.Color![3] > 100 && made.Color![3] < 155, "half faded at 1.5 s: " + made.Color![3]);
            world.Advance(0.6f);
            Expect.Equal(true, made.Ended, "ended at 2 s");
            Expect.Equal(before, Game.Instance.ChildCount, "the text and its timer are gone");
        }

        /// <summary>A text's Duration counts from when it was made, its FadeOut is the end of it, and with no Duration nothing fades.</summary>
        public static void DurationAndFade(FakeWorld world)
        {
            var text = FloatingText.Create("a", 0f, 0f, Game.Instance);
            text.FadeOut = 1f;
            world.Advance(5f);
            Expect.Equal(255, world.Texts[0].Color![3], "no Duration, no fade");
            text.Duration = 8f;
            world.Advance(2.5f);
            Expect.True(world.Texts[0].Color![3] < 255, "fading in its last second");
            Expect.Equal(false, text.HasEnded, "not yet");
            world.Advance(0.6f);
            Expect.Equal(true, text.HasEnded, "ended 8 s after it was made");
        }

        /// <summary>A text ends with its scope, once in the game, and asks nothing after.</summary>
        public static void ScopeEnd(FakeWorld world)
        {
            var holder = Game.Instance.Add(new Holder());
            var text = FloatingText.Create("a", 0f, 0f, holder);
            text.Duration = 5f;
            holder.End();
            Expect.Equal(true, text.HasEnded, "ended with its scope");
            Expect.Equal(true, world.Texts[0].Ended, "ended in the game");
            text.Text = "b";
            world.Advance(6f);
            Expect.Equal("a", text.Text, "a set after the end does nothing");
        }

        /// <summary>A text made in a scope that has ended ends at once, and the game is not asked to make it.</summary>
        public static void EndedScope(FakeWorld world)
        {
            var holder = Game.Instance.Add(new Holder());
            holder.End();
            var text = FloatingText.Create("a", 0f, 0f, holder);
            Expect.Equal(true, text.HasEnded, "ended at once");
            Expect.Equal(0, world.Texts.Count, "texts made");
        }

        /// <summary>A unit's text is put over it and follows it; a speed does not move it off.</summary>
        public static void OnUnitFollows(FakeWorld world)
        {
            var footman = NewFootman(world, out var handle);
            var text = footman.AddText("Boss", Game.Instance);
            var made = world.Texts[0];
            Expect.Same(handle, made.Over, "over the unit");
            Expect.Near(100f, made.X, "where the unit is");
            text.Speed = 64f;
            Expect.Near(0f, made.YVelocity, "a text that follows does not drift");
            world.PlaceUnit(handle, 300f, 50f);
            world.Advance(0.1f);
            Expect.Near(300f, made.X, "followed the unit");
            Expect.Same(footman, text.Unit, "its unit");
            footman.Remove();
        }

        /// <summary>A unit's text shows only while this machine's player sees the unit; a Pop is checked when it is made.</summary>
        public static void HiddenFromUnseen(FakeWorld world)
        {
            var footman = NewFootman(world, out var handle);
            world.Unseen.Add(handle);
            footman.AddText("Boss", Game.Instance);
            footman.PopText("-25", Color.Red);
            Expect.Equal(false, world.Texts[0].Shown, "the label is hidden");
            Expect.Equal(false, world.Texts[1].Shown, "the pop is hidden");
            world.Unseen.Clear();
            world.Advance(0.1f);
            Expect.Equal(true, world.Texts[0].Shown, "the label shows once the unit is seen");
            Expect.Equal(false, world.Texts[1].Shown, "the pop was checked when made");
            Expect.Near(64f * 0.071f / 128f, world.Texts[1].YVelocity, "the pop rises");
            footman.Remove();
        }

        /// <summary>A unit's held text is hidden while the unit is inside a transport and shows again when it comes out, though the map reads no Transport.</summary>
        public static void HiddenInTransport(FakeWorld world)
        {
            var footman = NewFootman(world, out var handle);
            var transport = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            footman.AddText("Peon", Game.Instance);
            world.Load(handle, transport);
            world.Advance(0.1f);
            Expect.Equal(false, world.Texts[0].Shown, "hidden while loaded");
            world.LetOut(handle);
            world.Advance(0.1f);
            Expect.Equal(true, world.Texts[0].Shown, "shows again once out");
            footman.Remove();
        }

        /// <summary>A unit's text ends with the unit, once, and nothing is made on a unit that is gone.</summary>
        public static void EndsWithUnit(FakeWorld world)
        {
            var footman = NewFootman(world, out var handle);
            var text = footman.AddText("Boss", Game.Instance);
            footman.Remove();
            Expect.Equal(true, text.HasEnded, "ended with the unit");
            Expect.Equal(true, world.Texts[0].Ended, "ended in the game");
            var late = footman.AddText("Boss", Game.Instance);
            footman.PopText("-1");
            Expect.Equal(true, late.HasEnded, "ended at once on a gone unit");
            Expect.Equal(1, world.Texts.Count, "nothing made on a gone unit");
        }

        /// <summary>A text shown to another player is not made on this machine, and ends at its Duration on every machine.</summary>
        public static void ShownTo(FakeWorld world)
        {
            world.LocalSlot = 0;
            var theirs = FloatingText.Create("a", 0f, 0f, Game.Instance, shownTo: Player.Two);
            theirs.Duration = 1f;
            theirs.Text = "b";
            FloatingText.Pop("+1", 0f, 0f, shownTo: Player.Two);
            Expect.Equal(0, world.Texts.Count, "nothing made for another player");
            Expect.Equal("b", theirs.Text, "reads what was set");
            Expect.Equal(true, theirs.IsShownTo(Player.Two), "shown to its player");
            Expect.Equal(false, theirs.IsShownTo(Player.One), "not to another");
            FloatingText.Create("c", 0f, 0f, Game.Instance, shownTo: Player.One);
            Expect.Equal(1, world.Texts.Count, "made for this machine's player");
            world.Advance(1.1f);
            Expect.Equal(true, theirs.HasEnded, "ended at its Duration");
        }

        /// <summary>SetVisible hides a text made for everyone from one player and shows it again, by that machine's call alone; IsVisibleTo reads the same on every machine, and a text shown to one player stays hidden from the rest.</summary>
        public static void SetVisible(FakeWorld world)
        {
            world.LocalSlot = 0;
            var text = FloatingText.Create("a", 0f, 0f, Game.Instance);
            var made = world.Texts[0];
            Expect.Equal(true, text.IsVisibleTo(Player.One), "visible to all at first");
            Expect.Equal(true, text.IsVisibleTo(Player.Two), "visible to the other too");
            text.SetVisible(Player.Two, false);
            Expect.Equal(true, made.Shown, "another player's change does not touch this machine");
            Expect.Equal(false, text.IsVisibleTo(Player.Two), "hidden from the other");
            Expect.Equal(true, text.IsVisibleTo(Player.One), "still visible to this one");
            text.SetVisible(Player.One, false);
            Expect.Equal(false, made.Shown, "hidden on this machine");
            Expect.Equal(false, text.IsVisibleTo(Player.One), "hidden from this player");
            text.Text = "b";
            text.Color = new Color(255, 0, 0, 128);
            text.Duration = 5f;
            world.Advance(1f);
            Expect.Equal(false, made.Shown, "staying hidden through writes, colour and steps");
            text.SetVisible(Player.One, true);
            Expect.Equal(true, made.Shown, "shown again");
            Expect.Equal(true, text.IsVisibleTo(Player.One), "visible again");

            var theirs = FloatingText.Create("c", 0f, 0f, Game.Instance, shownTo: Player.Two);
            theirs.SetVisible(Player.Two, true);
            Expect.Equal(false, theirs.IsVisibleTo(Player.One), "a text for one player is not made visible to another");
            Expect.Equal(true, theirs.IsVisibleTo(Player.Two), "visible to its player");
            theirs.SetVisible(Player.Two, false);
            Expect.Equal(false, theirs.IsVisibleTo(Player.Two), "hidden from its player");
            Expect.Equal(1, world.Texts.Count, "no text made for another machine");
            text.End();
            text.SetVisible(Player.One, false);
            Expect.Equal(true, world.Texts[0].Ended, "ended");
        }

        /// <summary>A text on a unit hidden from a player stays hidden when the unit comes into sight, and shows only when it is both visible to the player and the unit is seen.</summary>
        public static void SetVisibleOnUnit(FakeWorld world)
        {
            world.LocalSlot = 0;
            var footman = NewFootman(world, out var handle);
            var text = footman.AddText("Boss", Game.Instance);
            var made = world.Texts[0];
            text.SetVisible(Player.One, false);
            Expect.Equal(false, made.Shown, "hidden");
            world.Advance(0.1f);
            Expect.Equal(false, made.Shown, "a unit in sight does not show it");
            world.Unseen.Add(handle);
            world.Advance(0.1f);
            text.SetVisible(Player.One, true);
            Expect.Equal(false, made.Shown, "visible to the player, but the unit is unseen");
            world.Unseen.Clear();
            world.Advance(0.1f);
            Expect.Equal(true, made.Shown, "both, so shown");
            footman.Remove();
        }

        /// <summary>A text hidden on this machine is given alpha 0 by the game, stays at 0 through the fade's steps and through colour changes, and gets its faded alpha back when it shows; a text hidden by its unit's sight does the same.</summary>
        public static void HiddenAlpha(FakeWorld world)
        {
            world.LocalSlot = 0;
            var text = FloatingText.Create("a", 0f, 0f, Game.Instance);
            var made = world.Texts[0];
            text.Color = new Color(255, 0, 0, 200);
            text.FadeOut = 2f;
            text.Duration = 10f;
            Expect.Equal(200, made.Color![3], "full alpha while shown");
            text.SetVisible(Player.Two, false);
            Expect.Equal(200, made.Color![3], "another player's hiding does not touch it");
            text.SetVisible(Player.One, false);
            Expect.Equal(0, made.Color![3], "alpha 0 when hidden here");
            Expect.Equal(255, made.Color![0], "its colour kept");
            world.Advance(9f);
            Expect.Equal(0, made.Color![3], "a fade tick while hidden gives no alpha");
            text.Color = new Color(0, 255, 0, 100);
            Expect.Equal(0, made.Color![3], "a new colour while hidden gives no alpha");
            Expect.Equal(255, made.Color![1], "the new colour is kept");
            text.SetVisible(Player.One, true);
            Expect.True(made.Color![3] > 0 && made.Color![3] < 100, "shown again with the faded alpha");
            Expect.Equal(true, made.Shown, "shown");
            text.End();

            var footman = NewFootman(world, out var handle);
            var on = footman.AddText("Boss", Game.Instance);
            var onMade = world.Texts[world.Texts.Count - 1];
            Expect.Equal(255, onMade.Color![3], "full alpha in sight");
            world.Unseen.Add(handle);
            world.Advance(0.1f);
            Expect.Equal(false, onMade.Shown, "hidden out of sight");
            Expect.Equal(0, onMade.Color![3], "alpha 0 out of sight");
            world.Unseen.Clear();
            world.Advance(0.1f);
            Expect.Equal(true, onMade.Shown, "shown in sight");
            Expect.Equal(255, onMade.Color![3], "its alpha back");
            footman.Remove();
        }

        /// <summary>An Effect is drawn on the words from when it is set and redrawn by itself: Text reads the words, the colour's red, green and blue are not drawn while it runs, its alpha is, and null draws the words in their colour again. Ended, the text and the redraws' timer are gone.</summary>
        public static void Effect(FakeWorld world)
        {
            var before = Game.Instance.ChildCount;
            var text = FloatingText.Create("abc", 0f, 0f, Game.Instance);
            text.Color = new Color(255, 0, 0, 128);
            var made = world.Texts[0];
            world.Advance(1f);
            var since = Game.Time;
            text.Effect = TextEffect.Rainbow();
            Expect.Equal(Text.Rainbow("abc", 0f), made.Words, "drawn from its start");
            Expect.Equal(255, made.Color![1], "white under the effect");
            Expect.Equal(128, made.Color![3], "its alpha kept");
            world.Advance(0.5f);
            Expect.Equal(Text.Rainbow("abc", -(Game.Time - since) / 2f), made.Words, "redrawn by itself");
            Expect.Equal("abc", text.Text, "Text reads the words");
            text.Text = "xyz";
            Expect.Equal(Text.Rainbow("xyz", -(Game.Time - since) / 2f), made.Words, "new words take it");
            text.Effect = null;
            Expect.Equal("xyz", made.Words, "plain again");
            Expect.Equal(0, made.Color![1], "red again");
            text.Effect = TextEffect.Rainbow();
            text.End();
            world.Advance(0.1f);
            Expect.Equal(before, Game.Instance.ChildCount, "the text and the redraws' timer are gone");
        }
    }
}
