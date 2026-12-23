using Ast.Expressions;

using Lexer;

namespace Ast.Statements;

public sealed class IfElseStatement(
    Expression condition,
    Statement thenBranch,
    Statement? elseBranch,
    SourcePosition position) : Statement(position)
{
    public Expression Condition { get; } = condition;

    public Statement ThenBranch { get; } = thenBranch;

    public Statement? ElseBranch { get; } = elseBranch;

    public override void Accept(IAstVisitor visitor)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
        visitor.Visit(this);
    }
}