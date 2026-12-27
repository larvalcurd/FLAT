using System.Globalization;
using System.Text;

using VM.Values;

namespace VM;

public class InputReader(TextReader input)
{
    public Value ReadInt() => ReadIntCore(out _);

    public Value ReadlnInt()
    {
        Value value = ReadIntCore(out bool isLineEnd);
        if (!isLineEnd)
        {
            SkipToEndOfLine();
        }

        return value;
    }

    public Value ReadReal() => ReadRealCore(out _);

    public Value ReadlnReal()
    {
        Value value = ReadRealCore(out bool isLineEnd);
        if (!isLineEnd)
        {
            SkipToEndOfLine();
        }

        return value;
    }

    private static bool IsWhitespace(int ch) => ch is ' ' or '\t' or '\n' or '\r' or '\f';

    private Value ReadIntCore(out bool isLineEnd)
    {
        int ch = GetFirstNotWhiteSpaceSymbol();

        bool isNegative = false;
        if (ch == '-')
        {
            isNegative = true;
            ch = input.Read();
        }

        if (ch == -1)
        {
            throw new VmException("Unexpected end of stream after sign");
        }

        if (!char.IsAsciiDigit((char)ch))
        {
            throw new VmException($"Invalid integer input: expected digit, got '{(char)ch}'");
        }

        long acc = 0;
        long limit = isNegative ? (long)int.MaxValue + 1 : int.MaxValue;
        while (ch != -1 && char.IsAsciiDigit((char)ch))
        {
            acc = acc * 10 + (ch - '0');

            if (acc > limit)
            {
                throw new VmException("Integer input is out of range");
            }

            ch = input.Read();
        }

        if (ch != -1 && !IsWhitespace(ch))
        {
            throw new VmException($"Invalid integer input: unexpected character '{(char)ch}'");
        }

        isLineEnd = ch is -1 or '\n' or '\r';
        return isNegative ? new Value(-(int)acc) : new Value((int)acc);
    }

    private Value ReadRealCore(out bool isLineEnd)
    {
        int ch = GetFirstNotWhiteSpaceSymbol();

        bool isNegative = false;
        if (ch == '-')
        {
            isNegative = true;
            ch = input.Read();
        }

        if (ch == -1)
        {
            throw new VmException("Unexpected end of stream after sign");
        }

        if (!char.IsAsciiDigit((char)ch))
        {
            throw new VmException($"Invalid real input: expected digit, got '{(char)ch}'");
        }

        StringBuilder text = new();

        while (ch != -1 && char.IsAsciiDigit((char)ch))
        {
            text.Append((char)ch);
            ch = input.Read();
        }

        if (ch != '.')
        {
            string actual = ch == -1 ? "end of input" : $"'{(char)ch}'";
            throw new VmException($"Invalid real input: expected '.', got {actual}");
        }

        text.Append('.');
        ch = input.Read();
        if (ch == -1 || !char.IsAsciiDigit((char)ch))
        {
            throw new VmException($"Invalid real input: unexpected character after '.'");
        }

        while (ch != -1 && char.IsAsciiDigit((char)ch))
        {
            text.Append((char)ch);
            ch = input.Read();
        }

        if (ch != -1 && !IsWhitespace(ch))
        {
            throw new VmException($"Invalid real input: unexpected character '{(char)ch}'");
        }

        isLineEnd = ch is -1 or '\n' or '\r';

        bool parsed = float.TryParse(
            text.ToString(),
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out float result);

        if (!parsed || !float.IsFinite(result))
        {
            throw new VmException("Real input is out of range");
        }

        return new Value(isNegative ? -result : result);
    }

    private int GetFirstNotWhiteSpaceSymbol()
    {
        int ch;
        do
        {
            ch = input.Read();
            if (ch == -1)
            {
                throw new VmException("Unexpected end of stream");
            }
        }
        while (IsWhitespace(ch));

        return ch;
    }

    private void SkipToEndOfLine()
    {
        int ch;
        while ((ch = input.Read()) != -1)
        {
            if (ch is '\n' or '\r')
            {
                return;
            }
        }
    }
}