using System.Globalization;

namespace VM.Values;

public class Value(object? value) : IEquatable<Value>
{
    private const float Tolerance = 1e-6F;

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
        return value switch
        {
            int i => i,
            _ => throw new VmException("The value cannot be cast like integer"),
        };
    }

    public string AsString()
    {
        return value switch
        {
            string s => s,
            _ => throw new VmException("The value cannot be cast like string"),
        };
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
        return value switch
        {
            float f => f,
            _ => throw new VmException("The value cannot be cast like real"),
        };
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
        return value switch
        {
            bool b => b,
            _ => throw new VmException("The value cannot be cast like boolean"),
        };
    }

    public bool Equals(Value? other)
    {
        if (other == null)
        {
            return false;
        }

        return value switch
        {
            int i => other.AsInt() == i,
            float f => Math.Abs(other.AsReal() - f) < Tolerance,
            bool b => other.AsBool() == b,
            _ => throw new VmException($"Cannot compare {this} with {other}"),
        };
    }

    public bool LessThan(Value? other)
    {
        if (other == null)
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
        if (other == null)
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

    public override string ToString()
    {
        return value switch
        {
            null => "null",
            bool b => b ? "true" : "false",
            float f => FormatReal(f),
            int i => i.ToString(CultureInfo.InvariantCulture),
            _ => value.ToString()!,
        };
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as Value);
    }

    public override int GetHashCode()
    {
        return value != null ? value.GetHashCode() : 0;
    }

    private static string FormatReal(float val)
    {
        if (val == 0.0f)
        {
            return "0.0";
        }

        string result = val.ToString("F6", CultureInfo.InvariantCulture).TrimEnd('0');
        if (result.EndsWith('.'))
        {
            result += "0";
        }

        return result;
    }
}