using Lexer;

namespace Ast.Statements;

public sealed class BreakStatement(SourcePosition position) : Statement(position)
{
    public override void Accept(IAstVisitor visitor) => visitor.Visit(this);
}