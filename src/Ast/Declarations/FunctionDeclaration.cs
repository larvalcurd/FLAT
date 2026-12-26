using Ast.Statements;

using Lexer;

namespace Ast.Declarations;

public sealed class FunctionDeclaration(
    string name,
    DataType? returnType,
    List<VariableDeclaration> parameters,
    List<VariableDeclaration> localVariables,
    BlockStatement body,
    SourcePosition position
) : AbstractFunctionDeclaration(
    name,
    new FunctionSignature(
        [.. parameters.Select(parameter => parameter.DeclaredType)],
        returnType,
        parameters.Count(parameter => parameter.DefaultValue == null)),
    position)
{
    public DataType? ReturnType => Signature.ReturnType;

    public IReadOnlyList<VariableDeclaration> Parameters { get; } = Array.AsReadOnly(parameters.ToArray());

    public List<VariableDeclaration> LocalVariables { get; } = localVariables;

    public BlockStatement Body { get; } = body;

    public override void Accept(IAstVisitor visitor)
    {
        visitor.Visit(this);
    }
}