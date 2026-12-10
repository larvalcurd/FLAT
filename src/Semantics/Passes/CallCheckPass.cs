using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Semantics.Symbols;

namespace Semantics.Passes;

public class CallCheckPass(SymbolsTable symbols) : AbstractPass
{
    private readonly SymbolsTable _symbols = symbols;

    public override void Visit(FunctionCallExpression node)
    {
        base.Visit(node);
        CheckCall(node, true);
    }

    public override void Visit(CallStatement node)
    {
        CheckCall(node.Call, false);
        foreach (Expression argument in node.Call.Arguments)
        {
            argument.Accept(this);
        }
    }

    private void CheckCall(FunctionCallExpression node, bool usedAsExpression)
    {
        Declaration? declaration = _symbols.FindDeclaration(node.Name);
        if (declaration is FunctionDeclaration function)
        {
            CheckCallKind(node, usedAsExpression, function.ReturnsValue);
            CheckArgumentCount(node, function.Parameters.Count, atLeast: false, returnsValue: function.ReturnsValue);
            return;
        }

        if (declaration != null)
        {
            throw new SemanticException($"Name '{node.Name}' is not a subprogram", node.Position);
        }

        (int Count, bool AtLeast)? arity = SymbolsTable.GetBuiltinArity(node.Name);
        if (arity != null)
        {
            bool atLeast = arity.Value.AtLeast;
            CheckCallKind(node, usedAsExpression, returnsValue: true);
            CheckArgumentCount(node, arity.Value.Count, arity.Value.AtLeast, returnsValue: true);
            return;
        }

        string kind = usedAsExpression ? "function" : "procedure";
        throw new SemanticException($"Unknown {kind} '{node.Name}'", node.Position);
    }

    private static void CheckCallKind(FunctionCallExpression node, bool usedAsExpression, bool returnsValue)
    {
        switch (usedAsExpression)
        {
            case true when !returnsValue:
                throw new SemanticException($"Procedure '{node.Name}' cannot be used in an expression", node.Position);
            case false when returnsValue:
                throw new SemanticException($"Function '{node.Name}' cannot be called as a statement", node.Position);
        }
    }

    private static void CheckArgumentCount(FunctionCallExpression node, int count, bool atLeast, bool returnsValue)
    {
        int actual = node.Arguments.Count;
        if (atLeast ? actual >= count : actual == count)
        {
            return;
        }

        string kind = returnsValue ? "Function" : "Procedure";
        string qualifier = atLeast ? "at least " : "";
        throw new SemanticException(
            $"{kind} '{node.Name}' expects {qualifier}{count} argument(s), got {actual}",
            node.Position);
    }
}