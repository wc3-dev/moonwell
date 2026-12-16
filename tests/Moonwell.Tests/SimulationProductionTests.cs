using Barracks = Moonwell.Objects.Human.Units.Barracks;
using Footman = Moonwell.Objects.Human.Units.Footman;
using Knight = Moonwell.Objects.Human.Units.Knight;
using Peasant = Moonwell.Objects.Human.Units.Peasant;
using Defend = Moonwell.Objects.Human.Upgrades.Defend;

namespace Moonwell.Tests;

/// <summary>On .NET a simulation that runs production reads the cost, time, food, requirements and lists of a type from its object data, the standard objects' and a map's own.</summary>
public class SimulationProductionTests
{
    private sealed class EmptyMap : Map
    {
    }

    /// <summary>A map's own building type that trains a standard unit, with a cost of its own for the unit.</summary>
    [Fact]
    public void StandardTypesTrainAndResearchFromTheirObjectData()
    {
        var sim = Simulation.Start(new EmptyMap());
        sim.World.RunProduction = true;
        var player = Player.One;
        player.Gold = 1000;
        player.Lumber = 300;
        player.FoodCap = 20;
        var barracks = Unit.Create<Barracks>(player, 0f, 0f, Game.Instance);
        Assert.True(barracks.Train<Footman>());
        Assert.Equal(865, player.Gold);
        Assert.Equal(2, player.FoodUsed);
        Assert.False(barracks.Train<Knight>());
        Assert.False(barracks.Train<Peasant>());
        sim.Run(19.98f);
        Assert.Equal(1, sim.Alive(player));
        sim.Run(0.02f);
        Assert.Equal(2, sim.Alive(player));
        Assert.True(barracks.Research<Defend>());
        Assert.Equal(740, player.Gold);
        Assert.Equal(225, player.Lumber);
        sim.Run(40.0f);
        Assert.Equal(1, player.LevelOf<Defend>());
    }

    /// <summary>A unit type with no object data and no numbers given makes the order say so, and a test's numbers replace the data.</summary>
    [Fact]
    public void ANumberNotThereIsSaid()
    {
        var sim = Simulation.Start(new EmptyMap());
        sim.World.RunProduction = true;
        var player = Player.One;
        player.Gold = 1000;
        player.FoodCap = 20;
        var odd = ObjectTypes.FourCC("h0zz");
        var hall = Unit.Create(ObjectTypes.FourCC("h0zy"), player, 0f, 0f, Game.Instance);
        Assert.Throws<InvalidOperationException>(() => hall.Train(odd));
        sim.SetProduction(ObjectTypes.FourCC("h0zy"), new ProductionNumbers { Trains = new[] { odd }, Researches = new int[0], UpgradesTo = new int[0] });
        var thrown = Assert.Throws<InvalidOperationException>(() => hall.Train(odd));
        Assert.Contains("h0zz", thrown.Message);
        sim.SetProduction(odd, new ProductionNumbers { GoldCost = 10, LumberCost = 0, BuildTime = 1, Food = 1 });
        Assert.True(hall.Train(odd));
        Assert.Equal(990, player.Gold);
    }
}
