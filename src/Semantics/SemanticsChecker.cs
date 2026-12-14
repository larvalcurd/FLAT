using Ast;

using Semantics.Passes;
using Semantics.Symbols;

namespace Semantics;

public class SemanticsChecker
{
    private readonly AbstractPass[] _passes;

    public SemanticsChecker()
    {
        SymbolsTable symbols = new();
        ResolveNamesPass resolveNames = new(symbols);
        _passes =
        [
            resolveNames,
            new ForCounterCheckPass(),
            new ReturnCheckPass(),
            new CallCheckPass(resolveNames),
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