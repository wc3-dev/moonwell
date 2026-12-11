using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Moonwell.Analyzers;

/// <summary>What a declared class's constructor reaches of the game (MW0070), read through the map's own code it calls.</summary>
internal static class GameReach
{
    // The calls and the objects made in a member's code, without a lambda or a local function, which may run later in the game.
    internal static IEnumerable<SyntaxNode> Walk(SyntaxNode member) =>
        member.DescendantNodes(child => child is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or AttributeListSyntax))
            .Where(node => node is SimpleNameSyntax or BaseObjectCreationExpressionSyntax or ConstructorInitializerSyntax);

    // What a call, member or new at a node reaches of the game, with the map's own members it goes through; null for nothing.
    internal static (string What, string Path)? Reached(Compilation compilation, SyntaxNode node, HashSet<ISymbol> seen, int depth, CancellationToken cancel)
    {
        var symbol = compilation.GetSemanticModel(node.SyntaxTree).GetSymbolInfo(node, cancel).Symbol;
        if (symbol is not (IMethodSymbol or IPropertySymbol) || HasMark(symbol, "BuildSafeAttribute"))
        {
            return null;
        }

        if (IsNativeFunction(symbol))
        {
            return (symbol.ContainingType.Name + "." + symbol.Name, string.Empty);
        }

        if (IsMoonwellCode(symbol.ContainingAssembly))
        {
            return HasMark(symbol, "CreatesHandleAttribute") || HasMark(symbol, "ChangesStateAttribute") || HasMark(symbol, "DesyncsAttribute")
                ? (Display(symbol), string.Empty)
                : null;
        }

        if (depth >= 8 || !seen.Add(symbol.OriginalDefinition))
        {
            return null;
        }

        foreach (var reference in symbol.OriginalDefinition.DeclaringSyntaxReferences)
        {
            foreach (var inner in Walk(reference.GetSyntax(cancel)))
            {
                if (Reached(compilation, inner, seen, depth + 1, cancel) is { } reached)
                {
                    return (reached.What, reached.Path.Length == 0 ? Display(symbol) : Display(symbol) + " > " + reached.Path);
                }
            }
        }

        return null;
    }

    private static string Display(ISymbol symbol) => symbol.ContainingType.Name + "." + (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } ? symbol.ContainingType.Name : symbol.Name);

    // A member of Moonwell's Natives, the game's own functions.
    private static bool IsNativeFunction(ISymbol symbol) =>
        symbol.ContainingType is { Name: "Natives", ContainingNamespace: { Name: "Moonwell", ContainingNamespace.IsGlobalNamespace: true } };

    // Moonwell's own packages, but for the objects the build reads, its code for the build and the maths.
    private static bool IsMoonwellCode(IAssemblySymbol? assembly) =>
        assembly?.Name is { } name && (name == "Moonwell" || name.StartsWith("Moonwell.", System.StringComparison.Ordinal))
        && name is not ("Moonwell.Objects" or "Moonwell.BuildTime" or "Moonwell.Maths");

    // Whether a member, the property it is an accessor of, or a class around it has a mark of Moonwell's.
    private static bool HasMark(ISymbol symbol, string mark)
    {
        if (Marked(symbol, mark) || (symbol is IMethodSymbol { AssociatedSymbol: { } associated } && Marked(associated, mark)))
        {
            return true;
        }

        for (var at = symbol.ContainingType; at != null; at = at.ContainingType)
        {
            if (Marked(at, mark))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Marked(ISymbol symbol, string mark) =>
        symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == mark && attribute.AttributeClass.ContainingNamespace is { Name: "Moonwell", ContainingNamespace.IsGlobalNamespace: true });
}
