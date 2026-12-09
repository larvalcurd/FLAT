using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

namespace Semantics;

public class SemanticsChecker : IAstVisitor
{
    private readonly Dictionary<string, Declaration> _globalSymbols = [];
    private readonly Dictionary<string, Declaration> _localSymbols = [];
    private FunctionDeclaration? _currentFunction;

    public void Check(ProgramNode program)
    {
        _globalSymbols.Clear();
        _localSymbols.Clear();
        _currentFunction = null;
        program.Accept(this);
    }

    public void Visit(ProgramNode node)
    {
        foreach (Declaration declaration in node.Declarations)
        {
            declaration.Accept(this);
        }

        node.Body.Accept(this);
    }

    public void Visit(BlockStatement node)
    {
        foreach (Statement statement in node.Statements)
        {
            statement.Accept(this);
        }
    }

    public void Visit(WriteStatement node)
    {
        node.Value.Accept(this);
    }

    public void Visit(LiteralExpression node)
    {
    }

    public void Visit(UnaryOperationExpression node)
    {
        node.Operand.Accept(this);
    }

    public void Visit(BinaryOperationExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
    }

    public void Visit(FunctionCallExpression node)
    {
        CheckCall(node, usedAsExpression: true);
    }

    public void Visit(VariableDeclaration node)
    {
        Declare(node.Name, node);
    }

    public void Visit(VariableAccessExpression node)
    {
        RequireVariable(node.Name, node.Position);
    }

    public void Visit(AssignmentStatement node)
    {
        RequireVariable(node.Name, node.Position);
        node.Value.Accept(this);
    }

    public void Visit(FunctionDeclaration node)
    {
        Declare(node.Name, node);
        _currentFunction = node;
        foreach (VariableDeclaration parameter in node.Parameters)
        {
            parameter.Accept(this);
        }

        foreach (VariableDeclaration variable in node.LocalVariables)
        {
            variable.Accept(this);
        }

        node.Body.Accept(this);
        _localSymbols.Clear();
        _currentFunction = null;
    }

    public void Visit(CallStatement node)
    {
        CheckCall(node.Call, usedAsExpression: false);
    }

    public void Visit(ReturnStatement node)
    {
        if (_currentFunction is null)
        {
            throw new SemanticException("Return is only allowed in a subprogram", node.Position);
        }

        switch (_currentFunction.ReturnsValue)
        {
            case true when node.Value is null:
                throw new SemanticException("Function return requires a value", node.Position);
            case false when node.Value is not null:
                throw new SemanticException("Procedure return cannot have a value", node.Position);
            default:
                node.Value?.Accept(this);
                break;
        }
    }

    private void Declare(string name, Declaration declaration)
    {
        Dictionary<string, Declaration> scope = _currentFunction is null ? _globalSymbols : _localSymbols;
        if (GetBuiltinArity(name) is not null || !scope.TryAdd(name, declaration))
        {
            throw new SemanticException($"Name '{name}' is already declared", declaration.Position);
        }
    }

    private Declaration? FindDeclaration(string name)
    {
        return _localSymbols.TryGetValue(name, out Declaration? local) ? local : _globalSymbols.GetValueOrDefault(name);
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

    private void CheckCall(FunctionCallExpression node, bool usedAsExpression)
    {
        foreach (Expression argument in node.Arguments)
        {
            argument.Accept(this);
        }

        Declaration? declaration = FindDeclaration(node.Name);
        if (declaration is FunctionDeclaration function)
        {
            CheckCallKind(node, usedAsExpression, function.ReturnsValue);
            CheckArgumentCount(node, function.Parameters.Count, atLeast: false, returnsValue: function.ReturnsValue);
            return;
        }

        if (declaration is not null)
        {
            throw new SemanticException($"Name '{node.Name}' is not a subprogram", node.Position);
        }

        if (GetBuiltinArity(node.Name) is not var (count, atLeast))
        {
            string kind = usedAsExpression ? "function" : "procedure";
            throw new SemanticException($"Unknown {kind} '{node.Name}'", node.Position);
        }

        CheckCallKind(node, usedAsExpression, returnsValue: true);
        CheckArgumentCount(node, count, atLeast, returnsValue: true);
    }

    private static void CheckCallKind(FunctionCallExpression node, bool usedAsExpression, bool returnsValue)
    {
        if (usedAsExpression && !returnsValue)
        {
            throw new SemanticException($"Procedure '{node.Name}' cannot be used in an expression", node.Position);
        }

        if (!usedAsExpression && returnsValue)
        {
            throw new SemanticException($"Function '{node.Name}' cannot be called as a statement", node.Position);
        }
    }

    private static void CheckArgumentCount(FunctionCallExpression node, int count, bool atLeast, bool returnsValue)
    {
        int actual = node.Arguments.Count;
        if (atLeast ? actual >= count : actual == count)
        {
            return;
        }

        string kind = returnsValue ? "Function" : "Procedure";
        string qualifier = atLeast ? "at least " : "";
        throw new SemanticException(
            $"{kind} '{node.Name}' expects {qualifier}{count} argument(s), got {actual}",
            node.Position);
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