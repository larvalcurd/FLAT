using Ast;
using Ast.Declarations;
using Ast.Expressions;

namespace Semantics.Passes;

public sealed class ResolveTypesPass : AbstractPass
{
    public override void Visit(LiteralExpression node)
    {
        node.ResultType = node.Type;
    }

    public override void Visit(VariableAccessExpression node)
    {
        node.ResultType = node.Variable!.DeclaredType;
    }

    public override void Visit(FunctionCallExpression node)
    {
        base.Visit(node);
        node.ResultType = CheckArguments(node, node.Function!.Signature);
    }

    public override void Visit(UnaryOperationExpression node)
    {
        base.Visit(node);
        DataType? operand = node.Operand.ResultType;
        node.ResultType = node.Operation switch
        {
            UnaryOperation.Negate when operand is DataType.Integer or DataType.Real => operand,
            UnaryOperation.Not when operand is DataType.Integer or DataType.Boolean => operand,
            _ => throw new SemanticException(
                $"Unary operation {node.Operation} is not allowed for type {operand}",
                node.Position
            ),
        };
    }

    public override void Visit(BinaryOperationExpression node)
    {
        base.Visit(node);
        DataType? left = node.Left.ResultType;
        DataType? right = node.Right.ResultType;
        DataType? result = left == right ? GetBinaryResultType(node.Operation, left) : null;
        node.ResultType = result ?? throw new SemanticException(
            $"Binary operation {node.Operation} is not allowed for types {left} and {right}",
            node.Position
        );
    }

    public override void Visit(VariableDeclaration node)
    {
        node.DefaultValue?.Accept(this);
    }

    private static DataType? CheckArguments(FunctionCallExpression node, FunctionSignature signature)
    {
        DataType? numericType = null;
        if (signature.HasNumericParameters)
        {
            Expression first = node.Arguments[0];
            numericType = first.ResultType;
            if (numericType is not (DataType.Integer or DataType.Real))
            {
                throw new SemanticException(
                    $"Argument 1 of '{node.Name}' must have type Integer or Real, got {numericType}",
                    first.Position
                );
            }
        }

        for (int i = 0; i < node.Arguments.Count; i++)
        {
            Expression argument = node.Arguments[i];
            DataType? expected = numericType ?? signature.ParameterTypes[i];
            if (argument.ResultType != expected)
            {
                throw new SemanticException(
                    $"Argument {i + 1} of '{node.Name}' must have type {expected}, got {argument.ResultType}",
                    argument.Position
                );
            }
        }

        return numericType ?? signature.ReturnType;
    }

    private static DataType? GetBinaryResultType(BinaryOperation operation, DataType? operand)
    {
        return operation switch
        {
            BinaryOperation.Add or BinaryOperation.Subtract or BinaryOperation.Multiply
                when operand is DataType.Integer or DataType.Real => operand,
            BinaryOperation.Divide or BinaryOperation.Modulo when operand == DataType.Integer => operand,
            BinaryOperation.RealDivide when operand == DataType.Real => operand,
            BinaryOperation.And or BinaryOperation.Or when operand is DataType.Integer or DataType.Boolean => operand,
            BinaryOperation.Equal or BinaryOperation.NotEqual when operand.HasValue => DataType.Boolean,
            BinaryOperation.LessThan or BinaryOperation.LessThanOrEqual
                or BinaryOperation.GreaterThan or BinaryOperation.GreaterThanOrEqual
                when operand is DataType.Integer or DataType.Real => DataType.Boolean,
            _ => null,
        };
    }
}