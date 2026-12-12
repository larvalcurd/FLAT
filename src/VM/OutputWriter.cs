using VM.Values;

namespace VM;

public class OutputWriter(TextWriter output)
{
    public void Write(Value value)
    {
        output.Write(value);
    }

    public void WriteLine(Value value)
    {
        output.Write(value);
        output.Write('\n');
    }
}