namespace Moonwell
{
    /// <summary>
    /// The picture and texts the map shows while it loads, set as the map class's <c>LoadingScreen</c>: the build makes the
    /// game's loading screen from them, with no World Editor step (decision 412).
    /// </summary>
    public sealed class LoadingScreen
    {
        /// <summary>Shows a picture from the map's assets while it loads, with no texts unless they are set.</summary>
        /// <param name="picture">The picture's path in <c>assets\</c>: a PNG or a JPG of any shape, such as <c>@"loading\Siege.png"</c>, or a DDS of the project's own, which goes in as it is.</param>
        public LoadingScreen(string picture)
        {
            Picture = picture;
        }

        /// <summary>The picture's path in <c>assets\</c>; the build packs it as the loading screen, not as a texture of its own.</summary>
        public string Picture { get; }

        /// <summary>How a PNG or JPG goes into the map: one BLP (the default), four BLPs or one DDS. A DDS picture goes in as it is.</summary>
        public LoadingTexture Texture { get; set; } = LoadingTexture.Blp;

        /// <summary>The small line above the subtitle, at the right of the screen; empty shows none.</summary>
        public string Title { get; set; } = "";

        /// <summary>The large line under the title; empty shows none.</summary>
        public string Subtitle { get; set; } = "";

        /// <summary>The text under the subtitle, a line break for each new line; empty shows none.</summary>
        public string Text { get; set; } = "";
    }

    /// <summary>How the build packs a loading screen's picture (decision 412).</summary>
    public enum LoadingTexture
    {
        /// <summary>One BLP of the whole picture, shown at full resolution: up to 4096 pixels on a side.</summary>
        Blp,

        /// <summary>Four BLPs, each a quarter of the picture, as the game's own loading screens are made: up to 2048 pixels on a side.</summary>
        Pieces,

        /// <summary>One DDS of the whole picture, compressed as DXT1 with its mipmaps, shown at full resolution: up to 4096 pixels on a side.</summary>
        Dds,
    }
}
