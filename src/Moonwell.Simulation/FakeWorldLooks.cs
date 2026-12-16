using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>A weather effect the runtime asked the fake world for.</summary>
    public sealed class FakeWeather
    {
        /// <summary>Its four-letter id, its rect, whether it is on at this machine, and whether it was removed.</summary>
        public string Kind = "";
        public float Left, Bottom, Right, Top;
        public bool Shown;
        public bool Ended;
    }

    /// <summary>A lightning the runtime asked the fake world for, as it was last placed.</summary>
    public sealed class FakeBolt
    {
        /// <summary>Its code, its two ends with absolute heights, how many times it was moved, and whether it was removed.</summary>
        public string Kind = "";
        public float X1, Y1, Z1, X2, Y2, Z2;
        public int Moves;
        public bool Ended;

        /// <summary>The colour and alpha last set on it, each 0 to 1, and how many times it was set; white and opaque until set.</summary>
        public float Red = 1f, Green = 1f, Blue = 1f, Alpha = 1f;
        public int Colourings;
    }

    /// <summary>A ground image the runtime asked the fake world for, as it was last placed.</summary>
    public sealed class FakeImage
    {
        /// <summary>Its texture, its bottom-left corner and size, its image type, how many times it was moved, and whether it was removed.</summary>
        public string Texture = "";
        public float Left, Bottom, Width, Height;
        public int Layer;
        public int Moves;
        public bool Ended;

        /// <summary>Whether it is shown at this machine (hidden as the game makes it), drawn out of sight, and drawn above the water.</summary>
        public bool Shown;
        public bool RenderAlways;
        public bool AboveWater;

        /// <summary>The colour and alpha last set on it, each 0 to 255, and how many times it was set; white and opaque until set.</summary>
        public int Red = 255, Green = 255, Blue = 255, Alpha = 255;
        public int Colourings;
    }

    /// <summary>A fog modifier the runtime asked the fake world for: a circle, or a rect when Radius is 0.</summary>
    public sealed class FakeVision
    {
        /// <summary>The player, the state (0 visible, 1 fogged, 2 masked), the place, whether it beats units' sight, and whether it ended.</summary>
        public player Player = null!;
        public int State;
        public float X, Y, Radius;
        public float Left, Bottom, Right, Top;
        public bool OverUnits;
        public bool Ended;
    }

    /// <summary>A minimap ping this machine showed.</summary>
    public sealed class FakePing
    {
        /// <summary>The place, the seconds, the colour's parts and whether it was flashy.</summary>
        public float X, Y, Seconds;
        public int Red, Green, Blue;
        public bool Flashy;
    }

    /// <summary>A camera pan asked for a player.</summary>
    public sealed class FakeCameraPan
    {
        /// <summary>The player, the place, whether seconds were given (false is the game's own glide), and the seconds.</summary>
        public player Player = null!;
        public float X, Y, Seconds;
        public bool Timed;
    }

    /// <summary>A minimap icon the runtime asked the fake world for.</summary>
    public sealed class FakeIcon
    {
        /// <summary>The model, the place or the unit it follows, the colour's parts, whether it shows at this machine, and whether it was removed.</summary>
        public string Path = "";
        public float X, Y;
        public unit? Unit;
        public int Red, Green, Blue;
        public bool Shown = true;
        public bool Ended;
    }

    /// <summary>The fake world's looks, as IWorldLooks declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The scale of each unit, 1 until set.</summary>
        private readonly Dictionary<unit, float> scales = new Dictionary<unit, float>();

        /// <summary>The scale of a unit as the game's native reads it (<c>UNIT_RF_SCALING_VALUE</c>): what <see cref="ScaleUnit"/> set, else the machine's own scale of the unit's type (<see cref="SetMachineScale"/>), else the type's declared <c>usca</c>, else 1.</summary>
        public float ScaleOf(unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0.0f;
            }

            if (scales.TryGetValue(unit, out var scale))
            {
                return scale;
            }

            var typeId = UnitTypeId(unit);
            if (machineScales.TryGetValue(typeId, out var own))
            {
                return own;
            }

            return TypeValue(typeId, "usca") is float declared && declared > 0.0f ? declared : 1.0f;
        }

        /// <summary>Gives a unit the scale of its type on this machine, as the game's field reads it whatever was set: the machine's own (<see cref="SetMachineScale"/>), else the declared <c>usca</c>, else 1. Counts as a scale call.</summary>
        public void ResetScale(unit unit)
        {
            NoteGone(unit);
            ScaleCalls++;
            var typeId = UnitTypeId(unit);
            scales[unit] = machineScales.TryGetValue(typeId, out var own) ? own : TypeValue(typeId, "usca") is float declared && declared > 0.0f ? declared : 1.0f;
        }

        /// <summary>Sets the scale of a unit, and counts the call.</summary>
        public void ScaleUnit(unit unit, float scale)
        {
            NoteGone(unit);
            ScaleCalls++;
            scales[unit] = scale;
        }

        /// <summary>Keeps the four values a unit was tinted with.</summary>
        public void TintUnit(unit unit, int red, int green, int blue, int alpha)
        {
            NoteGone(unit);
            Tints[unit] = new int[] { red, green, blue, alpha };
        }

        /// <summary>Keeps the player colour a unit was given.</summary>
        public void SetUnitTeamColor(unit unit, int color)
        {
            NoteGone(unit);
            TeamColors[unit] = color;
        }

        /// <summary>Records an animation played by name, or queued.</summary>
        public void AnimateUnit(unit unit, string name, bool queued)
        {
            Animated(unit, (queued ? "queue " : "play ") + name);
        }

        /// <summary>Records an animation played by index.</summary>
        public void AnimateUnitByIndex(unit unit, int index)
        {
            Animated(unit, "index " + index);
        }

        /// <summary>Records an animation speed.</summary>
        public void SetUnitAnimationSpeed(unit unit, float speed)
        {
            Animated(unit, "speed " + speed.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Records a tag added or removed.</summary>
        public void TagUnitAnimation(unit unit, string tag, bool add)
        {
            Animated(unit, (add ? "tag " : "untag ") + tag);
        }

        private void Animated(unit unit, string what)
        {
            NoteGone(unit);
            if (!UnitAnimations.TryGetValue(unit, out var asked))
            {
                asked = new List<string>();
                UnitAnimations[unit] = asked;
            }

            asked.Add(what);
        }
    }
}
