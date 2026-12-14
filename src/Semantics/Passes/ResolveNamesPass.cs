using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Semantics.Symbols;

namespace Semantics.Passes;

public class ResolveNamesPass(SymbolsTable symbolsTable) : AbstractPass
{
    private readonly Dictionary<FunctionCallExpression, Declaration?> _callDeclarations = [];

    public override void Visit(ProgramNode node)
    {
        symbolsTable.Clear();
        _callDeclarations.Clear();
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
        RequireVariable(node.Name, node.Position);
    }

    public override void Visit(AssignmentStatement node)
    {
        RequireVariable(node.Name, node.Position);
        base.Visit(node);
    }

    public override void Visit(ForLoopStatement node)
    {
        RequireVariable(node.CounterName, node.CounterPosition);
        base.Visit(node);
    }

    public override void Visit(FunctionCallExpression node)
    {
        _callDeclarations[node] = symbolsTable.FindDeclaration(node.Name);
        base.Visit(node);
    }

    public Declaration? GetCallDeclaration(FunctionCallExpression node)
    {
        return _callDeclarations[node];
    }

    private void RequireVariable(string name, SourcePosition position)
    {
        Declaration? declaration = symbolsTable.FindDeclaration(name);
        switch (declaration)
        {
            case VariableDeclaration:
                return;
            case null when SymbolsTable.GetBuiltinArity(name) == null:
                throw new SemanticException($"Unknown variable '{name}'", position);
            default:
                throw new SemanticException($"Name '{name}' is not a variable", position);
        }
    }
}