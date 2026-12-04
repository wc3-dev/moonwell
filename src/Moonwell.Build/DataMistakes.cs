namespace Moonwell.Build
{
    /// <summary>
    /// The mistakes found in the map's data files (<c>data\</c>, the <c>.looks.csv</c> and <c>.models.csv</c> tables), or in the
    /// files the stage copies into the map, kept so one build reports them all: by file in the order first found, each file's
    /// by line, each once, at most <see cref="MostPerFile"/> a file and a line counting the rest.
    /// </summary>
    internal sealed class DataMistakes
    {
        /// <summary>The most mistakes reported of one file.</summary>
        public const int MostPerFile = 50;

        private readonly List<InFile> files = new List<InFile>();

        /// <summary>How many mistakes are kept, of every file.</summary>
        public int Count => files.Sum(file => file.Count);

        /// <summary>The mistakes of a file, as the messages name it (<c>data\units.csv</c>).</summary>
        public InFile Of(string shown)
        {
            var file = files.Find(file => file.Shown == shown);
            if (file == null)
            {
                file = new InFile(shown);
                files.Add(file);
            }

            return file;
        }

        /// <summary>Where a message says a mistake is: <c>file:line</c>, or <c>file:line:column</c> with a column (from 1, the cell's first character in the line) as compilers give it.</summary>
        public static string At(string shown, int line, int column = 0)
        {
            return column > 0 ? $"{shown}:{line}:{column}" : $"{shown}:{line}";
        }

        /// <summary>Stops the build with every mistake kept, one a line, when there is one.</summary>
        /// <exception cref="BuildException">A mistake was kept.</exception>
        public void ThrowIfAny()
        {
            var lines = new List<string>();
            foreach (var file in files)
            {
                var messages = file.Messages().ToList();
                lines.AddRange(messages.Take(MostPerFile));
                if (messages.Count > MostPerFile)
                {
                    lines.Add($"and {messages.Count - MostPerFile} more in {file.Shown}");
                }
            }

            if (lines.Count > 0)
            {
                throw new BuildException(string.Join(Environment.NewLine, lines));
            }
        }

        /// <summary>The mistakes of one file.</summary>
        public sealed class InFile
        {
            private readonly List<(int Line, string Message)> found = new List<(int Line, string Message)>();

            public InFile(string shown)
            {
                Shown = shown;
            }

            /// <summary>The file as the messages name it.</summary>
            public string Shown { get; }

            /// <summary>How many mistakes are kept.</summary>
            public int Count => found.Count;

            /// <summary>Keeps a mistake: its line in the file (0 for the whole file) and the message, which names both.</summary>
            public void Add(int line, string message)
            {
                found.Add((line, message));
            }

            /// <summary>What <paramref name="read"/> gives, or <paramref name="otherwise"/> with its mistake kept at the line.</summary>
            public T Check<T>(int line, Func<T> read, T otherwise)
            {
                try
                {
                    return read();
                }
                catch (BuildException failure)
                {
                    Add(line, failure.Message);
                    return otherwise;
                }
            }

            /// <summary>The messages by line, those of a line in the order found, each once.</summary>
            public IEnumerable<string> Messages()
            {
                return found.OrderBy(one => one.Line).Select(one => one.Message).Distinct(StringComparer.Ordinal);
            }
        }
    }
}
