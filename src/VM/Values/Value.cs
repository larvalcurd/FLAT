namespace VM.Values;

public class Value(object? value) : IEquatable<Value>
{
    private readonly object? _value = value;

    public bool IsInt()
    {
        return _value switch
        {
            int => true,
            _ => false,
        };
    }

    public int AsInt()
    {
        return (int)(_value ?? throw new VmException("The value cannot be cast like integer"));
    }

    public bool IsString()
    {
        return _value switch
        {
            string => true,
            _ => false,
        };
    }

    public string AsString()
    {
        return (string)(_value ?? throw new VmException("The value cannot be cast like string"));
    }

    public bool IsFloat()
    {
        return _value switch
        {
            float => true,
            _ => false,
        };
    }

    public float AsFloat()
    {
        return (float)(_value ?? throw new VmException("The value cannot be cast like float"));
    }

    public bool IsBool()
    {
        return _value switch
        {
            bool => true,
            _ => false,
        };
    }

    public bool AsBool()
    {
        return (bool)(_value ?? throw new VmException("The value cannot be cast like boolean"));
    }

    public bool IsNull()
    {
        return _value switch
        {
            null => true,
            _ => false,
        };
    }

    public bool Equals(Value? other)
    {
        if (other is null)
        {
            return false;
        }

        return _value switch
        {
            string s => other.AsString() == s,
            int i => other.AsInt() == i,
            float f => other.AsFloat() == f,
            bool b => other.AsBool() == b,
            _ => throw new VmException("The value type is not supported"),
        };
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Value);
    }

    public override int GetHashCode()
    {
        return _value?.GetHashCode() ?? 0;
    }

    public override string ToString()
    {
        return _value switch
        {
            null => "null",
            bool b => b ? "true" : "false",
            _ => _value.ToString()!,
        };
    }
}