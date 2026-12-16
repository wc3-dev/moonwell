using System.Numerics;
using War3Net.Build;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.Build.Widget;
using War3Net.Common.Extensions;

namespace Moonwell.Tool
{
    /// <summary>
    /// The ground of <c>moonwell new --melee</c>: four starts at the corners of a square round the map's middle, each with a gold
    /// mine toward the middle and an arc of trees round its far side, the same for each start turned a quarter and mirrored on
    /// the diagonal, so that no start has more than the others. Written into the files of the template's map, which has the
    /// ground, over the start location the template places, with the minimap's icons for them.
    /// </summary>
    internal static class MeleeGround
    {
        // Where the starts are from the middle, as a part of the playable area's half side.
        private const float StartPart = 0.5f;

        // The mine's distance from its start toward the middle: the hall stands close enough to it for the workers' walk to be short.
        private const float MineDistance = 640f;

        // The trees' two rings round a start, and the angles each side of the outward diagonal they stand on.
        private static readonly float[] Radii = { 900f, 1040f };

        private const int Steps = 8;

        private const float Step = 10f;

        // Gold in a mine, as the game's own melee maps have it; Summer Tree Wall, a tree of the template's tileset.
        private const int Gold = 12500;

        private const string Tree = "LTlt";

        /// <summary>Writes the units, trees and minimap icons into the map folder.</summary>
        /// <param name="mapFolder">The project's <c>map.w3x</c> folder.</param>
        /// <returns>The four starts, in slot order.</returns>
        public static IReadOnlyList<Vector2> Write(string mapFolder)
        {
            MapInfo info;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(mapFolder, MapInfo.FileName))))
            {
                info = reader.ReadMapInfo();
            }

            var low = info.CameraBounds.BottomLeft;
            var high = info.CameraBounds.TopRight;
            var middle = (low + high) / 2f;
            var half = Math.Min(high.X - low.X, high.Y - low.Y) / 2f;
            var corner = Snap(half * StartPart, 128f);

            // The first start is the upper left, then the others a quarter turn on each, as the game numbers the corners it draws.
            var starts = new List<Vector2>();
            var signs = new[] { new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1) };
            foreach (var sign in signs)
            {
                starts.Add(middle + (sign * corner));
            }

            var skins = info.GameVersion is { } version && version >= new Version(1, 32);
            var passive = skins ? 27 : 15;
            MapUnits units;
            UnitData made;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(mapFolder, MapUnits.FileName))))
            {
                units = reader.ReadMapUnits();
                // The start location the template places: what World Editor writes of a unit's random data is copied from it, as a unit
                // without it is read by the game (and by the build) as an item.
                made = units.Units[0];
                units.Units.Clear();
            }

            var doodads = new MapDoodads(MapWidgetsFormatVersion.v8, MapWidgetsSubVersion.v11, skins);
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(mapFolder, MapDoodads.FileName))))
            {
                doodads = reader.ReadMapDoodads();
                doodads.UseNewFormat = skins;
                doodads.Doodads.Clear();
            }

            for (var i = 0; i < starts.Count; i++)
            {
                var start = starts[i];
                var toward = Vector2.Normalize(middle - start);
                var outward = -toward;
                units.Units.Add(Unit(made, "sloc", i, start, units.Units.Count, 0));

                var mine = new Vector2(Snap(start.X + (toward.X * MineDistance), 64f), Snap(start.Y + (toward.Y * MineDistance), 64f));
                units.Units.Add(Unit(made, "ngol", passive, mine, units.Units.Count, Gold));

                var heading = MathF.Atan2(outward.Y, outward.X);
                foreach (var radius in Radii)
                {
                    for (var step = -Steps; step <= Steps; step++)
                    {
                        var angle = heading + (step * Step * MathF.PI / 180f);
                        var at = new Vector2(Snap(start.X + (MathF.Cos(angle) * radius), 32f), Snap(start.Y + (MathF.Sin(angle) * radius), 32f));
                        doodads.Doodads.Add(new DoodadData
                        {
                            TypeId = Tree.FromRawcode(),
                            SkinId = skins ? Tree.FromRawcode() : 0,
                            Position = new Vector3(at.X, at.Y, 0f),
                            Rotation = (doodads.Doodads.Count % 8) * MathF.PI / 4f,
                            Scale = Vector3.One,
                            State = DoodadState.Normal,
                            Life = 100,
                            MapItemTableId = -1,
                            CreationNumber = doodads.Doodads.Count,
                        });
                    }
                }
            }

            Replace(Path.Combine(mapFolder, MapUnits.FileName), writer => writer.Write(units));
            Replace(Path.Combine(mapFolder, MapDoodads.FileName), writer => writer.Write(doodads));

            MapEnvironment ground;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(mapFolder, MapEnvironment.FileName))))
            {
                ground = reader.ReadMapEnvironment();
            }

            var icons = MapFactory.PreviewIcons(info, ground, units);
            Replace(Path.Combine(mapFolder, MapPreviewIcons.FileName), writer => writer.Write(icons));
            return starts;
        }

        private static UnitData Unit(UnitData made, string type, int owner, Vector2 at, int number, int gold)
        {
            return new UnitData
            {
                TypeId = type.FromRawcode(),
                SkinId = type.FromRawcode(),
                Position = new Vector3(at.X, at.Y, 0f),
                Rotation = 3f * MathF.PI / 2f,
                Scale = Vector3.One,
                Flags = 2,
                OwnerId = owner,
                HP = gold > 0 ? -1 : 0,
                GoldAmount = gold,
                TargetAcquisition = gold > 0 ? -1f : 0f,
                HeroLevel = gold > 0 ? 1 : 0,
                RandomData = made.RandomData,
                CustomPlayerColorId = -1,
                WaygateDestinationRegionId = -1,
                CreationNumber = number,
            };
        }

        private static float Snap(float value, float grid)
        {
            return MathF.Round(value / grid) * grid;
        }

        private static void Replace(string path, Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
            {
                write(writer);
            }

            File.WriteAllBytes(path, stream.ToArray());
        }
    }
}
