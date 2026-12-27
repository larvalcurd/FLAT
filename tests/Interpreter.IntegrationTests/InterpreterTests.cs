using System.Globalization;

namespace Interpreter.IntegrationTests;

public class InterpreterTests
{
    private const string GcdProgram = """
        program GCD;
        var a, b, c: integer;
        begin
            a := read();
            b := read();
            while b <> 0
            do
                begin
                    c := a mod b;
                    a := b;
                    b := c;
                end;
            writeln(a);
        end.
        """;

    private const string PowProgram = """
        program Pow;
        var a, b, c, i: integer;
        begin
            a := read();
            b := read();
            c := 1;
            for i := 1 to b
            do
                c := c * a;
            writeln(c);
        end.
        """;

    private const string IsPrimeProgram = """
        program IsPrime;
        var n, i: integer;
            prime: boolean;
        begin
            n := read();
            prime := n >= 2;
            i := 2;
            while prime and (i <= n div i)
            do
                begin
                    if n mod i = 0
                    then
                        prime := false;
                    i := i + 1;
                end;
            if prime
            then
                writeln(1)
            else
                writeln(0);
        end.
        """;

    public static TheoryData<string, string> ExpressionPrecedenceCases() =>
        new() { { "2 + 3 * 4", "14" }, { "(2 + 3) * 4", "20" }, { "not 1 + 2", "0" }, };

    [Theory]
    [MemberData(nameof(ExpressionPrecedenceCases))]
    public void Run_Expression_RespectsPrecedence(string expression, string expected)
    {
        AssertExpressionOutput(expression, expected);
    }

    public static TheoryData<string, string> LeftAssociativityCases() => new()
    {
        { "10 - 3 - 2", "5" }, { "20 div 2 div 2", "5" },
    };

    [Theory]
    [MemberData(nameof(LeftAssociativityCases))]
    public void Run_Expression_UsesLeftAssociativity(string expression, string expected)
    {
        AssertExpressionOutput(expression, expected);
    }

    public static TheoryData<string, string> ExpressionPrintResultCases() => new()
    {
        { "2147483647", "2147483647" },
        { "-2147483647 - 1", "-2147483648" },
        { "2147483647 + 1", "-2147483648" },
        { "(-2147483647 - 1) - 1", "2147483647" },
        { "2147483647 * 2", "-2" },
        { "-(-2147483647 - 1)", "-2147483648" },
        { "(-2147483647 - 1) div 1", "-2147483648" },
        { "(-2147483647 - 1) mod 1", "0" },
        { "abs(-2147483647)", "2147483647" },
        { "-7 div 2", "-3" },
        { "-7 mod 2", "-1" },
        { "7 mod -2", "1" },
        { "20 div 3", "6" },
        { "20 mod 3", "2" },
        { "6 and 3", "2" },
        { "4 or 1", "5" },
    };

    [Theory]
    [MemberData(nameof(ExpressionPrintResultCases))]
    public void Run_IntegerOperator_PrintsResult(string expression, string expected)
    {
        AssertExpressionOutput(expression, expected);
    }

    public static TheoryData<string> IntegerOverflowCases() => new()
    {
        "(-2147483647 - 1) div -1", "(-2147483647 - 1) mod -1", "abs(-2147483647 - 1)",
    };

    [Theory]
    [MemberData(nameof(IntegerOverflowCases))]
    public void Run_IntegerOverflow_ReportsErrorAndStops(string expression)
    {
        string source = $"program Test; begin write(7); write({expression}); write(8); end.";

        using StringWriter output = new();
        using StringWriter errors = new();

        int exitCode = Interpreter.Run(source, TextReader.Null, output, errors);

        Assert.Equal(1, exitCode);
        Assert.Equal("7", output.ToString());
        Assert.False(string.IsNullOrWhiteSpace(errors.ToString()));
    }

    public static TheoryData<string, string> UnaryMinusCases() => new()
    {
        { "-(2 + 3)", "-5" }, { "-((2 + 3))", "-5" }, { "-(-(2 + 3))", "5" },
    };

    [Theory]
    [MemberData(nameof(UnaryMinusCases))]
    public void Run_Expression_EvaluatesUnaryMinusWithParentheses(string expression, string expected)
    {
        AssertExpressionOutput(expression, expected);
    }

    public static TheoryData<string, string> ComparisonCases() => new()
    {
        { "1 + 2 = 3", "true" },
        { "2 <> 2", "false" },
        { "3 > 2", "true" },
        { "2 >= 3", "false" },
        { "2 < 3", "true" },
        { "2 <= 2", "true" },
        { "(1 = 1) = (2 < 3)", "true" },
        { "(1 = 2) <> (2 < 3)", "true" },
    };

    [Theory]
    [MemberData(nameof(ComparisonCases))]
    public void Run_Comparison_PrintsBoolean(string expression, string expected)
    {
        AssertExpressionOutput(expression, expected);
    }

    public static TheoryData<string, string> RealExpressionCases() => new()
    {
        { "1.5 + 2.0 * 3.0 / 4.0", "3.0" },
        { "-7.0 / 2.0", "-3.5" },
        { "(16777216.0 + 1.0) - 16777216.0", "0.0" },
        { "0.1 + 0.2", "0.3" },
        { "1.0 = 1.0000001", "false" },
        { "-(1.5 + 2.5)", "-4.0" },
        { "-(-1.5)", "1.5" },
        { "-0.0", "0.0" },
        { "-0.0 = 0.0", "true" },
        { "min(abs(-2.5), 3.0, max(1.0, 4.0))", "2.5" },
        { "inttoreal(6) / 4.0", "1.5" },
        { "trunc(-2.9)", "-2" },
        { "round(2.5)", "3" },
        { "round(-2.5)", "-3" },
        { "trunc(-2147483648.0)", "-2147483648" },
        { "trunc(2147483520.0)", "2147483520" },
        { "round(-2147483648.0)", "-2147483648" },
        { "round(2147483520.0)", "2147483520" },
        { "0.1111125", "0.111112" },
        { "0.11111251", "0.111113" },
        { "-0.1111125", "-0.111112" },
        { "-0.11111251", "-0.111113" },
        { "0.000001234567", "0.00000123457" },
        { "1234564.875", "1234560.0" },
        { "1234565.0", "1234570.0" },
        { "-1234565.0", "-1234570.0" },
        { "3000000000.0", "3000000000.0" },
        { "340282346638528859811704183484516925440.0", "340282000000000000000000000000000000000.0" },
        { "340282346638528859811704183484516925441.0 = 340282346638528859811704183484516925440.0", "true" },
    };

    [Theory]
    [MemberData(nameof(RealExpressionCases))]
    public void Run_RealExpression_PrintsResult(string expression, string expected)
    {
        AssertExpressionOutput(expression, expected);
    }

    [Fact]
    public void Run_RealInputAndOutput_UseDecimalPointAcrossCultures()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
        try
        {
            AssertProgramOutput(
                "program Test; begin writeln(readlnreal() + 0.5); writeln(readreal()); end.",
                "1.25 ignored\r\n2.75",
                "1.75\n2.75\n"
            );
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    public static TheoryData<string, string, string> BasicProgramCases() => new()
    {
        { "program Test; begin end.", "", "" },
        {
            "PROGRAM Test; BEGIN WRITE(MAX(read(), ABS(-3))); WRITELN(min(readln(), 8)); WRITELN(read()); END.",
            "2 9 99\n7\n", "38\n7\n"
        },
        { "program Test; begin writeln(readln()); writeln(read()); end.", "10\n20\n", "10\n20\n" },
        { "program Test; begin writeln(readln()); writeln(read()); end.", "10\r\n20\r\n", "10\n20\n" },
        { "program Test; var x: integer; begin writeln(x); X := 5; writeln(x + 2); end.", "", "0\n7\n" },
        {
            "program Test; var x, y: integer; z: integer; begin x := read(); y := abs(x); z := y - x; writeln(z); end.",
            "-4", "8\n"
        },
        { "program VariadicFunctions; begin writeln(min(10, 5, -3)); writeln(max(1, 2, 9)); end.", "", "-3\n9\n" },
    };

    public static TheoryData<string, string, string> AlgorithmCases() => new()
    {
        {
            """
            program Factorial;
            function Fact(n: integer): integer;
            begin
                if n = 0
                then
                    return 1;
                return n * Fact(n - 1);
            end;
            begin
                writeln(Fact(read()));
            end.
            """,
            "5", "120\n"
        },
        { GcdProgram, "48 18", "6\n" },
        { GcdProgram, "7 0", "7\n" },
        { PowProgram, "2 5", "32\n" },
        { PowProgram, "3 0", "1\n" },
        { IsPrimeProgram, "1", "0\n" },
        { IsPrimeProgram, "2", "1\n" },
        { IsPrimeProgram, "9", "0\n" },
        { IsPrimeProgram, "17", "1\n" },
    };

    public static TheoryData<string, string, string> ConditionalCases() => new()
    {
        {
            "program Test; var i, j: integer; begin if 1 = 1 then write(1) else write(2); if 1 = 2 then write(3); end.",
            "", "1"
        },
        { "program Test; var i, j: integer; begin if 1 = 1 then if 1 = 2 then write(1) else write(2); end.", "", "2" },
        { "program Test; var i, j: integer; begin if 1 = 2 then write(1) else write(3); end.", "", "3" },
        { "program Test; begin if 1 = 2 then write(read()) else write(3); end.", "", "3" },
        { "program Test; begin if true then writeln(1); end.", "", "1\n" },
        { "program Test; begin if false then writeln(1) else writeln(2); end.", "", "2\n" },
    };

    public static TheoryData<string, string, string> LoopCases() => new()
    {
        {
            """
            program WhileLoopControl;
            var i: integer;
            begin
                i := 0;
                while i < 5
                do
                  begin
                    i := i + 1;
                    if i = 2
                    then
                      continue;
                    if i = 4
                    then
                      break;
                    write(i);
                end;
                writeln(i);
            end.
            """,
            "", "134\n"
        },
        {
            """
            program NestedLoopControl;
            var i, j: integer;
            begin
                for i := 1 to 2
                do
                  begin
                    for j := 1 to 5
                    do
                      begin
                        if j = 2
                        then
                          continue;
                        if j = 4
                        then
                          break;
                        writeln(i * 10 + j);
                    end;
                    writeln(j);
                end;
                writeln(i);
            end.
            """,
            "", "11\n13\n4\n21\n23\n4\n2\n"
        },
        {
            """
            program ContinueAtMaxCounter;
            var i: integer;
            begin
                for i := 2147483646 to 2147483647
                do
                  begin
                    if i = 2147483647
                    then
                      continue;
                    write(1);
                end;
                writeln(i);
            end.
            """,
            "", "12147483647\n"
        },
        { "program Test; var i, j: integer; begin for i := 2 to 4 do write(i); write(5); end.", "", "2345" },
        { "program Test; var i, j: integer; begin for i := 5 to 2 do write(0); write(i); end.", "", "5" },
        {
            "program Test; var i, j: integer; begin for i := 1 to 2 do for j := 1 to 2 do write(i * 10 + j); end.", "",
            "11122122"
        },
        { "program Test; var i: integer; begin for i := read() to read() do write(i); end.", "2 4", "234" },
        {
            "program Test; var i: integer; begin for i := 2147483647 to 2147483647 do write(1); write(i); end.", "",
            "12147483647"
        },
        {
            "program Test; var i: integer; begin for i := 1 to 2 do write(i);  write(i); for i := 3 to 4 do write(i); write(i); end.",
            "", "122344"
        },
        {
            """
            program Test;
            function F(): integer;
            var i: integer;
            begin
              for i := 1 to 3
              do
                if i = 2
                then
                  return i;
              return 1;
            end;
            begin
              write(F());
            end.
            """,
            "", "2"
        },
        {
            """
            program Test;
            var i, n: integer;
            begin
              n := 1;
              while n <= 2
              do
                begin
                  for i := 1 to n
                  do
                    write(i);
                  n := n + 1;
                end;
            end.
            """,
            "", "112"
        },
        {
            """
            program WhileInsideFor;
            var i, j: integer;
            begin
                for i := 1 to 3
                do
                    begin
                        j := 0;
                        while j < i
                        do
                            begin
                                j := j + 1;
                                write(i * 10 + j);
                            end;
                    end;
                writeln(i);
                writeln(j);
            end.
            """,
            "", "1121223132333\n3\n"
        },
        {
            """
            program NestedReturn;
            var i: integer;
            function Find(target: integer): integer;
            var i, j: integer;
            begin
                i := 0;
                while i < 3
                do
                    begin
                        i := i + 1;
                        for j := 1 to 3
                        do
                            if i * 10 + j = target
                            then
                                return i * 10 + j;
                    end;
                return -1;
            end;
            begin
                for i := 1 to 3
                do
                    writeln(Find(i * 10 + 2));
                writeln(Find(44));
                writeln(i);
            end.
            """,
            "", "12\n22\n32\n-1\n3\n"
        },
        {
            """
            program NestedBounds;
            var i, j: integer;
            begin
                for i := 1 to 3
                do
                    begin
                        for j := i to 2
                        do
                            write(i * 10 + j);
                        writeln(j);
                    end;
                writeln(i);
            end.
            """,
            "", "11122\n222\n3\n3\n"
        },
    };

    public static TheoryData<string, string, string> ForCounterCases() => new()
    {
        {
            """
            program EvaluateBoundsOnce;
            var i: integer;
            function First(): integer;
            begin
                write(7);
                return 2;
            end;
            function Last(): integer;
            begin
                write(8);
                return i + 1;
            end;
            begin
                for i := First() to Last()
                do
                    write(i);
            end.
            """,
            "", "7823"
        },
        {
            """
            program EmptyLoopBounds;
            var i: integer;
            begin
                for i := read() to read()
                do
                    write(9);
                write(i);
                write(read());
            end.
            """,
            "5 2 7", "57"
        },
        {
            """
            program LocalCounter;
            var i: integer;
            procedure UseLocal();
            var i: integer;
            begin
                i := 8;
                write(i);
            end;
            begin
                for i := 1 to 2
                do
                    begin
                        UseLocal();
                        write(i);
                    end;
            end.
            """,
            "", "8182"
        },
        {
            """
            program CounterByValue;
            var i: integer;
            procedure Change(i: integer);
            begin
                i := i + 5;
                write(i);
            end;
            begin
                for i := 1 to 2
                do
                    begin
                        Change(i);
                        write(i);
                    end;
            end.
            """,
            "", "6172"
        },
        {
            """
            program GlobalCounter;
            var i: integer;
            procedure SetLast();
            begin
                i := 3;
            end;
            begin
                for i := 1 to 3
                do
                    begin
                        write(i);
                        SetLast();
                    end;
                write(i);
            end.
            """,
            "", "13"
        },
        {
            """
            program CounterAboveBound;
            var i: integer;
            procedure SetCounter();
            begin
                i := 5;
            end;
            begin
                for i := 1 to 3
                do
                    begin
                        write(i);
                        if i > 3
                        then
                            break;
                        SetCounter();
                    end;
                write(i);
            end.
            """,
            "", "15"
        },
        {
            """
            program ContinueAboveBound;
            var i: integer;
            procedure SetCounter();
            begin
                i := 5;
            end;
            begin
                for i := 1 to 3
                do
                    begin
                        write(i);
                        if i > 3
                        then
                            break;
                        SetCounter();
                        continue;
                        write(0);
                    end;
                write(i);
            end.
            """,
            "", "15"
        },
    };

    public static TheoryData<string, string, string> SubprogramCases() => new()
    {
        {
            """
            program Test;
            var x, y: real;

            function Calc(a, b: real; i: integer): real;
            var local: real;
            begin
                return local + a * b / inttoreal(i);
            end;

            function DefaultReal(): real;
            begin
            end;

            begin
                writeln(x);
                writeln(y);
                x := Calc(2.0, 3.0, 4);
                writeln(x);
                writeln(DefaultReal());
            end.
            """,
            "", "0.0\n0.0\n1.5\n0.0\n"
        },
        {
            "program IntSum; var x: integer; function Add(a, b: integer): integer; begin return a + b; end; begin x := Add(2, 3); writeln(x); end.",
            "", "5\n"
        },
        {
            "program DefaultResult; var x: integer; function F(): integer; begin writeln(1); end; begin x := F(); writeln(x); end.",
            "", "1\n0\n"
        },
        {
            "program CircleSquare;var radius: integer; function Square(x: integer): integer; begin return x * x; end; begin radius := read(); writeln(3 * Square(radius)); end.",
            "5", "75\n"
        },
        {
            "program RectSquare; var width, height, square: integer; procedure RectangleSquare(); begin square := width * height; return; end; begin width := read(); height := read(); RectangleSquare(); writeln(square); end.",
            "4 5", "20\n"
        },
        {
            "program Test; function F(): integer; var temp: integer; begin temp := 5; return temp; end; begin writeln(F()); end.",
            "", "5\n"
        },
        {
            "program Test; procedure PrintValue(x: integer); begin writeln(x); end; begin PrintValue(2 + 3); end.", "",
            "5\n"
        },
        {
            "program ArgumentOrder; function Diff(a, b: integer): integer; begin return a - b; end; begin writeln(Diff(read(), read())); end.",
            "5 2", "3\n"
        },
        {
            """
            program LocalScopeTest;
            var x: integer;

            function GlobalValue(): integer;
            begin
                return x;
            end;

            procedure ShowValues(x: integer);
            var calls: integer;
            begin
                calls := calls + 1;
                x := x + calls;
                writeln(x);
                writeln(GlobalValue());
            end;

            begin
                x := 5;
                ShowValues(x);
                ShowValues(x);
                writeln(x);
            end.
            """,
            "", "6\n5\n6\n5\n5\n"
        },
    };

    public static TheoryData<string, string, string> LogicalExpressionCases() => new()
    {
        { "program Test; begin writeln(true); writeln(false); end.", "", "true\nfalse\n" },
        {
            "program Test; begin writeln(true and true); writeln(true and false); writeln(false or true); writeln(false or false); writeln(not false); end.",
            "", "true\nfalse\ntrue\nfalse\ntrue\n"
        },
        {
            "program Test; begin writeln(true = true); writeln(true = false); writeln(true <> true); writeln(true <> false); end.",
            "", "true\nfalse\nfalse\ntrue\n"
        },
        { "program Test; var b: boolean; begin writeln(b); b := true; writeln(b); end.", "", "false\ntrue\n" },
        {
            """
            program BoolFunc;
            function TrueReturn(): boolean;
              begin
                return true;
              end;
            begin
                writeln(TrueReturn());
            end.
            """,
            "", "true\n"
        },
        {
            """
            program BoolFunc;
            function DefaultBoolValueReturn(): boolean;
              begin
              end;
            begin
                writeln(DefaultBoolValueReturn());
            end.
            """,
            "", "false\n"
        },
        {
            """
            program TestBoolAndCircuit;
            var b: boolean;
            function SideEffect(): boolean;
            begin
              write(1);
              return true;
            end;
            begin
              b := false and (SideEffect());
              writeln(b);
            end.
            """,
            "", "false\n"
        },
        {
            """
            program TestBoolOrCircuit;
            var b: boolean;
            function SideEffect(): boolean;
            begin
              write(1);
              return false;
            end;
            begin
              b := true or (SideEffect());
              writeln(b);
            end.
            """,
            "", "true\n"
        },
        {
            """
            program TestIntegerAndNoCircuit;
            var i: integer;
            function SideEffect(): integer;
            begin
              writeln(2);
              return 1;
            end;
            begin
              i := 0 and (SideEffect());
              writeln(i);
            end.
            """,
            "", "2\n0\n"
        },
        {
            """
            program TestIntegerOrNoCircuit;
            var i: integer;
            function SideEffect(): integer;
            begin
              writeln(2);
              return 1;
            end;
            begin
              i := 0 or (SideEffect());
              writeln(i);
            end.
            """,
            "", "2\n1\n"
        },
    };

    public static TheoryData<string, string, string> DefaultParameterCases() => new()
    {
        {
            """
            program Pow;
            var a, b: integer;
            function Pow(base: integer; exponent: integer = 2): integer;
            var i, result: integer;
            begin
                result := 1;
                for i := 1 to exponent do result := result * base;
                return result;
            end;
            begin
                a := read();
                writeln(Pow(a));
                b := read();
                writeln(Pow(a, b));
            end.
            """,
            "3 3", "9\n27\n"
        },
        {
            """
            program Defaults;
            function F(a: integer; b: integer = 10; c: integer = 100): integer;
            begin
                return a + b + c;
            end;
            begin
                writeln(F(1));
                writeln(F(1, 2));
                writeln(F(1, 2, 3));
            end.
            """,
            "", "111\n103\n6\n"
        },
        {
            """
            program RealDefault;
            function F(x: real = 1.5): real;
            begin
                return x;
            end;
            begin
                writeln(F());
                writeln(F(2.0));
            end.
            """,
            "", "1.5\n2.0\n"
        },
        {
            """
            program BoolDefault;
            function F(b: boolean = true): boolean;
            begin
                return b;
            end;
            begin
                writeln(F());
                writeln(F(false));
            end.
            """,
            "", "true\nfalse\n"
        },
        {
            """
            program ProcDefault;
            procedure P(x: integer = 7);
            begin
                writeln(x);
            end;
            begin
                P();
                P(1);
            end.
            """,
            "", "7\n1\n"
        },
        {
            """
            program NegativeDefaults;
            procedure P(x: integer = -2; y: real = -1.5);
            begin
                writeln(x);
                writeln(y);
            end;

            begin
                P();
            end.
            """,
            "", "-2\n-1.5\n"
        },
    };

    [Theory]
    [MemberData(nameof(BasicProgramCases))]
    [MemberData(nameof(AlgorithmCases))]
    [MemberData(nameof(ConditionalCases))]
    [MemberData(nameof(LoopCases))]
    [MemberData(nameof(ForCounterCases))]
    [MemberData(nameof(SubprogramCases))]
    [MemberData(nameof(LogicalExpressionCases))]
    [MemberData(nameof(DefaultParameterCases))]
    public void Run_Program_UsesProvidedInputAndOutput(string source, string inputText, string expected)
    {
        AssertProgramOutput(source, inputText, expected);
    }

    public static TheoryData<string, string, string> SyntaxErrorCases() => new()
    {
        { "program Test; begin write(7); end. extra", "Expected Eof", "" },
        { "program Test; begin write(7);", "Expected End", "" },
        { "program Test; begin var end.", "Expected a statement, found Var", "" },
        { "program Test; begin / end.", "Expected a statement, found Slash", "" },
        {
            "program Test;\nvar x: type;\nbegin end.",
            "Expected Integer, Real or Boolean, found Identifier at line 2, column 7", ""
        },
    };

    public static TheoryData<string, string, string> NameErrorCases() => new()
    {
        {
            "program Test;\nvar x: integer;\nX: integer;\nbegin end.",
            "Name 'x' is already declared at line 3, column 0",
            ""
        },
        { "program Test;\nbegin write(1); writeln(test); end.", "Unknown variable 'test' at line 2, column 24", "" },
        { "program Test; var x: integer; begin x(); end.", "Name 'x' is not a subprogram", "" },
        {
            "program Test; function F(): integer; begin return 1; end; begin writeln(F); end.",
            "Name 'f' is not a variable", ""
        },
        {
            "program Test; function Abs(): integer; begin return 1; end; begin write(7); end.",
            "Name 'abs' is already declared", ""
        },
        {
            """
            program DuplicateFunction;

            function F(): integer;
            begin
                return 1;
            end;

            function f(): integer;
            begin
                return 2;
            end;

            begin
                write(7);
            end.
            """,
            "Name 'f' is already declared", ""
        },
        {
            "program Test; procedure P(x, X: integer); begin end; begin write(7); end.", "Name 'x' is already declared",
            ""
        },
        {
            "program Test; procedure P(x: integer); var x: integer; begin end; begin write(7); end.",
            "Name 'x' is already declared", ""
        },
        { "program Test; var abs: integer; begin end.", "Name 'abs' is already declared", "" },
        { "program Test; begin writeln(Func()); end.", "Unknown function 'func'", "" },
        { "program Test; begin Proc(); end.", "Unknown procedure 'proc'", "" },
        { "program Test; begin writeln(7); missing := 1; end.", "Unknown variable 'missing'", "" },
        { "program Test; begin writeln(7); writeln(abs); end.", "Name 'abs' is not a variable", "" },
        {
            "program Test; function F(): integer; begin return 1; end; begin writeln(7); F := 2; end.",
            "Name 'f' is not a variable", ""
        },
        {
            """
            program ForwardCall;

            function First(): integer;
            begin
                return Second();
            end;

            function Second(): integer;
            begin
                return 2;
            end;

            begin
                writeln(First());
            end.
            """,
            "Unknown function 'second'", ""
        },
        {
            """
            program BehindCall;

            function Value(): integer;
            begin
                return 10;
            end;

            procedure ShowValue();
            var value: integer;
            begin
                writeln(Value());
            end;

            begin
                ShowValue();
            end.
            """,
            "Name 'value' is not a subprogram", ""
        },
        { "program Test; procedure P(max: integer); begin end; begin end.", "Name 'max' is already declared", "" },
    };

    public static TheoryData<string, string, string> InvalidOperatorCases() => new()
    {
        { "program Test; begin write(7); writeln(1 + 2.0); end.", "Binary operation Add is not allowed", "" },
        { "program Test; begin write(7); writeln(1 / 2); end.", "Binary operation RealDivide is not allowed", "" },
        { "program Test; begin write(7); writeln(1.0 div 2.0); end.", "Binary operation Divide is not allowed", "" },
        { "program Test; begin write(7); writeln(1.0 mod 2.0); end.", "Binary operation Modulo is not allowed", "" },
        { "program Test; begin write(7); writeln(1.0 < 2); end.", "Binary operation LessThan is not allowed", "" },
        { "program Test; begin write(7); write(-(1 = 1)); end.", "Unary operation Negate is not allowed", "" },
        { "program Test; begin write(7); write((1 = 1) + (2 = 2)); end.", "Binary operation Add is not allowed", "" },
        {
            "program Test; begin write(7); write((1 = 1) * (2 = 2)); end.", "Binary operation Multiply is not allowed",
            ""
        },
        {
            "program Test; begin write(7); write((1 = 1) div (2 = 2)); end.", "Binary operation Divide is not allowed",
            ""
        },
        {
            "program Test; begin write(7); write((1 = 1) mod (2 = 2)); end.", "Binary operation Modulo is not allowed",
            ""
        },
        {
            "program Test; begin write(7); write((1 = 1) < (2 = 2)); end.", "Binary operation LessThan is not allowed",
            ""
        },
        { "program Test; begin write(7); write(1 = (2 = 2)); end.", "Binary operation Equal is not allowed", "" },
        { "program Test; begin write(7); write(1 and (2 = 2)); end.", "Binary operation And is not allowed", "" },
        { "program Test; begin write(7); writeln(true + 1); end.", "Binary operation Add is not allowed", "" },
        { "program Test; begin write(7); writeln(true * false); end.", "Binary operation Multiply is not allowed", "" },
        {
            "program Test; begin write(7); writeln(true / false); end.", "Binary operation RealDivide is not allowed",
            ""
        },
        { "program Test; begin write(7); writeln(true div false); end.", "Binary operation Divide is not allowed", "" },
        { "program Test; begin write(7); writeln(true mod false); end.", "Binary operation Modulo is not allowed", "" },
        {
            "program Test; begin write(7); writeln(true <= false); end.",
            "Binary operation LessThanOrEqual is not allowed", ""
        },
        {
            "program Test; begin write(7); writeln(true > false); end.", "Binary operation GreaterThan is not allowed",
            ""
        },
        {
            "program Test; begin write(7); writeln(true >= false); end.",
            "Binary operation GreaterThanOrEqual is not allowed", ""
        },
        { "program Test; begin write(7); writeln(true and 1); end.", "Binary operation And is not allowed", "" },
        { "program Test; begin write(7); writeln(true and 1.0); end.", "Binary operation And is not allowed", "" },
        { "program Test; begin write(7); writeln(false or 1.0); end.", "Binary operation Or is not allowed", "" },
        { "program Test; begin write(7); writeln(not 1.0); end.", "Unary operation Not is not allowed", "" },
    };

    public static TheoryData<string, string, string> InvalidAssignmentCases() => new()
    {
        {
            "program Test; var x: real; begin write(7); x := 1; end.",
            "Assignment value must have type Real, got Integer", ""
        },
        {
            "program Test; var x: integer; begin write(7); if 1 = 2 then x := 1 = 1; end.",
            "Assignment value must have type Integer", ""
        },
        { "program Test; var b: boolean; begin write(7); b := 1; end.", "Assignment value must have type Boolean", "" },
        {
            "program Test; var b: boolean; begin write(7); b := 1.0; end.", "Assignment value must have type Boolean",
            ""
        },
    };

    public static TheoryData<string, string, string> InvalidConditionCases() => new()
    {
        { "program Test; begin write(7); while 0 do write(1); end.", "While condition must have type Boolean", "" },
        { "program Test; begin write(7); if 1 then writeln(1); end.", "If condition must have type Boolean", "" },
        { "program Test; begin write(7); if 1.0 then writeln(1); end.", "If condition must have type Boolean", "" },
    };

    public static TheoryData<string, string, string> InvalidLoopCases() => new()
    {
        { "program Test; begin write(7); break; end.", "'break' is only allowed inside a loop", "" },
        {
            "program Test; begin write(7); while 1 = 2 do write(0); continue; end.",
            "'continue' is only allowed inside a loop", ""
        },
        {
            "program Test; procedure P(); begin break; end; begin write(7); while 1 = 1 do P(); end.",
            "'break' is only allowed inside a loop", ""
        },
        {
            "program Test; var i: real; begin write(7); for i := 1 to 3 do write(i); end.",
            "For counter must have type Integer, got Real", ""
        },
        { "program Test; begin write(1); for missing := 1 to 2 do write(0); end.", "Unknown variable 'missing'", "" },
        {
            "program Test; procedure P(); begin end; begin write(1); for P := 1 to 2 do write(0); end.",
            "Name 'p' is not a variable", ""
        },
        {
            "program Test; var i: integer; begin write(1); for i := 1 to 2 do i := 3; end.",
            "Cannot assign to active for loop counter 'i'", ""
        },
        {
            """
            program ReadIntoCounter;
            var i: integer;
            begin
                write(7);
                for i := 1 to 2
                do
                    I := read();
            end.
            """,
            "Cannot assign to active for loop counter 'i'", ""
        },
        {
            """
            program ModifyCounterInWhile;
            var i: integer;
            begin
                write(7);
                for i := 1 to 2
                do
                    while 1 = 2
                    do
                        i := 2;
            end.
            """,
            "Cannot assign to active for loop counter 'i'", ""
        },
        {
            """
            program ModifyOuterCounter;
            var i, j: integer;
            begin
                write(1);
                for i := 1 to 2
                do
                    for j := 1 to 2
                    do
                        i := 3;
            end.
            """,
            "Cannot assign to active for loop counter 'i'", ""
        },
        {
            """
            program ReuseActiveCounter;
            var i: integer;
            begin
                write(1);
                for i := 1 to 2
                do
                    for I := 1 to 2
                    do
                        write(0);
            end.
            """,
            "For loop counter 'i' already active", ""
        },
        {
            """
            program ModifyCounterInBranch;
            var i: integer;
            begin
                write(1);
                for i := 1 to 2
                do
                    if 1 = 2
                    then
                        i := 3;
            end.
            """,
            "Cannot assign to active for loop counter 'i'", ""
        },
        {
            "program Test; var i: integer; begin write(1); for i := missing to 2 do write(0); end.",
            "Unknown variable 'missing'", ""
        },
        {
            "program Test; var i: integer; begin write(1); for i := 1 to missing do write(0); end.",
            "Unknown variable 'missing'", ""
        },
        {
            "program Test; var i: integer; begin write(7); for i := 1 = 1 to 3 do write(i); end.",
            "For start value must have type Integer", ""
        },
        {
            "program Test; var i: integer; begin write(7); for i := 1 to 3 = 3 do write(i); end.",
            "For end value must have type Integer", ""
        },
        {
            "program Test; var i: integer; begin write(7); for i := true to false do write(i); end.",
            "For start value must have type Integer", ""
        },
        {
            "program Test; var i: integer; begin write(7); for i := 1 to true do write(i); end.",
            "For end value must have type Integer", ""
        },
        {
            "program Test; var b: boolean; begin write(7); for b := 1 to 2 do write(1); end.",
            "For counter must have type Integer, got Boolean", ""
        },
    };

    public static TheoryData<string, string, string> InvalidSubprogramCases() => new()
    {
        {
            "program Test; procedure P(x: real); begin end; begin write(7); P(1); end.",
            "Argument 1 of 'p' must have type Real, got Integer", ""
        },
        {
            "program Test; function F(): real; begin return 1; end; begin write(7); writeln(F()); end.",
            "Return value must have type Real, got Integer", ""
        },
        { "program Test;\nbegin return; end.", "Return is only allowed in subprogram at line 2, column 6", "" },
        { "program Test; procedure P(); begin return 5; end; begin end.", "Procedure return cannot have a value", "" },
        {
            "program Test; function F(): integer; begin return; end; begin end.", "Function return requires a value", ""
        },
        {
            "program Test; procedure P(); begin end; begin writeln(P()); end.",
            "Procedure 'p' cannot be used in an expression", ""
        },
        {
            "program Test; function F(): integer; begin return 1; end; begin F(); end.",
            "Function 'f' cannot be called as a statement", ""
        },
        {
            "program Test; procedure P(a: integer); begin end; begin P(1, 2); end.",
            "Procedure 'p' expects 1 argument(s), got 2", ""
        },
        {
            "program Test; function F(): integer; begin return 1 = 1; end; begin write(7); write(F()); end.",
            "Return value must have type Integer", ""
        },
        {
            "program Test; procedure P(x: integer); begin end; begin write(7); P(1 = 1); end.",
            "Argument 1 of 'p' must have type Integer", ""
        },
        {
            "program Test; function F(x: integer): integer; begin return x; end; begin write(7); write(F(1 = 1)); end.",
            "Argument 1 of 'f' must have type Integer", ""
        },
        {
            "program Test; procedure P(x: integer); begin end; begin write(7); P(true); end.",
            "Argument 1 of 'p' must have type Integer", ""
        },
        {
            "program Test; function F(x: real): real; begin return x; end; begin write(7); writeln(F(false)); end.",
            "Argument 1 of 'f' must have type Real", ""
        },
        {
            "program Test; function F(): boolean; begin return 1; end; begin write(7); writeln(F()); end.",
            "Return value must have type Boolean", ""
        },
    };

    public static TheoryData<string, string, string> InvalidBuiltinCallCases() => new()
    {
        { "program Test; begin write(7); writeln(trunc(1)); end.", "Argument 1 of 'trunc' must have type Real", "" },
        { "program Test; begin write(7); writeln(round(1)); end.", "Argument 1 of 'round' must have type Real", "" },
        {
            "program Test; begin write(7); writeln(inttoreal(1.0)); end.",
            "Argument 1 of 'inttoreal' must have type Integer", ""
        },
        {
            "program Test; begin write(7); writeln(min(1.0, 2)); end.",
            "Argument 2 of 'min' must have type Real, got Integer", ""
        },
        { "program Test; begin writeln(abs(1, 2)); end.", "Function 'abs' expects 1 argument(s), got 2", "" },
        {
            "program Test; begin write(7); writeln(min()); end.",
            "Function 'min' expects at least 2 argument(s), got 0", ""
        },
        {
            "program Test; begin write(7); writeln(max()); end.",
            "Function 'max' expects at least 2 argument(s), got 0", ""
        },
        { "program Test; begin writeln(min(1)); end.", "Function 'min' expects at least 2 argument(s), got 1", "" },
        {
            "program Test; begin write(7); write(abs(1 = 1)); end.",
            "Argument 1 of 'abs' must have type Integer or Real, got Boolean", ""
        },
        {
            "program Test; begin write(7); write(-abs(1 = 1)); end.",
            "Argument 1 of 'abs' must have type Integer or Real, got Boolean", ""
        },
        {
            "program Test; begin write(7); write(min(1 = 1, 2 = 2)); end.",
            "Argument 1 of 'min' must have type Integer or Real, got Boolean", ""
        },
        {
            "program Test; begin write(7); write(max(1, 2 = 2)); end.", "Argument 2 of 'max' must have type Integer", ""
        },
        { "program Test; begin write(7); writeln(trunc(true)); end.", "Argument 1 of 'trunc' must have type Real", "" },
        {
            "program Test; begin write(7); writeln(round(false)); end.", "Argument 1 of 'round' must have type Real", ""
        },
        {
            "program Test; begin write(7); writeln(inttoreal(true)); end.",
            "Argument 1 of 'inttoreal' must have type Integer", ""
        },
    };

    public static TheoryData<string, string, string> InvalidDefaultParameterCases() => new()
    {
        {
            "program Test; function F(a: integer = 1; b: integer): integer; begin return a + b; end; begin write(7); writeln(F(1, 2)); end.",
            "Parameter with default value must be followed by parameters with default values", ""
        },
        {
            "program Test; function F(a, b: integer = 1): integer; begin return a + b; end; begin write(7); writeln(F(1)); end.",
            "Default value is only allowed for a single parameter", ""
        },
        {
            "program Test; function F(x: real = 1): real; begin return x; end; begin write(7); writeln(F()); end.",
            "Default value must have type Real, got Integer", ""
        },
        {
            "program Test; function F(x: integer = true): integer; begin return x; end; begin write(7); writeln(F()); end.",
            "Default value must have type Integer, got Boolean", ""
        },
        {
            "program Test; function F(a: integer; b: integer = 1): integer; begin return a + b; end; begin write(7); writeln(F()); end.",
            "Function 'f' expects 1 to 2 argument(s), got 0", ""
        },
        {
            "program Test; var x: integer; function F(a: integer = x): integer; begin return a; end; begin end.",
            "Expected a literal as default value, found Identifier", ""
        },
        {
            "program Test; procedure P(a: integer; b: integer = 1); begin end; begin write(7); P(1, 2, 3); end.",
            "Procedure 'p' expects 1 to 2 argument(s), got 3", ""
        },
        {
            "program Test; procedure P(b: boolean = -true); begin end; begin write(7); end.",
            "Default value cannot be negative for boolean type", ""
        },
    };

    public static TheoryData<string, string, string> NumericLiteralErrorCases() => new()
    {
        {
            "program Test; begin write(7); writeln(400000000000000000000000000000000000000.0); end.",
            "Real is out of range", ""
        },
        { "program Test; begin write(7); write(2147483648); end.", "Integer is out of range", "" },
        { "program Test; begin write(7); write(-2147483648); end.", "Integer is out of range", "" },
    };

    public static TheoryData<string, string, string> RuntimeErrorCases() => new()
    {
        {
            "program Test; begin write(7); writeln(300000000000000000000000000000000000000.0 * 2.0); end.",
            "Real result is out of range", "7"
        },
        {
            "program Test; begin write(7); writeln(trunc(2147483647.9)); end.", "Trunc result out of integer range", "7"
        },
        {
            "program Test; begin write(7); writeln(trunc(-2147483904.0)); end.", "Trunc result out of integer range",
            "7"
        },
        {
            "program Test; begin write(7); writeln(round(2147483648.0)); end.", "Round result out of integer range", "7"
        },
        {
            "program Test; begin write(7); writeln(round(-2147483904.0)); end.", "Round result out of integer range",
            "7"
        },
        { "program Test; begin write(7); writeln(1.0 / -0.0); end.", "Division by zero", "7" },
        {
            "program Test; begin write(7); writeln(trunc(3000000000.0)); end.", "Trunc result out of integer range", "7"
        },
        { "program Test; begin write(7); write(1 mod 0); end.", "Mod by zero", "7" },
        { "program Test; begin writeln(1); writeln(1 div 0); end.", "Division by zero", "1\n" },
    };

    [Theory]
    [MemberData(nameof(SyntaxErrorCases))]
    [MemberData(nameof(NameErrorCases))]
    [MemberData(nameof(InvalidOperatorCases))]
    [MemberData(nameof(InvalidAssignmentCases))]
    [MemberData(nameof(InvalidConditionCases))]
    [MemberData(nameof(InvalidLoopCases))]
    [MemberData(nameof(InvalidSubprogramCases))]
    [MemberData(nameof(InvalidBuiltinCallCases))]
    [MemberData(nameof(InvalidDefaultParameterCases))]
    [MemberData(nameof(NumericLiteralErrorCases))]
    [MemberData(nameof(RuntimeErrorCases))]
    public void Run_InvalidProgram_ReportsErrorAndStops(string source, string expectedError, string expectedOutput)
    {
        AssertProgramError(source, TextReader.Null, expectedError, expectedOutput);
    }

    public static TheoryData<string> RealInputWithoutDecimalPointCases() =>
    [
        "program Test; begin write(1); write(readreal()); write(2); end.",
        "program Test; begin write(1); write(readlnreal()); write(2); end.",
    ];

    [Theory]
    [MemberData(nameof(RealInputWithoutDecimalPointCases))]
    public void Run_RealInputWithoutDecimalPoint_ReportsEndOfInput(string source)
    {
        using StringReader input = new("123");
        AssertProgramError(source, input, "Invalid real input: expected '.', got end of input", "1");
    }

    private static void AssertProgramError(string source, TextReader input, string expectedError, string expectedOutput)
    {
        using StringWriter output = new();
        using StringWriter errors = new();

        int exitCode = Interpreter.Run(source, input, output, errors);

        Assert.Equal(1, exitCode);
        Assert.Equal(expectedOutput, output.ToString());
        Assert.Contains(expectedError, errors.ToString());
    }

    private static void AssertProgramOutput(string source, string inputText, string expected)
    {
        using StringReader input = new(inputText);
        using StringWriter output = new();
        using StringWriter errors = new();

        int exitCode = Interpreter.Run(source, input, output, errors);

        Assert.Equal(0, exitCode);
        Assert.Equal(expected, output.ToString());
        Assert.Empty(errors.ToString());
    }

    private static void AssertExpressionOutput(string expression, string expected)
    {
        string source = "program Test;" +
                        $" begin writeln({expression});" +
                        " end.";
        using StringWriter output = new();
        using StringWriter errors = new();

        int exitCode = Interpreter.Run(source, TextReader.Null, output, errors);

        Assert.Equal(0, exitCode);
        Assert.Equal(expected + "\n", output.ToString());
        Assert.Empty(errors.ToString());
    }
}