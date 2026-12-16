namespace VM.Values;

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

    public string AsString()
    {
        return (string)(value ?? throw new VmException("The value cannot be cast like string"));
    }

    public bool IsFloat()
    {
        return value switch
        {
            float => true,
            _ => false,
        };
    }

    public float AsFloat()
    {
        return (float)(value ?? throw new VmException("The value cannot be cast like float"));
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

    public bool IsNull()
    {
        return value switch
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

        return value switch
        {
            string s => other.AsString() == s,
            int i => other.AsInt() == i,
            float f => other.AsFloat() == f,
            _ => throw new VmException("The value type is not supported"),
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