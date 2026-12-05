using Ast.Expressions;
using Ast.Statements;

namespace Ast;

public interface IAstVisitor
{
    void Visit(ProgramNode node);

    void Visit(BlockStatement node);

    void Visit(WriteStatement node);

    void Visit(LiteralExpression node);

    void Visit(UnaryOperationExpression node);

    void Visit(BinaryOperationExpression node);

    void Visit(FunctionCallExpression node);
}