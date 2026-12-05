namespace VM;

public record Instruction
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

    public object? Operand { get; }

    public OpCodes Operation { get; }

    public int GetOperandAsInt()
    {
        return (int)(Operand ?? throw new VmException("The operand cannot be cast like integer"));
    }

    public string GetOperandAsString()
    {
        return (string)(Operand ?? throw new VmException("The operand cannot be cast like string"));
    }
}