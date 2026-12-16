#if !MOONWELL_LUA
using System.Collections.Generic;
using System.IO;
using Moonwell.GameData;
using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>
    /// The order strings of the abilities that the unit types of a map bring by themselves (a Sorceress's Invisibility, an Archmage's
    /// Blizzard): the types its code names, the classes it declares by their final lists and the units of its own object file. A
    /// Channel class given one of them as its Base Order ID would share it with the unit's own spell, which the game then refuses, so
    /// <see cref="ChannelOrders.Assign"/> passes them over while the pool has others. Units placed in the map are not read.
    /// </summary>
    internal static class UnitAbilityOrders
    {
        private static readonly string[] Lists = { "uabi", "uhab" };

        /// <summary>The order strings of the abilities of the map's unit types.</summary>
        internal static HashSet<string> Of(IReadOnlyList<DeclaredObject> declared, IReadOnlyList<UsedClass> used, StandardData standard, string? set, MapProject project, IReadOnlyDictionary<string, string> standardClasses)
        {
            var orders = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            void Stock(string? id)
            {
                var order = string.IsNullOrEmpty(id) ? null : standard.Value(id, "aord", 0, set);
                if (!string.IsNullOrEmpty(order))
                {
                    orders.Add(order);
                }
            }

            void Csv(string? list)
            {
                foreach (var id in (list ?? string.Empty).Split(','))
                {
                    Stock(id.Trim());
                }
            }

            foreach (var one in used.Where(one => one.Kind is "unit" or "hero" && one.StandardId != null))
            {
                foreach (var field in Lists)
                {
                    Csv(standard.Value(one.StandardId!, field, 0, set));
                }
            }

            foreach (var one in declared.Where(one => one.Kind is "unit" or "hero"))
            {
                foreach (var field in Lists)
                {
                    if (!one.Changed.TryGetValue(field, out var value) || value is not IEnumerable<string> names)
                    {
                        Csv(standard.Value(one.StandardRoot, field, 0, set));
                        continue;
                    }

                    foreach (var name in names)
                    {
                        if (standardClasses.TryGetValue(name, out var id))
                        {
                            Stock(id);
                        }
                        else if (declared.FirstOrDefault(other => other.ClassName == name) is { Kind: "ability" } own)
                        {
                            if (own.Changed.TryGetValue("aord", out var put) && put is string order && order.Length > 0)
                            {
                                orders.Add(order);
                            }
                            else if (own.StandardRoot != "ANcl")
                            {
                                Stock(own.StandardRoot);
                            }
                        }
                        else if (name.Length == 4)
                        {
                            Stock(name);
                        }
                    }
                }
            }

            var file = Path.Combine(project.MapFolder, Kinds.MainName(Kind.Unit));
            foreach (var entry in SourceObjectFile.Read(file, Kind.Unit).Entries)
            {
                foreach (var field in Lists)
                {
                    var mod = entry.Mods.FirstOrDefault(one => one.Field == field);
                    Csv(mod == null ? standard.Value(entry.BaseId, field, 0, set) : SourceObjectFile.ValueOf(mod) as string);
                }
            }

            return orders;
        }
    }
}
#endif
