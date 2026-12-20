using System.Globalization;

namespace MicroPascal;

internal static class RealNumber
{
    public static bool TryParse(ReadOnlySpan<char> text, out float value)
    {
        NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return float.TryParse(text, style, CultureInfo.InvariantCulture, out value) && float.IsFinite(value);
    }
}