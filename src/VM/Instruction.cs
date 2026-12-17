using VM.Values;

namespace VM;

public record Instruction
{
    public Instruction(OpCodes code)
    {
        Operation = code;
        Operand = new Value(null);
    }

    public Instruction(OpCodes code, int value)
    {
        Operation = code;
        Operand = new Value(value);
    }

    public Instruction(OpCodes code, string value)
    {
        Operation = code;
        Operand = new Value(value);
    }

    public Instruction(OpCodes code, float value)
    {
        Operation = code;
        Operand = new Value(value);
    }

    public Instruction(OpCodes code, bool value)
    {
        Operation = code;
        Operand = new Value(value);
    }

    public Instruction(OpCodes code, Value value)
    {
        Operation = code;
        Operand = value;
    }

    public Value Operand { get; }

    public OpCodes Operation { get; }
}