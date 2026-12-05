using Lexer;

using Parsing;

using VM;

namespace Parser.Tests;

public class ParserTests
{
    [Fact]
    public void ParseProgram_EmptyBlock_ReturnsNoInstructions()
    {
        Parsing.Parser parser = new("program Test; begin end.");

        Assert.Empty(parser.ParseProgram());
    }

    [Fact]
    public void ParseProgram_WriteAndWriteln_ReturnsInstructionsInOrder()
    {
        Parsing.Parser parser = new("program Test; begin write(3); writeln(((4))); end.");
        Instruction[] expected =
        [
            new Instruction(OpCodes.Push, 3),
            new Instruction(OpCodes.Write),
            new Instruction(OpCodes.Push, 4),
            new Instruction(OpCodes.Writeln),
        ];

        Assert.Equal(expected, parser.ParseProgram());
    }

    [Fact]
    public void ParseProgram_MultiplicationChain_ReturnsInstructionsInOrder()
    {
        Parsing.Parser parser = new("program Test; begin writeln(2 * 3 * 4); end.");
        Instruction[] expected =
        [
            new Instruction(OpCodes.Push, 2),
            new Instruction(OpCodes.Push, 3),
            new Instruction(OpCodes.Mul),
            new Instruction(OpCodes.Push, 4),
            new Instruction(OpCodes.Mul),
            new Instruction(OpCodes.Writeln),
        ];

        Assert.Equal(expected, parser.ParseProgram());
    }

    public static TheoryData<string, Instruction[]> PlusAndMultiplicationChainCases() => new()
    {
        {
            "program Test; begin write(8 + 3 * 2); end.", [
                new Instruction(OpCodes.Push, 8),
                new Instruction(OpCodes.Push, 3),
                new Instruction(OpCodes.Push, 2),
                new Instruction(OpCodes.Mul),
                new Instruction(OpCodes.Add),
                new Instruction(OpCodes.Write),
            ]
        },
        {
            "program Test; begin write(2 * 3 + 8); end.", [
                new Instruction(OpCodes.Push, 2),
                new Instruction(OpCodes.Push, 3),
                new Instruction(OpCodes.Mul),
                new Instruction(OpCodes.Push, 8),
                new Instruction(OpCodes.Add),
                new Instruction(OpCodes.Write),
            ]
        },
    };

    [Theory]
    [MemberData(nameof(PlusAndMultiplicationChainCases))]
    public void ParseProgram_PlusAndMultiplicationChain_ReturnsInstructionsInOrder(string source, Instruction[] expected)
    {
        Parsing.Parser parser = new(source);
        Assert.Equal(expected, parser.ParseProgram());
    }

    public static TheoryData<string, string, int, int> CorrectThrowingErrorCases() => new()
    {
        { "program Demo;\nbegin end", "Expected Dot, found Eof", 2, 9 },
        { "program Demo;\nbegin end. extra", "Expected Eof, found Identifier", 2, 11 },
        { "program Demo;\nbegin writeln(2) end.", "Expected Semicolon, found End", 2, 17 },
        { "program Demo;\nbegin writeln(2; end.", "Expected CloseParen, found Semicolon", 2, 15 },
        { "program Demo;\nbegin writeln(); end.", "Expected IntegerLiteral, found CloseParen", 2, 14 },
        { "program Demo;\nbegin writeln(99999999999); end.", "Integer is out of range", 2, 14 },
        { "program Demo;\nbegin writeln(1 < 2 < 3); end.", "Expected CloseParen, found Less", 2, 20 },
        { "program Demo;\nbegin writeln(read(1)); end.", "Expected CloseParen, found IntegerLiteral", 2, 19 },
        { "program Demo;\nbegin writeln(foo(1)); end.", "Unknown function 'foo'", 2, 14 },
        { "program Demo;\nbegin writeln(abs(1, 2)); end.", "Function 'abs' expects 1 argument(s), got 2", 2, 14 },
        { "program Demo;\nbegin writeln(max(1)); end.", "Function 'max' expects 2 argument(s), got 1", 2, 14 },
    };

    [Theory]
    [MemberData(nameof(CorrectThrowingErrorCases))]
    public void ParseProgram_InvalidProgram_ReportsErrorPosition(string source, string message, int line, int column)
    {
        Parsing.Parser parser = new(source);

        ParserException error = Assert.Throws<ParserException>(parser.ParseProgram);

        Assert.Contains(message, error.Message);
        Assert.Equal(new SourcePosition(line, column), error.Position);
    }

    [Fact]
    public void ParseProgram_UnaryMinusAndMultiplication_ReturnsInstructionsInOrder()
    {
        Parsing.Parser parser = new("program Test; begin writeln(-2 * 3); end.");
        Instruction[] expected =
        [
            new Instruction(OpCodes.Push, 2),
            new Instruction(OpCodes.Neg),
            new Instruction(OpCodes.Push, 3),
            new Instruction(OpCodes.Mul),
            new Instruction(OpCodes.Writeln),
        ];

        Assert.Equal(expected, parser.ParseProgram());
    }

    [Fact]
    public void ParseProgram_FunctionCalls_EmitArgumentsBeforeCalls()
    {
        Parsing.Parser parser = new("program Test; begin writeln(max(read(), abs(-3))); end.");
        Instruction[] expected =
        [
            new Instruction(OpCodes.Read),
            new Instruction(OpCodes.Push, 3),
            new Instruction(OpCodes.Neg),
            new Instruction(OpCodes.Abs),
            new Instruction(OpCodes.Max, 2),
            new Instruction(OpCodes.Writeln),
        ];

        Assert.Equal(expected, parser.ParseProgram());
    }
}