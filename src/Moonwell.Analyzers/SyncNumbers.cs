using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Moonwell.Analyzers;

/// <summary>MW0005 by a member's type: a library's member that gives a number type the game cannot carry, with no word of the type written.</summary>
public sealed partial class SyncAnalyzer
{
    private sealed partial class Checker
    {
        /// <summary>
        /// MW0005 for a read of a member of .NET or a library whose own type is a number type the game cannot carry: Math.PI,
        /// Math.Sin(x), long.Parse(s), double.MaxValue, decimal.Parse(s), Enumerable.Average. A double cast straight to a
        /// type the game carries ((float)Math.Sqrt(x), (int)Math.Floor(x)) is rounded the same in both, and is allowed. The
        /// map's own members are reported where they are declared, and a member typed by a type parameter (a List&lt;long&gt;'s
        /// item) where its type argument is written. double.NaN and the infinities are MW0042's.
        /// </summary>
        public void MemberNumber(OperationAnalysisContext context)
        {
            var operation = context.Operation;
            var (member, declared) = operation switch
            {
                IInvocationOperation invocation => ((ISymbol)invocation.TargetMethod, invocation.TargetMethod.OriginalDefinition.ReturnType),
                IPropertyReferenceOperation property => (property.Property, property.Property.OriginalDefinition.Type),
                IFieldReferenceOperation field => (field.Field, field.Field.OriginalDefinition.Type),
                _ => (null, null),
            };
            if (member == null || declared == null || member.Locations.Any(place => place.IsInSource) || Banned(declared) is not { } banned
                || operation.Type == null || Banned(operation.Type) != banned || IsWrittenTo(operation) || InNameOf(operation)
                || (member is IFieldSymbol { Name: "NaN" or "PositiveInfinity" or "NegativeInfinity" } && member.ContainingType.SpecialType == SpecialType.System_Double))
            {
                return;
            }

            if (banned == "double" && operation.Parent is IConversionOperation { IsImplicit: false } cast && cast.Type is { } target && Banned(target) == null)
            {
                return;
            }

            if (banned != "decimal" && Silenced(operation, context.ContainingSymbol))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rules.NumberType, operation.Syntax.GetLocation(), MemberName(member), MemberWhy(member, banned)));
        }

        // A member assigned to, incremented or passed by ref: its value is what is written, which is reported where it comes from.
        private static bool IsWrittenTo(IOperation operation) => operation.Parent switch
        {
            IAssignmentOperation assignment => assignment.Target == operation,
            IIncrementOrDecrementOperation => true,
            IArgumentOperation argument => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out,
            _ => false,
        };

        // A member as code names it: Math.PI, long.Parse, Enumerable.Average.
        private static string MemberName(ISymbol member) =>
            member.ContainingType == null ? member.Name : member.ContainingType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat.WithGenericsOptions(SymbolDisplayGenericsOptions.None)) + "." + member.Name;

        private string MemberWhy(ISymbol member, string banned)
        {
            var carried = banned is "double" or "decimal" ? "float" : "int";
            var what = banned switch
            {
                "double" => "is a single-precision float in the game's Lua",
                "uint" => "is a number whose arithmetic becomes a float in the game's Lua",
                "decimal" => "is an ordinary number in the game's Lua, so its digits and its range are not .NET's",
                _ => "is a 32-bit integer in the game's Lua",
            };
            var use = Alternative(member, carried) ?? carried;
            var cast = banned == "double" ? ", or cast the double straight to float or int" : string.Empty;
            return $"gives a {banned}, which {what}; use {use}{cast}";
        }

        /// <summary>The member of the same name on the type the game carries: MathF's for Math's, int's for long's, float's for double's. Null for none.</summary>
        private string? Alternative(ISymbol member, string carried)
        {
            var type = member.ContainingType;
            INamedTypeSymbol? instead = null;
            if (type?.ToDisplayString() == "System.Math" && carried == "float")
            {
                instead = compilation.GetTypeByMetadataName("System.MathF");
            }
            else if (type?.SpecialType is SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_UInt32 or SpecialType.System_Double or SpecialType.System_Decimal)
            {
                instead = compilation.GetSpecialType(carried == "float" ? SpecialType.System_Single : SpecialType.System_Int32);
            }

            return instead != null && instead.GetMembers(member.Name).Any(m => m.IsStatic == member.IsStatic && m.DeclaredAccessibility == Accessibility.Public)
                ? MemberName(instead.GetMembers(member.Name).First())
                : null;
        }
    }
}
