using Lexer;

namespace Ast.Expressions;

public sealed class LiteralExpression : Expression
{
    public LiteralExpression(int value, SourcePosition position)
        : this(value, DataType.Integer, position)
    {
    }

    public LiteralExpression(float value, SourcePosition position)
        : this(value, DataType.Real, position)
    {
    }

    public LiteralExpression(bool value, SourcePosition position)
        : this(value, DataType.Boolean, position)
    {
    }

    private LiteralExpression(object value, DataType type, SourcePosition position)
        : base(position)
    {
        Value = value;
        Type = type;
    }

    public object Value { get; }

    public DataType Type { get; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}