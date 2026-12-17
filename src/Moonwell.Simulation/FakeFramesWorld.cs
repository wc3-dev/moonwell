using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The game as the frames package sees it, faked: it records each frame the package makes and what it sets.</summary>
    public sealed class FakeFramesWorld : IFramesWorld
    {
        /// <summary>The action the package gave for each kind of frame event, by the game's FRAMEEVENT_ number.</summary>
        private readonly Dictionary<int, System.Action> fired = new Dictionary<int, System.Action>();

        private framehandle? eventFrame;

        private player? eventPlayer;

        private float eventValue;

        private string eventText = "";

        /// <summary>The TOC files loaded, in the order loaded.</summary>
        public List<string> LoadedTocs = new List<string>();

        /// <summary>The frames made, in the order made.</summary>
        public List<FakeFrame> Frames = new List<FakeFrame>();

        /// <summary>The fake behind each frame handle.</summary>
        private readonly Dictionary<framehandle, FakeFrame> frames = new Dictionary<framehandle, FakeFrame>();

        /// <summary>The frames a template makes under the one made from it, by name, as an .fdf gives them: a name that is a template itself makes its own.</summary>
        public Dictionary<string, string[]> TemplateParts = new Dictionary<string, string[]>();

        /// <summary>The handle of each fake, for a child asked for by index.</summary>
        private readonly Dictionary<FakeFrame, framehandle> handles = new Dictionary<FakeFrame, framehandle>();

        /// <summary>The size each template makes a frame, width then height; a template not listed makes one 0 by 0.</summary>
        public Dictionary<string, Vector2> TemplateSizes = new Dictionary<string, Vector2>();

        /// <summary>The templates the game does not have, as one from an .fdf whose TOC is not loaded: making a frame from one gives null.</summary>
        public List<string> MissingTemplates = new List<string>();

        /// <summary>This machine's window, in pixels; a case changes it to resize the window.</summary>
        public int WindowWidth = 800, WindowHeight = 600;

        /// <summary>A saved game is loaded: every frame made so far, the HUD's looked up ones too, is lost, and the HUD is the game's again, looked up anew (game facts, 11-06; the HUD's handles are a claim). The case then sends the load to the package.</summary>
        public void Load()
        {
            foreach (var fake in frames.Values)
            {
                fake.Lost = true;
            }

            named.Clear();
            GameFrames = new Dictionary<string, FakeFrame>();
            HudHidden = false;
            fadeSteps = 0;
            portraitBack = -1.0f;
            AutoPlace |= AutoPlaceAtLoad;
        }

        /// <summary>When the letterbox's fade began, how many steps it takes and has taken, and whether it fades out; no steps while there is none. What a load in a fade does to it is not known: it is let go.</summary>
        private float fadeFrom;

        private int fadeSteps;

        private int fadeStep;

        private bool fadeOut;

        /// <summary>When a fade's first step comes, in seconds after it begins; the rest come every 1/16 s. Over 0.5 s the last step was first read 0.47 to 0.57 s after the fade began (11-30): 0.125 puts it at 0.5625, near the latest, so what comes too soon is found, and 0.03 at about the earliest.</summary>
        public float FirstFadeStep = 0.125f;

        /// <summary>
        /// Follows a world's letterbox on this machine, whose fade steps about every 1/16 s (read 11-30, in Classic and
        /// Reforged graphics alike): each step gives the minimap, the portrait and every frame under them the same opacity,
        /// whatever was set, down to 0 as it comes and up to 255 as it goes, and nothing changes after the last. As it comes
        /// both read hidden; as it goes the minimap reads shown at once, and the portrait about 1/16 s after the last step
        /// (read). Reading shown is not being drawn: in a fade of 4 s the minimap was not drawn, though the frames over it
        /// were, and when it is in one of 0.5 s is not known. Frames under the screen's roots keep theirs. What it does to
        /// frames under the F10 menu's panel is not read, so nothing is done to those. That the steps are evenly apart is
        /// inferred: they were read every 0.03 s.
        /// </summary>
        public void Follow(FakeWorld game)
        {
            followed = game;
            game.LetterboxSet = (on, seconds) =>
            {
                fadeFrom = game.Time;
                fadeSteps = (int)(seconds * 16.0f + 0.5f);
                fadeStep = 0;
                fadeOut = on;
                portraitBack = -1.0f;
                HidePiece("MiniMapFrame", on);
                if (on)
                {
                    if (AutoPlace)
                    {
                        portraitWindow = WindowWidth + " by " + WindowHeight;
                    }

                    LetterboxPortrait = portraitWindow.Length == 0 ? "huge" : portraitWindow == WindowWidth + " by " + WindowHeight ? "in its box" : "too narrow";
                    HidePiece("origin 16 0", true);
                }
            };
            game.Stepped = () =>
            {
                while (fadeSteps > 0 && game.Time + 0.001f >= fadeFrom + FirstFadeStep + fadeStep / 16.0f)
                {
                    fadeStep++;
                    var gone = fadeOut ? fadeSteps - fadeStep : fadeStep;
                    FadePiece("MiniMapFrame", 255 * gone / fadeSteps);
                    FadePiece("origin 16 0", 255 * gone / fadeSteps);
                    if (fadeStep == fadeSteps)
                    {
                        portraitBack = fadeOut ? -1.0f : fadeFrom + FirstFadeStep + fadeStep / 16.0f;
                        fadeSteps = 0;
                    }
                }

                if (portraitBack >= 0.0f && game.Time + 0.001f >= portraitBack)
                {
                    portraitBack = -1.0f;
                    HidePiece("origin 16 0", false);
                }
            };
        }

        /// <summary>
        /// How the last letterbox on this machine showed its portrait, in Classic graphics (seen 11-30): huge, if auto
        /// position was off at the first; in its box, if it was on; and too narrow, in a window of another size, if it was
        /// on only at an earlier one. That the game places the portrait as a letterbox comes while it is on, and keeps that
        /// place, is inferred. Empty before the first.
        /// </summary>
        public string LetterboxPortrait = "";

        private string portraitWindow = "";

        /// <summary>When the portrait reads shown again; below 0 for never.</summary>
        private float portraitBack = -1.0f;

        private FakeWorld? followed;

        private float Now => followed?.Time ?? 0.0f;

        /// <summary>
        /// Whether the minimap is drawn: scaled, it is not until it is sized or tied in a later instant (read and seen
        /// 11-13, 14 and 30: its size 0.03 s or 0.1 s later draws it, in the same instant not). That giving it the scale
        /// it has already undraws it too is not seen, but taken so, so a scale given again where it is not needed is
        /// found. A window's new size also draws it, which is not faked.
        /// </summary>
        public bool MinimapDrawn()
        {
            var minimap = GameFrames["MiniMapFrame"];
            return minimap.ScaledAt < 0.0f || minimap.LaidAt > minimap.ScaledAt + 0.001f;
        }

        private void HidePiece(string name, bool off)
        {
            if (GameFrames.TryGetValue(name, out var piece))
            {
                piece.OffInFade = off;
            }
        }

        /// <summary>Whether a frame reads shown: it and every frame it is in are, and no letterbox or fade hides one of them.</summary>
        public bool ReadsShown(FakeFrame fake)
        {
            for (FakeFrame? at = fake; at != null; at = at.Parent)
            {
                if (!at.Shown || at.OffInFade)
                {
                    return false;
                }
            }

            return true;
        }

        private void FadePiece(string name, int alpha)
        {
            if (GameFrames.TryGetValue(name, out var piece))
            {
                Fade(piece, alpha);
            }
        }

        /// <summary>The fake behind a frame handle the package was given.</summary>
        public FakeFrame FrameOf(framehandle frame)
        {
            return frames[frame];
        }

        /// <summary>Makes a frame under a game frame, by name, and records it.</summary>
        private framehandle Root(string under)
        {
            var made = new framehandle();
            var fake = new FakeFrame { Under = under };
            frames[made] = fake;
            Frames.Add(fake);
            return made;
        }

        /// <summary>Registers a frame for a kind of event, recording it; every frame of a kind gets the same action.</summary>
        public void ListenFrame(framehandle frame, int kind, System.Action action)
        {
            Asked(frame).Listened.Add(kind);
            fired[kind] = action;
        }

        /// <summary>Makes a frame the tooltip of another; throws for one already given to a different frame, which crashes the game (seen 11-03).</summary>
        public void TipFrame(framehandle frame, framehandle tooltip)
        {
            var owner = Asked(frame);
            var tip = Live(tooltip);
            if (tip.TipOf != null && tip.TipOf != owner)
            {
                throw new System.InvalidOperationException("the game crashes: a frame given as one frame's tooltip was given to a second");
            }

            tip.TipOf = owner;
            owner.Tip = tip;
        }

        /// <summary>Adds a line to a frame's text, as the game's text area does.</summary>
        public void AddFrameText(framehandle frame, string line)
        {
            var fake = Asked(frame);
            fake.Text = fake.Text.Length == 0 ? line : fake.Text + "\n" + line;
        }

        /// <summary>Sets a frame's value.</summary>
        public void SetFrameValue(framehandle frame, float value)
        {
            Asked(frame).Value = value;
        }

        /// <summary>Sets a frame's range.</summary>
        public void SetFrameRange(framehandle frame, float min, float max)
        {
            var fake = Asked(frame);
            fake.Min = min;
            fake.Max = max;
        }

        /// <summary>Sets a frame's step.</summary>
        public void SetFrameStep(framehandle frame, float step)
        {
            Asked(frame).Step = step;
        }

        /// <summary>Limits a frame's text to a number of characters.</summary>
        public void LimitFrameText(framehandle frame, int characters)
        {
            Asked(frame).TextLimit = characters;
        }

        /// <summary>Gives the keyboard back from a frame on this machine, recording it.</summary>
        public void ReleaseKeyboard(framehandle frame)
        {
            Asked(frame).KeyboardReleases++;
        }

        /// <summary>The frame of the event being delivered.</summary>
        public framehandle EventFrame()
        {
            return eventFrame!;
        }

        /// <summary>The player of the event being delivered.</summary>
        public player EventPlayer()
        {
            return eventPlayer!;
        }

        /// <summary>The value of the event being delivered.</summary>
        public float EventValue()
        {
            return eventValue;
        }

        /// <summary>The text of the event being delivered.</summary>
        public string EventText()
        {
            return eventText;
        }

        /// <summary>Sends a frame event, as the game does, from the player in a slot: it reaches the package only when the frame was registered for the kind.</summary>
        public void Fire(FakeFrame frame, int kind, int slot, float value = 0.0f, string text = "")
        {
            if (!frame.Listened.Contains(kind))
            {
                return;
            }

            foreach (var pair in frames)
            {
                if (pair.Value == frame)
                {
                    eventFrame = pair.Key;
                }
            }

            eventPlayer = Player.Get(slot).Handle;
            eventValue = value;
            eventText = text;
            fired[kind]();
        }

        /// <summary>Loads a TOC file, recording its path.</summary>
        public bool LoadToc(string path)
        {
            LoadedTocs.Add(path);
            return true;
        }

        /// <summary>Makes a frame from a template, or by type when the template is empty, under a parent.</summary>
        public framehandle? MakeFrame(string type, string template, framehandle parent)
        {
            if (MissingTemplates.Contains(template))
            {
                return null;
            }

            var made = new framehandle();
            var under = Live(parent);
            if (SimpleGameFrames.Contains(under.Under))
            {
                // A map's frame under a simple frame of the game gets another parent, quietly (seen 11-13).
                under = Game("another parent of " + under.Under);
                parent = handles[under];
            }

            var fake = new FakeFrame { Type = type, Template = template, Parent = under, Wide = Wide(under) };
            if (TemplateSizes.TryGetValue(template, out var size))
            {
                fake.Width = size.X;
                fake.Height = size.Y;
            }

            frames[made] = fake;
            handles[fake] = made;
            Frames.Add(fake);
            frames[parent].Children.Add(fake);
            MakeParts(fake, template);
            return made;
        }

        /// <summary>Makes the frames a template makes under one made from it.</summary>
        private void MakeParts(FakeFrame under, string template)
        {
            if (!TemplateParts.TryGetValue(template, out var names))
            {
                return;
            }

            foreach (var name in names)
            {
                var part = new FakeFrame { Name = name, Parent = under };
                var handle = new framehandle();
                frames[handle] = part;
                handles[part] = handle;
                under.Children.Add(part);
                MakeParts(part, name);
            }
        }

        /// <summary>How many children a frame has.</summary>
        public int ChildCount(framehandle frame)
        {
            var fake = Live(frame);
            ChildAsked.Add(fake.Under);
            if (GameChildCounts.TryGetValue(fake.Under, out var count))
            {
                GameChildren(fake, count);
            }

            return fake.Children.Count;
        }

        /// <summary>The name of each frame whose children were asked for, a count or a child, in order: what a case reads to see which game frames Moonwell asked about.</summary>
        public List<string> ChildAsked = new List<string>();

        /// <summary>How many children the game's frames have, by name, for those that have any; their children are made at the first ask, named "name child i".</summary>
        public Dictionary<string, int> GameChildCounts = new Dictionary<string, int> { ["ConsoleUI"] = 6, ["SimpleInfoPanelUnitDetail"] = 14, ["origin 0 0"] = 15, ["origin 0 0 child 12"] = 2, ["origin 0 0 child 12 child 1"] = 4 };

        private int madeGameChildren;

        /// <summary>
        /// Adds a child to a game frame, by its name, as the game makes them later (seen 12-14: a command button's children come at the
        /// first cooldown, at the front or at the back): a square of that side, 0 for the zero-size ones, which read hidden unless told.
        /// </summary>
        public framehandle AddGameChild(string parent, float side, bool atFront, bool shown)
        {
            var under = Game(parent);
            madeGameChildren++;
            var child = Game(parent + " made " + madeGameChildren);
            child.Parent = under;
            child.Width = side;
            child.Height = side;
            child.Shown = shown;
            under.Children.Insert(atFront ? 0 : under.Children.Count, child);
            return handles[child];
        }

        /// <summary>Gives a game frame children up to a count, each a game frame of its own.</summary>
        private void GameChildren(FakeFrame fake, int count)
        {
            while (fake.Children.Count < count)
            {
                var child = Game(fake.Under + " child " + fake.Children.Count);
                child.Parent = fake;
                fake.Children.Add(child);
            }
        }

        /// <summary>A frame's child by index.</summary>
        public framehandle ChildAt(framehandle frame, int index)
        {
            var fake = frames[frame];
            ChildAsked.Add(fake.Under);
            if (GameFrames.ContainsValue(fake))
            {
                GameChildren(fake, index + 1);
            }

            return handles[fake.Children[index]];
        }

        /// <summary>A frame's parent; a game frame with none is given one, a game frame named "parent of name".</summary>
        public framehandle ParentOf(framehandle frame)
        {
            var fake = Live(frame);
            fake.Parent ??= Game("parent of " + fake.Under);
            return handles[fake.Parent];
        }

        /// <summary>Puts a point of a frame at a place on the screen: a point with no other frame.</summary>
        public void PinFrame(framehandle frame, int point, float x, float y)
        {
            var fake = Asked(frame);
            fake.Placed = AutoPlace ? "auto position on" : "auto position off";
            fake.Points.Add(new FakePoint { Point = point, Other = null!, X = x, Y = y });
        }

        /// <summary>Whether the game places its HUD's frames again when the window changes; true unless turned off.</summary>
        public bool AutoPlace = true;

        /// <summary>Each call that turned it on (true) or off, in order.</summary>
        public List<bool> AutoPlaceCalls = new List<bool>();

        /// <summary>Whether a load turns auto position on, as the game starts; what a load does to it is not seen. False keeps it as it was.</summary>
        public bool AutoPlaceAtLoad;

        /// <summary>Lets the game place its HUD's frames again, or stops it.</summary>
        public void AutoPlaceHud(bool on)
        {
            AutoPlace = on;
            AutoPlaceCalls.Add(on);
        }

        /// <summary>A frame's name.</summary>
        public string NameOf(framehandle frame)
        {
            return frames[frame].Name;
        }

        /// <summary>Shows or hides a frame on this machine.</summary>
        public void ShowFrame(framehandle frame, bool shown)
        {
            var fake = Asked(frame);
            fake.Shown = shown;
            fake.ShownOverHud = shown && HudHidden;
        }

        /// <summary>The fake behind a frame handle, counting the call.</summary>
        private FakeFrame Asked(framehandle frame)
        {
            var fake = Live(frame);
            fake.Calls++;
            return fake;
        }

        /// <summary>The fake behind a handle, which throws for a frame a load took.</summary>
        private FakeFrame Live(framehandle frame)
        {
            var fake = frames[frame];
            if (fake.Lost)
            {
                throw new System.InvalidOperationException("a frame a saved game's load took was used");
            }

            return fake;
        }

        /// <summary>Ties a point of a frame to a point of another.</summary>
        public void PlaceFrame(framehandle frame, int point, framehandle other, int otherPoint, float x, float y)
        {
            var fake = Asked(frame);
            fake.LaidAt = Now;
            fake.Placed = AutoPlace ? "auto position on" : "auto position off";
            fake.Points.Add(new FakePoint { Point = point, Other = Live(other), OtherPoint = otherPoint, X = x, Y = y });
        }

        /// <summary>Clears a frame's points, and what it covered.</summary>
        public void ClearFramePoints(framehandle frame)
        {
            var fake = Asked(frame);
            fake.Points.Clear();
            fake.Filled = null;
        }

        /// <summary>Sets a frame to cover another, all points; the points it had stay, as nothing says the game clears them.</summary>
        public void FillFrame(framehandle frame, framehandle other)
        {
            Asked(frame).Filled = Live(other);
        }

        /// <summary>Sizes a frame.</summary>
        public void SizeFrame(framehandle frame, float width, float height)
        {
            var fake = Asked(frame);
            fake.Width = width;
            fake.Height = height;
            fake.LaidAt = Now;
        }

        /// <summary>A frame's width, as last sized or as its template made it.</summary>
        public float FrameWidth(framehandle frame)
        {
            return frames[frame].Width;
        }

        /// <summary>A frame's height, as last sized or as its template made it.</summary>
        public float FrameHeight(framehandle frame)
        {
            return frames[frame].Height;
        }

        /// <summary>Gives a frame its model.</summary>
        public void ShowModel(framehandle frame, string model)
        {
            Asked(frame).Model = model;
        }

        /// <summary>Scales a frame.</summary>
        public void ScaleFrame(framehandle frame, float scale)
        {
            var fake = Asked(frame);
            fake.Scale = scale;
            fake.ScaledAt = Now;
        }

        /// <summary>Lets a frame take the mouse, or not.</summary>
        public void EnableFrame(framehandle frame, bool enabled)
        {
            Asked(frame).Enabled = enabled;
        }

        /// <summary>Sets a frame's opacity, and that of every frame under it, as the game does (read 11-30).</summary>
        public void FadeFrame(framehandle frame, int alpha)
        {
            Fade(Asked(frame), alpha);
        }

        private static void Fade(FakeFrame fake, int alpha)
        {
            fake.Alpha = alpha;
            foreach (var child in fake.Children)
            {
                Fade(child, alpha);
            }
        }

        /// <summary>Writes a frame's text.</summary>
        public void WriteFrameText(framehandle frame, string text)
        {
            Asked(frame).Text = text;
        }

        /// <summary>A frame's text as this machine has it: what was last written, or for one of the F10 menu's buttons the game's own label (see MenuLabels).</summary>
        public string FrameText(framehandle frame)
        {
            return Live(frame).Text;
        }

        /// <summary>Aligns a frame's text.</summary>
        public void AlignFrameText(framehandle frame, int vertical, int horizontal)
        {
            var fake = Asked(frame);
            fake.Vertical = vertical;
            fake.Horizontal = horizontal;
        }

        /// <summary>Paints a frame with a texture.</summary>
        public void PaintFrame(framehandle frame, string texture)
        {
            Asked(frame).Texture = texture;
        }

        /// <summary>Sets where a frame's corners sit on the screen.</summary>
        public void SpanFrame(framehandle frame, float left, float bottom, float right, float top)
        {
            var fake = Asked(frame);
            fake.Left = left;
            fake.Bottom = bottom;
            fake.Right = right;
            fake.Top = top;
        }

        /// <summary>This machine's window's width, in pixels.</summary>
        public int ClientWidth()
        {
            return WindowWidth;
        }

        /// <summary>This machine's window's height, in pixels.</summary>
        public int ClientHeight()
        {
            return WindowHeight;
        }

        /// <summary>Whether a frame is shown, as the test set it.</summary>
        public bool FrameShown(framehandle frame)
        {
            var fake = Asked(frame);
            for (FakeFrame? at = fake; at != null; at = at.Parent)
            {
                if (at.OffInFade || (HudHidden && at.HiddenWithHud && !at.ShownOverHud))
                {
                    return false;
                }
            }

            return fake.Shown;
        }

        /// <summary>Sets a frame's drawing level.</summary>
        public void LevelFrame(framehandle frame, int level)
        {
            Asked(frame).Level = level;
        }

        /// <summary>The game's frames, by name or as "origin kind index", that are simple frames: a frame made under one is given another parent, as the game does (seen 11-13).</summary>
        public HashSet<string> SimpleGameFrames = new HashSet<string> { "SimpleInfoPanelUnitDetail" };

        /// <summary>The name the chat box has here, as the game's frames are kept: the game UI's child 12's child 1.</summary>
        public const string ChatBoxName = "origin 0 0 child 12 child 1";

        /// <summary>The label the game gives each F10 menu button, on the frame that draws it, as read at the game's start (English, 3.0.1.24371, seen 12-04, the hotkey's letter marked in colour); a frame has it from its first lookup.</summary>
        public Dictionary<string, string> MenuLabels = new Dictionary<string, string>
        {
            ["PauseButtonText"] = "Pause Ga|Cffffffffm|Re",
            ["SaveGameButtonText"] = "|CffffffffS|Rave Game",
            ["LoadGameButtonText"] = "|CffffffffL|Road Game",
            ["OptionsButtonText"] = "|CffffffffO|Rptions",
            ["HelpButtonText"] = "|CffffffffH|Relp",
            ["TipsButtonText"] = "|CffffffffT|Rips",
            ["EndGameButtonText"] = "|CffffffffE|Rnd Game",
            ["ReturnButtonText"] = "|CffffffffR|Return to Game",
        };

        /// <summary>The game's HUD frames looked up, by name or as "origin kind index", made at the first lookup.</summary>
        public Dictionary<string, FakeFrame> GameFrames = new Dictionary<string, FakeFrame>();

        /// <summary>The game's frames the game does not have in this mode, by name: looking one up gives null. Set before the package installs.</summary>
        public HashSet<string> MissingGameFrames = new HashSet<string>();

        /// <summary>How many lookups of the game's HUD were made.</summary>
        public int Lookups;

        /// <summary>Whether the game's HUD is hidden on this machine.</summary>
        public bool HudHidden;

        /// <summary>The game's frames clicked on this machine, by the name they were looked up by, in order.</summary>
        public List<string> Clicks = new List<string>();

        /// <summary>Clicks a frame of the game's: kept by its name.</summary>
        public void ClickFrame(framehandle frame)
        {
            Clicks.Add(frames[frame].Under);
        }

        /// <summary>A frame of the game's HUD by name, the same fake at each lookup; one at another create context than 0 is kept as "name context".</summary>
        public framehandle? GameFrame(string name, int context = 0)
        {
            Lookups++;
            if (MissingGameFrames.Contains(name))
            {
                return null;
            }

            var key = context == 0 ? name : name + " " + context;
            Game(key);
            return named[key];
        }

        /// <summary>The game's frame of a name, made at the first ask.</summary>
        private FakeFrame Game(string name)
        {
            if (!named.TryGetValue(name, out var found))
            {
                found = new framehandle();
                named[name] = found;
                frames[found] = new FakeFrame { Under = name };
                if (MenuLabels.TryGetValue(name, out var label))
                {
                    frames[found].Text = label;
                }

                handles[frames[found]] = found;
                GameFrames[name] = frames[found];
            }

            return frames[found];
        }

        private readonly Dictionary<string, framehandle> named = new Dictionary<string, framehandle>();

        /// <summary>A frame of the game's HUD by origin, kept as "origin kind index".</summary>
        public framehandle? OriginFrame(int kind, int index)
        {
            return GameFrame("origin " + kind + " " + index);
        }

        /// <summary>Hides the game's HUD, or shows it.</summary>
        public void HideHud(bool hidden)
        {
            HudHidden = hidden;
            for (var i = 0; i < 6; i++)
            {
                var button = OriginFrame(7, i);
                if (button == null)
                {
                    continue;
                }

                frames[button].HiddenWithHud = true;
                frames[ParentOf(button)].HiddenWithHud = true;
                frames[button].ShownOverHud = false;
                frames[ParentOf(button)].ShownOverHud = false;
            }
        }

        /// <summary>Gives a frame another parent, or the one it has again, which sets its opacity and that of the frames under it to 255 (read 11-30 on a map's frame; the minimap left the frames over it alone).</summary>
        public void ParentFrame(framehandle frame, framehandle parent)
        {
            var fake = Asked(frame);
            var under = Live(parent);
            fake.Parent?.Children.Remove(fake);
            under.Children.Add(fake);
            fake.Parent = under;
            fake.Wide = Wide(under);
            if (!GameFrames.ContainsValue(fake))
            {
                Fade(fake, 255);
            }
        }

        /// <summary>Whether a frame made under another now draws past the 4:3 middle.</summary>
        private static bool Wide(FakeFrame parent)
        {
            return parent.Under == "ConsoleUIBackdrop" || parent.Wide;
        }

        /// <summary>Makes the whole-width root under the console's backdrop.</summary>
        public framehandle ScreenRoot()
        {
            return Root("ConsoleUIBackdrop");
        }

        /// <summary>Makes the over-the-HUD root under the game UI.</summary>
        public framehandle OverRoot()
        {
            return Root("GameUI");
        }

        private System.Action? mouseUp;

        private System.Action? escape;

        private bool eventLeft;

        /// <summary>How many times this machine was told to listen for mouse releases, and for Esc.</summary>
        public int MouseUpListens, EscapeListens;

        /// <summary>This machine's cursor, in pixels from the window's top left.</summary>
        public int MouseX, MouseY;

        /// <summary>Listens for every player's mouse releases.</summary>
        public void ListenMouseUp(System.Action action)
        {
            MouseUpListens++;
            mouseUp = action;
        }

        /// <summary>Listens for every player's Esc.</summary>
        public void ListenEscape(System.Action action)
        {
            EscapeListens++;
            escape = action;
        }

        /// <summary>Whether the release being delivered was the left button's.</summary>
        public bool EventLeftButton()
        {
            return eventLeft;
        }

        /// <summary>This machine's cursor's x.</summary>
        public int MouseScreenX()
        {
            return MouseX;
        }

        /// <summary>This machine's cursor's y.</summary>
        public int MouseScreenY()
        {
            return MouseY;
        }

        /// <summary>Sends a mouse release from the player in a slot, as the game does, when the package listens for them.</summary>
        public void ReleaseMouse(int slot, bool left = true)
        {
            if (mouseUp == null)
            {
                return;
            }

            eventPlayer = Player.Get(slot).Handle;
            eventLeft = left;
            mouseUp();
        }

        /// <summary>Sends an Esc from the player in a slot, when the package listens for it.</summary>
        public void PressEscape(int slot)
        {
            if (escape == null)
            {
                return;
            }

            eventPlayer = Player.Get(slot).Handle;
            escape();
        }
    }
}
