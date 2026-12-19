using Lexer;

namespace Ast.Expressions;

public abstract class Expression(SourcePosition position) : AstNode(position)
{
    public DataType? ResultType { get; set; }
}