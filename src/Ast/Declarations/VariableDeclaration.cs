using Lexer;

namespace Ast.Declarations;

public sealed class VariableDeclaration(string name, SourcePosition position) : Declaration(position)
{
    public string Name { get; } = name;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}