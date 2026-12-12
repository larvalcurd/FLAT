namespace VM.Values;

// Значение времени выполнения
public class Value(object? value) : IEquatable<Value>
{
    public bool IsInt()
    {
        return value switch
        {
            int => true,
            _ => false,
        };
    }

    public int AsInt()
    {
        return (int)(value ?? throw new VmException("The value cannot be cast like integer"));
    }

    public bool IsString()
    {
        return value switch
        {
            string => true,
            _ => false,
        };
    }

    public string AsString()
    {
        return (string)(value ?? throw new VmException("The value cannot be cast like string"));
    }
}