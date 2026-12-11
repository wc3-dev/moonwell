namespace Moonwell
{
    /// <summary>Which of the game's image types a world image is drawn as (CreateImage's and SetImageType's integer). The numbers are the community's, not checked in the game.</summary>
    public enum WorldImageLayer
    {
        /// <summary>Drawn as a selection circle is, over the ground; what a ground image of the physics package's shadows uses.</summary>
        Selection = 1,

        /// <summary>Drawn as an indicator is, over the ground, above the selection layer.</summary>
        Indicator = 2,

        /// <summary>Drawn as an occlusion mask: it hides what is beneath it.</summary>
        OcclusionMask = 3,

        /// <summary>Drawn as an ubersplat is, a splat on the ground.</summary>
        Ubersplat = 4,
    }
}
