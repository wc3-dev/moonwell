using System;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    /// <summary>The game as the input package sees it, through the game's natives; the only class of the package that calls them.</summary>
    internal sealed class NativeInputWorld : IInputWorld
    {
        // The map's camera bounds, read when the package installs, before any change, and used only on one machine's camera.
        private readonly float boundMinX = Natives.GetCameraBoundMinX();
        private readonly float boundMinY = Natives.GetCameraBoundMinY();
        private readonly float boundMaxX = Natives.GetCameraBoundMaxX();
        private readonly float boundMaxY = Natives.GetCameraBoundMaxY();

        /// <summary>One trigger for a player's leave.</summary>
        public void ListenLeave(player p, Action left)
        {
            var trigger = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerEvent(trigger, p, Natives.EVENT_PLAYER_LEAVE);
            Natives.TriggerAddAction(trigger, left);
        }

        /// <summary>Makes the triggers of a player's mouse: its moves (none when moved is null), its presses and its releases.</summary>
        public void ListenMouse(player p, Action? moved, Action pressed, Action released)
        {
            if (moved != null)
            {
                var move = Natives.CreateTrigger();
                Natives.TriggerRegisterPlayerEvent(move, p, Natives.EVENT_PLAYER_MOUSE_MOVE);
                Natives.TriggerAddAction(move, moved);
            }

            var press = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerEvent(press, p, Natives.EVENT_PLAYER_MOUSE_DOWN);
            Natives.TriggerAddAction(press, pressed);
            var release = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerEvent(release, p, Natives.EVENT_PLAYER_MOUSE_UP);
            Natives.TriggerAddAction(release, released);
        }

        /// <summary>The move triggers ListenMoves made, by player.</summary>
        private readonly System.Collections.Generic.Dictionary<player, trigger> moveTriggers = new System.Collections.Generic.Dictionary<player, trigger>();

        /// <summary>Makes a player's move trigger now, while the game runs.</summary>
        public void ListenMoves(player p, Action moved)
        {
            var move = Natives.CreateTrigger();
            Natives.TriggerRegisterPlayerEvent(move, p, Natives.EVENT_PLAYER_MOUSE_MOVE);
            Natives.TriggerAddAction(move, moved);
            moveTriggers[p] = move;
        }

        /// <summary>The move triggers StopMoves disabled, to be destroyed in the next instant.</summary>
        private readonly System.Collections.Generic.List<trigger> retired = new System.Collections.Generic.List<trigger>();

        /// <summary>Whether the timer that destroys the retired triggers is started.</summary>
        private bool retiring;

        /// <summary>Stops the move trigger ListenMoves made for a player at once (it is disabled, so no move reaches it), and destroys it in the next instant: a tracker may end inside the move's own action, which the game's trigger must not be destroyed under.</summary>
        public void StopMoves(player p)
        {
            if (moveTriggers.TryGetValue(p, out var move))
            {
                moveTriggers.Remove(p);
                Natives.DisableTrigger(move);
                retired.Add(move);
                if (!retiring)
                {
                    retiring = true;
                    Natives.TimerStart(Natives.CreateTimer(), 0f, false, DestroyRetired);
                }
            }
        }

        /// <summary>Destroys the triggers StopMoves retired, and the timer that came for them.</summary>
        private void DestroyRetired()
        {
            Natives.DestroyTimer(Natives.GetExpiredTimer());
            retiring = false;
            for (var i = 0; i < retired.Count; i++)
            {
                Natives.DestroyTrigger(retired[i]);
            }

            retired.Clear();
        }

        /// <summary>The player of the event being delivered.</summary>
        public player EventPlayer() => Natives.GetTriggerPlayer();

        /// <summary>The x the event gave.</summary>
        public float EventMouseX() => Natives.BlzGetTriggerPlayerMouseX();

        /// <summary>The y the event gave.</summary>
        public float EventMouseY() => Natives.BlzGetTriggerPlayerMouseY();

        /// <summary>The event's button, compared with the game's three constants: the game's right button was seen with handle id 4, not common.j's 3, so its number is not used.</summary>
        public int EventMouseButton()
        {
            var button = Natives.BlzGetTriggerPlayerMouseButton();
            if (button == Natives.MOUSE_BUTTON_TYPE_LEFT)
            {
                return 1;
            }

            if (button == Natives.MOUSE_BUTTON_TYPE_MIDDLE)
            {
                return 2;
            }

            if (button == Natives.MOUSE_BUTTON_TYPE_RIGHT)
            {
                return 3;
            }

            return 0;
        }

        /// <summary>The world's top-right corner; GetWorldBounds makes a rect, which is read and left.</summary>
        public void WorldTopRight(out float maxX, out float maxY)
        {
            var bounds = Natives.GetWorldBounds();
            maxX = Natives.GetRectMaxX(bounds);
            maxY = Natives.GetRectMaxY(bounds);
        }

        /// <summary>The cursor's x on the screen of this machine.</summary>
        public int MouseScreenX() => Natives.BlzGetMouseScreenPosX();

        /// <summary>The cursor's y on the screen of this machine.</summary>
        public int MouseScreenY() => Natives.BlzGetMouseScreenPosY();

        /// <summary>The unit under the cursor on this machine; null when none.</summary>
        public unit? MouseFocusUnit() => Natives.BlzGetMouseFocusUnit();

        /// <summary>Whether a button (1 left, 2 middle, 3 right) is held on this machine now; false for any other number.</summary>
        public bool IsMouseButtonPressed(int button)
        {
            if (button == 1)
            {
                return Natives.BlzIsMouseButtonPressed(Natives.MOUSE_BUTTON_TYPE_LEFT);
            }

            if (button == 2)
            {
                return Natives.BlzIsMouseButtonPressed(Natives.MOUSE_BUTTON_TYPE_MIDDLE);
            }

            if (button == 3)
            {
                return Natives.BlzIsMouseButtonPressed(Natives.MOUSE_BUTTON_TYPE_RIGHT);
            }

            return false;
        }

        /// <summary>Moves a player's cursor on that player's machine only.</summary>
        public void SetMouseScreen(player p, int x, int y)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.BlzSetMousePos(x, y);
            }
        }

        /// <summary>Shows or hides a player's cursor on that player's machine only.</summary>
        public void ShowCursor(player p, bool show)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.BlzEnableCursor(show);
            }
        }

        /// <summary>The game's camera field of a Moonwell code: the named constant, never ConvertCameraField on the number.</summary>
        private static camerafield FieldOf(int field)
        {
            if (field == 0)
            {
                return Natives.CAMERA_FIELD_TARGET_DISTANCE;
            }

            if (field == 1)
            {
                return Natives.CAMERA_FIELD_FARZ;
            }

            if (field == 2)
            {
                return Natives.CAMERA_FIELD_ANGLE_OF_ATTACK;
            }

            if (field == 3)
            {
                return Natives.CAMERA_FIELD_FIELD_OF_VIEW;
            }

            if (field == 4)
            {
                return Natives.CAMERA_FIELD_ROLL;
            }

            if (field == 5)
            {
                return Natives.CAMERA_FIELD_ROTATION;
            }

            if (field == 6)
            {
                return Natives.CAMERA_FIELD_ZOFFSET;
            }

            if (field == 7)
            {
                return Natives.CAMERA_FIELD_NEARZ;
            }

            if (field == 8)
            {
                return Natives.CAMERA_FIELD_LOCAL_PITCH;
            }

            if (field == 9)
            {
                return Natives.CAMERA_FIELD_LOCAL_YAW;
            }

            if (field == 10)
            {
                return Natives.CAMERA_FIELD_LOCAL_ROLL;
            }

            if (field == 11)
            {
                return Natives.CAMERA_FIELD_DEPTH_OF_FIELD_DISTANCE;
            }

            if (field == 12)
            {
                return Natives.CAMERA_FIELD_DEPTH_OF_FIELD_SCALE;
            }

            if (field == 13)
            {
                return Natives.CAMERA_FIELD_ZABSOLUTE;
            }

            throw new ArgumentException("No camera field has the code " + field + ".");
        }

        /// <summary>One field of this machine's camera.</summary>
        public float CameraField(int field) => Natives.GetCameraField(FieldOf(field));

        /// <summary>The x this machine's camera looks at.</summary>
        public float CameraTargetX() => Natives.GetCameraTargetPositionX();

        /// <summary>The y this machine's camera looks at.</summary>
        public float CameraTargetY() => Natives.GetCameraTargetPositionY();

        /// <summary>The z this machine's camera looks at.</summary>
        public float CameraTargetZ() => Natives.GetCameraTargetPositionZ();

        /// <summary>The x of this machine's camera eye.</summary>
        public float CameraEyeX() => Natives.GetCameraEyePositionX();

        /// <summary>The y of this machine's camera eye.</summary>
        public float CameraEyeY() => Natives.GetCameraEyePositionY();

        /// <summary>The z of this machine's camera eye.</summary>
        public float CameraEyeZ() => Natives.GetCameraEyePositionZ();

        /// <summary>Changes a field of a player's camera on that player's machine only; the game takes the angles in degrees.</summary>
        public void SetField(player p, int field, float value, float seconds)
        {
            var which = FieldOf(field);
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.SetCameraField(which, value, seconds);
            }
        }

        /// <summary>Locks a player's camera on a unit on that player's machine only; inheritOrientation stays false, as the game turns nothing with it (probe 11-09).</summary>
        public void FollowUnit(player p, unit u, float offsetX, float offsetY)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.SetCameraTargetController(u, offsetX, offsetY, false);
            }
        }

        /// <summary>Ends the lock by setting the camera's position to its own target, on that player's machine only.</summary>
        public void StopFollowing(player p)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.SetCameraPosition(Natives.GetCameraTargetPositionX(), Natives.GetCameraTargetPositionY());
            }
        }

        /// <summary>Puts a player's camera back to the game camera on that player's machine only.</summary>
        public void ResetCamera(player p, float seconds)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.ResetToGameCamera(seconds);
            }
        }

        /// <summary>Limits a player's camera on that player's machine only; the four corners go in the order World Editor's own script gives them.</summary>
        public void SetBounds(player p, float minX, float minY, float maxX, float maxY)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.SetCameraBounds(minX, minY, minX, maxY, maxX, maxY, maxX, minY);
            }
        }

        /// <summary>Makes a setup as War3Net's generated script does: the fields in the order given, then the destination, then the camera type unless it is -1.</summary>
        public camerasetup MakeSetup(float[] values, int offset)
        {
            var setup = Natives.CreateCameraSetup();
            var count = (int)values[offset + 2];
            var at = offset + 3;
            for (var i = 0; i < count; i++)
            {
                Natives.CameraSetupSetField(setup, FieldOf((int)values[at]), values[at + 1], 0f);
                at += 2;
            }

            Natives.CameraSetupSetDestPosition(setup, values[offset], values[offset + 1], 0f);
            var type = (int)values[at];
            if (type != -1)
            {
                Natives.BlzCameraSetupSetCameraType(setup, type);
            }

            return setup;
        }

        /// <summary>Applies a setup to a player's camera on that player's machine only, taking the seconds given even if the setup says otherwise.</summary>
        public void ApplySetup(player p, camerasetup setup, float seconds)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.CameraSetupApplyForceDuration(setup, true, seconds);
            }
        }

        /// <summary>Sets the map's bounds again, which the game reads back unchanged (probe 11-09), on that player's machine only.</summary>
        public void ResetBounds(player p)
        {
            SetBounds(p, boundMinX, boundMinY, boundMaxX, boundMaxY);
        }

        /// <summary>Gives a field to the player's input or takes it, on that player's machine only.</summary>
        public void SetInputControlled(player p, int field, bool controlled)
        {
            var which = FieldOf(field);
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.SetCameraFieldControlledByInput(which, controlled);
            }
        }

        /// <summary>Allows or stops Ctrl+C's lock, on that player's machine only.</summary>
        public void AllowHotkeyLock(player p, bool allow)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.BlzSetCameraAllowsHotkeyTargetLock(allow);
            }
        }

        /// <summary>Blizzard.j's earthquake noise, which checks the local player itself.</summary>
        public void Shake(player p, float strength)
        {
            Natives.CameraSetEQNoiseForPlayer(p, strength);
        }

        /// <summary>Blizzard.j's clearing of the noise, which checks the local player itself.</summary>
        public void StopShake(player p)
        {
            Natives.CameraClearNoiseForPlayer(p);
        }

        /// <summary>Plays the model's camera path, on that player's machine only.</summary>
        public void PlayModel(player p, string path)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.SetCinematicCamera(path);
            }
        }
    }
}
