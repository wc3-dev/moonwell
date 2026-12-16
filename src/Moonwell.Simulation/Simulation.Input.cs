using System;
using System.Collections.Generic;
using Moonwell.Engine;
#if !MOONWELL_LUA
using System.Reflection;
using Moonwell.Build;
#endif

namespace Moonwell
{
    public sealed partial class Simulation
    {
        /// <summary>The input package's world in this game; null while none is installed.</summary>
        private SimulatedInputWorld? input;

        /// <summary>
        /// Installs a fake input world as the input package's, as the game's own is installed in a map that references the
        /// package. A simulation of a map does it by itself before any <c>OnGameStart</c> (on .NET, for a map whose code or
        /// libraries reference <c>Moonwell.Input</c>), with what the build would install for the map's code: the keyboard
        /// only when the code names <c>Keyboard</c> or <c>IKeyWatch</c>, the mouse only when it names <c>Mouse</c> or
        /// <c>IMouseWatch</c>, and the mouse's moves only when it reads a mouse's position or writes <c>OnMouseMoved</c>. Call
        /// it for a game started with no map, in Lua (where the map's code cannot be read), or to install something else than
        /// the code asks; calling it again starts afresh (the reactions' state, the cameras and the keyboard's check). World
        /// Editor's cameras are not in it: <c>CameraSetup.Named</c> finds none.
        /// </summary>
        /// <param name="keyboard">Whether to install the keyboard, as for a map whose code names it.</param>
        /// <param name="mouse">Whether to listen for the mouse's presses and releases, as for a map whose code names it.</param>
        /// <param name="moves">Whether to listen for the mouse's moves too, when the mouse is on.</param>
        public void InstallInput(bool keyboard = true, bool mouse = true, bool moves = true)
        {
            CheckCurrent();
            InstallInputWorld(keyboard, mouse, moves);
        }

        private void InstallInputWorld(bool keyboard, bool mouse, bool moves)
        {
            InputSystem.Uninstall();
            input?.Retire();
            var made = new SimulatedInputWorld(World);
            input = made;
            InputSystem.Install(made, mouse, moves && mouse, new string[0], new float[0]);
            if (keyboard)
            {
                InputSystem.InstallKeyboard(made);
            }
        }

#if !MOONWELL_LUA
        /// <summary>Installs the input world a map's code asks for, when the map or a library of its own references the input package (directly or through a package that does); nothing otherwise.</summary>
        private void InstallInputFor(Map map)
        {
            var paths = MapAssemblyPaths(map.GetType().Assembly, out var needed, out var physics);
            if (physics && Ground == null)
            {
                // A missile, a push or a knockback reads the ground through the terrain package, which only the ground installs.
                InstallPathing();
            }

            if (!needed)
            {
                return;
            }

            var mouse = InputUse.NamesMouse(paths);
            InstallInputWorld(InputUse.NamesKeyboard(paths), mouse, mouse && InputUse.NeedsMouseMoves(paths));
        }

        /// <summary>The files of the map's assembly and the libraries of its own it references (what the build reads the map's code from), and whether any of them, or a Moonwell package they use, references the input package.</summary>
        private static List<string> MapAssemblyPaths(Assembly map, out bool needsInput, out bool needsPhysics)
        {
            var paths = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var waiting = new Queue<Assembly>();
            waiting.Enqueue(map);
            seen.Add(map.GetName().Name ?? "");
            needsInput = false;
            needsPhysics = false;
            while (waiting.Count > 0)
            {
                var assembly = waiting.Dequeue();
                var name = assembly.GetName().Name ?? "";
                // The map's own assembly is read whatever its name (a project's tests keep maps in an assembly named Moonwell.Something); a package beside it is followed for the packages it uses.
                var isPackage = assembly != map && (name == "Moonwell" || name.StartsWith("Moonwell.", StringComparison.Ordinal));
                if (!isPackage && assembly.Location.Length > 0)
                {
                    paths.Add(assembly.Location);
                }

                foreach (var reference in assembly.GetReferencedAssemblies())
                {
                    var referenced = reference.Name ?? "";
                    if (referenced == "Moonwell.Input")
                    {
                        needsInput = true;
                    }

                    if (referenced == "Moonwell.Physics")
                    {
                        needsPhysics = true;
                    }

                    var other = referenced == "Moonwell" || referenced.StartsWith("Moonwell.", StringComparison.Ordinal);
                    if ((isPackage && !other) || !seen.Add(referenced) || IsPlatform(referenced))
                    {
                        continue;
                    }

                    try
                    {
                        waiting.Enqueue(Assembly.Load(reference));
                    }
                    catch (Exception)
                    {
                        // An assembly that cannot be loaded cannot be read either.
                    }
                }
            }

            return paths;
        }

        private static bool IsPlatform(string name)
        {
            return name.StartsWith("System", StringComparison.Ordinal) || name.StartsWith("Microsoft", StringComparison.Ordinal) || name == "netstandard" || name == "mscorlib" || name == "WindowsBase";
        }
#endif

        /// <summary>The input world; throws when none is installed.</summary>
        private SimulatedInputWorld InputWorld()
        {
            if (input == null)
            {
                throw new ExpectationFailed("the simulation has no input world: the map does not reference Moonwell.Input (or this is a game started with no map, or Lua), so call sim.InstallInput() first");
            }

            return input;
        }

        /// <summary>The slot of a person who can give the game input; throws for one no person plays, or whose person has left, as the game sends nothing from them.</summary>
        private int Seated(Player player, string what)
        {
            var state = World.SlotStateOf(player.Handle);
            if (state == (int)SlotState.Left)
            {
                throw new ExpectationFailed(what + " from slot " + player.Slot + ", whose person has left: the game sends no input from it");
            }

            if (state != (int)SlotState.Playing || World.ControllerOf(player.Handle) != (int)Controller.User)
            {
                throw new ExpectationFailed(what + " from slot " + player.Slot + ", which no person plays: the game sends no input from it (seat it with SetSlot as Playing and User)");
            }

            return player.Slot;
        }

        /// <summary>The slot of a person who can press a key now; throws when nothing in the map would hear it.</summary>
        private int KeySlot(Player player, Key key)
        {
            CheckCurrent();
            var made = InputWorld();
            var slot = Seated(player, "a key " + key);
            if (!made.HearsKeys(slot))
            {
                throw new ExpectationFailed("the map's code names neither Keyboard nor IKeyWatch, so the build installs no keyboard and the game would hear no key (or the keyboard is not installed here: sim.InstallInput())");
            }

            if (Array.IndexOf(NativeKeyWorld.Codes, (int)key) < 0)
            {
                throw new ExpectationFailed(key + " is a key the build registers no event for, so the game sends none (the plain Shift, Ctrl and Alt, codes 16 to 18, never arrive: it sends the left and right ones, Key.LeftShift)");
            }

            return slot;
        }

        /// <summary>
        /// A person taps a key, as the game sends it: with each modifier asked for held first (the modifier key's own press
        /// event comes, then the key's), the key's press and release in one instant, and the modifiers let go after. The key
        /// reads as not held at its press, as the game's does for a quick tap (seen 11-03). The events reach the map's
        /// <c>IKeyWatch</c> reactions, the keyboard's reads and the rest by the package's own code, with the game's rules:
        /// nothing arrives while the person's chat box is open or their window has lost the keyboard, and Enter opens and
        /// closes the box. Throws <see cref="ExpectationFailed"/> for a slot no person plays or whose person has left, for a key
        /// the build registers no event for (a number no <c>Key</c> has, as the plain Shift, Ctrl and Alt, codes 16 to 18: the game
        /// sends the left and right ones), and when the map's code names no keyboard, as the game would hear none. Nothing in the network
        /// is simulated: the event arrives in the same instant.
        /// </summary>
        public void Press(Player player, Key key, bool shift = false, bool ctrl = false, bool alt = false)
        {
            var slot = KeySlot(player, key);
            var made = InputWorld();
            if (shift)
            {
                made.KeyDown(slot, (int)Key.LeftShift, false);
            }

            if (ctrl)
            {
                made.KeyDown(slot, (int)Key.LeftCtrl, false);
            }

            if (alt)
            {
                made.KeyDown(slot, (int)Key.LeftAlt, false);
            }

            made.KeyDown(slot, (int)key, true);
            made.KeyUp(slot, (int)key);
            if (alt)
            {
                made.KeyUp(slot, (int)Key.LeftAlt);
            }

            if (ctrl)
            {
                made.KeyUp(slot, (int)Key.LeftCtrl);
            }

            if (shift)
            {
                made.KeyUp(slot, (int)Key.LeftShift);
            }
        }

        /// <summary>
        /// A person presses a key and holds it: its press event comes (with the modifiers the person holds, which are the left
        /// and right Shift, Ctrl and Alt keys held by earlier <c>KeyDown</c>s, as the game gives them), then, as time passes,
        /// the game's repeats of a held key: the first 0.5 s after the press and about 30 a second after (seen 10-01), until
        /// another key is pressed or this one let go with <see cref="KeyUp"/>. The package runs nothing for a repeat. Throws as
        /// <see cref="Press"/> does.
        /// </summary>
        public void KeyDown(Player player, Key key)
        {
            var slot = KeySlot(player, key);
            InputWorld().KeyDown(slot, (int)key, false);
        }

        /// <summary>A person lets a held key go: its release event comes when the game takes keyboard input, not for the Enter that opened the chat box. Throws as <see cref="Press"/> does, and when the person does not hold the key.</summary>
        public void KeyUp(Player player, Key key)
        {
            var slot = KeySlot(player, key);
            var made = InputWorld();
            if (!made.IsHeldBy(slot, (int)key))
            {
                throw new ExpectationFailed("the person in slot " + slot + " does not hold " + key + ", so there is no release (a key let go while the game took no keyboard input is not held either)");
            }

            made.KeyUp(slot, (int)key);
        }

        /// <summary>
        /// A person's game loses the keyboard, as with Alt+Tab, a click outside the window or the Start menu: every key they
        /// held reads as let go at once and no release event comes, so the package's check finds each one after two quarter
        /// seconds and the release arrives about 0.1 s later (as the game's does). No key event reaches the game until
        /// <see cref="RegainFocus"/>; a key pressed then, still down in the package, reads as a repeat (the package's own rule).
        /// </summary>
        public void LoseFocus(Player player)
        {
            CheckCurrent();
            InputWorld().LoseFocus(Seated(player, "losing the keyboard"));
        }

        /// <summary>A person's game takes the keyboard again, after <see cref="LoseFocus"/>.</summary>
        public void RegainFocus(Player player)
        {
            CheckCurrent();
            InputWorld().RegainFocus(Seated(player, "taking the keyboard back"));
        }

        /// <summary>
        /// Whether a person's chat box is open as far as their keys are concerned: Enter opened it (a person's Enter press, which
        /// the game sends, and not its release, which the box took) and Enter has not closed it (that Enter's press goes to the
        /// box, and its release arrives). While it is open no key event arrives (typing in chat fires none; seen 10-01). Esc
        /// closing the box was not measured, so it does not here. The box's text is <c>sim.TypeInChat</c>'s, which does not press
        /// these keys.
        /// </summary>
        public bool IsChatOpen(Player player)
        {
            CheckCurrent();
            return InputWorld().IsChatOpen(player.Slot);
        }

        /// <summary>The slot of a person who can use the mouse; throws when the map's code would not hear them.</summary>
        private int MouseSlot(Player player, string what)
        {
            CheckCurrent();
            var made = InputWorld();
            var slot = Seated(player, what);
            if (!made.HearsMouse(slot))
            {
                throw new ExpectationFailed("the map's code names neither Mouse nor IMouseWatch, so the build registers no mouse event and the game would send none (or the mouse is not installed here: sim.InstallInput())");
            }

            return slot;
        }

        private static int ButtonNumber(MouseButton button)
        {
            var number = (int)button;
            if (number < 1 || number > 3)
            {
                throw new ArgumentException("A mouse button is Left, Middle or Right.");
            }

            return number;
        }

        /// <summary>
        /// A person clicks a button on the ground at a place, as the game sends it for a click with the mouse still: one move
        /// event (when the map's code reads a mouse's position or writes <c>OnMouseMoved</c>, which is when the build registers
        /// moves), then the press, then the release (seen 10-25). The mouse's <c>Position</c> becomes the place unless it is
        /// exactly (0, 0) or the world's top-right corner less 32, which the package keeps out as the game sometimes reads
        /// them past the map's edge. Not simulated: a press over the interface (the command card, the minimap), the cursor's
        /// screen place a world place would have (<see cref="PlaceCursor"/> sets it), and the network delay. Not the same as
        /// <c>Click(frame, player)</c>, which clicks a frame. Throws <see cref="ExpectationFailed"/> for a slot no person plays
        /// or whose person has left, and when the map's code names no mouse.
        /// </summary>
        public void ClickGround(Player player, float x, float y, MouseButton button = MouseButton.Left)
        {
            var number = ButtonNumber(button);
            var slot = MouseSlot(player, "a click");
            var made = InputWorld();
            made.MouseDown(slot, x, y, number);
            made.MouseUp(slot, x, y, number);
        }

        /// <summary>A person presses a mouse button on the ground at a place and holds it (the move event first, as <see cref="ClickGround"/> sends it). Throws as <see cref="ClickGround"/> does.</summary>
        public void PressMouse(Player player, float x, float y, MouseButton button = MouseButton.Left)
        {
            var number = ButtonNumber(button);
            var slot = MouseSlot(player, "a mouse press");
            InputWorld().MouseDown(slot, x, y, number);
        }

        /// <summary>A person lets a held mouse button go at a place on the ground. Throws as <see cref="ClickGround"/> does, and when the person does not hold the button.</summary>
        public void ReleaseMouse(Player player, float x, float y, MouseButton button = MouseButton.Left)
        {
            var number = ButtonNumber(button);
            var slot = MouseSlot(player, "a mouse release");
            var made = InputWorld();
            if (!made.IsButtonHeldBy(slot, number))
            {
                throw new ExpectationFailed("the person in slot " + slot + " does not hold the " + button + " button, so there is no release");
            }

            made.MouseUp(slot, x, y, number);
        }

        /// <summary>A person moves the mouse over a place on the ground: one move event, and the mouse's position becomes the place. The game sends many a second while the mouse moves; a test sends the ones it wants. Throws as <see cref="ClickGround"/> does, and when the build registers no moves for the map (its code reads no mouse position and writes no <c>OnMouseMoved</c>), as the game would send none.</summary>
        public void MoveMouse(Player player, float x, float y)
        {
            var slot = MouseSlot(player, "a mouse move");
            var made = InputWorld();
            if (!made.HearsMoves(slot))
            {
                throw new ExpectationFailed("the build registers no mouse moves for this map (its code reads no mouse's X, Y, Position or HasPosition and writes no OnMouseMoved, or it tracks them with TrackMoves) and none is tracked for this player now, so the game would send none");
            }

            made.MouseMoves(slot, x, y);
        }

        /// <summary>Puts a person's cursor at a place on their screen, in pixels, which <c>mouse.ScreenX</c> and <c>ScreenY</c> read inside <c>Local.For</c> for the local player. No event comes, and the ground under it is not worked out.</summary>
        public void PlaceCursor(Player player, int x, int y)
        {
            CheckCurrent();
            InputWorld().PlaceCursor(player.Slot, x, y);
        }

        /// <summary>Puts a unit under a person's cursor, which <c>mouse.FocusUnit</c> reads inside <c>Local.For</c> for the local player; null for none. No event comes.</summary>
        public void Hover(Player player, Unit? unit)
        {
            CheckCurrent();
            InputWorld().Hover(player.Slot, unit?.Handle);
        }

        /// <summary>
        /// A player's camera as the map set it, at the game's time now: its target, distance and angles, the unit it follows,
        /// its bounds and the rest, for the player's own camera (each player has one here, where the game has the local
        /// machine's only). See <see cref="SimulatedCamera"/> for what is measured. Throws <see cref="ExpectationFailed"/> when no
        /// input world is installed.
        /// </summary>
        public SimulatedCamera CameraOf(Player player)
        {
            CheckCurrent();
            return InputWorld().CameraAt(player.Slot);
        }
    }
}
