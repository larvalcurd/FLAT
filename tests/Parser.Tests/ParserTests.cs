using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Parsing;

namespace Parser.Tests;

public class ParserTests
{
    [Fact]
    public void ParseProgram_EmptyProgram_PreservesNameAndBody()
    {
        ProgramNode program = new Parsing.Parser("program Demo; begin end.").ParseProgram();

        Assert.Equal("demo", program.Name);
        Assert.Empty(program.Body.Statements);
    }

    [Fact]
    public void ParseProgram_AdditionAndMultiplication_BindsMultiplicationFirst()
    {
        BinaryOperationExpression sum = Assert.IsType<BinaryOperationExpression>(ParsePrintedExpression("2 + 1 * 3"));
        BinaryOperationExpression product = Assert.IsType<BinaryOperationExpression>(sum.Right);

        Assert.Equal(BinaryOperation.Add, sum.Operation);
        Assert.Equal(2, Assert.IsType<LiteralExpression>(sum.Left).Value);
        Assert.Equal(BinaryOperation.Multiply, product.Operation);
        Assert.Equal(1, Assert.IsType<LiteralExpression>(product.Left).Value);
        Assert.Equal(3, Assert.IsType<LiteralExpression>(product.Right).Value);
    }

    [Fact]
    public void ParseProgram_ChainedSubtraction_GroupsFromLeft()
    {
        BinaryOperationExpression last = Assert.IsType<BinaryOperationExpression>(ParsePrintedExpression("10 - 3 - 2"));
        BinaryOperationExpression first = Assert.IsType<BinaryOperationExpression>(last.Left);

        Assert.Equal(BinaryOperation.Subtract, last.Operation);
        Assert.Equal(BinaryOperation.Subtract, first.Operation);
        Assert.Equal(2, Assert.IsType<LiteralExpression>(last.Right).Value);
    }

    [Fact]
    public void ParseProgram_NestedCalls_PreservesCallPositions()
    {
        FunctionCallExpression max =
            Assert.IsType<FunctionCallExpression>(ParsePrintedExpression("max(read(), abs(-3))"));

        Assert.Equal("max", max.Name);
        Assert.Collection(
            max.Arguments,
            argument =>
            {
                FunctionCallExpression read = Assert.IsType<FunctionCallExpression>(argument);
                Assert.Equal("read", read.Name);
                Assert.Equal(new SourcePosition(2, 18), read.Position);
                Assert.Empty(read.Arguments);
            },
            argument =>
            {
                FunctionCallExpression abs = Assert.IsType<FunctionCallExpression>(argument);
                Assert.Equal("abs", abs.Name);
                UnaryOperationExpression negation =
                    Assert.IsType<UnaryOperationExpression>(Assert.Single(abs.Arguments));
                Assert.Equal(UnaryOperation.Negate, negation.Operation);
            });
    }

    [Fact]
    public void ParseProgram_FunctionDeclaration_PreservesParametersAndReturnExpression()
    {
        Parsing.Parser parser = new("""
                                    program IntAdd;
                                    function Add(a, b: integer; c: integer): integer;
                                    var total: integer;
                                    begin
                                        total := a + b;
                                        total := total + c;
                                        return total;
                                    end;
                                    begin end.
                                    """);

        ProgramNode program = parser.ParseProgram();

        FunctionDeclaration function = Assert.IsType<FunctionDeclaration>(Assert.Single(program.Declarations));
        Assert.Equal("add", function.Name);
        Assert.True(function.ReturnsValue);
        Assert.Equal(["a", "b", "c"], function.Parameters.Select(parameter => parameter.Name));
        Assert.Equal("total", Assert.Single(function.LocalVariables).Name);
    }

    [Fact]
    public void ParseProgram_Procedure_PreservesCallAndBareReturn()
    {
        Parsing.Parser parser = new("""
                                    program RetFinish;
                                    procedure Finish();
                                    begin
                                        return;
                                    end;
                                    begin
                                        Finish();
                                    end.
                                    """);

        ProgramNode program = parser.ParseProgram();

        FunctionDeclaration procedure = Assert.IsType<FunctionDeclaration>(Assert.Single(program.Declarations));
        Assert.False(procedure.ReturnsValue);
        Assert.Empty(procedure.Parameters);
        Assert.Null(Assert.IsType<ReturnStatement>(Assert.Single(procedure.Body.Statements)).Value);
        CallStatement statement = Assert.IsType<CallStatement>(Assert.Single(program.Body.Statements));
        Assert.Equal("finish", statement.Call.Name);
        Assert.Empty(statement.Call.Arguments);
    }

    [Fact]
    public void ParseProgram_NestedIf_BindsElseToNearestIf()
    {
        Parsing.Parser parser = new("program Test;\nbegin if 1 = 1 then if 2 = 3 then write(1) else write(2); end.");

        ProgramNode program = parser.ParseProgram();

        IfElseStatement outer = Assert.IsType<IfElseStatement>(Assert.Single(program.Body.Statements));
        IfElseStatement inner = Assert.IsType<IfElseStatement>(outer.ThenBranch);
        Assert.Equal(new SourcePosition(2, 6), outer.Position);
        Assert.IsType<BinaryOperationExpression>(outer.Condition);
        Assert.Null(outer.ElseBranch);
        Assert.IsType<WriteStatement>(inner.ThenBranch);
        Assert.IsType<WriteStatement>(inner.ElseBranch);
    }

    [Fact]
    public void ParseProgram_NestedLoops_PreservesBoundsAndBlockBodies()
    {
        Parsing.Parser parser =
            new("program Test;\nbegin while 1 = 1 do begin for i := 2 to 4 do begin write(i); end; end; end.");

        ProgramNode program = parser.ParseProgram();

        WhileLoopStatement loop = Assert.IsType<WhileLoopStatement>(Assert.Single(program.Body.Statements));
        BlockStatement body = Assert.IsType<BlockStatement>(loop.LoopBody);
        ForLoopStatement counted = Assert.IsType<ForLoopStatement>(Assert.Single(body.Statements));
        Assert.Equal(new SourcePosition(2, 6), loop.Position);
        Assert.Equal(new SourcePosition(2, 27), counted.Position);
        Assert.Equal(new SourcePosition(2, 31), counted.CounterPosition);
        Assert.Equal("i", counted.CounterName);
        Assert.Equal(2, Assert.IsType<LiteralExpression>(counted.StartValue).Value);
        Assert.Equal(4, Assert.IsType<LiteralExpression>(counted.EndValue).Value);
        Assert.IsType<WriteStatement>(Assert.Single(Assert.IsType<BlockStatement>(counted.LoopBody).Statements));
    }

    [Fact]
    public void ParseProgram_ReturnBeforeElse_PreservesBareReturn()
    {
        Parsing.Parser parser =
            new("program Test; procedure p(); begin if 1 = 1 then return else return; end; begin end.");

        ProgramNode program = parser.ParseProgram();

        FunctionDeclaration procedure = Assert.IsType<FunctionDeclaration>(Assert.Single(program.Declarations));
        IfElseStatement conditional = Assert.IsType<IfElseStatement>(Assert.Single(procedure.Body.Statements));
        Assert.Null(Assert.IsType<ReturnStatement>(conditional.ThenBranch).Value);
        Assert.Null(Assert.IsType<ReturnStatement>(conditional.ElseBranch).Value);
    }

    public static TheoryData<string, string, int, int> InvalidProgramCases() => new()
    {
        { "program Demo;\nbegin end", "Expected Dot, found Eof", 2, 9 },
        { "program Demo;\nbegin end. extra", "Expected Eof, found Identifier", 2, 11 },
        { "program Demo;\nbegin writeln(2) end.", "Expected Semicolon, found End", 2, 17 },
        { "program Demo;\nbegin writeln(2; end.", "Expected CloseParen, found Semicolon", 2, 15 },
        { "program Demo;\nbegin writeln(); end.", "Expected IntegerLiteral, found CloseParen", 2, 14 },
        { "program Demo;\nbegin writeln(99999999999); end.", "Integer is out of range", 2, 14 },
        { "program Demo;\nbegin writeln(1 < 2 < 3); end.", "Expected CloseParen, found Less", 2, 20 },
        { "program Demo;\nbegin writeln(read(1)); end.", "Expected CloseParen, found IntegerLiteral", 2, 19 },
        { "program Demo;\nbegin if 1 = 1 write(1); end.", "Expected Then, found Write", 2, 15 },
        { "program Demo;\nbegin while 1 = 1 write(1); end.", "Expected Do, found Write", 2, 18 },
        { "program Demo;\nbegin for i 1 to 2 do write(i); end.", "Expected Assign, found IntegerLiteral", 2, 12 },
        { "program Demo;\nbegin for i := 1 2 do write(i); end.", "Expected To, found IntegerLiteral", 2, 17 },
        { "program Demo;\nbegin for i := 1 to 2 write(i); end.", "Expected Do, found Write", 2, 22 },
        {
            "program Demo;\nbegin if 1 = 1 then write(1); else write(2); end.", "Expected a statement, found Else", 2,
            30
        },
    };

    [Theory]
    [MemberData(nameof(InvalidProgramCases))]
    public void ParseProgram_InvalidProgram_ReportsErrorPosition(string source, string message, int line, int column)
    {
        Parsing.Parser parser = new(source);

        ParserException error = Assert.Throws<ParserException>(parser.ParseProgram);

        Assert.Contains(message, error.Message);
        Assert.Equal(new SourcePosition(line, column), error.Position);
    }

    private static Expression ParsePrintedExpression(string expression)
    {
        ProgramNode program = new Parsing.Parser($"program Test;\nbegin writeln({expression}); end.").ParseProgram();
        WriteStatement write = Assert.IsType<WriteStatement>(Assert.Single(program.Body.Statements));
        return write.Value;
    }
}