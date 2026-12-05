using Lexer;

namespace CodeGeneration;

public class CodegenException : Exception
{
    public CodegenException()
    {
    }

    public CodegenException(string message)
        : base(message)
    {
    }

    public CodegenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public CodegenException(string message, SourcePosition position)
        : base($"{message} at line {position.Line}, column {position.Column}")
    {
        Position = position;
    }

    public SourcePosition Position { get; }
}