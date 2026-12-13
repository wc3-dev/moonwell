using System.Text;

namespace Moonwell.MapFiles.Tests;

/// <summary>war3map.w3l, as World Editor 3.0's Light Editor saves it.</summary>
public sealed class LightFileTests
{
    private static byte[] Sample(string name) => File.ReadAllBytes(Path.Combine(Fixtures.Root, "light-editor", name));

    [Theory]
    [InlineData("war3map.w3l")]
    [InlineData("war3map.empty.w3l")]
    [InlineData("war3map.both.w3l")]
    [InlineData("war3map.separate.w3l")]
    public void the_editors_files_write_back_to_the_same_bytes(string name)
    {
        var bytes = Sample(name);

        Assert.Equal(bytes, LightFile.Read(bytes).ToBytes());
    }

    [Fact]
    public void the_filled_file_names_the_terrain_model_and_has_the_terrain_light_on()
    {
        var file = LightFile.Read(Sample("war3map.w3l"));

        Assert.Equal("1067db77-5b50-4a5c-8b62-8008c4529a51.mdl", file.TerrainModelPath);
        Assert.True(file.TerrainCustomLightOn);
        Assert.Equal(1, file.TerrainCustomLightValue);
        Assert.Equal("05a5f320-9ab4-47d3-85c4-142625f983e1.mdl", file.UnitModelPath);
        Assert.False(file.UnitCustomLightOn);
        Assert.Equal(0, file.UnitCustomLightValue);
        Assert.False(file.SingleLightOn);
        Assert.Empty(file.TrailingBytes);
    }

    [Theory]
    [InlineData("war3map.both.w3l", 1)]
    [InlineData("war3map.separate.w3l", 0)]
    public void the_saved_light_files_name_both_models_and_the_switches(string name, int single)
    {
        var file = LightFile.Read(Sample(name));

        Assert.Equal("a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl", file.UnitModelPath);
        Assert.Equal("56542caa-a3d6-4683-a48a-b7424da79cc5.mdl", file.TerrainModelPath);
        Assert.Equal(1, file.UnitCustomLightValue);
        Assert.True(file.UnitCustomLightOn);
        Assert.Equal(1, file.TerrainCustomLightValue);
        Assert.True(file.TerrainCustomLightOn);
        Assert.Equal(single, file.SingleLightValue);
        Assert.Equal(single == 1, file.SingleLightOn);
        Assert.Empty(file.TrailingBytes);
    }

    [Fact]
    public void the_empty_file_has_no_light_and_is_the_editors_22_bytes()
    {
        var read = LightFile.Read(Sample("war3map.empty.w3l"));

        Assert.False(read.TerrainCustomLightOn);
        Assert.Equal(string.Empty, read.TerrainModelPath);
        Assert.Equal(Sample("war3map.empty.w3l"), LightFile.Empty().ToBytes());
        Assert.Equal(22, LightFile.Empty().ToBytes().Length);
    }

    [Fact]
    public void a_switch_other_than_0_and_1_and_trailing_bytes_round_trip()
    {
        var bytes = LightFile.Empty().ToBytes().Concat(new byte[] { 9, 8, 7 }).ToArray();
        bytes[14] = 5;   // the second number: 8 bytes of header, two empty paths, then the first number

        var file = LightFile.Read(bytes);

        Assert.Equal(5, file.TerrainCustomLightValue);
        Assert.True(file.TerrainCustomLightOn);
        Assert.Equal(new byte[] { 9, 8, 7 }, file.TrailingBytes);
        Assert.Equal(bytes, file.ToBytes());
    }

    [Fact]
    public void a_changed_file_writes_what_was_set()
    {
        var file = LightFile.Empty();
        file.TerrainModelPath = "light.mdl";
        file.TerrainCustomLightValue = 1;

        var again = LightFile.Read(file.ToBytes());

        Assert.Equal("light.mdl", again.TerrainModelPath);
        Assert.True(again.TerrainCustomLightOn);
    }

    [Fact]
    public void another_version_is_refused_naming_it()
    {
        var bytes = LightFile.Empty().ToBytes();
        bytes[4] = 4;

        var error = Assert.Throws<LightFileException>(() => LightFile.Read(bytes));

        Assert.Contains("version 4", error.Message);
        Assert.Contains("version 3", error.Message);
        Assert.StartsWith("war3map.w3l", error.Message);
    }

    [Fact]
    public void a_wrong_signature_is_refused_naming_it()
    {
        var bytes = LightFile.Empty().ToBytes();
        Encoding.ASCII.GetBytes("W3X!").CopyTo(bytes, 0);

        var error = Assert.Throws<LightFileException>(() => LightFile.Read(bytes));

        Assert.Contains("\"W3X!\"", error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(20)]
    public void a_file_that_ends_early_is_refused(int length)
    {
        var bytes = LightFile.Empty().ToBytes()[..length];

        Assert.Throws<LightFileException>(() => LightFile.Read(bytes));
    }
}
