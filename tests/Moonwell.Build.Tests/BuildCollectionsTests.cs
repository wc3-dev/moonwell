using System.Reflection;
using System.Text.RegularExpressions;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// Every test class that builds a fixture is in one of the Builds collections (SampleBuilds.cs), so it runs after the run's
    /// own build of Moonwell's projects and beside no class that is not: a class left out would run in a collection of its own,
    /// side by side with every other, and one named for a collection nobody defines would too.
    /// </summary>
    public sealed class BuildCollectionsTests
    {
        // What builds a fixture: the build itself, the command's build, run or watch, or a fixture of builds made for the run.
        private static readonly Regex Builds = new Regex(
            @"\bMapBuild\.Run\(|\bDotnetBuild\.Run\(|\bCli\.Run\(new\[\] \{ ""(?:build|run|watch)""|\b(?:SampleBuilds|FixtureBuilds|PackedMoonwell)\b");

        // A class declared in a namespace, as the project's files have them, not one nested in another.
        private static readonly Regex TopLevelClass = new Regex(@"(?m)^    (?:public|internal)\b[^\r\n]*\bclass\s+(\w+)");

        private static readonly Type[] TestClasses = typeof(BuildCollectionsTests).Assembly.GetTypes()
            .Where(type => type != typeof(BuildCollectionsTests) && type.GetMethods().Any(method => method.GetCustomAttributes<FactAttribute>().Any()))
            .ToArray();

        private static readonly HashSet<string> Defined = typeof(BuildCollectionsTests).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributesData())
            .Where(attribute => attribute.AttributeType == typeof(CollectionDefinitionAttribute))
            .Select(attribute => (string)attribute.ConstructorArguments[0].Value!)
            .ToHashSet(StringComparer.Ordinal);

        [Fact]
        public void every_class_that_builds_a_fixture_is_in_a_builds_collection()
        {
            // Each class declared in a file of the project, with its text up to the next one there: its nested classes are in it.
            // This file is left out: it names what builds.
            var declared = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in Directory.GetFiles(TestFolders.Fixture(".."), "*.cs", SearchOption.TopDirectoryOnly).Where(path => Path.GetFileName(path) != nameof(BuildCollectionsTests) + ".cs"))
            {
                var text = File.ReadAllText(path);
                var starts = TopLevelClass.Matches(text);
                for (var at = 0; at < starts.Count; at++)
                {
                    var end = at + 1 < starts.Count ? starts[at + 1].Index : text.Length;
                    declared[starts[at].Groups[1].Value] = text.Substring(starts[at].Index, end - starts[at].Index);
                }
            }

            Assert.All(TestClasses, type => Assert.True(declared.ContainsKey(type.Name), type.Name + " is declared in no file of the project's folder"));
            var building = TestClasses.Where(type => Builds.IsMatch(declared[type.Name]) || FixtureTypes(type).Any(fixture => declared.TryGetValue(fixture, out var text) && Builds.IsMatch(text))).ToList();
            Assert.Contains(typeof(RawSetLuaTests), building);
            Assert.Contains(typeof(CliTests), building);
            Assert.Contains(typeof(LocalGuardTests), building);

            var outside = building.Where(type => !Defined.Contains(CollectionOf(type) ?? string.Empty)).Select(type => type.Name).ToList();
            Assert.True(outside.Count == 0, "builds a fixture outside the Builds collections: " + string.Join(", ", outside));
            Assert.All(building, type => Assert.StartsWith("Builds ", CollectionOf(type)));
        }

        [Fact]
        public void every_collection_a_class_names_is_defined()
        {
            var undefined = TestClasses.Where(type => CollectionOf(type) is { } name && !Defined.Contains(name)).Select(type => type.Name + ": " + CollectionOf(type)).ToList();

            Assert.True(undefined.Count == 0, "in a collection nobody defines: " + string.Join(", ", undefined));
        }

        // The top-level classes of a class's fixtures and of their base classes: a class that takes a fixture another file builds builds with it.
        private static IEnumerable<string> FixtureTypes(Type type)
        {
            foreach (var fixture in type.GetInterfaces().Where(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IClassFixture<>)).Select(face => face.GetGenericArguments()[0]))
            {
                for (Type? at = fixture; at is not null && at != typeof(object); at = at.BaseType)
                {
                    yield return (at.DeclaringType ?? at).Name;
                }
            }
        }

        private static string? CollectionOf(Type type)
        {
            return type.GetCustomAttributesData()
                .Where(attribute => attribute.AttributeType == typeof(CollectionAttribute))
                .Select(attribute => (string?)attribute.ConstructorArguments[0].Value)
                .SingleOrDefault();
        }
    }
}
