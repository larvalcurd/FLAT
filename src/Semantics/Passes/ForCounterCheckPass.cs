using Ast.Statements;

namespace Semantics.Passes;

public sealed class ForCounterCheckPass : AbstractPass
{
    private readonly HashSet<string> _activeCounters = [];

    public override void Visit(AssignmentStatement node)
    {
        if (_activeCounters.Contains(node.Name))
        {
            throw new SemanticException($"Cannot assign to active for loop counter '{node.Name}'", node.Position);
        }

        base.Visit(node);
    }

    public override void Visit(ForLoopStatement node)
    {
        if (!_activeCounters.Add(node.CounterName))
        {
            throw new SemanticException(
                $"For loop counter '{node.CounterName}' already active",
                node.CounterPosition);
        }

        try
        {
            base.Visit(node);
        }
        finally
        {
            _activeCounters.Remove(node.CounterName);
        }
    }
}