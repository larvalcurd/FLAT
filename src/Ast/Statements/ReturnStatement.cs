using Ast.Expressions;

using Lexer;

namespace Ast.Statements;

public sealed class ReturnStatement(Expression? value, SourcePosition position) : Statement(position)
{
    public Expression? Value { get; } = value;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}