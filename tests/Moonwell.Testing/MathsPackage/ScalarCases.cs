using System;

namespace Moonwell.Testing
{
    /// <summary>Cases for the maths package's numbers and angles (Maths and Angles), in degrees.</summary>
    public static class ScalarCases
    {
        /// <summary>Lerp does not clamp its t.</summary>
        public static void Lerp(FakeWorld world)
        {
            Expect.Near(12.5f, Maths.Lerp(10f, 20f, 0.25f), "Lerp(10, 20, 0.25)");
            Expect.Near(30f, Maths.Lerp(10f, 20f, 2f), "Lerp(10, 20, 2)");
        }

        /// <summary>InverseLerp gives where a value sits between two, and 0 when the two are the same.</summary>
        public static void InverseLerp(FakeWorld world)
        {
            Expect.Near(0.5f, Maths.InverseLerp(10f, 20f, 15f), "InverseLerp(10, 20, 15)");
            Expect.Near(0f, Maths.InverseLerp(5f, 5f, 5f), "InverseLerp(5, 5, 5)");
        }

        /// <summary>Remap carries a value from one range to another.</summary>
        public static void Remap(FakeWorld world)
        {
            Expect.Near(150f, Maths.Remap(5f, 0f, 10f, 100f, 200f), "Remap(5, 0, 10, 100, 200)");
        }

        /// <summary>Clamp keeps a value in a range; Wrap brings it round into [min, max).</summary>
        public static void ClampAndWrap(FakeWorld world)
        {
            Expect.Near(10f, Maths.Clamp(12f, 0f, 10f), "Clamp(12, 0, 10)");
            Expect.Near(0f, Maths.Clamp(-3f, 0f, 10f), "Clamp(-3, 0, 10)");
            Expect.Near(1f, Maths.Clamp01(1.5f), "Clamp01(1.5)");
            Expect.Near(10f, Maths.Wrap(370f, 0f, 360f), "Wrap(370, 0, 360)");
            Expect.Near(350f, Maths.Wrap(-10f, 0f, 360f), "Wrap(-10, 0, 360)");
            Expect.Near(0f, Maths.Wrap(360f, 0f, 360f), "Wrap(360, 0, 360)");
        }

        /// <summary>A negative zero made at run time: a hidden zero, as a float the compiler cannot fold.</summary>
        private static float NegativeZero()
        {
            var zero = 0f;
            for (var i = 0; i < 3; i++)
            {
                zero += Maths.Sign(0f);
            }

            return -zero * 1f;
        }

        /// <summary>A zero below zero (-0.0f) formatted with F, N and P gave -0.0, as .NET does, where the Lua stopped on a nil (CoreSystem 2.0.3-moonwell.22).</summary>
        public static void NegativeZeroFormats(FakeWorld world)
        {
            var negative = NegativeZero();
            Expect.Equal("-0", negative.ToString("F0"), "F0 of -0.0");
            Expect.Equal("-0.0", negative.ToString("F1"), "F1 of -0.0");
            Expect.Equal("-0.0|", $"{negative:F1}|", "F1 of -0.0 in an interpolation");
            Expect.Equal("-0.00", negative.ToString("N2"), "N2 of -0.0");
            // .NET's invariant culture puts a space before the % of P, the Lua does not; the text is the same without it.
            Expect.Equal("-0.0%", negative.ToString("P1").Replace(" ", ""), "P1 of -0.0");
            Expect.Equal("0.0", (negative + 0f).ToString("F1"), "F1 of -0.0 + 0");
        }

        /// <summary>An angle from AngleToPoint to a point at a negative zero in y, which read -0.0 in the Lua, formats as 0.0 as in .NET.</summary>
        public static void AngleOfNegativeZeroFormats(FakeWorld world)
        {
            var angle = Maths.AngleToPoint(1f, 0f, 5f, NegativeZero());
            Expect.Equal("0.0", $"{angle:F1}", "the angle to a point along +X");
            Expect.Equal("0.0", Angles.Normalize(NegativeZero()).ToString("F1"), "-0.0 normalized");
            Expect.Equal("0.0", Maths.Wrap(NegativeZero(), 0f, 360f).ToString("F1"), "-0.0 wrapped");
        }
        /// <summary>MoveToward steps toward a target and stops on it.</summary>
        public static void MoveToward(FakeWorld world)
        {
            Expect.Near(3f, Maths.MoveToward(0f, 10f, 3f), "MoveToward(0, 10, 3)");
            Expect.Near(10f, Maths.MoveToward(9f, 10f, 3f), "MoveToward(9, 10, 3)");
            Expect.Near(7f, Maths.MoveToward(10f, 0f, 3f), "MoveToward(10, 0, 3)");
        }

        /// <summary>Sign gives -1, 0 or 1; Near compares within a tolerance.</summary>
        public static void SignAndNear(FakeWorld world)
        {
            Expect.Near(-1f, Maths.Sign(-2f), "Sign(-2)");
            Expect.Near(0f, Maths.Sign(0f), "Sign(0)");
            Expect.Near(1f, Maths.Sign(0.5f), "Sign(0.5)");
            Expect.True(Maths.Near(1f, 1.0005f), "Near(1, 1.0005)");
            Expect.True(!Maths.Near(1f, 1.01f), "not Near(1, 1.01)");
            Expect.True(Maths.Near(1f, 1.01f, 0.1f), "Near(1, 1.01, 0.1)");
        }

        /// <summary>Near's own tolerance is 0.001 up to 1,000 and 1 part in a million of the larger value past it, as a float's step grows; one given is exact.</summary>
        public static void NearGrows(FakeWorld world)
        {
            Expect.True(Maths.Near(1000f, 1000.0005f), "Near(1000, 1000.0005)");
            Expect.True(!Maths.Near(1000f, 1000.01f), "not Near(1000, 1000.01)");
            Expect.True(Maths.Near(20000f, 20000.01f), "Near(20000, 20000.01)");
            Expect.True(Maths.Near(20000.01f, 20000f), "either way round");
            Expect.True(Maths.Near(-20000f, -20000.01f), "Near(-20000, -20000.01)");
            Expect.True(!Maths.Near(20000f, 20000.05f), "not Near(20000, 20000.05)");
            Expect.True(!Maths.Near(20000f, 20000.01f, 0.001f), "a tolerance given is exact");
            Expect.True(new Vector2(20000f, 5f).Near(new Vector2(20000.01f, 5f)), "Vector2.Near");
            Expect.True(!new Vector2(20000f, 5f).Near(new Vector2(20000.01f, 5f), 0.001f), "Vector2.Near with a tolerance");
            Expect.True(new Vector3(0f, 0f, 20000f).Near(new Vector3(0f, 0f, 20000.01f)), "Vector3.Near");
            Expect.True(!new Vector3(0f, 0f, 20000f).Near(new Vector3(0f, 0f, 20000.01f), 0.001f), "Vector3.Near with a tolerance");
        }

        /// <summary>Square roots are right to a float's rounding, in the game too, where its own gives 5.00006676 for 25; a length and a direction are built on them.</summary>
        public static void Sqrt(FakeWorld world)
        {
            Expect.True(Maths.Sqrt(25f) == 5f, "Sqrt(25)");
            Expect.True(Maths.Sqrt(100f) == 10f, "Sqrt(100)");
            Expect.True(Maths.Sqrt(0.25f) == 0.5f, "Sqrt(0.25)");
            Expect.True(Maths.Sqrt(0f) == 0f, "Sqrt(0)");
            Expect.True(MathF.Abs(Maths.Sqrt(3f) - 1.7320508f) < 0.000002f, "Sqrt(3)");
            Expect.True(MathF.Abs(new Vector2(60f, 80f).Length - 100f) < 0.0001f, "(60, 80).Length");
            Expect.True(MathF.Abs(Maths.Distance(0f, 0f, 3000f, 4000f) - 5000f) < 0.001f, "Distance to (3000, 4000)");
            Expect.True(MathF.Abs(new Vector2(0f, 25f).Normalized().Y - 1f) < 0.000002f, "(0, 25).Normalized()");
            Expect.True(MathF.Abs(new Vector3(0f, 0f, 3f).Normalized().Z - 1f) < 0.000002f, "(0, 0, 3).Normalized()");
        }

        /// <summary>The float forms: distance, and the facing from one point to another.</summary>
        public static void DistanceAndAngle(FakeWorld world)
        {
            Expect.Near(5f, Maths.Distance(0f, 0f, 3f, 4f), "Distance(0, 0, 3, 4)");
            Expect.Near(25f, Maths.DistanceSquared(0f, 0f, 3f, 4f), "DistanceSquared(0, 0, 3, 4)");
            Expect.Near(90f, Maths.AngleToPoint(0f, 0f, 0f, 5f), "AngleToPoint to +Y");
            Expect.Near(180f, Maths.AngleToPoint(0f, 0f, -1f, 0f), "AngleToPoint to -X");
            Expect.Near(270f, Maths.AngleToPoint(0f, 0f, 0f, -1f), "AngleToPoint to -Y");
            Expect.Near(0f, Maths.AngleToPoint(1f, 1f, 1f, 1f), "AngleToPoint the same point");
        }

        /// <summary>Polar gives both coordinates of the point that far that way, through out.</summary>
        public static void Polar(FakeWorld world)
        {
            Maths.Polar(0f, 0f, 90f, 10f, out var x, out var y);
            Expect.Near(0f, x, "Polar(0, 0, 90, 10) x");
            Expect.Near(10f, y, "Polar(0, 0, 90, 10) y");
            Maths.Polar(5f, 5f, 180f, 2f, out x, out y);
            Expect.Near(3f, x, "Polar(5, 5, 180, 2) x");
            Expect.Near(5f, y, "Polar(5, 5, 180, 2) y");
        }

        /// <summary>Normalize brings any angle into [0, 360), negative and large ones too.</summary>
        public static void AnglesNormalize(FakeWorld world)
        {
            Expect.Near(270f, Angles.Normalize(-90f), "Normalize(-90)");
            Expect.Near(0f, Angles.Normalize(720f), "Normalize(720)");
            Expect.Near(0f, Angles.Normalize(360f), "Normalize(360)");
            Expect.Near(45f, Angles.Normalize(45f), "Normalize(45)");
            Expect.Near(350f, Angles.Normalize(-370f), "Normalize(-370)");
        }

        /// <summary>Difference is the shortest signed turn, in [-180, 180).</summary>
        public static void AnglesDifference(FakeWorld world)
        {
            Expect.Near(20f, Angles.Difference(350f, 10f), "Difference(350, 10)");
            Expect.Near(-20f, Angles.Difference(10f, 350f), "Difference(10, 350)");
            Expect.Near(-180f, Angles.Difference(0f, 180f), "Difference(0, 180)");
            Expect.Near(90f, Angles.Difference(-90f, 0f), "Difference(-90, 0)");
        }

        /// <summary>Lerp and MoveToward on angles go the short way round, and the result is normalized.</summary>
        public static void AnglesLerpAndMove(FakeWorld world)
        {
            Expect.Near(0f, Angles.Lerp(350f, 10f, 0.5f), "Lerp(350, 10, 0.5)");
            Expect.Near(355f, Angles.MoveToward(350f, 10f, 5f), "MoveToward(350, 10, 5)");
            Expect.Near(10f, Angles.MoveToward(350f, 10f, 50f), "MoveToward(350, 10, 50) stops on it");
            Expect.Near(340f, Angles.MoveToward(10f, 340f, 40f), "MoveToward(10, 340, 40)");
        }

        /// <summary>Sin and Cos take degrees; the conversions agree with MathF.PI.</summary>
        public static void AnglesTrig(FakeWorld world)
        {
            Expect.Near(1f, Angles.Sin(90f), "Sin(90)");
            Expect.Near(-1f, Angles.Cos(180f), "Cos(180)");
            Expect.Near(0.5f, Angles.Sin(30f), "Sin(30)");
            Expect.Near(MathF.PI, Angles.ToRadians(180f), "ToRadians(180)");
            Expect.Near(90f, Angles.ToDegrees(MathF.PI / 2f), "ToDegrees(pi / 2)");
        }
    }
}
