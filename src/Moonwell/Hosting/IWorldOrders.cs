namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Gives a unit an order that needs no place and no target; the game's answer.</summary>
        bool OrderUnit(unit unit, string order);

        /// <summary>Gives a unit an order to a place; the game's answer.</summary>
        bool OrderUnitAt(unit unit, string order, float x, float y);

        /// <summary>Gives a unit an order on a widget (a unit, an item or a destructable); the game's answer.</summary>
        bool OrderUnitOn(unit unit, string order, widget target);

        /// <summary>Orders a worker to build a building of a type at a place; the game's answer.</summary>
        bool OrderBuild(unit unit, int typeId, float x, float y);

        /// <summary>Gives a unit an order by its id, with no place and no target: a type's id trains it at a building; the game's answer.</summary>
        bool OrderById(unit unit, int id);

        /// <summary>Gives a unit an order by its id, to a place; the game's answer.</summary>
        bool OrderByIdAt(unit unit, int id, float x, float y);

        /// <summary>Gives a unit an order by its id, on a widget (a unit, an item or a destructable); the game's answer.</summary>
        bool OrderByIdOn(unit unit, int id, widget target);

        /// <summary>The game's id of an order string (OrderId); 0 for one it has no id for.</summary>
        int OrderIdOf(string order);

        /// <summary>Has a unit use an item it carries, with no place and no target; the game's answer.</summary>
        bool UseItem(unit unit, item item);

        /// <summary>Has a unit use an item it carries at a place; the game's answer.</summary>
        bool UseItemAt(unit unit, item item, float x, float y);

        /// <summary>Has a unit use an item it carries on a widget (a unit, an item or a destructable); the game's answer.</summary>
        bool UseItemOn(unit unit, item item, widget target);

        /// <summary>The id of the order a unit carries out now; 0 when it is idle or holds its position.</summary>
        int CurrentOrderOf(unit unit);

        /// <summary>The game's string of an order id; "" for the few with none.</summary>
        string OrderName(int id);
    }
}
