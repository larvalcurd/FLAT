using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Semantics.Symbols;

namespace Semantics.Passes;

public class VariableCheckPass(SymbolsTable symbolsTable) : AbstractPass
{
    private readonly SymbolsTable _symbolsTable = symbolsTable;

    public override void Visit(VariableAccessExpression node)
    {
        RequireVariable(node.Name, node.Position);
        base.Visit(node);
    }

    public override void Visit(AssignmentStatement node)
    {
        RequireVariable(node.Name, node.Position);
        base.Visit(node);
    }

    private void RequireVariable(string name, SourcePosition position)
    {
        Declaration? declaration = _symbolsTable.FindDeclaration(name);
        if (declaration == null && SymbolsTable.GetBuiltinArity(name) == null)
        {
            throw new SemanticException($"Unknown variable '{name}'", position);
        }

        if (declaration != null && declaration is not VariableDeclaration)
        {
            throw new SemanticException($"Name '{name}' is not a variable", position);
        }
    }
}