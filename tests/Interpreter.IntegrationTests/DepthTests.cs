namespace Interpreter.IntegrationTests;

public class DepthTests
{
    private const int Depth = 100_000;

    public static TheoryData<string, string> DeepExpressionCases() => new()
    {
        { "(", ")" }, { "-", "" }, { "1 + ", "" }, { "abs(", ")" },
    };

    [Theory]
    [MemberData(nameof(DeepExpressionCases))]
    public void Run_DeepExpression_ReportsError(string prefix, string suffix)
    {
        string expression = Repeat(prefix) + "1" + Repeat(suffix);
        AssertNestingError($"write({expression})");
    }

    public static TheoryData<string> DeepStatementCases() =>
    [
        "if 1 = 1 then ",
        "while 1 = 2 do ",
    ];

    [Theory]
    [MemberData(nameof(DeepStatementCases))]
    public void Run_DeepStatement_ReportsError(string prefix)
    {
        AssertNestingError(Repeat(prefix) + "write(1)");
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

    private static string Repeat(string text) =>
        text.Length == 0 ? "" : string.Concat(Enumerable.Repeat(text, Depth));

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