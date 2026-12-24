using Ast.Declarations;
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

    void Visit(VariableDeclaration node);

    void Visit(VariableAccessExpression node);

    void Visit(AssignmentStatement node);

    void Visit(FunctionDeclaration node);

    void Visit(CallStatement node);

    void Visit(ReturnStatement node);

    void Visit(IfElseStatement node);

    void Visit(WhileLoopStatement node);

    void Visit(ForLoopStatement node);

    void Visit(BreakStatement node);

    void Visit(ContinueStatement node);
}