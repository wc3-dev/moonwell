using System;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for rays 60,000 long. In .NET's single precision the circle's quadratic lost the small difference of its
    /// discriminant; Lua's numbers are doubles, so there these pass either way.
    /// </summary>
    public static class LongRayCases
    {
        private static void Unit(Vector2 normal, string what)
        {
            Expect.Near(1f, Trig.Sqrt(normal.X * normal.X + normal.Y * normal.Y), what + " normal length");
        }

        /// <summary>A ray that passes 0.4 outside a circle of 32 misses it.</summary>
        public static void CircleMissLong(FakeWorld world)
        {
            Expect.True(!Raycast.Circle(new Vector2(-30000f, 32.4f), new Vector2(30000f, 32.4f), Vector2.Zero, 32f, out _), "passes 0.4 outside");
            Expect.True(!Raycast.Circle(new Vector2(30000f, -32.4f), new Vector2(-30000f, -32.4f), Vector2.Zero, 32f, out _), "passes 0.4 outside, the other way");
        }

        /// <summary>A long ray that crosses a circle enters it where it should, with a unit normal.</summary>
        public static void CircleHitLong(FakeWorld world)
        {
            Expect.True(Raycast.Circle(new Vector2(-30000f, 0f), new Vector2(30000f, 0f), Vector2.Zero, 32f, out var hit), "through the center hits");
            Expect.Near(-32f, hit.Point.X, "through the center x");
            Expect.Near(0f, hit.Point.Y, "through the center y");
            Expect.Near(-1f, hit.Normal.X, "through the center normal x");
            Expect.Near(0f, hit.Normal.Y, "through the center normal y");
            Expect.Near((30000f - 32f) / 60000f, hit.Fraction, "through the center fraction");

            Expect.True(Raycast.Circle(new Vector2(-30000f, 16f), new Vector2(30000f, 16f), Vector2.Zero, 32f, out hit), "off the center hits");
            Expect.Near(-27.712812f, hit.Point.X, "off the center x");
            Expect.Near(16f, hit.Point.Y, "off the center y");
            Expect.Near(-0.8660254f, hit.Normal.X, "off the center normal x");
            Expect.Near(0.5f, hit.Normal.Y, "off the center normal y");
            Unit(hit.Normal, "off the center");

            Expect.True(Raycast.Circle(new Vector2(-30000f, 31.9f), new Vector2(30000f, 31.9f), Vector2.Zero, 32f, out hit), "grazing hits");
            Unit(hit.Normal, "grazing");
        }

        /// <summary>A long ray that starts on the surface and goes in finds where it crosses.</summary>
        public static void CircleSurfaceLong(FakeWorld world)
        {
            Expect.True(Raycast.Circle(new Vector2(-32.01f, 0f), new Vector2(30000f, 0f), Vector2.Zero, 32f, out var hit), "from the surface hits");
            Expect.Near(-32f, hit.Point.X, "from the surface x");
            Expect.Near(-1f, hit.Normal.X, "from the surface normal x");
            Unit(hit.Normal, "from the surface");
        }
    }
}
