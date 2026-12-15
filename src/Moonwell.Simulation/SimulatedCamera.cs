using System;

namespace Moonwell
{
    /// <summary>
    /// One player's camera in a simulation, from <c>sim.CameraOf(player)</c>: what the map set on it, read at the game's time now.
    /// A change glides linearly over the seconds it was given (measured for a camera setup's move, 11-11, and for the rotate mode,
    /// which keep a constant rate; assumed for the fields), and the reads here give the value as it is by now, where the game's
    /// own reads (<c>player.Camera().TargetX</c> inside <c>Local.For</c>) give the old place of the target until the next frame, where a
    /// field set with no seconds reads new in the same call (measured, 12-15). Each player has a
    /// camera of their own here, where the game has only the local machine's: a change for a player moves that player's camera, and
    /// the map's reads inside <c>Local.For(player, ...)</c> read the camera of the player the simulation's local slot is.
    /// A pan with seconds goes towards the place it was given and is held inside the bounds at each read, as the game's does
    /// (measured, 12-15). The start place is the player's start location, and the bounds are the map's own (the build gives them to the
    /// simulation) or, with no build data, the world less 512 at the sides and 256 above and below. The numbers are the Reforged
    /// ones (target height and height offset 10, far clip 5300); the classic ones (0 and 5000) are not simulated. Not measured, so assumed:
    /// a pan's glide with no seconds, which has no length here, so it ends in the same instant (the game's is by the next frame);
    /// the eye's height and its read in the same call. The eye's place round the target follows the measured arcs (a rotation of 90 puts the eye south of the target at the
    /// distance times the cosine of the pitch, 11-09 and 11-11). A camera setup's type is not kept.
    /// </summary>
    public sealed class SimulatedCamera
    {
        /// <summary>The channels: the camera's fields by Moonwell's code (0 to 13), then the target's x and y.</summary>
        private const int TargetXChannel = 14, TargetYChannel = 15, Channels = 16;

        private readonly FakeWorld world;

        private readonly int slot;

        /// <summary>Each channel's glide: where it began, where it goes, when it began and how long it takes (0 is at once).</summary>
        private readonly float[] fromValue = new float[Channels];

        private readonly float[] toValue = new float[Channels];

        private readonly float[] startedAt = new float[Channels];

        private readonly float[] lasting = new float[Channels];

        /// <summary>What each channel showed before the change of the instant it last changed in, which the game's own reads still give then.</summary>
        private readonly float[] shownBefore = new float[Channels];

        /// <summary>The numbers the game camera has: what Reset glides back to, and each channel started at.</summary>
        private readonly float[] gameCamera = new float[Channels];

        /// <summary>Whether the player's own input still changes each field: the mouse wheel zooms, and so on.</summary>
        private readonly bool[] byInput = new bool[Channels];

        private unit? followed;

        private float followX;

        private float followY;

        private float minX, minY, maxX, maxY;

        private readonly float mapMinX, mapMinY, mapMaxX, mapMaxY;

        private bool hotkeyLock = true;

        private float shaking;

        private string? model;

        /// <summary>Makes the camera of a slot, at the player's start location, held by the map's bounds.</summary>
        internal SimulatedCamera(FakeWorld world, int slot, float left, float bottom, float right, float top)
        {
            this.world = world;
            this.slot = slot;
            mapMinX = left;
            mapMinY = bottom;
            mapMaxX = right;
            mapMaxY = top;
            minX = left;
            minY = bottom;
            maxX = right;
            maxY = top;
            gameCamera[CameraFields.Distance] = 2000f;
            gameCamera[CameraFields.FarZ] = 5300f;
            gameCamera[CameraFields.AngleOfAttack] = Angles.ToRadians(304f);
            gameCamera[CameraFields.FieldOfView] = Angles.ToRadians(70f);
            gameCamera[CameraFields.Roll] = 0f;
            gameCamera[CameraFields.Rotation] = Angles.ToRadians(90f);
            gameCamera[CameraFields.ZOffset] = 10f;
            gameCamera[NearZ] = 16f;
            var start = world.PlayerAt(slot);
            gameCamera[TargetXChannel] = world.StartXOf(start);
            gameCamera[TargetYChannel] = world.StartYOf(start);
            for (var i = 0; i < Channels; i++)
            {
                fromValue[i] = gameCamera[i];
                toValue[i] = gameCamera[i];
                shownBefore[i] = gameCamera[i];
                startedAt[i] = -1f;
                byInput[i] = true;
            }
        }

        /// <summary>Moonwell's code for the near clip, which only a camera setup sets.</summary>
        private const int NearZ = 7;

        /// <summary>The player of this camera.</summary>
        public Player Player => Player.Get(slot);

        /// <summary>The x the camera looks at, now.</summary>
        public float TargetX => TargetOf(false, true);

        /// <summary>The y the camera looks at, now.</summary>
        public float TargetY => TargetOf(false, false);

        /// <summary>The z the camera looks at, now: the height offset (measured so while a lock follows a unit, assumed elsewhere).</summary>
        public float TargetZ => ValueAt(CameraFields.ZOffset, false, true);

        /// <summary>The place the camera looks at, now.</summary>
        public Vector3 Target => new Vector3(TargetX, TargetY, TargetZ);

        /// <summary>The distance from the camera to its target, now.</summary>
        public float Distance => ValueAt(CameraFields.Distance, false);

        /// <summary>The angle of attack in degrees, now.</summary>
        public float AngleOfAttack => Angles.ToDegrees(ValueAt(CameraFields.AngleOfAttack, false));

        /// <summary>The rotation in degrees, now.</summary>
        public float Rotation => Angles.ToDegrees(ValueAt(CameraFields.Rotation, false));

        /// <summary>The roll in degrees, now.</summary>
        public float Roll => Angles.ToDegrees(ValueAt(CameraFields.Roll, false));

        /// <summary>The field of view in degrees, now.</summary>
        public float FieldOfView => Angles.ToDegrees(ValueAt(CameraFields.FieldOfView, false));

        /// <summary>The far clipping distance, now.</summary>
        public float FarZ => ValueAt(CameraFields.FarZ, false);

        /// <summary>The height offset above the ground, now.</summary>
        public float ZOffset => ValueAt(CameraFields.ZOffset, false);

        /// <summary>The place of the camera's eye, now, from the target, the distance, the angle of attack and the rotation (see the class's remark for what is measured of it).</summary>
        public Vector3 Eye => EyeOf(false);

        /// <summary>The unit the camera is locked on; null when it follows none.</summary>
        public Unit? Following => followed == null ? null : Unit.Of(followed);

        /// <summary>The offset a lock on a unit keeps, in the world's directions.</summary>
        public Vector2 FollowOffset => new Vector2(followX, followY);

        /// <summary>The rect the camera is held in: the map's, or the one <c>SetBounds</c> gave.</summary>
        public Bounds Bounds => Bounds.FromCorners(new Vector2(minX, minY), new Vector2(maxX, maxY));

        /// <summary>Whether the mouse wheel zooms the camera: true at the start, false after <c>LockZoom</c> or a follow camera.</summary>
        public bool ZoomedByInput => byInput[CameraFields.Distance];

        /// <summary>Whether the player's own input turns the camera: false after <c>LockRotation</c> or a follow camera.</summary>
        public bool RotatedByInput => byInput[CameraFields.Rotation];

        /// <summary>Whether the player's own input tilts the camera: false while a follow camera runs.</summary>
        public bool TiltedByInput => byInput[CameraFields.AngleOfAttack];

        /// <summary>Whether Ctrl+C may lock the camera on a selected unit: true at the start.</summary>
        public bool HotkeyLockAllowed => hotkeyLock;

        /// <summary>The strength of the shake going now; 0 when none.</summary>
        public float ShakeStrength => shaking;

        /// <summary>The path of the camera model playing now; null when none.</summary>
        public string? Model => model;

        /// <summary>The value the game's own read gives for a channel: a field is new in the same call, and the target's place is the one before the change of this instant, until the next frame.</summary>
        internal float Shown(int channel)
        {
            return ValueAt(channel, true);
        }

        /// <summary>The game's target, as its own reads give it.</summary>
        internal float ShownTarget(bool x)
        {
            return TargetOf(true, x);
        }

        /// <summary>The game's target height, as its own read gives it: the height offset before the change of this instant, until the next frame.</summary>
        internal float ShownTargetZ()
        {
            return ValueAt(CameraFields.ZOffset, true, true);
        }

        /// <summary>The game's eye, as its own reads give it.</summary>
        internal Vector3 ShownEye()
        {
            return EyeOf(true);
        }

        /// <param name="channel">The channel.</param>
        /// <param name="late">Whether to give the value the game's own read gives; only the target's place and height are late, a field is new at once.</param>
        /// <param name="targetPart">True for the height offset read as the target's height, which is late as the target's place is.</param>
        private float ValueAt(int channel, bool late, bool targetPart = false)
        {
            var now = world.Time;
            if (late && (channel >= TargetXChannel || targetPart) && now <= startedAt[channel])
            {
                return shownBefore[channel];
            }

            var seconds = lasting[channel];
            if (seconds <= 0f || now >= startedAt[channel] + seconds)
            {
                return toValue[channel];
            }

            return fromValue[channel] + (toValue[channel] - fromValue[channel]) * ((now - startedAt[channel]) / seconds);
        }

        private float TargetOf(bool late, bool x)
        {
            if (followed != null)
            {
                var place = x ? world.UnitX(followed) + followX : world.UnitY(followed) + followY;
                return Clamp(place, x ? minX : minY, x ? maxX : maxY);
            }

            return x ? Clamp(ValueAt(TargetXChannel, late), minX, maxX) : Clamp(ValueAt(TargetYChannel, late), minY, maxY);
        }

        private Vector3 EyeOf(bool late)
        {
            var tx = TargetOf(late, true);
            var ty = TargetOf(late, false);
            var tz = ValueAt(CameraFields.ZOffset, late, true);
            var distance = ValueAt(CameraFields.Distance, late);
            var pitch = Vector2.FromAngle(Angles.ToDegrees(ValueAt(CameraFields.AngleOfAttack, late)) - 360f, distance);
            var flat = Vector2.FromAngle(Angles.ToDegrees(ValueAt(CameraFields.Rotation, late)), pitch.X);
            return new Vector3(tx - flat.X, ty - flat.Y, tz - pitch.Y);
        }

        private static float Clamp(float value, float low, float high)
        {
            return value < low ? low : value > high ? high : value;
        }

        private static bool IsAngle(int field)
        {
            return field == CameraFields.AngleOfAttack || field == CameraFields.FieldOfView || field == CameraFields.Roll || field == CameraFields.Rotation || field == 8 || field == 9 || field == 10;
        }

        /// <summary>Starts a glide on a channel from where it is now.</summary>
        private void Glide(int channel, float value, float seconds)
        {
            var now = world.Time;
            var current = channel == TargetXChannel ? Clamp(ValueAt(channel, false), minX, maxX) : channel == TargetYChannel ? Clamp(ValueAt(channel, false), minY, maxY) : ValueAt(channel, false);
            if (now > startedAt[channel])
            {
                shownBefore[channel] = current;
            }

            fromValue[channel] = current;
            toValue[channel] = value;
            startedAt[channel] = now;
            lasting[channel] = seconds;
        }

        /// <summary>Changes a field of the camera, by Moonwell's code; the value is in degrees for an angle, as the package gives it to the game.</summary>
        internal void SetField(int field, float value, float seconds)
        {
            if (field < 0 || field > 13)
            {
                throw new ArgumentException("No camera field has the code " + field + ".");
            }

            Glide(field, IsAngle(field) ? Angles.ToRadians(value) : value, seconds);
        }

        /// <summary>Moves the target to a place over some seconds; a lock on a unit ends, as a pan ends it.</summary>
        internal void Pan(float x, float y, float seconds)
        {
            if (followed != null)
            {
                var atX = TargetOf(false, true);
                var atY = TargetOf(false, false);
                followed = null;
                Glide(TargetXChannel, atX, 0f);
                Glide(TargetYChannel, atY, 0f);
            }

            // The game goes towards the place it was given and holds the camera in its bounds at each frame (measured, 12-15).
            Glide(TargetXChannel, x, seconds);
            Glide(TargetYChannel, y, seconds);
        }

        /// <summary>Locks the camera on a unit with an offset.</summary>
        internal void Follow(unit target, float offsetX, float offsetY)
        {
            followed = target;
            followX = offsetX;
            followY = offsetY;
        }

        /// <summary>Ends a lock by setting the camera's position to its own target.</summary>
        internal void StopFollowing()
        {
            Pan(TargetOf(false, true), TargetOf(false, false), 0f);
        }

        /// <summary>Holds the camera in a rect, and moves the target in if it is outside.</summary>
        internal void SetBounds(float left, float bottom, float right, float top)
        {
            minX = left;
            minY = bottom;
            maxX = right;
            maxY = top;
            if (followed == null)
            {
                Pan(TargetOf(false, true), TargetOf(false, false), 0f);
            }
        }

        /// <summary>Holds the camera in the map's rect again.</summary>
        internal void ResetBounds()
        {
            SetBounds(mapMinX, mapMinY, mapMaxX, mapMaxY);
        }

        /// <summary>Puts the camera back to the game camera: a lock on a unit ends and the target stays where it was, the fields glide linearly to the start numbers, and the camera model ends (measured, 11-09 and 12-15).</summary>
        internal void Reset(float seconds)
        {
            model = null;
            if (followed != null)
            {
                StopFollowing();
            }

            for (var field = 0; field <= 13; field++)
            {
                Glide(field, gameCamera[field], seconds);
            }
        }

        /// <summary>The numbers a camera setup has for a field it does not name, which applying it gives the camera (measured, 12-15; the far clip is the Reforged one, 5400). The distance is not among them: a setup that names none leaves the camera's own.</summary>
        private static readonly float[,] SetupDefaults = new float[,]
        {
            { CameraFields.AngleOfAttack, 304f },
            { CameraFields.Rotation, 90f },
            { CameraFields.Roll, 0f },
            { CameraFields.FieldOfView, 70f },
            { CameraFields.FarZ, 5400f },
            { CameraFields.ZOffset, 0f },
        };

        /// <summary>Applies a camera setup: its fields and its place glide in over the seconds, and each field it does not name (but the distance) glides to the number a setup has for it.</summary>
        internal void Apply(SimulatedSetup setup, float seconds)
        {
            for (var i = 0; i < setup.Fields.Count; i++)
            {
                SetField(setup.Fields[i], setup.Values[i], seconds);
            }

            for (var i = 0; i < SetupDefaults.GetLength(0); i++)
            {
                var field = (int)SetupDefaults[i, 0];
                if (!setup.Fields.Contains(field))
                {
                    SetField(field, SetupDefaults[i, 1], seconds);
                }
            }

            Pan(setup.X, setup.Y, seconds);
        }

        /// <summary>Gives a field to the player's input or takes it.</summary>
        internal void SetInputControlled(int field, bool controlled)
        {
            byInput[field] = controlled;
        }

        /// <summary>Allows Ctrl+C's lock or not.</summary>
        internal void AllowHotkeyLock(bool allow)
        {
            hotkeyLock = allow;
        }

        /// <summary>Starts a shake.</summary>
        internal void Shake(float strength)
        {
            shaking = strength;
        }

        /// <summary>Ends a shake.</summary>
        internal void StopShake()
        {
            shaking = 0f;
        }

        /// <summary>Plays a camera model.</summary>
        internal void PlayModel(string path)
        {
            model = path;
        }
    }

    /// <summary>A camera setup the package made: the fields it sets, in degrees for an angle, and the place it looks at.</summary>
    internal sealed class SimulatedSetup
    {
        internal float X, Y;

        internal System.Collections.Generic.List<int> Fields = new System.Collections.Generic.List<int>();

        internal System.Collections.Generic.List<float> Values = new System.Collections.Generic.List<float>();
    }
}
