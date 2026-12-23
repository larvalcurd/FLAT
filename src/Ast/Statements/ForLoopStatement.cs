using Ast.Declarations;
using Ast.Expressions;

using Lexer;

namespace Ast.Statements;

public sealed class ForLoopStatement(
    string counterName,
    SourcePosition counterPosition,
    Expression startValue,
    Expression endValue,
    Statement loopBody,
    SourcePosition position) : Statement(position)
{
    public string CounterName { get; } = counterName;

    public SourcePosition CounterPosition { get; } = counterPosition;

    public Expression StartValue { get; } = startValue;

    public Expression EndValue { get; } = endValue;

    public Statement LoopBody { get; } = loopBody;

    public VariableDeclaration? Counter { get; set; }

    public override void Accept(IAstVisitor visitor)
    {
        System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();
        visitor.Visit(this);
    }
}