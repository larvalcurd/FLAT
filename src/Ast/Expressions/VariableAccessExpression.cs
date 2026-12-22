using Ast.Declarations;

using Lexer;

namespace Ast.Expressions;

public sealed class VariableAccessExpression(string name, SourcePosition position) : Expression(position)
{
    public string Name { get; } = name;

    public VariableDeclaration? Variable { get; set; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}