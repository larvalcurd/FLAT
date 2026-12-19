using Ast.Declarations;
using Ast.Expressions;

using Lexer;

namespace Ast.Statements;

public sealed class AssignmentStatement(string name, Expression value, SourcePosition position) : Statement(position)
{
    public string Name { get; } = name;

    public Expression Value { get; } = value;

    public VariableDeclaration? Variable { get; set; }

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}