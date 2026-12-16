namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0030: expression trees and IQueryable. In the game's Lua a lambda given to Expression&lt;Func&lt;...&gt;&gt; is a plain function, so
/// Compile(), Body, Parameters and ToString() fail with "attempt to index a function value", Expression.Lambda and the
/// rest of System.Linq.Expressions are missing, and so is Queryable (AsQueryable, Where on an IQueryable); Func lambdas and the LINQ of
/// lists and arrays work (seen in Lua 5.3 with the fork's 2.0.4-moonwell.51, 2026-12-16).
/// </summary>
public class ExpressionTreeTests
{
    private static List<string> Found(string body, string members = "") =>
        MapCode.Check(body, members).Where(found => found.StartsWith("MW0030", StringComparison.Ordinal)).ToList();

    [Theory]
    [InlineData("System.Linq.Expressions.Expression<Func<int, int>> e = x => x + 1;", "Expression<Func<int, int>>")]
    [InlineData("System.Linq.Expressions.Expression<Func<int, int>> e = x => x + 1; var f = e.Compile();", "Expression<Func<int, int>>")]
    [InlineData("System.Linq.Expressions.Expression<Action> e = () => Run(p, u);", "Expression<Action>")]
    [InlineData("System.Linq.Expressions.LambdaExpression e = (int x) => x;", "LambdaExpression")]
    [InlineData("var e = System.Linq.Expressions.Expression.Constant(1);", "Expression")]
    [InlineData("var t = typeof(System.Linq.Expressions.ExpressionType);", "ExpressionType")]
    public void an_expression_tree_is_refused_where_its_type_is_named(string body, string pointsAt)
    {
        Assert.Equal(new[] { "MW0030: " + pointsAt }, Found(body));
    }

    [Fact]
    public void a_method_of_the_maps_that_takes_an_expression_is_refused_at_its_parameter()
    {
        Assert.Equal(new[] { "MW0030: Expression<Func<int, int>>" },
            Found("Apply(x => x + 1);", "static int Apply(System.Linq.Expressions.Expression<Func<int, int>> e) => 0;"));
    }

    [Theory]
    [InlineData("var q = new[] { 1, 2 }.AsQueryable();", "AsQueryable")]
    [InlineData("var l = new List<int> { 1 }; var n = l.AsQueryable().Where(x => x > 0).Count();", "AsQueryable")]
    [InlineData("IQueryable<int> q = null;", "IQueryable<int>")]
    [InlineData("IOrderedQueryable<int> q = null;", "IOrderedQueryable<int>")]
    [InlineData("System.Linq.IQueryable q = null;", "IQueryable")]
    [InlineData("var n = System.Linq.Queryable.Count(new int[0].AsQueryable());", "Queryable")]
    public void IQueryable_is_refused(string body, string pointsAt)
    {
        Assert.Equal("MW0030: " + pointsAt, Found(body)[0]);
    }

    [Fact]
    public void a_Queryable_call_through_its_type_is_refused_at_the_type_and_not_again_at_the_call()
    {
        Assert.Equal(new[] { "MW0030: Queryable", "MW0030: AsQueryable" }, Found("var n = System.Linq.Queryable.Count(new int[0].AsQueryable());"));
    }

    [Theory]
    [InlineData("Func<int, int> f = x => x + 1; var n = f(2);")]
    [InlineData("Action a = () => Run(p, u); a();")]
    [InlineData("var l = new List<int> { 1, 2, 3 }; var n = l.Where(x => x > 1).Select(x => x * 2).OrderBy(x => x).Sum();")]
    [InlineData("var a = new[] { 3, 1 }; var s = a.OrderByDescending(x => x).First() + a.Max() + a.AsEnumerable().Count();")]
    [InlineData("IEnumerable<int> q = new[] { 1 }; var n = q.Count(x => x > 0);")]
    [InlineData("Predicate<int> pr = x => x > 1; var b = new List<int> { 1 }.Exists(pr);")]
    public void a_Func_and_the_LINQ_of_lists_are_accepted(string body)
    {
        Assert.Empty(Found(body));
    }

    [Fact]
    public void the_messages_say_what_to_write()
    {
        Assert.Equal(new[]
        {
            "'Expression' is an expression tree, which the game's Lua cannot make: its lambda is a plain function, so Compile(), Body and Parameters fail when they run; write a Func<...> (or an Action) and call it",
            "'AsQueryable' is IQueryable, which the game's Lua core does not have (Queryable is missing), so it fails when it runs; use an IEnumerable: LINQ on a list or an array (Where, Select, OrderBy) works",
        }, MapCode.Messages("System.Linq.Expressions.Expression<Func<int, int>> e = x => x + 1; var q = new[] { 1 }.AsQueryable();"));
    }

    [Fact]
    public void build_time_and_test_code_is_left_alone()
    {
        Assert.Empty(MapCode.CheckWithTestProject("true", "System.Linq.Expressions.Expression<Func<int, int>> e = x => x + 1; var q = new[] { 1 }.AsQueryable();"));
    }
}
