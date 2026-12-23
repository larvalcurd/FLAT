namespace Interpreter.IntegrationTests;

public class DepthTests
{
    private const int Depth = 100_000;

    [Fact]
    public void Run_DeepParentheses_ReportsError()
    {
        string expression = new string('(', Depth) + "1" + new string(')', Depth);
        AssertNestingError($"write({expression})");
    }

    [Fact]
    public void Run_DeepUnaryMinus_ReportsError()
    {
        string expression = new string('-', Depth) + "1";
        AssertNestingError($"write({expression})");
    }

    [Fact]
    public void Run_LongAdditionChain_ReportsError()
    {
        string expression = Repeat("1 + ") + "1";
        AssertNestingError($"write({expression})");
    }

    [Fact]
    public void Run_DeepFunctionCalls_ReportsError()
    {
        string expression = Repeat("abs(") + "1" + new string(')', Depth);
        AssertNestingError($"write({expression})");
    }

    [Fact]
    public void Run_DeepIfStatements_ReportsError()
    {
        AssertNestingError(Repeat("if 1 = 1 then ") + "write(1)");
    }

    [Fact]
    public void Run_DeepWhileStatements_ReportsError()
    {
        AssertNestingError(Repeat("while 1 = 2 do ") + "write(1)");
    }

    [Fact]
    public void Run_ExcessiveRecursion_ReportsError()
    {
        AssertDepthError(Countdown(10_001), "Maximum call depth exceeded");
    }

    [Fact]
    public void Run_RecursionAtLimit_Completes()
    {
        using StringWriter output = new();
        using StringWriter errors = new();

        int exitCode = Interpreter.Run(Countdown(10_000), TextReader.Null, output, errors);

        Assert.Equal(0, exitCode);
        Assert.Empty(errors.ToString());
        Assert.Equal("1", output.ToString());
    }

    private static string Repeat(string text) => string.Concat(Enumerable.Repeat(text, Depth));

    private static string Countdown(int count) => $"""
                                                   program Test;
                                                   procedure CountDown(n: integer);
                                                   begin
                                                       if n > 1 
                                                       then 
                                                           CountDown(n - 1) 
                                                       else 
                                                           write(n);
                                                   end;
                                                   begin
                                                       CountDown({count});
                                                   end.
                                                   """;

    private static void AssertNestingError(string statement)
    {
        string source = $"program Test; begin write(7); {statement}; end.";
        Exception? error = null;
        Thread thread = new(
            () => error = Record.Exception(() => AssertDepthError(source, "Program nesting is too deep")),
            256 * 1024);

        thread.Start();
        thread.Join();

        if (error != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(error);
        }
    }

    private static void AssertDepthError(string source, string message)
    {
        using StringWriter output = new();
        using StringWriter errors = new();

        int exitCode = Interpreter.Run(source, TextReader.Null, output, errors);

        Assert.Equal(1, exitCode);
        Assert.Empty(output.ToString());
        Assert.Contains(message, errors.ToString());
    }
}