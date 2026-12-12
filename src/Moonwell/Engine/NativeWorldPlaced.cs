using System.Collections.Generic;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The gg_unit_ global the build's script sets for every placed unit.</summary>
        public unit? PlacedUnit(string name) => GlobalUnit("gg_unit_" + name);

        /// <summary>The gg_item_ global the build's script sets for every placed item.</summary>
        public item? PlacedItem(string name) => GlobalItem("gg_item_" + name);

        /// <summary>The gg_snd_ global World Editor's script sets for every sound of the Sound Editor.</summary>
        public sound? PlacedSound(string name) => GlobalSound("gg_snd_" + name);

        /// <summary>StopSound, not freed, with the sound's own fade.</summary>
        public void StopPlacedSound(sound sound) => Natives.StopSound(sound, false, true);

        /// <summary>The placed destructables the build wrote, in its order: the game makes most of them itself, so no global holds them.</summary>
        public void ReadPlacedDestructables(List<string> names, List<int> types, List<float> xs, List<float> ys)
        {
            var count = PlacedDestructableCount();
            for (var i = 0; i < count; i += 4)
            {
                names.Add(PlacedDestructableName(i + 1));
                types.Add(PlacedDestructableNumber(i + 2));
                xs.Add(PlacedDestructablePlace(i + 3));
                ys.Add(PlacedDestructablePlace(i + 4));
            }
        }

        /// @CSharpLua.Template = "_G[{0}]"
        private static unit? GlobalUnit(string name)
        {
            return null;
        }

        /// @CSharpLua.Template = "_G[{0}]"
        private static item? GlobalItem(string name)
        {
            return null;
        }

        /// @CSharpLua.Template = "_G[{0}]"
        private static sound? GlobalSound(string name)
        {
            return null;
        }

        // MoonwellPlacedDestructables = { name, typeId, x, y, name, typeId, x, y, ... }, appended by the build; none when there is no table.
        /// @CSharpLua.Template = "(type(MoonwellPlacedDestructables) == 'table' and #MoonwellPlacedDestructables or 0)"
        private static int PlacedDestructableCount()
        {
            return 0;
        }

        /// @CSharpLua.Template = "MoonwellPlacedDestructables[{0}]"
        private static string PlacedDestructableName(int index)
        {
            return string.Empty;
        }

        /// @CSharpLua.Template = "MoonwellPlacedDestructables[{0}]"
        private static int PlacedDestructableNumber(int index)
        {
            return 0;
        }

        /// @CSharpLua.Template = "MoonwellPlacedDestructables[{0}]"
        private static float PlacedDestructablePlace(int index)
        {
            return 0.0f;
        }
    }
}
