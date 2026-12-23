using Ast.Declarations;

using Lexer;

namespace Ast.Expressions;

public sealed class FunctionCallExpression : Expression
{
    public FunctionCallExpression(
        string name,
        IReadOnlyList<Expression> arguments,
        SourcePosition position
    )
        : base(position)
    {
        Name = name;
        Arguments = Array.AsReadOnly(arguments.ToArray());
    }

    public string Name { get; }

    public IReadOnlyList<Expression> Arguments { get; }

    public AbstractFunctionDeclaration? Function { get; set; }

    public override void Accept(IAstVisitor visitor)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
        visitor.Visit(this);
    }
}