using Lexer;

namespace Ast.Expressions;

public sealed class BinaryOperationExpression : Expression
{
    public BinaryOperationExpression(
        Expression left,
        BinaryOperation operation,
        Expression right,
        SourcePosition position
    )
        : base(position)
    {
        Left = left;
        Operation = operation;
        Right = right;
    }

    public Expression Left { get; }

    public BinaryOperation Operation { get; }

    public Expression Right { get; }

    public override void Accept(IAstVisitor visitor)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
        visitor.Visit(this);
    }
}