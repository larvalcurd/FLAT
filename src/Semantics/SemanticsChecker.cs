using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Semantics.Passes;
using Semantics.Symbols;

namespace Semantics;

public class SemanticsChecker
{
    private readonly AbstractPass[] _passes;

    public SemanticsChecker()
    {
        SymbolsTable symbols = new();
        _passes =
        [
            new ResolveNamesPass(symbols),
            new ReturnCheckPass(),
            new CallCheckPass(symbols),
        ];
    }

    public void Check(ProgramNode program)
    {
        foreach (AbstractPass pass in _passes)
        {
            program.Accept(pass);
        }
    }
}