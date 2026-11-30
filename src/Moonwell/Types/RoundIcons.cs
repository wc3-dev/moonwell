using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The round copies of icons the build made (J65): for an icon's path, the copy's.</summary>
    internal static class RoundIcons
    {
        /// <summary>The row's name that ends each copy's path, by the icon's path in lower case with no extension; null until installed, so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static Dictionary<string, string>? names;

        /// <summary>Adds the icons a looks row has a round copy of, their paths in lower case with no extension; an icon added already keeps its copy.</summary>
        internal static void Install(string name, string[] icons)
        {
            names ??= new Dictionary<string, string>();
            for (var i = 0; i < icons.Length; i++)
            {
                if (!names.ContainsKey(icons[i]))
                {
                    names[icons[i]] = name;
                }
            }
        }

        /// <summary>Forgets the copies; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            names = null;
        }

        /// <summary>The round copy of an icon, whose path may be in any case; the path as it is for one with none.</summary>
        internal static string Of(string path)
        {
            if (names == null)
            {
                return path;
            }

            // A loop, as CSharp.lua's LastIndexOf throws on an empty text, which a type with no icon gives.
            var dot = path.Length - 1;
            while (dot >= 0 && path[dot] != '.' && path[dot] != '\\')
            {
                dot--;
            }

            var stem = dot >= 0 && path[dot] == '.' ? path.Substring(0, dot) : path;
            return names.TryGetValue(stem.ToLowerInvariant(), out var name) ? stem + "." + name + ".blp" : path;
        }
    }
}
