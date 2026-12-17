using System;

namespace Moonwell
{
    /// <summary>
    /// A line or block of text, in the game's font unless Font names another, at the game's height unless Size is set; Scale
    /// makes its text bigger and leaves its place and box alone. A label lets clicks through to what is under it unless
    /// Enabled is set. The game takes a TEXT's font and height only from its template, by path, and BlzFrameSetFont
    /// changes nothing (seen 11-13), so Size, Font and Shadow pick one of the text templates the build writes. An Effect
    /// moves its colours by itself.
    /// </summary>
    public class Label : Frame
    {
        internal string text = "";

        internal FramePoint alignment = FramePoint.TopLeft;

        internal Color color = Color.White;

        internal TextEffect? effect;

        /// <summary>When the Effect was set, which it moves from.</summary>
        internal float effectSince;

        /// <summary>Whether it is in MovingTexts' redraws.</summary>
        internal bool redrawing;

        /// <summary>The text ShowLocal shows on this machine, until Text is set; null for the shared text.</summary>
        [MachineLocal]
        internal string? local;

        /// <summary>The unit whose name ShowNameOf(Unit) drew last, until another write to the label; null when the label shows anything else. It can differ by machine (ShowLocal runs on one), so it only says whether this machine's local text is drawn again, never anything shared.</summary>
        [MachineLocal]
        internal Unit? named;

        internal float size;

        internal string font = "";

        internal TextOverflow overflow;

        internal int scrollLine;

        /// <summary>Whether Scrolled is listening to the wheel, as Overflow is Scroll.</summary>
        internal bool scrollsByWheel;

        internal bool shadow;

        internal Color? outline;

        /// <summary>The text that draws the label's words when it has an Outline, a child of the label above its eight copies; null otherwise, and until the label is made.</summary>
        internal framehandle? face;

        /// <summary>The outline's eight copies of the text, each a child of the label moved a little to one side, drawn under the face.</summary>
        internal framehandle[]? rims;

        /// <summary>How far each copy of an outline sits from the text, in the game's units: about a pixel at 768 high.</summary>
        internal const float RimOffset = 0.001f;

        /// <summary>The text templates' heights, in the game's units: 0.005 to 0.04, in steps of 0.0005 (TextStep).</summary>
        internal const int FirstStep = 10;

        internal const int LastStep = 80;

        internal const float TextStep = 0.0005f;

        /// <summary>The step for a label given a Font or Shadow and no Size: 0.0095, nearest the game's own 0.0094 (seen 11-13).</summary>
        internal const int GameStep = 19;

        /// <summary>Makes a label, to be added to the screen or to another frame.</summary>
        public Label()
        {
            enabled = false;
        }

        /// <summary>The label's text, the same on every machine; empty unless set.</summary>
        [LocalSafe]
        public string Text
        {
            get { return text; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                text = value;
                local = null;
                named = null;
                Write();
            }
        }

        /// <summary>The text's colour, the same on every machine; white unless set. It is a colour code around the text, as a label turned off (so clicks pass) draws the game's text colour grey (seen 11-07), and codes in the text (B9's Text) draw over it. Its alpha is not drawn: text draws solid (seen), so fade a label with Alpha.</summary>
        [LocalSafe]
        public Color Color
        {
            get { return color; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                color = value;
                Write();
            }
        }

        /// <summary>A colour effect Moonwell moves by itself, a rainbow turning or a sweep passing, from when it is set, on the shared text and on what ShowLocal and ShowNameOf show; null, the default, for none. Text reads the words as set, and Color is not drawn while it runs.</summary>
        [LocalSafe]
        public TextEffect? Effect
        {
            get { return effect; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                effect = value;
                effectSince = Game.Time;
                Write();
                if (effect != null && !redrawing)
                {
                    redrawing = true;
                    MovingTexts.Join(Redraw);
                }
            }
        }

        /// <summary>Where the text sits in the label: Left for the middle of the left edge, Center for the centre; TopLeft unless set.</summary>
        [LocalSafe]
        public FramePoint Alignment
        {
            get { return alignment; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                alignment = value;
                if (handle != null)
                {
                    Align();
                }
            }
        }

        /// <summary>The text's height in the units Screen.DesignHeight sets (12 is the game's own at 768; with DesignHeight left at 0.6 it is 0.0095, 14 pixels on a window 900 high), snapped to the nearest 0.0005 of the game's units from 0.005 to 0.04; 0, the game's, unless set. Read when the label is made, as the game takes it only from a template.</summary>
        [LocalSafe]
        public float Size
        {
            get { return size; }
            set
            {
                if (Unmade("Size"))
                {
                    size = value;
                    var step = (int)(value * 0.6f / Screen.DesignHeight / TextStep + 0.5f);
                    if (value != 0.0f && (step < FirstStep || step > LastStep))
                    {
                        Errors.Refuse(Names.NameOf(this) + ".Size", value + " is outside the text sizes, 0.005 to 0.04 of the game's units: drawn at the nearest" + Which());
                    }
                }
            }
        }

        /// <summary>The path in the map of a .ttf font in the map's assets ("war3mapImported\Fonts\Title.ttf"), for which the build writes the text templates; empty for the game's font unless set. Read when the label is made.</summary>
        [LocalSafe]
        public string Font
        {
            get { return font; }
            set
            {
                if (Unmade("Font"))
                {
                    font = value;
                }
            }
        }

        /// <summary>Whether the text has a black shadow, down and right; false unless set. Read when the label is made.</summary>
        [LocalSafe]
        public bool Shadow
        {
            get { return shadow; }
            set
            {
                if (Unmade("Shadow"))
                {
                    shadow = value;
                }
            }
        }

        /// <summary>The text's outline colour, drawn as eight copies of the text moved a little in each direction, behind it: the game has no outline for text, so a map draws copies, as this does for it. Each copy is a child of the label, so it follows the label's text, alignment, place, Scale, visibility and Alpha; it is a solid colour whatever colour codes the text holds. null, no outline, unless set. Read when the label is made, as Shadow is, and a label with one makes nine texts.</summary>
        [LocalSafe]
        public Color? Outline
        {
            get { return outline; }
            set
            {
                if (Unmade("Outline"))
                {
                    outline = value;
                }
            }
        }

        /// <summary>What the label does with text that does not fit its Width and Height: Show, the default, draws it all as the game does, past the box; Clip wraps it at Width and draws the lines that fit Height; Scroll does the same from ScrollLine, which the mouse wheel moves. The game cannot clip a TEXT (seen), so Moonwell breaks the lines itself, by TextMetrics: the cut can differ from the game's wrapping by a word (not checked in the game). Needs Width set, and Height for the cut; a label with none shows it all.</summary>
        [LocalSafe]
        public TextOverflow Overflow
        {
            get { return overflow; }
            set
            {
                if (HasEnded || value == overflow)
                {
                    return;
                }

                overflow = value;
                if (value == TextOverflow.Scroll && !scrollsByWheel)
                {
                    scrollsByWheel = true;
                    Wheel += Scrolled;
                }
                else if (value != TextOverflow.Scroll && scrollsByWheel)
                {
                    scrollsByWheel = false;
                    Wheel -= Scrolled;
                }

                Write();
            }
        }

        /// <summary>The number of the first line a label with Overflow Scroll shows, from 0, read within its lines; 0 unless set. The line set is kept as it was set, so it does not matter whether Text, Width, Height or Size are set before or after it, and a label that grows gives it back. The wheel moves it, on every machine.</summary>
        [LocalSafe]
        public int ScrollLine
        {
            get { return Math.Min(scrollLine, Math.Max(0, LineCount - VisibleLines)); }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                scrollLine = value < 0 ? 0 : value;
                Write();
            }
        }

        /// <summary>How many lines the text has at the label's Width, as TextMetrics lays it out so that every line fits on a window of any common height (MeasureWidest); 0 for an empty text. Set Width before reading it.</summary>
        public int LineCount => TextMetrics.LayoutWidest(local ?? text, font, FontHeight(), width).Count;

        /// <summary>How many lines the label's Height holds, at least 1; every line (LineCount) when it has no Height.</summary>
        public int VisibleLines
        {
            get
            {
                if (height <= 0.0f)
                {
                    return Math.Max(1, LineCount);
                }

                return Math.Max(1, (int)(height / (FontHeight() * TextMetrics.LineSpacing) + 0.0001f));
            }
        }

        /// <summary>The width and height a text takes at the label's Font and Size (and Scale), as TextMetrics adds up its letters: the widest line, and the lines' count times a line's height. Line breaks (a newline or |n) end lines and colour codes take no room; a <c>maxWidth</c> above 0 wraps the text at the last space before it, as the game wraps a label of that width. The game gives no measure of text, so this is a model of the game's own drawing on a window TextMetrics.ScreenHeight high (the guide says what was measured): leave a little room, or give a font its own widths with TextMetrics.Register.</summary>
        public Vector2 Measure(string measured, float maxWidth = 0.0f)
        {
            return TextMetrics.Measure(measured, font, FontHeight(), maxWidth);
        }

        /// <summary>The size a text needs at the label's Font and Size on a window of any common height (720, 768, 900, 1080, 1200, 1440 and 2160 pixels high, and TextMetrics.ScreenHeight): the widest line over them, and the lines' count of the layout that fits the <c>maxWidth</c> on all of them. The game draws each letter at the player's own pixels, so no one width is every player's; what a map cuts or sizes from a measure, the same on every machine, should hold on any of them, so Overflow, LineCount and a tooltip's FitText use this one. Measure is the width on a window ScreenHeight high.</summary>
        public Vector2 MeasureWidest(string measured, float maxWidth = 0.0f)
        {
            return TextMetrics.MeasureWidest(measured, font, FontHeight(), maxWidth);
        }

        /// <summary>The height of the label's text as the game draws it, in the game's units: the template's step for its Size, as MakeTemplate takes it, times Scale.</summary>
        internal float FontHeight()
        {
            var step = size == 0.0f ? GameStep : (int)(size * 0.6f / Screen.DesignHeight / TextStep + 0.5f);
            return Math.Min(Math.Max(step, FirstStep), LastStep) * TextStep * scale;
        }

        private void Scrolled(Player who, int notches)
        {
            ScrollLine = ScrollLine - notches;
        }

        /// <summary>The text with the lines Overflow leaves out taken away, broken at the label's Width; the text as it is for Show or a label with no size.</summary>
        private string Windowed(string source)
        {
            if (overflow == TextOverflow.Show || !sized || width <= 0.0f)
            {
                return source;
            }

            var lines = TextMetrics.LayoutWidest(source, font, FontHeight(), width);
            var visible = height <= 0.0f ? lines.Count : Math.Max(1, (int)(height / (FontHeight() * TextMetrics.LineSpacing) + 0.0001f));
            var first = overflow == TextOverflow.Scroll ? Math.Min(scrollLine, Math.Max(0, lines.Count - visible)) : 0;
            var shown = "";
            for (var i = first; i < lines.Count && i < first + visible; i++)
            {
                shown += (i > first ? "\n" : lines[i].Code) + lines[i].Raw;
            }

            return shown;
        }

        /// <summary>Writes the text again when the label's size changes, as Overflow cuts it by that size.</summary>
        internal override void Resized()
        {
            base.Resized();
            if (overflow != TextOverflow.Show && handle != null && !HasEnded)
            {
                Write();
            }
        }

        /// <summary>The build's text template for the label's Size, Font and Shadow; the label's Template when it has one or none of them is set.</summary>
        internal override string MakeTemplate
        {
            get
            {
                if (Template.Length > 0 || (size == 0.0f && font.Length == 0 && !shadow))
                {
                    return Template;
                }

                var step = size == 0.0f ? GameStep : (int)(size * 0.6f / Screen.DesignHeight / TextStep + 0.5f);
                return TextTemplate(font, Math.Min(Math.Max(step, FirstStep), LastStep), shadow);
            }
        }

        /// <summary>A text template's name, as the build writes it: MoonwellText, the font's path with each letter lowered and all else an underscore (Game for the game's font), the step, and S for a shadow.</summary>
        internal static string TextTemplate(string fontPath, int step, bool shadowed)
        {
            return "MoonwellText_" + (fontPath.Length == 0 ? "Game" : FontKey(fontPath)) + "_" + step + (shadowed ? "S" : "");
        }

        private static string FontKey(string fontPath)
        {
            var lower = fontPath.ToLowerInvariant();
            var key = "";
            for (var i = 0; i < lower.Length; i++)
            {
                var c = lower.Substring(i, 1);
                key += "abcdefghijklmnopqrstuvwxyz0123456789".IndexOf(c) >= 0 ? c : "_";
            }

            return key;
        }

        /// <summary>How many letters of a label's text a refusal shows.</summary>
        private const int WhichLetters = 24;

        /// <summary>The label told apart in a refusal, as " (the label "Gold: 120", found as "GoldText")": its text cut at 24 letters, and the name it was found by in its window's template when it has one.</summary>
        private string Which()
        {
            var which = text.Length == 0 ? " (a label with no text yet" : " (the label \"" + (Utf8.Letters(text) > WhichLetters ? Utf8.Cut(text, WhichLetters) + "..." : text) + "\"";
            return foundName.Length == 0 ? which + ")" : which + ", found as \"" + foundName + "\")";
        }

        /// <summary>Whether a template's value may still be set: false, and reported, once the label is made; false once it has ended.</summary>
        private bool Unmade(string what)
        {
            if (HasEnded)
            {
                return false;
            }

            if (handle != null)
            {
                Errors.Refuse(Names.NameOf(this) + "." + what, "read when the label is made: set it before adding the label" + Which());
                return false;
            }

            return true;
        }

        /// <summary>A kept label of the same outlining: the pieces of one with an outline are not on one without.</summary>
        internal override bool Fits(Frame old)
        {
            return base.Fits(old) && (outline != null) == (((Label)old).outline != null);
        }

        /// <summary>Makes the outline's eight copies and the face, under the label's own frame, which then draws no text.</summary>
        internal override void MakeParts()
        {
            if (outline == null)
            {
                return;
            }

            rims = new framehandle[8];
            for (var i = 0; i < rims.Length; i++)
            {
                var cell = i < 4 ? i : i + 1;
                rims[i] = MakePart((cell % 3 - 1) * RimOffset, (1 - cell / 3) * RimOffset);
            }

            face = MakePart(0.0f, 0.0f);
            FramesSystem.World.LevelFrame(face, 1);
        }

        private framehandle MakePart(float x, float y)
        {
            var world = FramesSystem.World;
            var part = world.MakeFrame("TEXT", madeTemplate, handle!) ?? world.MakeFrame("TEXT", "", handle!)!;
            world.EnableFrame(part, false);
            world.PlaceFrame(part, (int)FramePoint.TopLeft, handle!, (int)FramePoint.TopLeft, x, y);
            world.PlaceFrame(part, (int)FramePoint.BottomRight, handle!, (int)FramePoint.BottomRight, x, y);
            return part;
        }

        /// <summary>Takes an ended label's face and copies with its frame.</summary>
        internal override void ForgetParts()
        {
            face = null;
            rims = null;
        }

        /// <summary>A TEXT, which draws its text in the game's font (seen 10-14).</summary>
        internal override string GameType => "TEXT";

        /// <summary>Moves the text's Color to a new one over the seconds, eased (linear unless given); it stops the label's last ColorTo.</summary>
        public Tween ColorTo(Color to, float seconds, Func<float, float>? ease = null)
        {
            var from = color;
            return Tweened(TweenColour, seconds, ease, t => Color = new Color(Mix(from.R, to.R, t), Mix(from.G, to.G, t), Mix(from.B, to.B, t), Mix(from.A, to.A, t)));
        }

        private static int Mix(int from, int to, float t)
        {
            return (int)(Maths.Lerp(from, to, t) + 0.5f);
        }

        /// <summary>Shows a text on this machine only, inside Local.For, as for a player's own language or a number only they see. Text keeps the shared text, and setting it shows that on every machine again. Does nothing until the label is made or once it has ended.</summary>
        [MachineLocal]
        public void ShowLocal(string localText)
        {
            if (handle != null && !HasEnded)
            {
                local = localText;
                named = null;
                Write();
            }
        }

        /// <summary>Shows a unit's name, called anywhere outside Local.For: each machine shows its own (a hero's proper name, else the unit's name), as the game gives them in each player's language, and Text reads the type's name, the same everywhere. It shows the name at the call; call it again after a rename. Does nothing once the label has ended.</summary>
        public void ShowNameOf(Unit unit)
        {
            if (HasEnded)
            {
                return;
            }

            text = unit.Default.Name;
            local = unit is Hero hero ? hero.ProperName : unit.Name;
            named = unit;
            Write();
        }

        /// <summary>Draws a unit's name again where ShowNameOf drew it and the unit has been renamed since, each machine by its own name; draws nothing when this label shows anything else than that unit's name (its text, ShowLocal or an ability's name was set since) or the name is the same. Only this machine's text changes, never the shared one.</summary>
        internal void ShowNameAgain(Unit unit)
        {
            if (HasEnded || named != unit)
            {
                return;
            }

            var now = unit is Hero hero ? hero.ProperName : unit.Name;
            if (now != local)
            {
                local = now;
                Write();
            }
        }

        /// <summary>Shows an ability's name, called anywhere outside Local.For: each machine shows its own, as the game gives it (GetObjectName) in each player's language, and Text reads empty, as no name is the same everywhere. Does nothing once the label has ended.</summary>
        public void ShowNameOf(Ability ability)
        {
            if (HasEnded)
            {
                return;
            }

            text = "";
            local = Runtime.World.ObjectNameOf(ability.Id);
            named = null;
            Write();
        }

        /// <summary>A label's Scale sizes its text only: the game scales a TEXT's offset and box with it (seen 11-12), so its box is given divided by it, as its offsets are (Frame.PlaceScale).</summary>
        internal override float SizeScale => PlaceScale;

        /// <summary>A label listened to takes the mouse: it is turned on for it, and Enabled reads so.</summary>
        internal override void PrepareMouse()
        {
            if (!enabled)
            {
                enabled = true;
                if (handle != null)
                {
                    TakeMouse(EnabledHere());
                }
            }
        }

        /// <summary>Clears an ended label's text, shared or local, with its colour, when this one has none; Place writes what this one has.</summary>
        internal override void TakeOver(Frame old)
        {
            face = ((Label)old).face;
            rims = ((Label)old).rims;
            base.TakeOver(old);
            if (text.Length == 0)
            {
                FramesSystem.World.WriteFrameText(handle!, "");
                if (face != null)
                {
                    FramesSystem.World.WriteFrameText(face, "");
                    WriteRims("");
                }
            }
        }

        /// <summary>Gives the game the label's text and alignment, then its points and looks.</summary>
        internal override void Place()
        {
            if (text.Length > 0 || local != null)
            {
                Write();
            }

            if (!foundInTemplate || alignment != FramePoint.TopLeft)
            {
                Align();
            }

            base.Place();
        }

        /// <summary>Gives the game this machine's text in the label's colour: a code around it, again after each reset in it, as its own codes end with one.</summary>
        private void Write()
        {
            if (handle == null)
            {
                return;
            }

            var source = Windowed(local ?? text);
            var shown = source;
            if (effect != null)
            {
                shown = effect.Paint(shown, Game.Time - effectSince);
            }
            else if (!color.Equals(Color.White) && shown.Length > 0)
            {
                var code = "|cff" + color.ToHtml(false);
                shown = code + shown.Replace("|r", "|r" + code).Replace("|R", "|R" + code) + "|r";
            }

            if (face == null)
            {
                FramesSystem.World.WriteFrameText(handle, shown);
                return;
            }

            FramesSystem.World.WriteFrameText(handle, "");
            FramesSystem.World.WriteFrameText(face, shown);
            var plain = Unpainted(source);
            WriteRims(plain.Length == 0 ? "" : "|cff" + outline!.Value.ToHtml(false) + plain + "|r");
        }

        private void WriteRims(string shown)
        {
            for (var i = 0; i < rims!.Length; i++)
            {
                FramesSystem.World.WriteFrameText(rims[i], shown);
            }
        }

        /// <summary>The text without its colour codes (|cAARRGGBB and |r), as the outline is one colour.</summary>
        internal static string Unpainted(string shown)
        {
            var plain = "";
            var i = 0;
            while (i < shown.Length)
            {
                var c = shown.Substring(i, 1);
                var next = i + 1 < shown.Length ? shown.Substring(i + 1, 1) : "";
                if (c == "|" && (next == "c" || next == "C") && i + 10 <= shown.Length)
                {
                    i += 10;
                }
                else if (c == "|" && (next == "r" || next == "R"))
                {
                    i += 2;
                }
                else
                {
                    plain += c;
                    i++;
                }
            }

            return plain;
        }

        /// <summary>A redraw of the Effect; answers false, and leaves the redraws, once the label has ended or has none.</summary>
        private bool Redraw()
        {
            if (HasEnded || effect == null)
            {
                redrawing = false;
                return false;
            }

            Write();
            return true;
        }

        /// <summary>Gives the game the alignment: the point's row is the vertical, its column the horizontal.</summary>
        private void Align()
        {
            var point = (int)alignment;
            FramesSystem.World.AlignFrameText(handle!, point / 3, 3 + point % 3);
            if (face != null)
            {
                FramesSystem.World.AlignFrameText(face, point / 3, 3 + point % 3);
                for (var i = 0; i < rims!.Length; i++)
                {
                    FramesSystem.World.AlignFrameText(rims[i], point / 3, 3 + point % 3);
                }
            }
        }
    }
}
