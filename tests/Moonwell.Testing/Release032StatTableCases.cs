using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for J507 in release/0.32.0: a per-type stat table applied at run time, with no class declared for any type.</summary>
    public static class Release032StatTableCases
    {
        /// <summary>SetBases gives each type of a table its base, as a SetBase for each: a map's own stat on a plain unit, a game stat the game gets as the unit comes in, a type not in the table untouched, and the last row of a type wins. 598 rows are the one call.</summary>
        public static void SetBasesTable(FakeWorld world)
        {
            var skill = new Stat("Table skill", 3.0f);
            var table = new Dictionary<int, float>();
            for (var i = 0; i < 598; i++)
            {
                table[ObjectTypes.FourCC("h" + (i / 100) + (i / 10 % 10) + (i % 10))] = 10.0f + i;
            }

            skill.SetBases(table);
            var first = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000")))!;
            var last = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h597")))!;
            var outside = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h598")))!;
            Expect.Near(10.0f, first.GetBase(skill), "the first row");
            Expect.Near(607.0f, last.GetBase(skill), "the last row");
            Expect.Near(3.0f, outside.GetBase(skill), "a type not in the table keeps the stat's own base");

            skill.SetBases(new[] { ObjectTypes.FourCC("h000"), ObjectTypes.FourCC("h000") }, new[] { 1.0f, 2.0f });
            Expect.Near(2.0f, first.GetBase(skill), "two lists, the last of a type taken");
            Expect.Throws<System.ArgumentException>(() => skill.SetBases(new[] { 1 }, new float[0]), "lists of different lengths");

            Stat.MaxMana.SetBases(new[] { ObjectTypes.FourCC("hkni") }, new[] { 400.0f });
            var knight = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hkni")))!;
            Expect.Near(400.0f, world.MaxManaOf(knight.Handle), "a game stat reaches the game as the unit comes in");
        }

        /// <summary>A per-type base follows a morph: once the sweep notices the new type, a unit's own stat reads the new type's row, a game stat is put in the game from it, and the change is announced; a type with no row leaves the stat at its own base.</summary>
        public static void TypeBasesFollowMorph(FakeWorld world)
        {
            var rage = new Stat("Morph rage", 1.0f);
            var foot = ObjectTypes.FourCC("hfoo");
            var knight = ObjectTypes.FourCC("hkni");
            var peasant = ObjectTypes.FourCC("hpea");
            rage.SetBases(new[] { foot, knight }, new[] { 10.0f, 30.0f });
            Stat.MaxMana.SetBases(new[] { foot, knight }, new[] { 100.0f, 400.0f });

            var unit = Unit.Of(world.NewUnit(foot))!;
            Expect.Near(10.0f, unit.GetBase(rage), "the type it came in as");
            Expect.Near(100.0f, world.MaxManaOf(unit.Handle), "the game stat from the first row");

            world.MorphUnit(unit.Handle, knight);
            world.Advance(0.3f);
            Expect.Near(30.0f, unit.GetBase(rage), "the new type's row after the morph");
            Expect.Near(30.0f, unit.Get(rage), "the total too");
            Expect.Near(400.0f, world.MaxManaOf(unit.Handle), "the game stat from the new row");

            world.MorphUnit(unit.Handle, peasant);
            world.Advance(0.3f);
            Expect.Near(1.0f, unit.GetBase(rage), "a type with no row takes the stat's own base");

            world.MorphUnit(unit.Handle, foot);
            world.Advance(0.3f);
            Expect.Near(10.0f, unit.GetBase(rage), "and back to the first row");
            Expect.Near(100.0f, world.MaxManaOf(unit.Handle), "the game stat back");

            unit.SetBase(rage, 77.0f);
            world.MorphUnit(unit.Handle, knight);
            world.Advance(0.3f);
            Expect.Near(77.0f, unit.GetBase(rage), "the unit's own base outranks a type's, through the morph");
        }
    }
}
