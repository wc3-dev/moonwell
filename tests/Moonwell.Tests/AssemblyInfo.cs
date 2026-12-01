// Every test runs one at a time, in the assembly's one collection, as the runtime's state is static; but for the reset check
// (ResetTests), in a collection of its own beside it, as it runs on a fresh copy of Moonwell's assemblies, whose static state
// is its own.
[assembly: Xunit.CollectionBehavior(Xunit.CollectionBehavior.CollectionPerAssembly)]
