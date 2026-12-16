using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The object files and the objects' values in the script that a build writes for the maps that declare objects are the bytes
    /// release 0.42.0 wrote for them, however the classes say what they declare. The pins are SHA-256 of each file of the built map
    /// (<c>war3map.w3u</c>, <c>war3mapSkin.w3a</c> and the rest) and of the script's <c>MoonwellObjectValues</c> and
    /// <c>MoonwellTypeValues</c> tables with their line ends as <c>\n</c>, read from a build of 0.42.0 with the game 3.0.1.24371's
    /// tables; a new game version that changes a standard object changes them, and a pin is then taken again from a build that is
    /// known to be right.
    /// </summary>
    [Collection("Builds 2")]
    [Trait("Loads", "BuiltMap")]
    public sealed class ObjectBytesTests : IDisposable
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Pins = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
        {
            ["Objects"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["values.lua"] = "8d0518be460d54b24ea9a34fac8edf07627e6b54e7b5d72146c4b7c16318bbc9",
                ["war3map.w3a"] = "2421aba9b99168d3488edda047455dc9a6b1b38b7d314f9332c96bcabd05aa10",
                ["war3map.w3b"] = "f47d9276d36742d373ce0fb8d6b7b7b45934777be2e824b61d3f64e7a4c11e70",
                ["war3map.w3d"] = "55fb9284c404f90d28d6db807d87ee09a0f15859a33efbe22acdfb8a312a9cc0",
                ["war3map.w3h"] = "e5e03195a88dd495e0718d6502efbce27bb8ca0bf36ce284f84ae0a487d5c4ed",
                ["war3map.w3q"] = "ede92a5ca93bd260130c56a5eef7f5aa44cb3a6136995d3e16c94c743e11cd01",
                ["war3map.w3t"] = "ff4f21ae379ca8b3adcc435fac2181f1f88f58ba9c0ec8c6fed06d790f827a8d",
                ["war3map.w3u"] = "37888b0591f7ff94fbe9002ddc7256fbe14e9910f4feff3d224f05e41e92f4ec",
                ["war3mapSkin.w3a"] = "0bd60716d63fefa4bf6bffc348239a8b393e0cfba3f9778bfc08736c3b1ad3de",
                ["war3mapSkin.w3b"] = "1e09f66800e468e9b145b642423f38fdd0d9fff5b9575b97251e5d7fc88368dc",
                ["war3mapSkin.w3d"] = "ac5105e2d58b3f1a6cecb9eb2922decc953d1d375e027fac90d70ad23e586e42",
                ["war3mapSkin.w3h"] = "584cf5532514eb169d2454c5fdc075a1a7a2a0f4c50486dfc732ad7a62322b50",
                ["war3mapSkin.w3q"] = "bc02849111201fe2a6568c101e053350f209265773d8acc056433a7e7f1d1f1f",
                ["war3mapSkin.w3t"] = "d583802691f06fdbf6a5c51e31bc6aa85eec4f487e6a422f60d17b426258b127",
                ["war3mapSkin.w3u"] = "f149bc5e3667a1d1bd8eedaf0bb365817d46c1f3ac59fae49a4319639cd4538e",
            },
            ["RawSets"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["values.lua"] = "fb4f234e75c80de069bcebff9588fb890c25b8ac41e9a85c05ef3853dcff5e7d",
                ["war3map.w3u"] = "5957cfb566ab73b43cfd4dde4ddc638b5546116f4ed99947da002a5816983e0f",
                ["war3mapSkin.w3u"] = "61a6b818118f15b9f5e6c0c0882bb74a3fdd17c4ea3087a38b453fa04310a74a",
            },
            ["Spells"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                // Renewed once, for 0.45.0: a Channel class that sets no base order gets one of its own, so each of the 8 classes has Ncl6 at its 3 levels
                // and nothing else differs from 0.42.0's file (the pins of the other files and of values.lua are 0.42.0's).
                // Renewed again for 0.59.0: the fixture has three classes more (Mend, Smite and the buff Warded, so war3map.w3h and war3mapSkin.w3h
                // exist), and a template cast at a unit writes its Targets Allowed, so A0B1 and A0B7 have "atar" at their 3 levels; the 8 older
                // classes' other fields are 0.58.0's field for field, and war3map.w3u and war3mapSkin.w3u are unchanged.
                ["values.lua"] = "ce4bd2683747ed7f4213cacd6ae9315f782ecba81b6996b5c3df40c75cb91a80",
                ["war3map.w3a"] = "5daa7366add2594241544ecc7cd579431b720a78db8c57ab33d9f0eeeb638aae",
                ["war3map.w3h"] = "162d5dc8ef7c9efcb750fc8087a11e599a83f199ea6b0d04cc1e727920aab0a2",
                ["war3map.w3u"] = "c84fc7fe27edae8edf83d7dfd44e491e7bdd578a4461fca3ef4355af03e12089",
                ["war3mapSkin.w3a"] = "ce5c16ea67d67a22dd8e6d8c029c4616a3b8f8a08d34c0b694fa1194d97e59b7",
                ["war3mapSkin.w3h"] = "1d91ec571cec8c2b8a4f62cac860d4d21cce4b98f54e4590c90708490a5aed67",
                ["war3mapSkin.w3u"] = "49212578092b81ad28fff26a2fc5b47aa8d34164d1685ce0d0bf4fa12a23a186",
            },
            ["Sample"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["values.lua"] = "0b661f194ee77e0e04e40edf2c083feac90f4a27c8a79580b39fc0345e01b289",
                ["war3map.w3u"] = "68984469e63f0a6931eba09864c39ba3a135b1725226c5e32cdf5b81117b0267",
                ["war3mapSkin.w3u"] = "7414faa20e12cce812bf8c08242428306ccc9bb5d876eaf4ad5a38c4bbe5fcbe",
            },
            ["Damage"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["values.lua"] = "59c2d78d01c5b7ffd36852e935f41d644a728c2e274a84c466ff63964c84f96a",
                ["war3map.w3u"] = "2da460886a0d8c6c7b19ef968e773799432893b15567392d6e845c38fb66a948",
                ["war3mapSkin.w3u"] = "4cce61ad32b5428fbe729dc09eb2f37498064308f04de9565be72588d71e759d",
            },
            ["Template"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["values.lua"] = "25b6936c2dcf8ff84b94e222965916bf76c8048e5304cfcdf6125fab8cf98608",
                ["war3map.w3a"] = "88baeefb3244dfcd959d68459541a0ee1dfc8a6ae21cdaa3f64c893feade877a",
                ["war3map.w3u"] = "decbabd2add8bff0354b04b2ab81b35dc083f858719132189421d0f6d3e293ba",
                ["war3mapSkin.w3a"] = "6fe80443cffb6d5aea5e659dfcacfbcdcac7efb9dc76f978f3c461297abf99a5",
                ["war3mapSkin.w3u"] = "ad5e5660a543f1e19aa46e3825dafe3ed440d66a521b5242f38404f61149c6ad",
            },

        };

        private readonly FixtureBuilds fixtures;
        private readonly TestFolders folders;

        public ObjectBytesTests(FixtureBuilds fixtures, ITestOutputHelper output)
        {
            this.fixtures = fixtures;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Theory]
        [InlineData("Objects")]
        [InlineData("RawSets")]
        [InlineData("Spells")]
        [InlineData("Sample")]
        [InlineData("Damage")]
        public void a_fixtures_object_files_and_values_are_the_bytes_of_0_42_0(string fixture)
        {
            AssertPinned(fixture, fixtures.Of(fixture).Folder);
        }

        [Fact]
        public void the_templates_object_files_and_values_are_the_bytes_of_0_42_0()
        {
            // The template as a map takes it from the package, with the references of a fixture in place of the package's.
            var template = Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "template", "MoonwellMap"));
            var fixtureFolder = Path.Combine(TestFolders.Fixture("."), "Temp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(fixtureFolder);
            try
            {
                foreach (var file in Directory.GetFiles(template, "*", SearchOption.AllDirectories).Where(file => !file.Contains(".template.config", StringComparison.Ordinal)))
                {
                    var target = Path.Combine(fixtureFolder, Path.GetRelativePath(template, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target);
                }

                File.Delete(Path.Combine(fixtureFolder, "MoonwellMap.csproj"));
                File.WriteAllText(Path.Combine(fixtureFolder, "MoonwellMap.csproj"), """
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <TargetFramework>net10.0</TargetFramework>
                        <LangVersion>13</LangVersion>
                        <Nullable>enable</Nullable>
                        <ImplicitUsings>disable</ImplicitUsings>
                      </PropertyGroup>
                      <ItemGroup>
                        <Compile Remove="build/**" />
                        <Compile Remove="tests/**" />
                      </ItemGroup>
                      <ItemGroup>
                        <ProjectReference Include="..\..\..\..\src\Moonwell\Moonwell.csproj" />
                        <ProjectReference Include="..\..\..\..\src\Moonwell.Objects\Moonwell.Objects.csproj" />
                      </ItemGroup>
                    </Project>
                    """);

                // The package version the template prints is no object's; the fixture's references have no package to give it.
                var start = Path.Combine(fixtureFolder, "Start.cs");
                File.WriteAllText(start, File.ReadAllText(start).Replace("Package.Version", "\"0.0.0\"", StringComparison.Ordinal));

                var output = new StringWriter();
                var error = new StringWriter();
                var exitCode = Cli.Run(new[] { "build", fixtureFolder }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
                Assert.True(exitCode == 0, error.ToString() + output);

                AssertPinned("Template", fixtureFolder);
            }
            finally
            {
                TestFolders.Delete(fixtureFolder);
            }
        }

        internal static void AssertPinned(string name, string project)
        {
            var map = Directory.GetDirectories(Path.Combine(project, "build")).Single(folder => File.Exists(Path.Combine(folder, "war3map.lua")));
            var found = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var file in Directory.GetFiles(map, "war3map*.w3?").Where(file => Regex.IsMatch(Path.GetFileName(file), @"^war3map(Skin)?\.w3[uatbdhq]$")))
            {
                found[Path.GetFileName(file)] = Hash(File.ReadAllBytes(file));
            }

            found["values.lua"] = Hash(Encoding.UTF8.GetBytes(ValuesIn(File.ReadAllText(Path.Combine(map, "war3map.lua")))));

            Assert.Equal(Pins[name].OrderBy(pin => pin.Key, StringComparer.Ordinal), found.AsEnumerable());
        }

        // The lines of the script's MoonwellObjectValues and MoonwellTypeValues tables, each to its closing brace, line ends as \n.
        private static string ValuesIn(string script)
        {
            var text = new StringBuilder();
            var inTable = false;
            foreach (var raw in script.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (Regex.IsMatch(line, @"^Moonwell(Object|Type)Values = \{"))
                {
                    inTable = true;
                }

                if (inTable)
                {
                    text.Append(line).Append('\n');
                    inTable = line != "}";
                }
            }

            return text.ToString();
        }

        private static string Hash(byte[] bytes)
        {
            return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        }
    }
}
