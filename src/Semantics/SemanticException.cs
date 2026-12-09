using System.Diagnostics.CodeAnalysis;

using Lexer;

namespace Semantics;

[SuppressMessage(
    "Roslynator",
    "RCS1194:Implement exception constructors",
    Justification = "Семантическая ошибка всегда имеет позицию")]
public class SemanticException(string message, SourcePosition position)
    : Exception($"{message} at line {position.Line}, column {position.Column}")
{
}