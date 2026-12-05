using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check what a player spent (J86): falls of its gold and lumber, with refunds taken off. The orders of events are the game's (probes probe-spending and check-spending, 11-29).</summary>
    public static class SpendingCases
    {
        private static readonly int Farm = ObjectTypes.FourCC("hhou");
        private static readonly int Peasant = ObjectTypes.FourCC("hpea");
        private static readonly int Barracks = ObjectTypes.FourCC("hbar");

        /// <summary>A build order as the game gives it: its event, then its cost.</summary>
        private static unit Order(FakeWorld world, int slot, int typeId, int gold, int lumber, unit? by = null)
        {
            var builder = by ?? world.NewUnit(Peasant, slot: slot);
            Spending.BuildOrdered(slot, typeId, builder);
            Gold(world, slot, -gold);
            Lumber(world, slot, -lumber);
            return builder;
        }

        /// <summary>The refund of a build that never starts: gold, then lumber.</summary>
        private static void Back(FakeWorld world, int slot, int gold, int lumber)
        {
            Gold(world, slot, gold);
            Lumber(world, slot, lumber);
        }

        /// <summary>Changes a player's gold as the game does: its state event comes, and Moonwell did not make it.</summary>
        private static void Gold(FakeWorld world, int slot, int by)
        {
            var handle = world.PlayerAt(slot);
            Runtime.World.SetState(handle, PlayerState.Gold, Runtime.World.StateOf(handle, PlayerState.Gold) + by);
        }

        /// <summary>Changes a player's lumber as the game does.</summary>
        private static void Lumber(FakeWorld world, int slot, int by)
        {
            var handle = world.PlayerAt(slot);
            Runtime.World.SetState(handle, PlayerState.Lumber, Runtime.World.StateOf(handle, PlayerState.Lumber) + by);
        }

        /// <summary>Changes a player's hero tokens as the game does: its state event comes.</summary>
        private static void Tokens(FakeWorld world, int slot, int by)
        {
            var handle = world.PlayerAt(slot);
            Runtime.World.SetState(handle, PlayerState.HeroTokens, Runtime.World.StateOf(handle, PlayerState.HeroTokens) + by);
        }

        /// <summary>Every fall the game makes counts, gold and lumber apart and each player's its own, a repair's single gold too.</summary>
        public static void FallsCount(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 500;
            Player.Two.Gold = 1000;
            Gold(world, 0, -320);
            Lumber(world, 0, -210);
            Gold(world, 0, -1);
            Gold(world, 1, -135);
            Expect.Equal(321, Player.One.GoldSpent, "gold");
            Expect.Equal(210, Player.One.LumberSpent, "lumber");
            Expect.Equal(135, Player.Two.GoldSpent, "another player's gold");
            Expect.Equal(0, Player.Two.LumberSpent, "another player's lumber");
        }

        /// <summary>What the map's code sets is neither spent nor refunded, and the next change the game makes counts whole, also after a set to the value there was.</summary>
        public static void CodeIsNotSpending(FakeWorld world)
        {
            var player = Player.One;
            player.Gold = 1000;
            player.Gold -= 300;
            player.Lumber = 50;
            player.Lumber = 0;
            Expect.Equal(0, player.GoldSpent + player.LumberSpent, "nothing by code");
            player.Gold = 700;
            Gold(world, 0, -100);
            Expect.Equal(100, player.GoldSpent, "the game's fall after a set that changed nothing");
            Spending.Refunded(0, false);
            player.Gold += 60;
            Expect.Equal(100, player.GoldSpent, "a rise by code is no refund");
        }

        /// <summary>A training's, research's or revive's cancel event comes before its refund.</summary>
        public static void RefundAfterTheEvent(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Gold(world, 0, -100);
            Lumber(world, 0, -50);
            world.Advance(2f);
            Spending.Refunded(0, false);
            Gold(world, 0, 100);
            Lumber(world, 0, 50);
            Expect.Equal(0, Player.One.GoldSpent, "gold");
            Expect.Equal(0, Player.One.LumberSpent, "lumber");
        }

        /// <summary>A build's refund that comes after a cancel event of the player's in the same instant is taken off and the build no longer waits, so later income of its cost is no refund.</summary>
        public static void RefundAfterTheEventForgetsTheBuild(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            Order(world, 0, Barracks, 200, 50);
            world.Advance(1f);
            Spending.Refunded(0, true);
            Back(world, 0, 80, 20);
            Expect.Equal(200, Player.One.GoldSpent, "gold refunded");
            Expect.Equal(50, Player.One.LumberSpent, "lumber refunded");
            world.Advance(1f);
            Gold(world, 0, 80);
            Lumber(world, 0, 20);
            Expect.Equal(200, Player.One.GoldSpent, "income of its cost is not taken off");
            Expect.Equal(50, Player.One.LumberSpent, "nor its lumber");
        }

        /// <summary>After such a refund, the start of a build of the same cost takes off the other one waiting, not a forgotten one.</summary>
        public static void RefundAfterTheEventLeavesTheOther(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 160, 60);
            Order(world, 0, Barracks, 160, 60);
            world.Advance(1f);
            Spending.Refunded(0, true);
            Back(world, 0, 160, 60);
            world.Advance(1f);
            Spending.BuildStarted(0, Barracks);
            Expect.Equal(160, Player.One.GoldSpent, "one refunded, one started");
            world.Advance(1f);
            Gold(world, 0, 160);
            Lumber(world, 0, 60);
            Expect.Equal(160, Player.One.GoldSpent, "nothing waits any more");
            Expect.Equal(60, Player.One.LumberSpent, "nor its lumber");
        }

        /// <summary>After such a refund, the other build of the same cost is still matched by its own refund, and nothing waits after it.</summary>
        public static void RefundAfterTheEventKeepsTheOtherMatched(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            Order(world, 0, Barracks, 80, 20);
            Order(world, 0, Peasant, 200, 50);
            world.Advance(1f);
            Spending.Refunded(0, true);
            Back(world, 0, 80, 20);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(200, Player.One.GoldSpent, "both refunded");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(200, Player.One.GoldSpent, "a third rise is income");
            Expect.Equal(50, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>A training's refund that is exactly a waiting build's cost is the training's: it is taken off and the build still waits, so its own later refund is found too.</summary>
        public static void TrainingRefundKeepsTheBuild(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Gold(world, 0, -80);
            Lumber(world, 0, -20);
            world.Advance(1f);
            Spending.Refunded(0, false);
            Back(world, 0, 80, 20);
            Expect.Equal(80, Player.One.GoldSpent, "the training's refund, taken off");
            Expect.Equal(20, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "the build still waited, and its own refund is found");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "income of its cost after that is income, nothing waits");
        }

        /// <summary>A building's refund that is exactly a waiting build's cost comes before its cancel event: the build is put back when the event comes, and its own later refund is found.</summary>
        public static void BuildingRefundKeepsTheBuild(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            Order(world, 0, Barracks, 160, 40);
            world.Advance(1f);
            Spending.BuildStarted(0, Barracks);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(160, Player.One.GoldSpent, "the building's refund");
            Spending.BuildingDied(0);
            Spending.Refunded(0, true);
            Expect.Equal(160, Player.One.GoldSpent, "stays taken off");
            Expect.Equal(40, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(80, Player.One.GoldSpent, "the build still waited, and its own refund is found");
            Expect.Equal(20, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(80, Player.One.GoldSpent, "nothing waits after that");
        }

        /// <summary>A training's refund is followed in its instant by a build's refund of another amount: both are taken off, the build waits no more, and later income of its cost is income.</summary>
        public static void TrainingRefundThenBuildRefund(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Gold(world, 0, -135);
            world.Advance(1f);
            Spending.Refunded(0, false);
            Gold(world, 0, 135);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "both refunds");
            Expect.Equal(0, Player.One.LumberSpent, "and the build's lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "the build waits no more");
            Expect.Equal(0, Player.One.LumberSpent, "nor its lumber");
        }

        /// <summary>A building's or an upgrade's refund comes before its event, and so do a killed building's two queued units; what the game keeps stays spent.</summary>
        public static void RefundBeforeTheEvent(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Gold(world, 0, -160);
            Lumber(world, 0, -40);
            world.Advance(4f);
            Gold(world, 0, 120);
            Lumber(world, 0, 30);
            Spending.Refunded(0, true);
            Spending.Refunded(0, true);
            Expect.Equal(40, Player.One.GoldSpent, "a quarter of the gold stays spent, taken off once");
            Expect.Equal(10, Player.One.LumberSpent, "and of the lumber");
            world.Advance(1f);
            Gold(world, 0, -135);
            Gold(world, 0, -135);
            world.Advance(1f);
            Gold(world, 0, 135);
            Gold(world, 0, 135);
            Spending.BuildingDied(0);
            Expect.Equal(40, Player.One.GoldSpent, "both queued units");
        }

        /// <summary>A hero trained with a token costs no gold and its cancel gives the token back, its rise coming before the cancel event: a build's refund in the same instant is no part of the cancel, so that build waits no more.</summary>
        public static void TokenHeroCancelLeavesTheBuildsRefund(FakeWorld world)
        {
            TokenHeroCancel(world, true);
        }

        /// <summary>The same with the token's rise after the cancel event.</summary>
        public static void TokenHeroCancelLeavesTheBuildsRefundTokenLast(FakeWorld world)
        {
            TokenHeroCancel(world, false);
        }

        private static void TokenHeroCancel(FakeWorld world, bool tokenFirst)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Gold(world, 0, -300);
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Expect.Equal(380, Player.One.GoldSpent, "the build is paid");
            if (tokenFirst)
            {
                Tokens(world, 0, 1);
                Spending.Refunded(0, false, true);
            }
            else
            {
                Spending.Refunded(0, false, true);
                Tokens(world, 0, 1);
            }

            Expect.Equal(380, Player.One.GoldSpent, "a token cancel gives no gold");
            Back(world, 0, 80, 20);
            Expect.Equal(300, Player.One.GoldSpent, "the build's own refund");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(300, Player.One.GoldSpent, "income of its cost, nothing waits");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>A hero trained with gold has the cancel's refund claimed as any unit's: a waiting build of exactly that cost keeps waiting, and a token rise elsewhere in the instant does not undo the claim.</summary>
        public static void PaidHeroCancelClaimsItsRefund(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 400, 100);
            world.Advance(1f);
            Gold(world, 0, -400);
            Lumber(world, 0, -100);
            world.Advance(1f);
            Spending.Refunded(0, false, true);
            Gold(world, 0, 400);
            Lumber(world, 0, 100);
            Tokens(world, 0, 1);
            Expect.Equal(400, Player.One.GoldSpent, "the hero's refund, taken off");
            Expect.Equal(100, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 400, 100);
            Expect.Equal(0, Player.One.GoldSpent, "the build still waited, and its own refund is found");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>Two builds of one cost wait and one is refunded: exactly one comes off, the oldest, so the other's refund is found even when the first builder is gone, and a third rise of the cost is income.</summary>
        public static void TwoBuildsOfOneCost(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Gold(world, 0, -300);
            var first = Order(world, 0, Farm, 80, 20);
            Order(world, 0, Farm, 80, 20);
            Expect.Equal(460, Player.One.GoldSpent, "both paid");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(380, Player.One.GoldSpent, "one refunded");
            world.SlayUnit(first);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(300, Player.One.GoldSpent, "the other's refund is found, the first's builder gone");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(300, Player.One.GoldSpent, "a third rise of the cost is income");
        }

        /// <summary>The newer of two builders with builds of one cost loses its build: the game gives the refund, then the builder's own event (stopped, moved, given to another player, or killed). The newer's build is the one taken, so the older's still waits, and its refund is found later, though the newer's builder is gone.</summary>
        public static void BuildersEventNamesTheRefundedBuild(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            for (var way = 0; way < 4; way++)
            {
                var before = Player.One.GoldSpent;
                var beforeLumber = Player.One.LumberSpent;
                Order(world, 0, Farm, 80, 20);
                var newer = Order(world, 0, Farm, 80, 20);
                world.Advance(1f);
                Back(world, 0, 80, 20);
                if (way == 0)
                {
                    world.OrderUnit(newer, "stop");
                }
                else if (way == 1)
                {
                    world.OrderUnitAt(newer, "move", 10f, 10f);
                }
                else if (way == 2)
                {
                    Runtime.World.SetOwner(newer, world.PlayerAt(1));
                }
                else
                {
                    world.SlayUnit(newer);
                }

                Expect.Equal(before + 80, Player.One.GoldSpent, "the newer's refunded, way " + way);
                world.Advance(1f);

                // The newer's builder, if gone, is swept; the older's build waits.
                Back(world, 0, 80, 20);
                Expect.Equal(before, Player.One.GoldSpent, "the older's refund is found, way " + way);
                Expect.Equal(beforeLumber, Player.One.LumberSpent, "and its lumber, way " + way);
                world.Advance(1f);
                Back(world, 0, 80, 20);
                Expect.Equal(before, Player.One.GoldSpent, "nothing waits any more, way " + way);
            }
        }

        /// <summary>The newer builder's build is the one refunded, so the older one's start is counted: it is spent, and a rise of its cost after it is income.</summary>
        public static void OlderBuildStartsAfterNewersRefund(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            Order(world, 0, Farm, 80, 20);
            var newer = Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            world.SlayUnit(newer);
            world.Advance(1f);
            Spending.BuildStarted(0, Farm);
            Expect.Equal(80, Player.One.GoldSpent, "the older's started and stays spent");
            Expect.Equal(20, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(80, Player.One.GoldSpent, "nothing waits after the start, so a rise is income");
            Expect.Equal(20, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>The older builder's own event after its refund takes nothing else: the newer's build still waits, and its refund is found.</summary>
        public static void OlderBuildersOwnEventChangesNothing(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            var older = Order(world, 0, Farm, 80, 20);
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            world.OrderUnit(older, "stop");
            Expect.Equal(80, Player.One.GoldSpent, "the older's refunded");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "the newer's refund is found");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>Only the first event after a refund counts: a second builder's event in the instant, after the first's own, takes nothing more.</summary>
        public static void OnlyTheFirstEventCounts(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            var older = Order(world, 0, Farm, 80, 20);
            var newer = Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            world.SlayUnit(newer);
            world.OrderUnit(older, "stop");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "the older's refund is found");
            Expect.Equal(0, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>A unit that is no waiting build's builder changes nothing, in the instant of a refund.</summary>
        public static void AnotherUnitsEventChangesNothing(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            Order(world, 0, Farm, 80, 20);
            var newer = Order(world, 0, Farm, 80, 20);
            var other = world.NewUnit(Peasant, slot: 0);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            world.OrderUnit(other, "stop");
            Expect.Equal(80, Player.One.GoldSpent, "the refund stands");
            world.SlayUnit(newer);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent, "the newer's own event after it still named its build, and the older's refund is found");
        }

        /// <summary>A builder that is removed gives the refund and no event: the oldest build stays taken, and the removed one's is swept, so the oldest's own refund is missed, as before.</summary>
        public static void RemovedBuilderKeepsTheOldestTaken(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            Order(world, 0, Farm, 80, 20);
            var newer = Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Back(world, 0, 80, 20);
            world.VanishUnit(newer);
            Expect.Equal(80, Player.One.GoldSpent, "the refund is taken off");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Expect.Equal(80, Player.One.GoldSpent, "the oldest was taken, so the older's refund is missed");
        }

        /// <summary>A building dies with units queued: the game gives each one's cost back, before its death event and with no cancel event. A build waiting at exactly such a cost keeps waiting, and its own refund is found later.</summary>
        public static void DyingBuildingsQueueKeepsTheBuild(FakeWorld world)
        {
            Player.One.Gold = 2000;
            Player.One.Lumber = 2000;
            Gold(world, 0, -300);
            Order(world, 0, Farm, 135, 0);
            world.Advance(1f);
            Gold(world, 0, -135);
            Gold(world, 0, -135);
            Expect.Equal(705, Player.One.GoldSpent, "build and two queued units");
            world.Advance(1f);
            Gold(world, 0, 135);
            Gold(world, 0, 135);
            Spending.BuildingDied(0);
            Expect.Equal(435, Player.One.GoldSpent, "both units refunded, the build still paid");
            world.Advance(1f);
            Gold(world, 0, 135);
            Expect.Equal(300, Player.One.GoldSpent, "the build still waited, and its own refund is found");
            world.Advance(1f);
            Gold(world, 0, 135);
            Expect.Equal(300, Player.One.GoldSpent, "nothing waits after that");
        }

        /// <summary>The same with a queued unit that costs gold and lumber, a research's cost the same as a waiting build's: the pair of rises is the queue's.</summary>
        public static void DyingBuildingsQueueKeepsTheBuildWithLumber(FakeWorld world)
        {
            Player.One.Gold = 2000;
            Player.One.Lumber = 2000;
            Gold(world, 0, -300);
            Lumber(world, 0, -100);
            Order(world, 0, Farm, 245, 60);
            world.Advance(1f);
            Gold(world, 0, -245);
            Lumber(world, 0, -60);
            Gold(world, 0, -135);
            Expect.Equal(925, Player.One.GoldSpent, "build and two queued");
            world.Advance(1f);
            Gold(world, 0, 245);
            Lumber(world, 0, 60);
            Gold(world, 0, 135);
            Spending.BuildingDied(0);
            Expect.Equal(545, Player.One.GoldSpent, "the queue refunded, the build still paid");
            Expect.Equal(160, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 245, 60);
            Expect.Equal(300, Player.One.GoldSpent, "the build still waited, and its own refund is found");
            Expect.Equal(100, Player.One.LumberSpent, "and its lumber");
            world.Advance(1f);
            Back(world, 0, 245, 60);
            Expect.Equal(300, Player.One.GoldSpent, "nothing waits after that");
        }

        /// <summary>Unsummon pays 1 at a time, and its last payment comes after the building's death, in its instant: none of it is a refund.</summary>
        public static void UnsummonIsIncome(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Gold(world, 0, -150);
            Lumber(world, 0, -50);
            for (var second = 0; second < 2; second++)
            {
                world.Advance(1f);
                for (var i = 0; i < 6; i++)
                {
                    Gold(world, 0, 1);
                }

                Lumber(world, 0, 1);
                Lumber(world, 0, 1);
            }

            world.Advance(1f);
            Spending.BuildingDied(0);
            for (var i = 0; i < 7; i++)
            {
                Gold(world, 0, 1);
            }

            for (var i = 0; i < 3; i++)
            {
                Lumber(world, 0, 1);
            }

            world.Advance(1f);
            Expect.Equal(150, Player.One.GoldSpent, "gold");
            Expect.Equal(50, Player.One.LumberSpent, "lumber");
        }

        /// <summary>A build that never starts gives its whole cost back with no event of its own: the builder stopped, moved, killed or removed, or its site taken (a rise alone, much later).</summary>
        public static void UnstartedBuildIsRefunded(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            for (var way = 0; way < 5; way++)
            {
                var builder = Order(world, 0, Farm, 80, 20);
                Expect.Equal(80, Player.One.GoldSpent, "paid at the order, " + way);
                world.Advance(way == 4 ? 12f : 1f);
                if (way == 2)
                {
                    // Killed: the refund, then the death.
                    Back(world, 0, 80, 20);
                    world.SlayUnit(builder);
                }
                else if (way == 3)
                {
                    // Removed: the refund inside the call.
                    Back(world, 0, 80, 20);
                    world.VanishUnit(builder);
                }
                else
                {
                    // Stopped, moved (the refund, then the order's event, which is no build order) or its site taken.
                    Back(world, 0, 80, 20);
                }

                world.Advance(1f);
                Expect.Equal(0, Player.One.GoldSpent, "gold, " + way);
                Expect.Equal(0, Player.One.LumberSpent, "lumber, " + way);
            }

            Order(world, 1, Farm, 80, 20);
            Gold(world, 0, 80);
            Lumber(world, 0, 20);
            Expect.Equal(80, Player.Two.GoldSpent, "another player's rise is not its refund");
        }

        /// <summary>A builder given another build gets the first one's cost back before the new order's event, then pays for the new one.</summary>
        public static void AnotherBuildKeepsOnlyItsCost(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Gold(world, 0, 80);
            Lumber(world, 0, 20);
            Order(world, 0, Barracks, 160, 60);
            Expect.Equal(160, Player.One.GoldSpent, "gold");
            Expect.Equal(60, Player.One.LumberSpent, "lumber");
            world.Advance(1f);
            Gold(world, 0, 160);
            Lumber(world, 0, 60);
            Expect.Equal(0, Player.One.GoldSpent + Player.One.LumberSpent, "and the second's, when it is stopped");
        }

        /// <summary>Once construction starts, a rise of the cost is income; with two builds of one cost, the other still waits. Half a cost is income too.</summary>
        public static void StartedBuildIsSpent(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Spending.BuildStarted(0, Farm);
            Gold(world, 0, 80);
            world.Advance(1f);
            Lumber(world, 0, 20);
            world.Advance(1f);
            Expect.Equal(160, Player.One.GoldSpent, "a gold rise with no lumber after it");
            Expect.Equal(40, Player.One.LumberSpent, "a lumber rise in another instant");
            Gold(world, 0, 80);
            Lumber(world, 0, 20);
            Expect.Equal(80, Player.One.GoldSpent, "the build that still waits");
            world.Advance(1f);
            Gold(world, 0, 80);
            Lumber(world, 0, 20);
            Expect.Equal(80, Player.One.GoldSpent, "no build waits any more");
            Expect.Equal(20, Player.One.LumberSpent, "nor its lumber");
        }

        /// <summary>Income between a build order and its refund, of other amounts or of its gold alone, leaves the refund to be found.</summary>
        public static void IncomeBeforeARefund(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 80, 20);
            world.Advance(1f);
            Gold(world, 0, 8);
            Gold(world, 0, 250);
            Lumber(world, 0, 250);
            world.Advance(1f);
            Gold(world, 0, 80);
            world.Advance(1f);
            Runtime.World.SetState(world.PlayerAt(0), PlayerState.GoldGathered, 80);
            Gold(world, 0, 80);
            Lumber(world, 0, 20);
            world.Advance(1f);
            Expect.Equal(80, Player.One.GoldSpent, "income takes nothing off, gathered gold included");
            Expect.Equal(20, Player.One.LumberSpent, "nor lumber");
            Back(world, 0, 80, 20);
            Expect.Equal(0, Player.One.GoldSpent + Player.One.LumberSpent, "the refund is found");
        }

        /// <summary>Two builders with builds of the same cost, of two types: one starts and the other's refund is found, once. A cost two players share is each its own.</summary>
        public static void SameCostTwoBuilders(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Player.One.Lumber = 1000;
            Order(world, 0, Farm, 160, 60);
            Order(world, 0, Barracks, 160, 60);
            world.Advance(1f);
            Back(world, 0, 160, 60);
            world.Advance(1f);
            Spending.BuildStarted(0, Barracks);
            Expect.Equal(160, Player.One.GoldSpent, "one refunded, one started");
            world.Advance(1f);
            Back(world, 0, 160, 60);
            Expect.Equal(160, Player.One.GoldSpent, "nothing waits after both");
            Expect.Equal(60, Player.One.LumberSpent, "nor its lumber");
        }

        /// <summary>One builder given several orders in a row: each is refunded as the next is given, and only the last stays spent, until it starts.</summary>
        public static void SeveralOrdersInARow(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            var builder = Order(world, 0, Farm, 80, 20);
            for (var i = 0; i < 4; i++)
            {
                Back(world, 0, 80, 20);
                Order(world, 0, Farm, 80, 20, builder);
            }

            Expect.Equal(80, Player.One.GoldSpent, "in one instant");
            world.Advance(1f);
            Back(world, 0, 80, 20);
            Order(world, 0, Barracks, 160, 60, builder);
            world.Advance(1f);
            Spending.BuildStarted(0, Barracks);
            Back(world, 0, 160, 60);
            Expect.Equal(160, Player.One.GoldSpent, "the last, started");
            Expect.Equal(60, Player.One.LumberSpent, "and its lumber");
        }

        /// <summary>A build whose builder is dead, removed or another player's, or whose player has left, waits no more, so that later income of its cost is no refund; one whose builder lives still waits.</summary>
        public static void GoneBuilderIsForgotten(FakeWorld world)
        {
            Player.One.Gold = 5000;
            Player.One.Lumber = 5000;
            for (var way = 0; way < 4; way++)
            {
                var before = Player.One.GoldSpent;
                var builder = Order(world, 0, Farm, 80 + way, 20);
                if (way == 0)
                {
                    world.SlayUnit(builder);
                }
                else if (way == 1)
                {
                    world.VanishUnit(builder);
                }
                else if (way == 2)
                {
                    Runtime.World.SetOwner(builder, world.PlayerAt(1));
                }
                else
                {
                    world.SetSlot(0, SlotState.Left, Controller.User);
                }

                world.Advance(1f);
                Back(world, 0, 80 + way, 20);
                Expect.Equal(before + 80 + way, Player.One.GoldSpent, "way " + way);
            }

            world.SetSlot(0, SlotState.Playing, Controller.User);
            var spent = Player.One.GoldSpent;
            Order(world, 0, Farm, 90, 20);
            world.Advance(1f);
            Back(world, 0, 90, 20);
            Expect.Equal(spent, Player.One.GoldSpent, "a living builder's");
        }

        /// <summary>A build order that takes nothing (the player cannot pay) waits for nothing after its instant, and a building that costs only gold is refunded by its gold alone.</summary>
        public static void OnlyWhatWasPaidWaits(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Spending.BuildOrdered(0, Farm, world.NewUnit(Peasant, slot: 0));
            world.Advance(1f);
            Gold(world, 0, -135);
            world.Advance(1f);
            Gold(world, 0, 135);
            world.Advance(1f);
            Expect.Equal(135, Player.One.GoldSpent, "a training after a refused build, and income of its cost");
            Spending.BuildOrdered(0, Barracks, world.NewUnit(Peasant, slot: 0));
            Gold(world, 0, -200);
            world.Advance(1f);
            Gold(world, 0, 200);
            Expect.Equal(135, Player.One.GoldSpent, "a building of gold alone");
        }

        /// <summary>A rise with no refund event in its instant is income, whatever comes later, and another player's event makes it no refund.</summary>
        public static void IncomeIsNoRefund(FakeWorld world)
        {
            Player.One.Gold = 1000;
            Gold(world, 0, -200);
            Gold(world, 0, 90);
            Spending.Refunded(1, false);
            world.Advance(0.1f);
            Spending.Refunded(0, false);
            Expect.Equal(200, Player.One.GoldSpent, "a pawn's gold, before a cancel of a later instant");
            world.Advance(0.1f);
            Gold(world, 0, 8);
            Expect.Equal(200, Player.One.GoldSpent, "a bounty, after the cancel's instant");
        }

        /// <summary>What workers gather in a refund's instant is not taken off, and a total never goes below 0. Gathered gold set by code hides no refund.</summary>
        public static void GatheredIsNoRefund(FakeWorld world)
        {
            var handle = world.PlayerAt(0);
            Player.One.Gold = 1000;
            Gold(world, 0, -100);
            Spending.Refunded(0, false);
            Runtime.World.SetState(handle, PlayerState.GoldGathered, 10);
            Gold(world, 0, 10);
            Expect.Equal(100, Player.One.GoldSpent, "gathered gold");
            Player.One.GoldGathered = 5000;
            Gold(world, 0, 75);
            Expect.Equal(25, Player.One.GoldSpent, "a refund after the gathered gold was set");
            Gold(world, 0, 500);
            Expect.Equal(0, Player.One.GoldSpent, "not below 0");
        }

        /// <summary>A fake world tells every change, as a map whose code names the totals has the game do; where nothing watches, as in a built map whose code the build saw name neither, a read says why it has no total.</summary>
        public static void UnwatchedReadThrows(FakeWorld world)
        {
            Expect.True(Spending.Watched, "a fake world watches");
            Spending.Watched = false;
            try
            {
                Expect.Equal(Unwatched, ReadSpent(true), "gold");
                Expect.Equal(Unwatched, ReadSpent(false), "lumber");
            }
            finally
            {
                Spending.Watched = true;
            }
        }

        private const string Unwatched = "GoldSpent and LumberSpent are not kept: the build keeps them in a map whose code names one of them";

        /// <summary>The error a read of a total threw, or what it read.</summary>
        private static string ReadSpent(bool isGold)
        {
            try
            {
                return "read " + (isGold ? Player.One.GoldSpent : Player.One.LumberSpent);
            }
            catch (System.InvalidOperationException error)
            {
                return error.Message;
            }
        }
    }
}
