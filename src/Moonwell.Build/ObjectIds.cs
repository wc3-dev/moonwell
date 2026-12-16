namespace Moonwell.Build
{
    /// <summary>Checks the object id each declared class gives itself in <c>[ObjectId]</c>, and its buff's carrier id; the build assigns none.</summary>
    public static class ObjectIds
    {
        private const string CarrierSuffix = "#carrier";

        /// <summary>
        /// The object ids of a build, as the classes give them: a <c>[Replaces]</c> class has its standard object's id, every other
        /// declared class the id of its <c>[ObjectId]</c>, and a buff also the carrier ability's id its <c>[ObjectId]</c> gives.
        /// </summary>
        /// <param name="objects">The declared objects.</param>
        /// <param name="standardIds">The ids of the standard objects; no class may have one, and no suggested id is one.</param>
        /// <param name="sourceMapIds">The ids the source map's object files define; no suggested id is one of them.</param>
        /// <param name="isMissingStandard">
        /// Tells for an object kind and a standard id whether the map's data set leaves that standard object out (<see cref="StandardData.IsMissingOfKind"/>);
        /// a class may take such an id, as a custom object of its own. Null for none.
        /// </param>
        /// <param name="slotClash">
        /// Tells for a standard ability id and the standard ability a class is based on whether the game reads one of the class's data
        /// slots by other fields than its base's (<see cref="StandardData.SlotClashOf"/>); a class may not take such an id. Null for none.
        /// </param>
        /// <returns>The id by class name, and by <c>&lt;class&gt;#carrier</c> for the carrier ability of a buff.</returns>
        /// <exception cref="BuildException">
        /// A class has no id (the message names a free id for each such class), an id is not valid, or two classes have one id.
        /// </exception>
        public static IReadOnlyDictionary<string, string> Assign(
            IReadOnlyList<DeclaredObject> objects,
            IReadOnlySet<string> standardIds,
            IReadOnlySet<string> sourceMapIds,
            Func<string, string, bool>? isMissingStandard = null,
            Func<string, string, StandardData.SlotClash?>? slotClash = null)
        {
            var sorted = objects.OrderBy(declared => declared.ClassName, StringComparer.Ordinal).ToList();
            var claims = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            foreach (var space in new[] { "unit", "item", "destructable", "doodad", "ability", "buff", "upgrade" })
            {
                claims[space] = new Dictionary<string, string>(StringComparer.Ordinal);
            }

            var ids = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var missing = new List<DeclaredObject>();
            var missingCarrier = new List<DeclaredObject>();
            foreach (var declared in sorted)
            {
                if (declared.CarrierId != null && declared.Kind != "buff")
                {
                    throw new BuildException($"{declared.ClassName} is not a buff, so its [ObjectId] cannot give a carrier");
                }

                if (declared.Replaces)
                {
                    if (declared.PinnedId != null)
                    {
                        throw new BuildException($"{declared.ClassName} replaces {declared.StandardRoot} and cannot have an id of its own");
                    }

                    ids[declared.ClassName] = declared.StandardRoot;
                }
                else if (declared.PinnedId == null)
                {
                    missing.Add(declared);
                    continue;
                }
                else
                {
                    Check(
                        declared.ClassName,
                        declared.Kind,
                        declared.PinnedId,
                        standardIds,
                        isMissingStandard,
                        slotClash == null ? null : slotClash(declared.PinnedId, declared.StandardRoot),
                        () => Free('A', claims["ability"], standardIds, sourceMapIds, declared.ClassName));
                    Claim(claims[SpaceOf(declared.Kind)], declared.PinnedId, declared.ClassName);
                    ids[declared.ClassName] = declared.PinnedId;
                }

                // A new buff shows its icon through a carrier ability. A replaced standard buff is the game's own, which its
                // standard abilities apply, so it has a carrier only when the class names one.
                if (declared.Kind == "buff")
                {
                    if (declared.CarrierId == null)
                    {
                        if (!declared.Replaces)
                        {
                            missingCarrier.Add(declared);
                        }

                        continue;
                    }

                    var key = declared.ClassName + CarrierSuffix;
                    Check(key, "ability", declared.CarrierId, standardIds, null, null, null);
                    Claim(claims["ability"], declared.CarrierId, key);
                    ids[key] = declared.CarrierId;
                }
            }

            if (missing.Count > 0 || missingCarrier.Count > 0)
            {
                throw new BuildException(Suggestions(missing, missingCarrier, claims, standardIds, sourceMapIds));
            }

            return ids;
        }

        /// <summary><see cref="Assign"/> for a map's project: the error of two classes with one id names the file and line of each (<see cref="Located"/>).</summary>
        /// <param name="project">The map project, whose compiled files are read to place the classes.</param>
        /// <param name="objects">The declared objects.</param>
        /// <param name="standardIds">The ids of the standard objects.</param>
        /// <param name="sourceMapIds">The ids the source map's object files define.</param>
        /// <param name="isMissingStandard">See <see cref="Assign"/>.</param>
        /// <param name="slotClash">See <see cref="Assign"/>.</param>
        internal static IReadOnlyDictionary<string, string> Assign(
            MapProject project,
            IReadOnlyList<DeclaredObject> objects,
            IReadOnlySet<string> standardIds,
            IReadOnlySet<string> sourceMapIds,
            Func<string, string, bool>? isMissingStandard = null,
            Func<string, string, StandardData.SlotClash?>? slotClash = null)
        {
            try
            {
                return Assign(objects, standardIds, sourceMapIds, isMissingStandard, slotClash);
            }
            catch (BuildException failure) when (project.Sources != null && Located(failure.Message, project.Sources, project.Folder) != failure.Message)
            {
                throw new BuildException(Located(failure.Message, project.Sources, project.Folder));
            }
        }

        private static readonly System.Text.RegularExpressions.Regex Both = new System.Text.RegularExpressions.Regex(@"^(?<a>\S+) and (?<b>\S+) both have the id (?<id>\S+)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        /// <summary>
        /// The error of two classes with one id, with the file and line of each class in front of a line of its own, as the
        /// compiler's errors have them; the message as it is for any other error, and for a class no file declares.
        /// </summary>
        /// <param name="message">The message of <see cref="Assign"/>'s error.</param>
        /// <param name="sources">The full paths of the map's C# files.</param>
        /// <param name="folder">The project's folder, which the files are named from.</param>
        /// <returns>One line for each class, <c>Heroes\Smite.cs(7,18): MyMap.Heroes.Smite has the id A001, which MyMap.Dup has too</c>.</returns>
        internal static string Located(string message, IEnumerable<string> sources, string folder)
        {
            var both = Both.Match(message);
            if (!both.Success)
            {
                return message;
            }

            var files = sources.ToList();
            var lines = new List<string>();
            foreach (var (name, other) in new[] { (both.Groups["a"].Value, both.Groups["b"].Value), (both.Groups["b"].Value, both.Groups["a"].Value) })
            {
                var simple = name.Split('#')[0];
                simple = simple[(simple.LastIndexOfAny(new[] { '.', '+' }) + 1)..];
                var declaration = new System.Text.RegularExpressions.Regex(@"\b(?:class|struct|record)\s+(?<name>" + System.Text.RegularExpressions.Regex.Escape(simple) + @")\b", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
                foreach (var file in files)
                {
                    var text = File.ReadAllText(file);
                    if (declaration.Match(text) is { Success: true } found)
                    {
                        var before = text.AsSpan(0, found.Groups["name"].Index);
                        var line = 1;
                        var lineStart = 0;
                        for (var i = 0; i < before.Length; i++)
                        {
                            if (before[i] == '\n')
                            {
                                line++;
                                lineStart = i + 1;
                            }
                        }

                        lines.Add($"{Path.GetRelativePath(folder, file)}({line},{found.Groups["name"].Index - lineStart + 1}): {name} has the id {both.Groups["id"].Value}, which {other} has too");
                        break;
                    }
                }
            }

            return lines.Count == 2 ? string.Join("\n", lines) : message;
        }

        // One line per class with no id (a buff also with no carrier), then one per buff with no carrier, each naming free ids.
        private static string Suggestions(
            List<DeclaredObject> missing,
            List<DeclaredObject> missingCarrier,
            Dictionary<string, Dictionary<string, string>> claims,
            IReadOnlySet<string> standardIds,
            IReadOnlySet<string> sourceMapIds)
        {
            var lines = new List<string>();
            foreach (var declared in missing)
            {
                var id = Free(LetterOf(declared.Kind), claims[SpaceOf(declared.Kind)], standardIds, sourceMapIds, declared.ClassName);
                if (declared.Kind == "buff")
                {
                    var carrier = Free('A', claims["ability"], standardIds, sourceMapIds, declared.ClassName + CarrierSuffix);
                    lines.Add($"{declared.ClassName} has no object id; add [ObjectId(\"{id}\", Carrier = \"{carrier}\")] to it");
                }
                else
                {
                    lines.Add($"{declared.ClassName} has no object id; add [ObjectId(\"{id}\")] to it");
                }
            }

            foreach (var declared in missingCarrier)
            {
                var carrier = Free('A', claims["ability"], standardIds, sourceMapIds, declared.ClassName + CarrierSuffix);
                lines.Add(declared.Replaces
                    ? $"{declared.ClassName} has no carrier id; add [ObjectId(Carrier = \"{carrier}\")] to it"
                    : $"{declared.ClassName} has no carrier id; add Carrier = \"{carrier}\" to its [ObjectId]");
            }

            return string.Join("\n", lines);
        }

        // A standard id the map's data set leaves out is free to take: the game has no such object there, and a custom object with that
        // id is made from its base alone (seen 12-04: no field comes from the base tables' own row of that id).
        // The game reads a custom ability's data slots by the fields whose useSpecific names its own id, where any does, not by its base's
        // (seen 12-05, under custom_v1): Aap5 on Aslo read Slo1 as Apl1, so the written 0.33 was lost, and AIa5 read 0 for Iagi. A slot the
        // id's fields leave to the base's (AHnt names slots F to J, Aslo has A and B) is read as written. So an id that a data field
        // names for a slot the base also has is refused; its mana and duration, which are no data slots, apply under any id.
        // clash: that slot, when the id is one (SlotClashOf); suggest: a free ability id for the message.
        private static void Check(
            string owner,
            string kind,
            string id,
            IReadOnlySet<string> standardIds,
            Func<string, string, bool>? isMissingStandard,
            StandardData.SlotClash? clash,
            Func<string>? suggest)
        {
            if (id.Length != 4)
            {
                throw new BuildException($"{owner} has the id \"{id}\", which is not four characters");
            }

            // Rawcodes are Latin-1: a character up to 0xFF (such as Å) is one byte and written as itself, but is no ASCII sign; one above 0xFF is refused by Rawcodes.From (only IdOf maps it to '?'), and the Lua would show it as another id still.
            if (!MapFiles.ObjectIds.IsValid(id))
            {
                // The game splits a list field that names objects (a unit's abilities) at the comma.
                if (id.Contains(','))
                {
                    throw new BuildException($"{owner} has the id \"{id}\", with a comma, which splits a list field that names the object");
                }

                throw new BuildException($"{owner} has the id \"{id}\", with a character that is not an ASCII letter, digit or sign");
            }

            if (standardIds.Contains(id) && isMissingStandard?.Invoke(kind, id) != true)
            {
                throw new BuildException($"{owner} has the id {id}, which a standard object has");
            }

            if (kind == "ability" && clash != null && standardIds.Contains(id))
            {
                var slot = (char)('A' + clash.Slot - 1);
                var free = suggest == null ? "" : $", such as {suggest()}";
                throw new BuildException(
                    $"{owner} has the id {id}, whose data slot {slot} the game reads by {clash.ReadBy} rather than its base's {clash.BaseField}; give it an id of its own{free}");
            }

            // The game makes a unit whose id starts with an upper-case letter a hero, and only such a unit.
            if (kind == "hero" && !MapFiles.ObjectIds.IsHeroId(id))
            {
                throw new BuildException($"{owner} is a hero, so its id {id} must start with an upper-case letter");
            }

            if (kind == "unit" && MapFiles.ObjectIds.IsHeroId(id))
            {
                throw new BuildException($"{owner} is a unit, so its id {id} must not start with an upper-case letter: the game makes such a unit a hero");
            }
        }

        private static void Claim(Dictionary<string, string> claimed, string id, string owner)
        {
            if (claimed.TryGetValue(id, out var other))
            {
                var pair = new[] { other, owner };
                Array.Sort(pair, StringComparer.Ordinal);
                throw new BuildException($"{pair[0]} and {pair[1]} both have the id {id}");
            }

            claimed[id] = owner;
        }

        // The first id of the letter that nothing has (counting from 000, as World Editor does), claimed for the owner so that the next suggestion differs.
        private static string Free(
            char letter,
            Dictionary<string, string> claimed,
            IReadOnlySet<string> standardIds,
            IReadOnlySet<string> sourceMapIds,
            string owner)
        {
            var id = MapFiles.ObjectIds.Next(letter, taken => standardIds.Contains(taken) || sourceMapIds.Contains(taken) || claimed.ContainsKey(taken))
                ?? throw new BuildException($"no free id starting with {letter} is left for {owner}");
            claimed[id] = owner;
            return id;
        }

        private static string SpaceOf(string kind)
        {
            switch (kind)
            {
                case "unit":
                case "hero":
                    return "unit";
                case "item":
                case "destructable":
                case "doodad":
                case "ability":
                case "buff":
                case "upgrade":
                    return kind;
                default:
                    throw new BuildException($"unknown object kind {kind}");
            }
        }

        private static char LetterOf(string kind)
        {
            switch (kind)
            {
                case "hero":
                    return 'H';
                case "unit":
                    return 'h';
                case "item":
                    return 'I';
                case "ability":
                    return 'A';
                case "buff":
                case "destructable":
                    return 'B';
                case "doodad":
                    return 'D';
                case "upgrade":
                    return 'R';
                default:
                    throw new BuildException($"unknown object kind {kind}");
            }
        }
    }
}
