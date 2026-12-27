using Ast.Expressions;

using Lexer;

namespace Ast.Declarations;

public sealed class VariableDeclaration(
    string name,
    SourcePosition position,
    DataType declaredType = DataType.Integer,
    Expression? defaultValue = null
) : Declaration(position)
{
    public string Name { get; } = name;

    public DataType DeclaredType { get; } = declaredType;

    public Expression? DefaultValue { get; } = defaultValue;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}