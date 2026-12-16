namespace Moonwell.GameData;

/// <summary>
/// The fields the game keeps per graphics mode that belong to a model's look, not to its path: the value Classic reads of each
/// goes with the Classic model (<c>StockAssets.Classic</c>). The generated standard data holds their Classic reading (<c>classic</c>)
/// for each object where it differs from the Definitive Edition's, which the data's values hold.
/// </summary>
public static class ClassicLooks
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> ByKind = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        // Scale, selection scale, walk and run animation speed, selection circle height, projectile launch and impact heights,
        // the three tints and the animation blend time: each is measured on the model's own size, animations and sockets.
        ["unit"] = new[] { "usca", "ussc", "uwal", "urun", "uslz", "ulpz", "uimz", "uclr", "uclg", "uclb", "uble" },

        // Tints of an item's model.
        ["item"] = new[] { "iclr", "iclg", "iclb" },

        // Scale limits. Left out on purpose: the selection size (bsel), which is the editor's own and not drawn in the game; the
        // lightweight-model flag (blit), whose effect is seen in neither mode, so it waits for a probe that shows a difference; and
        // bvar and the textures, which are written with the model as they are (StockAssets).
        ["destructable"] = new[] { "bmas", "bmis" },

        // Scale and scale limits. Left out on purpose: the variation count (dvar). game-facts (12-15) saw LOth, NOal, NOfl, YPtp and
        // WD00 hold only the bare Classic file and draw at every variation with the count Reforged has; a count of 1 is seen nowhere.
        ["doodad"] = new[] { "ddes", "dmas", "dmis" },
    };

    /// <summary>The ids of a kind's look fields (<c>unit</c>, <c>item</c>, <c>destructable</c>, <c>doodad</c>); empty for any other kind.</summary>
    /// <param name="kind">The kind's file key.</param>
    /// <returns>The field ids.</returns>
    public static IReadOnlyList<string> Of(string kind)
    {
        return ByKind.TryGetValue(kind, out var ids) ? ids : Array.Empty<string>();
    }
}
