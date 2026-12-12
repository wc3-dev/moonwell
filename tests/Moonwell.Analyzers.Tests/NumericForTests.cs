namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0071: a for loop that CSharp.lua writes as a numeric Lua for, which reads its bound once before the first pass, whose
/// body changes the size of the collection the bound reads. The conditions are the fork's (GetNumericalForStatement and
/// IsFixedValueExpression), read from its source on 2026-12-12.
/// </summary>
public class NumericForTests
{
    private const string Members = """
        static List<int> Field = new();
        static List<int> Prop { get; } = new();
        sealed class Holder { public List<int> Items = new(); }
        static void Bump(ref int i) { i++; }
        static int Size() => 3;
        static void Grow(List<int> items) { items.Add(1); }
        """;

    private static List<string> Resized(string body, string members) =>
        MapCode.Check(body, members).Where(found => found.StartsWith("MW0071", StringComparison.Ordinal)).ToList();

    private static List<string> Found(string body) =>
        MapCode.Check("var group = new List<int> { 1, 2 }; var other = new List<int>(); var more = true; var queue = new Queue<int>(); var stack = new Stack<int>(); var holder = new Holder();\n" + body, Members)
            .Where(found => found.StartsWith("MW0071", StringComparison.Ordinal)).ToList();

    // ---- reported ----

    [Fact]
    public void an_add_to_the_list_the_loop_is_bounded_by_is_reported()
    {
        Assert.Equal(new[] { "MW0071: group.Add(member - 1)" }, Found("""
            for (var next = 0; next < group.Count; next++)
            {
                var member = group[next];
                if (member > 0) { group.Add(member - 1); }
            }
            """));
    }

    [Fact]
    public void a_remove_without_changing_the_loop_variable_is_reported()
    {
        Assert.Equal(new[] { "MW0071: group.RemoveAt(i)" }, Found("for (var i = 0; i < group.Count; i++) { if (group[i] == 0) { group.RemoveAt(i); } }"));
    }

    [Theory]
    [InlineData("group.Add(1);", "group.Add(1)")]
    [InlineData("group.AddRange(other);", "group.AddRange(other)")]
    [InlineData("group.Insert(0, 1);", "group.Insert(0, 1)")]
    [InlineData("group.InsertRange(0, other);", "group.InsertRange(0, other)")]
    [InlineData("group.Remove(1);", "group.Remove(1)")]
    [InlineData("group.RemoveAt(0);", "group.RemoveAt(0)")]
    [InlineData("group.RemoveAll(x => x > 1);", "group.RemoveAll(x => x > 1)")]
    [InlineData("group.RemoveRange(0, 1);", "group.RemoveRange(0, 1)")]
    [InlineData("group.Clear();", "group.Clear()")]
    public void each_list_call_that_changes_the_size_is_reported(string statement, string at)
    {
        Assert.Equal(new[] { "MW0071: " + at }, Found("for (var i = 0; i < group.Count; i++) { " + statement + " }"));
    }

    [Theory]
    [InlineData("for (var i = 0; i < queue.Count; i++) { queue.Enqueue(i); }", "queue.Enqueue(i)")]
    [InlineData("for (var i = 0; i < queue.Count; i++) { queue.Dequeue(); }", "queue.Dequeue()")]
    [InlineData("for (var i = 0; i < stack.Count; i++) { stack.Push(i); }", "stack.Push(i)")]
    [InlineData("for (var i = 0; i < stack.Count; i++) { stack.Pop(); }", "stack.Pop()")]
    public void a_queue_or_a_stack_changed_in_the_loop_is_reported(string loop, string at)
    {
        Assert.Equal(new[] { "MW0071: " + at }, Found(loop));
    }

    [Theory]
    [InlineData("for (var i = 0; i <= group.Count - 1; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; ++i) { group.Add(i); }")]
    [InlineData("for (var i = 0; i != group.Count; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i += 2) { group.Add(i); }")]
    [InlineData("for (var i = 9; i > group.Count; i--) { group.Add(i); }")]
    [InlineData("for (var i = 9; i >= group.Count; i -= 3) { group.Add(i); }")]
    [InlineData("for (long i = 0; i < group.Count; i++) { group.Add(1); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { foreach (var x in other) { group.Add(x); } }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { if (more) group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); continue; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); more = false; }")]
    public void other_forms_the_compiler_writes_as_a_numeric_for_are_reported(string loop)
    {
        Assert.Single(Found(loop));
    }

    [Theory]
    [InlineData("for (var i = 0; i < Field.Count; i++) { Field.Add(i); }")]
    [InlineData("for (var i = 0; i < Prop.Count; i++) { Prop.RemoveAt(i); }")]
    [InlineData("for (var i = 0; i < holder.Items.Count; i++) { holder.Items.Add(i); }")]
    [InlineData("for (var i = 0; i < Code.Field.Count; i++) { Field.Add(i); }")]
    public void a_field_a_property_and_a_chain_read_the_same_way_are_reported(string loop)
    {
        Assert.Single(Found(loop));
    }

    [Fact]
    public void a_parameter_is_reported()
    {
        const string fill = "static void Fill(List<int> items) { for (var i = 0; i < items.Count; i++) { items.Add(i); } }";

        Assert.Equal(new[] { "MW0071: items.Add(i)" }, Resized("Fill(new List<int>());", Members + fill));
    }

    [Fact]
    public void a_break_of_an_inner_loop_or_a_switch_does_not_leave_this_loop()
    {
        Assert.Equal(new[] { "MW0071: group.Add(x)" }, Found("for (var i = 0; i < group.Count; i++) { foreach (var x in other) { group.Add(x); break; } }"));
        Assert.Equal(new[] { "MW0071: group.Add(i)" }, Found("for (var i = 0; i < group.Count; i++) { switch (i) { case 1: group.Add(i); break; } }"));
    }

    [Fact]
    public void a_throw_inside_a_try_does_not_leave_this_loop()
    {
        Assert.Single(Found("for (var i = 0; i < group.Count; i++) { try { group.Add(i); throw new Exception(); } catch (Exception) { } }"));
    }

    [Fact]
    public void each_change_in_one_loop_is_reported()
    {
        Assert.Equal(new[] { "MW0071: group.Add(i)", "MW0071: group.RemoveAt(0)" }, Found("for (var i = 0; i < group.Count; i++) { group.Add(i); group.RemoveAt(0); }"));
    }

    // ---- kept as a while by the compiler ----

    [Theory]
    [InlineData("for (var i = 0; i < group.Count && more; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count || more; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { if (group[i] == 0) { group.RemoveAt(i); i--; } }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); i--; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); --i; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); i = 5; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); i += 2; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); Bump(ref i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); var read = () => i; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); int Twice() => i * 2; }")]
    [InlineData("for (var i = 0; i < group.Count(); i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < Size(); i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count + Size(); i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < (group.Count); i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group = new List<int>(); group.Add(i); }")]
    [InlineData("for (var i = 0; i < holder.Items.Count; i++) { holder.Items = new List<int>(); holder.Items.Add(i); }")]
    [InlineData("for (var i = 0; i < holder.Items.Count; i++) { holder = new Holder(); holder.Items.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { Reset(ref group); group.Add(i); }")]
    [InlineData("for (var d = 0.0; d < group.Count; d++) { group.Add(1); }")]
    [InlineData("for (var i = 0; group.Count > i; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i--) { group.Add(i); }")]
    [InlineData("for (int i = 0, j = 0; i < group.Count; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++, more = !more) { group.Add(i); }")]
    [InlineData("var k = 0; for (; k < group.Count; k++) { group.Add(k); }")]
    public void a_loop_the_compiler_keeps_as_a_while_is_not_reported(string loop)
    {
        Assert.Empty(Resized("var group = new List<int> { 1, 2 }; var more = true; var holder = new Holder();\n" + loop, Members + "\nstatic void Reset(ref List<int> items) { items = new(); }"));
    }

    // ---- left alone ----

    [Theory]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Add(i); break; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { if (group[i] == 0) { group.RemoveAt(i); break; } }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { if (group[i] == 0) { group.RemoveAt(i); return; } }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { group.Clear(); throw new InvalidOperationException(); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { switch (i) { default: group.Add(0); return; } }")]
    public void a_change_directly_before_leaving_the_loop_is_not_reported(string loop)
    {
        Assert.Empty(Found(loop));
    }

    [Fact]
    public void a_change_in_a_return_is_not_reported()
    {
        const string take = "static bool Take(List<int> items) { for (var i = 0; i < items.Count; i++) { return items.Remove(1); } return false; }";

        Assert.Empty(Resized("Take(new List<int>());", Members + take));
    }

    [Theory]
    [InlineData("for (var i = 0; i < group.Count; i++) { other.Add(i); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { other.Clear(); }")]
    [InlineData("for (var i = 0; i < holder.Items.Count; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < Field.Count; i++) { Prop.Add(i); }")]
    public void a_loop_over_a_different_collection_than_the_one_changed_is_not_reported(string loop)
    {
        Assert.Empty(Found(loop));
    }

    [Theory]
    [InlineData("var copy = group.ToList(); for (var i = 0; i < copy.Count; i++) { group.Add(copy[i]); }")]
    [InlineData("var copy = group.ToArray(); for (var i = 0; i < copy.Length; i++) { group.RemoveAt(0); }")]
    [InlineData("foreach (var x in group.ToList()) { group.Add(x); }")]
    [InlineData("var i = 0; while (i < group.Count) { group.Add(i); i++; }")]
    [InlineData("var i = 0; while (i < group.Count) { if (group[i] == 0) { group.RemoveAt(i); } else { i++; } }")]
    public void a_loop_over_a_copy_and_a_while_are_not_reported(string loop)
    {
        Assert.Empty(Found(loop));
    }

    [Theory]
    [InlineData("for (var i = 0; i < group.Count; i++) { group[i] = i; }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { var seen = group.Contains(i); group.Sort(); group.Reverse(); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { other.AddRange(group); }")]
    public void a_call_that_does_not_change_the_size_is_not_reported(string loop)
    {
        Assert.Empty(Found(loop));
    }

    [Theory]
    [InlineData("for (var i = 0; i < group.Count; i++) { Action grow = () => group.Add(i + 1); }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { void Grow() { group.Add(1); } }")]
    [InlineData("for (var i = 0; i < group.Count; i++) { Grow(group); }")]
    public void a_call_in_a_lambda_or_another_method_is_not_followed(string loop)
    {
        Assert.Empty(Found(loop));
    }

    [Theory]
    [InlineData("var n = group.Count; for (var i = 0; i < n; i++) { group.Add(i); }")]
    [InlineData("for (var i = 0; i < 3; i++) { group.Add(i); }")]
    public void a_bound_that_is_not_the_collections_count_is_not_reported(string loop)
    {
        Assert.Empty(Found(loop));
    }

    [Fact]
    public void the_message_says_what_happens_and_what_to_write()
    {
        var message = MapCode.Messages("var group = new List<int>(); for (var i = 0; i < group.Count; i++) { group.Add(i); }").Single(text => text.Contains("group.Add(i)"));

        Assert.Contains("'group.Add(i)' changes the size of 'group'", message);
        Assert.Contains("a while loop that reads group.Count on each pass, or loop over a copy", message);
    }
}
