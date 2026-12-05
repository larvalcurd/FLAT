using Lexer;

namespace Ast;

public abstract class AstNode(SourcePosition position)
{
    public SourcePosition Position { get; } = position;

    public abstract void Accept(IAstVisitor visitor);
}