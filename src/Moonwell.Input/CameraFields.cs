using System;
using System.Diagnostics;

namespace Moonwell
{
    /// <summary>Moonwell's own numbers for the camera's fields, which the world maps to the game's constants and the build writes into World Editor's cameras.</summary>
    internal static class CameraFields
    {
        /// <summary>The distance to the target.</summary>
        internal const int Distance = 0;

        /// <summary>The far clipping distance.</summary>
        internal const int FarZ = 1;

        /// <summary>The angle of attack.</summary>
        internal const int AngleOfAttack = 2;

        /// <summary>The field of view.</summary>
        internal const int FieldOfView = 3;

        /// <summary>The roll.</summary>
        internal const int Roll = 4;

        /// <summary>The rotation.</summary>
        internal const int Rotation = 5;

        /// <summary>The height offset.</summary>
        internal const int ZOffset = 6;

        /// <summary>A development build reports an angle of attack that puts the eye under the target, looking up (30 to 150 degrees, where 56 for "56 degrees down" is the likely mistake; a shallow look up, 0 to 30 or 150 to 180, is let pass; the game's own view is 304), at the line that set it. A release build leaves the check out.</summary>
        [Conditional("DEBUG")]
        internal static void CheckAngle(string label, float degrees)
        {
            var turn = degrees - 360f * (float)Math.Floor(degrees / 360f);
            if (turn >= 30f && turn <= 150f)
            {
                Dev.Report(label, "the angle of attack " + degrees + " looks up from under the ground: it counts from 360 (level) down to 270 (straight down), and the game's own view is 304, 56 degrees down; for " + degrees + " degrees down write " + (360f - degrees));
            }
        }
    }
}
