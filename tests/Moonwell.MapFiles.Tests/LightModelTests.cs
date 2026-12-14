using System.Text;
using Xunit.Abstractions;

namespace Moonwell.MapFiles.Tests;

public sealed class LightModelTests(ITestOutputHelper output)
{
    private const string TerrainMdl = "light-editor/56542caa-a3d6-4683-a48a-b7424da79cc5.mdl";
    private const string UnitMdl = "light-editor/a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl";
    private const string EditedMdl = "light-editor/edited/a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl";
    private const string LfMdl = "light-editor/1067db77-5b50-4a5c-8b62-8008c4529a51.mdl";
    private const string TerrainMdx = "light-editor/Terrain/lordaeron-copy.mdx";
    private const string UnitMdx = "light-editor/Unit/lordaeron-unit-copy.mdx";

    public static TheoryData<string> AllFiles => new() { EditedMdl, TerrainMdl, UnitMdl, LfMdl, TerrainMdx, UnitMdx };

    private static string Text(string file) => Encoding.UTF8.GetString(Fixtures.Bytes(file));

    private static void Floats(float[] expected, float[]? actual) => Assert.Equal(expected, actual ?? [float.NaN]);

    private static LightKey K(int time, float[] value, float[] inTan, float[] outTan) => new(time, value, inTan, outTan);

    private static readonly float[] Zero = [0, 0, 0];

    private static readonly LightKey[] SampleColor =
    [
        K(333, [0.799191f, 0.532794f, 0.313408f], Zero, [0.196887f, 0.223073f, 0.313408f]),
        K(13667, [0.996078f, 0.755867f, 0.626817f], [0.196887f, 0.223073f, 0.313408f], [0, 0.240211f, 0.369262f]),
        K(15333, [0.996078f, 0.996078f, 0.996078f], [0, 0.240211f, 0.369262f], Zero),
        K(15367, [0.996078f, 0.996078f, 0.996078f], Zero, Zero),
        K(43700, [0.996078f, 0.996078f, 0.996078f], Zero, Zero),
        K(45367, [0.996078f, 0.996078f, 0.996078f], Zero, [0, -0.147828f, -0.324197f]),
        K(48567, [0.996078f, 0.848251f, 0.671882f], [0, -0.147828f, -0.324197f], [-0.196887f, -0.315457f, -0.358473f]),
        K(60333, [0.799191f, 0.532794f, 0.313408f], [-0.196887f, -0.315457f, -0.358473f], Zero),
    ];

    private static readonly LightKey[] SampleAmbColor =
    [
        K(333, [0.799191f, 0.532794f, 0.313408f], Zero, [0.166639f, -0.010447f, 0.154114f]),
        K(13733, [0.96583f, 0.522347f, 0.467523f], [0.166639f, -0.010447f, 0.154114f], [0.0145619f, 0.317505f, 0.37233f]),
        K(15333, [0.980392f, 0.839852f, 0.839852f], [0.0145619f, 0.317505f, 0.37233f], Zero),
        K(15367, [0.980392f, 0.839852f, 0.839852f], Zero, Zero),
        K(43700, [0.980392f, 0.839852f, 0.839852f], Zero, [-0.0775508f, -0.317505f, -0.203499f]),
        K(45433, [0.902841f, 0.522347f, 0.636354f], [-0.0775508f, -0.317505f, -0.203499f], [0, 0, -0.266795f]),
        K(46733, [0.902841f, 0.522347f, 0.369559f], [0, 0, -0.266795f], [0.0629889f, 0, -0.108385f]),
        K(48333, [0.96583f, 0.522347f, 0.261174f], [0.0629889f, 0, -0.108385f], [-0.166639f, 0.010447f, 0.0522348f]),
        K(60333, [0.799191f, 0.532794f, 0.313408f], [-0.166639f, 0.010447f, 0.0522348f], Zero),
    ];

    [Theory]
    [MemberData(nameof(AllFiles))]
    public void Every_sample_round_trips_byte_for_byte(string file)
    {
        var bytes = Fixtures.Bytes(file);

        var model = LightModel.Read(bytes);

        Assert.Equal(bytes, model.Write());
    }

    [Theory]
    [InlineData(TerrainMdl, "\r\n")]
    [InlineData(LfMdl, "\n")]
    public void The_line_end_is_what_the_file_has(string file, string ending)
    {
        var model = LightModel.Read(Fixtures.Bytes(file));

        Assert.Equal(LightModelFormat.Mdl, model.Format);
        Assert.Equal(ending, model.LineEnding);
    }

    [Theory]
    [InlineData(TerrainMdl)]
    [InlineData(UnitMdl)]
    [InlineData(LfMdl)]
    [InlineData(TerrainMdx)]
    public void The_terrain_light_has_every_value_of_the_sample(string file)
    {
        var model = LightModel.Read(Fixtures.Bytes(file));
        var ambKeys = model.Lights[0].AmbColor.Track!.Keys;
        var colorKeys = model.Lights[0].Color.Track!.Keys;

        Assert.Equal(1800, model.FormatVersion);
        Assert.Equal("DNCLordaeronTerrain", model.Name);
        Assert.Equal(1, model.NumLights);
        Assert.Equal(150, model.BlendTime);
        var sequence = Assert.Single(model.Sequences);
        Assert.Equal("Stand", sequence.Name);
        Assert.Equal(333, sequence.Start);
        Assert.Equal(60333, sequence.End);
        Assert.Equal([0], model.GlobalSequences);

        var light = Assert.Single(model.Lights);
        Assert.Equal("FDirectSun", light.Name);
        Assert.Equal(LightType.Directional, light.Type);
        Floats([80f], light.AttenuationStart.Static);
        Floats([200f], light.AttenuationEnd.Static);
        Floats([1.3f], light.Intensity.Static);
        Floats([0.2f], light.AmbIntensity.Static);
        Floats([0.4f], light.ShadowIntensity.Static);
        Floats([0f], light.ShadowCastingStart.Static);
        Floats([0f], light.ShadowCastingEnd.Static);
        Floats([0.0005f], light.QuadraticFalloff.Static);
        Floats([0f], light.LinearFalloff.Static);
        Floats([1e-5f], light.Damping.Static);
        Floats([30.4879f, -24.1937f, 444.411f], light.Pivot);

        Assert.True(light.Color.IsTrack);
        Assert.Equal(LightInterpolation.Hermite, light.Color.Track!.Interpolation);
        Assert.Null(light.Color.Track.GlobalSeqId);
        AssertKeys(SampleColor, colorKeys, file == LfMdl ? 15193 : 15333);

        Assert.True(light.AmbColor.IsTrack);
        Assert.Equal(LightInterpolation.Hermite, light.AmbColor.Track!.Interpolation);
        Assert.Null(light.AmbColor.Track.GlobalSeqId);
        AssertKeys(SampleAmbColor, ambKeys, null);

        var rotation = light.Rotation.Track!;
        Assert.Equal(LightInterpolation.DontInterp, rotation.Interpolation);
        Assert.Equal(0, rotation.GlobalSeqId);
        var key = Assert.Single(rotation.Keys);
        Assert.Equal(333, key.Time);
        // The editor's MDL holds 6 digits; the MDX holds the number itself (0.3815389...), which the 6 digits round.
        float[] quaternion = [0.381539f, -0.215864f, -0.442587f, 0.782271f];
        for (var i = 0; i < 4; i++)
        {
            Assert.InRange(Math.Abs(quaternion[i] - key.Value[i]), 0f, 1e-6f);
        }
        Assert.Null(key.InTan);
        Assert.Null(key.OutTan);

        Assert.False(light.Translation.Exists);
        Assert.False(light.Scaling.Exists);
        Assert.False(light.Visibility.Exists);
    }

    [Fact]
    public void The_unit_light_of_the_game_differs_from_the_terrain_light_in_its_name_and_ambient_intensity()
    {
        var model = LightModel.Read(Fixtures.Bytes(UnitMdx));

        Assert.Equal("DNCLordaeronUnit", model.Name);
        Floats([0.3f], model.Lights[0].AmbIntensity.Static);
        Floats([1.3f], model.Lights[0].Intensity.Static);
        Floats([0.4f], model.Lights[0].ShadowIntensity.Static);
        Assert.Equal(SampleColor.Length, model.Lights[0].Color.Track!.Keys.Count);
    }

    [Fact]
    public void The_two_map_files_are_the_same_model()
    {
        Assert.Equal(Fixtures.Bytes(TerrainMdl), Fixtures.Bytes(UnitMdl));
    }

    [Fact]
    public void A_CRLF_copy_of_the_LF_sample_round_trips_and_inserts_with_CRLF()
    {
        var crlf = Text(LfMdl).Replace("\n", "\r\n", StringComparison.Ordinal);
        var bytes = Encoding.UTF8.GetBytes(crlf);

        var model = LightModel.Read(bytes);

        Assert.Equal("\r\n", model.LineEnding);
        Assert.Equal(bytes, model.Write());
        model.Lights[0].Color.SetKeyValue(0, 1, 2, 3);
        model.Lights[0].Visibility.SetStatic(1);
        var written = Encoding.UTF8.GetString(model.Write());
        Assert.DoesNotContain("\n", written.Replace("\r\n", string.Empty, StringComparison.Ordinal));
        Assert.Contains("\r\n\tstatic Visibility 1,\r\n}", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_byte_order_mark_is_kept()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Fixtures.Bytes(TerrainMdl)).ToArray();

        Assert.Equal(bytes, LightModel.Read(bytes).Write());
    }

    [Fact]
    public void Setting_a_static_value_changes_only_its_text()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdl));

        model.Lights[0].Intensity.SetStatic(2.5f);
        model.Lights[0].Damping.SetStatic(1e-5f);

        var expected = Text(TerrainMdl).Replace("static Intensity 1.3,", "static Intensity 2.5,", StringComparison.Ordinal);
        Assert.Equal(expected, Encoding.UTF8.GetString(model.Write()));
    }

    [Fact]
    public void Setting_a_key_changes_only_its_numbers()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdl));
        var light = model.Lights[0];

        light.Color.SetKeyTime(2, 15000);
        light.Color.SetKeyValue(1, 0.996078f, 0.5f, 0.626817f);
        light.Color.SetKeyOutTan(1, 0, 0.240211f, 0.4f);
        light.AmbColor.SetKeyInTan(8, -0.166639f, 0.5f, 0.0522348f);
        light.Rotation.SetKeyValue(0, 0, 0, 0, 1);
        light.SetPivot(1, 2, 3.5f);

        var expected = Text(TerrainMdl)
            .Replace("15333: { 0.996078, 0.996078, 0.996078 },", "15000: { 0.996078, 0.996078, 0.996078 },", StringComparison.Ordinal)
            .Replace("13667: { 0.996078, 0.755867, 0.626817 },", "13667: { 0.996078, 0.5, 0.626817 },", StringComparison.Ordinal)
            .Replace("OutTan { 0, 0.240211, 0.369262 },", "OutTan { 0, 0.240211, 0.4 },", StringComparison.Ordinal)
            .Replace("InTan { -0.166639, 0.010447, 0.0522348 },", "InTan { -0.166639, 0.5, 0.0522348 },", StringComparison.Ordinal)
            .Replace("333: { 0.381539, -0.215864, -0.442587, 0.782271 },", "333: { 0, 0, 0, 1 },", StringComparison.Ordinal)
            .Replace("{ 30.4879, -24.1937, 444.411 },", "{ 1, 2, 3.5 },", StringComparison.Ordinal);
        Assert.Equal(expected, Encoding.UTF8.GetString(model.Write()));
        Assert.NotEqual(Text(TerrainMdl), expected);
    }

    [Fact]
    public void Changing_the_shape_of_a_value_rewrites_only_that_value()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdl));

        model.Lights[0].Color.SetStatic(1, 0.5f, 0.25f);
        model.Lights[0].Rotation.SetTrack(new LightTrack(LightInterpolation.Linear, null, [new LightKey(0, [0, 0, 0, 1]), new LightKey(10, [0, 1, 0, 0])]));

        var written = Encoding.UTF8.GetString(model.Write());
        Assert.Contains("\tstatic Color { 1, 0.5, 0.25 },\r\n\tstatic AmbIntensity 0.2,", written, StringComparison.Ordinal);
        Assert.Contains("\tRotation 2 {\r\n\t\tLinear,\r\n\t\t0: { 0, 0, 0, 1 },\r\n\t\t10: { 0, 1, 0, 0 },\r\n\t}\r\n}", written, StringComparison.Ordinal);
        var again = LightModel.Read(written);
        Floats([1f, 0.5f, 0.25f], again.Lights[0].Color.Static);
        Assert.Equal(LightInterpolation.Linear, again.Lights[0].Rotation.Track!.Interpolation);
        Assert.Equal(2, again.Lights[0].Rotation.Track!.Keys.Count);
        AssertKeys(SampleAmbColor, again.Lights[0].AmbColor.Track!.Keys, null);
    }

    [Fact]
    public void A_value_the_light_lacks_is_inserted_after_the_one_before_it()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdl));

        model.Lights[0].Visibility.SetStatic(1);

        var written = Encoding.UTF8.GetString(model.Write());
        Assert.Contains("\t}\r\n\tstatic Visibility 1,\r\n}\r\nPivotPoints", written, StringComparison.Ordinal);
        Floats([1f], LightModel.Read(written).Lights[0].Visibility.Static);
    }

    [Fact]
    public void Model_values_are_set_in_place()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdl));

        model.Name = "DNCMine";
        model.BlendTime = 200;
        model.Sequences[0].End = 70000;
        model.SetGlobalSequence(0, 5);
        model.Lights[0].Name = "Sun";
        model.Lights[0].Type = LightType.Ambient;

        var expected = Text(TerrainMdl)
            .Replace("\"DNCLordaeronTerrain\"", "\"DNCMine\"", StringComparison.Ordinal)
            .Replace("BlendTime 150", "BlendTime 200", StringComparison.Ordinal)
            .Replace("333, 60333 }", "333, 70000 }", StringComparison.Ordinal)
            .Replace("Duration 0", "Duration 5", StringComparison.Ordinal)
            .Replace("\"FDirectSun\"", "\"Sun\"", StringComparison.Ordinal)
            .Replace("\tDirectional,", "\tAmbient,", StringComparison.Ordinal);
        Assert.Equal(expected, Encoding.UTF8.GetString(model.Write()));
    }

    [Fact]
    public void An_unknown_block_and_property_are_kept_and_reachable()
    {
        var text = Text(LfMdl)
            .Replace("Sequences 1 {", "// a note\nTextures 1 {\n\tBitmap {\n\t\tImage \"x.blp\",\n\t\tWrapWidth,\n\t}\n}\nSequences 1 {", StringComparison.Ordinal)
            .Replace("\tDirectional,", "\tDirectional,\n\tStrangeFlag 7,\n\tNew { 1, 2 },", StringComparison.Ordinal);

        var model = LightModel.Read(text);

        Assert.Equal(text, Encoding.UTF8.GetString(model.Write()));
        var textures = Assert.Single(model.Elements, element => element.Name == "Textures");
        Assert.Equal("Bitmap", textures.Children[0].Name);
        Assert.Equal(["Image", "\"x.blp\""], textures.Children[0].Find("Image")!.Header);
        Assert.Equal("StrangeFlag", model.Lights[0].Element!.Find("StrangeFlag")!.Name);
        Assert.Equal("New { 1, 2 },", model.Lights[0].Element!.Find("New")!.Text);
        model.Lights[0].Intensity.SetStatic(9);
        var after = Encoding.UTF8.GetString(model.Write());
        Assert.Contains("\tStrangeFlag 7,\n\tNew { 1, 2 },\n", after, StringComparison.Ordinal);
        Assert.Contains("Textures 1 {", after, StringComparison.Ordinal);
        Assert.Contains("static Intensity 9,", after, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("hello world", 1)]
    [InlineData("Version {\n\tFormatVersion 1800,\n}\nModel \"x\" {\n\tNumLights 1,\n", 4)]
    [InlineData("Version {\n\tFormatVersion 1800,\n}\n}\n", 4)]
    [InlineData("Version {\n\tFormatVersion 1800,\n}\nModel \"x {\n}\n", 4)]
    [InlineData("Version {\n\tFormatVersion 1800,\n}\nModel x = 3\n", 4)]
    [InlineData("Version {\n\tFormatVersion 1800,\n}\n/* never closed\n", 4)]
    [InlineData("Model \"x\" {\n}\n", 1)]
    public void Text_that_is_not_MDL_is_an_error_naming_the_line(string text, int line)
    {
        var e = Assert.Throws<LightModelException>(() => LightModel.Read(text));

        Assert.Equal(line, e.Line);
        Assert.StartsWith("Line " + line, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Bytes_that_are_not_text_are_an_error()
    {
        Assert.Throws<LightModelException>(() => LightModel.Read([0xFF, 0xFE, 0x00, 0x01, 0x80]));
        Assert.Throws<LightModelException>(() => LightModel.Read([]));
    }

    [Fact]
    public void A_value_that_is_neither_static_nor_a_track_is_an_error_when_read()
    {
        var model = LightModel.Read(Text(LfMdl).Replace("static Intensity 1.3,", "Intensity 1.3,", StringComparison.Ordinal));

        var e = Assert.Throws<LightModelException>(() => model.Lights[0].Intensity.Data);

        Assert.Equal(22, e.Line);
    }

    [Theory]
    [InlineData(0f, "0")]
    [InlineData(80f, "80")]
    [InlineData(200f, "200")]
    [InlineData(1.3f, "1.3")]
    [InlineData(0.2f, "0.2")]
    [InlineData(0.0005f, "0.0005")]
    [InlineData(1e-5f, "1e-005")]
    [InlineData(-0.147828f, "-0.147828")]
    [InlineData(444.411f, "444.411")]
    [InlineData(30.4879f, "30.4879")]
    [InlineData(-24.1937f, "-24.1937")]
    [InlineData(0.0145619f, "0.0145619")]
    [InlineData(0.0522348f, "0.0522348")]
    [InlineData(0.996078f, "0.996078")]
    [InlineData(0.98039215f, "0.980392")]
    [InlineData(1234567f, "1.23457e+006")]
    [InlineData(123456f, "123456")]
    [InlineData(0.0001f, "0.0001")]
    [InlineData(0.00001234f, "1.234e-005")]
    [InlineData(1e10f, "1e+010")]
    [InlineData(0.99999994f, "1")]
    [InlineData(-1.5f, "-1.5")]
    public void Numbers_are_written_as_percent_g(float value, string text)
    {
        Assert.Equal(text, LightModel.FormatNumber(value));
    }

    [Fact]
    public void A_number_that_is_not_finite_is_refused()
    {
        Assert.Throws<ArgumentException>(() => LightModel.FormatNumber(float.NaN));
        Assert.Throws<ArgumentException>(() => LightModel.FormatNumber(float.PositiveInfinity));
    }

    [Fact]
    public void Every_number_of_the_editors_file_is_written_as_the_editor_wrote_it()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdl));
        var light = model.Lights[0];
        var texts = new List<string>();
        foreach (var value in new[] { light.Color, light.AmbColor })
        {
            foreach (var key in value.Track!.Keys)
            {
                texts.AddRange(key.Value.Concat(key.InTan!).Concat(key.OutTan!).Select(LightModel.FormatNumber));
            }
        }

        var file = Text(TerrainMdl);
        foreach (var text in texts)
        {
            Assert.Contains(text, file, StringComparison.Ordinal);
        }

        Assert.All(light.Rotation.Track!.Keys[0].Value.Concat(light.Pivot!), number => Assert.Contains(LightModel.FormatNumber(number), file, StringComparison.Ordinal));
    }

    [Fact]
    public void A_new_model_is_read_back_as_it_was_made()
    {
        var color = LightValueData.Of(new LightTrack(LightInterpolation.Hermite, null,
        [
            K(333, [0.1f, 0.2f, 0.3f], Zero, [0.5f, 0.25f, 0.125f]),
            K(30000, [0.9f, 0.8f, 0.7f], [0.5f, 0.25f, 0.125f], Zero),
        ]));
        var spec = LightModelSpec.Directional(color, LightValueData.Of(0.3f, 0.4f, 0.5f));
        spec.ModelName = "DNCMyLight";
        spec.Lights[0].Values["Intensity"] = LightValueData.Of(0.75f);

        foreach (var format in new[] { LightModelFormat.Mdl, LightModelFormat.Mdx })
        {
            var model = LightModel.Create(spec, format);
            var again = LightModel.Read(model.Write());

            Assert.Equal(format, again.Format);
            Assert.Equal("DNCMyLight", again.Name);
            Assert.Equal(1, again.NumLights);
            Assert.Equal(150, again.BlendTime);
            Assert.Equal("Stand", again.Sequences[0].Name);
            Assert.Equal(333, again.Sequences[0].Start);
            Assert.Equal(60333, again.Sequences[0].End);
            Assert.Equal([0], again.GlobalSequences);
            var light = again.Lights[0];
            Assert.Equal("FDirectSun", light.Name);
            Assert.Equal(LightType.Directional, light.Type);
            Floats([0.75f], light.Intensity.Static);
            Floats([0.3f, 0.4f, 0.5f], light.AmbColor.Static);
            Floats([30.4879f, -24.1937f, 444.411f], light.Pivot);
            AssertKeys(color.Track!.Keys, light.Color.Track!.Keys, null);
            Assert.Equal(LightInterpolation.Hermite, light.Color.Track.Interpolation);
            Assert.Equal(0, light.Rotation.Track!.GlobalSeqId);
            Floats([0.2f], light.AmbIntensity.Static);
            Floats([0.0005f], light.QuadraticFalloff.Static);
        }

        Assert.Equal("\r\n", LightModel.Create(spec).LineEnding);
        Assert.DoesNotContain("//", LightModel.Create(spec).ToText(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_red_green_blue_helpers_store_blue_green_red_and_read_back_the_same()
    {
        var track = LightValueData.Of(new LightTrack(LightInterpolation.Hermite, null,
        [
            LightKey.FromRgb(333, 0.1f, 0.2f, 0.3f, Zero, [0.5f, 0.25f, 0.125f]),
            LightKey.FromRgb(30000, 0.9f, 0.8f, 0.7f, [0.5f, 0.25f, 0.125f], Zero),
        ]));
        var spec = LightModelSpec.Directional(track, LightValueData.OfRgb(1, 0, 0));

        Floats([0, 0, 1], spec.Lights[0].Values["AmbColor"].Static);
        foreach (var format in new[] { LightModelFormat.Mdl, LightModelFormat.Mdx })
        {
            var light = LightModel.Read(LightModel.Create(spec, format).Write()).Lights[0];

            Floats([0.3f, 0.2f, 0.1f], light.Color.Track!.Keys[0].Value);
            Floats([0.125f, 0.25f, 0.5f], light.Color.Track.Keys[0].OutTan);
            Floats([0.7f, 0.8f, 0.9f], light.Color.Track.Keys[1].Value);
            Floats([0.125f, 0.25f, 0.5f], light.Color.Track.Keys[1].InTan);

            var plain = LightModel.Read(LightModel.CreateDirectional(format: format).Write());
            plain.Lights[0].Color.SetStaticRgb(1, 0, 0);
            plain.Lights[0].AmbColor.SetStaticRgb(0.25f, 0.5f, 0.75f);
            var again = LightModel.Read(plain.Write()).Lights[0];
            Floats([0, 0, 1], again.Color.Static);
            Floats([0.75f, 0.5f, 0.25f], again.AmbColor.Static);
        }
    }

    [Fact]
    public void SetStaticRgb_is_for_the_two_colours_only()
    {
        var light = LightModel.CreateDirectional().Lights[0];

        Assert.Throws<InvalidOperationException>(() => light.Intensity.SetStaticRgb(1, 0, 0));
        Assert.Throws<ArgumentException>(() => LightKey.FromRgb(0, 1, 0, 0, [1f], null));
    }

    [Fact]
    public void A_new_default_model_is_the_samples_structure_with_static_colours()
    {
        var model = LightModel.CreateDirectional();

        var light = model.Lights[0];
        Floats([0.996078f, 0.996078f, 0.996078f], light.Color.Static);
        Assert.Equal(model.Write(), LightModel.Read(model.Write()).Write());
        Assert.StartsWith("Version {\r\n\tFormatVersion 1800,\r\n}\r\nModel \"DNCLordaeronTerrain\" {\r\n", model.ToText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LightModelFormat.Mdl, "Visibility")]
    [InlineData(LightModelFormat.Mdx, "Rotation")]
    public void A_spec_with_a_value_the_form_cannot_hold_is_refused(LightModelFormat format, string name)
    {
        var spec = LightModelSpec.Directional();
        spec.Lights[0].Values[name] = name == "Rotation" ? LightValueData.Of(0f, 0f, 0f, 1f) : LightValueData.Of(1f, 2f);

        Assert.Throws<ArgumentException>(() => LightModel.Create(spec, format));
    }

    [Fact]
    public void An_MDX_value_changes_only_its_bytes()
    {
        var bytes = Fixtures.Bytes(UnitMdx);
        var model = LightModel.Read(bytes);

        model.Lights[0].AmbIntensity.SetStatic(0.25f);
        model.Lights[0].Damping.SetStatic(1e-5f);

        var after = model.Write();
        Assert.Equal(bytes.Length, after.Length);
        var differing = Enumerable.Range(0, bytes.Length).Where(i => bytes[i] != after[i]).ToList();
        Assert.NotEmpty(differing);
        Assert.True(differing.Max() - differing.Min() < 4);
        Floats([0.25f], LightModel.Read(after).Lights[0].AmbIntensity.Static);
    }

    [Fact]
    public void An_MDX_key_and_model_values_change_only_their_bytes()
    {
        var bytes = Fixtures.Bytes(TerrainMdx);
        var model = LightModel.Read(bytes);

        model.Lights[0].Color.SetKeyTime(1, 14000);
        model.Lights[0].AmbColor.SetKeyOutTan(0, 0.5f, 0.5f, 0.5f);
        model.Lights[0].SetPivot(1, 2, 3);
        model.Sequences[0].End = 70000;
        model.BlendTime = 99;
        model.Name = "DNCMine";

        var after = model.Write();
        Assert.Equal(bytes.Length, after.Length);
        var differing = Enumerable.Range(0, bytes.Length).Where(i => bytes[i] != after[i]).Count();
        Assert.InRange(differing, 1, 4 + 12 + 4 + 4 + 12 + 80);
        var again = LightModel.Read(after);
        Assert.Equal(14000, again.Lights[0].Color.Track!.Keys[1].Time);
        Floats([0.5f, 0.5f, 0.5f], again.Lights[0].AmbColor.Track!.Keys[0].OutTan);
        Floats([1f, 2f, 3f], again.Lights[0].Pivot);
        Assert.Equal(70000, again.Sequences[0].End);
        Assert.Equal(99, again.BlendTime);
        Assert.Equal("DNCMine", again.Name);
        AssertKeys(SampleAmbColor, again.Lights[0].AmbColor.Track!.Keys.Select((key, i) => i == 0 ? K(333, key.Value, key.InTan!, [0.166639f, -0.010447f, 0.154114f]) : key).ToList(), null);
    }

    [Fact]
    public void An_MDX_track_can_be_replaced_and_a_static_value_drops_it()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdx));

        model.Lights[0].Intensity.SetTrack(new LightTrack(LightInterpolation.Linear, 0, [new LightKey(0, [1f]), new LightKey(100, [2f])]));
        model.Lights[0].Color.SetStatic(0.5f, 0.5f, 0.5f);

        var again = LightModel.Read(model.Write());
        var light = again.Lights[0];
        Assert.Equal(LightInterpolation.Linear, light.Intensity.Track!.Interpolation);
        Assert.Equal(0, light.Intensity.Track.GlobalSeqId);
        Assert.Equal([2f], light.Intensity.Track.Keys[1].Value);
        Floats([0.5f, 0.5f, 0.5f], light.Color.Static);
        AssertKeys(SampleAmbColor, light.AmbColor.Track!.Keys, null);
        Assert.Equal(LightInterpolation.DontInterp, light.Rotation.Track!.Interpolation);
        Assert.Equal(again.Write(), LightModel.Read(again.Write()).Write());
    }

    [Fact]
    public void An_MDX_value_without_the_forms_shape_is_refused()
    {
        var model = LightModel.Read(Fixtures.Bytes(TerrainMdx));

        Assert.Throws<InvalidOperationException>(() => model.Lights[0].Rotation.SetStatic(0, 0, 0, 1));
        Assert.Throws<InvalidOperationException>(() => model.Lights[0].Damping.SetTrack(new LightTrack(LightInterpolation.Linear, null, [new LightKey(0, [1f])])));
        Assert.Throws<InvalidOperationException>(() => model.NumLights = 2);
        Assert.Throws<ArgumentException>(() => model.Lights[0].Color.SetStatic(1f));
    }

    [Fact]
    public void An_unknown_MDX_chunk_and_an_unknown_track_are_kept()
    {
        var bytes = Fixtures.Bytes(TerrainMdx);
        var extra = Encoding.ASCII.GetBytes("ZZZZ").Concat(BitConverter.GetBytes(3)).Concat(new byte[] { 1, 2, 3 }).ToArray();
        var withChunk = bytes.Concat(extra).ToArray();

        var model = LightModel.Read(withChunk);

        Assert.Equal(withChunk, model.Write());
        Assert.Equal("ZZZZ", model.ChunkTags[^1]);
        Assert.Equal([1, 2, 3], model.Chunk(model.ChunkTags.Count - 1));
        model.Lights[0].Intensity.SetStatic(2);
        Assert.Equal("ZZZZ", LightModel.Read(model.Write()).ChunkTags[^1]);

        // A track tag the format here does not know, after the light's known tracks: the light's size grows and the bytes are kept.
        var lite = Array.IndexOf(model.ChunkTags.ToArray(), "LITE");
        var data = model.Chunk(lite);
        var unknownTrack = Encoding.ASCII.GetBytes("KXXX").Concat(BitConverter.GetBytes(0)).Concat(BitConverter.GetBytes(0)).Concat(BitConverter.GetBytes(-1)).ToArray();
        var grown = data.Concat(unknownTrack).ToArray();
        BitConverter.GetBytes(grown.Length).CopyTo(grown, 0);
        var rebuilt = Rebuild(bytes, "LITE", grown);

        var odd = LightModel.Read(rebuilt);

        Assert.Equal(rebuilt, odd.Write());
        odd.Lights[0].Intensity.SetStatic(2);
        var written = odd.Write();
        Assert.Contains("KXXX", Encoding.ASCII.GetString(written), StringComparison.Ordinal);
        Floats([2f], LightModel.Read(written).Lights[0].Intensity.Static);
        AssertKeys(SampleColor, LightModel.Read(written).Lights[0].Color.Track!.Keys, 15333);
    }

    [Theory]
    [InlineData(new byte[] { 0x4D, 0x44, 0x4C, 0x58, 1, 2 })]
    [InlineData(new byte[] { 0x4D, 0x44, 0x4C, 0x58, 0x4C, 0x49, 0x54, 0x45, 0xFF, 0xFF, 0xFF, 0x7F })]
    public void A_cut_short_MDX_model_is_an_error(byte[] bytes)
    {
        Assert.Throws<LightModelException>(() => LightModel.Read(bytes));
    }

    [Theory]
    [InlineData(TerrainMdx, TerrainMdl)]
    [InlineData(UnitMdx, UnitMdl)]
    public void The_MDX_preset_written_as_MDL_is_the_editors_file_without_its_two_comment_lines(string mdx, string mdl)
    {
        var converted = LightModel.Read(Fixtures.Bytes(mdx)).ConvertTo(LightModelFormat.Mdl).ToText();

        var expected = Text(mdl);
        var withoutComments = string.Concat(expected.Split("\r\n").Skip(2).Select(line => line + "\r\n"))[..^2];
        ReportDifferences(withoutComments, converted);
        if (mdx == TerrainMdx)
        {
            Assert.Equal(withoutComments, converted);
        }
    }

    [Fact]
    public void The_editors_MDL_written_as_MDX_is_the_preset_but_for_the_rotations_last_digits()
    {
        var converted = LightModel.Read(Fixtures.Bytes(TerrainMdl)).ConvertTo(LightModelFormat.Mdx).Write();

        var expected = Fixtures.Bytes(TerrainMdx);
        Assert.Equal(expected.Length, converted.Length);
        var differing = Enumerable.Range(0, expected.Length).Where(i => expected[i] != converted[i]).ToList();
        output.WriteLine($"MDL to MDX: differing offsets: {string.Join(",", differing)}");
        // The MDX holds the rotation key's quaternion at full precision, the MDL text has 6 digits of it: nothing else differs.
        var rotation = LightModel.Read(expected).Lights[0].Rotation.Track!.Keys[0].Value;
        Assert.NotEmpty(differing);
        Assert.All(differing, offset => Assert.InRange(offset, 672, 692));
        var back = LightModel.Read(converted).Lights[0].Rotation.Track!.Keys[0].Value;
        for (var i = 0; i < 4; i++)
        {
            Assert.InRange(Math.Abs(rotation[i] - back[i]), 0f, 1e-6f);
        }

        var patched = (byte[])converted.Clone();
        var patchModel = LightModel.Read(patched);
        patchModel.Lights[0].Rotation.SetKeyValue(0, rotation);
        Assert.Equal(expected, patchModel.Write());
    }

    [Theory]
    [InlineData(TerrainMdx)]
    [InlineData(UnitMdx)]
    [InlineData(TerrainMdl)]
    public void A_model_converted_to_the_other_form_and_back_has_the_same_values(string file)
    {
        var model = LightModel.Read(Fixtures.Bytes(file));
        var other = model.Format == LightModelFormat.Mdl ? LightModelFormat.Mdx : LightModelFormat.Mdl;

        var back = model.ConvertTo(other).ConvertTo(model.Format);

        Assert.Equal(model.Name, back.Name);
        Assert.Equal(model.Lights[0].AmbIntensity.Static, back.Lights[0].AmbIntensity.Static);
        AssertKeys(model.Lights[0].Color.Track!.Keys, back.Lights[0].Color.Track!.Keys, null);
        AssertKeys(model.Lights[0].AmbColor.Track!.Keys, back.Lights[0].AmbColor.Track!.Keys, null);
        Assert.Equal(model.Lights[0].Pivot, back.Lights[0].Pivot);
    }

    [Fact]
    public void The_edited_light_has_the_values_the_editor_saved()
    {
        var light = LightModel.Read(Fixtures.Bytes(EditedMdl)).Lights[0];

        Floats([1.65f], light.Intensity.Static);
        Floats([2.15f], light.AmbIntensity.Static);
        Floats([4.3f], light.ShadowIntensity.Static);
        Floats([80f], light.AttenuationStart.Static);
        Floats([200f], light.AttenuationEnd.Static);

        var color = light.Color.Track!.Keys;
        Assert.Equal([333, 10840, 13975, 19273, 34196, 39979, 46469, 60333], color.Select(key => key.Time));
        Assert.Equal(SampleColor.Select(key => key.Value), color.Select(key => key.Value));

        var amb = light.AmbColor.Track!.Keys;
        Assert.Equal(10, amb.Count);
        Assert.Equal([333, 9118, 13313, 18831, 39494, 41878, 44394, 46160, 47661, 60333], amb.Select(key => key.Time));
        Floats([0, 0, 0], amb[4].Value);
        Floats([0, 0, 0], amb[4].InTan);
        Floats([0, 0, 0], amb[4].OutTan);
        Floats([0.980392f, 0.839852f, 0.839852f], amb[5].Value);
        Floats([0.980392f, 0.839852f, 0.839852f], amb[3].Value);

        var rotation = Assert.Single(light.Rotation.Track!.Keys);
        Assert.Equal(32032, rotation.Time);
    }

    [Fact]
    public void The_edited_light_written_as_MDX_and_back_is_the_editors_file_but_for_the_comment_lines()
    {
        var model = LightModel.Read(Fixtures.Bytes(EditedMdl));

        var back = model.ConvertTo(LightModelFormat.Mdx).ConvertTo(LightModelFormat.Mdl).ToText();

        var expected = string.Concat(Text(EditedMdl).Split("\r\n").Skip(2).Select(line => line + "\r\n"))[..^2];
        Assert.Equal(expected, back);
    }

    [Fact]
    public void An_MDX_static_colour_is_red_green_blue_in_the_bytes_and_blue_green_red_in_the_API()
    {
        var spec = LightModelSpec.Directional(LightValueData.Of(0.25f, 0.5f, 0.75f), LightValueData.Of(0.125f, 0.375f, 0.625f));

        var bytes = LightModel.Create(spec, LightModelFormat.Mdx).Write();

        // The static block holds Color, then Intensity (4 bytes), then AmbColor: red, green, blue.
        var color = Bytes(0.75f, 0.5f, 0.25f);
        var at = bytes.AsSpan().IndexOf(color);
        Assert.True(at >= 0, "the reversed Color numbers are in the file");
        Assert.Equal(-1, bytes.AsSpan().IndexOf(Bytes(0.25f, 0.5f, 0.75f)));
        Assert.True(bytes.AsSpan(at + 16).StartsWith(Bytes(0.625f, 0.375f, 0.125f)), "AmbColor is 16 bytes after Color, reversed");

        var light = LightModel.Read(bytes).Lights[0];
        Floats([0.25f, 0.5f, 0.75f], light.Color.Static);
        Floats([0.125f, 0.375f, 0.625f], light.AmbColor.Static);
    }

    [Fact]
    public void An_MDX_model_with_static_colours_is_written_back_byte_for_byte()
    {
        var spec = LightModelSpec.Directional(LightValueData.Of(0.25f, 0.5f, 0.75f), LightValueData.Of(0.125f, 0.375f, 0.625f));
        var bytes = LightModel.Create(spec, LightModelFormat.Mdx).Write();

        var model = LightModel.Read(bytes);
        Assert.Equal(bytes, model.Write());

        // Setting what is already there changes nothing, and a changed number is the only one written.
        model.Lights[0].Color.Set(LightValueData.Of(model.Lights[0].Color.Static!));
        model.Lights[0].AmbColor.SetStatic(model.Lights[0].AmbColor.Static!);
        Assert.Equal(bytes, model.Write());

        model.Lights[0].Color.SetStatic(0.25f, 0.5f, 0.875f);
        var changed = LightModel.Read(model.Write()).Lights[0];
        Floats([0.25f, 0.5f, 0.875f], changed.Color.Static);
        Floats([0.125f, 0.375f, 0.625f], changed.AmbColor.Static);
    }

    [Theory]
    [InlineData(TerrainMdx)]
    [InlineData(UnitMdx)]
    public void An_MDX_fixture_read_and_written_is_byte_for_byte_the_same(string file)
    {
        var bytes = Fixtures.Bytes(file);

        Assert.Equal(bytes, LightModel.Read(bytes).Write());
    }

    [Fact]
    public void Converting_static_colours_between_the_forms_keeps_the_API_values()
    {
        var spec = LightModelSpec.Directional(LightValueData.Of(0.25f, 0.5f, 0.75f), LightValueData.Of(0.125f, 0.375f, 0.625f));
        var mdl = LightModel.Create(spec, LightModelFormat.Mdl);

        var toMdx = mdl.ConvertTo(LightModelFormat.Mdx);
        Floats([0.25f, 0.5f, 0.75f], toMdx.Lights[0].Color.Static);
        Floats([0.125f, 0.375f, 0.625f], toMdx.Lights[0].AmbColor.Static);

        var back = LightModel.Read(toMdx.Write()).ConvertTo(LightModelFormat.Mdl);
        Floats([0.25f, 0.5f, 0.75f], back.Lights[0].Color.Static);
        Floats([0.125f, 0.375f, 0.625f], back.Lights[0].AmbColor.Static);
    }

    [Fact]
    public void The_red_green_blue_helpers_mean_the_same_colour_in_both_forms()
    {
        foreach (var format in new[] { LightModelFormat.Mdl, LightModelFormat.Mdx })
        {
            var model = LightModel.Create(LightModelSpec.Directional(LightValueData.OfRgb(1, 0.5f, 0.25f), LightValueData.OfRgb(0.125f, 0.25f, 0.5f)), format);
            Floats([0.25f, 0.5f, 1f], model.Lights[0].Color.Static);

            model.Lights[0].Color.SetStaticRgb(0.5f, 0.25f, 0.125f);
            var light = LightModel.Read(model.Write()).Lights[0];
            Floats([0.125f, 0.25f, 0.5f], light.Color.Static);
            Floats([0.5f, 0.25f, 0.125f], light.AmbColor.Static);
        }

        // The file of an MDX model holds a static colour red first, so the same call writes the reverse of the API's numbers.
        var mdx = LightModel.Create(LightModelSpec.Directional(LightValueData.OfRgb(1, 0.5f, 0.25f)), LightModelFormat.Mdx).Write();
        Assert.True(mdx.AsSpan().IndexOf(Bytes(1f, 0.5f, 0.25f)) >= 0);
    }

    private static byte[] Bytes(params float[] values) => [.. values.SelectMany(value => BitConverter.GetBytes(value))];

    private void ReportDifferences(string expected, string actual)
    {
        var a = expected.Split("\r\n");
        var b = actual.Split("\r\n");
        for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            var left = i < a.Length ? a[i] : "<none>";
            var right = i < b.Length ? b[i] : "<none>";
            if (left != right)
            {
                output.WriteLine($"line {i + 1}: editor '{left}' vs converted '{right}'");
            }
        }
    }

    private static byte[] Rebuild(byte[] mdx, string tag, byte[] data)
    {
        var model = LightModel.Read(mdx);
        var all = new List<byte>(Encoding.ASCII.GetBytes("MDLX"));
        for (var i = 0; i < model.ChunkTags.Count; i++)
        {
            var chunk = model.ChunkTags[i] == tag ? data : model.Chunk(i);
            all.AddRange(Encoding.ASCII.GetBytes(model.ChunkTags[i]));
            all.AddRange(BitConverter.GetBytes(chunk.Length));
            all.AddRange(chunk);
        }

        return [.. all];
    }

    private static void AssertKeys(IReadOnlyList<LightKey> expected, IReadOnlyList<LightKey> actual, int? timeOfKey2)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(i == 2 && timeOfKey2 is not null && expected == SampleColor ? timeOfKey2.Value : expected[i].Time, actual[i].Time);
            Assert.Equal(expected[i].Value, actual[i].Value);
            Assert.Equal(expected[i].InTan, actual[i].InTan);
            Assert.Equal(expected[i].OutTan, actual[i].OutTan);
        }
    }
}
