using System.Text;
using Xunit.Abstractions;
using Xunit.Sdk;

[assembly: TestFramework("Moonwell.Build.Tests.ShardedFramework", "Moonwell.Build.Tests")]

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// One slice of the project's test classes, for a run split over machines (tests.yml sets MOONWELL_SHARD to "2/6" for the second
    /// of six). Every test class is in exactly one slice and none needs to be named: the classes of each collection (and of the
    /// ones in none) are dealt out in turn, in the order of their names, so each slice gets its share of every Builds collection
    /// and of "Builds alone", which were spread by how long they take. No variable, no slice: the whole project runs, as on a
    /// machine of one's own.
    /// </summary>
    /// <param name="Index">The slice, from 0.</param>
    /// <param name="Count">How many slices the run is split in.</param>
    public readonly record struct Shard(int Index, int Count)
    {
        /// <summary>The variable that names the slice, as "2/6".</summary>
        public const string Variable = "MOONWELL_SHARD";

        private static readonly Dictionary<int, Dictionary<string, int>> Plans = new Dictionary<int, Dictionary<string, int>>();

        /// <summary>The slice this run is told to run, or none when it is told nothing.</summary>
        public static Shard? FromEnvironment()
        {
            var text = Environment.GetEnvironmentVariable(Variable);
            return string.IsNullOrWhiteSpace(text) ? null : Parse(text);
        }

        /// <summary>Reads "2/6" as the second of six; anything else is an error, so a slice that is misspelled does not run everything or nothing.</summary>
        public static Shard Parse(string text)
        {
            var parts = text.Split('/');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var number) || !int.TryParse(parts[1], out var count) || count < 1 || number < 1 || number > count)
            {
                throw new InvalidOperationException(Variable + " is \"" + text + "\", not a slice such as \"2/6\"");
            }

            return new Shard(number - 1, count);
        }

        /// <summary>The slice, from 0, that a class is in when the run is split in <paramref name="count"/>. A class the plan does not know goes by a hash of its name, so none is in no slice.</summary>
        public static int Of(string className, int count)
        {
            Dictionary<string, int> plan;
            lock (Plans)
            {
                if (!Plans.TryGetValue(count, out plan!))
                {
                    Plans[count] = plan = Deal(typeof(Shard).Assembly, count);
                }
            }

            return plan.TryGetValue(className, out var index) ? index : (int)(Hash(className) % (uint)count);
        }

        /// <summary>Whether this slice holds the class.</summary>
        public bool Holds(string className)
        {
            return Of(className, Count) == Index;
        }

        // The classes with tests, group by group (a collection's, or those of no collection), each group's dealt out in turn from a
        // place its name picks, so the groups do not all start on the first slice.
        private static Dictionary<string, int> Deal(System.Reflection.Assembly assembly, int count)
        {
            var plan = new Dictionary<string, int>(StringComparer.Ordinal);
            var groups = assembly.GetTypes()
                .Where(type => type.GetMethods().Any(method => method.GetCustomAttributes(typeof(FactAttribute), true).Length > 0))
                .GroupBy(type => type.GetCustomAttributesData().Where(attribute => attribute.AttributeType == typeof(CollectionAttribute)).Select(attribute => (string?)attribute.ConstructorArguments[0].Value).SingleOrDefault() ?? string.Empty);
            foreach (var group in groups)
            {
                var start = (int)(Hash(group.Key) % (uint)count);
                var names = group.Select(type => type.FullName!).OrderBy(name => name, StringComparer.Ordinal).ToList();
                for (var at = 0; at < names.Count; at++)
                {
                    plan[names[at]] = (start + at) % count;
                }
            }

            return plan;
        }

        // FNV-1a: the same on every machine and run, as string.GetHashCode is not.
        private static uint Hash(string text)
        {
            var hash = 2166136261u;
            foreach (var value in Encoding.UTF8.GetBytes(text))
            {
                hash = (hash ^ value) * 16777619u;
            }

            return hash;
        }
    }

    /// <summary>The test framework of the project: xunit's own, discovering only the classes of the slice a run is told to run.</summary>
    public sealed class ShardedFramework : XunitTestFramework
    {
        /// <summary>Makes the framework; xunit gives it the sink for its diagnostic messages.</summary>
        public ShardedFramework(IMessageSink diagnosticMessageSink)
            : base(diagnosticMessageSink)
        {
        }

        /// <inheritdoc/>
        protected override ITestFrameworkDiscoverer CreateDiscoverer(IAssemblyInfo assemblyInfo)
        {
            return new ShardedDiscoverer(assemblyInfo, SourceInformationProvider, DiagnosticMessageSink, Shard.FromEnvironment());
        }

        /// <inheritdoc/>
        protected override ITestFrameworkExecutor CreateExecutor(System.Reflection.AssemblyName assemblyName)
        {
            return new ShardedExecutor(assemblyName, SourceInformationProvider, DiagnosticMessageSink, Shard.FromEnvironment());
        }
    }

    /// <summary>Discovers the test classes of one slice; all of them when given none.</summary>
    internal sealed class ShardedDiscoverer : XunitTestFrameworkDiscoverer
    {
        private readonly Shard? shard;

        public ShardedDiscoverer(IAssemblyInfo assemblyInfo, ISourceInformationProvider sourceProvider, IMessageSink diagnosticMessageSink, Shard? shard)
            : base(assemblyInfo, sourceProvider, diagnosticMessageSink)
        {
            this.shard = shard;
        }

        protected override bool IsValidTestClass(ITypeInfo type)
        {
            return base.IsValidTestClass(type) && (shard is not { } slice || slice.Holds(type.Name));
        }
    }

    /// <summary>
    /// Runs the test cases of one slice. The runner asks to run what it discovered, which is the slice already; this holds when
    /// it asks for a case of another, so a run never has a class in two slices.
    /// </summary>
    internal sealed class ShardedExecutor : XunitTestFrameworkExecutor
    {
        private readonly Shard? shard;

        public ShardedExecutor(System.Reflection.AssemblyName assemblyName, ISourceInformationProvider sourceProvider, IMessageSink diagnosticMessageSink, Shard? shard)
            : base(assemblyName, sourceProvider, diagnosticMessageSink)
        {
            this.shard = shard;
        }

        protected override async void RunTestCases(IEnumerable<IXunitTestCase> testCases, IMessageSink executionMessageSink, ITestFrameworkExecutionOptions executionOptions)
        {
            var own = shard is { } slice ? testCases.Where(testCase => slice.Holds(testCase.TestMethod.TestClass.Class.Name)) : testCases;
            using var assembly = new XunitTestAssemblyRunner(TestAssembly, own, DiagnosticMessageSink, executionMessageSink, executionOptions);
            await assembly.RunAsync();
        }
    }
}
