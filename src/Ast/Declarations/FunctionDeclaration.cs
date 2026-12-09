using Ast.Statements;

using Lexer;

namespace Ast.Declarations;

public sealed class FunctionDeclaration(
    string name,
    bool returnsValue,
    List<VariableDeclaration> parameters,
    List<VariableDeclaration> localVariables,
    BlockStatement body,
    SourcePosition position
) : Declaration(position)
{
    public string Name { get; } = name;

    public bool ReturnsValue { get; } = returnsValue;

    public List<VariableDeclaration> Parameters { get; } = parameters;

    public List<VariableDeclaration> LocalVariables { get; } = localVariables;

    public BlockStatement Body { get; } = body;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}