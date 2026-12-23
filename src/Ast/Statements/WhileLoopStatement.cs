using Ast.Expressions;

using Lexer;

namespace Ast.Statements;

public sealed class WhileLoopStatement(
    Expression condition,
    Statement loopBody,
    SourcePosition position) : Statement(position)
{
    public Expression Condition { get; } = condition;

    public Statement LoopBody { get; } = loopBody;

    public override void Accept(IAstVisitor visitor)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
        visitor.Visit(this);
    }
}