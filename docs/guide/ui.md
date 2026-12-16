# Quests, cinematics and the UI kit

[Guide](../guide.md)

## Quests

A quest is a line in the game's quest log (F9): main quests on the left, optional ones on the right. As with effects,
it is in a scope, which takes it out of the log when it ends.

```csharp
var sword = Quest.Create("Find the sword", "The blade lies in the crypt.", this);       // the new-quest message
var wolves = sword.AddRequirement("Wolves killed: 0/5");
wolves.Text = "Wolves killed: 3/5";                                                    // no message
wolves.Done = true;                                                                    // the quest-updated message
sword.Complete();                                                                      // completed: message, sound, flash
Quest.Create("Your own task", text, this, shownTo: hero.Owner, optional: true);       // in one player's log
Quest.Create("The hidden shrine", text, this, discovered: false).Discover();           // later: the new-quest message
```

- `Create`, `Discover()`, `Complete()`, `Fail()` and a requirement turned `Done` each show the game's quest message: a
  gold heading ("MAIN QUEST", "OPTIONAL QUEST COMPLETED", "QUEST UPDATED") and the title, for 20 s, with the game's own
  sound for it and the quest button's flash, as World Editor's Quest Message does. `quiet: true` leaves one out, and a
  quest's `Quiet` (or `Create(..., quiet: true)`) every one. The new-quest message of `Create` comes in the instant after,
  so it lists the requirements added on the lines after it.
- A requirement's `Text` changes with no message, so it can count. One turned done on a quest that is undiscovered,
  completed or failed shows none.
- `Title`, `Description` and `Icon` are read and set; `Quest.DefaultIcon` unless given. `IsOptional`, `IsDiscovered`,
  `IsCompleted` and `IsFailed` read the state. `Complete` after `Fail` turns it completed, and the other way round.
- The log shows an undiscovered quest as "Undiscovered Quest" with a "?" icon, a done requirement as "- text ( Completed
  )" and a completed or failed quest with "Completed" or "Failed" under its title (seen).
- `shownTo: player` puts the quest in that player's log only, with its messages: it is made on every machine and shown
  on that player's (seen in single player; enabling a quest for one player inside a local-player block is common practice in
  maps, but it is not seen with two machines yet).
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting and making are
  not.

## Cinematics

A cinematic plays a scene on its watchers' screens: a method that returns `IEnumerable<Wait>` and waits at each
`yield return`, as GDScript's `await` waits for a timer. Moonwell goes on with the method when the line, the fade or the
wait is over.

```csharp
public sealed class Intro : GameComponent
{
    private static readonly CameraSetup Gate = CameraSetup.Named("Gate");

    public override void OnGameStart()
    {
        var cine = Cinematic.Play(Scene, this);
        cine.Ended += skipped => cine.Camera().Reset();          // at the end, or after Esc
    }

    private IEnumerable<Wait> Scene(Cinematic cine)
    {
        yield return cine.FadeIn(1f);
        cine.Camera().Apply(Gate, 2f);                             // Moonwell.Input: every watcher's camera
        yield return cine.Say(arthas, "We march at dawn.", @"Sound\Dialogue\Arthas01.flac");
        yield return Wait.Seconds(2f);
        yield return cine.Say(uther, "As you command.");
        yield return cine.FadeOut(1f);
    }
}

Transmission.Play(uther, "Hold the bridge!", voice);              // a line in play, with no cinematic
```

A method of the same shape with no letterbox, watchers or skip, for a boss's phases or a wave's events, is run by any
scope: `scope.Run(Phases())` ([Components and reactions](components.md#components-and-reactions)).

- A cinematic is a scope: what is made on it (its lines, `cine.After` timers, effects, sounds, frames) ends with it, when
  the scene's method returns or at a skip, so a skip stops the scene at the step it is at. `Ended` runs after, with
  `true` for a skip: the place to set things up for play, whichever way it ended. The scene starts in the instant after
  `Play`, so `Ended` can be set first. A scene that throws is reported, and the cinematic ends.
- While it plays, each watcher's screen has the letterbox and no HUD, no controls (no orders, no camera moves, no
  cursor), the game's sounds lowered as its cinematic mode does, and the messages before it cleared. The map's frames
  beneath the HUD go with it (seen); those over it are hidden by Moonwell, but those made on the cinematic, as a
  `Screen.AddOver(new Label { Text = "Esc to skip" }, cine)`. `letterbox: false` keeps the HUD for a scene in play, its
  controls still off. Fog, the game's speed, the day and the random numbers are left as they are, unlike World Editor's
  cinematic mode: stop the day (`Game.DayStopped`) or show the place (`Reveal`) yourself.
- After the letterbox the game fades the HUD back in over 0.5 s. As it fades, the game gives the frames a map added to the
  minimap or the portrait (`Screen.AddTo`) the opacity the HUD has (read in Classic and Reforged graphics). So Moonwell
  keeps those over the minimap, `MinimapCluster`'s border too, hidden on the watchers' screens until 0.6 s after the
  cinematic ends. It then gives each its own `Alpha` and shows them all at once. One the map adds or shows before then
  waits too, and one it hides stays hidden; `Visible` reads what the map set throughout. A cinematic with a letterbox that
  starts before then keeps them hidden until 0.6 s after its own end. For a frame that must show right as the cinematic
  ends, use `Screen.Add` or `Screen.AddOver`. Frames over the portrait, which the game hides through the fade, get their
  own `Alpha` back too (seen in Classic and Reforged graphics). In the game the minimap itself is drawn near the end
  of the fade, at the same time as the frames over it or up to 0.15 s before them (seen). Frames on the F10 menu's
  panel, and a saved game loaded during a cinematic or the fade, are not tested in the game.
- Esc skips it once every person watching has pressed it (one press in single player). `skippable: false` turns that
  off, and `cine.Skip()` skips it from code. Esc is the game's skip-cinematic event, which comes on every press, also
  with the controls off, but not the press that closes the F10 menu (seen); a map that names `Keyboard` hears it too,
  as `Key.Escape`.
- `shownTo: player` plays it on that player's screen only, and only their Esc counts. A player watches one cinematic at a
  time: a new one for them ends the one before (not as a skip). `Cinematic.Of(player)` is the one they watch, or null.
- `cine.Say(unit, text, voice)` is a line of the scene, to its watchers: the unit's talking portrait in its owner's
  colour, its name (a hero's proper name, or `name:`) and the text, in the letterbox, and the voice. It lasts the voice's
  length, read on the first person's machine and shared, as music's lengths are; with no voice 2 s and 0.05 s a letter;
  `seconds:` sets it. The portrait stays 1.5 s more, unless the next line comes. The unit flashes red and the minimap is
  pinged at it, as the game's transmissions do. The subtitles show whatever the player's setting. A line starts once
  the letterbox is in, 0.6 s after `Play`: said while the HUD fades, the game shows its words and no portrait (seen).
  Once a piece of the HUD has moved (`player.GameUi()`), Moonwell lets the game place its HUD again while a letterbox
  is on that player's screen, and stops it as the letterbox goes, before it puts the moved pieces back. Without that the
  first letterbox's portrait filled most of the screen and not its box. With it the portrait was in its box with each
  kind of piece moved; after the window changed shape too, tried with the minimap and the portrait (seen in Classic
  graphics). Reforged graphics show no portrait in a letterbox, moved or not (seen).
- Esc that starts a cinematic, heard by a trigger of the map's own, does not also skip it: a press in the instant the
  cinematic starts is not counted.
- `Transmission.Play(unit, text, voice)` says a line with no cinematic: the portrait shows in the HUD's portrait place
  (seen). `Transmission.Play<Paladin>("Uther", text)` uses a unit class's portrait, for a speaker not on the map. Both
  take `shownTo:`, and a scene can `yield return` one; `IsOver` reads whether it is over.
- `cine.FadeOut(seconds)` covers the watchers' screens with black, or a `Color` (honouring `Color.A`, 0 to 255, for partial-opacity fades), and `cine.FadeIn(seconds)` uncovers
  them from it; a scene that starts with `FadeIn` starts black. A cinematic that ends covered fades back in over 1 s,
  and a newer fade of the game or of that player is left as it is.
- `Game.FadeOut(seconds)` and `Game.FadeIn(seconds)` do the same for every player's screen with no cinematic, as a
  round start does: `yield return Game.FadeIn(1f)` from black. `FadeOut` covers the screen with black, or a `Color`
  (honouring `Color.A` for end opacity), and
  it stays covered; `FadeIn` uncovers it from black, or a `Color` (honouring `Color.A` for start opacity), and takes the cover away after. Both return a `Wait`;
  seconds must be 0 or more (0 is at once). `player.FadeOut(seconds)` and `player.FadeIn(seconds)` fade one player's
  screen only; `FadeOut` is safe inside `Local.For`, `FadeIn` is not, as it makes a timer for its end. The game has one
  screen filter, so the newest fade of the game, a player or a cinematic wins, and an older fade's end leaves it be.
  The cover is over the terrain and units; the HUD, and the health bars of a player who has them on, stay over it
  (seen).
- `cine.Camera()`, with `Moonwell.Input`, changes the camera of every person watching, as a player's `Camera()` does.
  The camera stays where the scene left it: put it back in `Ended`.

## The UI kit

Add the `Moonwell.Kit` package (the template's `.csproj` has the line, commented) for UI made of parts on top of frames:
windows, tabs, lists, icon slots and rich tooltips. Each part is a frame: set it, listen to its events, add frames to it,
or inherit it.

```csharp
var bag = Screen.Add(new Window { Title = "Bag", Width = 0.3f, Height = 0.25f }, this, shownTo: owner);
var tabs = bag.Add(new Tabs());
var slots = tabs.Page("Gear").Add(new SlotGrid { Columns = 4, Rows = 3 });
slots[0].Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp";
slots[0].Tooltip = new RichTooltip { Icon = slots[0].Icon, Title = "Sword", Text = "+10 damage", Cost = "150 gold" };
slots.Moved += (who, from, to) => from.SwapWith(to); // synced: move the items too
var heroes = tabs.Page("Heroes").Add(new ScrollList<Unit> { Rows = 6 });
heroes.Items = party;
heroes.Show = (row, hero) => row.Text = hero.Name;
heroes.Picked += (who, hero) => who.Select(hero);
```

- `Window` is a panel 0.3 square with a `Title`, a close button (`Closable`) that hides it and runs `Closed`, and a
  title bar: a click on it picks the window up and the next puts it down, following that player's cursor on their
  screen alone until then; its new place reaches every machine when it is put down, as its `Offset` from the screen's
  centre. Only a window added to the screen moves, and `Movable = false` keeps it still. A frame added to a window with
  no place or size of its own covers the body, below the title.
- `Group = "main"` (since 0.60.0) makes a window one of a group: setting `Visible = true` on one hides the others of
  the group that the same player sees, so opening a window closes the one open. A window made for one player
  (`shownTo`) closes only that player's; one made for everyone closes the group's for all and is closed by any other's
  opening. Only a window added to the screen counts, and `Closed` does not run for one hidden this way.
  `ClosesOnEscape = true` has Esc hide the open windows that have it, for the player who pressed it, and run `Closed`
  with them: all the open ones, not the last opened. Esc is the game's own key too, and the map hears it as the game's
  skip-cinematic event. In a skippable cinematic the one press skips it and closes the window, `Closed` running first.
  With the game's F10 menu open the press closes the menu and the map hears nothing, so the window stays. A press
  after a click on a button of the window is not tried. Seen in Reforged graphics.

  ```csharp
  var stash = new Window { Title = "Stash", Group = "main", ClosesOnEscape = true };
  var forge = new Window { Title = "Forge", Group = "main", ClosesOnEscape = true };
  Screen.Add(stash, this, shownTo: player);
  Screen.Add(forge, this, shownTo: player);
  stash.Visible = false;
  forge.Visible = false;
  // later, from a key's reaction or a button: opening the stash closes the forge if it is open
  stash.Visible = true;
  ```
- `Tabs` has a row of tab buttons over its pages: `Page(title)` adds one and gives its panel. The first shows unless
  `Selected` is set; the chosen tab's button is turned off. A click on a tab shows its page and runs `Changed`.
- `ScrollList<T>` shows `Rows` rows (8 unless set) of its `Items`, as frames cannot be clipped: the rows stay and the
  items move through them, with the wheel or the two buttons at its side. `Show` writes an item onto its row, a button
  (its text unless set), and `Picked` runs with a clicked row's item. After changing the list itself, call `Refresh()`.
- `SlotGrid` is `Columns` by `Rows` icon slots (`IconSlot`, with its `Grid` and `Index`), 0.04 square unless
  `SlotSize` is set, sized by them. `new IconSlot()` is a slot the map places alone, as a paper doll's slots round the
  hero: 0.04 square unless sized, its `Grid` null and `Index` -1, dragged and swapped as a grid's are, and its own
  `Moved` runs when a slot is dropped on it. `EmptyIcon` is what a slot draws while it shows no icon, the game's black
  unless set. A slot showing an icon can be dragged, as frames are, onto another slot of any grid,
  which runs that grid's `Moved` with the two slots; an empty slot only takes drops. The grid keeps nothing but icons,
  so the map moves what the slots hold. `from.SwapWith(to)` in `Moved` swaps the two slots' icons and tooltips, and
  the tooltips move and do not end, as one set in place of another does; a handler that does not call it leaves both
  slots as they were.
- `RichTooltip` is a tooltip with an `Icon`, a `Title` and a `Cost` (written as the map likes, "150 gold") over its
  `Text`, 0.24 by 0.12 unless sized.
- `tooltip.FitText()` (since 0.35.0, with `Padding`) sizes a `Tooltip` or `RichTooltip` to its text, as wide as the longest line and as tall as the lines
  (a rich tooltip's title, icon and cost too), and `FitText(maxWidth)` no wider than that, wrapping the text inside it.
  The size comes from `Label.MeasureWidest` and is set once: call it again
  after the text changes. `Padding` is how far the text, and a rich tooltip's icon, title and cost, sit in from the
  edge: 0.024 unless set, which clears the game's ornate border, and a thinner `Template` can take less.
- A list, tabs and every other part keeps one set of values for everyone, as frames do: a click on a tab or the wheel
  over a list changes every player's view of it. Give each player a window of their own with `shownTo:`.
- `Kit.Theme` sets the look of the windows and rich tooltips made from then on, and a window's `Theme` its own:
  `Theme.PlayersRace` (unless set) is the game's window, which shows each player their own race's art; `Theme.Human`,
  `Orc`, `NightElf` and `Undead` show that race's to everyone. A theme is the template windows are made from and the
  colours of titles and text, so `new Theme { Window = "MyWindow" }` uses a window of the map's own `.fdf`. The build
  writes the four races' templates into a map that uses the kit, before the map's own `.fdf` files.
- `Kit.Theme` may be set in the map class's constructor (since 0.60.0), where the map's look is declared, as the build
  reads the class with no game: `Kit.Theme = new Theme { Window = "MyWindow" };`. A part made before it is set takes
  the default look, so set it there, not in a component that makes frames.
- `Theme.WindowAnchor` and `Theme.WindowOffset` (since 0.60.0) are where a window made in the theme stands on the
  screen, the centre unless set; at the centre, a window taller than 0.28 reaches the console's top on a 4:3 screen.
  With `WindowAnchor = FramePoint.Top` and `WindowOffset = new Vector2(0f, -0.05f)` windows hang from under the game's
  top bar, clear of the console (up to 0.16 from the bottom of the 4:3 middle) while a window is at most 0.39 high;
  the ping and time line, when the game shows it, reaches 0.045 down in the middle. A window 0.39 high at that place
  cleared the console at 1600 by 900 and at 1024 by 768 (seen in Reforged graphics). A window the map placed itself
  keeps its place when its theme changes.
- Every part, the HUD parts below too, takes `Kit.Theme` when it is made unless it is given a `Theme` of its own
  (`new UnitFrame { Theme = wow }`), and passes it down to its pieces: a unit frame to its bars, buffs and stats, a
  window to its title, close button and a ready window's tooltips, a talent window to its talents' tooltips. Setting
  `Kit.Theme` changes only the parts made after.
- A theme's `TitleSize`, `TextSize` and `BarTextSize` (in `Label.Size`'s units, 0 for the game's) and `Font` (a `.ttf`
  in the map's assets, as `Label.Font`) are the parts' text: titles of windows and tooltips, other text, and the text
  over a bar. A label takes them only when it is made, as the game reads a label's font and height from its template,
  so give a part its `Theme` before it is added; set later, a part's colours and textures change and its text keeps
  its size.
- A window's close button is the game's dialog button with an X label inside it, which fits where the button's own
  text was cut by its edge. `Theme.Close` names a texture for an icon button instead (WoW's red cross), at `CloseSize`
  (0.024 unless set) and `CloseInset` from the top right corner (0.014); `CloseButton` is the one shown, which a map
  may place again.
- `ShopWindow` is a ready shop: `Sell(new ShopEntry { Icon, Name, Text, Cost })` puts a good in it (four a line unless
  `Columns` is set), as an icon button with a rich tooltip, and `Remove` takes one out. A click runs `Bought` with the
  player and the good; the shop takes no gold and gives nothing, so the map does both there. Inherit `ShopEntry` to
  carry what is sold. `TooltipFor` (since 0.60.0) takes a function from the entry to a tooltip and gives each good a
  tooltip of the map's own in place of the window's, made when it is set and when a good is put in; give the tooltip
  the window's `Theme` to match. Set it again to make them anew when what they show has changed, as a comparison with
  the piece worn. Give a new tooltip each time, as the one before ends.

  ```csharp
  var shop = Screen.Add(new ShopWindow { Title = "Blacksmith" }, this, shownTo: buyer);
  shop.Sell(new ShopEntry { Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp", Name = "Sword", Text = "+10 damage", Cost = 150 });
  shop.Bought += (who, entry) =>
  {
      if (who.Gold >= entry.Cost)
      {
          who.Gold -= entry.Cost; // synced: give the item here too
      }
  };
  ```

  `Sell<T>(entry)` makes the window sell an item class itself: a click checks that there is a `Buyer`, that the good is
  in stock and that the player has its `Cost` in gold and its `Lumber`, takes them and gives the `Buyer` the item; a
  refusal shows the game's error line. `Stock` is the most the window holds (0, no limit) and `Restock` the seconds until
  one comes back; a good sold out is greyed, and `Left` says how many are left. The stock is the window's, shared by
  everyone it is shown to, and `Bought` does not run for such a good. The game gives no item's cost at runtime, so the
  entry carries it.

  ```csharp
  var potion = StandardItem.DefaultOf<Items.PotionOfHealing>();
  var shop = Screen.Add(new ShopWindow { Buyer = hero }, this, shownTo: hero.Owner);
  shop.Sell<Items.PotionOfHealing>(new ShopEntry { Icon = potion.Icon, Name = potion.Name, Cost = potion.GoldCost, Stock = 3, Restock = 30f });
  ```
- `SettingsWindow` is a ready settings window, one player's: a line for each setting, `Check(label, on)` a check box,
  `Slider(label, min, max, value, step)` a slider, and `Choice(label, "Slow", "Fast")` a button that steps through
  choices. Each gives a `Setting` with its `Value` and a `Changed` event, synced. The values are kept in the player's
  `kit-settings.txt` (`FileName`) and come back in their next game a moment after the window is added, running
  `Changed` once, so the map applies a setting in one place; a spoiled file, or a value out of range, is let be.
  Reading the file needs the `Moonwell.Objects` package, as every file does. `Choice(label, 1, "Easy", "Normal",
  "Hard")` starts at the choice number given, 0 is the first. A person with no file keeps each setting's own value and
  `Changed` does not run for it: read `Value` after adding the window, or call `setting.Set(setting.Value)`, which
  runs `Changed` for the value it has.
- `setting.Set(value)` (since 0.60.0) sets a setting from code as a click does: the line shows it, `Changed` runs with
  the window's player and their file is written. It is for a chat command, a preset or a test, synced and not inside
  `Local.For`; a value outside a slider's range or the choices, and a call before the window is added for its player,
  are reported and change nothing. Until the person's file has arrived the value is kept but not written, and the
  file's own value replaces it.

  ```csharp
  var settings = new SettingsWindow();
  var damage = settings.Check("Show damage numbers", on: true);
  var zoom = settings.Slider("Camera distance", 1650f, 3000f);
  zoom.Changed += (who, distance) => { /* synced: set that player's camera distance */ };
  Screen.Add(settings, this, shownTo: player);
  ```
- `Scoreboard` is a ready scoreboard: a row for each player in the game, in their colour, and a column for each
  `Column(score)` ([scores](stats.md#stats-and-scores)), `Column(name, player => number)` or `Column(name, player => text)`.
  When a team has more than one player, the players go under a line for each team with its totals. Rows are sorted by
  the first number column, highest first, or the one `SortBy(name)` names. A score's column follows the score by
  itself; call `Refresh()` once what another column reads has changed. It shows and hides with `Visible`; to show it
  while a key is held, set `Visible` in `OnKeyPressed` and `OnKeyReleased`.

  ```csharp
  var board = Screen.Add(new Scoreboard(), Game.Instance);
  board.Column(Kills);
  board.Column("Gold", player => player.Gold);
  ```
- `TreeView` is a tree of items in tiers and columns, as a research screen: add a `TreeItem` for each with its `Tier`,
  `Column` and `Needs`, and the tree places them, draws a line to each from what it needs and sizes itself to them. A
  `TreeItem` is an icon button, and everything it does is the map's: its `Clicked`, its `Tooltip`, its look, and a label
  added to it (a rank, a cost), which moves with it. Inherit it to carry what it stands for. `Enabled = false` greys an
  item and stops its clicks, but the game then shows no tooltip on it (seen); to grey one that still says what it needs,
  give it the game's grey copy as its `Icon` (`ReplaceableTextures\CommandButtonsDisabled\DISBTNSteelMelee.blp`) and
  check the need in `Clicked`. `Foot` is the height kept under each item for its labels, which the lines stay clear of;
  `ItemSize` (0.04 unless set), `ColumnGap` (0.03), `TierGap` (0.024), `Padding` (0) and `LineWidth` (0.002, 0 draws
  none) are the rest of the layout. The lines are in the tree's `Theme.TreeLine` texture, and an item's `LineTexture`
  draws the lines to it in another, over the rest, as once what it needs is done. `Needs` may name an item added later;
  a line is drawn only between items of the same tree, and goes round the items between. Set `Needs` again after
  changing its list.

  ```csharp
  public sealed class Research : TreeItem
  {
      public int Gold, Lumber;
      public float Seconds;
  }

  var tree = new TreeView { ColumnGap = 0.06f, TierGap = 0.02f, Foot = 0.015f, Anchor = FramePoint.TopLeft, Offset = new Vector2(0.04f, -0.05f) };
  var steel = tree.Add(new Research { Icon = @"ReplaceableTextures\CommandButtons\BTNSteelMelee.blp", Gold = 100, Seconds = 30f });
  var mithril = tree.Add(new Research
  {
      Icon = @"ReplaceableTextures\CommandButtons\BTNThoriumMelee.blp", Tier = 1, Column = 1, Gold = 250, Lumber = 100, Seconds = 60f,
      Needs = new[] { steel },
  });
  var cost = mithril.Add(new Label { Text = "250 gold", Alignment = FramePoint.Top, Width = 0.09f, Height = 0.012f });
  cost.Attach(FramePoint.Top, mithril, FramePoint.Bottom, 0f, -0.002f);
  mithril.Clicked += who => Start(who, mithril);  // synced: the map checks the need, takes the cost and runs the time
  var screen = Screen.Add(new Window { Title = "Research", Width = tree.Width + 0.08f, Height = tree.Height + 0.08f }, this, shownTo: player);
  screen.Add(tree);
  ```
- `TalentWindow` is a ready talent tree built on `TreeView`, one hero's. A talent is a class inheriting `Talent`, whose
  constructor sets `Name`, `Icon`, `Text`, `MaxRank`, `Tree`, `Row`, `Column` and `Needs<OtherTalent>(rank)`. The window
  adds it to the hero as a component at its first rank, so it can override reactions, and `OnRankChanged` runs at each
  rank with `RankScope` new, which ends at the next rank: a modifier held by it is that rank's. A click by the hero's
  owner learns a rank when the hero has a point, the talent is below its most rank, `Row × PointsPerRow` points (5
  unless set) are spent and the talent it needs is at its rank; `Learned` runs after. `Learn<Cleave>()` (since 0.60.0)
  does the same from code (a preset build, a demo, a computer player) and answers false when the click would learn
  nothing. The map gives the points (`tree.Points += 1`, as in `OnLevelUp`), shown under the grid. Talents that set
  `Tree = "Arms"` go on a tab of that name: the trees share the points, and a row opens by the points spent in its own
  tree; every talent of a window names a tree, or none does. `Ranks()` gives a list for a `[Saved]` field of a save
  class and `Restore(ranks)` brings it back, running each talent once at its rank; the save keeps `Points` itself.
  `Reset()` takes every rank back and gives the points back. A line runs to each talent from the one it needs on the
  same tab.

  `TooltipFor` gives each talent a tooltip of the map's own in place of the window's, made from the talent and its rank.
  It runs when it is set, when a talent is added, when its rank changes, when its row opens or shuts, when what it needs
  is met or lost, and when the window's `Theme` is set: give a new tooltip each time, as the one before ends. The window's
  own tooltips take its `Theme`; give the map's the same one to match. `TopLeftInset` is how far the talents (or their
  tabs) sit in from the window's top left corner, across and down (0.05, 0.05 unless set), `BottomRightInset` the
  space to the bottom right corner (0.05, 0.035), and `ColumnGap` (0.03) and `RowGap` (0.024, less for a tree of many
  rows) the space between talents; the window is sized from them.

  A talent made from a row of data (since 0.60.0) sets `Key` in its constructor, and another talent names it with
  `Needs("fireball", 2)`, as `Needs<Fireball>(2)` names a class; `Learn("fireball")` learns it by key,
  `window.Needed(talent)` is the talent a talent needs (as made to be read, for a tooltip) and `talent.NeedsRank` the
  rank. A key that is empty matches none. `new TalentWindow(player)` is the same tree for a player who has no hero:
  the talents are not put on a unit, so a talent holds what its `RankScope` holds and `talent.Player` is who it is
  for, and `Hero` is null. A click by that player learns; `Ranks()` and `Restore` keep the ranks as for a hero's tree,
  so a save made for one loads in the same window.

  ```csharp
  public sealed class Cleave : Talent
  {
      public Cleave()
      {
          Name = "Cleave";
          Icon = @"ReplaceableTextures\CommandButtons\BTNCleavingAttack.blp";
          MaxRank = 3;
          Column = 1;
      }

      protected override void OnRankChanged()
      {
          Hero.Modify(Stat.Damage, percent: 5 * Rank, heldBy: RankScope);
      }
  }

  var tree = Screen.Add(new TalentWindow(hero), hero, shownTo: hero.Owner);
  tree.TooltipFor = (talent, rank) => new RichTooltip { Theme = tree.Theme, Title = talent.Name, Text = 5 * rank + "% more damage" };
  tree.TopLeftInset = new Vector2(0.06f, 0.08f);  // for a look with a wider border
  tree.Add(() => new Cleave());
  ```
- Events run as frames' do: synced, with the player, and not inside `Local.For`.

### HUD parts

The kit's HUD parts are frames for a unit's frame, its bars, action buttons, a cast bar, a row of buffs, a list of the
units selected and the minimap with the player's resources. Each is laid out in the theme (`Kit.Theme.Hud` for the
border, `LifeBar`, `ManaBar`, `CastBar`, `Interrupted` and `Backing` for the bars), and each of its pieces is a frame of
its own, which a map may place again, size or give another texture.

```csharp
var frame = Screen.Add(new UnitFrame { Anchor = FramePoint.Left }, this, shownTo: player);  // clear of the HUD
frame.Show(hero);                               // icon, name, level, life, mana and buffs, followed from now on
frame.Add(frame.Life, 90, 45, 119, 12);         // a piece placed again, in Screen.DesignHeight units: Add with a place
                                                // moves a frame already added to this one
frame.Life.Bar.Texture = Looks.Wow.HealthFill;  // and given the map's own art
frame.Art.Texture = Looks.Wow.PlayerFrame;      // over the bars, under the texts

var fire = bar.Add(new ActionButton { Icon = @"ReplaceableTextures\CommandButtons\BTNFireBolt.blp", Hotkey = "Q" });
fire.Clicked += who => CastFireball(who);
fire.Cooldown(8f);                              // dark, then uncovered clockwise over 8 s
fire.Count = 3;

var cast = Screen.Add(new CastBar(), this, shownTo: player);
cast.Follow(hero);                              // the hero's casts and channels, as the game runs them
cast.Start("Fireball", 2.5f, @"ReplaceableTextures\CommandButtons\BTNFireBolt.blp");  // or driven by the map
cast.Channel("Drain Life", 5f);                 // drains over 5 s
cast.Stop();                                    // hidden, no interrupted look
cast.Interrupt();                               // red, "Interrupted", faded out

var selected = Screen.Add(new SelectionList { Anchor = FramePoint.Left }, this, shownTo: player);
selected.Follow(player);

var pet = Screen.Add(new PetFrame { Anchor = FramePoint.Left }, this, shownTo: player);
pet.Follow(hero);                               // hero.Pet, whichever it is; hidden while there is none

var party = Screen.Add(new UnitList { Anchor = FramePoint.TopLeft, Most = 4 }, this, shownTo: player);
party.Follow(player, unit => !unit.IsStructure && !unit.IsIllusion && unit != hero && unit != hero.Pet);

var cluster = Screen.Add(new MinimapCluster { Anchor = FramePoint.Right }, this, shownTo: player);
cluster.Follow(player);                         // their minimap in a border, with their gold, lumber and food
```

- `StatusBar` is a `Backing`, a `Bar`, an `OverlayBar` and a `Label` over both. A texture the map gives one of them,
  before or after `Follow`, is kept: following life, then mana, or another `Theme` changes only a piece still in the
  theme's texture. `Follow(unit, Vital.Life)`, `Vital.Mana`
  or `Vital.Experience` follows a unit, read 20 times a second on one timer for every part, and drawn again only when it
  changed; a dead or gone unit reads 0 (out of its most while it is dead, for mana and experience too), and `null` empties
  the bar. `Text` is `BarText.Values` (`123 / 450`, life
  rounded up as the game shows it), `Percent` or `None`.
- `Follow(unit, stat, outOf)` makes the bar any stat out of another stat or a number, as `bar.Follow(hero, Energy,
  MaxEnergy)`; the text works as for life. It is drawn again at once when either stat changes on that unit, not by the
  20-a-second poll, which only looks for the unit going: a removed unit reads 0 at once, though a removal changes no
  stat. Following something else, or `null`, drops the old following.
- `Overlay(stat)` draws a second layer over the bar for another stat of the followed unit, as a share of the bar's own
  most and never wider than the bar: `frame.Life.Overlay(Stat.Barrier)` fills a quarter of a life bar of 800 for a
  barrier of 200. `Overlay(null)` takes it off. `OverlayBar` is the layer's frame, in the theme's `OverlayBar` texture at
  `OverlayAlpha`, which a map may restyle.
- `Vital.Experience` is a hero's progress to its next level: the fill is `Hero.LevelProgress` and the `Values` text its
  experience past its level's out of what the next level needs (`300 / 600`); at the top level the last step shows
  full, and a unit that is no hero shows an empty bar.
- `StatList` is rows of a stat's name and value for one unit: `list.Show(hero, Stat.Armor, Stat.CritChance)`. A whole
  stat shows whole, another with at most one decimal, a large number as its digits (`300000000`), and a row is drawn
  again when its stat changes. A row's tooltip
  lists the base, then each modifier that counts (`+5`, `+20%`, `x1.5`, `+10 after` for a late flat) with what holds it,
  then those a stacking rule leaves out under "Left out:", drawn again when any modifier's numbers change, also one
  that is left out. A modifier is named by its holder: an item's carry by its
  item's class, a buff or a component by its class. `Show(null)` or no stats empties it.
- `UnitFrame` has `Portrait`, `NameLabel`, `LevelLabel`, `Life`, `Mana`, `Buffs` (a `BuffRow` below the frame), `Stats`
  (a `StatList` below the buffs, empty until the map calls `frame.Stats.Show(...)`, and emptied when the frame shows
  another unit) and `Art`, an empty image over the bars and under the texts for a map's own frame art. It is hidden
  until `Show(unit)`, and `Show(null)` hides it again. The portrait is the unit's icon, each machine its own as the graphics mode can give
  another, so its `Texture` reads empty; the name is each machine's own, as `ShowNameOf` gives it. To put the game's
  moving portrait in it, `player.GameUi().Portrait.Fill(frame.Portrait)`.
- `RoundPortrait = true` draws the icon's round copy, for a ring around it. The build makes the copies a `.looks.csv`
  asks for, and one row asks for every icon the object data names ([Assets](build.md#assets)); an icon with no copy stays square.
- `Clickable = true` makes a click anywhere on the frame select its unit alone, for the player who clicked. The click
  lies over the frame's pieces, and not over the buffs and stats below it.
- A map's own class of `UnitFrame` overrides `OnShown(Unit shownUnit)`, which runs each time the frame has shown a unit,
  once its pieces show it, whoever called `Show`; `Show(null)` runs none. A list's entry can be shown the same unit again.

  ```csharp
  public sealed class HeroCard : UnitFrame
  {
      public HeroCard() => RoundPortrait = true;

      protected override void OnShown(Unit shownUnit) => Art.Texture = shownUnit is Hero ? Looks.Wow.Elite : Looks.Wow.Plain;
  }
  ```

- `PetFrame.Follow(unit)` shows the unit's `Pet` ([Pets](spells.md#pets)) and the next one when it changes, read 20 times a
  second, and hides while there is none. It is a `UnitFrame` laid out by `Compact()` and `Clickable`, which a map may
  change. `Follow(null)` follows no one, and `Followed` reads the unit.
- `ActionButton` is an icon button with `Hotkey` (the key's text in the top right corner; it only shows the key, see
  below), `Count` (a number in the bottom right, `null` for none) and `Cooldown(seconds)`, which darkens the icon and
  uncovers it clockwise from the top until the time is up; `Cooldown(0)` ends it and `CooldownLeft` reads what is left.
  `Selected` shows a frame of four edges round the button, in `Theme.Selected` (the game's yellow team colour unless
  set), for the chosen one of a row; it is only a look, the map's click handler sets it. The button still takes clicks
  while it cools. The sweep is 64 dark images the build writes into a map that uses the
  kit: the game's own sweep model, put in a frame, draws at a size of its own, dark blue, with a second sweep standing
  under it (seen 11-14).
- `GameButton` (since 0.37.0) is Kit's look laid over one of the game's own command or item buttons, which keep casting, targeting and
  their own cooldown: an `ActionButton` cannot be one, as it is a button of the map's own. Add it to the screen with `Screen.AddOver`, as the game's
  button draws over a frame beneath the HUD and hides Kit's sweep, hotkey, count and `Selected` frame (seen 12-13; a
  development build warns for one added with `Screen.Add`), size it
  (0.04 square unless set), and `Follow(player, place)` puts the player's game command button of that place on it with
  `MovablePiece.Fill` (0 to 11 on the card, from the top left, four to a row) or `FollowItem(player, slot)` the item
  button of that slot (0 to 5). A second `Follow` is refused: a game button cannot be taken off a frame it fills. What
  Kit draws over the game's button takes no click, so the click reaches it: the sweep, `Hotkey`, `Count` and `Selected`
  as on an `ActionButton`. The sweep follows the cooldown of the first selected unit's ability that sits on that place
  (`Ability.ButtonRow` times four plus `ButtonColumn`) as a share of the full cooldown when it was first seen running, or
  the longest left seen; an item button shows the charges of the item in that slot of that unit while it has any, else
  the `Count` the map set. `Hotkey` and `Count` are set in from the button's edge by the thickness of `Selected`'s frame
  (0.002), so the frame does not cover them (since 0.45.0); while the place followed holds nothing, no ability of the
  selected unit on that place and no button of the game's shown there, no item in that slot, or nothing selected, Kit's sweep, `Hotkey` and `Count` are hidden,
  and shown again when it fills. The selection is read 20 times a second and when it changes.
  The game draws its own hotkey letter, charges number and cooldown sweep on its button, so they would show beside
  Kit's. Since 0.51.0 the player's machine hides them as child frames of the game's button, while Kit shows its own,
  and finds each by what it is, not by its place. The game makes a command button's children when it needs them, in no
  fixed order: a fresh one has one child, the hotkey letter (0.015625 square); after a cooldown it has two more with
  no size, in front of the letter on one button and behind it on another (seen 12-14, classic and Reforged,
  3.0.1.24371). So the children are looked up again whenever their number differs from the one last seen, which is
  read at every read of the button. The first child of a command button that has a size is the game's hotkey letter,
  hidden while `Hotkey` is set. The children with no size are the sweep and what goes with it: only `HideGameSweep =
  true` hides them (for a button that draws its own sweep), both, at every read, as the game shows them again and the
  sweep reads hidden while it draws. Which of the two draws the sweep when the letter comes last is not known, nor
  what else a child with no size could be on a button. An item button has two children, both with a size, from the
  start: the first is the charges, hidden while Kit's count shows, the second the hotkey letter, hidden while `Hotkey`
  is set. `KeepGameLabels = true` keeps the letter and the charges. The cooldown's number is no child frame and cannot
  be hidden. A child that reads shown is set hidden, again at each read, as the game shows the children again when it
  shows the button, 0.3 s after the unit is selected again. When the button ends or is hidden, each child this hid is
  given back as it read before (a child with no size that read hidden stays hidden), whether it was found at first or
  later. Only the first child with a size of a command button is hidden: a shop's button has a countdown for sold-out
  stock, a child with a size after the letter and the two without (seen once, in a probe), which Kit draws no
  counterpart of, so it stays; a `GameButton` over a shop's sold item was not seen. An item button followed after its
  unit was selected, before anything listened for selections (a map listens when its code reads `Selection` or writes
  a selection reaction, and a `GameButton` listens from its `Follow`), has no unit to read until the selection
  changes: while the game shows its item button, Kit's `Hotkey` and `Count` show and the game's are hidden, and the
  slot's item and charges are read from the next change of the selection on (seen 12-14: before this the game's letter
  and charges showed and Kit's hotkey did not, until the unit was selected again). The count of a button's children is
  read on every machine and a lookup follows it, as a lookup of a frame gives a handle id, so machines whose button
  has another number of children look up another number of handles: not checked in a game with two players. Reads of
  the children's sizes and visibility, and the sets, are the player's machine's alone. Not checked in the game:
  whether Kit's frames draw over the game's button, which unit's card the game shows with several selected (the first
  selected unit is used), the cooldown of an item, and the hotkey, which the map gives.
- A key that presses an action button is the map's, from `Moonwell.Input`:

  ```csharp
  public sealed class ActionKeys : PlayerComponent, IKeyWatch
  {
      public void OnKeyPressed(Keyboard keyboard, Key key)
      {
          if (key == Key.Q) { CastFireball(Player); }
      }
  }
  ```

- `CastBar.Follow(unit)` shows the unit's casts as the game runs them, from each spell's effect: a casting time
  (`cast.CastSeconds`, as Flame Strike's) fills the bar, and a channel (`cast.ChannelSeconds`, a spell based on
  Channel) drains it; a spell with both shows its casting time, and an instant spell shows nothing. The game's own
  channels have no channel time to drain: Blizzard fills over its casting time (1 s) and stays full until it ends. The spell's name and icon are the game's, each machine its own, as the
  name is in each player's language (`label.ShowNameOf(ability)` shows it; reading it yourself is MW0002 outside
  `Local.For`), so `Label.Text` reads empty. The bar then waits, full or empty, for the spell's end: one that ran to its
  end hides it, and one stopped early, by a stun, an order, a death or the unit's next cast, shows `Interrupted`.
  `Follow(null)` follows none, and following another unit hides a followed cast on the bar. `Followed` reads the unit.
- The map can drive it too: `Start(name, seconds, icon)` shows it and fills it over the seconds, then hides it;
  `Channel(name, seconds, icon)` starts it full and drains it the same way; `Stop()` hides it at once with no
  interrupted look; `Interrupt()` fills it in the theme's `Interrupted` texture, says `InterruptedText` and fades it
  out over half a second. A `Start` or `Channel` replaces a cast running or fading, a followed one too, until the
  unit's next cast. `Casting` reads whether a cast or channel is on the bar, `Channeling` whether it drains. Its bar
  starts at the icon's edge and runs to inside the theme's `Hud` border, or, in a theme with none (`Hud = ""`), across
  the rest.
- `BuffRow.Show(unit)` shows the unit's buffs that have an icon, in the order they came on, with the seconds left under
  each (`2m` from a minute on, nothing for a buff with no expiry). `Show(unit, harmful: true)` shows only the buffs
  marked `IsHarmful` (crowd control reads harmful too) and `harmful: false` only the others, for a row of buffs and
  one of debuffs. The icon is the buff class's `HudIcon`, set in its
  constructor; with none, a declared buff class shows its object data's `Icon`, which the build writes into the map, as
  the game gives no buff's icon while it runs. A buff with neither is left out, and so are the game's own buffs that
  have no Moonwell class. Eight to a line unless `Columns` says otherwise.

  ```csharp compile
  public sealed class Burning : Buff
  {
      public Burning()
      {
          Duration = 6f;
          HudIcon = @"ReplaceableTextures\CommandButtons\BTNImmolationOn.blp";
      }
  }
  ```

- `SelectionList.Follow(player)` shows one small `UnitFrame` (icon, name, life and mana) for each unit the player has
  selected, up to 24, in the order selected, one column down unless `Columns` is set. It changes with
  `OnSelectionChanged` and drops a unit that dies or goes at once. It is as high as the entries showing, so it is best
  placed by its top (`Anchor = FramePoint.TopLeft`). A click on an entry selects that unit alone, for the player who
  clicked; frames do not see Shift, so there is no Shift-click. `Entry = () => new PartyFrame()` makes a
  map's own `UnitFrame` class for each, set before `Follow`; `Compact()` lays a unit frame out as Kit's own entries are
  (icon, name and two thin bars, 0.14 by 0.036), for an entry that adds a backing or textures to the default. Kit's own
  entries take the list's `Theme`, the one of the moment the list was made. The game's active subgroup (Tab) is not shown: no native
  reads it.
- `UnitList` shows units whether selected or not, as a party's frames, with `SelectionList`'s entries, click, `Entry`,
  `Theme` and `Columns`, and at most `Most` of them (24 unless set).
  - `Follow(player, filter)` shows the player's living units the filter takes. They are read four times a second, so a
    new unit, or one the filter now takes, shows within a quarter second, after those there, which keep their places.
    One that dies leaves at once. The filter runs on every machine, so it may not read this machine's own state.
  - `Follow(units)` shows a list the map keeps (a `List<Unit>` or `List<Hero>`), in its order, read 20 times a second:
    add to it and remove from it. A dead unit stays, with no life, until the map takes it out, as a hero waiting to be
    revived; one that has left the game is not shown. `Follow(null)` empties it.
- `MinimapCluster.Follow(player)` puts the player's own minimap on `MapArea`, scaled to fit, draws a border over it and
  shows the player's gold, lumber and food below (`GoldLabel`, `LumberLabel` and `FoodLabel`, each with an icon), read
  20 times a second. Add it for that player only (`shownTo`). While it follows a player, the minimap shows and hides
  with it, also while the HUD is hidden (`player.GameUi().Visible = false`), and it sets the minimap's `Visible`
  itself, so hide the cluster instead. `Follow(null)` empties the texts, and the minimap stays where it is, as it
  does once the cluster ends. To size the minimap, size `MapArea`: the minimap keeps its shape and fits inside it
  within a second.
  - The border is the theme's `MinimapBorder`, a square one the build writes into a map that uses the kit, or the
    cluster's own `BorderTexture`. It reaches a little past the minimap's sides, so a map's own texture must be clear
    where the map shows, and the minimap takes clicks there as usual (seen). It draws whole at the window's sides too,
    in a 4:3, a 16:9 and a wider window (seen in classic graphics). After a cinematic with a letterbox it shows again once
    the HUD has faded back in, as every frame over the minimap does.
  - The game cannot cut the whole minimap round. `Natives.BlzChangeMinimapTerrainTex` with a picture that is clear
    outside a circle cuts only the ground: unit dots, icons and pings still draw in the corners, and the fog of war
    fills them (seen). A border texture of a ring with solid corners round a clear circle makes it look round, and
    hides the ground, dots, icons and fog in the corners; a ping's ring can still show past it (seen).

## Boards and dialogs

A multiboard is the game's table in the top right; a leaderboard its list of names and numbers there; a dialog its
popup of buttons. As with effects, each is in a scope, which ends it when it ends.

Where they stand, seen on a window 1600x900 (12-16; every size scales with the window's height), in pixels: a board of
n rows is 205 wide and 36 + 21 n high, from 5 off the right edge and 67 down; a leaderboard of 5 rows is 291 wide and
154 high, from 15 off the right edge and 59 down; the timer window is as wide as the leaderboard and 36 high, from 59
down. Shown together, the timer is on top, the board below it from 105 down, and the leaderboard below the board.

```csharp
var board = Board.Create("Kills", Player.Users, this);                  // a row for each player
board.Column("Player", p => p.ColoredName);
board.Column("Kills", p => kills[p].ToString(), width: 0.03f);
Every(0.5f, board.Refresh);                                              // read the rows again

var info = Board.Create("Round 3", columns: 2, rows: 2, this, shownTo: player);  // cells by hand
info[0, 0].Text = "Wave";
info[0, 1].Text = "3 of 10";
info[1, 0].Icon = @"ReplaceableTextures\CommandButtons\BTNFootman.blp";

var top = Leaderboard.Create("Team gold", teams, this);
top.Label(t => t.Name).Value(t => gold[t]);                              // sorted, highest first
Every(1f, top.Refresh);

var mode = Dialog.Create("Pick a mode", this);
mode.AddButton("Easy", who => votes[who] = Mode.Easy, hotkey: 'E');
mode.AddButton("Hard", who => votes[who] = Mode.Hard, hotkey: 'H');
mode.ShowTo(Player.Users);

var timer = After(30f, () => Start(MostVoted(votes)));                    // the map's timer
TimerWindow.Show("Mode selection", timer, this);                         // the game's timer window, counting it down
```

- `Board.Create(title, rows, scope)` makes a row for each of the rows, any list (players, teams, heroes), and
  `Column(name, row => text)` a column, with `width:` (`Board.DefaultWidth`, 0.06, unless given) and `icon: row => path`.
  When any column has a name, the first row is the names, in the game's gold. `Refresh()` reads the rows again and
  writes only the cells that changed; it runs by itself in the instant after `Create`, so the columns added on the next
  lines show, and after that when the map calls it, as in `Every` above.
- `Board.Create(title, columns, rows, scope)` makes a board of empty cells. `board[row, column]`, from 0, has `Text`,
  `Icon` (none unless set), `Color` (white unless set) and `Width`; `Title`, `Rows` and `Columns` are read and set. A cell
  outside the board is reported. A cell kept past a change of `Rows` or `Columns` that took its place away is not the
  board's any more: writing to it shows nothing, even once the board grows again (a development build reports it), so
  read `board[row, column]` again after a resize. Colour codes work in a text.
- A player sees one multiboard, the newest shown to them; when it ends, or is set `Visible = false`, the one before
  shows again, and set `Visible` again it is the newest (seen). A board hides while the game's tooltip for a button
  shows, as it would cover it and no frame change puts it under (seen): `HidesForTooltips = false` keeps it.
- `Leaderboard.Create(title, rows, scope)` makes a leaderboard, `Label(row => text)` (a player's name unless given) and
  `Value(row => number)` its rows, sorted highest first, and `Refresh()` reads them again, as a board's does. The game
  keys each row to a player slot, and two rows on one slot crash it (seen), so Moonwell gives row 1 slot 1, row 2 slot 2,
  and a leaderboard shows at most `Leaderboard.MaxRows`, 24: the rest are left out and reported. A player sees one
  leaderboard, the newest shown to them, as with multiboards, and a leaderboard shows beside a multiboard (seen).
- `shownTo: player` makes a board or leaderboard for that player: it is made on every machine and shown on theirs
  (seen in single player; with two players it is not checked yet).
- `Dialog.Create(message, scope)` makes a dialog and `AddButton(text, who => ..., hotkey: 'E')` a button: its action
  runs with the clicking player, as a synced event, so it may change the game, and the click closes the dialog for that
  player. `ShowTo` takes a player or a list of them; `IsShownTo(player)` reads whether it is on their screen now.
- A player sees one dialog at a time: one shown while another is up waits, and shows once that one is answered or
  ended. A dialog shown from a button's action waits behind those waiting already. `End()` takes it off every screen.
- In single player a dialog pauses the game while it shows (seen), so a timer that waits for the answers waits too.
  14 buttons fit on the screen (seen); a development build reports more than `Dialog.MaxButtons`.
- `dialog.Click(player, index)` (since 0.60.0) answers a dialog from code, as a click on the button does: the dialog
  closes for that player, the one waiting behind it shows, and the button's action runs with the player, in the call.
  It gives true when it ran, false when the dialog is not on that player's screen (it waits behind another, was
  answered or has ended), and throws an `ArgumentException` for an index that is no button. A map that plays itself
  for a test answers with it; a simulation has `World.ClickDialog` for the same. Where a dialog pauses the game no
  timer runs, so a timer cannot answer it: call `Click` in the same instant as `ShowTo`.
  Seen in single player (12-16): the action ran in the call, the game was not left paused, a timer started after the
  click ran on time, and with a second dialog in line it showed at once and `Click` answered it too.
- `TimerWindow.Show(title, timer, scope)` puts the game's timer window (top right) on a Moonwell `Timer`, which the
  game's own window cannot read: the window counts on a timer of its own and is set again to the timer's `Remaining`
  when it is off by more than 0.05 s, checked every 0.25 s, so it follows a repeating timer into its next interval. It
  ends with its scope, and by itself once its timer has ended. `Title`, `TitleColor` and `TimeColor` (white unless
  set) and `Visible` are read and set; `shownTo: player` shows it on that player's machine only. Several windows stand
  in one row at the top right, the first made at the right end and each new one to the left of the last, without
  overlapping; when one ends, those made after it move right to close the gap, and a new one goes at the left end
  (seen, three and four windows). When the one at the right end goes, the game would leave space there, so Moonwell ends
  the others' game windows and makes them anew in their order (their `Handle` changes). Hiding a window ends the game's
  window, so those made after it close the gap; showing
  it again makes a new game window at the left end of the row, with the same title, colours and time left, so the
  windows do not overlap (`Handle` is null while hidden).
- Reads give what the map set, the same on every machine, so they are fine inside `Local.For`; setting, making and
  showing are not. `Handle` on each is the game's, for anything Moonwell does not do.

A vote is a dialog, a map and a timer:

```csharp
var votes = new OrderedMap<Player, Mode>();
var mode = Dialog.Create("Pick a mode", this);
mode.AddButton("Easy", who => votes[who] = Mode.Easy);
mode.AddButton("Hard", who => votes[who] = Mode.Hard);
mode.ShowTo(Player.Users);
After(15f, () =>
{
    mode.End();
    Start(MostVoted(votes)); // the map's own
});
```

## Colours and text

`Color` is a colour as the game takes it, each part 0 to 255: `new Color(255, 204, 0)`, `Color.FromHtml("#ffcc00")`,
the named ones (`Color.Red`, and `Color.TooltipGold` for the game's own gold) and `Color.Of(PlayerColor.Blue)`. `Lerp`,
`Darkened`, `Lightened`, `Inverted` and `Color.FromHsv` make one from another, as in Godot. `unit.Tint(color)` takes
one too.

`"Gold".Colored(Color.TooltipGold)` colours text, and `player.ColoredName` is a player's name in their colour. Letter by
letter: `Rainbow()` (a shift turns it round), `Gradient(a, b)` through two colours or more, `Alternate(a, b)` and
`Confetti()`; `Highlight("Stun", Color.Red)` colours a word wherever it appears.
`"Victory".Sweep(Color.Gold, Color.White, time)` draws a band of white in gold where it is at that time, moving 20
letters a second; `SweepShape.Wide`, `Sharp`, `Comet` and `Repeating` (a new band every second) change its shape. A
screen line shows 1,023 characters, and a colour code takes 10: `Rainbow` and `Gradient` share codes on a long text to
keep within them, while `Alternate` and `Confetti` fit about 90 letters. The game shows no alpha in text, and `|r` goes
back to white, not to an outer colour. `Text.Clock(125f)` writes "2:05", and `Text.TimeOfDay(6.5f)` "06:30".

`Text.ToInt("12abc")` and `Text.ToReal("1.5")` read a number from typed text as the game's `S2I` and `S2R` do, and
give the same in a test: digits up to the first other character, 0 when there are none (also for `null`). `ToInt`
skips spaces, takes one sign, and holds at the integers' ends (`"99999999999"` is 2147483647), where `int.Parse`
throws; `"0x10"` is 0 and `"1.9"` is 1. `ToReal` skips no space (`" 1.5"` is 0), reads no exponent (`"1e3"` is 1) and
reads the digits in the game's floats, cut toward zero, so compare it with a margin, not with `==`. Only the first nine
digits count (from the first one that is not 0): later digits before the point add a factor of ten each, and later
digits after it are not read.

A label or floating text moves its colours by itself with an `Effect`: `TextEffect.Rainbow()` turns the rainbow, its
colours flowing along the text, once round in 2 s unless `seconds:` is set, and `TextEffect.Sweep(main, sweep, shape)`
passes a band again and again, 20 letters a second unless `speed:` is set.

```csharp
var title = Screen.Add(new Label { Text = "Victory" }, this);
title.Effect = TextEffect.Rainbow();                                        // turns by itself
var sign = FloatingText.Create("Shop", x, y, this);
sign.Effect = TextEffect.Sweep(Color.TooltipGold, Color.White, SweepShape.Comet, speed: 10f);
title.Effect = null;                                                        // stands still again
```

Moonwell redraws every moving text 32 times a second on one timer, counting from when the effect is set, until the
`Effect` is set to null or the text ends. `Text` reads the words as set, and a new `Text` keeps the effect; `Color` is
not drawn while it runs (a floating text's alpha and fade are). A label's `ShowLocal` and `ShowNameOf` text take it too.
A redraw is mostly the colouring in Lua: about 0.1 ms for 13 letters and 0.2 to 0.4 ms for 53 (seen), so each moving
text of 13 letters takes about 3 ms of every game second, and one of 53 about 11.
