using System.Text;

namespace Moonwell.MapFiles.Tests;

/// <summary>war3mapPostProcessing.txt, as World Editor 3.0's Post Processing window saves it.</summary>
public sealed class PostProcessingFileTests
{
    private static byte[] Sample() => File.ReadAllBytes(Path.Combine(Fixtures.Root, "light-editor", "post-processing", "war3mapPostProcessing.txt"));

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static string Text(PostProcessingFile file) => Encoding.UTF8.GetString(file.ToBytes());

    [Fact]
    public void the_editors_file_writes_back_to_the_same_bytes()
    {
        var bytes = Sample();

        Assert.Equal(81, bytes.Length);
        Assert.Equal(bytes, PostProcessingFile.Read(bytes).ToBytes());
    }

    [Fact]
    public void the_editors_file_holds_the_four_values_the_window_changed_and_no_other()
    {
        var file = PostProcessingFile.Read(Sample());

        Assert.Equal(0.8, file.Get(PostProcessingSettings.Bloom.BaseIntensity));
        Assert.True(file.GetFlag(PostProcessingSettings.Bloom.Enabled));
        Assert.Equal(1.0, file.Get(PostProcessingSettings.Bloom.Enabled));
        Assert.True(file.GetFlag(PostProcessingSettings.Tonemap.Enabled));
        Assert.Equal(1.5, file.Get(PostProcessingSettings.Tonemap.Exposure));
        Assert.Equal(["Bloom", "Tonemap"], file.Sections);
        Assert.Equal(["BaseIntensity", "Enabled"], file.Keys("Bloom"));
        Assert.Equal(["Enabled", "Exposure"], file.Keys("Tonemap"));
        Assert.Equal("0.800000", file.GetText("Bloom", "BaseIntensity"));
        var held = PostProcessingSettings.All.Where(file.Has).ToList();
        Assert.Equal(4, held.Count);
    }

    [Fact]
    public void a_value_the_file_does_not_hold_is_null_with_the_games_value_beside_it_and_the_ambient_occlusion_override_wrote_nothing()
    {
        var file = PostProcessingFile.Read(Sample());

        foreach (var setting in PostProcessingSettings.All.Where(setting => !file.Has(setting)))
        {
            Assert.Null(file.Get(setting));
            Assert.Null(file.GetFlag(setting));
            Assert.Null(file.GetText(setting.Section, setting.Key));
        }

        Assert.Null(file.Get(PostProcessingSettings.Assao.Enabled));
        Assert.Equal(1, PostProcessingSettings.Assao.Enabled.Default);
        Assert.Null(file.Get(PostProcessingSettings.Texture.NormalMapStrength));
        Assert.Equal(0.8, PostProcessingSettings.Texture.NormalMapStrength.Default);
        Assert.Equal("3.0.1.24371", PostProcessingFile.DefaultsGameVersion);
    }

    [Fact]
    public void the_defaults_are_the_games_file_of_3_0_1_24371_section_by_section()
    {
        string Row(string section) => string.Join(" ", PostProcessingSettings.All
            .Where(setting => setting.Section == section)
            .Select(setting => $"{setting.Key}={setting.Default.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));

        Assert.Equal(
            "AdaptiveQualityLimit=0.45 BlurPassCount=2 DetailShadowStrength=1 Enabled=1 FadeOutFrom=1300 FadeOutTo=0 HorizonAngleThreshold=0.5 PortraitDetailShadowStrength=5 QualityLevel=3 Radius=40 ShadowClamp=1 ShadowMultiplier=1.2 ShadowPower=5 Sharpness=1 TemporalSupersamplingAngleOffset=0 TemporalSupersamplingRadiusOffset=0.5",
            Row("ASSAO"));
        Assert.Equal("BaseIntensity=1 BaseSaturation=1 BloomIntensity=0.9 BloomSaturation=1 BloomThreshold=0.72 BlurAmount=3.75 BlurSampleCount=12 Enabled=0", Row("Bloom"));
        Assert.Equal("BaseIntensity=1 BaseSaturation=1 BloomIntensity=1.18 BloomSaturation=1.3 BloomThreshold=0.71 BlurAmount=1.5", Row("PortraitBloom"));
        Assert.Equal("Enabled=0 Exposure=1", Row("Tonemap"));
        Assert.Equal("NormalMapStrength=0.8", Row("Texture"));
        Assert.Equal(33, PostProcessingSettings.All.Count);
        Assert.Equal(PostProcessingSettings.All.Count, PostProcessingSettings.All.Select(setting => (setting.Section, setting.Key)).Distinct().Count());
        Assert.Same(PostProcessingSettings.Bloom.BlurAmount, PostProcessingSettings.Find("Bloom", "BlurAmount"));
        Assert.Null(PostProcessingSettings.Find("Bloom", "Nothing"));
        Assert.Equal(PostProcessingValueKind.Whole, PostProcessingSettings.Assao.QualityLevel.Kind);
        Assert.Equal(PostProcessingValueKind.Whole, PostProcessingSettings.Bloom.BlurSampleCount.Kind);
        Assert.Equal(PostProcessingValueKind.Flag, PostProcessingSettings.Tonemap.Enabled.Kind);
    }

    [Fact]
    public void an_empty_file_is_no_bytes_and_the_values_set_in_it_make_the_editors_file()
    {
        var file = PostProcessingFile.Empty();
        Assert.Empty(file.ToBytes());
        Assert.Empty(file.Sections);

        // Set in an order the editor does not write them in.
        file.Set(PostProcessingSettings.Tonemap.Exposure, 1.5);
        file.Set(PostProcessingSettings.Bloom.Enabled, true);
        file.Set(PostProcessingSettings.Tonemap.Enabled, true);
        file.Set(PostProcessingSettings.Bloom.BaseIntensity, 0.8);

        Assert.Equal(Sample(), file.ToBytes());
    }

    [Fact]
    public void setting_a_value_writes_it_in_the_editors_form_and_leaves_the_rest_as_it_was()
    {
        var file = PostProcessingFile.Read(Sample());

        file.Set(PostProcessingSettings.Tonemap.Exposure, 2);
        file.Set(PostProcessingSettings.Bloom.BlurSampleCount, 16);
        file.Set(PostProcessingSettings.Assao.Radius, 12.3456789);
        file.Set(PostProcessingSettings.PortraitBloom.BloomIntensity, 0.5);

        Assert.Equal(
            "[ASSAO]\nRadius=12.345679\n\n[Bloom]\nBaseIntensity=0.800000\nBlurSampleCount=16\nEnabled=1\n\n[PortraitBloom]\nBloomIntensity=0.500000\n\n[Tonemap]\nEnabled=1\nExposure=2.000000\n\n",
            Text(file));
        Assert.Equal(2.0, file.Get(PostProcessingSettings.Tonemap.Exposure));
        Assert.Equal(16.0, file.Get(PostProcessingSettings.Bloom.BlurSampleCount));
        Assert.Equal(["ASSAO", "Bloom", "PortraitBloom", "Tonemap"], file.Sections);
    }

    [Theory]
    [InlineData(0.8, "0.800000")]
    [InlineData(1.5, "1.500000")]
    [InlineData(0, "0.000000")]
    [InlineData(1300, "1300.000000")]
    [InlineData(-0.25, "-0.250000")]
    [InlineData(0.1234564, "0.123456")]
    [InlineData(0.1234566, "0.123457")]
    [InlineData(1e-9, "0.000000")]
    public void a_real_is_written_with_six_decimals_whatever_the_cultures_separator(double value, string written)
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("sv-SE");
        try
        {
            var file = PostProcessingFile.Empty();

            file.Set(PostProcessingSettings.Bloom.BaseIntensity, value);

            Assert.Equal(written, file.GetText("Bloom", "BaseIntensity"));
            Assert.Equal($"[Bloom]\nBaseIntensity={written}\n\n", Text(file));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = old;
        }
    }

    [Fact]
    public void a_whole_number_and_a_switch_are_written_as_integers_and_a_fraction_is_refused_for_them()
    {
        var file = PostProcessingFile.Empty();

        file.Set(PostProcessingSettings.Assao.QualityLevel, 2);
        file.Set(PostProcessingSettings.Assao.Enabled, false);

        Assert.Equal("[ASSAO]\nEnabled=0\nQualityLevel=2\n\n", Text(file));
        Assert.False(file.GetFlag(PostProcessingSettings.Assao.Enabled));
        Assert.Throws<ArgumentException>(() => file.Set(PostProcessingSettings.Assao.QualityLevel, 2.5));
        Assert.Throws<ArgumentException>(() => file.Set(PostProcessingSettings.Bloom.BlurSampleCount, 0.5));
        Assert.Throws<ArgumentException>(() => file.Set(PostProcessingSettings.Bloom.BlurAmount, double.NaN));
        Assert.Throws<ArgumentException>(() => file.Set(PostProcessingSettings.Bloom.BlurAmount, double.PositiveInfinity));
    }

    [Fact]
    public void a_value_is_removed_and_a_section_left_with_none_goes_with_it()
    {
        var file = PostProcessingFile.Read(Sample());

        Assert.True(file.Remove(PostProcessingSettings.Bloom.BaseIntensity));
        Assert.False(file.Remove(PostProcessingSettings.Bloom.BaseIntensity));
        Assert.False(file.Remove(PostProcessingSettings.Assao.Radius));
        Assert.Null(file.Get(PostProcessingSettings.Bloom.BaseIntensity));
        Assert.Equal("[Bloom]\nEnabled=1\n\n[Tonemap]\nEnabled=1\nExposure=1.500000\n\n", Text(file));

        Assert.True(file.Remove("Bloom", "Enabled"));
        Assert.Equal("[Tonemap]\nEnabled=1\nExposure=1.500000\n\n", Text(file));
        Assert.Equal(["Tonemap"], file.Sections);

        file.Remove(PostProcessingSettings.Tonemap.Enabled);
        file.Remove(PostProcessingSettings.Tonemap.Exposure);
        Assert.Empty(file.ToBytes());
    }

    [Fact]
    public void a_section_with_a_comment_stays_when_its_values_are_removed()
    {
        var file = PostProcessingFile.Read(Utf8("[Bloom]\n; mine\nEnabled=1\n\n"));

        file.Remove(PostProcessingSettings.Bloom.Enabled);

        Assert.Equal("[Bloom]\n; mine\n\n", Text(file));
    }

    [Fact]
    public void removing_the_defaults_drops_what_equals_the_games_value_and_only_when_asked_to()
    {
        var file = PostProcessingFile.Read(Utf8("[ASSAO]\nEnabled=1\nRadius=40.000000\nShadowPower=6.000000\n\n[Bloom]\nBaseIntensity=0.800000\nBlurSampleCount=12\nEnabled=0\n\n[Custom]\nKey=1\n\n"));
        var before = file.ToBytes();

        // Reading and writing keeps the defaults.
        Assert.Equal(before, PostProcessingFile.Read(before).ToBytes());

        var removed = file.RemoveDefaults();

        Assert.Equal(
            [PostProcessingSettings.Assao.Enabled, PostProcessingSettings.Assao.Radius, PostProcessingSettings.Bloom.BlurSampleCount, PostProcessingSettings.Bloom.Enabled],
            removed);
        Assert.Equal("[ASSAO]\nShadowPower=6.000000\n\n[Bloom]\nBaseIntensity=0.800000\n\n[Custom]\nKey=1\n\n", Text(file));
    }

    [Fact]
    public void the_editors_sample_has_no_default_in_it()
    {
        var file = PostProcessingFile.Read(Sample());

        Assert.Empty(file.RemoveDefaults());
        Assert.Equal(Sample(), file.ToBytes());
    }

    [Fact]
    public void crlf_line_ends_and_a_byte_order_mark_are_kept_and_new_lines_follow_them()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Utf8("[Bloom]\r\nBaseIntensity=0.800000\r\nEnabled=1\r\n\r\n[Tonemap]\r\nEnabled=1\r\n\r\n")).ToArray();

        var file = PostProcessingFile.Read(bytes);

        Assert.Equal(0.8, file.Get(PostProcessingSettings.Bloom.BaseIntensity));
        Assert.Equal(bytes, file.ToBytes());

        file.Set(PostProcessingSettings.Tonemap.Exposure, 1.5);
        file.Set(PostProcessingSettings.PortraitBloom.BlurAmount, 2);

        var written = file.ToBytes();
        Assert.Equal([0xEF, 0xBB, 0xBF], written[..3]);
        Assert.Equal(
            "[Bloom]\r\nBaseIntensity=0.800000\r\nEnabled=1\r\n\r\n[PortraitBloom]\r\nBlurAmount=2.000000\r\n\r\n[Tonemap]\r\nEnabled=1\r\nExposure=1.500000\r\n\r\n",
            Encoding.UTF8.GetString(written, 3, written.Length - 3));
    }

    [Fact]
    public void a_file_with_no_line_end_at_the_end_or_mixed_line_ends_writes_back_as_read()
    {
        foreach (var text in new[] { "[Bloom]\nEnabled=1", "[Bloom]\r\nEnabled=1\nBaseIntensity=2\r\n", "[Bloom]\rEnabled=1\r" })
        {
            Assert.Equal(Utf8(text), PostProcessingFile.Read(Utf8(text)).ToBytes());
        }

        var file = PostProcessingFile.Read(Utf8("[Bloom]\nBaseIntensity=1"));
        file.Set(PostProcessingSettings.Bloom.Enabled, true);
        Assert.Equal("[Bloom]\nBaseIntensity=1\nEnabled=1\n", Text(file));
    }

    [Fact]
    public void unknown_sections_keys_comments_and_blank_lines_are_kept_in_place_and_reachable()
    {
        var text = "; made by hand\n\n[Mine]\nAnything = a value\nZed=1\n\n[Bloom]\nEnabled=1\nWhatever=7\nBaseIntensity=0.800000\n\n[Zzz]\nK=v\n";
        var file = PostProcessingFile.Read(Utf8(text));

        Assert.Equal(Utf8(text), file.ToBytes());
        Assert.Equal(["Mine", "Bloom", "Zzz"], file.Sections);
        Assert.Equal(["Anything", "Zed"], file.Keys("Mine"));
        Assert.Equal("a value", file.GetText("Mine", "Anything"));
        Assert.Equal("7", file.GetText("Bloom", "Whatever"));
        Assert.Equal(["Enabled", "Whatever", "BaseIntensity"], file.Keys("Bloom"));
        Assert.Empty(file.Keys("Nothing"));
        Assert.True(file.GetFlag(PostProcessingSettings.Bloom.Enabled));

        // Changing a known value changes its line only; the unordered keys stay where they are.
        file.Set(PostProcessingSettings.Bloom.BaseIntensity, 1.1);
        file.SetText("Mine", "Anything", "changed");
        file.SetText("Mine", "Between", "x");
        Assert.Equal(
            "; made by hand\n\n[Mine]\nAnything=changed\nBetween=x\nZed=1\n\n[Bloom]\nEnabled=1\nWhatever=7\nBaseIntensity=1.100000\n\n[Zzz]\nK=v\n",
            Text(file));
        Assert.True(file.Remove("Mine", "Zed"));
        Assert.Equal("changed", file.GetText("Mine", "Anything"));
    }

    [Fact]
    public void a_key_that_appears_twice_is_read_and_set_at_its_first_line_and_removed_at_both()
    {
        var file = PostProcessingFile.Read(Utf8("[Bloom]\nEnabled=1\nEnabled=0\n"));

        Assert.True(file.GetFlag(PostProcessingSettings.Bloom.Enabled));
        file.Set(PostProcessingSettings.Bloom.Enabled, 2);
        Assert.Equal("[Bloom]\nEnabled=2\nEnabled=0\n", Text(file));
        file.Remove(PostProcessingSettings.Bloom.Enabled);
        Assert.Empty(file.ToBytes());
    }

    [Fact]
    public void names_are_matched_exactly()
    {
        var file = PostProcessingFile.Read(Utf8("[bloom]\nenabled=1\n"));

        Assert.Null(file.Get(PostProcessingSettings.Bloom.Enabled));
        Assert.Equal("1", file.GetText("bloom", "enabled"));
    }

    [Theory]
    [InlineData("[Bloom]\nEnabled=1\nnonsense\n", "line 3", "nonsense")]
    [InlineData("Enabled=1\n", "line 1", "before any section")]
    [InlineData("[Bloom\nEnabled=1\n", "line 1", "not a section header")]
    [InlineData("\n\n[Bloom]\n=1\n", "line 4", "Key=Value")]
    [InlineData("[]\n", "line 1", "not a section header")]
    public void text_that_is_not_ini_stops_with_the_line_named(string text, string line, string what)
    {
        var error = Assert.Throws<PostProcessingFileException>(() => PostProcessingFile.Read(Utf8(text)));

        Assert.Contains("war3mapPostProcessing.txt " + line, error.Message);
        Assert.Contains(what, error.Message);
    }

    [Fact]
    public void the_name_given_is_the_one_in_the_messages_and_bytes_that_are_not_text_are_refused()
    {
        var error = Assert.Throws<PostProcessingFileException>(() => PostProcessingFile.Read(Utf8("junk"), @"map\war3mapPostProcessing.txt"));
        Assert.StartsWith(@"map\war3mapPostProcessing.txt line 1", error.Message);

        var binary = Assert.Throws<PostProcessingFileException>(() => PostProcessingFile.Read([0xFF, 0xFE, 0x00, 0x5B]));
        Assert.Contains("not UTF-8 text", binary.Message);
    }

    [Fact]
    public void a_known_key_whose_text_is_not_a_number_names_its_line_when_read_as_one_and_stays_otherwise()
    {
        var text = "[Bloom]\nBaseIntensity=high\nEnabled=1\n";
        var file = PostProcessingFile.Read(Utf8(text));

        var error = Assert.Throws<PostProcessingFileException>(() => file.Get(PostProcessingSettings.Bloom.BaseIntensity));

        Assert.Contains("line 2", error.Message);
        Assert.Contains("high", error.Message);
        Assert.Equal("high", file.GetText("Bloom", "BaseIntensity"));
        Assert.DoesNotContain(PostProcessingSettings.Bloom.BaseIntensity, file.RemoveDefaults());
        Assert.Equal(Utf8(text), file.ToBytes());
    }

    [Theory]
    [InlineData("", "k", "v")]
    [InlineData("S", "", "v")]
    [InlineData("S]", "k", "v")]
    [InlineData("S", "k=1", "v")]
    [InlineData("S", "k", "a\nb")]
    [InlineData(" S", "k", "v")]
    public void a_text_value_that_the_file_could_not_read_back_is_refused(string section, string key, string value)
    {
        Assert.ThrowsAny<ArgumentException>(() => PostProcessingFile.Empty().SetText(section, key, value));
    }
}
