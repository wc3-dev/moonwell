using Moonwell.Analyzers.Tests;
using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// <c>moonwell migrate objects</c> as a user runs it: on a map project as 0.42.0's template wrote it (its object classes as
    /// <see cref="MigrationSources"/> keeps them), a dry run lists the changes and writes nothing, <c>--write</c> writes them, a second
    /// run has nothing to change, and the built map's object files and values are the bytes the template builds today.
    /// </summary>
    [Collection("Builds 2")]
    [Trait("Loads", "BuiltMap")]
    public sealed class ObjectMigrationBuildTests
    {
        [Fact]
        public void a_map_project_of_0_42_0_is_migrated_and_builds_the_template_s_object_files()
        {
            var template = Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "template", "MoonwellMap"));
            var folder = Path.Combine(TestFolders.Fixture("."), "Temp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                foreach (var file in Directory.GetFiles(template, "*", SearchOption.AllDirectories).Where(file => !file.Contains(".template.config", StringComparison.Ordinal)))
                {
                    var target = Path.Combine(folder, Path.GetRelativePath(template, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target);
                }

                // The project references this tree as the fixtures do; the package version the template prints is no object's.
                File.WriteAllText(Path.Combine(folder, "MoonwellMap.csproj"), """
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

                // The sources as 0.42.0's template had them.
                var old = MigrationSources.Projects.Single(project => project.Name == "Template").Files;
                foreach (var (path, text) in old)
                {
                    File.WriteAllText(Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar)), text.Replace("Package.Version", "\"0.0.0\"", StringComparison.Ordinal));
                }

                var before = old.ToDictionary(file => file.Path, file => File.ReadAllText(Path.Combine(folder, file.Path.Replace('/', Path.DirectorySeparatorChar))));

                var dry = Run("migrate", "objects", folder);
                Assert.Equal(1, dry.ExitCode);
                Assert.Contains("Default.MaxLife", dry.Output);
                Assert.Contains("Champion.cs", dry.Output);
                foreach (var file in before)
                {
                    Assert.Equal(file.Value, File.ReadAllText(Path.Combine(folder, file.Key.Replace('/', Path.DirectorySeparatorChar))));
                }

                var write = Run("migrate", "objects", folder, "--write");
                Assert.True(write.ExitCode == 0, write.Output);
                Assert.Contains("Default.MaxLife", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));

                var again = Run("migrate", "objects", folder, "--write");
                Assert.True(again.ExitCode == 0, again.Output);
                Assert.Contains("need no change", again.Output);
                var dryAgain = Run("migrate", "objects", folder);
                Assert.True(dryAgain.ExitCode == 0, dryAgain.Output);

                var build = Run("build", folder);
                Assert.True(build.ExitCode == 0, build.Output);
                ObjectBytesTests.AssertPinned("Template", folder);
            }
            finally
            {
                TestFolders.Delete(folder);
            }
        }

        private static (int ExitCode, string Output) Run(params string[] arguments)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(arguments, output, error, (_, _) => throw new InvalidOperationException("nothing is started"));
            return (exitCode, output.ToString() + error);
        }
    }
}
