namespace VM.Values;

public class Value(object? value) : IEquatable<Value>
{
    public bool IsNull()
    {
        return value switch
        {
            null => true,
            _ => false,
        };
    }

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

    public string AsString()
    {
        return (string)(value ?? throw new VmException("The value cannot be cast like string"));
    }

    public bool IsReal()
    {
        return value switch
        {
            float => true,
            _ => false,
        };
    }

    public float AsReal()
    {
        return (float)(value ?? throw new VmException("The value cannot be cast like real"));
    }

    public bool IsBool()
    {
        return value switch
        {
            bool => true,
            _ => false,
        };
    }

    public bool AsBool()
    {
        return (bool)(value ?? throw new VmException("The value cannot be cast like bool"));
    }

    public bool Equals(Value? other)
    {
        if (other is null)
        {
            return false;
        }

        return value switch
        {
            int i => other.AsInt() == i,
            float f => Math.Abs(other.AsReal() - f) < float.Epsilon,
            bool b => other.AsBool() == b,
            _ => throw new VmException($"Cannot compare {this} with {other}"),
        };
    }

    public bool LessThan(Value? other)
    {
        if (other is null)
        {
            return false;
        }

        return value switch
        {
            int i => i < other.AsInt(),
            float f => f < other.AsReal(),
            _ => throw new VmException($"Cannot compare {this} and {other}"),
        };
    }

    public bool LessThanOrEqual(Value? other)
    {
        if (other is null)
        {
            return false;
        }

        return value switch
        {
            int i => i <= other.AsInt(),
            float f => f <= other.AsReal(),
            _ => throw new VmException($"Cannot compare {this} and {other}"),
        };
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Value);
    }

    public override int GetHashCode()
    {
        return value?.GetHashCode() ?? 0;
    }

    public override string ToString()
    {
        return value switch
        {
            null => "null",
            bool b => b ? "true" : "false",
            _ => value.ToString()!,
        };
    }
}