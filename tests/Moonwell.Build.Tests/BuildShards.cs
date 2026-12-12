using System.Text;
using Xunit.Abstractions;
using Xunit.Sdk;

[assembly: TestFramework("Moonwell.Build.Tests.ShardedFramework", "Moonwell.Build.Tests")]

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// One slice of the project's test classes, for a run split over machines (tests.yml sets MOONWELL_SHARD to "2/6" for the second
    /// of six). Every test class is in exactly one slice: the classes are dealt out longest first, each to the slice with the least
    /// so far, by the weights of <see cref="ShardWeights"/>, so the slices take about as long as each other. A class with no weight
    /// counts a default one and is dealt all the same. No variable, no slice: the whole project runs, as on a machine of one's own.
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

        /// <summary>The slice, from 0, that a class is in when the run is split in <paramref name="count"/>. A class the plan does not know (none of the project's) goes by a hash of its name.</summary>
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

        /// <summary>The summed cost (<see cref="ShardWeights.Cost"/>) of the classes each slice holds, when the run is split in <paramref name="count"/>.</summary>
        public static double[] Loads(int count)
        {
            var loads = new double[count];
            foreach (var (name, alone) in TestClasses(typeof(Shard).Assembly))
            {
                loads[Of(name, count)] += ShardWeights.Cost(name, alone);
            }

            return loads;
        }

        /// <summary>The classes with tests, by full name, and whether each runs in the collection that runs alone.</summary>
        internal static List<(string Name, bool Alone)> TestClasses(System.Reflection.Assembly assembly)
        {
            return assembly.GetTypes()
                .Where(type => type.GetMethods().Any(method => method.GetCustomAttributes(typeof(FactAttribute), true).Length > 0))
                .Select(type => (type.FullName!, type.GetCustomAttributesData().Any(attribute => attribute.AttributeType == typeof(CollectionAttribute) && (string?)attribute.ConstructorArguments[0].Value == ShardWeights.AloneCollection)))
                .ToList();
        }

        // The longest class first onto the slice with the least so far (the first of equals), so the slowest slice is as short as this
        // dealing can make it. Ordered by cost and then name, so it is the same on every machine and run.
        private static Dictionary<string, int> Deal(System.Reflection.Assembly assembly, int count)
        {
            var plan = new Dictionary<string, int>(StringComparer.Ordinal);
            var loads = new double[count];
            foreach (var (name, alone) in TestClasses(assembly).OrderByDescending(type => ShardWeights.Cost(type.Name, type.Alone)).ThenBy(type => type.Name, StringComparer.Ordinal))
            {
                var slice = 0;
                for (var index = 1; index < count; index++)
                {
                    if (loads[index] < loads[slice])
                    {
                        slice = index;
                    }
                }

                plan[name] = slice;
                loads[slice] += ShardWeights.Cost(name, alone);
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
