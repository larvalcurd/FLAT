using Lexer;

namespace Ast.Expressions;

public sealed class LiteralExpression(
    int value,
    SourcePosition position
)
    : Expression(position)
{
    public int Value { get; } = value;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}