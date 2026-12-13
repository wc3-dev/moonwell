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
}
