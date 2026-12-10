using Ast;
using Ast.Declarations;
using Ast.Expressions;

using Lexer;

namespace Semantics.Passes;

public class ResolveNamesPass : AbstractPass
{
    private readonly Dictionary<string, Declaration> _globalSymbols = [];
    private readonly Dictionary<string, Declaration> _localSymbols = [];
    private FunctionDeclaration? _currentFunction;

    public override void Visit(ProgramNode node)
    {
        _globalSymbols.Clear();
        _localSymbols.Clear();
        _currentFunction = null;
        base.Visit(node);
    }

    public override void Visit(FunctionDeclaration node)
    {
        Declare(node.Name, node);
        _currentFunction = node;
        base.Visit(node);
        _localSymbols.Clear();
        _currentFunction = null;
    }

    public override void Visit(VariableDeclaration node)
    {
        Declare(node.Name, node);
    }

    public override void Visit(VariableAccessExpression node)
    {
        RequireVariable(node.Name, node.Position);
        base.Visit(node);
    }

    private void Declare(string name, Declaration declaration)
    {
        Dictionary<string, Declaration> scope = _currentFunction is null ? _globalSymbols : _localSymbols;
        if (GetBuiltinArity(name) is not null || !scope.TryAdd(name, declaration))
        {
            throw new SemanticException($"Name '{name}' is already declared", declaration.Position);
        }
    }

    private void RequireVariable(string name, SourcePosition position)
    {
        Declaration? declaration = FindDeclaration(name);
        if (declaration is null && GetBuiltinArity(name) is null)
        {
            throw new SemanticException($"Unknown variable '{name}'", position);
        }

        if (declaration is not VariableDeclaration)
        {
            throw new SemanticException($"Name '{name}' is not a variable", position);
        }
    }

    private Declaration? FindDeclaration(string name)
    {
        return _localSymbols.TryGetValue(name, out Declaration? local) ? local : _globalSymbols.GetValueOrDefault(name);
    }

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