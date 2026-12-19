using Lexer;

namespace Ast.Declarations;

public abstract class AbstractFunctionDeclaration(string name, FunctionSignature signature, SourcePosition position)
    : Declaration(position)
{
    public string Name { get; } = name;

    public FunctionSignature Signature { get; } = signature;

    public bool ReturnsValue => Signature.ReturnsValue;
}