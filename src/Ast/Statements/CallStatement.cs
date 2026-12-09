using Ast.Expressions;

namespace Ast.Statements;

public sealed class CallStatement(FunctionCallExpression call) : Statement(call.Position)
{
    public FunctionCallExpression Call { get; } = call;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}