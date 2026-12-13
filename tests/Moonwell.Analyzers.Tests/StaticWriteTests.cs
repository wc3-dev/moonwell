namespace Moonwell.Analyzers.Tests;

/// <summary>MW0069: a static written in the constructor of a declared class and read in a declared class's constructor, which the build runs with no game.</summary>
public class StaticWriteTests
{
    [Fact]
    public void a_static_written_and_read_in_declared_class_constructors_is_an_error()
    {
        const string source = """
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Registry
                {
                    public static int Next;
                }

                public class Mage : Human.Units.Footman
                {
                    public static int Count;
                    public static int Total;
                    public static int Other;

                    public Mage()
                    {
                        Count++;
                        Registry.Next += 2;
                        (Total, Other) = (1, 2);
                        Default.Name = "Mage " + Count;
                    }
                }

                public class Knight : Human.Units.Footman
                {
                    public Knight()
                    {
                        Default.Name = "Knight " + Registry.Next + Mage.Total;
                    }
                }
            }
            """;

        Assert.Equal(new[] { "MW0069: Count", "MW0069: Registry.Next", "MW0069: Total" }, MapCode.CheckFile(source));
        Assert.Equal(
            "'Count' is a static written in the constructor of declared class 'Mage' and read in a declared class's constructor: the build runs these constructors with no game, in construction order, so what they bake into the map depends on the build's run; keep the value in the class's own declared fields, or set it in the map's code that runs in the game",
            MapCode.MessagesOfFile(source)[0]);
    }

    [Fact]
    public void a_static_only_written_or_written_elsewhere_is_accepted()
    {
        Assert.Empty(MapCode.CheckFile("""
            using System;
            using System.Collections.Generic;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    private const int Limit = 5;
                    public static int Count;
                    public static int Total { get; set; }
                    public static int Ticks;
                    public static string? Read;
                    public static readonly List<Mage> Ids = new();
                    private int total;
                    private readonly Func<int> later;

                    static Mage()
                    {
                        Count = 0;
                        Total = 1;
                    }

                    public Mage()
                    {
                        var local = 0;
                        local++;
                        local += Limit;
                        total++;
                        this.total = 2;
                        Ids.Add(this);
                        Read = "" + Default.MaxLife;
                        Ticks++;
                        later = () => Count++;
                        void Bump() { Ticks++; }
                        Bump();
                    }

                    public void Tick()
                    {
                        Count++;
                        var seen = Ticks + Read;
                    }
                }

                public class Plain
                {
                    public static int Hits;

                    public Plain()
                    {
                        Hits++;
                    }
                }
            }
            """));
    }
}
