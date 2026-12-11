using System.Runtime.CompilerServices;

// The packages that mark their own code [InStep] (Tags.cs), for the check of Moonwell's own code.
[assembly: InternalsVisibleTo("Moonwell")]
[assembly: InternalsVisibleTo("Moonwell.AI")]
[assembly: InternalsVisibleTo("Moonwell.Areas")]
[assembly: InternalsVisibleTo("Moonwell.Frames")]
[assembly: InternalsVisibleTo("Moonwell.Input")]
[assembly: InternalsVisibleTo("Moonwell.Interactions")]
[assembly: InternalsVisibleTo("Moonwell.Json")]
[assembly: InternalsVisibleTo("Moonwell.Kit")]
[assembly: InternalsVisibleTo("Moonwell.Physics")]
[assembly: InternalsVisibleTo("Moonwell.Procgen")]
[assembly: InternalsVisibleTo("Moonwell.Terrain")]
[assembly: InternalsVisibleTo("Moonwell.Simulation")]
[assembly: InternalsVisibleTo("Moonwell.Testing")]
[assembly: InternalsVisibleTo("Moonwell.Tests")]
