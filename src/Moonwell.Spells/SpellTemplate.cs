#if !MOONWELL_LUA
using Moonwell.Objects;
#endif

namespace Moonwell.Spells
{
    /// <summary>
    /// The base of the spell templates (decision 226): a Channel ability whose cast does the template's work. A template sets
    /// Channel's targeting and shows its button, so a map's class adds only its object data (name, icon, hotkey, levels, an Area
    /// of Effect for the targeting circle, a Base Order ID of its own when one unit has two Channel abilities) and its numbers.
    /// By default a template hits living enemies of the caster's player, not an invulnerable unit nor one with Locust, and the unit it is ordered at; Affects and CanHit say otherwise, and OnHit adds to each hit.
    /// </summary>
    public abstract class SpellTemplate : Objects.Creeps.Abilities.Channel
    {
        /// <summary>Makes a template whose button shows, at (0, 2) rather than Channel's (2, 0), Hold Position's place, and whose channel ends with the cast rather than after Channel's 180 s. The object data is set only when the map is built: the game's script has no object fields.</summary>
        protected SpellTemplate()
        {
#if !MOONWELL_LUA
            Default.Options = ChannelFlags.Visible;
            Default.FollowThroughTime = 0.0f;
            Default.ButtonPositionNormalX = 0;
            Default.ButtonPositionNormalY = 2;
#endif
        }

        /// <summary>The damage of each hit, by the cast's level; 0 unless set.</summary>
        [LocalSafe]
        public PerLevel Damage { get; set; } = 0.0f;

        /// <summary>The kind of the damage; magic unless set.</summary>
        [LocalSafe]
        public DamageKind DamageKind { get; set; } = DamageKind.Magic;

        /// <summary>The life each hit gives back to the unit it hits, by the cast's level, after its damage; 0 unless set. With the Moonwell.Damage package started it is the caster's heal, through the package's stages, tagged with this ability; without it the life is added, never past the most.</summary>
        [LocalSafe]
        public PerLevel Heal { get; set; } = 0.0f;

        /// <summary>Whose units the default CanHit takes: Enemies unless set. A template that is cast at a unit (Bolt, Chain) also writes it to the ability's Targets Allowed, so the game refuses an order at a unit of the wrong side before the spell costs anything.</summary>
        [LocalSafe]
        public Affected Affects
        {
            get => affects;
            set
            {
                affects = value;
#if !MOONWELL_LUA
                if (listsTargets)
                {
                    WriteTargets();
                }
#endif
            }
        }

        /// <summary>The side Affects names.</summary>
        internal Affected affects;

#if !MOONWELL_LUA
        /// <summary>Whether the ability's Targets Allowed follows Affects, which the templates cast at a unit make so.</summary>
        internal bool listsTargets;

        /// <summary>Writes Targets Allowed from Affects: living or not-invulnerable ground, air and structures of the side, with Neutral Passive's units on the enemy side, as the game's Storm Bolt takes them.</summary>
        internal void WriteTargets()
        {
            var list = Targets.Air | Targets.Ground | Targets.Structure | Targets.Vulnerable;
            if (affects == Affected.Enemies)
            {
                list |= Targets.Enemies | Targets.Neutral;
            }
            else if (affects == Affected.Allies)
            {
                list |= Targets.Player | Targets.Allies | Targets.Self;
            }

            Default.TargetsAllowed = list;
        }
#endif

        /// <summary>Whether the cast hits a unit, unless overridden: the unit the cast is ordered at, and otherwise a living unit of a side Affects names (the caster's player's enemies unless set) that is not invulnerable and has no Locust, as the game's own spells take. Neutral Passive's units are left out as that player is no enemy and no ally. A unit this refuses is not hit, though the ordered cast has taken its mana.</summary>
        public virtual bool CanHit(Cast cast, Unit target)
        {
            return target.IsAlive && !target.IsInvulnerable && !target.HasAbility(LocustId) && (target == cast.Target || Takes(cast.Caster.Owner, target.Owner));
        }

        /// <summary>Whether Affects takes a unit of a player, for the player of the caster.</summary>
        private bool Takes(Player caster, Player owner)
        {
            if (affects == Affected.Everyone)
            {
                return true;
            }

            if (affects == Affected.Enemies)
            {
                return caster.IsEnemy(owner);
            }

            return caster == owner || (caster.IsAlly(owner) && owner != Player.NeutralPassive);
        }

        /// <summary>Locust, Aloc, which keeps a unit out of the game's spells.</summary>
        private const int LocustId = 0x416C6F63;

        /// <summary>Runs for each unit the cast hits, after its damage.</summary>
        public virtual void OnHit(Cast cast, Unit target)
        {
        }

        /// <summary>Hits a unit, for a template of the map's own that sends out its own hits: the damage, from the caster, with this ability as the hit's tag, then the heal, then OnHit. Both are at the cast's level, times scale (a share of them, 1 for all); area marks the damage as an area's, as the templates that hit everything in a radius or a line do.</summary>
        /// <param name="cast">The cast.</param>
        /// <param name="target">The unit hit.</param>
        /// <param name="scale">The share of the damage and the heal.</param>
        /// <param name="area">Whether the hit is one of a hit on everything in an area.</param>
        protected void Hit(Cast cast, Unit target, float scale = 1.0f, bool area = false)
        {
            var damage = Damage.At(cast.Level) * scale;
            if (damage > 0.0f)
            {
                cast.Caster.Damage(target, damage, DamageKind, tag: this, area: area);
            }

            var heal = Heal.At(cast.Level) * scale;
            if (heal > 0.0f)
            {
                if (Events.HealDealer != null)
                {
                    Events.HealDealer(cast.Caster, target, heal, this);
                }
                else if (target.IsAlive)
                {
                    var room = target.MaxLife - target.Life;
                    target.Life += heal < room ? heal : room;
                }
            }

            OnHit(cast, target);
        }

        /// <summary>Whether a unit is the cast's caster and not the unit the cast is ordered at: what a template that travels away from the caster, or carries it, leaves out.</summary>
        internal static bool IsCasterOnly(Cast cast, Unit unit)
        {
            return unit == cast.Caster && unit != cast.Target;
        }

        /// <summary>Hits every unit the cast can hit within a radius of a place; the caster is left out when leavesCaster says so, unless the cast is ordered at it.</summary>
        internal void HitAround(Cast cast, float x, float y, float radius, bool leavesCaster = false)
        {
            var found = Find.InRange<Unit>(x, y, radius, unit => !(leavesCaster && IsCasterOnly(cast, unit)) && CanHit(cast, unit));
            for (var i = 0; i < found.Count; i++)
            {
                Hit(cast, found[i], 1.0f, true);
            }
        }

        /// <summary>The angle from the caster to a place, in degrees.</summary>
        internal static float AngleTo(Unit caster, float x, float y)
        {
            return (float)(System.Math.Atan2(y - caster.Y, x - caster.X) * 180.0 / System.Math.PI);
        }

        /// <summary>The distance from the caster to a place.</summary>
        internal static float DistanceTo(Unit caster, float x, float y)
        {
            var dx = x - caster.X;
            var dy = y - caster.Y;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
