using System.Diagnostics.CodeAnalysis;

using Lexer;

namespace CodeGeneration;

[SuppressMessage(
    "Roslynator",
    "RCS1194:Implement exception constructors",
    Justification = "Ошибка кодогенерации всегда имеет позицию")]
public class CodegenException(string message, SourcePosition position)
    : Exception($"{message} at line {position.Line}, column {position.Column}")
{
}