using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Moonwell.Build.Tests
{
    /// <summary>What a map's built assembly asks of the input package: only a read of the synced position or a written OnMouseMoved needs the mouse's moves, and the keyboard and the mouse are installed only for code that names them.</summary>
    public sealed class MouseMovesTests : IDisposable
    {
        private readonly TestFolders folders;

        public MouseMovesTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Theory]
        [InlineData("class A : IMouseWatch { public void OnMousePressed(Mouse mouse, MouseButton button) { } }")]
        [InlineData("class A { void F(Player player) { player.Mouse().ShowCursor(false); player.Mouse().SetScreenPosition(1, 2); } }")]
        [InlineData("class A { bool F(Player player) { return player.Mouse().IsDown(MouseButton.Left); } }")]
        [InlineData("class A { void F(Player player) { Local.For(player, () => { var x = player.Mouse().ScreenX; var u = player.Mouse().FocusUnit; var h = player.Mouse().IsHeldNow(MouseButton.Right); }); } }")]
        [InlineData("class A { void F(Player player) { player.Camera().Reset(); } }")]
        [InlineData("class A { float F(Player player, Scope scope) { player.Mouse().TrackMoves(scope); return player.Mouse().X; } }")]
        public void a_map_that_reads_no_position_or_tracks_it_needs_no_moves(string source)
        {
            Assert.False(MapBuild.NeedsMouseMoves(Compile(source)));
        }

        [Theory]
        [InlineData("class A { float F(Player player) { return player.Mouse().X; } }")]
        [InlineData("class A { float F(Player player) { return player.Mouse().Y; } }")]
        [InlineData("class A { Vector2 F(Player player) { return player.Mouse().Position; } }")]
        [InlineData("class A { bool F(Player player) { return player.Mouse().HasPosition; } }")]
        [InlineData("class A : IMouseWatch { public void OnMouseMoved(Mouse mouse) { } }")]
        [InlineData("class A : IMouseWatch { public void OnMousePressed(Mouse mouse, MouseButton button) { var p = mouse.Position; } }")]
        public void a_map_that_reads_the_position_or_writes_OnMouseMoved_needs_moves(string source)
        {
            Assert.True(MapBuild.NeedsMouseMoves(Compile(source)));
        }

        [Theory]
        [InlineData("class A { bool F(Player player) { return player.Keyboard().Shift; } }")]
        [InlineData("class A : IKeyWatch { public void OnKeyPressed(Keyboard keyboard, Key key) { } }")]
        public void a_map_that_names_the_keyboard_installs_it_and_one_that_does_not_has_none(string source)
        {
            var assembly = Compile(source);
            Assert.True(InputUse.NamesKeyboard(new[] { assembly }));
            Assert.False(InputUse.NamesMouse(new[] { assembly }));
            Assert.False(InputUse.NamesKeyboard(new[] { Compile("class A { void F(Player player) { player.Camera().Reset(); player.Mouse().ShowCursor(true); } }") }));
        }

        [Theory]
        [InlineData("class A { bool F(Player player) { return player.Mouse().IsDown(MouseButton.Left); } }")]
        [InlineData("class A : IMouseWatch { public void OnMousePressed(Mouse mouse, MouseButton button) { } }")]
        public void a_map_that_names_the_mouse_listens_to_it_and_one_that_does_not_has_no_listen(string source)
        {
            var assembly = Compile(source);
            Assert.True(InputUse.NamesMouse(new[] { assembly }));
            Assert.False(InputUse.NamesKeyboard(new[] { assembly }));
            Assert.False(InputUse.NamesMouse(new[] { Compile("class A { void F(Player player) { player.Camera().Reset(); } }") }));
        }

        [Fact]
        public void a_library_that_tracks_does_not_silence_a_map_that_reads_the_position()
        {
            var reads = Compile("class A { float F(Player player) { return player.Mouse().X; } }");
            var tracks = Compile("class B { float F(Player player, Scope scope) { player.Mouse().TrackMoves(scope); return player.Mouse().X; } }");
            Assert.True(InputUse.NeedsMouseMoves(new[] { reads, tracks }));
            Assert.True(InputUse.NeedsMouseMoves(new[] { tracks, reads }));
            Assert.False(InputUse.NeedsMouseMoves(new[] { tracks }));
            Assert.False(InputUse.NeedsMouseMoves(new[] { tracks, Compile("class C { void F(Player player) { player.Mouse().ShowCursor(true); } }") }));
        }

        // Compiles a map's code against the built Moonwell.Input and writes the assembly into a folder outside the repository.
        private string Compile(string source)
        {
            var references = new List<MetadataReference>();
            foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
            {
                if (!Path.GetFileName(path).StartsWith("Moonwell", StringComparison.Ordinal))
                {
                    references.Add(MetadataReference.CreateFromFile(path));
                }
            }

            foreach (var name in new[] { "Moonwell.dll", "Moonwell.Natives.dll", "Moonwell.Maths.dll", "Moonwell.Input.dll" })
            {
                references.Add(MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, name)));
            }

            var compilation = CSharpCompilation.Create(
                "MapCode",
                new[] { CSharpSyntaxTree.ParseText("using Moonwell;\n" + source) },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var folder = folders.TemporaryFolderOutsideRepository();
            var assembly = Path.Combine(folder, "MapCode.dll");
            var result = compilation.Emit(assembly);
            Assert.True(result.Success, string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
            return assembly;
        }
    }
}
