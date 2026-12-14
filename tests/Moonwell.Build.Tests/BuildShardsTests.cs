using System.Reflection;
using System.Text.RegularExpressions;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The workflow runs this project as several jobs, each told a slice of the test classes (<see cref="Shard"/>). A class that
    /// ran in no slice, or in two, would go unseen or run twice with nobody told: these check that the slices the workflow runs
    /// are every slice of one split, and that the split gives each test case to exactly one.
    /// </summary>
    public sealed class BuildShardsTests
    {
        private readonly ITestOutputHelper output;

        public BuildShardsTests(ITestOutputHelper output)
        {
            this.output = output;
        }

        // What the workflow tells a job of the Build tests: shard: 3/6.
        private static readonly Regex InWorkflow = new Regex(@"(?m)^\s+shard:\s*(\d+)/(\d+)\s*$");

        [Fact]
        public void the_workflow_runs_every_slice_of_one_split_once()
        {
            var workflow = File.ReadAllText(Path.Combine(Repository(), ".github", "workflows", "tests.yml"));
            var slices = InWorkflow.Matches(workflow).Select(match => (Number: int.Parse(match.Groups[1].Value), Count: int.Parse(match.Groups[2].Value))).ToList();

            Assert.NotEmpty(slices);
            var count = slices[0].Count;
            Assert.All(slices, slice => Assert.Equal(count, slice.Count));
            Assert.Equal(Enumerable.Range(1, count), slices.Select(slice => slice.Number).OrderBy(number => number));
        }

        [Fact]
        public void every_test_class_is_in_exactly_one_slice_and_every_slice_has_some()
        {
            var workflow = File.ReadAllText(Path.Combine(Repository(), ".github", "workflows", "tests.yml"));
            var count = int.Parse(InWorkflow.Match(workflow).Groups[2].Value);
            var classes = TestClassNames();

            Assert.All(classes, name => Assert.Equal(1, Enumerable.Range(0, count).Count(index => new Shard(index, count).Holds(name))));
            for (var index = 0; index < count; index++)
            {
                var slice = new Shard(index, count);
                Assert.True(classes.Any(slice.Holds), "slice " + (index + 1) + "/" + count + " holds no test class");
            }
        }

        [Fact]
        public void the_framework_discovers_every_test_case_in_exactly_one_slice()
        {
            var workflow = File.ReadAllText(Path.Combine(Repository(), ".github", "workflows", "tests.yml"));
            var count = int.Parse(InWorkflow.Match(workflow).Groups[2].Value);
            var assembly = typeof(BuildShardsTests).Assembly;

            var all = Discover(assembly, null).ToList();
            var sliced = Enumerable.Range(0, count).SelectMany(index => Discover(assembly, new Shard(index, count))).ToList();

            Assert.NotEmpty(all);
            Assert.Equal(all.Count, sliced.Count);
            Assert.Equal(all.OrderBy(id => id, StringComparer.Ordinal), sliced.OrderBy(id => id, StringComparer.Ordinal));
        }

        [Fact]
        public void no_weight_is_left_for_a_class_that_is_gone_and_a_class_without_one_is_named()
        {
            var classes = TestClassNames();

            var without = classes.Where(name => !ShardWeights.Table.ContainsKey(name)).OrderBy(name => name, StringComparer.Ordinal).ToList();
            var gone = ShardWeights.Table.Keys.Except(classes, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToList();

            if (without.Count > 0)
            {
                output.WriteLine("No weight in ShardWeights.cs for: " + string.Join(", ", without));
                output.WriteLine("Each counts " + ShardWeights.DefaultWeight + " s when the slices are dealt, until someone refreshes the weights from a trx run of the slices.");
            }

            Assert.True(gone.Count == 0, "a weight in ShardWeights.cs for a class that is not a test class any more: " + string.Join(", ", gone));
        }

        [Fact]
        public void the_slowest_slice_is_no_longer_than_an_even_share_and_the_longest_class_allow()
        {
            var workflow = File.ReadAllText(Path.Combine(Repository(), ".github", "workflows", "tests.yml"));
            var count = int.Parse(InWorkflow.Match(workflow).Groups[2].Value);
            var loads = Shard.Loads(count);
            var longest = Shard.TestClasses(typeof(BuildShardsTests).Assembly).Max(type => ShardWeights.Cost(type.Name, type.Alone));

            Assert.True(loads.Max() <= loads.Sum() / count + longest, "slices cost " + string.Join(", ", loads.Select(load => load.ToString("0"))) + " s: dealing the longest classes first never leaves one more than the longest class above an even share");
        }

        [Fact]
        public void a_slice_is_read_from_its_number_and_count()
        {
            Assert.Equal(new Shard(1, 6), Shard.Parse("2/6"));
            Assert.Equal(new Shard(0, 1), Shard.Parse("1/1"));
            Assert.All(new[] { "0/6", "7/6", "2", "a/b", "2/0", "2/6/1" }, text => Assert.Throws<InvalidOperationException>(() => Shard.Parse(text)));
        }

        private static string Repository()
        {
            return Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", "..", ".."));
        }

        private static List<string> TestClassNames()
        {
            return typeof(BuildShardsTests).Assembly.GetTypes()
                .Where(type => type.GetMethods().Any(method => method.GetCustomAttributes<FactAttribute>().Any()))
                .Select(type => type.FullName!)
                .ToList();
        }

        // The unique ids of the test cases a discoverer finds in the assembly, for the slice or for all.
        private static IEnumerable<string> Discover(Assembly assembly, Shard? shard)
        {
            using var discoverer = new ShardedDiscoverer(Reflector.Wrap(assembly), new NoSourceInformation(), new NoMessages(), shard);
            var found = new Found();
            discoverer.Find(false, found, new DiscoveryOptions());
            found.Done.WaitOne();
            return found.UniqueIds;
        }

        private sealed class Found : LongLivedMarshalByRefObject, IMessageSink
        {
            public readonly List<string> UniqueIds = new List<string>();

            public readonly ManualResetEvent Done = new ManualResetEvent(false);

            public bool OnMessage(IMessageSinkMessage message)
            {
                if (message is ITestCaseDiscoveryMessage found)
                {
                    UniqueIds.Add(found.TestCase.UniqueID);
                }
                else if (message is IDiscoveryCompleteMessage)
                {
                    Done.Set();
                }

                return true;
            }
        }

        private sealed class NoMessages : LongLivedMarshalByRefObject, IMessageSink
        {
            public bool OnMessage(IMessageSinkMessage message) => true;
        }

        private sealed class NoSourceInformation : LongLivedMarshalByRefObject, ISourceInformationProvider
        {
            public ISourceInformation GetSourceInformation(ITestCase testCase) => new SourceInformation();

            public void Dispose()
            {
            }
        }

        private sealed class DiscoveryOptions : LongLivedMarshalByRefObject, ITestFrameworkDiscoveryOptions
        {
            public TValue GetValue<TValue>(string name) => default!;

            public void SetValue<TValue>(string name, TValue value)
            {
            }
        }
    }
}
