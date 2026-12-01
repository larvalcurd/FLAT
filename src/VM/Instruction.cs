namespace VM;

public class Instruction
{
    public Instruction(OpCodes code)
    {
        Operation = code;
        Operand = null;
    }

    public Instruction(OpCodes code, int value)
    {
        Operation = code;
        Operand = value;
    }

    public Instruction(OpCodes code, string value)
    {
        Operation = code;
        Operand = value;
    }

    public OpCodes Operation { get; }

    public object? Operand { get; }
}