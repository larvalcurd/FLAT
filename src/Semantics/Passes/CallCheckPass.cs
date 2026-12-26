using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

namespace Semantics.Passes;

public class CallCheckPass : AbstractPass
{
    public override void Visit(FunctionCallExpression node)
    {
        base.Visit(node);
        CheckCall(node, true);
    }

    public override void Visit(CallStatement node)
    {
        CheckCall(node.Call, false);
        foreach (Expression argument in node.Call.Arguments)
        {
            argument.Accept(this);
        }
    }

    public override void Visit(FunctionDeclaration node)
    {
        bool seenDefault = false;
        foreach (VariableDeclaration parameter in node.Parameters)
        {
            if (parameter.DefaultValue is not null)
            {
                seenDefault = true;
            }
            else if (seenDefault)
            {
                throw new SemanticException(
                    "Parameter with default value must be followed by parameters with default values",
                    parameter.Position);
            }
        }

        base.Visit(node);
    }

    private static void CheckCall(FunctionCallExpression node, bool usedAsExpression)
    {
        FunctionSignature signature = node.Function!.Signature;
        if (usedAsExpression != signature.ReturnsValue)
        {
            string message = usedAsExpression
                ? $"Procedure '{node.Name}' cannot be used in an expression"
                : $"Function '{node.Name}' cannot be called as a statement";
            throw new SemanticException(message, node.Position);
        }

        int actual = node.Arguments.Count;
        int required = signature.RequiredArguments;
        int total = signature.HasNumericParameters
            ? (signature.RepeatArguments ? int.MaxValue : required)
            : signature.ParameterTypes.Count;
        string kind = signature.ReturnsValue ? "Function" : "Procedure";
        if (signature.RepeatArguments)
        {
            if (actual < required)
            {
                throw new SemanticException(
                    $"{kind} '{node.Name}' expects at least {required} argument(s), got {actual}",
                    node.Position);
            }

            return;
        }

        if (actual < required || actual > total)
        {
            string range = required == total ? $"{required}" : $"{required} to {total}";
            throw new SemanticException(
                $"{kind} '{node.Name}' expects {range} argument(s), got {actual}",
                node.Position);
        }
    }
}