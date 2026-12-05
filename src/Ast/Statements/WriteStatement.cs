using Ast.Expressions;

using Lexer;

namespace Ast.Statements;

public sealed class WriteStatement : Statement
{
    public WriteStatement(Expression value, bool appendNewLine, SourcePosition position)
        : base(position)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = value;
        AppendNewLine = appendNewLine;
    }

    public Expression Value { get; }

    public bool AppendNewLine { get; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}