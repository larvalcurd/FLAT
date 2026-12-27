using Ast.Statements;

namespace Semantics.Passes;

public sealed class LoopControlCheckPass : AbstractPass
{
    private bool _insideLoop;

    public override void Visit(WhileLoopStatement node)
    {
        CheckLoopBody(node.LoopBody);
    }

    public override void Visit(ForLoopStatement node)
    {
        CheckLoopBody(node.LoopBody);
    }

    public override void Visit(BreakStatement node)
    {
        RequireLoop(node, "break");
    }

    public override void Visit(ContinueStatement node)
    {
        RequireLoop(node, "continue");
    }

    private void CheckLoopBody(Statement body)
    {
        bool previous = _insideLoop;
        _insideLoop = true;
        try
        {
            body.Accept(this);
        }
        finally
        {
            _insideLoop = previous;
        }
    }

    private void RequireLoop(Statement node, string keyword)
    {
        if (!_insideLoop)
        {
            throw new SemanticException($"'{keyword}' is only allowed inside a loop", node.Position);
        }
    }
}