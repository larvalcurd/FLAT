using Parsing;

using Semantics;

namespace Interpreter.IntegrationTests;

public class ForCounterSemanticsTests
{
    public static TheoryData<string> ValidForCounterCases() => new()
    {
        {
            """
            program ReuseCounter;
            var i: integer;
            begin
                for i := 1 to 2 do write(i);
                i := 3;
                for i := 1 to 2 do write(i);
            end.
            """
        },
        {
            """
            program NestedLoops;
            var i, j: integer;
            begin
                for i := 1 to 2 do
                    for j := i to 2 do write(i + j);
            end.
            """
        },
        {
            """
            program CounterInBounds;
            var i: integer;
            begin
                for i := i to i do write(i);
            end.
            """
        },
    };

    [Theory]
    [MemberData(nameof(ValidForCounterCases))]
    public void Check_ValidForCounters_AcceptsProgram(string source)
    {
        Parser parser = new(source);
        SemanticsChecker checker = new();

        Exception? error = Record.Exception(() => checker.Check(parser.ParseProgram()));

        Assert.Null(error);
    }
}