using System.Reflection;
using System.Reflection.Emit;
using Moonwell.Engine;
using Moonwell.Hosting;

namespace Moonwell.Tests;

/// <summary>
/// Which members of <see cref="IWorld"/> and the package worlds change the game: those whose code in the world's Native
/// class (<see cref="NativeWorld"/>, <c>NativeFramesWorld</c> and the rest) reaches a native tagged <c>[ChangesState]</c>
/// or <c>[CreatesHandle]</c>, the tags the analyzer refuses inside <c>Local.For</c>. Read from the compiled code, so a new
/// member is marked by the natives it calls.
/// </summary>
internal static class GameChanging
{
    private static readonly Dictionary<short, OpCode> opCodes = typeof(OpCodes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => (OpCode)field.GetValue(null)!)
        .ToDictionary(code => code.Value);

    /// <summary>
    /// The reviewed list of members Moonwell calls on one machine on purpose, though a native of theirs carries a tag:
    /// the tags call every native they do not list a change of state. Each is safe on one machine by what the game is
    /// known to do, and none has been seen in a game with two players, so this is also the list to try first online.
    /// A member is added here only when a case's two machines differ by it.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> OneMachine = new Dictionary<string, string>
    {
        ["ShowQuest"] = "QuestSetEnabled: a quest shown to one player is made on every machine and enabled at theirs",
        ["CinematicSounds"] = "SetCineModeVolumeGroupsBJ: a cinematic changes only its watchers' sound mix (decision 208)",
        ["ColourBolt"] = "SetLightningColor: a colour set on a lightning for one viewer is asked of the game at that player's machine only; a colour is no handle and nothing shared reads it (not checked in the game)",
        ["MakeText"] = "CreateTextTag: one player's floating text is made on their machine only (decision 201); the game counts text tags apart from handle ids",
        ["EndText"] = "DestroyTextTag: ends a text made on this machine only (decision 201)",
        ["IFramesWorld.ClickFrame"] = "BlzFrameClick on the game's top bar buttons: opens the menu, allies, quests or log dialog on that player's screen (J162; the map's own click, seen 11-20)",
        ["ReadPreload"] = "Preloader, through an ability's tooltips: a player's file is read on that player's machine, and what it holds is shared after",
        ["ITerrainWorld.SetRightCorner"] = "TerrainDeformCrater: a load's look sets this machine's ground right by what this machine read; a crater took no handle id (duration 0, 11-14), and the look's pace and timers follow shared state only",
    };

    /// <summary>
    /// Every world the runtime and the packages talk to, each with the class that implements it on the game. A package
    /// world added since is found by <c>TwinTests.Every_world_is_recorded</c>.
    /// </summary>
    public static readonly IReadOnlyList<Type> AllWorlds =
    [
        typeof(IWorld),
        typeof(IAreaWorld),
        typeof(IDamageWorld),
        typeof(IFramesWorld),
        typeof(IInputWorld),
        typeof(IKeyWorld),
        typeof(IInteractionWorld),
        typeof(IPathingWorld),
        typeof(IPhysicsWorld),
        typeof(ITerrainWorld),
#if DEBUG
        typeof(IDebugWorld),
#endif
    ];

    /// <summary>The class that implements a world on the game: the one Native class of its assembly that implements it.</summary>
    public static Type NativeOf(Type world)
    {
        return world.Assembly.GetTypes().Single(type => type.IsClass && type.Name.StartsWith("Native", StringComparison.Ordinal) && world.IsAssignableFrom(type));
    }

    /// <summary>A member's name in the reviewed lists: its own name for IWorld's, its world's name and its own for a package world's.</summary>
    public static string Name(MethodInfo member)
    {
        return member.DeclaringType == typeof(IWorld) ? member.Name : member.DeclaringType!.Name + "." + member.Name;
    }

    // Read before Members and OneMachineMembers, which are found from them.
    private static readonly HashSet<Type> nativeWorlds = AllWorlds.Select(NativeOf).ToHashSet();

    /// <summary>Each member that changes the game on every machine, with the tagged natives it reaches.</summary>
    public static readonly IReadOnlyDictionary<MethodInfo, string[]> Members = Find(false);

    /// <summary>The members of OneMachine, with the tagged natives they reach.</summary>
    public static readonly IReadOnlyDictionary<MethodInfo, string[]> OneMachineMembers = Find(true);

    private static Dictionary<MethodInfo, string[]> Find(bool oneMachine)
    {
        var found = new Dictionary<MethodInfo, string[]>();
        foreach (var world in AllWorlds)
        {
            var map = NativeOf(world).GetInterfaceMap(world);
            for (var i = 0; i < map.InterfaceMethods.Length; i++)
            {
                var natives = new SortedSet<string>(StringComparer.Ordinal);
                Collect(map.TargetMethods[i], natives, new HashSet<MethodBase>());
                if (natives.Count > 0 && OneMachine.ContainsKey(Name(map.InterfaceMethods[i])) == oneMachine)
                {
                    found[map.InterfaceMethods[i]] = natives.ToArray();
                }
            }
        }

        return found;
    }

    // Follows calls and method references inside the Native worlds and the classes the compiler nests in them for lambdas.
    private static void Collect(MethodBase method, SortedSet<string> natives, HashSet<MethodBase> seen)
    {
        if (!seen.Add(method))
        {
            return;
        }

        foreach (var called in Called(method))
        {
            if (called.DeclaringType == typeof(Natives))
            {
                if (called.IsDefined(typeof(ChangesStateAttribute)) || called.IsDefined(typeof(CreatesHandleAttribute)))
                {
                    natives.Add(called.Name);
                }
            }
            else if (IsNativeWorlds(called.DeclaringType))
            {
                Collect(called, natives, seen);
            }
        }
    }

    private static bool IsNativeWorlds(Type? type)
    {
        for (; type != null; type = type.DeclaringType)
        {
            if (nativeWorlds.Contains(type))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<MethodBase> Called(MethodBase method)
    {
        var il = method.GetMethodBody()?.GetILAsByteArray() ?? [];
        var typeArguments = method.DeclaringType!.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
        var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
        for (var at = 0; at < il.Length;)
        {
            short value = il[at++];
            if (value == 0xFE)
            {
                value = unchecked((short)(0xFE00 | il[at++]));
            }

            var code = opCodes[value];
            switch (code.OperandType)
            {
                case OperandType.InlineMethod:
                    yield return method.Module.ResolveMethod(BitConverter.ToInt32(il, at), typeArguments, methodArguments)!;
                    at += 4;
                    break;
                case OperandType.InlineSwitch:
                    at += 4 + 4 * BitConverter.ToInt32(il, at);
                    break;
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    at += 1;
                    break;
                case OperandType.InlineVar:
                    at += 2;
                    break;
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    at += 8;
                    break;
                default:
                    at += 4;
                    break;
            }
        }
    }
}
