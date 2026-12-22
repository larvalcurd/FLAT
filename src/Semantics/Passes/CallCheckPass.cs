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
        if (signature.RepeatArguments ? actual < required : actual != required)
        {
            string kind = signature.ReturnsValue ? "Function" : "Procedure";
            string qualifier = signature.RepeatArguments ? "at least " : "";
            throw new SemanticException(
                $"{kind} '{node.Name}' expects {qualifier}{required} argument(s), got {actual}",
                node.Position
            );
        }
    }
}