# Input and frames

[Guide](../guide.md)

## Mouse, keyboard and camera

Add the `Moonwell.Input` package (the template's `.csproj` has the line, commented) for each player's mouse, keyboard and
camera.
A map that never names `Mouse` or `IMouseWatch` listens to no mouse event. One that never reads a mouse's `X`, `Y`,
`Position` or `HasPosition` and writes no `OnMouseMoved` listens to presses and releases only, not to the moves, which
are synced events, 120 to 240 a second for each player moving the mouse. A map that calls `mouse.TrackMoves(scope)`
listens to none from the start for what it reads itself: the moves of that player are listened for while the
tracker is held, and `X`, `Y`, `Position` and `OnMouseMoved` follow the cursor for that time only. It is decided for
each assembly (the map and each library of its own): one that reads the position and never calls `TrackMoves` has the
moves from the start, whatever another assembly does.

```csharp
public sealed class Aim : PlayerComponent, IMouseWatch // write only the reactions needed
{
    public void OnMousePressed(Mouse mouse, MouseButton button) { /* the press is synced: safe to change the game */ }
}
player.Camera().Apply(CameraSetup.Named("Intro"), 2f); // World Editor's camera, checked by the build
```

- The mouse's `Position`, `X`, `Y`, `HasPosition` and `IsDown` are the same on every machine and read anywhere;
  `ScreenX`, `ScreenY`, `FocusUnit` and `IsHeldNow` are this machine's own, whichever player's mouse they are read from:
  inside `Local.For`. `IsDown` is for holds: a press and its release can arrive in one instant, so a click is heard by
  `OnMousePressed`, not by checking `IsDown` on a timer.
- Online the events arrive after the network delay. A press over the command card, minimap or portrait arrives with the
  ground under it. The position does not follow a camera move, and (0, 0) and the world's top-right corner less 32 are
  not places: the mouse keeps its last position on them.
- `var follow = player.Mouse().TrackMoves(aiming);` listens for the player's moves until the scope `aiming` ends or
  `follow.End()`, so a targeting ring that follows the cursor costs the moves of the one player who is aiming. Several
  trackers of one mouse share the listening, which ends with the last; it is not for `Local.For`, as it starts and
  ends the game's events. Between trackers the position is the last press's or tracker's.
- A press over the interface cannot be told from one on the ground: the game's press event gives the ground under the
  cursor and nothing else, and no read says what is under it. The cursor's place on the screen (`mouse.ScreenX` and
  `ScreenY`, pixels from the window's top left) is the one read of where it is, and it is this machine's own, so it
  cannot decide for every machine what a synced press means. A click on a button or other frame of the map's own
  arrives in the same instant as the press's release, with the frame's click, so a map ignores a press that comes with
  its own frame's click; a click on the game's command card, minimap or portrait gives no such sign.
- A camera is read inside `Local.For`, and a read is this machine's camera whichever player's it is read from; changing
  it (`PanTo`, `SetDistance`, `Follow`, `Apply`, `Reset`) is safe anywhere and moves only that player's camera.
  `CameraSetup.Named` may sit in a field: named before the package starts, it is looked up when applied.
- The angle of attack (`SetAngleOfAttack`, `CameraSetup.Create`'s `angle`) is in degrees and counts from 360, level,
  down to 270, straight down: the game's own view is 304, 56 degrees down, and 40 degrees down is 320 (`360f - 40f`).
  An angle from 0 to 180 puts the eye under the ground looking up (seen at a distance of 1000: 304
  put the eye 829 above the target and 56 put it 829 below). A development build reports 30 to 150 once at its line
  (since 0.61.0), where the likely mistake is, 56 for "56 degrees down"; a shallow look up (0 to 30, 150 to 180), as
  at a hero from a raised target, passes.
- `player.Camera().Keep(scope)` (since 0.60.0) puts that player's camera back as it was when the scope ends: the place
  it looks at, the distance, the angle of attack, the rotation, the roll, the field of view, the far clipping distance
  and the height offset. Each machine reads and holds its own camera inside the call and nothing reaches the game's
  state, so it is called outside `Local.For` and nothing synced can read what it holds. Locks, bounds and a shake are
  not kept. Call it before the demo moves the camera (a read right after a pan gives the old place), and before a
  `ThirdPersonCamera` or `TopDownCamera` in the same scope, so that one lets go first.
  Seen 12-16: all ten values (place with its height, distance, angle of attack, rotation, roll, field of view, far
  clipping distance, height offset) were as they were 0.1 s after the scope ended, after each had been changed; a map
  with a slope was not tried.
- In a test, `Moonwell.Simulation` installs the package's world before any `OnGameStart`: `sim.Press(player, Key.E)`,
  `sim.ClickGround(player, x, y)` and `sim.CameraOf(player)` send keys and clicks and read a camera, since 0.57.0
  ([Input and cameras](simulation.md#input-and-cameras)).

A map whose code names `Keyboard` or `IKeyWatch` hears every key of each person playing, with any modifiers, as synced
events; the registrations (about 6,000 for each person) are made only for such a map, while it loads.

```csharp compile
public sealed class Dash : PlayerComponent, IKeyWatch // write only the reactions needed
{
    public void OnKeyPressed(Keyboard keyboard, Key key)
    {
        if (key == Key.Q && keyboard.Shift) { /* the press is synced: safe to change the game */ }
    }
}
```

- `OnKeyPressed` runs once per press: a held key's repeats run nothing, and `keyboard.IsDown(Key.W)` stays true until
  its release, which is what movement reads. `Shift`, `Control` and `Alt` are what the player's last key event held, the
  same on every machine, so a mouse reaction reads them too (`mouse.Player.Keyboard().Shift`). `IsHeldNow` is this
  machine's own, inside `Local.For`.
- The game sends no release for a key held when it loses the keyboard (Alt+Tab, a click outside its window, the Start
  menu): each machine checks its own keyboard every quarter second and sends one after two checks in a row find the key
  let go, so that `OnKeyReleased` comes up to half a second and the network delay late. Windows' switch of keyboard
  language (Alt+Shift) makes the game forget the keys held, so they come up then too, though still held. A player who
  leaves holds no keys from then on, and no reaction runs for them.
- The game still does what it does with a key (a hotkey, the arrows moving the camera), and keys typed in the chat box
  fire nothing. `Key` has .NET's names (`Key.Enter`, `Key.D0` for the 0 above the letters, `Key.LeftShift`); the
  punctuation keys are numbered (`Key.Oem1`), as each keyboard layout puts other characters there.

A key a map binds should be one the game leaves alone, or the player does both. Each player picks the layout, and a
map does not see which; the game's 3.0.1.24371 hotkeys are:

| Keys | Grid hotkeys | Classic hotkeys |
|---|---|---|
| The 12 command buttons | Q W E R / A S D F / Z X C V, by place on the card, whatever the order | M move, A attack, G attack ground, B build, S stop, H hold, P patrol, Y rally, O learn a skill, Esc cancel; an ability, a building and a unit have a letter of their own (the object's `Hotkey`), which only classic hotkeys use |
| The six inventory slots | T Y / G H / B N | not measured |
| Letters left | I J K L M O P U | I J K L U, and the letters no selected unit's card uses |
| Not letters | Esc, Enter (chat), Space, Tab, F1, F9 (quests), F10 (menu), F11 (allies), F12 (messages) and the arrows are the game's; the others are not measured | the same |

I J K L U are left in both layouts. The grid letters are read off the buttons in the game: the key of the
skill-learning button and of buttons not seen were not read, and a key doing both its game work and the map's was
not tried. The F10 menu has its own letters, S for Save Game and R for Return, which follow its buttons. A map that
takes `Key.Space` or `Key.Enter` should ignore presses in its first second: the key that closes the loading screen
may arrive as a press (a person's was not tried, and a posted space did not arrive in three runs, but one map of
five picked its race on one).

## Frames

Add the `Moonwell.Frames` package (the template's `.csproj` has the line, commented) for the map's own UI: panels, labels,
images, buttons and the other controls on each player's screen. A frame is made with `new`, set, and added: to the screen in a scope, which ends it
when it ends, or to another frame, which ends it with itself. It is added once: adding it again, to the screen or to a
frame, is refused and reported.

```csharp compile
public sealed class Hud : GameComponent
{
    public override void OnGameStart()
    {
        var quest = Screen.Add(new Panel { Width = 0.24f, Height = 0.1f, Anchor = FramePoint.TopRight, Offset = new Vector2(-0.01f, -0.05f) }, this);
        quest.Add(new Label { Text = "Find the sword", Anchor = FramePoint.Top, Offset = new Vector2(0f, -0.015f), Alignment = FramePoint.Top });
        quest.Add(new Image { Texture = @"ReplaceableTextures\CommandButtons\BTNFootman.blp", Width = 0.03f, Height = 0.03f, Anchor = FramePoint.Left, Offset = new Vector2(0.015f, 0f) });
        Screen.Add(new Label { Text = "Only you see this" }, this, shownTo: Player.One);
    }
}

public sealed class Shop : Panel // a window of the map's own, made for one buyer: Screen.Add(new Shop(), this, shownTo: buyer)
{
    public Shop()
    {
        Width = 0.3f;
        Height = 0.16f;
        var row = Add(new Row { Width = 0.26f, Height = 0.04f, Gap = 0.01f, Anchor = FramePoint.Top, Offset = new Vector2(0f, -0.03f) });
        var buy = row.Add(new Button { Text = "Buy", Width = 0.12f, Height = 0.035f });
        buy.Clicked += who => who.Gold -= 100; // synced: safe to change the game
        var amount = Add(new Slider { Max = 10f, Anchor = FramePoint.Bottom, Offset = new Vector2(0f, 0.03f) });
        amount.ValueChanged += (who, value) => buy.Text = "Buy " + value;
    }
}
```

- Two layers: `Screen.Add` puts a frame on the whole width of each player's window, beneath the game's HUD, whose art
  draws over it; `Screen.AddOver` puts one over the HUD, within the screen's 4:3 middle, for what must cover it. No frame
  a map makes can do both (seen). Beneath the HUD, the top bar covers the top 0.022 of the whole width, a hero's
  button the window's left edge below it (0.04 wide, down to 0.075), and the console the bottom of the 4:3 middle, up
  to 0.16 (seen, Classic graphics); the screen's sides and the wide-screen margins are clear. Under the top bar the
  game can also write a line "Ping: 0.00ms Time: 00:01:47", about 0.033 to 0.045 down and 0.21 to 0.36 across the 4:3
  middle (seen in Classic and in Reforged graphics, 1600 by 900, in the same place): start a frame there below 0.047.
  What switches it on is not measured.
  Places and sizes are in the game's units: the 4:3 middle is 0.8 wide and 0.6 high from its bottom left, and the
  whole width runs from 0.4 - 0.3 * the window's width / height to 0.4 + 0.3 * it. Frames placed by the screen's
  edges follow the window when it is resized, within half a second. A test asks where a frame lies, on a window of
  any aspect, with `sim.RectOf(frame, aspect)` (since 0.62.0; [Simulation](simulation.md#fast-simulation)).
- A frame sits by its `Anchor` on the same point of its parent, the screen or the frame it was added to, moved by
  `Offset`; `Center` unless set. `Attach(point, other, otherPoint, x, y)` ties one of its points to another frame's in
  place of the anchor, and a second `Attach` stretches it between the two; `Fill(other)` covers another frame. A frame
  tied to one not added yet is placed when that one is added. `Attach` or `Fill` to a frame that has ended is refused
  and reported, as its game frame may go to the next frame of its kind, and so is a `Fill` of the frame itself or of
  one that covers it. `Width`, `Height`, `Scale`, `Visible`, `Alpha` (0 to 255) and `Level` (drawn above siblings of a
  lower one) do as named. `Visible` set inside `Local.For` shows or hides the frame on that player's machine only,
  and reads the value every machine shares still; set outside, it is every player's again (below). A side left at 0 keeps the size the frame's template gives, read once, when the frame is made
  (a template's size reads at once, seen), so a button given only a `Width` keeps its height; one made by its type, as
  a label is, has 0 there, and a label given only a `Width` is as tall as its lines.
- `Scale` keeps a frame's place and scales its size (since 0.58.0). The game multiplies a frame's offset from its
  anchor by its scale (seen on a panel and on a label), so a frame with an `Offset` and a `Scale` of 0.75 would stand
  0.75 times as far from its anchor; Moonwell gives each frame's `Offset` and the offsets of its `Attach` ties
  divided by its own `Scale`, again whenever it changes, before or after the frame is added, set twice or by
  `ScaleTo`. `Offset` and `Width` still read as set, and the frame grows or shrinks about its anchor: a panel of 0.3
  at 0.75 draws 0.225 wide. A map that divides a frame's offset by its `Scale` itself should stop, or the frame is
  off by the scale twice. A child's offset is given against its parent as set, so what a parent's `Scale` does to the
  child's place is the game's own rule, not measured, as is the scale of a button, a slider or an edit box. A frame
  the map found among the game's own and has not placed keeps the game's place, which its scale moves. A `Scale`
  below 0.0001 divides nothing.
- `panel.Add(child, x, y, width, height)` places a child from the panel's top left, y down, with its size, so a layout
  copied from pixels is written as it is. The numbers are in the units `Screen.DesignHeight` sets, the screen's height:
  0.6, the game's, unless set. Set it once, before adding (`Screen.DesignHeight = 768` for a layout made for a screen
  768 high); a frame added already keeps its place. `Offset`, `Width` and `Height` still read the game's units. Given a
  frame already added to the panel, it places it again, as a kit part's pieces are moved.
- Tweens move a value over time: `MoveTo(offset, seconds)`, `SizeTo(width, height, seconds)`, `ScaleTo`, `FadeTo` (an
  alpha) and a label's `ColorTo`, each with an ease from `Ease` (linear unless given), and `Tween(seconds, ease, t =>
  ...)` for anything else, given how far along it is, eased, ending with 1. A tween steps 32 times a second on every
  machine, as a timer in the frame's scope, so it ends with the frame and goes on after a load; a new tween of a kind
  stops the frame's last one of that kind, from where it had got to. Each gives a `Tween` with `Stop()`, `IsRunning` and
  `Finished`, which runs once the end is reached, not when stopped. `SizeTo` grows from the size the map set, so give the
  frame one first. Not inside `Local.For`.

  ```csharp
  toast.FadeTo(255, 0.3f).Finished += () => toast.After(2f, () => toast.FadeTo(0, 0.5f, Ease.InQuad));
  panel.MoveTo(new Vector2(0f, -0.05f), 0.4f, Ease.OutBack);
  icon.Tween(1f, Ease.InOutSine, t => icon.Scale = 1f + 0.2f * t);
  ```
- `Panel` holds others and has the game's window look (`EscMenuBackdrop`) unless its `Template` says otherwise;
  `Template = ""` makes an empty one that draws nothing.
  The window's border is thick, 0.024 on each side, so a compact panel looks big and a child placed 0.008 from the
  edge lies on it. `Inset` (since 0.38.0) is the border's width for the panel's `Template`: 0.024 for the window,
  0 for an empty template, 0.01 for the slim look; a map's own template reads 0.024 unless it sets `Inset`. Place
  children from it: `Offset = new Vector2(panel.Inset, -panel.Inset)` from the top left. `Slim = true` (since 0.38.0,
  or `Template = Panel.SlimTemplate`) gives a thin border from the same art as the window, made smaller. The game
  makes a frame from its template (seen 12-11); seen in the game 12-14 (both graphics modes, 1900 by 1013): the window
  look's border is 22 to 24 px from the outer edge to the inside of the gold line (about 0.013 to 0.015) and a text at
  its `Inset` of 0.024 starts about 14 px clear of it; the slim border is 6 to 8 px (5 to 7 in Reforged), three to
  four times thinner, unbroken at all four corners, and a text at its `Inset` of 0.01 (16.9 px) starts about 10 to 12
  px clear of the border's inner edge, so 0.01 clears it. `Label` shows `Text` in the game's font, set where its
  `Alignment` says (a `FramePoint`: `Left` for the middle of the left edge; `TopLeft` unless set). `Size` sets the
  text's height in the units `Screen.DesignHeight` sets (12 is the game's own at 768), `Font` a `.ttf` in the map's
  assets by its path in the map (`"war3mapImported\\Fonts\\Title.ttf"`), and `Shadow` a black shadow and `Outline` a colour
  round the text. They are read when the label is made, so set them before adding it: the game takes a label's font and height only from a template, and
  changing them later does nothing (seen). The build writes a template for each height from 0.005 to 0.04 of the
  game's units, in steps of 0.0005, for the game's font and each `.ttf` in the assets, and a label takes the nearest.
  A map that never sets `Screen.DesignHeight` (0.6, the height of the screen in the game's units) gives `Size` in the
  game's units: `Size = 0.0095f` is the game's own text, about 14 pixels on a window 900 high, `0.015f` about 22 and
  `0.02f` about 30, and the sizes drawn run from 0.005 (7 pixels) to 0.04 (60). A number of the other kind, 12 of 768,
  is for a map that sets `DesignHeight = 768f`; with that set, `0.0095f` is reported and drawn at the smallest size.
  `Scale` sizes the text too, and leaves the label's place and box alone: the game scales a label's offset and box with
  it (seen), so Moonwell gives them divided by it. That is so since 0.17.0, where a scaled label used to move: a map
  that divides a label's place or box by its `Scale` itself should stop, or the label is off by the scale twice.
  A text is laid out at the scaled size, as the game does it (seen 12-14: a frame's `BlzFrameSetScale` at 0.5, 1.5 and
  2 gave the widths of the text at the scaled pixel size, to 9 digits, and `Label.Measure` of a scaled label agrees
  with them).
  The game has no outline for text, so `Outline` draws what a map draws by hand: eight copies of the text in the outline's
  colour, each moved 0.001 of the game's units to one side, under the text itself. The copies are children of the label,
  so they follow its text, `Alignment`, place, `Scale`, `Visible` and `Alpha`, and colour codes in the text stay out of
  them. A label with an `Outline` is nine texts and its own frame draws none, so use it for a few labels, such as an
  icon's count, not for a whole list.
  `label.Measure(text)` (since 0.35.0) adds up a width for each letter of the label's font at its text height, alike on every machine (a
  table of the widths the game draws its own font at is built in; `TextMetrics.Register(font, letters, widths)` gives a font of the
  map's own its widths) and returns the text's width and height as a `Vector2`: the widest line, and a line's height
  (`TextMetrics.LineSpacing`, 1, times the text's height) for each line. A newline or `|n` ends a line, colour codes take no
  room and keep a pair's kerning across them (since 0.51.0, seen 12-14: `A|cffff0000V|r` is as wide as `AV`), and
  `Measure(text, maxWidth)` wraps as the game does (since 0.42.0, seen 12-12): letters and spaces are laid on a
  line, and when one passes `maxWidth` the line breaks at the last space on it, so a word only fits with the space after
  it, and the spaces after that break are left off the next line (no new line when nothing is left). A line with no space
  to break at breaks before the letter that passes the width, a space too: `"aaaaa "` in the width of `"aaaaa"` is two
  lines, the second a space; a line that starts with spaces breaks at them, so `" aaaaa"` too narrow for the word is the
  space and then the word (since 0.43.0, seen 12-13). The game's font's widths were measured in the game (12-13, Warcraft III
  3.0.1.24371): all 95 printable ASCII letters alone, between spaces and in runs, every ordered pair of them, a label of the
  game's font at 71 text sizes (0.005 to 0.04) with the letters at 36 of them and the pairs at five.
  The game draws a text at a whole number of the player's own screen pixels, a pixel being 0.6 of the game's height over the
  height of the player's window (seen 12-13 in 14 windows from 600 to 1057 high: in the 720 and 900 the runner sized, whose widths were read to the digit, the pixel was exactly 0.6
  over the height, in the 1013 the game made and the 1057 the system clamped it was 0.6 over 1013.25 and over 1056.75, a quarter of a pixel
  off; a text of 0.0095 is 11, 14, 16 and 17 pixels at 720, 900, 1013 and 1057, 0.014 is 17, 21, 24 and 25). The size is the text's height over 0.6,
  times the window's height, plus a half, rounded down, all in single precision and in that order: that is how an exact half goes down in
  some windows and up in one (0.0095 and 0.0165 at 600, 0.019 and 0.025 at 900 went down, 0.011 at 900 went up; 136 readings, seven of them
  halves, all as `Pixels` gives them; in a desktop Lua, where a number is a double, the steps are rounded to single precision by hand). Each
  letter has a width in thousandths of the em (the font's own widths, a table of 95 whole numbers but for `@`, 888.98), and advances by that times the size,
  rounded to a sixty-fourth of a pixel and then up to a whole pixel; the last letter of a text takes the width alone, in
  sixty-fourths of a pixel, which the game draws to the digit (all 760 widths of the 95 letters at eight sizes, and every
  advance at two sizes in four windows, match). A kerned pair (349 of the 9,025 kern at some size from 6 to 64 pixels:
  AV, To, `r.`, the digits 1 and 7 beside others among them) is drawn closer by the font's own value for the pair, in
  thousandths of the em (the font's kern table, `FRIZQT__.TTF`, read in the game as a file): that value times the size
  in pixels, in sixty-fourths of a pixel, cut toward zero, is taken off the first letter's advance in sixty-fourths
  before that is rounded up to a whole pixel. That reproduces the pixel kerning the game drew for each of the 9,025
  pairs at each of the 59 sizes from 6 to 64 pixels (every size was read, 12-13 and 12-14; 532,475 pair-sizes), to the
  pixel, except for the pair `11`, which kerns a pixel or two less than the font says and keeps its readings; the
  font's 66 pairs that loosen a pair (`TV`, `fl`, `rv`) the game draws as no kerning. A pair's value acts alone at
  every size and the same rule is taken for sizes above 64 (the 64-pixel kerning scaled): at 67, 69 and 70 pixels
  (window heights 1000, 1040 and 1057, seen 12-14) the game's widths equal it, and above 70 it is taken alike.
  The game drew the same text in Reforged and in classic graphics (the 59 lines of `p44-text-heights` at the 1013 window, none differing). The font is made at 64 pixels at most: above
  that the 64-pixel size is scaled by the size over 64, widths and advances alike, with no rounding after (seen at 68 pixels
  on a window 1013 high and at 67 on one 1057 high, where the 64-pixel widths times 67/64 are the game's to the digit).
  So no one width is every player's. `TextMetrics.ScreenHeight` (since 0.43.0; 1080 unless a map sets it, once, at its start, the same on every
  machine; never the local window's height, which differs per player) is the window height `Measure` works for, and
  `label.MeasureWidest(text, maxWidth)` (since 0.43.0) is the size on any window of the common heights 720, 768, 900, 1080, 1200, 1440 and 2160 and
  `ScreenHeight`: the widest line over them and the lines of the layout that fits the width on all of them. What `Label` itself cuts and
  fits, the same on every machine, uses it: `Overflow` Clip and Scroll, `LineCount`, `VisibleLines` and a tooltip's and a rich
  tooltip's `FitText`. `MeasureWidest` costs about twice a plain `Measure` in .NET (170 against 90 microseconds for a 200-letter text) and five times in Lua (4 against 0.8 milliseconds on a desktop Lua 5.4, which is not the game's), so measure a text once and keep the size instead of measuring it every frame. How far a text measured for 1080 is off on another window, by the model (the long mixed text of the
  tests and five like it; `+` is wider than on 1080; 720, 900, 1013 and 1057 were seen in the game, the rest is the rule's prediction):

  | Window height | 720 (seen) | 768 | 900 (seen) | 1013 (seen) | 1080 | 1200 | 1440 | 2160 |
  |---|---|---|---|---|---|---|---|---|
  | long text at 0.0095, against 1080 | -1.9% | +3.8% | -1.3% | +2.3% | 0 | -1.2% | -1.5% | -3.6% |
  | worst of ten texts at 0.0095 | 4.3% | 6.1% | 1.9% | 4.0% | 0 | 2.8% | 2.4% | 3.9% |
  | typical of ten texts at 0.0095 | 1.9% | 3.7% | 1.0% | 2.5% | 0 | 1.1% | 1.2% | 3.1% |
  | long text at 0.014, against 1080 | +4.4% | +2.4% | +2.4% | +4.2% | 0 | +1.2% | +0.6% | -1.4% |
  | worst of ten texts at 0.014 | 4.9% | 3.8% | 3.5% | 5.2% | 0 | 2.1% | 1.8% | 1.6% |
  | typical of ten texts at 0.014 | 4.0% | 2.9% | 2.8% | 4.1% | 0 | 1.6% | 0.8% | 1.1% |

  (1057 was seen too, in a window the system clamped; its widths are pinned in the tests.) The ten texts are those the probe
  measured: short, long, with the digits 1 and 7, with kerned pairs, a colour code and spaces.

  Characters beyond ASCII (since 0.51.0, seen 12-14: 241 characters, each alone at 40 and 64 pixels): the game's font
  is the Windows-1252 set (`FRIZQT__.TTF`, whose 95 ASCII advances and 120 others are the ones measured). Every
  character of U+00A0 to U+00FF has a glyph, an accented letter exactly its base letter's width (`å` as `a`, `É` as
  `E`) and `Æ`, `ß`, `£`, `Ø`, `½` and the others a width of their own. Of U+0100 to U+017F only `ı Ł ł Œ œ Š š Ÿ Ž ž`
  have one, and of the marks `– — ‘ ’ “ ” „ … • ‹ › ™ † ‡`. The other 121 characters measured (the rest of Latin
  Extended-A, the euro sign, the primes) have no glyph, nor does any character the font file lacks (Cyrillic, CJK,
  emoji): the game draws nothing for them, a map that shows such text sees nothing, and `Measure` gives them no width
  and no advance, so a text takes the room of the characters it has glyphs for. A letter is a character on both sides:
  UTF-16 on .NET, the UTF-8 bytes of the game's Lua in the game, so a text measures alike in a test and in the game
  (0.50.0 counted each byte in the game: `å` was 44 pixels at 40 there and 22 in a test, where the game draws 22),
  wraps and is cut between characters, and `TextMetrics.Register` takes the characters of its `letters` the same way.
  Kerning of the pairs with an accented letter is the font's own, pair by pair, not a rule of the accent: the game
  kerns `ÒT`, `ÓV`, `ÕY`, `ÖT`, `ÚM`, `ÜM`, `ÅV`, `ÀV`, `ÄW` as `OT`, `OV` and the rest but not `ÔW`, `ÙN`, `ÛR`,
  `ÝA`, `ŠT`, `ŽY`, `ÇO` or `ÑA`; `àv`, `áy`, `év`, `öy` and `åv` kern and `ôv`, `ýo`, `ÿo`, `ñy` and `ãw` do not;
  `gå`, `rö`, `wá`, `TÓ` and `VÄ` keep the kerning of their base pairs, and `Tö`, `Té`, `Yé`, `Aÿ` and `AÝ` lose it.
  Moonwell takes the pairs from the font's kern table, which the game's ASCII kerning below agrees with (all 349 pairs
  are in the table, and the 66 pairs it loosens the game draws none of), 532 pairs with a letter beyond ASCII, 507 of
  them with a measured one, checked against the 70 lines the first rule got wrong (all of them now agree with the game
  at 40 and 64 pixels, and `Smörgåsbord` too). A pair's value is the font's own, in thousandths of the em, whole, and
  it acts alone at every size: the game's per-size readings that the ASCII pairs have (below) are not known for these.
  Of the 532 pairs with a letter beyond ASCII, about 75 are seen (40 more were drawn at 40 and 64 pixels, 12-14, with
  the accented letter first, second or both, and 10 accented pairs the font has no entry for are drawn as the plain
  sum, all as taken); the rest are taken from the same table. The font's pairs `Up`, `qu` and `w;`, under a pixel,
  show no kerning at 40 and 64, and thirteen candidates for a loosened pair (`TV`, `fl`, `rv`, `VT`, `ff`, `fi`, `rn`,
  `vr`, `TT`, `AA`, `ll`, `ii` and `rr`) are never drawn wider than the plain sum. The 37 glyphs of the font file that
  none of the 241 characters was (U+0192, U+02C6, U+02C7, U+02C9, U+02D8 to U+02DD, U+0394, U+03A9, U+03BC,
  U+03C0, U+2010, U+201A, U+2030, U+2044, U+2126, U+2202, U+2206, U+220F, U+2211, U+2212, U+2219, U+221A, U+221E,
  U+222B, U+2248, U+2260, U+2264, U+2265, U+22F2, U+25CA and U+F000 to U+F002) were measured alone and between two
  letters at 40 and 64 pixels (12-14), and each is the font file's advance (the largest difference is 0.03 pixel), as
  all 215 measured advances are. Not measured: those per-size readings of accented pairs, at sizes other than 40 and
  64; which pairs the font loosens beyond the thirteen tried.
  A character
  with no glyph is skipped as if it were not there when a letter looks for the letter it kerns with, as a colour code
  is (`A` and `V` around U+0085 are as wide as `AV`, seen for U+0080, U+0085 and U+009F), and a tab is one: it has no
  width and does not break a pair (`a` tab `b` is as wide as `ab`, `A` tab `V` as `AV`, seen 12-14). U+0001, U+0007,
  U+000B, U+001F, U+007F and a carriage return are the same (seen 12-14: width 0, the kerning of the letters around
  them kept), and so is an emoji between two kerning letters. The other control characters (0 to 31 and 127, the
  newline and `|n` aside, which end the line) are taken alike, as the font has no glyph for any of them; they were
  not measured.
  The kerning was read at every size from 6 to 66 pixels (the sizes of 31, 41, 54, 55, 58, 59, 62 and 65 pixels only
  since 0.51.0, with the sizes 30, 40 and 57 read again as controls: no difference; 65 is the 64-pixel kerning times
  65/64). Not measured: the pair `11` follows no value (its readings at the 59 sizes are kept), `1l` and `l1` (a pixel
  wider at every size: the only two pairs that the font's table does not have), `@` (888.98 thousandths, taken as
  889), a window height other than the 14 seen (the rule is the same: a size changes where a height lands near a
  half), kerning of other fonts (a font of the map's own, a TTF in the map: the game drew it at a whole number of
  pixels, `floor(height / 0.6 * window height + 0.5)`, each letter's advance rounded up to a whole pixel from the
  font's units, seen 12-16 for `consola.ttf` (7, 8 and 12 pixels a digit at label sizes 0.007, 0.0095 and 0.014 on
  a window 900 high), `CascadiaMono.ttf` (7, 9, 13) and `arial.ttf`;
  `TextMetrics.Register` has no rounding and one reading for every window, so it is within a pixel a letter of that),
  sizes above 70 pixels. The wrap
  holds a line that is drawn up to 0.05 of an em wider than the width (the game fitted a line 0.025 wider and broke one 0.081
  wider, so where the limit lies between is not seen): a width chosen at exactly a wrapped text's width is within that slack
  of the game's break, so leave room of a tenth of a letter where a wrap decides.
  `Overflow` (since 0.35.0, with `ScrollLine`, `LineCount` and `VisibleLines`) says what a label does with text that does not fit its `Width` and `Height`: `TextOverflow.Show` (unless set)
  draws it all as the game does, `Clip` wraps it at `Width` and draws the lines that fit `Height`, and `Scroll` does the same
  from `ScrollLine`, which the mouse wheel over the label moves on every machine. `LineCount` and `VisibleLines` are the
  lines the text has and the box holds, for a scroll bar the map draws. The game cannot clip a text, so Moonwell cuts
  the lines by `MeasureWidest`, so that every line fits on a window of any common height: the cut can differ from the game's wrapping by a word where the two disagree. A label
  with no `Width` shows it all, one with no `Height` is wrapped and not cut.
  `Image` shows a `Texture`; a piece, a colour or a round cut of one is a copy the build makes ([Assets](build.md#assets)). A
  map's own panel inherits `Panel` and keeps its frames in fields.
  `AnimatedImage` (since 0.35.0) is an `Image` that plays frames: `new AnimatedImage { Frames = Looks.Logo.Run, Interval = 0.1f }`,
  then `Play()`, swaps its `Texture` for the next every `Interval` seconds on every machine, as a timer in its scope,
  so it stops with it. `Loop` (true unless set) starts again after the last frame, `Index` reads or shows a frame,
  `Stop()` stops on the one shown, and `IsPlaying` says whether it plays. The game's image has no cut of a texture, so
  each frame is a texture of its own: a sprite sheet is cut into them by the build with a `Frames` column in a
  `.looks.csv` ([Assets](build.md#assets)), which names them. With `Preload` (true unless set) the image draws each texture once
  at alpha 1 for 0.25 s when it is made, and the swaps wait for it, as a map did by hand to have its textures ready.
  What an `AnimatedImage` plays, and when its timer starts, ends and ticks, is the same on every machine, so `Frames`,
  `Index`, `Loop`, `Interval`, `Preload`, `Play()` and `Stop()` are not for `Local.For` (MW0001); reading them is. To show
  an animation to one player, make it on every machine and show it to that player with `Visible`, which is local inside
  `Local.For`: `animation.Play();` outside it, then `Local.For(player, () => animation.Visible = true);`, with
  `animation.Visible = false;` set before for everyone else.
  **Not checked in the game:** whether a texture set at once shows late or blank the first time, so the preload is the
  safe choice and not a measured one (the map that did it by hand drew them, seen); `scratch\gate\p35-image-preload` is
  the probe, to read by eye.
- A panel with a look catches the clicks on it, so they do not reach the units under it, unless `Enabled` is false.
  Labels, images and empty panels let clicks through, until they are listened to for the mouse. `CatchesClicks = true`
  on an empty panel or an image catches them, by an empty text over it as a panel's look has, so a click on a panel of
  the map's own art does not order the hero to walk there; the frames on the panel still take their own clicks.
  `Panel` has `Clicked` too, with the player, for a whole card that takes a click, with no icon button over it:
  a click on a frame on the panel goes to that frame and does not reach the panel.
- A frame's events are C# events, run with the player, and a value where there is one, as synced events: so a handler
  may change the game. Every frame has `Wheel` (notches, up positive); `Button` has
  `Clicked` and `DoubleClicked` (two clicks by one player within 0.3 s), `IconButton` and `Panel` `Clicked`, `CheckBox` `Toggled`,
  `Slider` `ValueChanged`, and `TextBox` `TextChanged` and `Submitted` (Enter). A frame listened to for the mouse takes
  it, so a click there stops there. There are no events for the mouse coming onto a frame or going off it: listening for
  them makes the cursor flicker over the frame (seen), and a tooltip shows what hovering is for. A handler that throws is reported, and the frame's other handlers still run. A frame for one
  player hears only that player, and subscribing inside `Local.For` is refused (MW0048).
- `Enabled = false` turns a frame off for everyone. To turn a shared frame off for one player, call
  `SetEnabledFor(player, false)` (and `true` to turn it on again): it is synced, so every machine keeps who the frame
  is off for, and on that player's machine the frame stops taking the mouse (an icon button draws its grey look). It is
  how a screen that every player sees disables a player's choices once they pick, with no copy of each button per seat.
  `Enabled` set inside `Local.For` is refused (MW0001), as the other machines would still take the frame for on, and so
  is `SetEnabledFor`; `IsEnabledFor(player)` reads the same on every machine (`Enabled`, and not turned off for that
  player), and may be read inside `Local.For`. The two are independent: `Enabled = true` does not turn on a frame
  turned off for a player, and `Enabled = false` turns it off for all. Only the frame itself is turned off, not the
  frames in it. A click, wheel turn or edit a player sent before the turn-off reached every machine still arrives; it is
  dropped on every machine, so it does not run the choice. In a simulation, `Click(frame, player)` throws for a frame
  turned off for that player.

  ```csharp
  choice.Clicked += who =>
  {
      foreach (var c in choices) c.SetEnabledFor(who, false); // synced: the others' buttons stay on
      Pick(who, choice);
  };
  ```
- After a click on a button, an icon button or a check box, Moonwell gives the keyboard back to the game on that
  player's machine, so the hotkeys go on (a clicked button keeps it otherwise, seen); a text box keeps it while typed in.
  Giving it back blinks the clicked frame's tooltip and the cursor once (seen). `KeepsKeyboard = true` leaves the
  keyboard with the frame instead: no blink, but the game's hotkeys stop until the player clicks the world.
- Drag and drop is two clicks, as a frame gives no mouse down or up (seen): a click picks up a frame with `Draggable =
  true`, and a click on a frame listened to for `Dropped` drops it there, running `Dropped` with the player and the
  frame dropped, synced. Right-click, Esc, a click on the frame held, or a left click on anything else puts it back; a
  click on another draggable frame picks that one up instead. A click that picks up or drops runs nothing else. While a
  frame is held, its `DragIcon` (unless set, an icon button's `Icon` or an image's `Texture`), the frame's size or
  0.04 square, follows that player's cursor on their screen alone; a frame with none to draw, as an empty slot, is not
  picked up, and its click is a click. While all of it is in the 4:3 middle, the icon draws over the HUD and the frames
  added with `AddOver`. While any of it is past either edge, it draws whole on the whole width's layer (seen in
  Classic graphics). There it goes beneath the HUD, the frames added with `AddOver` and a moved minimap, and above the
  frames of that layer whose `Level` is not set (seen with a still icon only). A load puts every drag back.

  ```csharp
  var sword = bag.Add(new IconButton { Icon = item.Icon, Draggable = true });
  var hand = gear.Add(new IconButton());
  hand.Dropped += (who, dragged) => hand.Icon = ((IconButton)dragged).Icon; // synced: safe to move the item
  ```
- `CheckBox` (`Checked`), `Slider` (`Min`, `Max`, `Step`, `Value`) and `TextBox` (`Text`, `MaxLength`) are one player's
  only: add them to a frame made for that player, as the shop above; a development build reports one that is not, so
  the screens never disagree. They read what their last event brought or what the map last set, the same on every
  machine, and an event that brings the value they already read runs nothing, so a value the map sets never runs its
  own handler. Once a text box has a `MaxLength` of the map's, setting 0 is refused and reported, as the game's own
  limit cannot be given back. Moonwell draws the check box from the game's textures, as the game's own cannot be set
  from code (seen).
  A slider being dragged sends about 85 events a second, each synced; what that costs online is not measured yet.
- A value that a bound limits keeps what the map asked for, and reads and draws it within the bound, so the order of an
  object initializer's lines does not matter and a bound that widens later gives the asked value back: `Value` of a
  `ProgressBar` and a `Slider` (within `Min` and `Max`), `ScrollLine` of a `Label` (within its lines), `Index` of an
  `AnimatedImage` (within its `Frames`) and `First` of a `ScrollList<T>` (within its `Items` and `Rows`).
  `new ProgressBar { Value = 50f, Min = 0f, Max = 100f }` reads 50 (since 0.45.0).
- `TextArea` shows lines (`Text`, `AddLine`), the last one added at the bottom; `ProgressBar` draws its `Texture` over
  the share of its width that `Value` is of `Min` to `Max`: the fill is as high as the bar, and its width is the share of
  the bar's `Width`, or of the frame it covers with `Fill` (or that frame covers), whose new size it follows (the game
  gives a size from points too late to read), and a bar's look from a `.looks.csv` is cut over that share, not
  squashed ([Assets](build.md#assets)); a label's `Color` colours its text, white unless set, as a colour code
  around it: a label lets clicks through by being turned off, and the game draws a turned-off label's text colour grey
  (seen). Codes in the text draw over it, and its alpha is not drawn, so fade a label with `Alpha`. A label's `Effect`
  moves its colours by itself ([Colours and text](ui.md#colours-and-text)).
- `ModelView` shows a model, such as a unit in a window:

  ```csharp
  Screen.Add(new ModelView { Model = Models.Portraits.Footman, Width = 0.12f, Height = 0.15f }, scope);
  ```

  The model stands on the middle of the view's bottom edge, as high as the view's `Height`, or as the frame it covers
  with `Fill`. The view does not cut it, so a weapon or a wing can reach past the sides. Set `Model` again to show
  another, or to `""` for none. A frame added to the view draws over the model, but words on a model are hard to read,
  so put a name below it. The model fades with the window it is in, takes the window's `Scale`, lets clicks through to
  the units under it, and comes back after a load (seen in classic graphics). It shows the
  copies the build makes of the models a `.models.csv` lists ([Assets](build.md#assets)), not just any model: the game draws
  one straight from its files seen from above, in Reforged graphics black, and some of them over the whole screen
  (seen). No call turns a model in a frame or gives it another team colour; list another copy. The model plays its
  Stand, and no other animation can be chosen.
- `frame.Tooltip = new Tooltip { Text = "..." }` shows a bordered box with the text above the frame while a player's
  mouse rests on it, on that machine alone and with no event sent; the frame takes the mouse for it. It is made for the
  frame's player, on the frame's layer (beneath the HUD for a frame added with `Screen.Add`, over it for one added with
  `Screen.AddOver`), and ends with the frame; taken away, or ended, it shows no more; it is 0.2 by 0.06 unless sized, and placing it (`Anchor`,
  `Attach`) puts it elsewhere. Unplaced, it opens above the frame, or below it where there is no room above (near the
  top bar), and kept in at the screen's sides: as it shows, Moonwell judges the room from the cursor on that machine,
  as a frame's place on the screen cannot be read.
- `Row`, `Column` and `Grid` draw nothing unless given a `Template`, and place the frames added to them in the order
  added: a row left to right, a column top to bottom, a grid in cells (`Columns`, `CellWidth`, `CellHeight`), with `Gap`
  between and `Padding` around; when one ends the rest close up. Their frames' sizes are the map's. A container's own
  `Width` and `Height` are the map's too when it sets them, but one it does not set (0) is taken from what it lays out
  (since 0.45.0), as the game draws none of the frames in a frame of no size: a row is the widths of its frames and the
  `Gap`s between them, with `Padding` at both ends, by its tallest frame; a column the same turned; a grid is `Columns`
  cells across and as many lines as its frames take, with `Gap`s and `Padding` round them (a grid whose `CellWidth` and `CellHeight` are 0 has cells of no size: it stacks its frames at one place and takes only the tiny size below, so set both; the grid does not take a cell size from its frames). Each side is taken apart, so
  `Width` set and no `Height` takes only the height, and setting a side back to 0 gives it back to the frames. It follows
  frames added, ended or given a new `Width` or `Height`, and counts a hidden frame, which keeps its place in the layout.
  A frame of no `Width` or `Height` counts as none (a frame's template size is only the game's, not read), and an empty container has no size.
  The game draws a container's frames whole only when the container has some size on both sides (seen 12-13): given 0 on
  one side, or none, it collapses them to nothing. So a container with frames in it that bring no size on a side, as a row
  of buttons that take their size from their template, is given 0.0001 there (`Width` and `Height` read it).
- `shownTo: player` makes a frame for that player only: it is made on every machine, so the game's handles stay the same
  everywhere, and shown on that player's. A frame added to it is shown to the same player. Seen in single player; with
  two players it is not checked yet.
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting, making and
  adding are not, but for `Visible`: set inside `Local.For`, it shows or hides the frame on that machine only, as a
  card that follows what one player sees; `Visible` keeps reading the shared value, and setting it outside
  `Local.For` shows that everywhere again. `label.ShowLocal(text)`, inside `Local.For`, shows a text on that machine
  only, as a number only one player sees; `Text` keeps the shared text, and setting it shows that everywhere again.
  `label.ShowNameOf(unit)`, outside `Local.For`, shows each machine its own name for a unit (a hero's proper name, else
  the unit's name, as both are in each player's language), and `Text` reads the type's name. It shows the name at the
  call: call it again after a rename.
- `End()` hides a frame with the frames added to it. Nothing is destroyed, as destroying a frame can desync (a claim):
  the next frame of its class and template is given the hidden one, with none of its old values. One sized on a
  template goes only to a frame given a size. One that a frame still showing is tied to is not given out again, so the
  tied frame stays where it was.
  A map that makes frames with the natives itself should do the same: in the game (3.0.1.24371), `BlzDestroyFrame` on text
  frames made from a template and given a text crashed it after a few thousand (between 3,400 and 8,900 in the runs,
  by the pace), while hiding and reusing, as `End()` does, ran 20,000 labels on 100 game frames (seen 12-13).
- A template the game does not have, as one from an `.fdf` whose TOC is not loaded, is reported in every build, and the
  frame is made by its type instead.
- `player.GameUi()` is the player's own view of the game's HUD: what is set on it changes only that player's screen,
  and lasts until set again, as a camera's does. `Visible = false` hides the whole HUD: the console's art goes, clicks
  reach the world down to the window's bottom with nothing left behind taking them, the map's frames still draw, and
  the command buttons and life bars stay, as the game leaves them; the hero buttons' glows go too. Its pieces,
  `Minimap`, `MinimapButtons`, `Portrait`, `HeroBar`, `HeroButtons`, `TopBar`, `CommandButtons`, `ItemButtons`,
  `SelectionIcons` (the selection panel: a group's icons), `UnitDetails` (one unit's damage, armour and stat boxes),
  `UnitName` (the selected unit's or building's name with its class or level line), `BuildQueue` (a building's
  training or research: its name, the "Training" line and bar, the icon in progress and the queued icons, which cancel
  when clicked), `InventoryText` and `InventoryCover` (the stone over the slots of a unit with no inventory) and
  An item button set `Visible` or filled into a frame draws over the hidden HUD (since 0.45.0): with the HUD hidden it reads hidden four levels up, and each of those is shown for it (seen 12-13, classic and Reforged). `Reset()` on a command or item button puts it back in its own place, which the game's auto position does not do for a moved piece.
  `Find(name, context)` gives any other frame of the game's by the name in its `.fdf` and its create context (0 for most;
  the game's dialog frames `ScriptDialog`, `ScriptDialogBackdrop` and `ScriptDialogButton` have contexts of their own,
  0 to 256) as a piece with `Visible`, and `null` where the game has none; `Parent` on it gives the frame's parent in
  the game, as a piece too. Call them on every machine, outside `Local.For`, as the first lookup of a frame gives it a
  handle id, and only for frames known to be safe: the game crashed on the parent of some of its frames (seen).
  `ChatMessages` (the players' chat lines at the lower left, which only shows and hides; hidden, a line sent meanwhile
  shows once it is shown again, and the lines a map prints stay, as they are not in it, seen 12-04), each have `Visible`. With the whole HUD hidden, a piece set `Visible` shows
  alone: item buttons come without the inventory's text and cover, and the selection icons without one unit's details,
  a building's queue and the name, unless those are set `Visible` too. The queue moves with the selection icons, and
  hidden it takes the building's name with it. What the game shows or places again by itself is set again every second
  on the player's machine, and at the end of a cinematic with a letterbox, which brings back the portrait and the
  selection panel. The minimap, the command buttons, the item buttons and the selection icons also move,
  `Attach(point, frame, framePoint)` to a map's frame, and size by `Scale`; they keep their own size between two
  `Attach` points. `Fill(frame)` puts one centred on a map's frame at the frame's size: a command button (0.039 square)
  or an item button (0.031) takes the size, but the game's cooldown sweep does not: it keeps drawing at the button's stock
  size (0.039) from its bottom left, over the bar and its neighbours, for a button put in a smaller slot with `Fill` and
  for one given a `Scale` (seen 11-14 and 12-07, Classic graphics). A map says `CooldownScale = 0.72f;` (since 0.35.0) in its
  map class (0.028 over 0.039), and the build writes the game's sweep model, `UI\Feedback\Cooldown\UI-Cooldown-Indicator.mdx`,
  scaled by it about its origin, into the map; the default 1 leaves the game's sweep alone, and a value outside 0.1 to 4 or a model of the
  same path in `assets` stops the build. A map can still ship its own scaled copy at that path instead, as one map did (by 0.72).
  That the game draws the scaled sweep over a smaller slot is the one map's picture (seen 11-14); the build's own copy has not been checked in the game. The minimap, which draws at one size, about 0.139 square, whatever size
  it is given, is scaled to fit inside the frame (seen). A moved minimap is tied again every second, as one scaled in
  the instant it is tied draws only a white dot until a later tie (seen). One scaled in its own place is not drawn until
  it is given its size again, so Moonwell does that 0.1 s after each scale, back at 1 too, and every second. It then draws
  up and right from its bottom left corner (seen in Classic and Reforged graphics). A moved button leaves nothing
  behind taking clicks, and the first move stops the game placing its HUD again when the window changes, but for a
  letterbox on that player's screen, which needs it for its portrait (see Cinematics). Once the window has changed
  shape, the HUD's own portrait can be beside its box: it was with the minimap moved (seen twice), and was in it again
  after the next letterbox (seen once), all in Classic graphics. The selection icons move at
  no size, so they take no clicks: a group's icons draw up and left of the point, one unit's name hangs from it. The
  inventory's bar sits in the selection panel, so moving the icons moves the inventory's text, and the item buttons not
  moved, with them. A map's frame
  ties itself to a piece with `Attach` too: `label.Attach(FramePoint.Bottom, player.GameUi().Minimap, FramePoint.Top)`,
  with the label added by `Screen.AddOver`, as the console's art covers a frame beneath the HUD there. Moving the chat
  and the game's messages is not offered, nor moving the hero icons, as the game crashes or draws them wrong (seen).
  `Reset()` (since 0.45.0) on a piece that moves (the minimap, the buttons, the selection icons; `Portrait.Reset()` for
  the portrait) puts it back: it ties it to no frame, gives it the size it had before its first move on that machine
  (the minimap its own drawn size) and scale 1, and lets the game's auto position on, as the game starts, so the game
  places it again, as nothing can ask the game for a frame's points. The game does not place a minimap moved with `Fill`
  by itself (seen 12-13: a black box with a stray dot), so the minimap is given points of its own, its bottom left at
  0.009375 across and 0.006875 up in the 4:3 area, as the game's `MiniMapFrame.fdf` says (since 0.50.0; 0.0097 and
  0.0070 before, measured from a picture). A command button is 0.039 square at 0.0434 across and 0.044 down from the
  next, an item button 0.03125 square at 0.04 across and 0.0382 down, as `CommandBar.fdf` and `InventoryBar.fdf`
  say. The files give no place for the command bar and the inventory bar (the engine places them: `SetAllPoints`),
  so the first button's corner of each is measured, against a difference picture of a reset HUD and the game's own, at
  1900 by 1013 in both graphics modes and at 1280 by 720 (seen 12-14), within a pixel; the minimap is exact (0 pixels
  differ in all three runs).
  Not checked in a window wider than 16:9 or with another race's HUD (the files hold one set for every race and for
  both graphics modes). When other pieces are still moved they are tied again 0.1 s after. It happens by itself when every frame a piece is tied to with `Attach` or `Fill` ends, so a piece
  does not stay black or leave a white dot where its frame was; one moved again after that moves from its own place.
  That the game places a piece it is let place again, and when, is not checked in the game.
  `OpenMenu()`, `OpenAllies()`, `OpenQuests()` and `OpenLog()` open the game's menu, allies, quest log and message log
  on that player's screen, as a click on the top bar's button does, even with the top bar or the HUD hidden, so a map's
  own button can stand in for them: `menu.Clicked += who => who.GameUi().OpenMenu();`.
  `Menu` holds the game's menu's own buttons, `Pause`, `SaveGame`, `LoadGame`, `Options`, `Help`, `Tips`, `EndGame` and
  `Return`, each with `Visible`, `Enabled` and `Text`, for that player's menu alone. The End Game panel the End Game button
  opens has `Restart`, `Quit`, `Exit` and `Previous`, and the quit confirmation its `ConfirmQuit` and `ConfirmCancel`
  buttons, each the same, and `ConfirmTitle` and `ConfirmMessage`, texts with `Visible` and `Text`, so a campaign mission's
  quit can be hidden or disabled without raw natives. The game's names for them (`QuitButton`, `ConfirmQuitMessageText`)
  are from its `.fdf` files; the confirmation's two texts are not yet seen in the game: a map that saves its progress to a
  file of its own can switch off Save Game, or give it its own word. An empty `Text` is the game's own label, and set
  empty again it puts back the label this machine read before the first set. A set is made at once and kept: in single
  player the game left what was set as it was when the menu closed and opened again, and when a button was set while the
  menu was open (seen in classic graphics, by reads of the game's frames), so nothing is set again each second; it is
  set again once the game's menu frames are back after a load, within a fraction of a second (they are not found at the load event itself, and are the game's own when found, seen 12-11; Moonwell looks every 0.1 s for 5 s). A button the game has not in some game (Pause, say) takes the set and does nothing.
  A disabled or hidden button's hotkey does nothing (S for Save Game), and a relabelled one keeps its letter (seen). Do
  not disable `Return` without a way back: it holds Esc too, so in single player neither R nor Esc closed the menu and
  the game stayed paused (seen); hiding it with `Visible = false` left Esc working, and the analyzer warns of a
  disabled one (MW0068). A way back that works: a click event on another of the menu's buttons (Help, say)
  that enables `Return` again and clicks it (`BlzFrameClick` on its `Handle`) closed the menu, as click events run
  while the menu pauses the game and key events do not (seen). On the screen (seen in classic graphics): a hidden
  button leaves its gap, as the others keep their places; a disabled one is greyed, its hotkey letter still marked; a
  relabelled one shows its label in plain yellow, with no letter marked, though its hotkey still works. Not seen yet:
  whether the game puts a button back in a game with several players, and what a load does to them.

  ```csharp compile
  foreach (var player in Player.Users) { player.GameUi().Menu.SaveGame.Enabled = false; }   // the map saves in its own way
  ```
  `ChatBox` is the game's chat box, the edit box a player types a chat line into, read only: `Text` is what the player
  has typed in it so far (empty when it is not open), `TextChanged += (who, text) => ...` runs at each change with the
  whole text (a letter, Backspace, a paste, and the clearing when a line is sent), and `Submitted += (who, line) => ...`
  runs when the player presses Enter, with the line typed (empty for an empty line). The game gives a map no read of the
  box's text and takes no set of it (`BlzFrameGetText` reads nothing and `BlzFrameSetText` changes nothing there, seen),
  so there is no setting `Text`, and the box has no `Visible`: it opens and closes by the player's Enter and Esc, and no
  event tells that (Esc runs `TextChanged` with nothing, as the clearing does, and not `Submitted`). When a line is sent
  the game's chat event comes first (a scope's `Chat` and `Command`), then `TextChanged` with nothing, then `Submitted`,
  so a map that wants the line itself, cheat words included, can use either. Each player has a box; it runs for the
  player who typed, on every machine, as the frames' events do (not checked with two players yet). The game names the
  box nowhere, so Moonwell finds it by its place in the game UI, which
  holds in the game version the check was made on (seen in classic and Reforged graphics); in a game laid out
  differently there is no box to hear and `Text` stays empty. No frame is made, and the listening costs a few events
  when a player types a line.

  ```csharp
  player.GameUi().ChatBox.Submitted += (who, line) => { if (line == "iseedeadpeople") who.Print("no cheats here"); };
  ```
  `Portrait.Fill(frame)` puts the portrait, the first unit selected, on a map's frame at its place and size: the game
  places the portrait across the whole window's width, not the 4:3 middle, so Moonwell works out where the frame is
  from how the map placed it and squeezes it for the window's shape, again every second and when the window changes
  (seen in classic and Reforged graphics). A frame tied to a piece of the HUD, or with no size, is refused, as its
  place cannot be known; the game has one portrait, so it shows in one frame at a time. The portrait draws over the
  frames beneath the HUD (`Screen.Add`) and under those over it (`Screen.AddOver`), so put the frame it fills beneath
  the HUD. A frame added to the portrait itself, `Screen.AddTo(frame, player.GameUi().Portrait, scope)`, draws over it
  (seen in classic and Reforged graphics).
  The game plays a unit's voice, when it is selected or ordered, only while the portrait shows. With
  `Portrait.Visible = false`, or the whole HUD hidden, the unit says nothing. `Portrait.PictureVisible = false` hides
  the picture and keeps the voice. With the whole HUD hidden, set `Portrait.Visible = true` as well:
  `ui.Visible = false; ui.Portrait.PictureVisible = false; ui.Portrait.Visible = true;`. A piece tied to a map's frame (`Fill` or `Attach`) shows over a hidden HUD without that, as the item buttons do, unless the map set it `Visible = false` (since 0.47.0, not checked in the game). A portrait filled into a frame
  off the screen keeps the voice too, but there is no call that puts it back in its own place (heard, classic
  graphics). In a
  development build, `-frames` writes the game's frame tree to `CustomMapData\Moonwell\frames.txt`:
  each frame's index under its parent, name, size, whether it shows and how many children it has. It walks the game UI, the world frame, the simple UI's parent and ConsoleUI, and writes a frame it reaches twice once (the simple UI's parent is not checked in the game by this walk; the game has given it with 8 children since 11-29).
- `Screen.AddTo(frame, gameFrame, scope)` adds a frame that shows only while one of the game's HUD frames shows, named
  as in the game's `.fdf` files (`"EscMenuMainPanel"`, the F10 menu; `"SimpleInfoPanelUnitDetail"`, one unit
  selected) or given as a piece (`player.GameUi().Portrait`). Under the F10 menu's panel, the minimap or the portrait
  the frame is the game frame's own child, placed from it. The rest of the HUD is simple frames, under which the game
  gives a map's frame another parent and it never draws (seen), so there Moonwell adds it over the HUD, placed as
  `AddOver` places it, and shows and hides it with the game frame, checked every 0.03 s on each player's machine. A
  String or Texture by name is error MW0057, as reading whether it shows crashes the game. A frame on the minimap draws
  whole past the 4:3 middle, added before the minimap is moved or after it, and after a load (seen at both sides of
  the window, in Classic and Reforged graphics, and after a load at the right, in Classic). For that, the first frame
  added there, whoever it is for, gives the minimap another parent on every player's screen, the one it moves under;
  left in its own place, the minimap looks the same (seen in both) and takes clicks and pings (seen in Classic).
- A window from the map's own `.fdf` comes whole: put the `.fdf` files in `assets/`, and the build lists them in a TOC
  the package loads after the game's. `new Panel { Template = "ShopWindow" }` makes one, and any kind takes a template
  of the map's, as a label with the font and size its `.fdf` gives. `window.Child<Label>("ShopTitle")` finds a part of
  the window by its name in the `.fdf`, at any depth, as the kind asked for: the same object each time, shown to the
  window's player, and ending with the window; the frames its kind's constructor adds are made in it. It is null, and
  reported, before the window is added or once it has ended, for a name the window lacks, for a part that has ended or
  was found as another kind, and for a `CheckBox`, `IconButton` or `ProgressBar`, which Moonwell draws from parts of
  its own. A window whose parts were found is not given out again when it ends, as the game cannot give back what was
  set on them. A template that inherits one of the game's (`INHERITS "EscMenuBackdrop"`) is made empty (seen), so the `.fdf`
  gives its look in full; a `SIMPLEFRAME` template is not made, as no kind is one (seen).
- `Handle` is the game's frame, for anything Moonwell does not do yet.
- Some of the HUD's parts that `Natives.BlzGetFrameByName` finds are a String or a Texture of a simple frame in the
  game's `.fdf` files, not frames of their own: `SimpleNameValue`, `SimpleClassValue`, `InventoryCoverTexture` and the
  info panel's texts among them. The game crashes to the desktop given one to `BlzFrameSetVisible`, `IsVisible`,
  `SetAlpha`, `SetLevel`, `SetEnable`, `SetScale`, `SetParent`, `GetParent` or `BlzDestroyFrame`, so that is error
  MW0057 when the name is written as text. Clearing its points, absolute points, a size and its text took one with no
  crash (seen).
- A game saved with the game's own Save Game and loaded loses every frame the map made: they keep their handles but
  show nothing, and setting them does nothing (seen). So Moonwell makes every frame on the screen again at the load,
  with all it keeps: text, colour, values, checks, visibility, size, places, tooltips, the frames found in a window's
  `.fdf`, and the events listened to; ended frames stay gone. Each player's HUD is set again as the map left it. The
  objects stay the same, but `Handle` is a new frame, so what the map did itself on it is redone in a game
  component's `OnGameLoaded`, which runs after. A text box loses the keyboard, and a slider being dragged stops.
