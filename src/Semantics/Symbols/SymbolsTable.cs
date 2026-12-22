using Ast.Declarations;

namespace Semantics.Symbols;

public class SymbolsTable(IReadOnlyList<BuiltinFunctionDeclaration> builtins)
{
    private readonly Dictionary<string, BuiltinFunctionDeclaration> _builtinSymbols =
        builtins.ToDictionary(function => function.Name);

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
        if (_builtinSymbols.ContainsKey(name) || !scope.TryAdd(name, declaration))
        {
            throw new SemanticException($"Name '{name}' is already declared", declaration.Position);
        }
    }

    public Declaration? FindDeclaration(string name)
    {
        return _localSymbols.GetValueOrDefault(name)
            ?? _globalSymbols.GetValueOrDefault(name)
            ?? _builtinSymbols.GetValueOrDefault(name);
    }
}