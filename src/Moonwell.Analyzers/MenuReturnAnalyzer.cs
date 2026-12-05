using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Moonwell.Analyzers;

/// <summary>
/// MW0068 (warning): <c>MenuButton.Enabled</c> set on <c>GameMenu.Return</c> (<c>p.GameUi().Menu.Return.Enabled = false</c>) to
/// anything but the constant <c>true</c>. A disabled Return takes Esc with it, so in single player the F10 menu cannot be left and
/// the game stays paused. Only a set on the <c>Return</c> property itself is seen: a <c>MenuButton</c> held in a local or a field
/// (<c>var r = menu.Return; r.Enabled = false;</c>) is not followed.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MenuReturnAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => Rules.MenuReturnDisableds;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterGameOperationAction(Assigned, OperationKind.SimpleAssignment, OperationKind.CompoundAssignment);
    }

    private static void Assigned(OperationAnalysisContext context)
    {
        var assignment = (IAssignmentOperation)context.Operation;
        if (Unwrapped(assignment.Target) is not IPropertyReferenceOperation { Property: { Name: "Enabled" } property, Instance: { } instance }
            || !IsMoonwell(property.ContainingType, "MenuButton")
            || Unwrapped(instance) is not IPropertyReferenceOperation { Property: { Name: "Return" } returns }
            || !IsMoonwell(returns.ContainingType, "GameMenu"))
        {
            return;
        }

        // Enabled = true and Enabled &= true leave it on, Enabled |= x never turns it off, and Enabled ^= false changes nothing.
        var value = Unwrapped(assignment.Value);
        var kept = assignment is not ICompoundAssignmentOperation { OperatorKind: BinaryOperatorKind.ExclusiveOr };
        if (assignment is ICompoundAssignmentOperation { OperatorKind: BinaryOperatorKind.Or }
            || value.ConstantValue is { HasValue: true, Value: bool constant } && constant == kept)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Rules.MenuReturnDisabled, assignment.Syntax.GetLocation()));
    }

    private static IOperation Unwrapped(IOperation operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static bool IsMoonwell(INamedTypeSymbol type, string name) =>
        type.Name == name && type.ContainingNamespace is { Name: "Moonwell", ContainingNamespace.IsGlobalNamespace: true };
}
