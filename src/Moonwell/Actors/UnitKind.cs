namespace Moonwell
{
    /// <summary>A kind of unit as the game's IsUnitType reads it, from the type's object data (a building, its classification) or added in play (a summon); Unit's Is... properties read them, and a test gives one to a fake world's unit with MakeKind.</summary>
    public enum UnitKind
    {
        /// <summary>A building (UNIT_TYPE_STRUCTURE): the object data's IsABuilding.</summary>
        Structure = 0,

        /// <summary>A worker (UNIT_TYPE_PEON): the classification Worker.</summary>
        Worker = 1,

        /// <summary>A town hall (UNIT_TYPE_TOWNHALL): the classification TownHall.</summary>
        TownHall = 2,

        /// <summary>A summon (UNIT_TYPE_SUMMONED): the classification Summoned, or given in play by a summoning, Unit.Summon or a timed life.</summary>
        Summoned = 3,

        /// <summary>A mechanical unit (UNIT_TYPE_MECHANICAL): the classification Mechanical.</summary>
        Mechanical = 4,

        /// <summary>An undead unit (UNIT_TYPE_UNDEAD): the classification Undead.</summary>
        Undead = 5,

        /// <summary>An ancient (UNIT_TYPE_ANCIENT): the classification Ancient.</summary>
        Ancient = 6,

        /// <summary>A giant (UNIT_TYPE_GIANT): the classification Giant.</summary>
        Giant = 7,

        /// <summary>A tauren (UNIT_TYPE_TAUREN): the classification Tauren.</summary>
        Tauren = 8,

        /// <summary>A suicidal unit, a sapper (UNIT_TYPE_SAPPER): the classification Suicidal.</summary>
        Suicidal = 9,

        /// <summary>A ranged attacker (UNIT_TYPE_RANGED_ATTACKER), as the game reads its attack; a simulation reads its type's first attack's weapon type, any but Normal.</summary>
        Ranged = 10,

        /// <summary>A melee attacker (UNIT_TYPE_MELEE_ATTACKER), as the game reads its attack; a simulation reads its type's first enabled attack's weapon type, Normal, so a unit with no enabled attack is neither melee nor ranged.</summary>
        Melee = 11,

        /// <summary>A unit that attacks ground (UNIT_TYPE_ATTACKS_GROUND), as the game reads its attacks; a simulation reads whether an enabled attack's targets allow Ground.</summary>
        AttacksGround = 12,

        /// <summary>A unit that attacks air (UNIT_TYPE_ATTACKS_FLYING), as the game reads its attacks; a simulation reads whether an enabled attack's targets allow Air.</summary>
        AttacksAir = 13,
    }
}
