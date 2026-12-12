using VM.Values;

namespace VM;

public class OutputWriter(TextWriter output)
{
    public void Write(Value value)
    {
        output.Write(value.ToString());
    }

    public void WriteLine(Value value)
    {
        output.Write(value.ToString());
        output.Write('\n');
    }
}