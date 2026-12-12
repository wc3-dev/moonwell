namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Gives a unit an order with no place and no target: IssueImmediateOrder.</summary>
        public bool OrderUnit(unit unit, string order)
        {
            return Natives.IssueImmediateOrder(unit, order);
        }

        /// <summary>Gives a unit an order to a place: IssuePointOrder.</summary>
        public bool OrderUnitAt(unit unit, string order, float x, float y)
        {
            return Natives.IssuePointOrder(unit, order, x, y);
        }

        /// <summary>Gives a unit an order on a widget: IssueTargetOrder.</summary>
        public bool OrderUnitOn(unit unit, string order, widget target)
        {
            return Natives.IssueTargetOrder(unit, order, target);
        }

        /// <summary>Orders a worker to build at a place: IssueBuildOrderById.</summary>
        public bool OrderBuild(unit unit, int typeId, float x, float y)
        {
            return Natives.IssueBuildOrderById(unit, typeId, x, y);
        }

        /// <summary>Gives a unit an order by its id: IssueImmediateOrderById.</summary>
        public bool OrderById(unit unit, int id)
        {
            return Natives.IssueImmediateOrderById(unit, id);
        }

        /// <summary>Gives a unit an order by its id, to a place: IssuePointOrderById.</summary>
        public bool OrderByIdAt(unit unit, int id, float x, float y)
        {
            return Natives.IssuePointOrderById(unit, id, x, y);
        }

        /// <summary>Gives a unit an order by its id, on a widget: IssueTargetOrderById.</summary>
        public bool OrderByIdOn(unit unit, int id, widget target)
        {
            return Natives.IssueTargetOrderById(unit, id, target);
        }

        /// <summary>The game's id of an order string: OrderId.</summary>
        public int OrderIdOf(string order)
        {
            return Natives.OrderId(order);
        }

        /// <summary>Has a unit use an item with no place and no target: UnitUseItem.</summary>
        public bool UseItem(unit unit, item item)
        {
            return Natives.UnitUseItem(unit, item);
        }

        /// <summary>Has a unit use an item at a place: UnitUseItemPoint.</summary>
        public bool UseItemAt(unit unit, item item, float x, float y)
        {
            return Natives.UnitUseItemPoint(unit, item, x, y);
        }

        /// <summary>Has a unit use an item on a widget: UnitUseItemTarget.</summary>
        public bool UseItemOn(unit unit, item item, widget target)
        {
            return Natives.UnitUseItemTarget(unit, item, target);
        }

        /// <summary>The order a unit carries out now: GetUnitCurrentOrder.</summary>
        public int CurrentOrderOf(unit unit)
        {
            return Natives.GetUnitCurrentOrder(unit);
        }

        /// <summary>The game's string of an order id: OrderId2String.</summary>
        public string OrderName(int id)
        {
            return Natives.OrderId2String(id) ?? "";
        }
    }
}
