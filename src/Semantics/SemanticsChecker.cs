using Ast;

using Semantics.Passes;
using Semantics.Symbols;

namespace Semantics;

public class SemanticsChecker
{
    private readonly AbstractPass[] _passes;

    public SemanticsChecker()
    {
        SymbolsTable symbols = new(Builtins.Functions);
        _passes =
        [
            new ResolveNamesPass(symbols),
            new ForCounterCheckPass(),
            new LoopControlCheckPass(),
            new ReturnCheckPass(),
            new CallCheckPass(),
            new ResolveTypesPass(),
            new CheckTypesPass(),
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