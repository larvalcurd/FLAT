using VM.Values;

namespace VM.Tests;

using static VM.OpCodes;

public class VmTests
{
    [Fact]
    public void Run_PushWithoutHalt_LeavesValuesOnStack()
    {
        Assert.Equal([new Value(2), new Value(1)], RunStack(
            "",
            new Instruction(Push, 1),
            new Instruction(Push, 2)));
    }

    [Fact]
    public void Run_HaltBeforeWriteln_PrintsNothing()
    {
        string output = Run(
            "",
            new Instruction(Push, 42),
            new Instruction(Halt),
            new Instruction(Writeln));
        Assert.Equal("", output);
    }

    [Fact]
    public void Run_HaltOnEmptyStack_LeavesStackEmpty()
    {
        Assert.Equal([], RunStack(
            "",
            new Instruction(Halt)));
    }

    [Fact]
    public void Run_PushWithoutOperand_Throws()
        => AssertVmThrows(
            "",
            new Instruction(Push),
            new Instruction(Halt));

    [Fact]
    public void Run_AddOnEmptyStack_Throws()
        => AssertVmThrows(
            "",
            new Instruction(Add),
            new Instruction(Halt));

    public static TheoryData<OpCodes, Value, Value, int> BinaryIntegerOpCases() => new()
    {
        { OpCodes.Add, new Value(2), new Value(3), 5 },
        { OpCodes.Sub, new Value(10), new Value(3), 7 },
        { OpCodes.Mul, new Value(6), new Value(7), 42 },
        { OpCodes.Div, new Value(20), new Value(5), 4 },
        { OpCodes.Div, new Value(-7), new Value(2), -3 },
        { OpCodes.Div, new Value(7), new Value(-2), -3 },
        { OpCodes.Mod, new Value(10), new Value(3), 1 },
        { OpCodes.Mod, new Value(-7), new Value(2), -1 },
        { OpCodes.Mod, new Value(7), new Value(-2), 1 },
    };

    [Theory]
    [MemberData(nameof(BinaryIntegerOpCases))]
    public void Run_IntegerArithmeticOperation_PushesIntegerResult(OpCodes op, Value a, Value b, int expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, Value, Value, float> BinaryRealOpCases() => new()
    {
        { Add, new Value(2.5F), new Value(3.7F), 6.2F },
        { Sub, new Value(10.1F), new Value(3F), 7.1000004F },
        { Mul, new Value(6F), new Value(7F), 42F },
        { Div, new Value(50F), new Value(4F), 12.5F },
        { Div, new Value(-7F), new Value(2F), -3.5F },
        { Div, new Value(7F), new Value(-2F), -3.5F },
    };

    [Theory]
    [MemberData(nameof(BinaryRealOpCases))]
    public void Run_RealArithmeticOperation_PushesRealResult(OpCodes op, Value a, Value b, float expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, int, int, int> BinaryOpWrapAroundCases() => new()
    {
        { Add, int.MaxValue, 1, int.MinValue },
        { Sub, int.MinValue, 1, int.MaxValue },
        { Mul, int.MaxValue, 2, -2 },
    };

    [Theory]
    [MemberData(nameof(BinaryOpWrapAroundCases))]
    public void Run_ArithmeticOperation_WrapsAround(OpCodes op, int a, int b, int expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<int, int> NegFlipSignIntegerCases() => new() { { -5, 5 }, { 5, -5 }, };

    [Theory]
    [MemberData(nameof(NegFlipSignIntegerCases))]
    public void Run_NegInstructionOnInteger_ChangesSign(int a, int expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Neg));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<float, float> NegFlipSignCases() => new() { { 5.0F, -5.0F }, { -5.0F, 5.0F }, };

    [Theory]
    [MemberData(nameof(NegFlipSignCases))]
    public void Run_NegInstruction_ChangesSign(float a, float expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Neg));
        Assert.Equal([new Value(expected)], stack);
    }

    [Fact]
    public void Run_NegInstruction_WrapsAround()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, int.MinValue),
            new Instruction(Neg));
        Assert.Equal([new Value(int.MinValue)], stack);
    }

    public static TheoryData<Value, Value> DivByZeroCases() => new()
    {
        { new Value(10), new Value(0) },
        { new Value(10F), new Value(0F) },
    };

    [Theory]
    [MemberData(nameof(DivByZeroCases))]
    public void Run_DivisionByZero_Throws(Value a, Value zero)
        => AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(Push, zero),
            new Instruction(Div));

    [Fact]
    public void Run_ModuloByZero_Throws()
        => AssertVmThrows(
            "",
            new(Push, 10),
            new Instruction(Push, 0),
            new Instruction(Mod));

    [Fact]
    public void Run_DivisionByMinusOne_ThrowsOverflowException()
    {
        Assert.Throws<OverflowException>(() =>
            RunStack(
                "",
                new Instruction(Push, int.MinValue),
                new Instruction(Push, -1),
                new Instruction(OpCodes.Div)));
    }

    [Fact]
    public void Run_ModuloByMinusOne_ThrowsOverflowException()
    {
        Assert.Throws<OverflowException>(() =>
            RunStack(
                "",
                new Instruction(Push, int.MinValue),
                new Instruction(Push, -1),
                new Instruction(OpCodes.Mod)));
    }

    [Fact]
    public void Run_ArithmeticExpression_LeavesResultOnStack()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, 10),
            new Instruction(Push, 5),
            new Instruction(Add),
            new Instruction(Push, 2),
            new Instruction(Mul),
            new Instruction(Push, 10),
            new Instruction(Push, 5),
            new Instruction(Div),
            new Instruction(Sub));
        Assert.Equal([new Value(28)], stack);
    }

    public static TheoryData<OpCodes, Value, Value, bool> ComparisonCases() => new()
    {
        { Eq, new Value(5), new Value(5), true },
        { Eq, new Value(5), new Value(6), false },
        { Ne, new Value(5), new Value(6), true },
        { Ne, new Value(5), new Value(5), false },
        { Lt, new Value(3), new Value(5), true },
        { Lt, new Value(5), new Value(5), false },
        { Le, new Value(5), new Value(5), true },
        { Le, new Value(6), new Value(5), false },
        { Gt, new Value(6), new Value(5), true },
        { Gt, new Value(5), new Value(5), false },
        { Ge, new Value(5), new Value(5), true },
        { Ge, new Value(3), new Value(5), false },
        { Le, new Value(10 - 3), new Value(5), false },
        { Eq, new Value(5.1F), new Value(5.1F), true },
        { Eq, new Value(5.2F), new Value(5.1F), false },
        { Ne, new Value(5.1F), new Value(5.2F), true },
        { Ne, new Value(5.1F), new Value(5.1F), false },
        { Lt, new Value(5.1F), new Value(5.1F), false },
        { Lt, new Value(5F), new Value(5F), false },
        { Le, new Value(5F), new Value(5F), true },
        { Le, new Value(6F), new Value(5F), false },
        { Gt, new Value(6F), new Value(5F), true },
        { Gt, new Value(5F), new Value(5F), false },
        { Ge, new Value(5F), new Value(5F), true },
        { Ge, new Value(3F), new Value(5F), false },
        { Le, new Value(10F - 3F), new Value(5F), false },
    };

    [Theory]
    [MemberData(nameof(ComparisonCases))]
    public void Run_Comparison_PushesBoolean(OpCodes op, Value a, Value b, bool expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, int, int, int> BinaryBitOpsCases() => new()
    {
        { And, 5, 3, 1 },
        { And, 6, 3, 2 },
        { And, 1, 0, 0 },
        { Or, 5, 2, 7 },
        { Or, 8, 1, 9 },
        { Or, 0, 0, 0 },
    };

    [Theory]
    [MemberData(nameof(BinaryBitOpsCases))]
    public void Run_BitwiseOperation_PushesResult(OpCodes op, int a, int b, int expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, bool, bool, bool> LogicalOpsCases() => new()
    {
        { And, true, true, true },
        { And, true, false, false },
        { And, false, true, false },
        { And, false, false, false },
        { Or, true, true, true },
        { Or, true, false, true },
        { Or, false, true, true },
        { Or, false, false, false },
    };

    [Theory]
    [MemberData(nameof(LogicalOpsCases))]
    public void Run_LogicalOperation_PushesResult(OpCodes op, bool a, bool b, bool expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<int, int> BinaryOpNotCases() => new() { { 0, -1 }, { 1, -2 }, { 5, -6 } };

    [Theory]
    [MemberData(nameof(BinaryOpNotCases))]
    public void Run_NotInstruction_InvertsBits(int a, int expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Not));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<bool, bool> LogicalOpNotCases() => new() { { true, false }, { false, true } };

    [Theory]
    [MemberData(nameof(LogicalOpNotCases))]
    public void Run_NotInstruction_InvertsValue(bool a, bool expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Not));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, int, int, int, int> MinMaxBinaryCases() => new()
    {
        { Min, 2, 1, 1, 2 },
        { Min, -2, -1, -2, 2 },
        { Min, -1, 1, -1, 2 },
        { Max, 2, 1, 2, 2 },
        { Max, -2, -1, -1, 2 },
        { Max, -1, 1, 1, 2 },
    };

    [Theory]
    [MemberData(nameof(MinMaxBinaryCases))]
    public void Run_MinOrMaxBinary_PushesSelectedValue(OpCodes op, int a, int b, int expected, int count)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op, count));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, int, int, int, int, int, int> MinMaxArbitraryCases() => new()
    {
        { Min, 2, 4, 8, 16, 4, 2 },
        { Min, -2, -4, -8, -16, 4, -16 },
        { Min, -2, 4, -8, 16, 4, -8 },
        { Max, 2, 4, 8, 16, 4, 16 },
        { Max, -2, -4, -8, -16, 4, -2 },
        { Max, 2, -4, 8, -16, 4, 8 },
    };

    [Theory]
    [MemberData(nameof(MinMaxArbitraryCases))]
    public void Run_MinOrMaxArbitrary_PushesSelectedValue(OpCodes op, int a, int b, int c, int d, int count, int expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(Push, c),
            new Instruction(Push, d),
            new Instruction(op, count));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, float, float, float, int> MinMaxRealCases() => new()
    {
        { Min, 2.2F, 1.2F, 1.2F, 2 },
        { Min, -2.2F, -1.2F, -2.2F, 2 },
        { Min, -1.2F, 1.2F, -1.2F, 2 },
        { Max, 2.2F, 1.2F, 2.2F, 2 },
        { Max, -2.2F, -1.2F, -1.2F, 2 },
        { Max, -1.2F, 1.2F, 1.2F, 2 },
    };

    [Theory]
    [MemberData(nameof(MinMaxRealCases))]
    public void Run_MinOrMaxRealBinary_PushesSelectedValue(OpCodes op, float a, float b, float expected, int count)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op, count));
        Assert.Equal([new Value(expected)], stack);
    }

    public static TheoryData<OpCodes, int, int> MinMaxWithLessThanTwoArgsCases() => new()
    {
        { Min, 2, 1 }, { Max, 2, 1 },
    };

    [Theory]
    [MemberData(nameof(MinMaxWithLessThanTwoArgsCases))]
    public void Run_MinOrMaxLessThanTwoArgs_Throws(OpCodes op, int a, int count)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(op, count));
    }

    public static TheoryData<OpCodes, int, int> MinMaxInvalidCountOfArgsCases() => new()
    {
        { Min, 2, 2 }, { Max, 2, 2 },
    };

    [Theory]
    [MemberData(nameof(MinMaxInvalidCountOfArgsCases))]
    public void Run_MinMaxInvalidCountOfArgs_Throws(OpCodes op, int a, int count)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(op, count));
    }

    public static TheoryData<OpCodes, Value, Value, int> MinMaxInvalidTypeOfArgsCases() => new()
    {
        { Min, new Value(true), new Value(false), 2 },
        { Max, new Value(true), new Value(false), 2 },
    };

    [Theory]
    [MemberData(nameof(MinMaxInvalidTypeOfArgsCases))]
    public void Run_MinMaxInvalidTypeOfArgs_Throws(OpCodes op, Value a, Value b, int count)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op, count));
    }

    public static TheoryData<Value, Value> AbsCases() => new()
    {
        { new Value(1), new Value(1) },
        { new Value(-1), new Value(1) },
        { new Value(0), new Value(0) },
        { new Value(1.1F), new Value(1.1F) },
        { new Value(-1.1F), new Value(1.1F) },
        { new Value(0.0F), new Value(0.0F) },
    };

    [Theory]
    [MemberData(nameof(AbsCases))]
    public void Run_AbsInstruction_PushesAbsoluteValue(Value a, Value expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Abs));
        Assert.Equal([expected], stack);
    }

    [Fact]
    public void Run_AbsOnBool_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction(Push, true),
            new Instruction(Abs)
            );
    }

    [Fact]
    public void Run_AbsOfMinInteger_ThrowsOverflowException()
    {
        Assert.Throws<OverflowException>(() =>
            RunStack("", new Instruction(Push, int.MinValue), new Instruction(Abs)));
    }

    [Fact]
    public void Run_UnknownOpcode_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction((OpCodes)999),
            new Instruction(Halt));
    }

    [Fact]
    public void Run_WriteInstruction_PrintsWithoutNewLine()
    {
        Assert.Equal("12", Run(
            "",
            new Instruction(Push, 1),
            new Instruction(Write),
            new Instruction(Push, 2),
            new Instruction(Write)));
    }

    [Fact]
    public void Run_WritelnInstruction_PrintsWithNewLine()
    {
        Assert.Equal("1\n", Run(
            "",
            new Instruction(Push, 1),
            new Instruction(Writeln)));
    }

    [Fact]
    public void Run_WritelnNegativeNumber_PrintsSignAndValue()
    {
        Assert.Equal("-1\n", Run(
            "",
            new Instruction(Push, -1),
            new Instruction(Writeln)));
    }

    [Fact]
    public void Run_TwoWritelnInstructions_PrintSeparateLines()
    {
        Assert.Equal("1\n2\n", Run(
            "",
            new Instruction(Push, 1),
            new Instruction(Writeln),
            new Instruction(Push, 2),
            new Instruction(Writeln)));
    }

    [Fact]
    public void Run_WriteOnEmptyStack_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction(Write));
    }

    public static TheoryData<int, string> ReadBorderCases() => new()
    {
        { 42, "42" }, { int.MinValue, "-2147483648" }, { 1, "\n\t 1" }, { int.MaxValue, "2147483647" },
    };

    [Theory]
    [MemberData(nameof(ReadBorderCases))]
    public void Run_ReadInteger_PushesValue(int exp, string act)
    {
        Assert.Equal([new Value(exp)], RunStack(
            act,
            new Instruction(Read),
            new Instruction(Halt)));
    }

    [Fact]
    public void Run_ReadSignedIntegers_SkipsWhitespace()
    {
        IReadOnlyList<Value> stack = RunStack(
            "  -7  3  ",
            new Instruction(Read),
            new Instruction(Read),
            new Instruction(Halt));
        Assert.Equal([new Value(3), new Value(-7)], stack);
    }

    [Fact]
    public void Run_ReadlnInstruction_SkipsRestOfLine()
    {
        IReadOnlyList<Value> stack = RunStack(
            "10 99\n20\n",
            new Instruction(Readln),
            new Instruction(Readln),
            new Instruction(Halt));
        Assert.Equal([new Value(20), new Value(10)], stack);
    }

    [Fact]
    public void Run_ReadAfterReadln_ReadsNextLine()
    {
        IReadOnlyList<Value> stack = RunStack(
            "10 30\r\n20\r\n",
            new Instruction(Readln),
            new Instruction(Read),
            new Instruction(Halt));
        Assert.Equal([new Value(20), new Value(10)], stack);
    }

    [Fact]
    public void Run_ReadlnAfterRead_ReadsCurrentLine()
    {
        IReadOnlyList<Value> stack = RunStack(
            "10 30\r\n20\r\n",
            new Instruction(Read),
            new Instruction(Readln),
            new Instruction(Halt));
        Assert.Equal([new Value(30), new Value(10)], stack);
    }

    [Fact]
    public void Run_ReadlnAtEofAfterNumber_PushesValue()
    {
        IReadOnlyList<Value> stack = RunStack(
            "10",
            new Instruction(Readln),
            new Instruction(Halt));
        Assert.Equal([new Value(10)], stack);
    }

    [Fact]
    public void Run_ReadAfterEof_Throws()
    {
        AssertVmThrows(
            "10",
            new Instruction(Read),
            new Instruction(Read));
    }

    public static TheoryData<string> ReadInvalidInputCases() =>
    [
        " ",
        "abc",
        "12ab",
        "--5",
        "- 5",
        "-",
        "2147483648",
        "-2147483649"
    ];

    [Theory]
    [MemberData(nameof(ReadInvalidInputCases))]
    public void Run_ReadInvalidInput_Throws(string input)
    {
        AssertVmThrows(
            input,
            new Instruction(Read),
            new Instruction(Halt));
    }

    [Fact]
    public void Run_ReadThenWriteln_PrintsInputValue()
    {
        string output = Run(
            "7",
            prog:
            [
                new Instruction(Read),
                new Instruction(Writeln),
                new Instruction(Halt)
            ]);
        Assert.Equal("7\n", output);
    }

    [Fact]
    public void Run_ExpressionWithInput_PrintsResult()
    {
        string output = Run("1 2 5 15", [
            new Instruction(Read),
            new Instruction(Read),
            new Instruction(Add),
            new Instruction(Read),
            new Instruction(Mul),
            new Instruction(Read),
            new Instruction(Div),
            new Instruction(Writeln)
        ]);
        Assert.Equal("1\n", output);
    }

    [Fact]
    public void Run_HaltAfterOutput_StopsFurtherExecution()
    {
        string output = Run("1 2 5", [
            new Instruction(Read),
            new Instruction(Read),
            new Instruction(Add),
            new Instruction(Writeln),
            new Instruction(Halt),
            new Instruction(Read),
            new Instruction(Add),
            new Instruction(Writeln)
        ]);
        Assert.Equal("3\n", output);
    }

    [Fact]
    public void Run_DefineOneVarTwice_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Push, 0),
            new Instruction(OpCodes.DefineVar, "x")
        );
    }

    [Fact]
    public void Run_StoreVarFromStack_LeavesEmptyStack()
    {
        IReadOnlyList<Value> stack = RunStack(
            "123",
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Read),
            new Instruction(StoreVar, "x")
        );
        Assert.Equal([], stack);
    }

    [Fact]
    public void Run_SetValueInNotDefinedVar_Throws()
    {
        AssertVmThrows(
            "123",
            new Instruction(Read),
            new Instruction(StoreVar, "x")
        );
    }

    [Fact]
    public void Run_LoadVariableFromTable_VariableValueInStack()
    {
        IReadOnlyList<Value> stack = RunStack(
            "123",
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Read),
            new Instruction(StoreVar, "x"),
            new Instruction(LoadVar, "x"));
        Assert.Equal([new Value(123)], stack);
    }

    [Fact]
    public void Run_LoadValueFromNotDefinedVar_Throws()
    {
        AssertVmThrows(
            "123",
            new Instruction(Read),
            new Instruction(LoadVar, "x")
        );
    }

    [Fact]
    public void Run_GetValueFromAncestor_AncestorVarValueInStack()
    {
        IReadOnlyList<Value> stack = RunStack(
            "123",
            new Instruction(PushVars, 0),
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(PushVars, 1),
            new Instruction(Read),
            new Instruction(StoreVar, "x"),
            new Instruction(LoadVar, "x")
        );
        Assert.Equal([new Value(123)], stack);
    }

    [Fact]
    public void Run_GetValueFromNotDefinedAncestorVarTable_Throws()
    {
        AssertVmThrows(
            "123",
            new Instruction(PushVars, 0),
            new Instruction(PushVars, 1),
            new Instruction(Read),
            new Instruction(StoreVar, "x")
        );
    }

    public static TheoryData<int> InvalidDepthCases() =>
    [
        -1,
        2,
    ];

    [Theory]
    [MemberData(nameof(InvalidDepthCases))]
    public void Run_PushVarsWithInvalidDepth_Throws(int depth)
    {
        AssertVmThrows(
            "",
            new Instruction(PushVars, depth)
        );
    }

    [Fact]
    public void Run_PopVarsWithNoParents_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction(PopVars)
        );
    }

    [Fact]
    public void Run_UseSameNamedVarsInDifferentTables_StackContainsBothValues()
    {
        IReadOnlyList<Value> stack = RunStack(
            "5 10",
            new Instruction(PushVars, 0),
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Read),
            new Instruction(StoreVar, "x"),
            new Instruction(PushVars, 1),
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Read),
            new Instruction(StoreVar, "x"),
            new Instruction(LoadVar, "x"),
            new Instruction(Push, 4),
            new Instruction(Add, 4),
            new Instruction(PopVars),
            new Instruction(LoadVar, "x")
        );
        Assert.Equal([new Value(5), new Value(14)], stack);
    }

    [Fact]
    public void Run_ReturnWithEmptyReturnStack_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction(Return)
        );
    }

    [Fact]
    public void Run_CallSumFuncWithTwoParams_PushesResult()
    {
        IReadOnlyList<Value> stack = RunStack(
            "5 5",
            new Instruction(Read),
            new Instruction(Read),
            new Instruction(Call, 4),
            new Instruction(Halt),
            new Instruction(PushVars, 1),
            new Instruction(Add),
            new Instruction(PopVars),
            new Instruction(Return)
        );
        Assert.Equal([new Value(10)], stack);
    }

    [Fact]
    public void Run_ModifyGlobalVarInsideFunction_ChangedAfterReturn()
    {
        IReadOnlyList<Value> stack = RunStack(
            "5",
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Read),
            new Instruction(StoreVar, "x"),
            new Instruction(Call, 7),
            new Instruction(LoadVar, "x"),
            new Instruction(Halt),
            new Instruction(PushVars, 1),
            new Instruction(Push, 2),
            new Instruction(StoreVar, "x"),
            new Instruction(PopVars),
            new Instruction(Return)
        );
        Assert.Equal([new Value(2)], stack);
    }

    [Fact]
    public void Run_ChangeDescendantVariable_Throws()
    {
        AssertVmThrows(
            "",
            new Instruction(Call, 2),
            new Instruction(LoadVar, "x"),
            new Instruction(PushVars, 1),
            new Instruction(DefineVar, "x"),
            new Instruction(Push, 2),
            new Instruction(StoreVar, "x"),
            new Instruction(PopVars),
            new Instruction(Return)
        );
    }

    [Fact]
    public void Run_CallInFuncAnotherOne_CompletesSuccessfully()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Call, 2),
            new Instruction(Halt),
            new Instruction(PushVars, 1),
            new Instruction(Push, 0),
            new Instruction(DefineVar, "x"),
            new Instruction(Push, 1),
            new Instruction(Push, 3),
            new Instruction(Mul),
            new Instruction(StoreVar, "x"),
            new Instruction(Call, 12),
            new Instruction(PopVars),
            new Instruction(Return),
            new Instruction(PushVars, 2),
            new Instruction(Push, 2),
            new Instruction(LoadVar, "x"),
            new Instruction(Push, 0),
            new Instruction(DefineVar, "y"),
            new Instruction(Add),
            new Instruction(StoreVar, "y"),
            new Instruction(LoadVar, "y"),
            new Instruction(PopVars),
            new Instruction(Return)
        );
        Assert.Equal([new Value(5)], stack);
    }

    public static TheoryData<OpCodes, Value> UnaryOpsWithNotSupportedTypeCases() => new()
    {
        { Neg, new Value(true) },
        { Not, new Value(1.0F) },
    };

    [Theory]
    [MemberData(nameof(UnaryOpsWithNotSupportedTypeCases))]
    public void Run_UnaryOperationsWithNotSupportedType_Throws(OpCodes op, Value a)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(op)
        );
    }

    public static TheoryData<OpCodes, Value, Value> OpsWithDifferentTypesCases() => new()
    {
        { Add,  new Value(1), new Value(1.0F) },
        { Add, new Value(1.0F), new Value(true) },
        { Add, new Value(1), new Value(true) },
    };

    [Theory]
    [MemberData(nameof(OpsWithDifferentTypesCases))]
    public void Run_OperationWithDifferentTypes_Throws(OpCodes op, Value a, Value b)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op)
        );
    }

    public static TheoryData<OpCodes, Value, Value> BinaryOpsWithNotSupportedTypesCases() => new()
    {
        { Add, new Value(true), new Value(true) },
        { Sub, new Value(true), new Value(true) },
        { Mul, new Value(true), new Value(true) },
        { Div, new Value(true), new Value(true) },
        { Mod, new Value(true), new Value(true) },
        { Mod, new Value(1.0F), new Value(1.0F) },
        { And, new Value(1.0F), new Value(1.0F) },
        { Or, new Value(1.0F), new Value(1.0F) },
    };

    [Theory]
    [MemberData(nameof(BinaryOpsWithNotSupportedTypesCases))]
    public void Run_BinaryOperationsWithNotSupportedTypes_Throws(OpCodes op, Value a, Value b)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(Push, b),
            new Instruction(op)
        );
    }

    [Fact]
    public void Run_JumpToAnotherInstruction_PushesRequiredResult()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, 5),
            new Instruction(Jump, 4),
            new Instruction(Push, 3),
            new Instruction(Halt),
            new Instruction(Push, 2),
            new Instruction(Add)
        );
        Assert.Equal([new Value(7)], stack);
    }

    [Fact]
    public void Run_ConditionJumpIfTrue_ConditionIsFalse_PushesRequiredResult()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, 5),
            new Instruction(Push, false),
            new Instruction(JumpIfTrue, 5),
            new Instruction(Push, 3),
            new Instruction(Halt),
            new Instruction(Push, 2),
            new Instruction(Add)
        );
        Assert.Equal([new Value(3), new Value(5)], stack);
    }

    [Fact]
    public void Run_ConditionJumpIfTrue_ConditionIsTrue_PushesRequiredResult()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, 5),
            new Instruction(Push, true),
            new Instruction(JumpIfTrue, 5),
            new Instruction(Push, 3),
            new Instruction(Halt),
            new Instruction(Push, 2),
            new Instruction(Add)
        );
        Assert.Equal([new Value(7)], stack);
    }

    [Fact]
    public void Run_ConditionJumpIfFalse_ConditionIsFalse_PushesRequiredResult()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, 5),
            new Instruction(Push, false),
            new Instruction(JumpIfFalse, 5),
            new Instruction(Push, 3),
            new Instruction(Halt),
            new Instruction(Push, 2),
            new Instruction(Add)
        );
        Assert.Equal([new Value(7)], stack);
    }

    [Fact]
    public void Run_ConditionJumpIfFalse_ConditionIsTrue_PushesRequiredResult()
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, 5),
            new Instruction(Push, true),
            new Instruction(JumpIfFalse, 5),
            new Instruction(Push, 3),
            new Instruction(Halt),
            new Instruction(Push, 2),
            new Instruction(Add)
        );
        Assert.Equal([new Value(3), new Value(5)], stack);
    }

    public static TheoryData<Value, Value> TruncValidCases() => new()
    {
        { new Value(-1.999F), new Value(-1) },
        { new Value(-1.50F), new Value(-1) },
        { new Value(-1.25F), new Value(-1) },
        { new Value(-1.01F), new Value(-1) },
        { new Value(0.0F), new Value(0) },
        { new Value(1.01F), new Value(1) },
        { new Value(1.25F), new Value(1) },
        { new Value(1.50F), new Value(1) },
        { new Value(1.999F), new Value(1) },
    };

    [Theory]
    [MemberData(nameof(TruncValidCases))]
    public void Run_TruncWithRealValue_PushIntegerResult(Value a, Value expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Trunc)
        );
        Assert.Equal([expected], stack);
    }

    public static TheoryData<Value> TruncInvalidTypeCases() =>
    [
        new(-1),
        new(true)
    ];

    [Theory]
    [MemberData(nameof(TruncInvalidTypeCases))]
    public void Run_TruncWithInvalidType_Throws(Value a)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(Trunc)
        );
    }

    public static TheoryData<Value, Value> RoundValidCases() => new()
    {
        { new Value(-1.75F), new Value(-2) },
        { new Value(-1.50F), new Value(-2) },
        { new Value(-1.25F), new Value(-1) },
        { new Value(0.0F), new Value(0) },
        { new Value(1.25F), new Value(1) },
        { new Value(1.50F), new Value(2) },
        { new Value(1.75F), new Value(2) },
    };

    [Theory]
    [MemberData(nameof(RoundValidCases))]
    public void Run_RoundRealValue_PushIntegerResult(Value a, Value expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(Round)
        );
        Assert.Equal([expected], stack);
    }

    public static TheoryData<Value> RoundInvalidTypeCases() =>
    [
        new Value(-1),
        new Value(true)
    ];

    [Theory]
    [MemberData(nameof(RoundInvalidTypeCases))]
    public void Run_RoundWithInvalidType_Throws(Value a)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(Round)
        );
    }

    public static TheoryData<Value, Value> CastIntToRealCases() => new()
    {
        { new Value(-3), new Value(-3.0F) },
        { new Value(-1), new Value(-1.0F) },
        { new Value(0), new Value(0.0F) },
        { new Value(1), new Value(1.0F) },
        { new Value(3), new Value(3.0F) },
    };

    [Theory]
    [MemberData(nameof(CastIntToRealCases))]
    public void Run_CastIntToReal_PushRealResult(Value a, Value expected)
    {
        IReadOnlyList<Value> stack = RunStack(
            "",
            new Instruction(Push, a),
            new Instruction(IntToReal)
        );
        Assert.Equal([expected], stack);
    }

    public static TheoryData<Value> IntToRealInvalidTypeCases() =>
    [
        new(1.0F),
        new(true)
    ];

    public static TheoryData<OpCodes, Value> RealConversionToIntOverflowCases() => new()
    {
        { Trunc, new Value(3e9F) },
        { Trunc, new Value(-3e9F) },
        { Round, new Value(3e9F) },
        { Round, new Value(-3e9F) },
    };

    [Theory]
    [MemberData(nameof(RealConversionToIntOverflowCases))]
    public void Run_RealConversionToIntOverflow_Throws(OpCodes op, Value a)
    {
        AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(op));
    }

    [Theory]
    [MemberData(nameof(IntToRealInvalidTypeCases))]
    public void Run_IntToRealWithInvalidType_Throws(Value a)
        => AssertVmThrows(
            "",
            new Instruction(Push, a),
            new Instruction(IntToReal));

    public static TheoryData<string, string> ReadRealValueCases() => new()
    {
        { "1.0", "1.0" },
        { "1.234567", "1.23457" },
        { "1.23456700000", "1.23457" },
        { "0.0", "0.0" },
        { "-0.0", "0.0" },
        { "0.000001121212121", "0.00000112121" },
        { "000123456789.0", "123457000.0" },
        { "340282346638528859811704183484516925440.0", "340282000000000000000000000000000000000.0" },
        { "340282346638528859811704183484516925441.0", "340282000000000000000000000000000000000.0" },
        { "-340282346638528859811704183484516925440.1", "-340282000000000000000000000000000000000.0" },
    };

    [Theory]
    [MemberData(nameof(ReadRealValueCases))]
    public void Run_ReadAndWriteRealValue_PrintRealValue(string input, string expected)
    {
        string output = Run(
            input,
            new Instruction(ReadReal),
            new Instruction(Write)
            );
        Assert.Equal(expected, output);
    }

    public static TheoryData<string> ReadRealInvalidCases() =>
    [
        " ",
        "-",
        "abc",
        "123",
        "123,5",
        "123.",
        "123.abc",
        "123.578a",
        "3402823500000000000000000000000000000000.00",
        "-3402823500000000000000000000000000000000.00",
    ];

    [Theory]
    [MemberData(nameof(ReadRealInvalidCases))]
    public void Run_ReadInvalidRealValue_Throws(string input)
    {
        AssertVmThrows(
            input,
            new Instruction(ReadReal)
            );
    }

    [Fact]
    public void Run_ReadlnReal_SkipsRestOfLine()
    {
        IReadOnlyList<Value> stack = RunStack(
            "1.5 99\n2.5\n",
            new Instruction(ReadlnReal),
            new Instruction(ReadlnReal),
            new Instruction(Halt));
        Assert.Equal([new Value(2.5F), new Value(1.5F)], stack);
    }

    private static VirtualMachine Vm(string input, TextWriter output, params Instruction[] prog)
        => new([.. prog], new StringReader(input), output);

    private static string Run(string input, params Instruction[] prog)
    {
        StringWriter output = new();
        Vm(input, output, prog).Run();
        return output.ToString();
    }

    private static IReadOnlyList<Value> RunStack(string input, params Instruction[] prog)
    {
        VirtualMachine vm = Vm(input, new StringWriter(), prog);
        vm.Run();
        return vm.StackSnapshot;
    }

    private static void AssertVmThrows(string input, params Instruction[] prog)
    {
        VirtualMachine vm = Vm(input, new StringWriter(), prog);
        Assert.Throws<VmException>(vm.Run);
    }
}