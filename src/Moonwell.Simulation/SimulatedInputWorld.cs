using System;
using System.Collections.Generic;
using Moonwell.Engine;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// The input package's world in a Simulation: the mouse and key events a test sends reach the package as the game's do (the
    /// package runs its own code on them, so the order of the reactions, the rules about a held key's repeats and a key let go
    /// unseen, and what a left player's keys do are the package's), each player has a camera of their own, and the reads that are
    /// one machine's (the camera, the cursor, the keys held) give the local slot's, and are reported outside Local.For, where the
    /// analyzer refuses them. What is measured of the game is said at each member; what is only assumed is said too.
    /// </summary>
    internal sealed class SimulatedInputWorld : IInputWorld, IKeyWorld
    {
        /// <summary>Seconds a held key waits before its first repeat (0.50 s seen, 10-01; Windows' longest delay can make it up to a second), and the seconds between repeats (about 30 a second, seen 10-01).</summary>
        private const float RepeatDelay = 0.5f, RepeatEvery = 1f / 30f;

        /// <summary>Seconds a sync message takes to arrive in single player: 105 to 108 ms seen (11-03).</summary>
        private const float SyncDelay = 0.105f;

        /// <summary>Enter's code, which opens and closes the chat box.</summary>
        private const int EnterCode = 13;

        private sealed class Message
        {
            internal float Due;

            internal int Slot;

            internal int Key;

            internal int Downs;
        }

        private readonly FakeWorld world;

        private readonly SimulatedCamera?[] cameras = new SimulatedCamera?[Player.MaxSlots];

        private readonly Dictionary<camerasetup, SimulatedSetup> setups = new Dictionary<camerasetup, SimulatedSetup>();

        private readonly Action?[] moves = new Action?[Player.MaxSlots];

        private readonly Action?[] presses = new Action?[Player.MaxSlots];

        private readonly Action?[] releases = new Action?[Player.MaxSlots];

        private readonly Action?[] keyActions = new Action?[Player.MaxSlots];

        private readonly Action?[] messageActions = new Action?[Player.MaxSlots];

        private readonly List<Action>?[] leaves = new List<Action>?[Player.MaxSlots];

        /// <summary>The keys each person's keyboard holds, by code, and the buttons their mouse holds, by Moonwell's number.</summary>
        private readonly bool[][] keysHeld = new bool[Player.MaxSlots][];

        private readonly bool[][] buttonsHeld = new bool[Player.MaxSlots][];

        private readonly int[] cursorX = new int[Player.MaxSlots];

        private readonly int[] cursorY = new int[Player.MaxSlots];

        private readonly bool[] cursorHidden = new bool[Player.MaxSlots];

        private readonly unit?[] hovered = new unit?[Player.MaxSlots];

        /// <summary>Whether a person's game has lost the keyboard (Alt+Tab, another window), and whether their chat box is open: the game takes no keyboard input then.</summary>
        private readonly bool[] unfocused = new bool[Player.MaxSlots];

        private readonly bool[] chatOpen = new bool[Player.MaxSlots];

        /// <summary>The key each person holds that repeats (the one pressed last; 0 for none), and when its next repeat comes.</summary>
        private readonly int[] repeating = new int[Player.MaxSlots];

        private readonly float[] repeatAt = new float[Player.MaxSlots];

        /// <summary>The package's own rule for when a machine sends a release message, one for each person's machine.</summary>
        private readonly NativeKeyWorld?[] machines = new NativeKeyWorld?[Player.MaxSlots];

        private readonly List<Message> waiting = new List<Message>();

        private player? eventPlayer;

        private float eventX, eventY;

        private int eventButton, eventKey, eventMeta, releasedKey, releasedDowns;

        private bool eventDown;

        /// <summary>Whether a later install took the package's place: this world then does nothing as time moves.</summary>
        private bool retired;

        /// <summary>The rect the map's camera bounds read at the start: the fake world's, less the margins the game keeps (512 at the sides, 256 above and below; seen 12-03).</summary>
        private readonly float boundsLeft, boundsBottom, boundsRight, boundsTop;

        internal SimulatedInputWorld(FakeWorld world)
        {
            this.world = world;
            // The map's own camera bounds, which the build gives, else the world less the game's margins: 512 at the sides, 256 above and below.
            var bounds = world.WorldBounds();
            var own = world.MapCameraBounds;
            boundsLeft = own != null ? own[0] : bounds[0] + 512f;
            boundsBottom = own != null ? own[1] : bounds[1] + 256f;
            boundsRight = own != null ? own[2] : bounds[2] - 512f;
            boundsTop = own != null ? own[3] : bounds[3] - 256f;
            var before = world.Stepped;
            world.Stepped = () =>
            {
                before?.Invoke();
                Step();
            };
            world.CameraPanned = (p, x, y, seconds) => CameraAt(world.SlotOf(p)).Pan(x, y, seconds);
            world.SlotLeft = Left;
        }

        /// <summary>Lets go of this world, which a later install replaces: its held keys' repeats and its release messages in flight stop.</summary>
        internal void Retire()
        {
            retired = true;
        }

        /// <summary>The camera of a slot, made when first asked for.</summary>
        internal SimulatedCamera CameraAt(int slot)
        {
            var camera = cameras[slot];
            if (camera == null)
            {
                camera = new SimulatedCamera(world, slot, boundsLeft, boundsBottom, boundsRight, boundsTop);
                cameras[slot] = camera;
            }

            return camera;
        }

        /// <summary>The slot this machine's own reads are of: the local player's.</summary>
        private int LocalSlot => world.LocalSlot + FakeWorld.MachineShift;

        /// <summary>Reports a read of this machine's own, outside Local.For, where the analyzer refuses it (MW0002); the read goes on and gives the local player's, as the game does.</summary>
        private void LocalRead(string what)
        {
            if (Local.Depth == 0)
            {
                Errors.Refuse("Moonwell.Input." + what, "this machine's " + what + " is read outside Local.For, which the analyzer refuses (MW0002): it differs from machine to machine");
            }
        }

        private int SlotOf(player p)
        {
            return world.SlotOf(p);
        }

        private bool[] KeysOf(int slot)
        {
            var keys = keysHeld[slot];
            if (keys == null)
            {
                keys = new bool[256];
                keysHeld[slot] = keys;
            }

            return keys;
        }

        private bool[] ButtonsOf(int slot)
        {
            var buttons = buttonsHeld[slot];
            if (buttons == null)
            {
                buttons = new bool[4];
                buttonsHeld[slot] = buttons;
            }

            return buttons;
        }

        // ---- The package's listens

        /// <summary>Keeps the three actions of a person's mouse; a null move action is a move event the build does not register.</summary>
        public void ListenMouse(player p, Action? moved, Action pressed, Action released)
        {
            var slot = SlotOf(p);
            moves[slot] = moved;
            alwaysMoves[slot] = moved;
            presses[slot] = pressed;
            releases[slot] = released;
        }

        /// <summary>The move actions the package listens for from the start, by slot.</summary>
        private readonly Action?[] alwaysMoves = new Action?[Player.MaxSlots];

        /// <summary>Starts a person's move events while the game runs, for a tracker of the mouse.</summary>
        public void ListenMoves(player p, Action moved)
        {
            moves[SlotOf(p)] = moved;
        }

        /// <summary>Stops the move events a tracker started; those the package listens for from the start go on.</summary>
        public void StopMoves(player p)
        {
            var slot = SlotOf(p);
            moves[slot] = alwaysMoves[slot];
        }

        /// <summary>Keeps what a person's leave runs.</summary>
        public void ListenLeave(player p, Action left)
        {
            var slot = SlotOf(p);
            var list = leaves[slot];
            if (list == null)
            {
                list = new List<Action>();
                leaves[slot] = list;
            }

            list.Add(left);
        }

        /// <summary>Keeps what a person's key events run: the build registers every key with every modifier, pressed and released.</summary>
        public void ListenKeys(player p, Action key)
        {
            keyActions[SlotOf(p)] = key;
        }

        /// <summary>Keeps what a person's release messages run.</summary>
        public void ListenReleases(player p, Action arrived)
        {
            messageActions[SlotOf(p)] = arrived;
        }

        internal bool HearsKeys(int slot)
        {
            return keyActions[slot] != null;
        }

        internal bool HearsMouse(int slot)
        {
            return presses[slot] != null;
        }

        internal bool HearsMoves(int slot)
        {
            return moves[slot] != null;
        }

        /// <summary>Whether the game takes keyboard input from a person now: it does not while their window has lost the keyboard or their chat box is open.</summary>
        internal bool TakesKeys(int slot)
        {
            return !unfocused[slot] && !chatOpen[slot];
        }

        internal bool IsChatOpen(int slot)
        {
            return chatOpen[slot];
        }

        // ---- The events

        public player EventPlayer()
        {
            return eventPlayer!;
        }

        public float EventMouseX()
        {
            return eventX;
        }

        public float EventMouseY()
        {
            return eventY;
        }

        public int EventMouseButton()
        {
            return eventButton;
        }

        public int EventKey()
        {
            return eventKey;
        }

        public int EventMeta()
        {
            return eventMeta;
        }

        public bool EventKeyDown()
        {
            return eventDown;
        }

        public int EventReleasedKey()
        {
            return releasedKey;
        }

        public int EventReleasedDowns()
        {
            return releasedDowns;
        }

        /// <summary>Runs an action with the event's values set, putting the previous ones back after it.</summary>
        private void Raise(int slot, Action action, float x, float y, int button, int key, int meta, bool down, int releasedCode, int releasedCount)
        {
            var before = eventPlayer;
            var beforeX = eventX;
            var beforeY = eventY;
            var beforeButton = eventButton;
            var beforeKey = eventKey;
            var beforeMeta = eventMeta;
            var beforeDown = eventDown;
            var beforeReleasedKey = releasedKey;
            var beforeReleasedDowns = releasedDowns;
            eventPlayer = world.PlayerAt(slot);
            eventX = x;
            eventY = y;
            eventButton = button;
            eventKey = key;
            eventMeta = meta;
            eventDown = down;
            releasedKey = releasedCode;
            releasedDowns = releasedCount;
            try
            {
                action();
            }
            finally
            {
                eventPlayer = before;
                eventX = beforeX;
                eventY = beforeY;
                eventButton = beforeButton;
                eventKey = beforeKey;
                eventMeta = beforeMeta;
                eventDown = beforeDown;
                releasedKey = beforeReleasedKey;
                releasedDowns = beforeReleasedDowns;
            }
        }

        /// <summary>The modifiers a person's keyboard holds now, as the game's events give them: 1 Shift, 2 Ctrl, 4 Alt, 8 Windows, added. A modifier's own press holds its own bit and its release does not (seen 11-03).</summary>
        private int MetaOf(int slot)
        {
            var keys = KeysOf(slot);
            var meta = 0;
            if (keys[(int)Key.LeftShift] || keys[(int)Key.RightShift])
            {
                meta += 1;
            }

            if (keys[(int)Key.LeftCtrl] || keys[(int)Key.RightCtrl])
            {
                meta += 2;
            }

            if (keys[(int)Key.LeftAlt] || keys[(int)Key.RightAlt])
            {
                meta += 4;
            }

            if (keys[(int)Key.LWin] || keys[(int)Key.RWin])
            {
                meta += 8;
            }

            return meta;
        }

        private void KeyEvent(int slot, int code, bool down)
        {
            Raise(slot, keyActions[slot]!, 0f, 0f, 0, code, MetaOf(slot), down, 0, 0);
        }

        // ---- A person's keyboard

        /// <summary>A person presses a key and holds it. Its press event comes when the game takes keyboard input, and the key repeats while it is held. Pressing Enter opens the chat box, or closes it when it is open (the closing press goes to the box).</summary>
        internal void KeyDown(int slot, int code, bool tapped)
        {
            var takes = TakesKeys(slot);
            var keys = KeysOf(slot);
            keys[code] = !tapped;
            if (takes)
            {
                KeyEvent(slot, code, true);
                if (!tapped)
                {
                    repeating[slot] = code;
                    repeatAt[slot] = world.Time + RepeatDelay;
                }
            }

            if (code == EnterCode && !unfocused[slot])
            {
                chatOpen[slot] = takes;
            }
        }

        /// <summary>A person lets a key go. Its release event comes when the game takes keyboard input then: not for the Enter that opened the chat box, but for the one that closed it.</summary>
        internal void KeyUp(int slot, int code)
        {
            KeysOf(slot)[code] = false;
            if (repeating[slot] == code)
            {
                repeating[slot] = 0;
            }

            if (TakesKeys(slot))
            {
                KeyEvent(slot, code, false);
            }
        }

        internal bool IsHeldBy(int slot, int code)
        {
            return KeysOf(slot)[code];
        }

        /// <summary>A person's game loses the keyboard (Alt+Tab, a click outside the window): every key they held reads as let go at once and no release event comes (seen 11-03).</summary>
        internal void LoseFocus(int slot)
        {
            unfocused[slot] = true;
            repeating[slot] = 0;
            var keys = KeysOf(slot);
            for (var code = 0; code < keys.Length; code++)
            {
                keys[code] = false;
            }
        }

        internal void RegainFocus(int slot)
        {
            unfocused[slot] = false;
        }

        // ---- A person's mouse

        /// <summary>A person's mouse moves over a place on the ground: one move event, when the build registers it.</summary>
        internal void MouseMoves(int slot, float x, float y)
        {
            Raise(slot, moves[slot]!, x, y, 0, 0, 0, false, 0, 0);
        }

        /// <summary>A person presses a mouse button over a place on the ground, and holds it: one move event first, when the build registers them (a click with the mouse still fired a move, then the press, then the release; seen 10-25).</summary>
        internal void MouseDown(int slot, float x, float y, int button)
        {
            if (moves[slot] != null)
            {
                MouseMoves(slot, x, y);
            }

            ButtonsOf(slot)[button] = true;
            Raise(slot, presses[slot]!, x, y, button, 0, 0, false, 0, 0);
        }

        /// <summary>A person lets a mouse button go over a place on the ground.</summary>
        internal void MouseUp(int slot, float x, float y, int button)
        {
            ButtonsOf(slot)[button] = false;
            Raise(slot, releases[slot]!, x, y, button, 0, 0, false, 0, 0);
        }

        internal bool IsButtonHeldBy(int slot, int button)
        {
            return ButtonsOf(slot)[button];
        }

        /// <summary>Puts a person's cursor at a place on their screen, without an event.</summary>
        internal void PlaceCursor(int slot, int x, int y)
        {
            cursorX[slot] = x;
            cursorY[slot] = y;
        }

        /// <summary>Puts a unit under a person's cursor, or none.</summary>
        internal void Hover(int slot, unit? target)
        {
            hovered[slot] = target;
        }

        // ---- A person leaves

        /// <summary>A slot's person left: what the package listened for runs, and the keys and buttons they held are let go.</summary>
        private void Left(int slot)
        {
            var list = leaves[slot];
            if (list != null)
            {
                for (var i = 0; i < list.Count; i++)
                {
                    Raise(slot, list[i], 0f, 0f, 0, 0, 0, false, 0, 0);
                }
            }

            LoseFocus(slot);
            chatOpen[slot] = false;
            var buttons = ButtonsOf(slot);
            for (var i = 0; i < buttons.Length; i++)
            {
                buttons[i] = false;
            }
        }

        // ---- Time

        /// <summary>As time moves: a held key's repeats come, and a release message sent arrives.</summary>
        private void Step()
        {
            if (retired)
            {
                return;
            }

            var now = world.Time;
            for (var slot = 0; slot < Player.MaxSlots; slot++)
            {
                var code = repeating[slot];
                if (code == 0)
                {
                    continue;
                }

                var count = 0;
                while (repeatAt[slot] <= now && count < 30 && repeating[slot] == code && keysHeld[slot] != null && keysHeld[slot][code] && TakesKeys(slot))
                {
                    repeatAt[slot] += RepeatEvery;
                    count++;
                    KeyEvent(slot, code, true);
                }

                if (repeatAt[slot] <= now)
                {
                    repeatAt[slot] = now + RepeatEvery;
                }
            }

            var i = 0;
            while (i < waiting.Count)
            {
                var message = waiting[i];
                if (message.Due <= now)
                {
                    waiting.RemoveAt(i);
                    var action = messageActions[message.Slot];
                    if (action != null)
                    {
                        Raise(message.Slot, action, 0f, 0f, 0, 0, 0, false, message.Key, message.Downs);
                    }
                }
                else
                {
                    i++;
                }
            }
        }

        // ---- The key world's reads and the release messages

        /// <summary>Whether the local machine holds the key now; a read outside Local.For is reported.</summary>
        public bool IsKeyHeld(int key)
        {
            LocalRead("key");
            var keys = keysHeld[LocalSlot];
            return keys != null && key > 0 && key < keys.Length && keys[key];
        }

        /// <summary>That person's machine's check: it sends a release message, which arrives about 0.1 s later, by the package's own rule (two checks in a row that find the key let go at the same count of downs).</summary>
        public void SendIfLetGo(player p, int key, int downs)
        {
            var slot = SlotOf(p);
            var machine = machines[slot];
            if (machine == null)
            {
                machine = new NativeKeyWorld();
                machines[slot] = machine;
            }

            var keys = keysHeld[slot];
            var held = keys != null && key > 0 && key < keys.Length && keys[key];
            if (!machine.Due(key, downs, held, world.Time))
            {
                return;
            }

            waiting.Add(new Message { Due = world.Time + SyncDelay, Slot = slot, Key = key, Downs = downs });
        }

        // ---- The mouse world's reads and changes

        public void WorldTopRight(out float maxX, out float maxY)
        {
            var bounds = world.WorldBounds();
            maxX = bounds[2];
            maxY = bounds[3];
        }

        public int MouseScreenX()
        {
            LocalRead("cursor");
            return cursorX[LocalSlot];
        }

        public int MouseScreenY()
        {
            LocalRead("cursor");
            return cursorY[LocalSlot];
        }

        public unit? MouseFocusUnit()
        {
            LocalRead("cursor");
            return hovered[LocalSlot];
        }

        public bool IsMouseButtonPressed(int button)
        {
            LocalRead("mouse button");
            var buttons = buttonsHeld[LocalSlot];
            return buttons != null && button > 0 && button < buttons.Length && buttons[button];
        }

        /// <summary>Puts the cursor where a player's screen has it; in the game only that player's machine has one, here each person's has.</summary>
        public void SetMouseScreen(player p, int x, int y)
        {
            PlaceCursor(SlotOf(p), x, y);
        }

        public void ShowCursor(player p, bool show)
        {
            cursorHidden[SlotOf(p)] = !show;
        }

        // ---- The camera's reads and changes

        public float CameraField(int field)
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).Shown(field);
        }

        public float CameraTargetX()
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).ShownTarget(true);
        }

        public float CameraTargetY()
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).ShownTarget(false);
        }

        public float CameraTargetZ()
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).ShownTargetZ();
        }

        public float CameraEyeX()
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).ShownEye().X;
        }

        public float CameraEyeY()
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).ShownEye().Y;
        }

        public float CameraEyeZ()
        {
            LocalRead("camera");
            return CameraAt(LocalSlot).ShownEye().Z;
        }

        public void SetField(player p, int field, float value, float seconds)
        {
            CameraAt(SlotOf(p)).SetField(field, value, seconds);
        }

        public void FollowUnit(player p, unit u, float offsetX, float offsetY)
        {
            CameraAt(SlotOf(p)).Follow(u, offsetX, offsetY);
        }

        public void StopFollowing(player p)
        {
            CameraAt(SlotOf(p)).StopFollowing();
        }

        public void ResetCamera(player p, float seconds)
        {
            CameraAt(SlotOf(p)).Reset(seconds);
        }

        public void SetBounds(player p, float minX, float minY, float maxX, float maxY)
        {
            CameraAt(SlotOf(p)).SetBounds(minX, minY, maxX, maxY);
        }

        public void ResetBounds(player p)
        {
            CameraAt(SlotOf(p)).ResetBounds();
        }

        /// <summary>Makes a setup from the numbers the build wrote: its place, its fields and their values; its camera type is not kept.</summary>
        public camerasetup MakeSetup(float[] values, int offset)
        {
            var made = new SimulatedSetup { X = values[offset], Y = values[offset + 1] };
            var count = (int)values[offset + 2];
            var at = offset + 3;
            for (var i = 0; i < count; i++)
            {
                made.Fields.Add((int)values[at]);
                made.Values.Add(values[at + 1]);
                at += 2;
            }

            var setup = new camerasetup();
            setups[setup] = made;
            return setup;
        }

        public void ApplySetup(player p, camerasetup setup, float seconds)
        {
            CameraAt(SlotOf(p)).Apply(setups[setup], seconds);
        }

        public void SetInputControlled(player p, int field, bool controlled)
        {
            CameraAt(SlotOf(p)).SetInputControlled(field, controlled);
        }

        public void AllowHotkeyLock(player p, bool allow)
        {
            CameraAt(SlotOf(p)).AllowHotkeyLock(allow);
        }

        public void Shake(player p, float strength)
        {
            CameraAt(SlotOf(p)).Shake(strength);
        }

        public void StopShake(player p)
        {
            CameraAt(SlotOf(p)).StopShake();
        }

        public void PlayModel(player p, string path)
        {
            CameraAt(SlotOf(p)).PlayModel(path);
        }
    }
}
