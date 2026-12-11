using System.Diagnostics.CodeAnalysis;

using Lexer;

namespace CodeGeneration;

[SuppressMessage(
    "Roslyn",
    "RCS1194:Implement exception constructors",
    Justification = "Ошибка генератора кода для ВМ всегда имеет позицию")]
public class CodegenException(string message, SourcePosition position)
    : Exception($"{message} at line {position.Line}, column {position.Column}")
{
    public SourcePosition Position { get; } = position;
}