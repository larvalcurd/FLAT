using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Parsing;

using Semantics;

namespace Interpreter.IntegrationTests;

public class TypeSemanticsTests
{
    [Fact]
    public void Check_ProgramAgain_PopulatesTypesAndResolvesDeclarations()
    {
        Parser parser = new(
            """
            program Test;
            var x: integer;
            function F(x: integer): integer;
            begin
                return x;
            end;
            begin
                x := F(1);
                write(x < 2);
            end.
            """);
        ProgramNode program = parser.ParseProgram();
        SemanticsChecker checker = new();
        checker.Check(program);

        checker.Check(program);

        VariableDeclaration global = Assert.IsType<VariableDeclaration>(program.Declarations[0]);
        FunctionDeclaration function = Assert.IsType<FunctionDeclaration>(program.Declarations[1]);
        ReturnStatement returned = Assert.IsType<ReturnStatement>(Assert.Single(function.Body.Statements));
        VariableAccessExpression parameter = Assert.IsType<VariableAccessExpression>(returned.Value);
        Assert.Same(function, returned.Subprogram);
        Assert.Same(Assert.Single(function.Parameters), parameter.Variable);
        Assert.Equal(DataType.Integer, parameter.ResultType);

        AssignmentStatement assignment = Assert.IsType<AssignmentStatement>(program.Body.Statements[0]);
        FunctionCallExpression call = Assert.IsType<FunctionCallExpression>(assignment.Value);
        Assert.Same(global, assignment.Variable);
        Assert.Same(function, call.Function);
        Assert.Equal(DataType.Integer, call.ResultType);

        WriteStatement write = Assert.IsType<WriteStatement>(program.Body.Statements[1]);
        BinaryOperationExpression comparison = Assert.IsType<BinaryOperationExpression>(write.Value);
        Assert.Equal(DataType.Boolean, comparison.ResultType);
    }

    [Fact]
    public void Check_ForCounterOfTypeReal_RejectsProgram()
    {
        SourcePosition position = new(1, 1);
        VariableDeclaration counter = new("i", position, DataType.Real);
        ForLoopStatement loop = new(
            "i",
            position,
            new LiteralExpression(1, position),
            new LiteralExpression(2, position),
            new BlockStatement([], position),
            position);
        ProgramNode program = new("Test", [counter], new BlockStatement([loop], position), position);
        SemanticsChecker checker = new();

        SemanticException error = Assert.Throws<SemanticException>(() => checker.Check(program));

        Assert.Contains("For counter must have type Integer, got Real", error.Message);
    }

    public static TheoryData<BinaryOperation, DataType, DataType> InvalidNumericOperations() => new()
    {
        { BinaryOperation.Add, DataType.Integer, DataType.Real },
        { BinaryOperation.Divide, DataType.Real, DataType.Real },
    };

    [Theory]
    [MemberData(nameof(InvalidNumericOperations))]
    public void Check_InvalidNumericOperation_RejectsProgram(BinaryOperation operation, DataType left, DataType right)
    {
        (ProgramNode program, _) = CreateBinaryProgram(operation, left, right);
        SemanticsChecker checker = new();

        SemanticException error = Assert.Throws<SemanticException>(() => checker.Check(program));

        Assert.Contains($"Binary operation {operation} is not allowed for types {left} and {right}", error.Message);
    }

    [Fact]
    public void Check_RealAddition_ProducesRealResult()
    {
        (ProgramNode program, BinaryOperationExpression expression) =
            CreateBinaryProgram(BinaryOperation.Add, DataType.Real, DataType.Real);
        SemanticsChecker checker = new();

        checker.Check(program);

        Assert.Equal(DataType.Real, expression.ResultType);
    }

    public static TheoryData<string, int, DataType> BuiltinSignatureCases() => new()
    {
        { "read", 0, DataType.Integer },
        { "readln", 0, DataType.Integer },
        { "abs", 1, DataType.Integer },
        { "abs", 1, DataType.Real },
        { "min", 3, DataType.Integer },
        { "max", 3, DataType.Real },
    };

    [Theory]
    [MemberData(nameof(BuiltinSignatureCases))]
    public void Check_BuiltinCallAgain_ResolvesDeclarationAndResultType(string name, int count, DataType type)
    {
        SourcePosition position = new(1, 1);
        VariableDeclaration variable = new("x", position, type);
        Expression[] arguments = Enumerable.Range(0, count)
            .Select(_ => (Expression)new VariableAccessExpression("x", position))
            .ToArray();
        FunctionCallExpression call = new(name, arguments, position);
        BlockStatement body = new([new WriteStatement(call, true, position)], position);
        ProgramNode program = new("Test", [variable], body, position);
        SemanticsChecker checker = new();
        checker.Check(program);

        checker.Check(program);

        BuiltinFunctionDeclaration declaration = Assert.IsType<BuiltinFunctionDeclaration>(call.Function);
        Assert.Equal(name, declaration.Name);
        Assert.Equal(type, call.ResultType);
    }

    [Fact]
    public void Check_VariadicBuiltinWithMixedNumericArguments_RejectsProgram()
    {
        SourcePosition position = new(1, 1);
        VariableDeclaration variable = new("x", position, DataType.Real);
        FunctionCallExpression call = new(
            "max",
            [
                new VariableAccessExpression("x", position),
                new VariableAccessExpression("x", position),
                new LiteralExpression(1, position),
            ],
            position);
        BlockStatement body = new([new WriteStatement(call, true, position)], position);
        ProgramNode program = new("Test", [variable], body, position);
        SemanticsChecker checker = new();

        SemanticException error = Assert.Throws<SemanticException>(() => checker.Check(program));

        Assert.Contains("Argument 3 of 'max' must have type Real, got Integer", error.Message);
    }

    private static (ProgramNode Program, BinaryOperationExpression Expression) CreateBinaryProgram(
        BinaryOperation operation,
        DataType leftType,
        DataType rightType)
    {
        SourcePosition position = new(1, 1);
        VariableDeclaration left = new("left", position, leftType);
        VariableDeclaration right = new("right", position, rightType);
        BinaryOperationExpression expression = new(
            new VariableAccessExpression(left.Name, position),
            operation,
            new VariableAccessExpression(right.Name, position),
            position);
        WriteStatement write = new(expression, true, position);
        ProgramNode program = new("Test", [left, right], new BlockStatement([write], position), position);
        return (program, expression);
    }
}