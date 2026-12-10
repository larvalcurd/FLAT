using Ast;
using Ast.Declarations;
using Ast.Expressions;

using Lexer;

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

    public override void Visit(VariableAccessExpression node)
    {
        RequireVariable(node.Name, node.Position);
        base.Visit(node);
    }

    private void RequireVariable(string name, SourcePosition position)
    {
        Declaration? declaration = _symbolsTable.FindDeclaration(name);
        if (declaration == null && SymbolsTable.GetBuiltinArity(name) is not null)
        {
            throw new SemanticException($"Unknown variable '{name}'", position);
        }

        if (declaration != null && declaration is not VariableDeclaration)
        {
            throw new SemanticException($"Name '{name}' is not a variable", position);
        }
    }
}