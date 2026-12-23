using Lexer;

namespace Ast.Statements;

public sealed class BlockStatement : Statement
{
    public BlockStatement(IReadOnlyList<Statement> statements, SourcePosition position)
        : base(position)
    {
        Statements = Array.AsReadOnly(statements.ToArray());
    }

    public IReadOnlyList<Statement> Statements { get; }

    public override void Accept(IAstVisitor visitor)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
        visitor.Visit(this);
    }
}