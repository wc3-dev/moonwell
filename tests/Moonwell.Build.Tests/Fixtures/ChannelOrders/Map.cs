using Moonwell;
using Moonwell.Objects;
using Moonwell.Spells;

namespace ChannelOrdersFixture
{
    /// <summary>A map with two Channel classes that set no base order and one that sets its own.</summary>
    public sealed class ChannelOrdersMap : Map
    {
        public ChannelOrdersMap()
        {
            Name = "ChannelOrders";
            Components.Add(new Hands());
        }
    }

    /// <summary>Uses a Sorceress (her own spells include Invisibility) and an Archmage (Water Elemental), so their orders are the map's unit types'.</summary>
    public sealed class Hands : GameComponent
    {
        public override void OnGameStart()
        {
            Unit.Create<Human.Units.Sorceress>(Player.One, 0f, 0f, Game.Instance);
            Unit.Create<Human.Units.Archmage>(Player.One, 100f, 0f, Game.Instance);
        }
    }

    [ObjectId("A0C1")]
    public sealed class Ripple : Wave
    {
        public Ripple()
        {
            Default.Name = "Ripple";
            Default.BaseOrderID = "blizzard";
        }
    }

    [ObjectId("A0C2")]
    public sealed class Swell : Wave
    {
        public Swell()
        {
            Default.Name = "Swell";
        }
    }

    [ObjectId("A0C3")]
    public sealed class Surge : Dash
    {
        public Surge()
        {
            Default.Name = "Surge";
        }
    }

    [ObjectId("A0C4")]
    public sealed class Plain : Creeps.Abilities.Channel
    {
        public Plain()
        {
            Default.Name = "Plain";
            Default.BaseOrderID = "channel";
        }
    }

    /// <summary>Its name's hash falls on "invisibility", which the Sorceress has as an order of her own.</summary>
    [ObjectId("A0C5")]
    public sealed class Shroudward : Wave
    {
        public Shroudward()
        {
            Default.Name = "Shroudward";
        }
    }

    /// <summary>Its name's hash falls on "waterelemental", which the Archmage has as an order of his own.</summary>
    [ObjectId("A0C6")]
    public sealed class Veils : Dash
    {
        public Veils()
        {
            Default.Name = "Veils";
        }
    }
}
