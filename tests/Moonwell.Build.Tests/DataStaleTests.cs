using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>What a plain dotnet build says of a Data.g.cs that is not there or is older than the files in data\, as the package's Moonwell.targets has it.</summary>
    [Collection("Builds 1")]
    public sealed class DataStaleTests : IDisposable
    {
        private readonly TestFolders folders;

        public DataStaleTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_build_with_data_files_and_no_data_classes_says_so_in_one_line()
        {
            var folder = Project(withData: true);
            File.WriteAllText(Path.Combine(folder, "Reader.cs"), "public static class Reader { public static int One() => Moonwell.Data.Waves.All.Length; }\n");

            var failure = Assert.Throws<InvalidOperationException>(() => Build(folder));

            Assert.Contains("build/generated/Data.g.cs, the classes of the files in data/, is not there: run moonwell build once", failure.Message);
            Assert.DoesNotContain("CS0234", failure.Message);
            Assert.DoesNotContain("CS0246", failure.Message);
        }

        [Fact]
        public void a_build_with_data_classes_older_than_a_data_file_says_so()
        {
            var folder = Project(withData: true);
            var data = Path.Combine(folder, "build", "generated", "Data.g.cs");
            Directory.CreateDirectory(Path.GetDirectoryName(data)!);
            File.WriteAllText(data, "namespace Moonwell { public static class Data { } }\n");
            File.SetLastWriteTimeUtc(data, DateTime.UtcNow.AddMinutes(-5));

            var failure = Assert.Throws<InvalidOperationException>(() => Build(folder));

            Assert.Contains("Data.g.cs is older than a file in data/", failure.Message);
        }

        [Fact]
        public void a_build_goes_on_with_data_classes_newer_than_the_files_or_with_no_data_files_or_for_the_tool()
        {
            var folder = Project(withData: true);
            var data = Path.Combine(folder, "build", "generated", "Data.g.cs");
            Directory.CreateDirectory(Path.GetDirectoryName(data)!);
            File.WriteAllText(data, "namespace Moonwell { public static class Data { } }\n");
            File.SetLastWriteTimeUtc(Path.Combine(folder, "data", "waves.csv"), DateTime.UtcNow.AddMinutes(-5));
            Build(folder);

            // The tool's own compile, which wrote the file just before, is not asked.
            File.SetLastWriteTimeUtc(data, DateTime.UtcNow.AddMinutes(-10));
            Build(folder, "-p:MoonwellGameOnly=true");

            File.Delete(data);
            File.Delete(Path.Combine(folder, "data", "waves.csv"));
            Build(folder);
        }

        [Fact]
        public void an_editors_design_time_build_is_not_stopped_by_missing_data_classes()
        {
            var folder = Project(withData: true);
            var design = new[] { "-p:DesignTimeBuild=true", "-p:SkipCompilerExecution=true", "-p:ProvideCommandLineArgs=true", "-t:CoreCompile" };

            Build(folder, design);
            Build(folder, "-p:BuildingInsideVisualStudio=true", "-p:BuildingProject=false", "-t:CoreCompile", "-p:SkipCompilerExecution=true");

            // The same build without them is stopped.
            var failure = Assert.Throws<InvalidOperationException>(() => Build(folder, "-t:CoreCompile"));
            Assert.Contains("Data.g.cs, the classes of the files in data/, is not there", failure.Message);
        }

        // A project that takes the package's targets as a map's does, with nothing else of Moonwell's.
        private string Project(bool withData)
        {
            var folder = folders.TemporaryFolderOutsideRepository();
            var targets = Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "src", "Moonwell", "buildTransitive", "Moonwell.targets"));
            File.WriteAllText(
                Path.Combine(folder, "Plain.csproj"),
                $"<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n    <OutputType>Library</OutputType>\n  </PropertyGroup>\n  <Import Project=\"{targets}\" />\n</Project>\n");
            if (withData)
            {
                Directory.CreateDirectory(Path.Combine(folder, "data"));
                File.WriteAllText(Path.Combine(folder, "data", "waves.csv"), "Wave,Count\n1,10\n");
            }

            return folder;
        }

        private static void Build(string folder, params string[] more)
        {
            PackedMoonwell.Dotnet(folder, new[] { "build", "-nologo", "--disable-build-servers", "-m:4", "-low:true", "-nodeReuse:false", "-p:UseSharedCompilation=false" }.Concat(more).ToArray());
        }
    }
}
