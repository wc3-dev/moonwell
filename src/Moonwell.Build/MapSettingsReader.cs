using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Moonwell.Build
{
    /// <summary>Reads the map's settings by constructing its <c>Moonwell.Map</c> class on .NET.</summary>
    public static class MapSettingsReader
    {
        private const string MapBaseName = "Moonwell.Map";

        // The slots a person or a computer can play, Moonwell.Player.PlayableSlots.
        private const int PlayableSlots = 24;

        // The last Moonwell.Controller and Moonwell.Race a slot can have.
        private const int Neutral = 3;
        private const int NightElf = 3;

        /// <summary>Loads the built assembly, finds the map class, constructs it and reads its settings.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        /// <param name="project">The map project; lines in messages are relative to its folder.</param>
        /// <returns>The map's settings.</returns>
        /// <exception cref="BuildException">The assembly declares a Main, has no or several map classes, or the class does not construct.</exception>
        public static MapSettings Read(string assemblyPath, MapProject project)
        {
            if (!File.Exists(assemblyPath))
            {
                throw new BuildException($"the built assembly does not exist: {assemblyPath}");
            }

            var context = new MapLoadContext(Path.GetDirectoryName(Path.GetFullPath(assemblyPath))!);
            try
            {
                return ReadIn(context, assemblyPath, project);
            }
            finally
            {
                context.Unload();
            }
        }

        // Kept apart from Read so that nothing of the loaded assembly is on Read's frame when the context unloads.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static MapSettings ReadIn(MapLoadContext context, string assemblyPath, MapProject project)
        {
            var assembly = context.Open(assemblyPath);
            var types = assembly.GetTypes().OrderBy(type => type.FullName, StringComparer.Ordinal).ToList();

            foreach (var type in types)
            {
                var methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (methods.Any(method => method.Name == "Main"))
                {
                    throw new BuildException($"{MapClasses.Describe(type)}.Main: a map declares no Main; the build writes it");
                }
            }

            var maps = types.Where(IsMapClass).ToList();
            if (maps.Count == 0)
            {
                throw new BuildException($"no map class: declare one class that derives from {MapBaseName}");
            }

            if (maps.Count > 1)
            {
                throw new BuildException("more than one map class: " + string.Join(", ", maps.Select(MapClasses.Describe)));
            }

            var mapType = maps[0];
            var name = MapClasses.Describe(mapType);
            if (mapType.GetConstructor(Type.EmptyTypes) == null)
            {
                throw new BuildException($"{name} needs a public constructor without parameters");
            }

            object map;
            try
            {
                map = Activator.CreateInstance(mapType)!;
            }
            catch (TargetInvocationException wrapped) when (wrapped.InnerException != null)
            {
                throw MapClasses.ConstructionError(wrapped.InnerException, name, project, "map");
            }

            var (slots, teams) = ReadSlots(map, name);
            var (infoSet, infoVersion) = InfoData(project);
            var meleeSetting = SettingOf(map, "MeleeSetting", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map) as bool?;
            return new MapSettings(
                name,
                ReadSetting(map, "Name"),
                ReadSetting(map, "Author"),
                ReadSetting(map, "Description"),
                ReadSetting(map, "RecommendedPlayers"),
                ReadOptionalNumber(map, "DataSetSetting") ?? infoSet,
                ReadOptionalNumber(map, "DataVersionSetting") ?? infoVersion,
                ReadSetting(map, "SaveFolder"),
                ReadSetting(map, "SaveKey"),
                slots,
                teams,
                ((IEnumerable<int>?)SettingOf(map, "Tiles", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map) ?? Enumerable.Empty<int>()).ToList(),
                ReadLoadingScreen(map, name),
                ReadCameraBounds(map),
                ReadOptionalNumber(map, "LightEnvironmentSetting"),
                ReadSoundEnvironment(map, name),
                ReadAmbient(map, "Day"),
                ReadAmbient(map, "Night"),
                ReadCommands(map),
                ReadSetting(map, "MinimapPicture"),
                ReadSetting(map, "CasterDummy"),
                SettingOf(map, "SupportedGraphics").GetValue(map) is { } graphics ? Convert.ToInt32(graphics, CultureInfo.InvariantCulture) : null,
                SettingOf(map, "TerrainDds").GetValue(map) is true,
                SettingOf(map, "MaskedPartlyVisible").GetValue(map) as bool?,
                SettingOf(map, "HudRace").GetValue(map) is { } hud ? Convert.ToInt32(hud, CultureInfo.InvariantCulture) : null,
                SettingOf(map, "CooldownScale").GetValue(map) is float scale ? scale : 1.0f,
                ReadCliffs(map, name),
                SettingOf(map, "KeepPathing").GetValue(map) is true,
                ReadNumber(map, "StockAssets"),
                SettingOf(map, "OrderedDictionaries").GetValue(map) is not false,
                meleeSetting ?? InfoMelee(project),
                meleeSetting.HasValue);
        }

        // The map's Cliffs, a protected list, each read across the load context by its properties.
        private static List<CliffSetting> ReadCliffs(object map, string name)
        {
            var cliffs = new List<CliffSetting>();
            var list = (System.Collections.IEnumerable?)SettingOf(map, "Cliffs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map);
            if (list == null)
            {
                return cliffs;
            }

            foreach (var cliff in list)
            {
                if (cliff == null)
                {
                    throw new BuildException($"{name}.Cliffs holds a null cliff");
                }

                cliffs.Add(new CliffSetting(
                    (float)Value(cliff, "Left")!,
                    (float)Value(cliff, "Bottom")!,
                    (float)Value(cliff, "Right")!,
                    (float)Value(cliff, "Top")!,
                    (int)Value(cliff, "Level")!,
                    (int)Value(cliff, "Tile")!,
                    (bool?)Value(cliff, "Ramp")));
            }

            return cliffs;
        }

        // The map's Commands, an object with one CommandButton property for each button, read across the load context by its properties;
        // only the buttons that set a text, in the order of their names.
        private static List<CommandButtonSetting> ReadCommands(object map)
        {
            var commands = new List<CommandButtonSetting>();
            var texts = SettingOf(map, "Commands").GetValue(map);
            if (texts == null)
            {
                return commands;
            }

            foreach (var button in texts.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).OrderBy(button => button.Name, StringComparer.Ordinal))
            {
                if (button.GetValue(texts) is not { } text)
                {
                    continue;
                }

                var setting = new CommandButtonSetting(
                    button.Name, (string?)Value(text, "Tip"), (string?)Value(text, "Ubertip"), (string?)Value(text, "Hotkey"),
                    (int?)Value(text, "Column"), (int?)Value(text, "Row"), (string?)Value(text, "Art"));
                if (setting.HasText || setting.HasPlace || setting.Art != null)
                {
                    commands.Add(setting);
                }
            }

            return commands;
        }

        // The map's CameraBounds, read across the load context by its properties; null when the map sets none.
        private static CameraBoundsSetting? ReadCameraBounds(object map)
        {
            var bounds = SettingOf(map, "CameraBounds").GetValue(map);
            return bounds == null ? null : new CameraBoundsSetting((float)Value(bounds, "Left")!, (float)Value(bounds, "Bottom")!, (float)Value(bounds, "Right")!, (float)Value(bounds, "Top")!);
        }

        // World Editor's names for the sound environments in the map info; the enum crosses the load context as its number.
        private static readonly string[] SoundEnvironments = { "Default", "Dungeon", "lake", "psychotic" };

        private static string ReadSoundEnvironment(object map, string name)
        {
            if (SettingOf(map, "SoundEnvironmentSetting", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map) is not { } environment)
            {
                return string.Empty;
            }

            var number = Convert.ToInt32(environment, CultureInfo.InvariantCulture);
            return number >= 0 && number < SoundEnvironments.Length
                ? SoundEnvironments[number]
                : throw new BuildException($"{name}.SoundEnvironment is {environment}, which this version of Moonwell does not know; use Default, Dungeon, Lake or Psychotic");
        }

        private static string ReadAmbient(object map, string time)
        {
            var sounds = SettingOf(map, "AmbientSounds").GetValue(map);
            return sounds == null ? string.Empty : (string?)Value(sounds, time) ?? string.Empty;
        }

        // The map's LoadingScreen, read across the load context by its properties; null when the map sets none.
        private static LoadingScreenSetting? ReadLoadingScreen(object map, string name)
        {
            var screen = SettingOf(map, "LoadingScreen").GetValue(map);
            if (screen == null)
            {
                return null;
            }

            var picture = (string?)Value(screen, "Picture");
            if (string.IsNullOrWhiteSpace(picture))
            {
                throw new BuildException($@"{name}.LoadingScreen names no picture; give the path of a PNG or JPG in assets\");
            }

            var texture = Convert.ToInt32(Value(screen, "Texture"), CultureInfo.InvariantCulture);
            if (texture is < LoadingScreens.Blp or > LoadingScreens.Dds)
            {
                throw new BuildException($"{name}.LoadingScreen.Texture is {Value(screen, "Texture")}, which this version of Moonwell does not know; use Blp, Pieces or Dds");
            }

            return new LoadingScreenSetting(picture, (string?)Value(screen, "Title") ?? string.Empty, (string?)Value(screen, "Subtitle") ?? string.Empty, (string?)Value(screen, "Text") ?? string.Empty, texture);
        }

        // The map's Slots, a protected list, each read across the load context by its properties; teams in the order the slots first name them.
        private static (List<SlotSetting> Slots, List<TeamSetting> Teams) ReadSlots(object map, string name)
        {
            var slots = new List<SlotSetting>();
            var teams = new List<TeamSetting>();
            var teamObjects = new List<object>();
            var property = SettingOf(map, "Slots", BindingFlags.Instance | BindingFlags.NonPublic);
            var list = (System.Collections.IEnumerable?)property.GetValue(map);
            if (list == null)
            {
                return (slots, teams);
            }

            foreach (var slot in list)
            {
                if (slot == null)
                {
                    throw new BuildException($"{name}.Slots holds a null slot");
                }

                var number = (int)Value(slot, "Number")!;
                if (number < 0 || number >= PlayableSlots)
                {
                    throw new BuildException($"{name}.Slots: slot {number} is not one a person or a computer plays; slots go from 0 to {PlayableSlots - 1}");
                }

                if (slots.Any(other => other.Number == number))
                {
                    throw new BuildException($"{name}.Slots: slot {number} is set up twice");
                }

                var open = slot.GetType().GetProperty("IsOpen", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(slot) is true;
                if (open)
                {
                    var openStart = Value(slot, "Start");
                    slots.Add(new SlotSetting(number, -1, 0, -1, string.Empty, openStart == null ? (System.Numerics.Vector2?)null : new System.Numerics.Vector2((float)Field(openStart, "X"), (float)Field(openStart, "Y")), true));
                    continue;
                }

                var team = Value(slot, "Team") ?? throw new BuildException($"{name}.Slots: slot {number} has no team");
                var controller = Value(slot, "Controller")!;
                var controllerNumber = Convert.ToInt32(controller, CultureInfo.InvariantCulture);
                if (controllerNumber > Neutral)
                {
                    throw new BuildException($"{name}.Slots: slot {number} cannot be played by {controller}; use User, Computer, Rescuable or Neutral");
                }

                var race = Value(slot, "Race");
                var raceNumber = race == null ? -1 : Convert.ToInt32(race, CultureInfo.InvariantCulture);
                if (raceNumber > NightElf)
                {
                    throw new BuildException($"{name}.Slots: slot {number} cannot play {race}; use Human, Orc, Undead, NightElf, or none for the player's pick");
                }

                var index = teamObjects.IndexOf(team);
                if (index < 0)
                {
                    index = teamObjects.Count;
                    teamObjects.Add(team);
                    teams.Add(new TeamSetting((string)Value(team, "Name")!, (bool)Value(team, "SharedVision")!, (bool)Value(team, "SharedControl")!, (bool)Value(team, "AlliedVictory")!));
                }

                var start = Value(slot, "Start");
                var position = start == null ? (System.Numerics.Vector2?)null : new System.Numerics.Vector2((float)Field(start, "X"), (float)Field(start, "Y"));
                slots.Add(new SlotSetting(number, index, controllerNumber, raceNumber, (string?)Value(slot, "Name") ?? string.Empty, position));
            }

            if (slots.Any(slot => slot.Open) && slots.Any(slot => !slot.Open))
            {
                var fixedOnes = slots.Where(slot => !slot.Open).Select(slot => slot.Number.ToString(CultureInfo.InvariantCulture));
                throw new BuildException($"{name}.Slots: Slots.Open and slots of new Slot(...) are together, which a lobby cannot have: its race, team and computers are picked in the lobby, or fixed by the map, never both (slot {string.Join(", ", fixedOnes)} is fixed); for a lobby write Slots.Open(count) alone, and for fixed slots drop the Slots.Open");
            }

            return (slots, teams);
        }

        private static object? Value(object target, string property)
        {
            return target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public)!.GetValue(target);
        }

        private static object Field(object target, string field)
        {
            return target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public)!.GetValue(target)!;
        }

        private static bool IsMapClass(Type type)
        {
            if (type.IsAbstract)
            {
                return false;
            }

            for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
            {
                if (parent.FullName == MapBaseName)
                {
                    return true;
                }
            }

            return false;
        }

        private static string ReadSetting(object map, string property)
        {
            return (string?)SettingOf(map, property).GetValue(map) ?? string.Empty;
        }

        // A setting the map left null (an enum that crosses the load context as its number); null for none.
        private static int? ReadOptionalNumber(object map, string property)
        {
            return SettingOf(map, property, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(map) is { } value ? Convert.ToInt32(value, CultureInfo.InvariantCulture) : null;
        }

        // The data set and version World Editor saved in the map's info file, as the numbers of Moonwell.DataSet and Moonwell.DataVersion;
        // a map that sets none keeps them (J265). Default and Forsaken Kingdom, World Editor's own, when the map has no info file.
        internal static (int Set, int Version) InfoData(MapProject project)
        {
            War3Net.Build.Info.MapInfo? info;
            try
            {
                info = War3Net.Build.Map.Open(project.MapFolder, War3Net.Build.MapFiles.Info).Info;
            }
            catch (Exception)
            {
                info = null;
            }

            if (info == null)
            {
                return (0, 2);
            }

            var set = info.GameDataSet switch
            {
                War3Net.Build.Info.GameDataSet.Custom => 1,
                War3Net.Build.Info.GameDataSet.Melee => 2,
                _ => 0,
            };
            var version = info.GameDataVersion switch
            {
                War3Net.Build.Info.GameDataVersion.RoC => 0,
                War3Net.Build.Info.GameDataVersion.TFT => 1,
                _ => 2,
            };
            return (set, version);
        }

        // Whether the map's info file has World Editor's melee flag; false when the map has no info file.
        internal static bool InfoMelee(MapProject project)
        {
            try
            {
                return War3Net.Build.Map.Open(project.MapFolder, War3Net.Build.MapFiles.Info).Info?.MapFlags.HasFlag(War3Net.Build.Info.MapFlags.MeleeMap) == true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The enum crosses the load context as its number.
        private static int ReadNumber(object map, string property)
        {
            return Convert.ToInt32(SettingOf(map, property).GetValue(map), CultureInfo.InvariantCulture);
        }

        // Read from the Moonwell.Map base type, so that a property the class hides with new is not asked for.
        private static PropertyInfo SettingOf(object map, string property, BindingFlags flags = BindingFlags.Instance | BindingFlags.Public)
        {
            var baseType = map.GetType().BaseType!;
            while (baseType.FullName != MapBaseName)
            {
                baseType = baseType.BaseType!;
            }

            return baseType.GetProperty(property, flags)!;
        }
    }
}
