using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using VM;

namespace CodeGeneration;

public class VmCodegen : IAstVisitor
{
    private static readonly Dictionary<string, (OpCodes Operation, int ArgumentCount)> BuiltinFunctions = new()
    {
        ["read"] = (OpCodes.Read, 0),
        ["readln"] = (OpCodes.Readln, 0),
        ["abs"] = (OpCodes.Abs, 1),
        ["min"] = (OpCodes.Min, 2),
        ["max"] = (OpCodes.Max, 2),
    };

    private readonly HashSet<string> _globalVariables = [];
    private List<Instruction> _instructions = [];

    public List<Instruction> GenerateCode(ProgramNode program)
    {
        _instructions = [];
        _globalVariables.Clear();
        program.Accept(this);
        return _instructions;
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
        _instructions.Add(node.AppendNewLine
            ? new Instruction(OpCodes.Writeln)
            : new Instruction(OpCodes.Write)
        );
    }

    public void Visit(LiteralExpression node)
    {
        _instructions.Add(new Instruction(OpCodes.Push, node.Value));
    }

    public void Visit(UnaryOperationExpression node)
    {
        node.Operand.Accept(this);
        OpCodes operation = node.Operation switch
        {
            UnaryOperation.Negate => OpCodes.Neg,
            UnaryOperation.Not => OpCodes.Not,
            _ => throw new CodegenException($"Unknown operator '{node.Operation}'", node.Position),
        };

        _instructions.Add(new Instruction(operation));
    }

    public void Visit(BinaryOperationExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);

        _instructions.Add(new Instruction(ToOpCode(node)));
    }

    public void Visit(FunctionCallExpression node)
    {
        foreach (Expression argument in node.Arguments)
        {
            argument.Accept(this);
        }

        _instructions.Add(ResolveCall(node));
    }

    public void Visit(VariableDeclaration node)
    {
        if (BuiltinFunctions.ContainsKey(node.Name) || !_globalVariables.Add(node.Name))
        {
            throw new CodegenException($"Name '{node.Name}' is already declared", node.Position);
        }

        _instructions.Add(new Instruction(OpCodes.DefineVar, node.Name));
    }

    public void Visit(VariableAccessExpression node)
    {
        RequireVariable(node.Name, node.Position);
        _instructions.Add(new Instruction(OpCodes.LoadVar, node.Name));
    }

    public void Visit(AssignmentStatement node)
    {
        RequireVariable(node.Name, node.Position);
        node.Value.Accept(this);
        _instructions.Add(new Instruction(OpCodes.StoreVar, node.Name));
    }

    public void Visit(SubprogramDeclaration node)
    {
        throw new CodegenException("Subprogram generation is not implemented", node.Position);
    }

    public void Visit(CallStatement node)
    {
        throw new CodegenException("Procedure call generation is not implemented", node.Position);
    }

    public void Visit(ReturnStatement node)
    {
        throw new CodegenException("Return generation is not implemented", node.Position);
    }

    private void RequireVariable(string name, SourcePosition position)
    {
        if (!_globalVariables.Contains(name))
        {
            throw new CodegenException($"Unknown variable '{name}'", position);
        }
    }

    private static Instruction ResolveCall(FunctionCallExpression node)
    {
        if (!BuiltinFunctions.TryGetValue(node.Name, out (OpCodes Operation, int ArgumentCount) builtinFunction))
        {
            throw new CodegenException($"Unknown function '{node.Name}'", node.Position);
        }

        (OpCodes operation, int expectedCount) = builtinFunction;
        if (node.Arguments.Count != expectedCount)
        {
            throw new CodegenException(
                $"Function '{node.Name}' expects {expectedCount} argument(s), got {node.Arguments.Count}",
                node.Position);
        }

        return operation is OpCodes.Min or OpCodes.Max
            ? new Instruction(operation, node.Arguments.Count)
            : new Instruction(operation);
    }

    private static OpCodes ToOpCode(BinaryOperationExpression node)
    {
        return node.Operation switch
        {
            BinaryOperation.Add => OpCodes.Add,
            BinaryOperation.Subtract => OpCodes.Sub,
            BinaryOperation.Multiply => OpCodes.Mul,
            BinaryOperation.Divide => OpCodes.Div,
            BinaryOperation.Modulo => OpCodes.Mod,
            BinaryOperation.And => OpCodes.And,
            BinaryOperation.Or => OpCodes.Or,
            BinaryOperation.Equal => OpCodes.Eq,
            BinaryOperation.NotEqual => OpCodes.Ne,
            BinaryOperation.LessThan => OpCodes.Lt,
            BinaryOperation.LessThanOrEqual => OpCodes.Le,
            BinaryOperation.GreaterThan => OpCodes.Gt,
            BinaryOperation.GreaterThanOrEqual => OpCodes.Ge,
            _ => throw new CodegenException($"Unknown operator '{node.Operation}'", node.Position),
        };
    }
}