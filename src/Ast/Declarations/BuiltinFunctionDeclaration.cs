namespace Ast.Declarations;

public sealed class BuiltinFunctionDeclaration(string name, FunctionSignature signature)
    : AbstractFunctionDeclaration(name, signature, default)
{
    public override void Accept(IAstVisitor visitor)
    {
        throw new InvalidOperationException("A visitor cannot visit a builtin function declaration");
    }
}