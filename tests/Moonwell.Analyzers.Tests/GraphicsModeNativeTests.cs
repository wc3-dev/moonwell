namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0002 for the natives whose answer comes from data the game keeps for each graphics mode or language: the icons, the
/// string fields, and the unit real fields of scale, run and walk speed and selection scale (seen 12-13, 3.0.1.24371).
/// </summary>
public class GraphicsModeNativeTests
{
    [Fact]
    public void icons_differ_by_graphics_mode_and_are_mw0002_outside_local_for()
    {
        var found = MapCode.Check("""
            item it = null!;
            var a = Natives.BlzGetAbilityIcon(1);
            var b = Natives.BlzGetAbilityActivatedIcon(1);
            var c = Natives.BlzGetItemIconPath(it);
            Local.For(p, () => { var d = Natives.BlzGetAbilityIcon(1); });
            """);

        Assert.Equal(new[]
        {
            "MW0002: Natives.BlzGetAbilityIcon(1)",
            "MW0002: Natives.BlzGetAbilityActivatedIcon(1)",
            "MW0002: Natives.BlzGetItemIconPath(it)",
        }, found);
    }

    [Fact]
    public void string_fields_are_mw0002_outside_local_for()
    {
        var found = MapCode.Check("""
            item it = null!;
            var a = Natives.BlzGetUnitStringField(u, Natives.UNIT_SF_NAME);
            var b = Natives.BlzGetItemStringField(it, Natives.ITEM_SF_MODEL_USED);
            var c = Natives.BlzGetUnitWeaponStringField(u, Natives.UNIT_WEAPON_SF_ATTACK_PROJECTILE_ART, 0);
            Local.For(p, () => { var d = Natives.BlzGetUnitStringField(u, Natives.UNIT_SF_NAME); });
            """);

        Assert.Equal(new[]
        {
            "MW0002: Natives.BlzGetUnitStringField(u, Natives.UNIT_SF_NAME)",
            "MW0002: Natives.BlzGetItemStringField(it, Natives.ITEM_SF_MODEL_USED)",
            "MW0002: Natives.BlzGetUnitWeaponStringField(u, Natives.UNIT_WEAPON_SF_ATTACK_PROJECTILE_ART, 0)",
        }, found);
    }

    [Fact]
    public void only_the_unit_real_fields_that_differ_are_mw0002_and_so_is_a_field_the_analyzer_cannot_see()
    {
        var found = MapCode.Check("""
            var scale = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_SCALING_VALUE);
            var run = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_ANIMATION_RUN_SPEED);
            var walk = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_ANIMATION_WALK_SPEED);
            var selection = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_SELECTION_SCALE);
            var cast = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_CAST_POINT);
            var regen = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_HIT_POINTS_REGENERATION_RATE);
            var field = Natives.UNIT_RF_CAST_POINT;
            var unseen = Natives.BlzGetUnitRealField(u, field);
            var made = Natives.BlzGetUnitRealField(u, Natives.ConvertUnitRealField(0x75736361));
            Local.For(p, () => { var inside = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_SCALING_VALUE); });
            """);

        Assert.Equal(new[]
        {
            "MW0002: Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_SCALING_VALUE)",
            "MW0002: Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_ANIMATION_RUN_SPEED)",
            "MW0002: Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_ANIMATION_WALK_SPEED)",
            "MW0002: Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_SELECTION_SCALE)",
            "MW0002: Natives.BlzGetUnitRealField(u, field)",
            "MW0002: Natives.BlzGetUnitRealField(u, Natives.ConvertUnitRealField(0x75736361))",
        }, found);
    }

    [Fact]
    public void a_scale_read_that_decides_a_change_is_followed_in_moonwells_own_code_and_a_cast_point_is_not()
    {
        var report = OwnCode.CheckPiece("""
            namespace Moonwell.Piece
            {
                public static class Looks
                {
                    internal static void Scale(unit who)
                    {
                        if (Natives.BlzGetUnitRealField(who, Natives.UNIT_RF_SCALING_VALUE) > 1.0f)
                        {
                            Natives.CreateTimer();
                        }
                    }

                    internal static void CastPoint(unit who)
                    {
                        if (Natives.BlzGetUnitRealField(who, Natives.UNIT_RF_CAST_POINT) > 1.0f)
                        {
                            Natives.CreateTimer();
                        }
                    }
                }
            }
            """);

        Assert.Equal(new[] { "Piece.cs:7: Looks.Scale branches on Natives.BlzGetUnitRealField(who, Natives.UNIT_RF_SCALING_VALUE), read on this machine, and one side: CreateTimer creates a handle" }, report.Faults);
    }

    [Fact]
    public void the_message_says_which_fields_differ_for_a_real_field()
    {
        var message = MapCode.Message("var scale = Natives.BlzGetUnitRealField(u, Natives.UNIT_RF_SCALING_VALUE);");

        Assert.Contains("scale, run speed, walk speed and selection scale", message);
    }
}
