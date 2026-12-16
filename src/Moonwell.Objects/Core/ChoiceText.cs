using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Moonwell.Objects
{
    /// <summary>
    /// The words of a refused choice, one place for the three that say them: the run-time check of the objects, the analyzer's check of
    /// the code and the build's check of imported object files, which compile this file in. The value is shown as the member written and
    /// its number, and the allowed values as the first few names with how many more there are.
    /// </summary>
    /// @CSharpLua.Ignore
    internal static class ChoiceText
    {
        /// <summary>How many names an allowed list gives before it counts the rest.</summary>
        private const int Shown = 8;

        /// <summary>The value as written: <c>WeaponSound.ClawMediumSlice (20)</c> when the number is a member, else the number alone.</summary>
        internal static string Value(string typeName, string? member, long number)
        {
            var text = number.ToString(CultureInfo.InvariantCulture);
            return member == null ? text : typeName + "." + member + " (" + text + ")";
        }

        /// <summary>What the field allows: the values of the enum (and their combinations for flags), or those World Editor lists, with their names.</summary>
        internal static string Allowed(string typeName, bool flags, bool listedOnly, IList<string> names)
        {
            var builder = new StringBuilder("only the values of ").Append(typeName);
            if (listedOnly)
            {
                builder.Append(" that World Editor lists");
            }
            else if (flags)
            {
                builder.Append(" and their combinations");
            }

            return builder.Append(": ").Append(Names(names)).ToString();
        }

        private static string Names(IList<string> names)
        {
            if (names.Count <= Shown)
            {
                return string.Join(", ", names);
            }

            var first = new List<string>();
            for (var i = 0; i < Shown; i++)
            {
                first.Add(names[i]);
            }

            return string.Join(", ", first) + " and " + (names.Count - Shown).ToString(CultureInfo.InvariantCulture) + " more (" + names.Count.ToString(CultureInfo.InvariantCulture) + " in all)";
        }
    }
}
