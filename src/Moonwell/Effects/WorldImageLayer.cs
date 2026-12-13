namespace Moonwell
{
    /// <summary>Which of the game's image types a world image is drawn as (CreateImage's and SetImageType's integer). The numbers are the community's, not checked in the game. Four overlapping images, one of each layer, were drawn Selection over Indicator over OcclusionMask over Ubersplat, the first on top (seen 12-12, game 3.0.1.24371).</summary>
    public enum WorldImageLayer
    {
        /// <summary>Drawn as a selection circle is, over the ground; what a ground image of the physics package's shadows uses. The topmost of the four layers (seen 12-12).</summary>
        Selection = 1,

        /// <summary>Drawn as an indicator is, over the ground, under the selection layer and over the occlusion mask and the ubersplat (seen 12-12).</summary>
        Indicator = 2,

        /// <summary>Drawn as an occlusion mask: it hides what is beneath it (not checked in the game). Under the indicator and over the ubersplat (seen 12-12).</summary>
        OcclusionMask = 3,

        /// <summary>Drawn as an ubersplat is, a splat on the ground, under the other three layers (seen 12-12).</summary>
        Ubersplat = 4,
    }
}
