using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using Moonwell.MapFiles;
using War3Net.Build.Common;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;

namespace Moonwell.Build
{
    /// <summary>
    /// Writes the map class's slots and teams into the map's info file, war3map.w3i, in place of World Editor's players and
    /// forces: the lobby reads them there, and the script's config sets them up from them (decision 198).
    /// </summary>
    public static class MapSetup
    {
        // Moonwell.Race 0 to 3 as the info file's races.
        private static readonly PlayerRace[] Races = { PlayerRace.Human, PlayerRace.Orc, PlayerRace.Undead, PlayerRace.NightElf };

        // Moonwell.Controller 0 to 3 as the info file's controllers.
        private static readonly PlayerController[] Controllers = { PlayerController.User, PlayerController.Computer, PlayerController.Rescuable, PlayerController.Neutral };

        /// <summary>Replaces the map's players and forces with the settings' slots and teams, with fixed player settings; does nothing when the map class sets up no slot.</summary>
        /// <param name="map">The opened map, with its info file and its placed units.</param>
        /// <param name="settings">The map class's settings.</param>
        /// <param name="log">The build log; a slot with no start, in code or placed in World Editor, is noted in it, and one with both in different places.</param>
        /// <param name="mapName">The map folder's name, for the note.</param>
        public static void Apply(War3Net.Build.Map map, MapSettings settings, TextWriter log, string mapName = "map")
        {
            var slots = settings.Slots;
            var teams = settings.Teams;
            if (slots == null || slots.Count == 0 || teams == null)
            {
                return;
            }

            // Teams are told apart by the object, not by the name: two made with one name are two teams, whose players are enemies.
            foreach (var same in teams.Select((team, index) => (team.Name, Index: index)).GroupBy(team => team.Name, StringComparer.Ordinal).Where(group => group.Count() > 1))
            {
                var held = string.Join(", and ", same.Select(team => (slots.Count(slot => slot.Team == team.Index) == 1 ? "slot " : "slots ")
                    + string.Join(", ", slots.Where(slot => slot.Team == team.Index).Select(slot => slot.Number.ToString(CultureInfo.InvariantCulture)))));
                log.WriteLine($"note: {same.Count()} teams are named \"{same.Key}\": {held}, one each. Players of different teams are enemies; for allies, make the team once, as a static field, and give it to all their slots");
            }

            var info = map.Info!;
            var starts = new Dictionary<int, Vector2>();
            foreach (var placed in map.Units?.Units ?? new List<War3Net.Build.Widget.UnitData>())
            {
                if (placed.IsPlayerStartLocation() && !starts.ContainsKey(placed.OwnerId))
                {
                    starts[placed.OwnerId] = new Vector2(placed.Position.X, placed.Position.Y);
                }
            }

            var middle = (info.CameraBounds.BottomLeft + info.CameraBounds.TopRight) / 2f;
            var open = slots.Any(slot => slot.Open);
            info.Players.Clear();
            foreach (var slot in slots.OrderBy(slot => slot.Number))
            {
                var placed = starts.TryGetValue(slot.Number, out var start);
                if (slot.Start is { } code)
                {
                    if (placed && start != code)
                    {
                        log.WriteLine($"note: slot {slot.Number} has a start in code and a start location for Player {slot.Number + 1} elsewhere in {mapName}\\; it starts at the code's");
                    }

                    if (open && (code.X < info.CameraBounds.BottomLeft.X || code.X > info.CameraBounds.TopRight.X || code.Y < info.CameraBounds.BottomLeft.Y || code.Y > info.CameraBounds.TopRight.Y))
                    {
                        throw new BuildException($"{settings.TypeName}.Slots: slot {slot.Number}'s start ({code.X}, {code.Y}) lies outside the map's playable area, from ({info.CameraBounds.BottomLeft.X}, {info.CameraBounds.BottomLeft.Y}) to ({info.CameraBounds.TopRight.X}, {info.CameraBounds.TopRight.Y}); give a start inside it");
                    }

                    start = code;
                }
                else if (!placed)
                {
                    start = middle;
                    log.WriteLine($"note: slot {slot.Number} has no start location in {mapName}\\, so it starts in the map's middle; place one for Player {slot.Number + 1} in World Editor");
                }

                if (slot.Open)
                {
                    // As World Editor writes a melee map's players: a person in each, whose race, colour and start the lobby takes, so the
                    // start is a default, not a fixed one; the race stays selectable, where World Editor's own list the four races in turn.
                    info.Players.Add(new PlayerData
                    {
                        Id = slot.Number,
                        Controller = PlayerController.User,
                        Race = PlayerRace.Selectable,
                        Flags = 0,
                        Name = "Player " + (slot.Number + 1),
                        StartPosition = start,
                        AllyLowPriorityFlags = new Bitmask32(0),
                        AllyHighPriorityFlags = new Bitmask32(0),
                        EnemyLowPriorityFlags = new Bitmask32(0),
                        EnemyHighPriorityFlags = new Bitmask32(0),
                    });
                    continue;
                }

                info.Players.Add(new PlayerData
                {
                    Id = slot.Number,
                    Controller = Controllers[slot.Controller],
                    Race = slot.Race < 0 ? PlayerRace.Selectable : Races[slot.Race],
                    Flags = slot.Race < 0 ? PlayerFlags.FixedStartPosition | PlayerFlags.RaceSelectable : PlayerFlags.FixedStartPosition,
                    Name = slot.Name.Length > 0 ? slot.Name : "Player " + (slot.Number + 1),
                    StartPosition = start,
                    AllyLowPriorityFlags = new Bitmask32(0),
                    AllyHighPriorityFlags = new Bitmask32(0),
                    EnemyLowPriorityFlags = new Bitmask32(0),
                    EnemyHighPriorityFlags = new Bitmask32(0),
                });
            }

            info.Forces.Clear();
            if (open)
            {
                // As World Editor's melee maps have them: teammates the lobby puts together take the starts next to each other, so each
                // start names the others about as near as its nearest (4 starts in a square: the two beside it, not the one across).
                foreach (var player in info.Players)
                {
                    var distances = info.Players.Where(other => other.Id != player.Id).Select(other => (other.Id, Distance: Vector2.Distance(player.StartPosition, other.StartPosition))).ToList();
                    if (distances.Count == 0 || distances.Min(one => one.Distance) <= 0f)
                    {
                        continue;
                    }

                    var nearest = distances.Min(one => one.Distance);
                    player.AllyHighPriorityFlags = new Bitmask32(distances.Where(one => one.Distance <= nearest * 1.25f).Aggregate(0, (members, one) => members | (1 << one.Id)));
                }

                if (info.Players.Any(player => (int)player.AllyHighPriorityFlags != 0))
                {
                    info.MapFlags |= MapFlags.ModifyAllyPriorities;
                }

                // One force of everyone and neither flag: the lobby makes the teams, and each player is an enemy of the others until it does.
                info.Forces.Add(new ForceData { Name = "Force 1", Flags = 0, Players = new Bitmask32(slots.Aggregate(0, (members, slot) => members | (1 << slot.Number))) });
                info.MapFlags &= ~(MapFlags.UseCustomForces | MapFlags.FixedPlayerSettingsForCustomForces);
                return;
            }

            for (var index = 0; index < teams.Count; index++)
            {
                var team = teams[index];
                var flags = ForceFlags.Allied;
                if (team.SharedVision)
                {
                    flags |= ForceFlags.ShareVision;
                }

                if (team.SharedControl)
                {
                    flags |= ForceFlags.ShareUnitControl;
                }

                if (team.AlliedVictory)
                {
                    flags |= ForceFlags.AlliedVictory;
                }

                var members = 0;
                foreach (var slot in slots.Where(slot => slot.Team == index))
                {
                    members |= 1 << slot.Number;
                }

                info.Forces.Add(new ForceData { Name = team.Name, Flags = flags, Players = new Bitmask32(members) });
            }

            info.MapFlags |= MapFlags.UseCustomForces | MapFlags.FixedPlayerSettingsForCustomForces;
        }

        /// <summary>Sets or clears the info file's melee flag as the map class says, and notes what the game does with it; does nothing when the class sets none.</summary>
        /// <param name="info">The map's info file.</param>
        /// <param name="settings">The map class's settings.</param>
        /// <param name="log">The build log.</param>
        public static void ApplyMelee(MapInfo info, MapSettings settings, TextWriter log)
        {
            if (!settings.MeleeSet)
            {
                return;
            }

            var had = info.MapFlags.HasFlag(MapFlags.MeleeMap);
            info.MapFlags = settings.Melee ? info.MapFlags | MapFlags.MeleeMap : info.MapFlags & ~MapFlags.MeleeMap;
            if (settings.Melee)
            {
                log.WriteLine($"note: the melee flag is set{(had ? "" : ", where World Editor's file has none")}: the game reads the data set Default as Melee, so the Melee tables' values apply{(settings.DataSet == 0 ? "" : " (the map's own data set " + (settings.DataSet == 1 ? "Custom" : "Melee") + " is read as it is)")}");
            }
            else if (had)
            {
                log.WriteLine("note: the melee flag World Editor set is cleared: the game reads the data set Default as Default, not as Melee");
            }
        }

        /// <summary>
        /// Adds the tiles the map class declares and war3map.w3e does not list to the end of the map's tile list, in the class's
        /// order, so the game draws them; the w3e's own tiles keep their places, so no painted corner changes (decision 283). A
        /// list it adds to is marked custom, which Reforged graphics need to draw a tile of another tileset.
        /// </summary>
        /// <param name="map">The opened map, with its ground.</param>
        /// <param name="settings">The map class's settings.</param>
        /// <param name="mapName">The map folder's name, for the errors.</param>
        /// <exception cref="BuildException">A declared number is no ground tile, or the list would pass the game's limit.</exception>
        public static void ApplyTiles(War3Net.Build.Map map, MapSettings settings, string mapName = "map")
        {
            var declared = settings.Tiles;
            if (declared == null || declared.Count == 0)
            {
                return;
            }

            var ground = map.Environment ?? throw new BuildException($@"{settings.TypeName}.Tiles: the map has no {mapName}\war3map.w3e to add them to");
            var types = ground.TerrainTypes;
            var had = types.Count;
            foreach (var id in declared)
            {
                // A Tile constant is the id as the game's scripts read it, its first letter highest; the w3e's lowest.
                var type = (TerrainType)BinaryPrimitives.ReverseEndianness(id);
                if (!Enum.IsDefined(type))
                {
                    throw new BuildException($"{settings.TypeName}.Tiles: {id} is no ground tile; use the Tile constants");
                }

                if (!types.Contains(type))
                {
                    types.Add(type);
                }
            }

            // A corner keeps its tile's place in the list in 6 bits since format 12 (patch 2.0.3), in 4 before; the game draws
            // the 64th (probe, 11-13).
            var limit = ground.FormatVersion >= MapEnvironmentFormatVersion.v12 ? 64 : 16;
            if (types.Count > limit)
            {
                var added = string.Join(", ", types.Skip(had).Select(type => Rawcodes.TextOf((int)type)));
                throw new BuildException(
                    $@"{settings.TypeName}.Tiles: the map's tile list would hold {types.Count} tiles, past the {limit} its w3e format holds: {had} from {mapName}\war3map.w3e and {types.Count - had} declared ({added}); declare fewer, or remove tiles the map does not use in World Editor");
            }

            // A list the build added to is marked custom, as World Editor marks one it changed: Reforged graphics draw a listed
            // tile of another tileset as the map's own ground unless the list is (Lordaeron Winter snow on a Lordaeron Summer
            // map drawn as dirt, and Summer grass on a Winter map as winter ground), and draw them all with the mark; classic
            // graphics draw them either way (3.0.1.24371, seen 12-02).
            if (types.Count > had)
            {
                ground.IsCustomTileset = true;
            }
        }
    }
}
