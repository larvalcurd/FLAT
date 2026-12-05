using Ast;
using Ast.Expressions;
using Ast.Statements;

using Lexer;

using Parsing;

namespace Parser.Tests;

public class ParserTests
{
    [Fact]
    public void ParseProgram_KeepsNameAndEmptyBody()
    {
        ProgramNode program = new Parsing.Parser("program Demo; begin end.").ParseProgram();

        Assert.Equal("demo", program.Name);
        Assert.Empty(program.Body.Statements);
    }

    [Fact]
    public void ParseProgram_MultiplicationBindsBeforeAddition()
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
    public void ParseProgram_SubtractionGroupsFromTheLeft()
    {
        BinaryOperationExpression last = Assert.IsType<BinaryOperationExpression>(ParsePrintedExpression("10 - 3 - 2"));
        BinaryOperationExpression first = Assert.IsType<BinaryOperationExpression>(last.Left);

        Assert.Equal(BinaryOperation.Subtract, last.Operation);
        Assert.Equal(BinaryOperation.Subtract, first.Operation);
        Assert.Equal(2, Assert.IsType<LiteralExpression>(last.Right).Value);
    }

    [Fact]
    public void ParseProgram_KeepsNestedCallsAndTheirPositions()
    {
        FunctionCallExpression max = Assert.IsType<FunctionCallExpression>(ParsePrintedExpression("max(read(), abs(-3))"));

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
                UnaryOperationExpression negation = Assert.IsType<UnaryOperationExpression>(Assert.Single(abs.Arguments));
                Assert.Equal(UnaryOperation.Negate, negation.Operation);
            });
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