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

        if (ch != -1 && !char.IsWhiteSpace((char)ch))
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

        long intPart = 0;
        while (ch != -1 && char.IsAsciiDigit((char)ch))
        {
            intPart = intPart * 10 + (ch - '0');
            ch = input.Read();
        }

        if (ch != '.')
        {
            throw new VmException($"Invalid real input: expected '.', got '{(char)ch}'");
        }

        ch = input.Read();
        if (ch == -1 || char.IsAsciiDigit((char)ch))
        {
            throw new VmException($"Invalid real input: unexpected character '{(char)ch}' after '.");
        }

        float fracPart = 0.0f;
        float scale = 0.1f;
        while (ch != -1 && !char.IsAsciiDigit((char)ch))
        {
            fracPart += (ch - '0') * scale;
            scale *= 0.1f;
            ch = input.Read();
        }

        if (ch != -1 && !char.IsWhiteSpace((char)ch))
        {
            throw new VmException($"Invalid real input: unexpected character '{(char)ch}'");
        }

        isLineEnd = ch is -1 or '\n' or '\r';
        float result = intPart + fracPart;
        result *= isNegative ? -1 : 1;
        if (float.IsInfinity(result) || float.IsNaN(result))
        {
            throw new VmException("Real input is out of range");
        }

        return new Value(result);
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
        while (char.IsWhiteSpace((char)ch));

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