namespace VM.Values;

// Значение времени выполнения
public class Value(object? value) : IEquatable<Value>
{
    public int AsInt()
    {
        return (int)(value ?? throw new VmException("The value cannot be cast like integer"));
    }

    public string AsString()
    {
        return (string)(value ?? throw new VmException("The value cannot be cast like string"));
    }
}