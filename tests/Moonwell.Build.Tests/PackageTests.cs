using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using Xunit;

namespace Moonwell.Build.Tests
{
    [Collection("Builds alone")]
    public sealed class PackageTests : IClassFixture<PackedMoonwell>, IDisposable
    {
        private readonly PackedMoonwell packed;
        private readonly TestFolders folders;

        public PackageTests(PackedMoonwell packed, ITestOutputHelper output)
        {
            this.packed = packed;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        public static IEnumerable<object[]> PackageIds => MoonwellProjects.LuaPackageData();

        [Fact]
        public void package_has_source()
        {
            using var archive = ZipFile.OpenRead(packed.MoonwellPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell/Core/Runtime.cs", names);
            Assert.Contains("buildTransitive/Moonwell.props", names);
            Assert.Contains("buildTransitive/Moonwell.targets", names);
            Assert.Contains("analyzers/dotnet/cs/Moonwell.Analyzers.dll", names);
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var files = nuspec.Descendants().Where(element => element.Name.LocalName == "files").ToList();
            var runtime = files.Single(file => file.Attribute("include")!.Value.Replace('\\', '/') == "cs/net10.0/Moonwell/Core/Runtime.cs");
            Assert.Equal("None", runtime.Attribute("buildAction")!.Value);
        }

        [Fact]
        public void package_source_has_its_own_version()
        {
            using var archive = ZipFile.OpenRead(packed.MoonwellPackage);
            var entry = archive.Entries.SingleOrDefault(candidate => candidate.FullName == "contentFiles/cs/net10.0/Moonwell/Core/Package.g.cs");
            Assert.NotNull(entry);
            using var reader = new StreamReader(entry!.Open());
            Assert.Contains("public const string Version = \"" + packed.Version + "\";", reader.ReadToEnd());
        }

        [Fact]
        public void every_packable_project_is_a_checked_package_or_named_as_none()
        {
            var unlisted = MoonwellProjects.Packable()
                .Except(MoonwellProjects.LuaPackages(), StringComparer.Ordinal)
                .Except(MoonwellProjects.NotLuaPackages, StringComparer.Ordinal)
                .ToList();
            var stale = MoonwellProjects.NotLuaPackages.Except(MoonwellProjects.Packable(), StringComparer.Ordinal).ToList();

            Assert.True(unlisted.Count == 0, "packed by the release, but on neither MoonwellLuaProjects (Directory.Build.props, whose packages are checked here for their docs) nor MoonwellProjects.NotLuaPackages: " + string.Join(", ", unlisted));
            Assert.True(stale.Count == 0, "named in MoonwellProjects.NotLuaPackages, but not a packable project of Moonwell.slnx: " + string.Join(", ", stale));
        }

        [Theory]
        [MemberData(nameof(PackageIds))]
        public void package_ships_xml_docs_beside_its_library(string id)
        {
            using var archive = ZipFile.OpenRead(Path.Combine(packed.Feed, id + "." + packed.Version + ".nupkg"));
            var docs = archive.Entries.SingleOrDefault(entry => entry.FullName == "lib/net10.0/" + id + ".xml");
            Assert.NotNull(docs);
            using var reader = new StreamReader(docs!.Open());
            var members = XDocument.Parse(reader.ReadToEnd()).Descendants("member").ToList();
            Assert.NotEmpty(members);
            Assert.DoesNotContain(members.Descendants("summary"), summary => summary.Value.Contains("@CSharpLua", StringComparison.Ordinal));
        }

        [Fact]
        public void natives_package_has_source()
        {
            var natives = Path.Combine(packed.Feed, "Moonwell.Natives." + packed.Version + ".nupkg");
            using var archive = ZipFile.OpenRead(natives);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains(names, name => name.StartsWith("contentFiles/cs/net10.0/Moonwell.Natives/Generated/", StringComparison.Ordinal) && name.EndsWith(".cs", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));
        }

        [Fact]
        public void objects_package_has_source_and_depends_on_moonwell()
        {
            using var archive = ZipFile.OpenRead(packed.ObjectsPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Objects/Core/Declared.cs", names);
            Assert.Contains(names, name => name.StartsWith("contentFiles/cs/net10.0/Moonwell.Objects/Generated/Human/", StringComparison.Ordinal) && name.EndsWith(".cs", StringComparison.Ordinal));
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Objects.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Objects.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var files = nuspec.Descendants().Where(element => element.Name.LocalName == "files").ToList();
            var declared = files.Single(file => file.Attribute("include")!.Value.Replace('\\', '/') == "cs/net10.0/Moonwell.Objects/Core/Declared.cs");
            Assert.Equal("None", declared.Attribute("buildAction")!.Value);
            var dependency = Assert.Single(nuspec.Descendants(), element => element.Name.LocalName == "dependency" && element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,dependency.Attribute("version")!.Value);
            Assert.DoesNotContain("Analyzers", dependency.Attribute("exclude")?.Value ?? string.Empty);
        }

        [Fact]
        public void objects_library_embeds_the_source_a_language_server_opens()
        {
            using var archive = ZipFile.OpenRead(packed.ObjectsPackage);
            var entry = archive.Entries.Single(candidate => candidate.FullName.StartsWith("lib/", StringComparison.Ordinal) && candidate.FullName.EndsWith("/Moonwell.Objects.dll", StringComparison.Ordinal));
            using var library = new MemoryStream();
            using (var stream = entry.Open())
            {
                stream.CopyTo(library);
            }

            library.Position = 0;
            using var pe = new PEReader(library);
            var pdb = Assert.Single(pe.ReadDebugDirectory(), candidate => candidate.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);
            using var provider = pe.ReadEmbeddedPortablePdbDebugDirectoryData(pdb);
            var reader = provider.GetMetadataReader();

            // A document's path is only a name (the text is embedded), and a released package must not carry this machine's folders.
            var names = reader.Documents.Select(handle => reader.GetString(reader.GetDocument(handle).Name)).ToList();
            Assert.NotEmpty(names);
            Assert.All(names, name =>
            {
                Assert.StartsWith("/_/", name, StringComparison.Ordinal);
                Assert.DoesNotContain(":", name);
                Assert.DoesNotContain("Users", name);
            });

            // Go to Definition on Paladin opens this file's text from the library: its constructor sets the values.
            var document = reader.Documents
                .Select(handle => (Handle: (EntityHandle)handle, Name: reader.GetString(reader.GetDocument(handle).Name)))
                .Single(candidate => candidate.Name.Replace('\\', '/').EndsWith("/Generated/Human/Units.g.cs", StringComparison.Ordinal));
            var source = EmbeddedSource(reader, document.Handle);
            Assert.NotNull(source);
            Assert.Contains("public Paladin()", source);
            Assert.Contains("AcquisitionRange = 500f;", source);
        }

        // The text a portable PDB embeds for a document, or null when it embeds none (the format: Microsoft's PortablePdb-Metadata.md, "Embedded Source").
        private static string? EmbeddedSource(MetadataReader reader, EntityHandle document)
        {
            var embeddedSource = new Guid("0E8A571B-6926-466E-B4AD-8AB04611F5FE");
            foreach (var handle in reader.GetCustomDebugInformation(document))
            {
                var information = reader.GetCustomDebugInformation(handle);
                if (reader.GetGuid(information.Kind) != embeddedSource)
                {
                    continue;
                }

                var blob = reader.GetBlobBytes(information.Value);
                var uncompressedLength = BitConverter.ToInt32(blob, 0);
                if (uncompressedLength == 0)
                {
                    return System.Text.Encoding.UTF8.GetString(blob, 4, blob.Length - 4);
                }

                using var deflate = new DeflateStream(new MemoryStream(blob, 4, blob.Length - 4), CompressionMode.Decompress);
                using var text = new StreamReader(deflate, System.Text.Encoding.UTF8);
                return text.ReadToEnd();
            }

            return null;
        }

        [Fact]
        public void damage_package_has_source_and_depends_on_moonwell()
        {
            using var archive = ZipFile.OpenRead(packed.DamagePackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Damage/Hit.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Damage.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Damage.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var files = nuspec.Descendants().Where(element => element.Name.LocalName == "files").ToList();
            var hit = files.Single(file => file.Attribute("include")!.Value.Replace('\\', '/') == "cs/net10.0/Moonwell.Damage/Hit.cs");
            Assert.Equal("None", hit.Attribute("buildAction")!.Value);
            var dependency = Assert.Single(nuspec.Descendants(), element => element.Name.LocalName == "dependency" && element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,dependency.Attribute("version")!.Value);
        }

        [Fact]
        public void maths_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.MathsPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Maths/Vector2.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Maths.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Maths.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var dependency = Assert.Single(nuspec.Descendants(), element => element.Name.LocalName == "dependency" && element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,dependency.Attribute("version")!.Value);
        }

        [Fact]
        public void interactions_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.InteractionsPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Interactions/Gizmo.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Interactions.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Interactions.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var dependencies = nuspec.Descendants().Where(element => element.Name.LocalName == "dependency").ToList();
            var moonwell = Assert.Single(dependencies, element => element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,moonwell.Attribute("version")!.Value);
            var maths = Assert.Single(dependencies, element => element.Attribute("id")!.Value == "Moonwell.Maths");
            Assert.Equal(packed.Version,maths.Attribute("version")!.Value);
        }

        [Fact]
        public void terrain_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.TerrainPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Terrain/Terrain.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Terrain.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Terrain.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var dependency = Assert.Single(nuspec.Descendants(), element => element.Name.LocalName == "dependency" && element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,dependency.Attribute("version")!.Value);
        }

        [Fact]
        public void physics_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.PhysicsPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Physics/Missile.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Physics.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Physics.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var dependencies = nuspec.Descendants().Where(element => element.Name.LocalName == "dependency").ToList();
            foreach (var id in new[] { "Moonwell", "Moonwell.Maths", "Moonwell.Terrain", "Moonwell.Interactions" })
            {
                var dependency = Assert.Single(dependencies, element => element.Attribute("id")!.Value == id);
                Assert.Equal(packed.Version,dependency.Attribute("version")!.Value);
            }
        }

        [Fact]
        public void areas_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.AreasPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Areas/Area.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Areas.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Areas.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var dependencies = nuspec.Descendants().Where(element => element.Name.LocalName == "dependency").ToList();
            var moonwell = Assert.Single(dependencies, element => element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,moonwell.Attribute("version")!.Value);
            var maths = Assert.Single(dependencies, element => element.Attribute("id")!.Value == "Moonwell.Maths");
            Assert.Equal(packed.Version,maths.Attribute("version")!.Value);
        }

        [Fact]
        public void frames_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.FramesPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Frames/FramesSystem.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Frames.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));
        }

        [Fact]
        public void json_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.JsonPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Json/JsonNode.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Json.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));
        }

        [Fact]
        public void input_package_carries_its_source()
        {
            using var archive = ZipFile.OpenRead(packed.InputPackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("contentFiles/cs/net10.0/Moonwell.Input/Mouse.cs", names);
            Assert.Contains(names, name => name.StartsWith("lib/", StringComparison.Ordinal) && name.EndsWith("/Moonwell.Input.dll", StringComparison.Ordinal));
            Assert.DoesNotContain(names, name => name.Contains("/obj/") || name.Contains("/bin/"));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.Input.nuspec").Open());
            var nuspec = XDocument.Parse(reader.ReadToEnd());
            var dependencies = nuspec.Descendants().Where(element => element.Name.LocalName == "dependency").ToList();
            var moonwell = Assert.Single(dependencies, element => element.Attribute("id")!.Value == "Moonwell");
            Assert.Equal(packed.Version,moonwell.Attribute("version")!.Value);
            var maths = Assert.Single(dependencies, element => element.Attribute("id")!.Value == "Moonwell.Maths");
            Assert.Equal(packed.Version,maths.Attribute("version")!.Value);
        }

        [Fact]
        public void packaged_sample_builds()
        {
            var copy = PackagedSample(false, false);

            var log = new StringWriter();
            var archive = MapBuild.Run(copy, Packed(), log);

            Assert.True(File.Exists(archive), log.ToString());
            var script = File.ReadAllText(Path.Combine(copy, "build", "Sample", "war3map.lua"));
            Assert.Contains("Moonwell.Runtime", script);
            Assert.Contains("sample: started (development)", script);
        }

        [Fact]
        public void package_carries_the_libraries_build_code_is_written_against()
        {
            using var archive = ZipFile.OpenRead(packed.MoonwellPackage);
            var names = archive.Entries.Select(entry => entry.FullName).Where(name => name.StartsWith("buildtime/", StringComparison.Ordinal)).ToList();

            Assert.Contains("buildtime/Moonwell.BuildTime.dll", names);
            Assert.Contains("buildtime/Moonwell.BuildTime.xml", names);
            Assert.Contains("buildtime/War3Net.Build.Core.dll", names);
            Assert.Contains("buildtime/War3Net.Common.dll", names);
            Assert.All(names, name => Assert.True(name.StartsWith("buildtime/Moonwell.BuildTime.", StringComparison.Ordinal) || name.StartsWith("buildtime/War3Net.", StringComparison.Ordinal), name));
        }

        [Fact]
        public void buildtime_package_carries_its_library_and_needs_only_war3net()
        {
            using var archive = ZipFile.OpenRead(packed.BuildTimePackage);
            var names = archive.Entries.Select(entry => entry.FullName).ToList();
            Assert.Contains("lib/net10.0/Moonwell.BuildTime.dll", names);
            Assert.Contains("lib/net10.0/Moonwell.BuildTime.xml", names);
            Assert.DoesNotContain(names, name => name.StartsWith("analyzers/", StringComparison.Ordinal) || name.StartsWith("buildTransitive/", StringComparison.Ordinal));

            using var reader = new StreamReader(archive.Entries.Single(entry => entry.FullName == "Moonwell.BuildTime.nuspec").Open());
            var dependencies = XDocument.Parse(reader.ReadToEnd()).Descendants().Where(element => element.Name.LocalName == "dependency").Select(element => element.Attribute("id")!.Value).ToList();
            Assert.Equal(new[] { "Moonwell.War3Net.Build.Core" }, dependencies);
        }

        // The fixture packs a prerelease version, where NuGet allows a prerelease dependency; a release is stable, and there
        // NU5104 stops any package that depends on a prerelease (the War3Net fork) without saying so in its project. 0.22.0's
        // publish failed that way, so this packs the solution as the publish workflow does, at the release's own version.
        [Fact]
        public void the_solution_packs_as_a_stable_release_into_as_many_packages_as_the_publish_workflow_expects()
        {
            var repository = Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", "..", ".."));
            var props = File.ReadAllText(Path.Combine(repository, "Directory.Build.props"));
            var version = Regex.Match(props, "<Version>([^<-]+)").Groups[1].Value;
            var workflow = File.ReadAllText(Path.Combine(repository, ".github", "workflows", "release.yml"));

            // The workflow counts the packable projects of the solution itself (their IsPackable, as dotnet pack decides) and
            // expects as many packages: no number is written in it, so this works the same count out and checks the workflow still does.
            Assert.DoesNotMatch(@"\$packages\.Count -ne \d", workflow);
            Assert.Contains("$packages.Count -ne $expected", workflow, StringComparison.Ordinal);
            Assert.Contains("-getProperty:IsPackable", workflow, StringComparison.Ordinal);
            var projects = XDocument.Load(Path.Combine(repository, "Moonwell.slnx")).Descendants("Project").Select(project => (string)project.Attribute("Path")!).Where(path => path.EndsWith(".csproj", StringComparison.Ordinal)).ToList();
            var expected = projects.Count(project => PackedMoonwell.DotnetOutput(repository, "msbuild", project, "-getProperty:IsPackable", "-p:Configuration=Release", "-nologo").Trim() == "true");
            var feed = folders.TemporaryFolderOutsideRepository();

            PackedMoonwell.Dotnet(repository, "pack", "Moonwell.slnx", "-c", "Release", "-o", feed, "-p:Version=" + version, "--disable-build-servers");

            var packages = Directory.GetFiles(feed, "*.nupkg").Select(Path.GetFileName).ToList();
            Assert.Equal(expected, packages.Count);
            Assert.Contains("Moonwell.BuildTime." + version + ".nupkg", packages);
        }

        [Fact]
        public void a_test_project_in_the_maps_tests_folder_runs_a_build_step_from_the_buildtime_package()
        {
            var copy = PackagedSample(false, false);
            Directory.CreateDirectory(Path.Combine(copy, "buildtime"));
            File.WriteAllText(Path.Combine(copy, "buildtime", "Ground.cs"), """
                using System.Linq;
                using Moonwell.BuildTime;

                namespace Sample.BuildTime
                {
                    public sealed class Ground : BuildStep
                    {
                        public override void Run()
                        {
                            var walkable = Map.Cells.Count(cell => cell.CanWalk);
                            Warn("walkable " + walkable);
                            Give("Ground", new { Walkable = walkable });
                        }
                    }
                }
                """);

            // The map's project leaves tests\ out, as the template's does.
            var project = Path.Combine(copy, "Sample.csproj");
            File.WriteAllText(project, File.ReadAllText(project).Replace("<Compile Remove=\"build/**\" />", "<Compile Remove=\"build/**\" />\n    <Compile Remove=\"tests/**\" />", StringComparison.Ordinal));
            Assert.Contains("tests/**", File.ReadAllText(project));

            // A program, not xunit, so that the test restores from the test feed alone; it runs the step as a test would.
            var tests = Path.Combine(copy, "tests", "BuildTime");
            Directory.CreateDirectory(tests);
            File.WriteAllText(Path.Combine(tests, "BuildTime.Tests.csproj"), $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net10.0</TargetFramework>
                    <Nullable>enable</Nullable>
                    <ImplicitUsings>disable</ImplicitUsings>
                    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                  </PropertyGroup>
                  <ItemGroup>
                    <Compile Include="..\..\buildtime\**\*.cs" LinkBase="buildtime" />
                  </ItemGroup>
                  <ItemGroup>
                    <PackageReference Include="Moonwell.BuildTime" Version="{packed.Version}" />
                  </ItemGroup>
                </Project>
                """);
            File.WriteAllText(Path.Combine(tests, "Program.cs"), """
                using System.IO;
                using Moonwell.BuildTime;

                var result = BuildSteps.Run<Sample.BuildTime.Ground>(Path.Combine("..", "..", "map"));
                File.WriteAllText("result.txt", result.Failed + "|" + string.Join(",", result.Warnings) + "|" + result.GivenJson["Ground"].Replace("\r", "").Replace("\n", "").Replace(" ", ""));
                """);

            PackedMoonwell.Dotnet(tests, "run", "--disable-build-servers");

            var line = File.ReadAllText(Path.Combine(tests, "result.txt"));
            Assert.Matches(@"^False\|walkable \d+\|\{""Walkable"":\d+\}$", line);

            // The map still builds, with no test code in it.
            var log = new StringWriter();
            var archive = MapBuild.Run(copy, Packed(), log);
            Assert.True(File.Exists(archive), log.ToString());
            Assert.DoesNotContain("BuildSteps", File.ReadAllText(Path.Combine(copy, "build", "Sample", "war3map.lua")));
        }

        [Fact]
        public void packaged_map_with_build_code_builds_and_an_editors_build_knows_its_types()
        {
            var copy = PackagedSample(false, false);
            Directory.CreateDirectory(Path.Combine(copy, "buildtime"));
            File.WriteAllText(Path.Combine(copy, "buildtime", "Ground.cs"), """
                using System.Linq;
                using Moonwell.BuildTime;
                using War3Net.Build.Environment;

                namespace Sample.BuildTime
                {
                    public sealed class Ground : BuildStep
                    {
                        public const int Limit = 5;

                        public override void Run()
                        {
                            MapPathingMap pathing = Map.PathingMap;
                            Give("Ground", new { WalkableCells = Map.Cells.Count(cell => cell.CanWalk), Columns = (int)pathing.Width });
                        }
                    }
                }
                """);
            File.WriteAllText(Path.Combine(copy, "Ground.cs"), "namespace Sample\n{\n    public static class GroundRead\n    {\n        public static int Walkable() => Moonwell.Data.Ground.WalkableCells;\n    }\n}\n");

            // The tool's build: the build code runs, the game reads its result, and no build code is in the game.
            var log = new StringWriter();
            var archive = MapBuild.Run(copy, Packed(), log);
            Assert.True(File.Exists(archive), log.ToString());
            var script = File.ReadAllText(Path.Combine(copy, "build", "Sample", "war3map.lua"));
            Assert.Contains("WalkableCells", script);
            Assert.DoesNotContain("PathingMap", script);
            Assert.DoesNotContain(Directory.GetFiles(Path.Combine(copy, "bin"), "*.dll", SearchOption.AllDirectories), path => Path.GetFileName(path).StartsWith("War3Net", StringComparison.Ordinal) || Path.GetFileName(path) == "Moonwell.BuildTime.dll");

            // An editor's build, a plain dotnet build: the folder is in the project and compiles against the package's libraries.
            PackedMoonwell.Dotnet(copy, "build", "-nologo", "--disable-build-servers");

            // There the rule marks game code that names build code, which the tool's own compile stops on too.
            File.WriteAllText(Path.Combine(copy, "Crossing.cs"), "namespace Sample\n{\n    public static class Crossing\n    {\n        public static int Limit() => Sample.BuildTime.Ground.Limit;\n    }\n}\n");
            var editor = Assert.Throws<InvalidOperationException>(() => PackedMoonwell.Dotnet(copy, "build", "-nologo", "--disable-build-servers"));
            Assert.Contains("Crossing.cs(5,55): error MW0058: 'Ground' is build code, which never reaches the game", editor.Message);

            var tool = new StringWriter();
            Assert.Throws<BuildException>(() => MapBuild.Run(copy, Packed(), tool));
            Assert.Matches(@"Crossing\.cs\(5,\d+\): error CS\d+", tool.ToString());
        }

        [Fact]
        public void packaged_sample_runs_the_analyzer()
        {
            var copy = PackagedSample(false, false);
            File.WriteAllText(
                Path.Combine(copy, "Desync.cs"),
                "namespace Sample\n{\n    public static class Desync\n    {\n        public static object Local() => Moonwell.Natives.GetLocalPlayer();\n    }\n}\n");

            var log = new StringWriter();
            Assert.Throws<BuildException>(() => MapBuild.Run(copy, Packed(), log));

            Assert.Contains("Desync.cs(5,41): error MW0002", log.ToString());
        }

        [Fact]
        public void packaged_objects_build()
        {
            var copy = PackagedSample(false, true);

            var log = new StringWriter();
            var archive = MapBuild.Run(copy, Packed(), log);

            Assert.True(File.Exists(archive), log.ToString());
            var script = File.ReadAllText(Path.Combine(copy, "build", "Sample", "war3map.lua"));
            Assert.Contains("namespace.class(\"Paladin\"", script);
            Assert.Contains("[\"Sample.Arthas\"]", script);
            Assert.DoesNotContain("Archmage", script);
        }

        [Fact]
        public void second_build_without_own_remove()
        {
            var copy = PackagedSample(true, true);

            var first = new StringWriter();
            MapBuild.Run(copy, Packed(), first);
            Assert.True(File.Exists(Path.Combine(copy, "build", "generated", "MapMain.g.cs")), first.ToString());

            var second = new StringWriter();
            var archive = MapBuild.Run(copy, Packed(), second);

            Assert.True(File.Exists(archive), second.ToString());
        }

        [Fact]
        public void template_map_has_the_game_data_the_build_writes()
        {
            var info = Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "template", "MoonwellMap", "map.w3x", "war3map.w3i");
            using var reader = new BinaryReader(File.OpenRead(info));

            var data = reader.ReadMapInfo();

            Assert.Equal(GameDataSet.Default, data.GameDataSet);
            Assert.Equal(GameDataVersion.ForsakenKingdom, data.GameDataVersion);
            Assert.Equal(PlayerRaceHud.Selectable, data.RaceHud);
        }

        [Fact]
        public void template_map_builds()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            Assert.True(File.Exists(Path.Combine(map, ".editorconfig")));
            WriteFeedConfig(map);

            // The map's own code is the template's, so a failure shows the build's output.
            var log = new StringWriter();
            string archive;
            try
            {
                archive = MapBuild.Run(map, Packed(), log);
            }
            catch (BuildException failure)
            {
                throw new Xunit.Sdk.XunitException(failure.Message + "\n" + log);
            }

            Assert.Equal(Path.Combine(map, "build", "Keep.w3x"), archive);
            Assert.True(File.Exists(archive), log.ToString());
            // With no game install (as on GitHub) the build notes that it cannot check the paths against the game's files.
            var output = Moonwell.GameData.GameInstall.Find() == null
                ? string.Join("\n", log.ToString().Split('\n').Where(line => !line.Contains("note: the game's files cannot be read")))
                : log.ToString();
            Assert.DoesNotContain("note:", output);
            Assert.DoesNotContain("warning:", output);
            Assert.Contains("Name = \"Keep\";", File.ReadAllText(Path.Combine(map, "Map.cs")));
            var script = File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua"));
            Assert.Contains("[\"Keep.Heroes.Champion\"]", script);

            // The Champion is a Paladin whose MaxLife = MaxLife + 200 starts him at 850: his base field is that less his 22 strength's 550.
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "build", "Keep", "war3map.w3u")), System.Text.Encoding.UTF8);
            var champion = Assert.Single(reader.ReadUnitObjectData().NewUnits);
            Assert.Equal(300, Assert.Single(champion.Modifications, one => one.Id == BitConverter.ToInt32(System.Text.Encoding.ASCII.GetBytes("uhpm"), 0)).Value);
        }

        [Fact]
        public void type_values_are_written_only_when_the_map_reads_default()
        {
            // The template's code never reads Default: its release script has no table by type id (the runtime's own Lua names it).
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(map);

            MapBuild.Run(map, Packed(release: true), new StringWriter());

            var script = File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua"));
            Assert.Contains("MoonwellObjectValues = {", script);
            Assert.DoesNotContain("MoonwellTypeValues = {", script);
        }

        [Fact]
        public void template_map_calls_core_extensions_on_strings_and_numbers()
        {
            // CSharp.lua compiles a package's source: with its library referenced too, an extension on a type of another
            // assembly is found twice and is ambiguous (CS0121); one on Moonwell's own types is not, as the library's takes the library's types.
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(map);
            File.WriteAllText(
                Path.Combine(map, "Extensions.cs"),
                "using System.Collections.Generic;\nusing Moonwell;\n\nnamespace Keep\n{\n    public static class Extensions\n    {\n        public static string All()\n        {\n"
                + "            var numbers = new List<int>();\n            numbers.Add(1, 2, 3);\n"
                + "            return \"a\".Colored(Color.Red) + \"b\".Rainbow() + \"c\".Rainbow(0.5f) + \"d\".Gradient(Color.Red, Color.Blue) + \"e\".Alternate(Color.Red, Color.White)\n"
                + "                + \"f\".Sweep(Color.White, Color.Red, 0f) + \"g\".Confetti() + \"h\".Highlight(\"h\", Color.Red) + numbers.Count;\n"
                + "        }\n    }\n}\n");

            var log = new StringWriter();
            try
            {
                MapBuild.Run(map, Packed(), log);
            }
            catch (BuildException failure)
            {
                throw new Xunit.Sdk.XunitException(failure.Message + "\n" + log);
            }

            var script = File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua"));
            Assert.Contains("Rainbow", script);
            Assert.Contains("Highlight", script);
        }

        [Fact]
        public void template_map_reads_its_data_files()
        {
            // The package's Moonwell.targets has dotnet build compile Data, which the build writes from data\ before the compile.
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(map);
            Directory.CreateDirectory(Path.Combine(map, "data"));
            File.WriteAllText(Path.Combine(map, "data", "waves.csv"), "Wave,Count\n1,10\n");
            File.WriteAllText(
                Path.Combine(map, "Spawns.cs"),
                "namespace Keep\n{\n    public static class Spawns\n    {\n        public static int First() { return Moonwell.Data.Waves.All[0].Count; }\n    }\n}\n");

            MapBuild.Run(map, Packed(), new StringWriter());

            Assert.Contains("Waves", File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua")));
        }

        [Fact]
        public void template_map_calls_no_native()
        {
            var template = Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "template", "MoonwellMap");
            var calls = Directory.GetFiles(template, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"Natives\.\w+").Select(match => match.Value))
                .ToList();

            // Smite reads the target's name as Unit.Name inside Local.For; the template calls no native at all.
            Assert.Empty(calls);
        }

        [Fact]
        public void template_map_shows_adding_the_damage_package_and_builds_with_it()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(map);

            // The guide's one line: take the comment off the project's Moonwell.Damage line.
            var csproj = Path.Combine(map, "Keep.csproj");
            var text = File.ReadAllText(csproj);
            var uncommented = Regex.Replace(text, @"<!--\s*(<PackageReference Include=""Moonwell\.Damage"" [^>]*/>)\s*-->", "$1");
            Assert.NotEqual(text, uncommented);
            Assert.Contains("<PackageReference Include=\"Moonwell.Damage\" Version=\"" + packed.Version + "\" />", uncommented);
            File.WriteAllText(csproj, uncommented);

            // The build starts the package once the map's code uses one of its types, as the guide's Shield does.
            File.WriteAllText(
                Path.Combine(map, "Shield.cs"),
                "namespace Keep\n{\n    public sealed class Shield : Moonwell.Buff, Moonwell.IDamageTarget\n    {\n        public void OnTaken(Moonwell.Hit hit) { hit.Amount *= 0.5f; }\n    }\n}\n");

            var log = new StringWriter();
            string archive;
            try
            {
                archive = MapBuild.Run(map, Packed(), log);
            }
            catch (BuildException failure)
            {
                throw new Xunit.Sdk.XunitException(failure.Message + "\n" + log);
            }

            Assert.True(File.Exists(archive), log.ToString());
            var script = File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua"));
            Assert.Contains("DamageSystem.Install()", script);
        }

        // Each package is its own assembly here, as it is in a map, and most of them use core's internals.
        [Fact]
        public void template_map_builds_with_every_package()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(map);

            var csproj = Path.Combine(map, "Keep.csproj");
            var text = File.ReadAllText(csproj);
            var uncommented = Regex.Replace(text, @"<!--\s*(<PackageReference Include=""Moonwell(\.[A-Za-z]+)+"" [^>]*/>)\s*-->", "$1");
            Assert.DoesNotContain("<!-- <PackageReference", uncommented);
            File.WriteAllText(csproj, uncommented);

            File.WriteAllText(
                Path.Combine(map, "Every.cs"),
                """
                using Moonwell;

                namespace Keep
                {
                    public sealed class Shield : Buff, IDamageTarget
                    {
                        public void OnTaken(Hit hit) { hit.Amount *= 0.5f; }
                    }

                    public sealed class Shop : Area
                    {
                        public Shop() { Shape = AreaShape.Rect(Bounds.FromCorners(Vector2.Zero, Vector2.One)); }
                    }

                    public sealed class Well : Gizmo
                    {
                    }

                    public sealed class Bolt : Missile
                    {
                    }

                    public sealed class Aim : PlayerComponent, IMouseWatch
                    {
                        public override void OnGameStart() { Player.Print("" + Terrain.Height(0f, 0f)); }
                    }
                }

                """);

            var log = new StringWriter();
            string archive;
            try
            {
                archive = MapBuild.Run(map, Packed(), log);
            }
            catch (BuildException failure)
            {
                throw new Xunit.Sdk.XunitException(failure.Message + "\n" + log);
            }

            Assert.True(File.Exists(archive), log.ToString());
            var script = File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua"));
            Assert.Contains("DamageSystem.Install()", script);
            Assert.Contains("Terrain.Install(", script);
            Assert.Contains("AreaSystem.Install(", script);
            Assert.Contains("InputSystem.Install(", script);
            Assert.Contains("Physics.Install", script);
        }

        [Fact]
        public void a_package_only_a_library_project_references_is_installed()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(parent);

            var library = Path.Combine(parent, "KeepCode");
            Directory.CreateDirectory(library);
            File.WriteAllText(
                Path.Combine(library, "KeepCode.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n  </PropertyGroup>\n  <ItemGroup>\n"
                + $"    <PackageReference Include=\"Moonwell.Damage\" Version=\"{packed.Version}\" />\n"
                + "  </ItemGroup>\n</Project>\n");
            File.WriteAllText(
                Path.Combine(library, "Shield.cs"),
                "namespace KeepCode\n{\n    public sealed class Shield : Moonwell.Buff, Moonwell.IDamageTarget\n    {\n        public void OnTaken(Moonwell.Hit hit) { hit.Amount *= 0.5f; }\n    }\n}\n");

            var csproj = Path.Combine(map, "Keep.csproj");
            File.WriteAllText(csproj, File.ReadAllText(csproj).Replace("</Project>", "  <ItemGroup>\n    <ProjectReference Include=\"..\\KeepCode\\KeepCode.csproj\" />\n  </ItemGroup>\n\n</Project>", StringComparison.Ordinal));
            File.WriteAllText(
                Path.Combine(map, "Uses.cs"),
                "namespace Keep\n{\n    public static class Uses\n    {\n        public static Moonwell.Buff Shield() { return new KeepCode.Shield(); }\n    }\n}\n");

            var log = new StringWriter();
            string archive;
            try
            {
                archive = MapBuild.Run(map, Packed(), log);
            }
            catch (BuildException failure)
            {
                throw new Xunit.Sdk.XunitException(failure.Message + "\n" + log);
            }

            Assert.True(File.Exists(archive), log.ToString());
            Assert.Contains("DamageSystem.Install()", File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua")));
        }

        [Fact]
        public void template_map_release_carries_no_damage_package()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var map = packed.TemplateMap(parent);
            WriteFeedConfig(map);

            var log = new StringWriter();
            MapBuild.Run(map, Packed(release: true), log);

            var script = File.ReadAllText(Path.Combine(map, "build", "Keep", "war3map.lua"));
            Assert.DoesNotContain("DamageSystem", script);
        }

        [Fact]
        public void package_without_source_is_reported()
        {
            var copy = folders.TemporaryCopyOfSample();
            WriteAssets(copy, "Moonwell/0.0.0-missing", "package");

            var error = Assert.Throws<BuildException>(() => PackageSources.Check(MapProject.Find(copy), "0.0.0-missing"));

            var packages = CSharpLua.PackageHelper.GetGlobalPackagesPath();
            Assert.Equal($"Moonwell 0.0.0-missing has no source in {packages}, where CSharp.lua reads packages from", error.Message);
        }

        [Fact]
        public void package_of_another_version_than_the_tool_is_reported()
        {
            // The tool reflects on Moonwell.Objects' internals and writes calls into the packages, so another version fails in ways that say nothing.
            var copy = folders.TemporaryCopyOfSample();
            WriteAssets(copy, "Moonwell.Objects/0.2.5", "package");

            var error = Assert.Throws<BuildException>(() => PackageSources.Check(MapProject.Find(copy), "0.3.0-preview.1"));

            Assert.Equal(
                "the map's Moonwell.Objects is 0.2.5 and this moonwell is 0.3.0-preview.1, and they must be one version: run "
                + "dotnet tool update -g Moonwell.Cli --version 0.2.5, or set the map's Moonwell PackageReference versions to 0.3.0-preview.1",
                error.Message);
        }

        [Fact]
        public void the_tools_version_has_no_source_revision()
        {
            var props = File.ReadAllText(Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "Directory.Build.props"));
            var version = Regex.Match(props, "<Version>([^<]+)</Version>").Groups[1].Value;

            Assert.Equal(version, PackageSources.ToolVersion);
        }

        [Fact]
        public void other_packages_and_project_references_pass()
        {
            var copy = folders.TemporaryCopyOfSample();
            WriteAssets(copy, "Moonwell/0.0.0-missing", "project");

            PackageSources.Check(MapProject.Find(copy), PackageSources.ToolVersion);

            WriteAssets(copy, "War3Net.Build/0.0.0-missing", "package");

            PackageSources.Check(MapProject.Find(copy), PackageSources.ToolVersion);
        }

        // A build of the packed packages, whose version is the tests' own, not the tool's.
        private BuildOptions Packed(bool release = false)
        {
            return new BuildOptions { Release = release, PackageVersion = packed.Version };
        }

        private string PackagedSample(bool withoutOwnRemove, bool withObjects)
        {
            var copy = folders.TemporaryCopyOfSampleOutsideRepository();
            var project = Path.Combine(copy, "Sample.csproj");
            var text = File.ReadAllText(project);
            var references = Regex.Replace(text, @"<ProjectReference [^>]*Moonwell\.Objects\.csproj"" />", withObjects ? $"<PackageReference Include=\"Moonwell.Objects\" Version=\"{packed.Version}\" />" : "<!-- no objects -->");
            var replaced = Regex.Replace(references, @"<ProjectReference [^>]*Moonwell\.csproj"" />", $"<PackageReference Include=\"Moonwell\" Version=\"{packed.Version}\" />");
            Assert.NotEqual(text, replaced);
            if (!withObjects)
            {
                File.Delete(Path.Combine(copy, "Objects.cs"));
            }

            if (withoutOwnRemove)
            {
                var removed = Regex.Replace(replaced, @"[ \t]*<Compile Remove=""build/\*\*"" />\r?\n", string.Empty);
                Assert.NotEqual(replaced, removed);
                replaced = removed;
            }

            File.WriteAllText(project, replaced);
            WriteFeedConfig(copy);
            return copy;
        }

        // Restores the folder's project from the test feed only.
        private void WriteFeedConfig(string folder)
        {
            File.WriteAllText(
                Path.Combine(folder, "nuget.config"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
                + "<configuration>\n"
                + "  <packageSources>\n"
                + "    <clear />\n"
                + $"    <add key=\"moonwell-test\" value=\"{packed.Feed}\" />\n"
                + "  </packageSources>\n"
                + "</configuration>\n");
        }

        private static void WriteAssets(string folder, string library, string type)
        {
            var obj = Path.Combine(folder, "obj");
            Directory.CreateDirectory(obj);
            File.WriteAllText(
                Path.Combine(obj, "project.assets.json"),
                "{ \"version\": 3, \"libraries\": { \"" + library + "\": { \"type\": \"" + type + "\" } } }");
        }
    }
}
