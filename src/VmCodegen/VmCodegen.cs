using Ast;
using Ast.Expressions;
using Ast.Statements;

using VM;

namespace CodeGeneration;

public class VmCodegen : IAstVisitor
{
    private List<Instruction> _instructions = [];

    public List<Instruction> GenerateCode(ProgramNode program)
    {
        _instructions = [];
        program.Accept(this);
        return _instructions;
    }

    public void Visit(ProgramNode node)
    {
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

    private static Instruction ResolveCall(FunctionCallExpression node)
    {
        (OpCodes operation, int expectedCount) = node.Name switch
        {
            "read" => (OpCodes.Read, 0),
            "readln" => (OpCodes.Readln, 0),
            "abs" => (OpCodes.Abs, 1),
            "min" => (OpCodes.Min, 2),
            "max" => (OpCodes.Max, 2),
            _ => throw new CodegenException($"Unknown function '{node.Name}'", node.Position),
        };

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