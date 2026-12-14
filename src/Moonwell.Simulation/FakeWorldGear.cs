namespace Moonwell
{
    /// <summary>The fake world's 3.0 equipment slots and bags where an item leaves the game.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Takes a removed item out of every unit's equipment slots and bag, with no event: the game's reaction to RemoveItem on an item held there is not recorded.</summary>
        private void TakeFromGear(item item)
        {
            foreach (var list in gear.Values)
            {
                list.Remove(item);
            }

            foreach (var list in bags.Values)
            {
                list.Remove(item);
            }

            bagged.Remove(item);
            equipped.Remove(item);
        }
    }
}
