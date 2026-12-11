using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Moonwell.Build;
using Xunit.Abstractions;

namespace Moonwell.Lua.Tests;

/// <summary>
/// The insertion-ordered Dictionary (moonwell.ordered.lua, the map class's OrderedDictionaries, J245): its entries come in the
/// order .NET's Dictionary gives them after any run of adds, sets, removes and clears (checked against .NET's own over random runs),
/// it throws what the plain Dictionary throws, and its cost against the plain Dictionary is timed (the times are in the guide's
/// "Dictionary order"; dotnet test --logger "console;verbosity=detailed" shows them). Each runs in NLua's Lua 5.4 on CSharp.lua's
/// core files and the ordered file, as a map's script has them, so the times compare one Dictionary with the other, not with the
/// game's Lua.
/// </summary>
public class OrderedDictionaryTests
{
    private readonly ITestOutputHelper output;

    public OrderedDictionaryTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    // A Lua with CSharp.lua's core files and, when asked, the ordered Dictionary; the files are the ones a map build links.
    private static NLua.Lua Make(bool ordered)
    {
        var folder = TempFolders.Create("moonwell-lua-");
        try
        {
            var files = ScriptLibraries.Extract(Path.Combine(AppContext.BaseDirectory, "Moonwell.Lua.Tests.dll"), folder.FullName, false, ordered);
            var lua = new NLua.Lua();
            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                // The Moonwell runtime's own files need the game's types; the ordered Dictionary needs only the core system.
                if (name is "types.lua" or "moonwell.lua")
                {
                    continue;
                }

                lua.DoString(File.ReadAllText(file), name);
            }

            return lua;
        }
        finally
        {
            folder.Delete(true);
        }
    }

    private static string Run(NLua.Lua lua, string code)
    {
        return (string)lua.DoString(code)[0];
    }

    private const string Helpers = @"
local function name(e) return type(e) == 'table' and (getmetatable(e).__name__:gsub('^.*%.', '')) or tostring(e) end
local function b(x) return x and 'true' or 'false' end
local function caught(f, ...)
  local ok, e = pcall(f, ...)
  return ok and 'ok' or name(e)
end
local function listing(d)
  local t = {}
  for _, p in System.each(d) do t[#t + 1] = tostring(p[1]) .. ':' .. tostring(p[2]) end
  return table.concat(t, ',')
end
local function keys(d)
  local t = {}
  for _, k in System.each(d:getKeys()) do t[#t + 1] = tostring(k) end
  return table.concat(t, ',')
end
local function values(d)
  local t = {}
  for _, v in System.each(d:getValues()) do t[#t + 1] = tostring(v) end
  return table.concat(t, ',')
end
";

    [Fact]
    public void Entries_come_in_the_order_they_were_added_and_a_removed_ones_place_is_taken_next()
    {
        var lua = Make(true);

        var result = Run(lua, Helpers + @"
local d = System.Dictionary(System.String, System.Int32)()
for i, k in ipairs({ 'pear', 'apple', 'zebra', 'mango', 'kiwi', 'fig', 'lime' }) do d:set(k, i) end
local first = listing(d)
d:Remove('zebra')
d:Remove('apple')
d:set('plum', 8)
d:set('date', 9)
d:set('nut', 10)
d:set('pear', 11)
return first .. '|' .. listing(d) .. '|' .. keys(d) .. '|' .. values(d) .. '|' .. d:getCount()");

        // .NET: Remove(zebra) frees place 3, Remove(apple) place 2; plum takes 2 (the last freed), date 3, nut the next place; pear is set in place.
        Assert.Equal(
            "pear:1,apple:2,zebra:3,mango:4,kiwi:5,fig:6,lime:7|pear:11,plum:8,date:9,mango:4,kiwi:5,fig:6,lime:7,nut:10|pear,plum,date,mango,kiwi,fig,lime,nut|11,8,9,4,5,6,7,10|8",
            result);
        var net = new Dictionary<string, int>();
        var number = 0;
        foreach (var key in new[] { "pear", "apple", "zebra", "mango", "kiwi", "fig", "lime" })
        {
            net[key] = ++number;
        }

        var firstNet = string.Join(",", net.Select(pair => pair.Key + ":" + pair.Value));
        net.Remove("zebra");
        net.Remove("apple");
        net["plum"] = 8;
        net["date"] = 9;
        net["nut"] = 10;
        net["pear"] = 11;
        Assert.Equal(firstNet + "|" + string.Join(",", net.Select(pair => pair.Key + ":" + pair.Value)), string.Join("|", result.Split('|').Take(2)));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void Every_run_of_adds_removes_and_clears_lists_as_NET_does(int seed, bool strings)
    {
        var random = new Random(seed);
        var net = new Dictionary<string, int>();
        var script = new StringBuilder(Helpers);
        script.Append("local D = System.Dictionary(System.String, System.Int32)()\nlocal d = D\nlocal out = {}\n");
        var expected = new List<string>();
        for (var step = 0; step < 4000; step++)
        {
            var key = (strings ? "k" : "") + random.Next(60).ToString(CultureInfo.InvariantCulture);
            var value = random.Next(1000);
            var kind = random.Next(100);
            if (kind < 40)
            {
                net[key] = value;
                script.Append(CultureInfo.InvariantCulture, $"d:set('{key}', {value})\n");
            }
            else if (kind < 55)
            {
                var added = net.TryAdd(key, value);
                script.Append(CultureInfo.InvariantCulture, $"out[#out + 1] = b(d:TryAdd('{key}', {value})) .. '{added.ToString().ToLowerInvariant()}'\n");
                expected.Add(added.ToString().ToLowerInvariant() + added.ToString().ToLowerInvariant());
            }
            else if (kind < 95)
            {
                var removed = net.Remove(key);
                script.Append(CultureInfo.InvariantCulture, $"out[#out + 1] = b(d:Remove('{key}')) .. '{removed.ToString().ToLowerInvariant()}'\n");
                expected.Add(removed.ToString().ToLowerInvariant() + removed.ToString().ToLowerInvariant());
            }
            else
            {
                net.Clear();
                script.Append("d:Clear()\n");
            }

            if (step % 25 == 0)
            {
                script.Append("out[#out + 1] = listing(d) .. '/' .. keys(d) .. '/' .. values(d)\n");
                expected.Add(string.Join(",", net.Select(pair => pair.Key + ":" + pair.Value)) + "/" + string.Join(",", net.Keys) + "/" + string.Join(",", net.Values));
            }
        }

        script.Append("return table.concat(out, '\\n')");
        var lua = Make(true);

        var result = Run(lua, script.ToString());

        Assert.Equal(string.Join("\n", expected), result);
    }

    [Fact]
    public void It_throws_what_the_plain_Dictionary_throws_and_keeps_nil_values()
    {
        var script = Helpers + @"
local D = System.Dictionary(System.String, System.Object)
local d = D()
d:set('a', 1)
d:set('n', nil)
local found, value = d:TryGetValue('n')
local missing, missingValue = d:TryGetValue('x')
local out = {
  caught(d.AddKeyValue, d, 'a', 2),
  caught(d.get, d, 'x'),
  caught(d.get, d, nil),
  caught(d.set, d, nil, 1),
  b(found) .. tostring(value) .. b(missing) .. tostring(missingValue),
  b(d:ContainsKey('n')) .. b(d:ContainsValue(nil)) .. b(d:ContainsValue(1)) .. b(d:ContainsValue(7)),
  caught(function () for _, p in System.each(d) do d:set('b', 2) end end),
  caught(function () for _, p in System.each(d) do d:Remove('a') end end),
  d:getCount(),
}
d:Clear()
out[#out + 1] = d:getCount() .. listing(d)
d:set('q', 1)
d:set('r', 2)
local copied = D(d)
copied:set('s', 3)
out[#out + 1] = listing(copied) .. '/' .. listing(d)
return table.concat(out, '|')";
        var lua = Make(true);

        var result = Run(lua, script);

        Assert.Equal(
            "ArgumentException|KeyNotFoundException|ArgumentNullException|ArgumentNullException|truenilfalsenil|truetruetruefalse|InvalidOperationException|InvalidOperationException|2|0|q:1,r:2,s:3/q:1,r:2",
            result);
    }

    [Fact]
    public void A_Dictionary_with_a_comparer_is_the_ordered_one_CSharpLua_has_and_the_plain_one_is_left_when_not_asked()
    {
        var plain = Make(false);
        var ordered = Make(true);
        var script = Helpers + @"
local comparer = System.EqualityComparer(System.String).getDefault()
local d = System.Dictionary(System.String, System.Int32)(comparer)
d:set('b', 1)
d:set('a', 2)
return listing(d) .. '|' .. b(System.Dictionary(System.String, System.Int32)().ix ~= nil)";

        Assert.Equal("b:1,a:2|false", Run(plain, script));
        Assert.Equal("b:1,a:2|true", Run(ordered, script));
    }

    [Fact]
    public void The_ordered_Dictionary_costs_this_much_against_the_plain_one()
    {
        const int Count = 300000;
        const int Reps = 7;
        var script = @"
local N = _G.N
local intKeys, stringKeys, intMissing, stringMissing = {}, {}, {}, {}
for i = 1, N do intKeys[i] = i * 7 + 1000; stringKeys[i] = 'unit' .. i; intMissing[i] = i * 7 + 1001; stringMissing[i] = 'none' .. i end
local clock = os.clock
local function best(a, b) if a == nil or b < a then return b end return a end
local function measure(D, keys, missing)
  local result = {}
  for rep = 1, " + Reps + @" do
    collectgarbage()
    local before = collectgarbage('count')
    local d = D()
    local t = clock()
    for i = 1, N do d:AddKeyValue(keys[i], i) end
    result.insert = best(result.insert, clock() - t)
    result.memory = (collectgarbage('count') - before) * 1024 / N
    t = clock()
    local sum = 0
    for i = 1, N do sum = sum + d:get(keys[i]) end
    result.lookup = best(result.lookup, clock() - t)
    t = clock()
    for i = 1, N do d:set(keys[i], i + 1) end
    result.set = best(result.set, clock() - t)
    t = clock()
    for i = 1, N do local found = d:TryGetValue(missing[i]) end
    result.miss = best(result.miss, clock() - t)
    t = clock()
    local count = 0
    for _, pair in System.each(d) do count = count + pair[2] end
    result.iterate = best(result.iterate, clock() - t)
    t = clock()
    for i = 1, N, 2 do d:Remove(keys[i]) end
    result.remove = best(result.remove, clock() - t)
    t = clock()
    for i = 1, N, 2 do d:AddKeyValue(keys[i], i) end
    result.readd = best(result.readd, clock() - t)
  end
  return result
end
local function line(r)
  return string.format('%.0f %.0f %.0f %.0f %.0f %.0f %.0f, %.0f bytes an entry', r.insert * 1000, r.lookup * 1000, r.set * 1000, r.miss * 1000, r.iterate * 1000, r.remove * 1000, r.readd * 1000, r.memory)
end
return line(measure(System.Dictionary(System.Int32, System.Int32), intKeys, intMissing)) .. '|' .. line(measure(System.Dictionary(System.String, System.Int32), stringKeys, stringMissing))";
        var plain = Make(false);
        var ordered = Make(true);

        // Each side twice, the faster of each phase kept, so what else the machine does moves the numbers least.
        var plainTimes = Run(plain, "N = " + Count + "\n" + script);
        var orderedTimes = Run(ordered, "N = " + Count + "\n" + script);

        output.WriteLine($"{Count} entries, best of {Reps}; ms for {Count} of: insert, lookup, set an existing key, lookup of a missing key, iterate, remove every other, add them again, and the memory of the entries");
        output.WriteLine("plain   (int | string): " + plainTimes);
        output.WriteLine("ordered (int | string): " + orderedTimes);
        Assert.Equal(2, plainTimes.Split('|').Length);
        Assert.Equal(2, orderedTimes.Split('|').Length);
    }
}
