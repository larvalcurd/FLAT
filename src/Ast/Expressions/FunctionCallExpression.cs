using Lexer;

namespace Ast.Expressions;

public sealed class FunctionCallExpression : Expression
{
    public FunctionCallExpression(
        string name,
        IReadOnlyList<Expression> arguments,
        SourcePosition position
    )
        : base(position)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(arguments);

        Name = name;
        Arguments = Array.AsReadOnly(arguments.ToArray());
    }

    public string Name { get; }

    public IReadOnlyList<Expression> Arguments { get; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}