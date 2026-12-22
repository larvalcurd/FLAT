using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Semantics.Symbols;

namespace Semantics.Passes;

public class ResolveNamesPass(SymbolsTable symbolsTable) : AbstractPass
{
    public override void Visit(ProgramNode node)
    {
        symbolsTable.Clear();
        base.Visit(node);
    }

    public override void Visit(FunctionDeclaration node)
    {
        symbolsTable.Declare(node.Name, node);
        symbolsTable.EnterCurrFunction(node);
        base.Visit(node);
        symbolsTable.ExitCurrFunction();
    }

    public override void Visit(VariableDeclaration node)
    {
        symbolsTable.Declare(node.Name, node);
    }

    public override void Visit(VariableAccessExpression node)
    {
        node.Variable = RequireVariable(node.Name, node.Position);
    }

    public override void Visit(AssignmentStatement node)
    {
        node.Variable = RequireVariable(node.Name, node.Position);
        base.Visit(node);
    }

    public override void Visit(ForLoopStatement node)
    {
        node.Counter = RequireVariable(node.CounterName, node.CounterPosition);
        base.Visit(node);
    }

    public override void Visit(FunctionCallExpression node)
    {
        base.Visit(node);
        ResolveCall(node, "function");
    }

    public override void Visit(CallStatement node)
    {
        foreach (Expression argument in node.Call.Arguments)
        {
            argument.Accept(this);
        }

        ResolveCall(node.Call, "procedure");
    }

    private void ResolveCall(FunctionCallExpression node, string kind)
    {
        node.Function = symbolsTable.FindDeclaration(node.Name) switch
        {
            AbstractFunctionDeclaration function => function,
            null => throw new SemanticException($"Unknown {kind} '{node.Name}'", node.Position),
            _ => throw new SemanticException($"Name '{node.Name}' is not a subprogram", node.Position),
        };
    }

    private VariableDeclaration RequireVariable(string name, SourcePosition position)
    {
        Declaration? declaration = symbolsTable.FindDeclaration(name);
        switch (declaration)
        {
            case VariableDeclaration variable:
                return variable;
            case null:
                throw new SemanticException($"Unknown variable '{name}'", position);
            default:
                throw new SemanticException($"Name '{name}' is not a variable", position);
        }
    }
}