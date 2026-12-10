using Ast.Declarations;
using Ast.Statements;

namespace Semantics.Passes;

public class ReturnCheckPass : AbstractPass
{
    private FunctionDeclaration? _currFunction;

    public override void Visit(FunctionDeclaration node)
    {
        _currFunction = node;
        base.Visit(node);
        _currFunction = null;
    }

    public override void Visit(ReturnStatement node)
    {
        if (_currFunction is null)
        {
            throw new SemanticException("Return is only return in subprogram", node.Position);
        }

        switch (_currFunction.ReturnsValue)
        {
            case true when node.Value is null:
                throw new SemanticException("Function return requires a value", node.Position);
            case false when node.Value is null:
                throw new SemanticException("Procedure return cannot have a value", node.Position);
            default:
                base.Visit(node);
                break;
        }
    }
}