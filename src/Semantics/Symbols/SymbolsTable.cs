using Ast;
using Ast.Declarations;

namespace Semantics.Symbols;

public class SymbolsTable
{
    private readonly Dictionary<string, Declaration> _globalSymbols = [];
    private readonly Dictionary<string, Declaration> _localSymbols = [];
    private FunctionDeclaration? _currFunc;

    public void Clear()
    {
        _globalSymbols.Clear();
        _localSymbols.Clear();
        _currFunc = null;
    }

    public void EnterCurrFunction(FunctionDeclaration decl)
    {
        _currFunc = decl;
    }

    public void ExitCurrFunction()
    {
        _localSymbols.Clear();
        _currFunc = null;
    }

    public void Declare(string name, Declaration declaration)
    {
        Dictionary<string, Declaration> scope = _currFunc is null ? _globalSymbols : _localSymbols;
        if (GetBuiltinArity(name) is not null || !scope.TryAdd(name, declaration))
        {
            throw new SemanticException($"Name '{name}' is already declared", declaration.Position);
        }
    }

    public Declaration? FindDeclaration(string name)
    {
        return _localSymbols.TryGetValue(name, out Declaration? local) ? local : _globalSymbols.GetValueOrDefault(name);
    }

    public bool IsBuiltin(string name) => GetBuiltinArity(name) != null;

    private static (int Count, bool AtLeast)? GetBuiltinArity(string name)
    {
        return name switch
        {
            BuiltinFunctionNames.Read or BuiltinFunctionNames.Readln => (0, false),
            BuiltinFunctionNames.Abs => (1, false),
            BuiltinFunctionNames.Min or BuiltinFunctionNames.Max => (2, true),
            _ => null,
        };
    }
}