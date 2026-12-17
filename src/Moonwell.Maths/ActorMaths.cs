namespace Moonwell
{
    /// <summary>
    /// Vector methods on units, items, destructables, special effects and players, from the maths package. Position is a method, not a property, as the package can
    /// add only methods. Distances and angles are worked out from the floats, with no vector made. Angles are in degrees.
    /// </summary>
    public static class ActorMaths
    {
        /// <summary>The unit's place (its X and Y).</summary>
        [LocalSafe]
        public static Vector2 Position(this Unit unit)
        {
            return new Vector2(unit.X, unit.Y);
        }

        /// <summary>Puts the unit at a place at once through the game's pathing, as Unit.Teleport(x, y): the game finds a free spot, and the unit's order ends.</summary>
        public static void Teleport(this Unit unit, Vector2 place)
        {
            unit.Teleport(place.X, place.Y);
        }

        /// <summary>Gives the unit an order to a place, as Unit.OrderAt(order, x, y), and returns the game's answer.</summary>
        public static bool OrderAt(this Unit unit, string order, Vector2 place)
        {
            return unit.OrderAt(order, place.X, place.Y);
        }

        /// <summary>Creates a unit of a registered class for the player at a place, as Unit.Create&lt;T&gt;(owner, x, y, scope, facing). It is a method of the owner, as the package can add no static method to Unit.</summary>
        public static T CreateUnit<T>(this Player owner, Vector2 place, Scope scope, float facing = Unit.DefaultFacing)
            where T : Unit
        {
            return Unit.Create<T>(owner, place.X, place.Y, scope, facing);
        }

        /// <summary>Creates a unit of a type by id for the player at a place, as Unit.Create(typeId, owner, x, y, scope, facing).</summary>
        public static Unit CreateUnit(this Player owner, int typeId, Vector2 place, Scope scope, float facing = Unit.DefaultFacing)
        {
            return Unit.Create(typeId, owner, place.X, place.Y, scope, facing);
        }

        /// <summary>The player's start location (its StartX and StartY).</summary>
        [LocalSafe]
        public static Vector2 Start(this Player player)
        {
            return new Vector2(player.StartX, player.StartY);
        }

        /// <summary>Puts the unit at a place with no pathing and no bounds, as Unit.PlaceAt(x, y): its order goes on, which a push wants. Keep it inside the map yourself.</summary>
        public static void PlaceAt(this Unit unit, Vector2 place)
        {
            unit.PlaceAt(place.X, place.Y);
        }

        /// <summary>The distance from the unit to another.</summary>
        [LocalSafe]
        public static float DistanceTo(this Unit unit, Unit other)
        {
            return Maths.Distance(unit.X, unit.Y, other.X, other.Y);
        }

        /// <summary>The distance from the unit to an item.</summary>
        [LocalSafe]
        public static float DistanceTo(this Unit unit, Item item)
        {
            return Maths.Distance(unit.X, unit.Y, item.X, item.Y);
        }

        /// <summary>The distance from the unit to a destructable.</summary>
        [LocalSafe]
        public static float DistanceTo(this Unit unit, Destructable destructable)
        {
            return Maths.Distance(unit.X, unit.Y, destructable.X, destructable.Y);
        }

        /// <summary>The distance from the unit to a point.</summary>
        [LocalSafe]
        public static float DistanceTo(this Unit unit, Vector2 point)
        {
            return Maths.Distance(unit.X, unit.Y, point.X, point.Y);
        }

        /// <summary>The facing in degrees from the unit to another, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Unit unit, Unit other)
        {
            return Maths.AngleToPoint(unit.X, unit.Y, other.X, other.Y);
        }

        /// <summary>The facing in degrees from the unit to an item, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Unit unit, Item item)
        {
            return Maths.AngleToPoint(unit.X, unit.Y, item.X, item.Y);
        }

        /// <summary>The facing in degrees from the unit to a destructable, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Unit unit, Destructable destructable)
        {
            return Maths.AngleToPoint(unit.X, unit.Y, destructable.X, destructable.Y);
        }

        /// <summary>The facing in degrees from the unit to a point, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Unit unit, Vector2 point)
        {
            return Maths.AngleToPoint(unit.X, unit.Y, point.X, point.Y);
        }

        /// <summary>Turns the unit toward a point at its turn rate, as setting Facing does; a read just after still gives the old facing. Toward its own place it keeps its facing.</summary>
        public static void FaceToward(this Unit unit, Vector2 point)
        {
            var x = unit.X;
            var y = unit.Y;
            if (point.X != x || point.Y != y)
            {
                unit.Facing = Maths.AngleToPoint(x, y, point.X, point.Y);
            }
        }

        /// <summary>Turns the unit toward a point at once, as Unit.FaceNow(degrees). Toward its own place it keeps its facing.</summary>
        public static void FaceNow(this Unit unit, Vector2 point)
        {
            var x = unit.X;
            var y = unit.Y;
            if (point.X != x || point.Y != y)
            {
                unit.FaceNow(Maths.AngleToPoint(x, y, point.X, point.Y));
            }
        }

        /// <summary>The item's place (its X and Y).</summary>
        [LocalSafe]
        public static Vector2 Position(this Item item)
        {
            return new Vector2(item.X, item.Y);
        }

        /// <summary>Puts the item at a place, as Item.PlaceAt(x, y).</summary>
        public static void PlaceAt(this Item item, Vector2 place)
        {
            item.PlaceAt(place.X, place.Y);
        }

        /// <summary>The distance from the item to a unit.</summary>
        [LocalSafe]
        public static float DistanceTo(this Item item, Unit unit)
        {
            return Maths.Distance(item.X, item.Y, unit.X, unit.Y);
        }

        /// <summary>The distance from the item to another.</summary>
        [LocalSafe]
        public static float DistanceTo(this Item item, Item other)
        {
            return Maths.Distance(item.X, item.Y, other.X, other.Y);
        }

        /// <summary>The distance from the item to a destructable.</summary>
        [LocalSafe]
        public static float DistanceTo(this Item item, Destructable destructable)
        {
            return Maths.Distance(item.X, item.Y, destructable.X, destructable.Y);
        }

        /// <summary>The distance from the item to a point.</summary>
        [LocalSafe]
        public static float DistanceTo(this Item item, Vector2 point)
        {
            return Maths.Distance(item.X, item.Y, point.X, point.Y);
        }

        /// <summary>The facing in degrees from the item to a unit, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Item item, Unit unit)
        {
            return Maths.AngleToPoint(item.X, item.Y, unit.X, unit.Y);
        }

        /// <summary>The facing in degrees from the item to another, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Item item, Item other)
        {
            return Maths.AngleToPoint(item.X, item.Y, other.X, other.Y);
        }

        /// <summary>The facing in degrees from the item to a destructable, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Item item, Destructable destructable)
        {
            return Maths.AngleToPoint(item.X, item.Y, destructable.X, destructable.Y);
        }

        /// <summary>The facing in degrees from the item to a point, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Item item, Vector2 point)
        {
            return Maths.AngleToPoint(item.X, item.Y, point.X, point.Y);
        }

        /// <summary>The destructable's place (its X and Y).</summary>
        [LocalSafe]
        public static Vector2 Position(this Destructable destructable)
        {
            return new Vector2(destructable.X, destructable.Y);
        }

        /// <summary>The distance from the destructable to a unit.</summary>
        [LocalSafe]
        public static float DistanceTo(this Destructable destructable, Unit unit)
        {
            return Maths.Distance(destructable.X, destructable.Y, unit.X, unit.Y);
        }

        /// <summary>The distance from the destructable to an item.</summary>
        [LocalSafe]
        public static float DistanceTo(this Destructable destructable, Item item)
        {
            return Maths.Distance(destructable.X, destructable.Y, item.X, item.Y);
        }

        /// <summary>The distance from the destructable to another.</summary>
        [LocalSafe]
        public static float DistanceTo(this Destructable destructable, Destructable other)
        {
            return Maths.Distance(destructable.X, destructable.Y, other.X, other.Y);
        }

        /// <summary>The distance from the destructable to a point.</summary>
        [LocalSafe]
        public static float DistanceTo(this Destructable destructable, Vector2 point)
        {
            return Maths.Distance(destructable.X, destructable.Y, point.X, point.Y);
        }

        /// <summary>The facing in degrees from the destructable to a unit, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Destructable destructable, Unit unit)
        {
            return Maths.AngleToPoint(destructable.X, destructable.Y, unit.X, unit.Y);
        }

        /// <summary>The facing in degrees from the destructable to an item, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Destructable destructable, Item item)
        {
            return Maths.AngleToPoint(destructable.X, destructable.Y, item.X, item.Y);
        }

        /// <summary>The facing in degrees from the destructable to another, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Destructable destructable, Destructable other)
        {
            return Maths.AngleToPoint(destructable.X, destructable.Y, other.X, other.Y);
        }

        /// <summary>The facing in degrees from the destructable to a point, 0 to 360.</summary>
        [LocalSafe]
        public static float AngleToPoint(this Destructable destructable, Vector2 point)
        {
            return Maths.AngleToPoint(destructable.X, destructable.Y, point.X, point.Y);
        }

        /// <summary>The effect's place (its X and Y); a unit's effect gives the unit's.</summary>
        [LocalSafe]
        public static Vector2 Position(this SpecialEffect effect)
        {
            return new Vector2(effect.X, effect.Y);
        }

        /// <summary>Moves the effect to a place, keeping its height above the ground there, as SpecialEffect.PlaceAt(x, y).</summary>
        public static void PlaceAt(this SpecialEffect effect, Vector2 place)
        {
            effect.PlaceAt(place.X, place.Y);
        }
    }
}
