using Ast;
using Ast.Declarations;
using Ast.Expressions;
using Ast.Statements;

namespace Semantics.Passes;

public class AbstractPass : IAstVisitor
{
    public void Visit(ProgramNode node)
    {
        foreach (Declaration declaration in node.Declarations)
        {
            declaration.Accept(this);
        }

        node.Body.Accept(this);
    }

    public void Visit(BlockStatement node)
    {
        foreach (Statement statement in node.Statements)
        {
            statement.Accept(this);
        }
    }

    public void Visit(WriteStatement node)
    {
        node.Value.Accept(this);
    }

    public void Visit(LiteralExpression node)
    {
    }

    public void Visit(UnaryOperationExpression node)
    {
        node.Operand.Accept(this);
    }

    public void Visit(BinaryOperationExpression node)
    {
        node.Left.Accept(this);
        node.Right.Accept(this);
    }

    public void Visit(FunctionCallExpression node)
    {
        foreach (Expression argument in node.Arguments)
        {
            argument.Accept(this);
        }
    }

    public void Visit(VariableDeclaration node)
    {
    }

    public void Visit(VariableAccessExpression node)
    {
    }

    public void Visit(AssignmentStatement node)
    {
        node.Value.Accept(this);
    }

    public void Visit(FunctionDeclaration node)
    {
        foreach (VariableDeclaration parameter in node.Parameters)
        {
            parameter.Accept(this);
        }

        foreach (VariableDeclaration variable in node.LocalVariables)
        {
            variable.Accept(this);
        }

        node.Body.Accept(this);
    }

    public void Visit(CallStatement node)
    {
        node.Call.Accept(this);
    }

    public void Visit(ReturnStatement node)
    {
        node.Value?.Accept(this);
    }
}