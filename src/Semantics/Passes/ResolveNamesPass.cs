using Ast;
using Ast.Declarations;
using Semantics.Symbols;

namespace Semantics.Passes;

public class ResolveNamesPass(SymbolsTable symbolsTable) : AbstractPass
{
    private readonly SymbolsTable _symbolsTable = symbolsTable;

    public override void Visit(ProgramNode node)
    {
        _symbolsTable.Clear();
        base.Visit(node);
    }

    public override void Visit(FunctionDeclaration node)
    {
        _symbolsTable.Declare(node.Name, node);
        _symbolsTable.EnterCurrFunction(node);
        base.Visit(node);
        _symbolsTable.ExitCurrFunction();
    }

    public override void Visit(VariableDeclaration node)
    {
        _symbolsTable.Declare(node.Name, node);
    }
}