using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Moonwell.Analyzers;

/// <summary>
/// MW0071: a for loop that CSharp.lua writes as a numeric Lua for, which reads its bound once before the first pass, whose
/// body changes the size of the collection the bound reads. The conditions are the fork's own (GetNumericalForStatement and
/// IsFixedValueExpression in LuaSyntaxNodeTransform.Helper.cs), read from its source on 2026-12-12.
/// </summary>
internal static class NumericFor
{
    private static readonly HashSet<string> Changing = new()
    {
        "Add", "AddRange", "Insert", "InsertRange", "Remove", "RemoveAt", "RemoveAll", "RemoveRange", "Clear", "Enqueue", "Dequeue", "Push", "Pop",
    };

    // shortcut: a bound that is a local or a constant holding a count read before the loop (var n = list.Count) is not read as
    // the collection's, a `!=` condition and a step that is no constant are not read, and a call that changes the collection
    // through another method, through ?. or through an indexer (dictionary[key] = value) is not seen. The fork also follows
    // a call in the loop that assigns a field the bound reads and then keeps a while; this does not, so such a loop is reported.

    /// <summary>The calls in the body of a for statement that change the size of the collection its numeric Lua form reads once, each with the collection's text.</summary>
    public static List<(InvocationExpressionSyntax Call, string Collection)> Resizes(ForStatementSyntax node, SemanticModel model, CancellationToken cancel)
    {
        var found = new List<(InvocationExpressionSyntax, string)>();
        if (NumericalBound(node, model, cancel) is not { } receivers)
        {
            return found;
        }

        foreach (var call in node.Statement.DescendantNodesAndSelf(inside => inside is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<InvocationExpressionSyntax>())
        {
            if (call.Expression is MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access
                && Changing.Contains(access.Name.Identifier.ValueText)
                && Chain(access.Expression, model, cancel) is { } receiver
                && receivers.Any(bound => Same(bound, receiver))
                && model.GetSymbolInfo(call, cancel).Symbol is IMethodSymbol { IsStatic: false }
                && !LeavesLoop(call, node))
            {
                found.Add((call, access.Expression.ToString()));
            }
        }

        return found;
    }

    /// <summary>The collections the bound reads (x in x.Count) when the fork writes the loop as a numeric for; null when it keeps a while, or the bound reads none.</summary>
    private static List<List<ISymbol>>? NumericalBound(ForStatementSyntax node, SemanticModel model, CancellationToken cancel)
    {
        if (node.Declaration is not { Variables.Count: 1 } declaration || node.Condition is not BinaryExpressionSyntax condition || node.Incrementors.Count != 1
            || declaration.Variables[0] is not { Initializer: not null } variable
            || condition.Kind() is not (SyntaxKind.NotEqualsExpression or SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression
                or SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression)
            || model.GetDeclaredSymbol(variable, cancel) is not ILocalSymbol local
            || !IsInteger(local.Type)
            || condition.Left is not IdentifierNameSyntax { Identifier.ValueText: var name } || name != variable.Identifier.ValueText)
        {
            return null;
        }

        var kind = condition.Kind();
        var less = kind is SyntaxKind.NotEqualsExpression or SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression;
        var greater = kind is SyntaxKind.NotEqualsExpression or SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression;
        var step = node.Incrementors[0];
        var fits = step.Kind() switch
        {
            SyntaxKind.PreIncrementExpression or SyntaxKind.PostIncrementExpression => less && Operand(step) is IdentifierNameSyntax { Identifier.ValueText: var up } && up == name,
            SyntaxKind.PreDecrementExpression or SyntaxKind.PostDecrementExpression => greater && Operand(step) is IdentifierNameSyntax { Identifier.ValueText: var down } && down == name,
            SyntaxKind.AddAssignmentExpression => less && step is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: var add }, Right: var addBy } && add == name && model.GetConstantValue(addBy, cancel).HasValue,
            SyntaxKind.SubtractAssignmentExpression => greater && step is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: var sub }, Right: var subBy } && sub == name && model.GetConstantValue(subBy, cancel).HasValue,
            _ => false,
        };
        if (!fits || ChangesVariable(node.Statement, name) || CapturedByLambda(node.Statement, local, model, cancel))
        {
            return null;
        }

        var receivers = new List<List<ISymbol>>();
        return Fixed(condition.Right, node, model, cancel, receivers) && receivers.Count > 0 ? receivers : null;
    }

    private static ExpressionSyntax Operand(ExpressionSyntax step) =>
        step is PrefixUnaryExpressionSyntax prefix ? prefix.Operand : ((PostfixUnaryExpressionSyntax)step).Operand;

    private static bool IsInteger(ITypeSymbol type) =>
        type.SpecialType is SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64;

    // The fork reads the loop variable by its name: ++ and -- on it, an assignment to it, and it given as a ref or out argument.
    private static bool ChangesVariable(StatementSyntax body, string name)
    {
        foreach (var inside in body.DescendantNodesAndSelf())
        {
            var hit = inside switch
            {
                PrefixUnaryExpressionSyntax prefix => prefix.Kind() is SyntaxKind.PreDecrementExpression or SyntaxKind.PreIncrementExpression && IsName(prefix.Operand, name),
                PostfixUnaryExpressionSyntax postfix => postfix.Kind() is SyntaxKind.PostDecrementExpression or SyntaxKind.PostIncrementExpression && IsName(postfix.Operand, name),
                AssignmentExpressionSyntax assignment => IsName(assignment.Left, name),
                ArgumentSyntax argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) && IsName(argument.Expression, name),
                _ => false,
            };
            if (hit)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsName(ExpressionSyntax expression, string name) => expression is IdentifierNameSyntax { Identifier.ValueText: var text } && text == name;

    // A lambda or a local function in the body that uses the variable: the fork keeps a while for it.
    private static bool CapturedByLambda(StatementSyntax body, ILocalSymbol local, SemanticModel model, CancellationToken cancel)
    {
        return body.DescendantNodesAndSelf()
            .Where(inside => inside is ParenthesizedLambdaExpressionSyntax or SimpleLambdaExpressionSyntax or LocalFunctionStatementSyntax)
            .SelectMany(closure => closure.DescendantNodes().OfType<IdentifierNameSyntax>())
            .Any(identifier => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(identifier, cancel).Symbol, local));
    }

    /// <summary>IsFixedValueExpression of the fork: a constant, an unassigned local or parameter, a binary of such, or x.Count or x.Length of an unassigned x; the Count and Length receivers are added to receivers.</summary>
    private static bool Fixed(ExpressionSyntax expression, ForStatementSyntax loop, SemanticModel model, CancellationToken cancel, List<List<ISymbol>> receivers)
    {
        if (model.GetConstantValue(expression, cancel).HasValue)
        {
            return true;
        }

        if (expression is BinaryExpressionSyntax binary)
        {
            return Fixed(binary.Right, loop, model, cancel, receivers) && Fixed(binary.Left, loop, model, cancel, receivers);
        }

        var symbol = model.GetSymbolInfo(expression, cancel).Symbol;
        switch (symbol)
        {
            case ILocalSymbol or IParameterSymbol:
                return !Assigned(symbol, loop, model, cancel);
            case IFieldSymbol { IsReadOnly: true }:
                return true;
            case IFieldSymbol or IPropertySymbol:
                if (expression is not MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access
                    || Assigned(symbol, loop, model, cancel) || !ReceiverUnassigned(access, loop, model, cancel))
                {
                    return false;
                }

                if (symbol is IPropertySymbol { Name: "Count" or "Length", IsStatic: false } && Chain(access.Expression, model, cancel) is { } receiver)
                {
                    receivers.Add(receiver);
                }

                return true;
            default:
                return false;
        }
    }

    private static bool ReceiverUnassigned(MemberAccessExpressionSyntax access, ForStatementSyntax loop, SemanticModel model, CancellationToken cancel)
    {
        for (var expression = access.Expression; ; )
        {
            if (model.GetSymbolInfo(expression, cancel).Symbol is { } symbol && Assigned(symbol, loop, model, cancel))
            {
                return false;
            }

            if (expression is not MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } inner)
            {
                return true;
            }

            expression = inner.Expression;
        }
    }

    // An assignment to the symbol in the loop, or the symbol given as a ref or out argument (SymbolAssignmentSearcher of the fork).
    private static bool Assigned(ISymbol symbol, ForStatementSyntax loop, SemanticModel model, CancellationToken cancel)
    {
        foreach (var inside in loop.DescendantNodesAndSelf())
        {
            if (inside is AssignmentExpressionSyntax assignment && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(assignment.Left, cancel).Symbol, symbol))
            {
                return true;
            }

            if (inside is ArgumentSyntax { RefKindKeyword.RawKind: not (int)SyntaxKind.None } argument
                && argument.Parent?.Parent is InvocationExpressionSyntax
                && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(argument.Expression, cancel).Symbol, symbol))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The symbols a read of a local, a parameter, a field or a property goes through (this.items is items); null for any other expression.</summary>
    private static List<ISymbol>? Chain(ExpressionSyntax expression, SemanticModel model, CancellationToken cancel)
    {
        switch (expression)
        {
            case ThisExpressionSyntax:
                return new List<ISymbol>();
            case IdentifierNameSyntax name:
                var read = model.GetSymbolInfo(name, cancel).Symbol;
                return read switch
                {
                    ILocalSymbol or IParameterSymbol or IFieldSymbol => new List<ISymbol> { read },
                    IPropertySymbol { IsIndexer: false } => new List<ISymbol> { read },
                    INamedTypeSymbol or INamespaceSymbol => new List<ISymbol>(),
                    _ => null,
                };
            case MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access:
                // A type or a namespace in front (Code.Field, Map.Code.Field) is no part of what is read.
                if (model.GetSymbolInfo(access.Name, cancel).Symbol is INamedTypeSymbol or INamespaceSymbol)
                {
                    return Chain(access.Expression, model, cancel);
                }

                if (Chain(access.Expression, model, cancel) is { } before && model.GetSymbolInfo(access.Name, cancel).Symbol is IFieldSymbol or IPropertySymbol { IsIndexer: false })
                {
                    before.Add(model.GetSymbolInfo(access.Name, cancel).Symbol!);
                    return before;
                }

                return null;
            default:
                return null;
        }
    }

    private static bool Same(List<ISymbol> a, List<ISymbol> b) =>
        a.Count == b.Count && a.Zip(b, (x, y) => SymbolEqualityComparer.Default.Equals(x, y)).All(same => same);

    // The call is a statement directly followed, in its block, by a return, a throw or a break that leaves this loop, or sits in a return or a throw: the bound is not read again.
    private static bool LeavesLoop(InvocationExpressionSyntax call, ForStatementSyntax loop)
    {
        var statement = call.Ancestors().OfType<StatementSyntax>().First();
        if (statement is ReturnStatementSyntax)
        {
            return true;
        }

        if (statement is ThrowStatementSyntax)
        {
            return !InsideTry(statement, loop);
        }

        if (statement is not ExpressionStatementSyntax { Expression: var expression } || expression != call)
        {
            return false;
        }

        var following = statement.Parent switch
        {
            BlockSyntax block => block.Statements,
            SwitchSectionSyntax section => section.Statements,
            _ => default,
        };
        var at = following.IndexOf(statement);
        if (at < 0 || at + 1 >= following.Count)
        {
            return false;
        }

        var next = following[at + 1];
        return next switch
        {
            ReturnStatementSyntax => true,
            ThrowStatementSyntax => !InsideTry(next, loop),
            BreakStatementSyntax => !next.Ancestors().TakeWhile(up => up != loop).Any(up => up is ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or SwitchStatementSyntax),
            _ => false,
        };
    }

    // A throw in a try block may be caught inside the loop, which goes on.
    private static bool InsideTry(StatementSyntax statement, ForStatementSyntax loop) =>
        statement.Ancestors().TakeWhile(up => up != loop).OfType<TryStatementSyntax>().Any();
}
