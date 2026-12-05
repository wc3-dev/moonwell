namespace Moonwell.Analyzers.Tests;

/// <summary>MW0069: a static field or static property written in the constructor of a declared class, which the build runs with no game.</summary>
public class StaticWriteTests
{
    [Fact]
    public void a_static_written_in_a_declared_class_constructor_is_an_error()
    {
        const string source = """
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Registry
                {
                    public static Mage Last { get; set; }
                    public static int Count;
                }

                public class Mage : Human.Units.Footman
                {
                    public static int Count;
                    public static int Total;
                    public static int? Best;
                    public static Mage Last { get; set; }

                    public Mage()
                    {
                        Count++;
                        ++Count;
                        Count += 2;
                        Count--;
                        Last = this;
                        Registry.Last = this;
                        Best ??= 3;
                        Touch(ref Count);
                        Read(out Count);
                        (Count, Total) = (1, 2);
                    }

                    private static void Touch(ref int value) { }

                    private static void Read(out int value) => value = 0;
                }
            }
            """;

        Assert.Equal(new[]
        {
            "MW0069: Count",
            "MW0069: Count",
            "MW0069: Count",
            "MW0069: Count",
            "MW0069: Last",
            "MW0069: Registry.Last",
            "MW0069: Best",
            "MW0069: Count",
            "MW0069: Count",
            "MW0069: Count",
            "MW0069: Total",
        }, MapCode.CheckFile(source));
        Assert.Equal(
            "'Count' is a static written in the constructor of declared class 'Mage': the build runs this constructor with no game, and its value would be baked into the map; set it in the map's code that runs in the game",
            MapCode.MessagesOfFile(source)[0]);
        Assert.Equal(
            "'Registry.Last' is a static written in the constructor of declared class 'Mage': the build runs this constructor with no game, and its value would be baked into the map; set it in the map's code that runs in the game",
            MapCode.MessagesOfFile(source)[5]);
    }

    [Fact]
    public void a_static_written_in_a_static_constructor_lambda_local_function_or_other_code_is_accepted()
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
                        var first = Count + Limit;
                        later = () => Count++;
                        void Bump() { Ticks++; }
                        Bump();
                    }

                    public void Tick()
                    {
                        Count++;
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
