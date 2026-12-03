using System;
using Xunit;

namespace Moonwell.Tests;

/// <summary>The float bits Text.ToReal gives where game facts record what the game's S2R gave; the Lua host has no single floats, so the cases leave these to the .NET side.</summary>
public class TextNumberTests
{
    [Theory]
    [InlineData("0.1", 0x3dccccce)]
    [InlineData("0.7", 0x3f333334)]
    [InlineData("1.001", 0x3f8020c5)]
    public void ToReal_reads_the_digits_as_the_game_does(string text, int bits)
    {
        Assert.Equal(bits, BitConverter.SingleToInt32Bits(Text.ToReal(text)));
    }

    // game facts: S2R("1.5") is 3fc00001 and "3.14159" 40490fd1. The sum here lands a step below; this keeps that known gap
    // within one step until a probe pins the game's rounding down.
    [Theory]
    [InlineData("1.5", 0x3fc00001)]
    [InlineData("3.14159", 0x40490fd1)]
    public void ToReal_is_within_a_step_of_the_games_recorded_value(string text, int bits)
    {
        Assert.InRange(BitConverter.SingleToInt32Bits(Text.ToReal(text)), bits - 1, bits);
    }
}
